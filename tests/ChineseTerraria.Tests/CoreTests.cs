using System;
using System.Collections.Generic;
using System.Linq;
using ChineseTerraria.Core;
using Xunit;

namespace ChineseTerraria.Tests;

public class PhraseBookTests
{
    [Fact]
    public void ParsesAGoodLine()
    {
        PhraseBook book = PhraseBook.Parse("mine\tStone\t挖石头\twā shítou\tmine stone\n", out var problems);
        Assert.Empty(problems);
        Phrase p = Assert.Single(book.All);
        Assert.Equal(new Phrase("mine:Stone", ActionKind.Mine, "Stone", "挖石头", "wā shítou", "mine stone"), p);
        Assert.Same(p, book.Find(ActionKind.Mine, "Stone"));
        Assert.Same(p, book.ByKey("mine:Stone"));
    }

    [Fact]
    public void FindsAPhraseByItsChineseTextAndNamesItsSoundClip()
    {
        PhraseBook book = PhraseBook.Parse("mine\tStone\t挖石头\twā shítou\tmine stone\nplace\tStone\t放石头\tfàng shítou\tplace stone\n", out _);
        Assert.Equal("place:Stone", book.ByHanzi("放石头")!.Key);
        Assert.Null(book.ByHanzi("没有"));
        Assert.Equal("place_Stone", book.ByHanzi("放石头")!.ClipName);
    }

    [Fact]
    public void IgnoresCommentsBlankLinesAndWindowsLineEndings()
    {
        PhraseBook book = PhraseBook.Parse("﻿# header\r\n\r\nkill\tZombie\t杀僵尸\tshā jiāngshī\tkill a zombie\r\n", out var problems);
        Assert.Empty(problems);
        Assert.Single(book.All);
    }

    [Fact]
    public void SkipsABadLineAndKeepsTheRest()
    {
        string tsv = "mine\tStone\t挖石头\twā shítou\n" +          // 4 fields
                     "dance\tStone\t跳舞\ttiàowǔ\tdance\n" +        // unknown action
                     "3\tStone\t跳舞\ttiàowǔ\tdance\n" +            // a number is not an action
                     "mine\tDirt\t\twā tǔ\tdig dirt\n" +            // empty field
                     "mine\tDirt\t挖土\twā tǔ\tdig dirt\n" +
                     "mine\tDirt\t挖土\twā tǔ\tdig dirt again\n";   // duplicate
        PhraseBook book = PhraseBook.Parse(tsv, out var problems);
        Assert.Equal(5, problems.Count);
        Assert.Contains("line 1", problems[0]);
        Assert.Contains("listed twice", problems[4]);
        Assert.Equal("dig dirt", Assert.Single(book.All).English);
    }

    [Fact]
    public void FindIsExactOnKindAndTarget()
    {
        PhraseBook book = PhraseBook.Parse("mine\tStone\t挖石头\twā shítou\tmine stone\n", out _);
        Assert.Null(book.Find(ActionKind.Place, "Stone"));
        Assert.Null(book.Find(ActionKind.Mine, "stone"));
        Assert.Null(book.ByKey("nope"));
    }
}

public class ProgressTests
{
    private static readonly PhraseBook Book = PhraseBook.Parse(
        "mine\tStone\t挖石头\twā shítou\tmine stone\nmine\tDirt\t挖土\twā tǔ\tdig dirt\n", out _);

    [Fact]
    public void TracksSeenAndScores()
    {
        var p = new Progress();
        p.MarkSeen("mine:Stone");
        p.MarkSeen("mine:Stone");
        Assert.Equal(new[] { "mine:Stone" }, p.SeenKeys);
        p.Record("mine:Stone", true);
        p.Record("mine:Stone", false);
        p.Record("mine:Stone", false);
        p.MarkSeen("mine:Stone");                       // seeing it again must not reset the score
        Assert.Equal((1, 2), p.Score("mine:Stone"));
        Assert.Equal((0, 0), p.Score("unknown"));
    }

    [Fact]
    public void ImportDropsPhrasesThatNoLongerExist()
    {
        var rows = new[] { ("mine:Stone", 2, 1), ("mine:Removed", 5, 5), ("mine:Dirt", -4, 0) };
        Progress p = Progress.Import(rows, Book);
        Assert.Equal(new[] { "mine:Dirt", "mine:Stone" }, p.SeenKeys.OrderBy(k => k));
        Assert.Equal((2, 1), p.Score("mine:Stone"));
        Assert.Equal((0, 0), p.Score("mine:Dirt"));
        Assert.Equal(p.Export().OrderBy(r => r.Key), Progress.Import(p.Export(), Book).Export().OrderBy(r => r.Key));
    }
}

public class NarrationThrottleTests
{
    [Fact]
    public void BlocksRepeatsForTwentySeconds()
    {
        var t = new NarrationThrottle();
        Assert.True(t.ShouldNarrate("a", 100));
        Assert.False(t.ShouldNarrate("a", 119));
        Assert.True(t.ShouldNarrate("b", 119));
        Assert.True(t.ShouldNarrate("a", 120));
        Assert.False(t.ShouldNarrate("a", 121));
    }

    [Fact]
    public void AClockThatWentBackwardsDoesNotBlockForever()
    {
        var t = new NarrationThrottle();
        Assert.True(t.ShouldNarrate("a", 5000));
        Assert.True(t.ShouldNarrate("a", 10));          // a new world starts its clock again
    }
}

public class QuizBuilderTests
{
    private static PhraseBook MakeBook(params string[] english)
    {
        string tsv = string.Join("\n", english.Select((e, i) => $"mine\tT{i}\t字{i}\tzi{i}\t{e}"));
        return PhraseBook.Parse(tsv, out _);
    }

    private static Progress SeeAll(PhraseBook book, int count = int.MaxValue)
    {
        var p = new Progress();
        foreach (Phrase phrase in book.All.Take(count))
            p.MarkSeen(phrase.Key);
        return p;
    }

    [Fact]
    public void NoQuizBeforeThreePhrasesAreSeen()
    {
        PhraseBook book = MakeBook("a", "b", "c", "d");
        Assert.Null(QuizBuilder.Build(book, new Progress(), new Random(1)));
        Assert.Null(QuizBuilder.Build(book, SeeAll(book, 2), new Random(1)));
        Assert.NotNull(QuizBuilder.Build(book, SeeAll(book, 3), new Random(1)));
    }

    [Fact]
    public void AQuizHasThreeDistinctOptionsAndTheRightOneIsMarked()
    {
        PhraseBook book = MakeBook("a", "b", "c", "d", "e");
        Progress progress = SeeAll(book, 3);
        for (int seed = 0; seed < 500; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, new Random(seed))!;
            Phrase asked = book.ByKey(quiz.PhraseKey)!;
            Assert.Contains(asked.Key, progress.SeenKeys);
            Assert.Equal(3, quiz.Options.Length);
            Assert.Equal(3, quiz.Options.Distinct().Count());
            Assert.Equal(asked.English, quiz.Options[quiz.CorrectIndex]);
            Assert.Equal(asked.Hanzi, quiz.Hanzi);
            Assert.Equal(asked.Pinyin, quiz.Pinyin);
        }
    }

    [Fact]
    public void APhraseWithTheSameMeaningIsNeverAWrongAnswer()
    {
        PhraseBook book = MakeBook("same", "Same", "same", "x", "y");
        Progress progress = SeeAll(book);
        for (int seed = 0; seed < 500; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, new Random(seed))!;
            Assert.Equal(3, quiz.Options.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }
    }

    [Fact]
    public void NoQuizWhenThereAreTooFewDistinctMeanings()
    {
        PhraseBook book = MakeBook("a", "a", "a", "b");
        Assert.Null(QuizBuilder.Build(book, SeeAll(book, 3), new Random(1)));
    }

    [Fact]
    public void PhrasesAnsweredWrongComeUpMoreOften()
    {
        PhraseBook book = MakeBook("a", "b", "c");
        Progress progress = SeeAll(book);
        for (int i = 0; i < 9; i++)
        {
            progress.Record("mine:T0", false);
            progress.Record("mine:T1", true);
        }
        var counts = new Dictionary<string, int>();
        var rng = new Random(7);
        for (int i = 0; i < 2000; i++)
        {
            string key = QuizBuilder.Build(book, progress, rng)!.PhraseKey;
            counts[key] = counts.GetValueOrDefault(key) + 1;
        }
        Assert.True(counts["mine:T0"] > counts["mine:T2"]);
        Assert.True(counts["mine:T2"] > counts["mine:T1"]);
    }
}

public class TurnOrderTests
{
    [Fact]
    public void GoesRoundTheTable()
    {
        var turns = new TurnOrder();
        int[] players = { 0, 1, 2 };
        Assert.Equal(new int?[] { 0, 1, 2, 0 }, new[] { turns.Next(players), turns.Next(players), turns.Next(players), turns.Next(players) });
    }

    [Fact]
    public void SkipsAPlayerWhoLeftAndHandlesAnEmptyServer()
    {
        var turns = new TurnOrder();
        Assert.Equal(0, turns.Next(new[] { 0, 1, 2 }));
        Assert.Equal(2, turns.Next(new[] { 0, 2 }));
        Assert.Null(turns.Next(Array.Empty<int>()));
        Assert.Equal(5, turns.Next(new[] { 5 }));
        Assert.Equal(5, turns.Next(new[] { 5 }));
    }
}
