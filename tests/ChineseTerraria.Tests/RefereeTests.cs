using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ChineseTerraria.Core;
using Xunit;

namespace ChineseTerraria.Tests;

/// <summary>A pretend server: records what the referee sends.</summary>
internal sealed class FakeHost : IRefereeHost
{
    public readonly HashSet<int> Present = new();
    public readonly HashSet<int> Dead = new();
    public readonly List<string> Log = new();
    public readonly Queue<(string What, int Player, QuizKind Kind, string Key, int Variant, string[] Options, int A, int B)> Outbox = new();
    public bool BossAlive { get; set; }

    public IReadOnlyList<int> PlayersWhoCanBeAsked() => Present.Where(p => !Dead.Contains(p)).OrderBy(p => p).ToList();
    public bool IsPresent(int player) => Present.Contains(player);

    public void SendRequest(int toPlayer)
    {
        Log.Add($"request {toPlayer}");
        Outbox.Enqueue(("request", toPlayer, default, "", 0, Array.Empty<string>(), 0, 0));
    }

    public void SendShow(int answerer, QuizKind kind, string itemKey, int variant, IReadOnlyList<string> options, int seconds)
    {
        Log.Add($"show {answerer} {kind} {itemKey}");
        Outbox.Enqueue(("show", answerer, kind, itemKey, variant, options.ToArray(), seconds, 0));
    }

    public void SendResult(int answerer, int chosen, int correctIndex, QuizKind kind, string itemKey, int variant)
    {
        Log.Add($"result {answerer} {chosen} {correctIndex}");
        Outbox.Enqueue(("result", answerer, kind, itemKey, variant, Array.Empty<string>(), chosen, correctIndex));
    }

    public void SendCancel()
    {
        Log.Add("cancel");
        Outbox.Enqueue(("cancel", -1, default, "", 0, Array.Empty<string>(), 0, 0));
    }
}

public class RefereeTests
{
    private const int Interval = 100;
    private static readonly string[] Good = { "dig dirt", "mine stone", "dig sand" };

    private static (Referee, FakeHost) Start(params int[] players)
    {
        var host = new FakeHost();
        foreach (int p in players)
            host.Present.Add(p);
        return (new Referee(Sample.Book(), host), host);
    }

    private static void Ticks(Referee referee, int count)
    {
        for (int i = 0; i < count; i++)
            referee.Tick(Interval, 2);
    }

    [Fact]
    public void WaitsForTheIntervalThenAsksThePlayersInTurn()
    {
        (Referee referee, FakeHost host) = Start(0, 1);
        Ticks(referee, Interval - 1);
        Assert.Empty(host.Log);
        Ticks(referee, 1);
        Assert.Equal(new[] { "request 0" }, host.Log);

        referee.Offered(0, QuizKind.Meaning, "mine:Stone", 0, Good);
        referee.Answered(0, 1);
        Assert.Equal(new[] { "request 0", "show 0 Meaning mine:Stone", "result 0 1 1" }, host.Log);
        Assert.Equal(Referee.Phase.Idle, referee.State);

        Ticks(referee, Interval);
        Assert.Equal("request 1", host.Log[^1]);
    }

    [Fact]
    public void TheServerDecidesWhatIsRightWhateverTheClientPicked()
    {
        (Referee referee, FakeHost host) = Start(0);
        Ticks(referee, Interval);
        referee.Offered(0, QuizKind.Meaning, "mine:Stone", 0, Good);
        referee.Answered(0, 2);
        Assert.Equal("result 0 2 1", host.Log[^1]);
    }

    [Fact]
    public void IgnoresMessagesFromTheWrongPlayerOrAtTheWrongTime()
    {
        (Referee referee, FakeHost host) = Start(0, 1);
        referee.Offered(0, QuizKind.Meaning, "mine:Stone", 0, Good); // nobody was asked
        referee.Answered(0, 1);
        referee.Declined(0);
        Assert.Empty(host.Log);

        Ticks(referee, Interval);
        referee.Offered(1, QuizKind.Meaning, "mine:Stone", 0, Good); // it is player 0's turn
        referee.Answered(0, 1);                                      // no question is running
        Assert.Equal(new[] { "request 0" }, host.Log);

        referee.Offered(0, QuizKind.Meaning, "mine:Stone", 0, Good);
        referee.Answered(1, 1);   // not the answerer
        referee.Answered(0, 3);   // not an option
        referee.Answered(0, -1);
        referee.Offered(0, QuizKind.Meaning, "mine:Dirt", 0, Good); // a second offer
        Assert.Equal(2, host.Log.Count);
        Assert.Equal(Referee.Phase.Running, referee.State);
    }

    [Fact]
    public void AMadeUpQuestionIsNeverShownAndTheNextPlayerIsAsked()
    {
        (Referee referee, FakeHost host) = Start(0, 1);
        Ticks(referee, Interval);
        referee.Offered(0, QuizKind.Meaning, "mine:Stone", 0, new[] { "you win", "free items", "[i:757]" });
        Assert.Equal(new[] { "request 0", "request 1" }, host.Log);
    }

    [Fact]
    public void DecliningOrNotReplyingPassesTheTurnAndARoundWithNobodyEndsQuietly()
    {
        (Referee referee, FakeHost host) = Start(0, 1, 2);
        Ticks(referee, Interval);
        referee.Declined(0);
        Assert.Equal("request 1", host.Log[^1]);
        Ticks(referee, Referee.AskTimeoutTicks); // player 1 never replies
        Assert.Equal("request 2", host.Log[^1]);
        referee.Declined(2);
        Assert.Equal(3, host.Log.Count);
        Assert.Equal(Referee.Phase.Idle, referee.State);

        // It tries again sooner than a full interval, and nobody is asked twice in one round.
        Ticks(referee, Referee.RetryTicks > Interval ? Interval : Referee.RetryTicks);
        Assert.Equal(4, host.Log.Count);
    }

    [Fact]
    public void RunningOutOfTimeCountsAsWrong()
    {
        (Referee referee, FakeHost host) = Start(0);
        Ticks(referee, Interval);
        referee.Offered(0, QuizKind.Meaning, "mine:Stone", 0, Good);
        Ticks(referee, 2 * 60 - 1);
        Assert.Equal(2, host.Log.Count);
        Ticks(referee, 1);
        Assert.Equal($"result 0 {Referee.TimedOut} 1", host.Log[^1]);
    }

    [Fact]
    public void IfTheAnswererLeavesTheQuestionIsCancelledAndNobodyIsJudged()
    {
        (Referee referee, FakeHost host) = Start(0, 1);
        Ticks(referee, Interval);
        referee.Offered(0, QuizKind.Meaning, "mine:Stone", 0, Good);
        host.Present.Remove(0);
        Ticks(referee, 1);
        Assert.Equal("cancel", host.Log[^1]);
        referee.Answered(0, 1);
        Assert.DoesNotContain(host.Log, l => l.StartsWith("result"));
    }

    [Fact]
    public void NoQuestionsWhileABossIsAliveOrForTheDead()
    {
        (Referee referee, FakeHost host) = Start(0, 1);
        host.BossAlive = true;
        Ticks(referee, Interval * 3);
        Assert.Empty(host.Log);
        host.BossAlive = false;
        host.Dead.Add(0);
        Ticks(referee, Interval);
        Assert.Equal(new[] { "request 1" }, host.Log);
    }
}

public class WireTests
{
    private static BinaryReader Written(Action<BinaryWriter> write)
    {
        var stream = new MemoryStream();
        var writer = new BinaryWriter(stream);
        write(writer);
        writer.Flush();
        stream.Position = 0;
        return new BinaryReader(stream);
    }

    [Fact]
    public void AQuestionSurvivesTheTrip()
    {
        string[] options = { "挖石头", "wā shítou", "nǚ'ér", "mine stone" };
        var read = Wire.ReadQuestion(Written(w => Wire.WriteQuestion(w, QuizKind.Tone, "word:石头", 7, options)));
        Assert.Equal((QuizKind.Tone, "word:石头", 7), (read.Kind, read.ItemKey, read.Variant));
        Assert.Equal(options, read.Options);
    }

    [Fact]
    public void OverlongTextIsCutAndExtraOptionsAreDroppedButStillRefused()
    {
        string[] options = Enumerable.Range(0, 200).Select(i => "option " + i).ToArray();
        var read = Wire.ReadQuestion(Written(w => Wire.WriteQuestion(w, QuizKind.Meaning, new string('x', 5000), 0, options)));
        Assert.Equal(Wire.MaxText, read.ItemKey.Length);
        Assert.Equal(QuizFacts.MaxOptions + 1, read.Options.Length);
        Assert.Equal(-1, QuizFacts.Check(Sample.Book(), read.Kind, "mine:Stone", 0, read.Options));
    }

    [Fact]
    public void ACutOffMessageThrowsRatherThanInventingAQuestion()
    {
        // The game catches errors from a bad message and drops it.
        BinaryReader reader = Written(w =>
        {
            w.Write((byte)QuizKind.Meaning);
            w.Write("mine:Stone");
            w.Write((byte)0);
            w.Write((byte)3);
            w.Write("only one option");
        });
        Assert.ThrowsAny<IOException>(() => Wire.ReadQuestion(reader));
    }
}
