using System;
using System.Collections.Generic;
using ChineseTerraria.Content;
using ChineseTerraria.Core;
using ChineseTerraria.Net;
using ChineseTerraria.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Graphics.Capture;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChineseTerraria.Systems;

/// <summary>
/// Decides when the teacher asks, and referees the answer.
/// Singleplayer: everything happens here and the game pauses while the question is open.
/// Multiplayer: the server takes turns asking one player; the result is shared by everyone.
/// </summary>
public class QuizSystem : ModSystem
{
    /// <summary>The question as this client sees it.</summary>
    public sealed class View
    {
        public int Answerer;
        public string Hanzi = "";
        public string Pinyin = "";
        public string[] Options = Array.Empty<string>();
        public bool CanAnswer;
        /// <summary>Ticks left to answer, or -1 when there is no timer.</summary>
        public int TicksLeft = -1;
        /// <summary>The option picked, -1 while unanswered, 255 when time ran out.</summary>
        public int Chosen = -1;
        /// <summary>The right option, known once the result is in; -1 before that.</summary>
        public int Correct = -1;
        public int ResultTicks;
        /// <summary>Input is ignored for a moment after the panel appears, so a click or key meant for the game is not taken as an answer.</summary>
        public int GraceTicks = 30;
        /// <summary>The teacher has read the question aloud.</summary>
        public bool Spoken;
    }

    private const int ResultShownTicks = 60 * 4;
    private const int RetryTicks = 60 * 10;
    private const int HostileRangeTiles = 60;

    private static readonly Random Rng = new();

    public static View? Current { get; private set; }

    /// <summary>It is this player's turn and they have not answered yet.</summary>
    public static bool LocalCanAnswer => Current is { CanAnswer: true, Chosen: < 0, Correct: < 0 };

    /// <summary>The player can answer right now: it is their turn and the panel has been up for a moment.</summary>
    public static bool AcceptingInput => LocalCanAnswer && Current!.GraceTicks <= 0;

    /// <summary>The number keys belong to the quiz, not the hotbar: while it is our turn, and until the answering key is let go.</summary>
    public static bool SuppressHotbarKeys => LocalCanAnswer || _swallowNumberKeys;

    /// <summary>Singleplayer only: the world stands still while a question is waiting and can be seen.</summary>
    public static bool PausesGame =>
        Main.netMode == NetmodeID.SinglePlayer && !Main.gameMenu && !Main.hideUI && !Main.mapFullscreen && LocalCanAnswer;

    // The question this client built, kept so the result can be recorded in its own progress.
    private static Quiz? _myQuiz;

    private static int _ticksSinceQuiz;
    private static readonly Keys[] AnswerKeys = { Keys.D1, Keys.D2, Keys.D3 };
    private static readonly bool[] _keyWasDown = new bool[Packets.OptionCount];
    private static bool _swallowNumberKeys;

    // The settings screen limits these, but a hand-edited settings file does not.
    private static int IntervalTicks => Math.Clamp(ModContent.GetInstance<LearnConfig>().QuizIntervalMinutes, 1, 30) * 60 * 60;

    private static int AnswerSeconds => Math.Clamp(ModContent.GetInstance<LearnConfig>().AnswerSeconds, 5, 60);

    public override void Load()
    {
        if (!Main.dedServ)
            On_Main.CanPauseGame += PauseForQuiz;
    }

    private static bool PauseForQuiz(On_Main.orig_CanPauseGame orig) => orig() || PausesGame;

    public override void OnWorldLoad() => Reset();

    public override void OnWorldUnload() => Reset();

    private static void Reset()
    {
        Current = null;
        _myQuiz = null;
        _ticksSinceQuiz = 0;
        _phase = Phase.Idle;
        _askedThisRound.Clear();
        _turns = new TurnOrder();
        _swallowNumberKeys = false;
    }

    public override void PostUpdateEverything()
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
            UpdateSingleplayer();
        else if (Main.netMode == NetmodeID.Server)
            UpdateServer();
    }

    // ------------------------------------------------------------------ safety

    private static bool BossAlive()
    {
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.boss)
                return true;
        }
        return false;
    }

    /// <summary>The teacher never asks a player who is dead, fighting, or about to be attacked.</summary>
    private static bool SafeToAsk(Player player)
    {
        if (!player.active || player.dead || player.ghost || BossAlive())
            return false;
        float range = HostileRangeTiles * 16f;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.friendly && !npc.townNPC && !npc.CountsAsACritter && npc.damage > 0 && npc.lifeMax > 5
                && npc.DistanceSQ(player.Center) < range * range)
                return false;
        }
        return true;
    }

    /// <summary>The player could not see or use the quiz panel right now, so the teacher waits.</summary>
    private static bool ScreenBusy() =>
        Main.mapFullscreen || Main.hideUI || Main.ingameOptionsWindow || Main.inFancyUI || Main.drawingPlayerChat
        || Main.editSign || Main.editChest || Main.LocalPlayer.talkNPC >= 0 || CaptureManager.Instance.Active;

    // ------------------------------------------------------------------ singleplayer

    private static void UpdateSingleplayer()
    {
        if (Current != null)
            return;
        if (++_ticksSinceQuiz < IntervalTicks)
            return;

        LearnerPlayer? me = LearnerPlayer.Local;
        Quiz? quiz = me != null && !ScreenBusy() && SafeToAsk(me.Player) ? QuizBuilder.Build(ChineseTerraria.Book, me.Progress, Rng) : null;
        if (quiz == null)
        {
            _ticksSinceQuiz = Math.Max(0, IntervalTicks - RetryTicks);
            return;
        }

        _myQuiz = quiz;
        Current = new View
        {
            Answerer = Main.myPlayer,
            Hanzi = quiz.Hanzi,
            Options = quiz.Options,
            CanAnswer = true,
        };
    }

    // ------------------------------------------------------------------ this client

    /// <summary>The local player picked an option.</summary>
    public static void Answer(int choice)
    {
        if (!AcceptingInput || choice < 0 || choice >= Current!.Options.Length)
            return;
        Current.Chosen = choice;
        _swallowNumberKeys = true;

        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            Quiz quiz = _myQuiz!;
            Phrase? phrase = ChineseTerraria.Book.ByKey(quiz.PhraseKey);
            ShowResult(Main.myPlayer, choice, quiz.CorrectIndex, quiz.Hanzi, quiz.Pinyin, phrase?.English ?? quiz.Options[quiz.CorrectIndex]);
        }
        else
        {
            Packets.SendAnswer(choice);
        }
    }

    /// <summary>Multiplayer: the server says it is our turn. Offer a question, or decline.</summary>
    public static void ClientAsked()
    {
        LearnerPlayer? me = LearnerPlayer.Local;
        Quiz? quiz = me != null && Current == null && !ScreenBusy() && SafeToAsk(me.Player)
            ? QuizBuilder.Build(ChineseTerraria.Book, me.Progress, Rng)
            : null;
        if (quiz == null)
        {
            Packets.SendDecline();
            return;
        }
        _myQuiz = quiz;
        Packets.SendOffer(quiz.Hanzi, quiz.Pinyin, quiz.Options, quiz.CorrectIndex);
    }

    public static void ClientShow(int answerer, string hanzi, string[] options, int seconds)
    {
        Current = new View
        {
            Answerer = answerer,
            Hanzi = hanzi,
            Options = options,
            CanAnswer = answerer == Main.myPlayer,
            TicksLeft = seconds * 60,
        };
    }

    public static void ClientCancel()
    {
        if (Current == null)
            return;
        Current = null;
        _myQuiz = null;
        Main.NewText("老师: the question was cancelled.", Color.LightGray);
    }

    /// <summary>The answer is in. Every player on this world gets the reward or the penalty.</summary>
    public static void ShowResult(int answerer, int chosen, int correctIndex, string hanzi, string pinyin, string english)
    {
        bool correct = chosen == correctIndex;
        bool timedOut = chosen == byte.MaxValue;

        if (Current != null)
        {
            Current.Pinyin = pinyin;
            Current.Chosen = chosen;
            Current.Correct = correctIndex;
            Current.CanAnswer = false;
            Current.TicksLeft = -1;
            Current.ResultTicks = ResultShownTicks;
        }

        Voice.Say(ChineseTerraria.Book.ByHanzi(hanzi));

        LearnerPlayer? me = LearnerPlayer.Local;
        if (me != null)
        {
            if (answerer == Main.myPlayer && _myQuiz != null)
                me.Progress.Record(_myQuiz.PhraseKey, correct);
            me.ApplyResult(correct);
        }
        _myQuiz = null;
        _ticksSinceQuiz = 0;

        bool alone = Main.netMode == NetmodeID.SinglePlayer;
        string who = alone || answerer < 0 || answerer >= Main.maxPlayers ? "You" : Main.player[answerer].name;
        string verdict = correct ? "answered right" : timedOut ? "ran out of time" : "answered wrong";
        string fate = alone ? "" : correct ? " Everyone is praised." : " Everyone is scolded.";
        Main.NewText($"老师: {who} {verdict}. {hanzi} ({Glyphs.Fit(pinyin)}) = {english}.{fate}", correct ? new Color(120, 230, 140) : new Color(240, 120, 110));
    }

    public override void UpdateUI(GameTime gameTime)
    {
        // Track the number keys every tick, quiz or not, so a key already held when a question appears is not an answer.
        int pressed = -1;
        bool anyDown = false;
        for (int i = 0; i < AnswerKeys.Length; i++)
        {
            bool down = Main.keyState.IsKeyDown(AnswerKeys[i]);
            if (down && !_keyWasDown[i] && pressed < 0)
                pressed = i;
            _keyWasDown[i] = down;
            anyDown |= down;
        }
        if (!anyDown)
            _swallowNumberKeys = false;

        View? view = Current;
        if (view == null)
            return;

        if (view.Correct >= 0)
        {
            if (--view.ResultTicks <= 0)
                Current = null;
            return;
        }
        if (view.TicksLeft > 0)
            view.TicksLeft--;
        if (view.GraceTicks > 0)
            view.GraceTicks--;

        // Read the question aloud a moment after it appears. In singleplayer the game pauses its sounds on the tick
        // the pause begins, so a clip started any earlier would be cut off until the game resumes.
        if (!view.Spoken && view.GraceTicks <= 15)
        {
            view.Spoken = true;
            Voice.Say(ChineseTerraria.Book.ByHanzi(view.Hanzi));
        }

        // Number keys 1 to 3 answer, unless the player is typing.
        bool typing = Main.drawingPlayerChat || Main.editSign || Main.editChest || Main.blockInput;
        if (pressed >= 0 && !typing)
            Answer(pressed);
    }

    // ------------------------------------------------------------------ server

    private enum Phase { Idle, Asking, Running }

    private const int AskTimeoutTicks = 60 * 3;

    private static Phase _phase;
    private static TurnOrder _turns = new();
    private static readonly HashSet<int> _askedThisRound = new();
    private static int _phasePlayer;
    private static int _phaseTicks;
    private static string _hanzi = "", _pinyin = "", _english = "";
    private static int _correctIndex;

    private static void UpdateServer()
    {
        switch (_phase)
        {
            case Phase.Idle:
                if (++_ticksSinceQuiz < IntervalTicks)
                    return;
                if (BossAlive())
                {
                    _ticksSinceQuiz = Math.Max(0, IntervalTicks - RetryTicks);
                    return;
                }
                _askedThisRound.Clear();
                AskNextPlayer();
                break;

            case Phase.Asking:
                if (--_phaseTicks <= 0 || !Main.player[_phasePlayer].active)
                    AskNextPlayer();
                break;

            case Phase.Running:
                if (!Main.player[_phasePlayer].active)
                {
                    Packets.SendCancel();
                    EndRound(0);
                }
                else if (--_phaseTicks <= 0)
                {
                    FinishRunning(byte.MaxValue);
                }
                break;
        }
    }

    /// <summary>Ask the next player in turn who has not been asked this round; give up for a while when nobody is left.</summary>
    private static void AskNextPlayer()
    {
        var candidates = new List<int>();
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player player = Main.player[i];
            if (player.active && !player.dead && !_askedThisRound.Contains(i))
                candidates.Add(i);
        }

        int? next = _turns.Next(candidates);
        if (next == null)
        {
            EndRound(Math.Max(0, IntervalTicks - RetryTicks));
            return;
        }

        _askedThisRound.Add(next.Value);
        _phase = Phase.Asking;
        _phasePlayer = next.Value;
        _phaseTicks = AskTimeoutTicks;
        Packets.SendRequest(next.Value);
    }

    private static void EndRound(int ticksAlreadyWaited)
    {
        _phase = Phase.Idle;
        _ticksSinceQuiz = ticksAlreadyWaited;
        _askedThisRound.Clear();
    }

    public static void ServerDeclined(int from)
    {
        if (_phase == Phase.Asking && from == _phasePlayer)
            AskNextPlayer();
    }

    public static void ServerOffered(int from, string hanzi, string pinyin, string[] options, int correctIndex)
    {
        if (_phase != Phase.Asking || from != _phasePlayer || correctIndex < 0 || correctIndex >= options.Length)
            return;

        int seconds = AnswerSeconds;
        _phase = Phase.Running;
        _phaseTicks = seconds * 60;
        _hanzi = hanzi;
        _pinyin = pinyin;
        _english = options[correctIndex];
        _correctIndex = correctIndex;
        Packets.SendShow(from, hanzi, options, seconds);
    }

    public static void ServerAnswered(int from, int choice)
    {
        if (_phase == Phase.Running && from == _phasePlayer)
            FinishRunning(choice);
    }

    private static void FinishRunning(int chosen)
    {
        Packets.SendResult(_phasePlayer, chosen, _correctIndex, _hanzi, _pinyin, _english);
        EndRound(0);
    }
}
