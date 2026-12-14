using System;
using System.Collections.Generic;

namespace ChineseTerraria.Core;

/// <summary>What the multiplayer referee needs from the game it runs in.</summary>
public interface IRefereeHost
{
    /// <summary>Player slots that are in the world and alive.</summary>
    IReadOnlyList<int> PlayersWhoCanBeAsked();
    bool IsPresent(int player);
    bool BossAlive { get; }
    void SendRequest(int toPlayer);
    void SendShow(int answerer, QuizKind kind, string itemKey, int variant, IReadOnlyList<string> options, int seconds);
    /// <param name="chosen">The option picked, or <see cref="Referee.TimedOut"/>.</param>
    void SendResult(int answerer, int chosen, int correctIndex, QuizKind kind, string itemKey, int variant);
    void SendCancel();
}

/// <summary>
/// The server's side of a multiplayer quiz: whose turn it is, checking the question a player offers,
/// timing the answer and announcing the result. It trusts nothing a player sends.
/// </summary>
public sealed class Referee
{
    public const int TimedOut = byte.MaxValue;
    /// <summary>How long a player's game gets to offer a question before the next player is tried.</summary>
    public const int AskTimeoutTicks = 60 * 3;
    /// <summary>How soon to try again when nobody could be asked.</summary>
    public const int RetryTicks = 60 * 10;

    public enum Phase { Idle, Asking, Running }

    private readonly PhraseBook _book;
    private readonly IRefereeHost _host;
    private readonly TurnOrder _turns = new();
    private readonly HashSet<int> _askedThisRound = new();
    private int _waited, _phaseTicks, _player;
    private QuizKind _kind;
    private string _itemKey = "";
    private int _variant, _optionCount, _correctIndex;

    public Referee(PhraseBook book, IRefereeHost host)
    {
        _book = book;
        _host = host;
    }

    public Phase State { get; private set; }

    /// <summary>The player being asked or answering; meaningless while idle.</summary>
    public int CurrentPlayer => _player;

    /// <summary>Call once per game tick.</summary>
    public void Tick(int intervalTicks, int answerSeconds)
    {
        // Remembered for messages that arrive between ticks.
        _intervalTicks = intervalTicks;
        _answerSeconds = answerSeconds;
        switch (State)
        {
            case Phase.Idle:
                if (++_waited < intervalTicks)
                    return;
                if (_host.BossAlive)
                {
                    _waited = Math.Max(0, intervalTicks - RetryTicks);
                    return;
                }
                _askedThisRound.Clear();
                AskNextPlayer(intervalTicks);
                break;

            case Phase.Asking:
                if (--_phaseTicks <= 0 || !_host.IsPresent(_player))
                    AskNextPlayer(intervalTicks);
                break;

            case Phase.Running:
                if (!_host.IsPresent(_player))
                {
                    _host.SendCancel();
                    EndRound(0);
                }
                else if (--_phaseTicks <= 0)
                {
                    Finish(TimedOut);
                }
                break;
        }
    }

    private int _answerSeconds = 15, _intervalTicks = 60 * 60 * 3;

    /// <summary>Ask the next player in turn who has not been asked this round; give up for a while when nobody is left.</summary>
    private void AskNextPlayer(int intervalTicks)
    {
        var candidates = new List<int>();
        foreach (int p in _host.PlayersWhoCanBeAsked())
        {
            if (!_askedThisRound.Contains(p))
                candidates.Add(p);
        }

        // A boss may have appeared since the round began.
        int? next = _host.BossAlive ? null : _turns.Next(candidates);
        if (next == null)
        {
            EndRound(Math.Max(0, intervalTicks - RetryTicks));
            return;
        }

        _askedThisRound.Add(next.Value);
        State = Phase.Asking;
        _player = next.Value;
        _phaseTicks = AskTimeoutTicks;
        _host.SendRequest(next.Value);
    }

    private void EndRound(int ticksAlreadyWaited)
    {
        State = Phase.Idle;
        _waited = ticksAlreadyWaited;
        _askedThisRound.Clear();
    }

    /// <summary>A player says they cannot be asked right now.</summary>
    public void Declined(int from)
    {
        if (State == Phase.Asking && from == _player)
            AskNextPlayer(_intervalTicks);
    }

    /// <summary>A player offers a question about something they have met.</summary>
    public void Offered(int from, QuizKind kind, string itemKey, int variant, IReadOnlyList<string> options)
    {
        if (State != Phase.Asking || from != _player)
            return;

        // The referee works out the right answer itself, from its own copy of the book.
        // A question it could not have asked is treated as "cannot be asked right now".
        int correctIndex = QuizFacts.Check(_book, kind, itemKey, variant, options);
        if (correctIndex < 0)
        {
            AskNextPlayer(_intervalTicks);
            return;
        }

        int seconds = Math.Clamp(_answerSeconds, 1, 250);
        State = Phase.Running;
        _phaseTicks = seconds * 60;
        _kind = kind;
        _itemKey = itemKey;
        _variant = variant;
        _optionCount = options.Count;
        _correctIndex = correctIndex;
        _host.SendShow(from, kind, itemKey, variant, options, seconds);
    }

    /// <summary>The answering player picked an option.</summary>
    public void Answered(int from, int choice)
    {
        if (State == Phase.Running && from == _player && choice >= 0 && choice < _optionCount)
            Finish(choice);
    }

    private void Finish(int chosen)
    {
        _host.SendResult(_player, chosen, _correctIndex, _kind, _itemKey, _variant);
        EndRound(0);
    }
}
