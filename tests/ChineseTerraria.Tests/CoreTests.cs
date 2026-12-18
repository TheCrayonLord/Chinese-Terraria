using System;
using System.Collections.Generic;
using System.Linq;
using ChineseTerraria.Core;
using Xunit;

namespace ChineseTerraria.Tests;

internal static class Sample
{
    public const string Words =
        "挖\twā\twā\tdig; mine\tverb\n" +
        "放\tfàng\tfàng\tplace; put\tverb\n" +
        "杀\tshā\tshā\tkill\tverb\n" +
        "石头\tshítou\tshí tou\tstone\tmine\n" +
        "土\ttǔ\ttǔ\tdirt\tmine\n" +
        "沙子\tshāzi\tshā zi\tsand\tmine\n" +
        "铁矿\ttiěkuàng\ttiě kuàng\tiron ore\tmine\n" +
        "僵尸\tjiāngshī\tjiāng shī\tzombie\tkill\n" +
        "史莱姆\tshǐláimǔ\tshǐ lái mǔ\tslime\tkill\n" +
        "天\ttiān\ttiān\tsky; day\tevent\n" +
        "黑\thēi\thēi\tdark; black\tevent\n" +
        "了\tle\tle\t(marks a change or a finished action)\tgrammar\n";

    public const string Phrases =
        "mine\tStone\t挖石头\twā shítou\tmine stone\n" +
        "mine\tDirt\t挖土\twā tǔ\tdig dirt\n" +
        "mine\tSand\t挖沙子\twā shāzi\tdig sand\n" +
        "mine\tIron\t挖铁矿\twā tiěkuàng\tmine iron ore\n" +
        "place\tStone\t放石头\tfàng shítou\tplace stone\n" +
        "kill\tZombie\t杀僵尸\tshā jiāngshī\tkill a zombie\n" +
        "kill\tBlueSlime\t杀史莱姆\tshā shǐláimǔ\tkill a slime\n" +
        "event\tNight\t天黑了\ttiān hēi le\tnight has fallen\n";

    public static PhraseBook Book()
    {
        PhraseBook book = PhraseBook.Parse(Phrases, Words, out var problems);
        Assert.Empty(problems);
        return book;
    }
}

public class PhraseBookTests
{
    [Fact]
    public void ParsesPhrasesAndSplitsThemIntoWords()
    {
        PhraseBook book = Sample.Book();
        Phrase p = book.Find(ActionKind.Mine, "Stone")!;
        Assert.Equal(("mine:Stone", "挖石头", "wā shítou", "mine stone", "mine"), (p.Key, p.Hanzi, p.Pinyin, p.English, p.Group));
        Assert.Equal(new[] { "挖", "石头" }, p.Words.Select(w => w.Hanzi));
        Assert.Equal(new[] { "wā", "shí", "tou" }, p.Syllables);
        Assert.True(p.HasVerbAndObject);
        Assert.Equal("石头", p.Object.Hanzi);
        Assert.Same(p, book.ByKey("mine:Stone"));
        Assert.Same(p, book.Item("mine:Stone"));
        Assert.Equal("Phrases/mine_Stone", p.Clip);

        Phrase night = book.Find(ActionKind.Event, "Night")!;
        Assert.Equal(3, night.Words.Count);
        Assert.False(night.HasVerbAndObject);
    }

    [Fact]
    public void FindsWordsAndNamesTheirSoundClips()
    {
        PhraseBook book = Sample.Book();
        Word w = book.WordByHanzi("石头")!;
        Assert.Equal("word:石头", w.Key);
        Assert.Same(w, book.Item("word:石头"));
        Assert.Equal("Words/w_77F3_5934", w.Clip);
        Assert.Null(book.Item("word:没有"));
        Assert.Equal("place:Stone", book.ByHanzi("放石头")!.Key);
        Assert.Null(book.ByHanzi("没有"));
    }

    [Fact]
    public void IgnoresCommentsBlankLinesAndWindowsLineEndings()
    {
        PhraseBook book = PhraseBook.Parse("﻿# header\r\n\r\nkill\tZombie\t杀僵尸\tshā jiāngshī\tkill a zombie\r\n",
            "﻿# words\r\n" + Sample.Words.Replace("\n", "\r\n"), out var problems);
        Assert.Empty(problems);
        Assert.Single(book.All);
    }

    [Fact]
    public void SkipsBadLinesAndKeepsTheRest()
    {
        string tsv = "mine\tStone\t挖石头\twā shítou\n" +          // 4 fields
                     "dance\tStone\t挖土\ttiàowǔ\tdance\n" +        // unknown action
                     "3\tStone\t挖土\ttiàowǔ\tdance\n" +            // a number is not an action
                     "mine\tDirt\t\twā tǔ\tdig dirt\n" +            // empty field
                     "mine\tGold\t挖金矿\twā jīnkuàng\tmine gold\n" + // a word that is not in the word list
                     "mine\tDirt\t挖土\twā tǔ\tdig dirt\n" +
                     "mine\tDirt\t挖土\twā tǔ\tdig dirt again\n";   // duplicate
        PhraseBook book = PhraseBook.Parse(tsv, Sample.Words, out var problems);
        Assert.Equal(6, problems.Count);
        Assert.Contains("line 1", problems[0]);
        Assert.Contains("word list", problems[4]);
        Assert.Contains("listed twice", problems[5]);
        Assert.Equal("dig dirt", Assert.Single(book.All).English);
    }

    [Fact]
    public void RejectsAWordWhoseSyllablesDoNotMatchItsCharacters()
    {
        PhraseBook book = PhraseBook.Parse("", "石头\tshítou\tshítou\tstone\tmine\n石头\tshítou\tshí tou\tstone\tmine\n石头\tshítou\tshí tou\tstone\tmine\n", out var problems);
        Assert.Equal(2, problems.Count);
        Assert.Single(book.Words);
    }

    [Fact]
    public void FindIsExactOnKindAndTarget()
    {
        PhraseBook book = Sample.Book();
        Assert.Null(book.Find(ActionKind.Craft, "Stone"));
        Assert.Null(book.Find(ActionKind.Mine, "stone"));
    }
}

public class PinyinTests
{
    [Theory]
    [InlineData("mā", 1)]
    [InlineData("shí", 2)]
    [InlineData("nǚ", 3)]
    [InlineData("kuàng", 4)]
    [InlineData("tou", 0)]
    [InlineData("lü", 0)]
    public void ReadsTheTone(string syllable, int tone) => Assert.Equal(tone, Pinyin.Tone(syllable));

    [Theory]
    [InlineData("shí", "shi")]
    [InlineData("nǚ", "nü")]
    [InlineData("tou", "tou")]
    public void RemovesTheTone(string syllable, string plain) => Assert.Equal(plain, Pinyin.Plain(syllable));

    [Theory]
    [InlineData("ma", 3, "mǎ")]
    [InlineData("shí", 4, "shì")]
    [InlineData("tou", 2, "tóu")]
    [InlineData("gui", 4, "guì")]
    [InlineData("liu", 2, "liú")]
    [InlineData("xue", 3, "xuě")]
    [InlineData("kuàng", 1, "kuāng")]
    [InlineData("nü", 3, "nǚ")]
    [InlineData("lüè", 2, "lüé")]
    [InlineData("jiong", 3, "jiǒng")]
    public void PutsTheToneMarkOnTheRightVowel(string syllable, int tone, string expected) =>
        Assert.Equal(expected, Pinyin.WithTone(syllable, tone));

    [Fact]
    public void CutsPinyinIntoSyllablesWithTheirTones()
    {
        var runs = Pinyin.Runs("wā shítou", new[] { "wā", "shí", "tou" })!;
        Assert.Equal(new[] { ("wā", 1), (" ", 0), ("shí", 2), ("tou", 0) }, runs);
        Assert.Equal("Nǚ'ér", string.Concat(Pinyin.Runs("Nǚ'ér", new[] { "nǚ", "ér" })!.Select(r => r.Text)));
        Assert.Equal(new[] { 3, 0, 2 }, Pinyin.Runs("Nǚ'ér", new[] { "nǚ", "ér" })!.Select(r => r.Tone));
        Assert.Null(Pinyin.Runs("wā shítou", new[] { "wā", "shí" }));
        Assert.Null(Pinyin.Runs("wā", new[] { "fàng" }));
    }

    [Fact]
    public void ReplacesSyllablesKeepingSpacesAndCapitals()
    {
        Assert.Equal("wà shitóu", Pinyin.Replace("wā shítou", new[] { "wā", "shí", "tou" }, new[] { "wà", "shi", "tóu" }));
        Assert.Equal("Nü'er", Pinyin.Replace("Nǚ'ér", new[] { "nǚ", "ér" }, new[] { "nü", "er" }));
        Assert.Null(Pinyin.Replace("wā shítou", new[] { "wā", "shí" }, new[] { "wa", "shi" }));
        Assert.Null(Pinyin.Replace("wā", new[] { "fàng" }, new[] { "fang" }));
    }
}

public class SentenceTests
{
    [Fact]
    public void BuildsSentencesAroundAPhrase()
    {
        Phrase p = Sample.Book().Find(ActionKind.Mine, "Stone")!;
        Sentence past = Sentences.Make(p, Sentences.Past)!;
        Assert.Equal(("我挖了石头", "wǒ wā le shítou", "I mined stone"), (past.Hanzi, past.Pinyin, past.English));
        Assert.Equal(new[] { "我", "了" }, past.GrammarWords);
        Assert.Equal("I am mining stone", Sentences.Make(p, 1)!.English);
        Assert.Equal("我不想挖石头", Sentences.Make(p, 3)!.Hanzi);
        Assert.Equal("Do you want to mine stone?", Sentences.Make(p, 8)!.English);
        Assert.Equal(9, Sentences.Count);
    }

    [Fact]
    public void MakesNoSentenceFromAnEventOrAnUnknownPattern()
    {
        PhraseBook book = Sample.Book();
        Assert.Null(Sentences.Make(book.Find(ActionKind.Event, "Night")!, 0));
        Assert.Null(Sentences.Make(book.Find(ActionKind.Mine, "Stone")!, 99));
        Assert.Null(Sentences.Make(book.Find(ActionKind.Mine, "Stone")!, -1));
    }

    [Fact]
    public void EveryPatternGivesADifferentEnglishSentence()
    {
        Phrase p = Sample.Book().Find(ActionKind.Kill, "Zombie")!;
        var all = Enumerable.Range(0, Sentences.Count).Select(f => Sentences.Make(p, f)!.English).ToList();
        Assert.Equal(all.Count, all.Distinct().Count());
    }
}

public class ProgressTests
{
    [Fact]
    public void RemembersWhatWasSeenInOrder()
    {
        var progress = new Progress();
        Assert.True(progress.MarkSeen("mine:Stone"));
        Assert.False(progress.MarkSeen("mine:Stone"));
        progress.MarkSeen("kill:Zombie");
        Assert.Equal(new[] { "mine:Stone", "kill:Zombie" }, progress.SeenKeys);
    }

    [Fact]
    public void RightAnswersClimbBoxesAndAWrongOneStartsOver()
    {
        var progress = new Progress();
        progress.Record("mine:Stone", true);
        progress.Record("mine:Stone", true);
        Assert.False(progress.IsMastered("mine:Stone"));
        progress.Record("mine:Stone", true);
        Assert.True(progress.IsMastered("mine:Stone"));
        Assert.Equal(1, progress.MasteredCount);
        Assert.Equal(3, progress.Streak);

        progress.Record("mine:Stone", false);
        Assert.Equal(2, progress.Box("mine:Stone")); // a slip on a mastered item is not a fall to the bottom
        Assert.Equal(1, progress.EverMasteredCount);
        Assert.Equal(0, progress.MasteredCount);
        Assert.Equal(0, progress.Streak);
        Assert.Equal(3, progress.BestStreak);
        Assert.Equal((3, 1), progress.Score("mine:Stone"));
        Assert.Equal((3, 1), progress.Totals);
        Assert.Equal(4, progress.Sequence);
    }

    [Fact]
    public void AnItemJustAnsweredIsNotAskedAgainStraightAway()
    {
        var progress = new Progress();
        foreach (string k in new[] { "a", "b", "c" })
            progress.MarkSeen(k);
        var rng = new Random(1);
        string? last = null;
        for (int i = 0; i < 30; i++)
        {
            string next = progress.Next(_ => true, rng)!;
            Assert.NotEqual(last, next);
            progress.Record(next, i % 3 != 0);
            last = next;
        }
    }

    [Fact]
    public void MasteredItemsComeBackLaterAndLessOften()
    {
        var progress = new Progress();
        foreach (string k in new[] { "known", "a", "b", "c" })
            progress.MarkSeen(k);
        for (int i = 0; i < 4; i++)
            progress.Record("known", true); // box 4, due 30 quizzes later
        var rng = new Random(2);
        int askedKnown = 0;
        for (int i = 0; i < 15; i++)
        {
            string next = progress.Next(_ => true, rng)!;
            if (next == "known")
                askedKnown++;
            else
                progress.Record(next, false);
        }
        Assert.Equal(0, askedKnown);
        for (int i = 0; i < 16; i++)
            progress.Record("a", true);
        Assert.Equal("known", progress.Next(k => k == "known", rng));
    }

    [Fact]
    public void OnlyALimitedNumberOfNewItemsAreInRotation()
    {
        var progress = new Progress();
        for (int i = 0; i < 40; i++)
            progress.MarkSeen("k" + i);
        var rng = new Random(3);
        var asked = new HashSet<string>();
        for (int i = 0; i < 200; i++)
        {
            string next = progress.Next(_ => true, rng)!;
            asked.Add(next);
            progress.Record(next, false);
        }
        Assert.Equal(Progress.ActiveLimit, asked.Count);
        Assert.Contains("k0", asked);
        Assert.DoesNotContain("k39", asked);
    }

    /// <summary>A realistic learner, right 85% of the time, must be able to reach the top rank.</summary>
    [Theory]
    [InlineData(0.85, 3000)]
    [InlineData(0.70, 8000)]
    public void AnImperfectLearnerStillReachesMaster(double accuracy, int withinQuizzes)
    {
        var progress = new Progress();
        for (int i = 0; i < 400; i++)
            progress.MarkSeen("k" + i);
        var rng = new Random(7);
        int quizzes = 0;
        while (progress.Rank < Rank.Master && quizzes < withinQuizzes)
        {
            progress.Record(progress.Next(_ => true, rng)!, rng.NextDouble() < accuracy);
            quizzes++;
        }
        Assert.True(progress.Rank == Rank.Master, $"only {progress.EverMasteredCount} mastered after {quizzes} quizzes");
    }

    [Fact]
    public void ARankOnceReachedIsKept()
    {
        var progress = new Progress();
        for (int i = 0; i < Ranks.ApprenticeAt; i++)
        {
            for (int n = 0; n < 3; n++)
                progress.Record("k" + i, true);
        }
        Assert.Equal(Rank.Apprentice, progress.Rank);
        progress.Record("k0", false);
        Assert.Equal(Ranks.ApprenticeAt - 1, progress.MasteredCount);
        Assert.Equal(Rank.Apprentice, progress.Rank);
    }

    [Fact]
    public void NextRespectsTheFilterAndGivesNullWhenNothingFits()
    {
        var progress = new Progress();
        progress.MarkSeen("a");
        Assert.Null(progress.Next(_ => false, new Random(1)));
        Assert.Equal("a", progress.Next(_ => true, new Random(1)));
    }

    [Fact]
    public void RanksFollowTheNumberMastered()
    {
        Assert.Equal(Rank.Beginner, Ranks.For(0));
        Assert.Equal(Rank.Beginner, Ranks.For(7));
        Assert.Equal(Rank.Apprentice, Ranks.For(8));
        Assert.Equal(Rank.Scholar, Ranks.For(25));
        Assert.Equal(Rank.Master, Ranks.For(80));
        Assert.Equal(25, Ranks.NextAt(Rank.Apprentice));
        Assert.Equal(0, Ranks.NextAt(Rank.Master));
    }

    [Fact]
    public void SurvivesSaveAndLoadAndDropsUnknownOrBrokenRows()
    {
        PhraseBook book = Sample.Book();
        var progress = new Progress();
        progress.Record("mine:Stone", true);
        progress.Record("word:石头", true);
        progress.Record("mine:Stone", false);
        progress.MarkSeen("kill:Zombie");

        var rows = progress.Export().ToList();
        rows.Add(("gone:Thing", 5, 5, 2, 9, false));
        rows.Add(("kill:Zombie", 9, 9, 9, 9, true));  // a repeat
        rows.Add(("mine:Dirt", -4, -1, 99, -5, false)); // nonsense numbers
        Progress loaded = Progress.Import(rows, progress.Sequence, progress.Streak, progress.BestStreak, book);

        Assert.Equal(new[] { "mine:Stone", "word:石头", "kill:Zombie", "mine:Dirt" }, loaded.SeenKeys);
        Assert.Equal((1, 1), loaded.Score("mine:Stone"));
        Assert.Equal(1, loaded.Box("word:石头"));
        Assert.Equal((0, 0), loaded.Score("mine:Dirt"));
        Assert.Equal(Progress.TopBox, loaded.Box("mine:Dirt"));
        Assert.Equal(3, loaded.Sequence);
        Assert.Equal(2, loaded.BestStreak);
    }
}

public class NarrationThrottleTests
{
    [Fact]
    public void QuietForTwentySecondsPerPhrase()
    {
        var throttle = new NarrationThrottle();
        Assert.True(throttle.ShouldNarrate("a", 100));
        Assert.False(throttle.ShouldNarrate("a", 110));
        Assert.True(throttle.ShouldNarrate("b", 110));
        Assert.True(throttle.ShouldNarrate("a", 120));
        Assert.True(throttle.ShouldNarrate("a", 5)); // the clock went backwards: a new world
    }
}

public class QuizTests
{
    private static Progress Seen(PhraseBook book, int box = 0, bool words = true)
    {
        var progress = new Progress();
        foreach (Phrase p in book.All)
        {
            progress.MarkSeen(p.Key);
            if (words)
            {
                foreach (Word w in p.Words)
                    progress.MarkSeen(w.Key);
            }
        }
        if (box > 0)
        {
            var rows = progress.Export().Select(r => (r.Key, box, 0, box, 0, false)).ToList();
            progress = Progress.Import(rows, 0, 0, 0, book);
        }
        return progress;
    }

    [Fact]
    public void NoQuizUntilThreeThingsHaveBeenSeen()
    {
        PhraseBook book = Sample.Book();
        var progress = new Progress();
        progress.MarkSeen("mine:Stone");
        progress.MarkSeen("mine:Dirt");
        Assert.Null(QuizBuilder.Build(book, progress, new QuizSettings(Rank.Beginner), new Random(1)));
        progress.MarkSeen("word:挖");
        Assert.Null(QuizBuilder.Build(book, progress, new QuizSettings(Rank.Beginner, Words: false), new Random(1)));
        Assert.NotNull(QuizBuilder.Build(book, progress, new QuizSettings(Rank.Beginner), new Random(1)));
    }

    [Fact]
    public void ABeginnerGetsMeaningQuestionsWithThreeDifferentOptions()
    {
        PhraseBook book = Sample.Book();
        Progress progress = Seen(book);
        for (int seed = 0; seed < 200; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, new QuizSettings(Rank.Beginner), new Random(seed))!;
            Assert.Equal(QuizKind.Meaning, quiz.Kind);
            Assert.Equal(3, quiz.Options.Count);
            Assert.Equal(3, quiz.Options.Distinct().Count());
            Assert.Equal(book.Item(quiz.ItemKey)!.English, quiz.Options[quiz.CorrectIndex]);
            Assert.True(progress.HasSeen(quiz.ItemKey));
        }
    }

    [Fact]
    public void EveryQuestionBuiltPassesTheServerCheckWithTheSameAnswer()
    {
        PhraseBook book = Sample.Book();
        Progress progress = Seen(book, box: 2);
        var kinds = new HashSet<QuizKind>();
        for (int seed = 0; seed < 600; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, new QuizSettings(Rank.Master), new Random(seed))!;
            kinds.Add(quiz.Kind);
            Assert.True(4 == quiz.Options.Count, quiz.Kind + " " + quiz.ItemKey + " " + string.Join("|", quiz.Options));
            Assert.Equal(quiz.Options.Count, quiz.Options.Distinct().Count());
            Assert.Equal(quiz.CorrectIndex, QuizFacts.Check(book, quiz.Kind, quiz.ItemKey, quiz.Variant, quiz.Options));
        }
        Assert.Equal(9, kinds.Count); // every kind but the counter question: this small book has no counter words
        Assert.DoesNotContain(QuizKind.Measure, kinds);
    }

    [Fact]
    public void SettingsSwitchKindsOff()
    {
        PhraseBook book = Sample.Book();
        Progress progress = Seen(book, box: 2);
        for (int seed = 0; seed < 300; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, new QuizSettings(Rank.Master, Words: false, Sentences: false, CanListen: false), new Random(seed))!;
            Assert.IsType<Phrase>(book.Item(quiz.ItemKey));
            Assert.NotEqual(QuizKind.Sentence, quiz.Kind);
            Assert.NotEqual(QuizKind.Listening, quiz.Kind);
        }
    }

    [Fact]
    public void NoListeningQuestionWithoutARecording()
    {
        PhraseBook book = Sample.Book();
        Progress progress = Seen(book, box: 2);
        for (int seed = 0; seed < 300; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, new QuizSettings(Rank.Master, HasClip: clip => clip.StartsWith("Words/")), new Random(seed))!;
            if (quiz.Kind == QuizKind.Listening)
                Assert.IsType<Word>(book.Item(quiz.ItemKey));
        }
    }

    [Fact]
    public void HarderKindsWaitUntilTheItemHasBeenAnsweredRightOnce()
    {
        PhraseBook book = Sample.Book();
        Progress progress = Seen(book);
        for (int seed = 0; seed < 200; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, new QuizSettings(Rank.Master), new Random(seed))!;
            Assert.Contains(quiz.Kind, new[] { QuizKind.Meaning, QuizKind.Reverse, QuizKind.Listening });
        }
    }

    [Fact]
    public void WrongAnswersComeFromTheSameGroupWhenThereAreEnough()
    {
        PhraseBook book = Sample.Book();
        var progress = new Progress();
        progress.MarkSeen("word:石头"); // group "mine" has three other words
        progress.MarkSeen("word:石头x");
        var rows = new[] { ("word:石头", 0, 0, 0, 0, false) };
        progress = Progress.Import(rows, 0, 0, 0, book);
        progress.MarkSeen("word:土");
        progress.MarkSeen("word:沙子");
        var mine = book.Words.Where(w => w.Group == "mine").Select(w => w.English).ToHashSet();
        for (int seed = 0; seed < 100; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, new QuizSettings(Rank.Beginner), new Random(seed))!;
            Assert.All(quiz.Options, o => Assert.Contains(o, mine));
        }
    }

    [Fact]
    public void PinyinQuestionsOfferTheSameSyllablesWithOtherTones()
    {
        PhraseBook book = Sample.Book();
        Progress progress = Seen(book, box: 2);
        int found = 0;
        for (int seed = 0; seed < 400; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, new QuizSettings(Rank.Scholar), new Random(seed))!;
            if (quiz.Kind != QuizKind.Pinyin)
                continue;
            found++;
            ILearnItem item = book.Item(quiz.ItemKey)!;
            Assert.Equal(item.Pinyin, quiz.Options[quiz.CorrectIndex]);
            string plain = string.Concat(item.Syllables.Select(Pinyin.Plain));
            Assert.All(quiz.Options, o => Assert.Equal(plain, string.Concat(o.Where(char.IsLetter).Select(c => Pinyin.Plain(c.ToString())))));
        }
        Assert.True(found > 10);
    }

    [Fact]
    public void ToneQuestionsAskAboutASyllableThatHasATone()
    {
        PhraseBook book = Sample.Book();
        QuizFace face = QuizFacts.Face(book, QuizKind.Tone, "mine:Stone", 1)!;
        Assert.Equal(QuizFacts.ToneOptions[1], face.Answer);
        Assert.Equal("wa shitou", face.Sub);
        Assert.Contains("石 (shi)", face.Question);
        Assert.Null(QuizFacts.Face(book, QuizKind.Tone, "mine:Stone", 2)); // 头 is neutral here
        Assert.Null(QuizFacts.Face(book, QuizKind.Tone, "mine:Stone", 3));
    }

    [Fact]
    public void FacesShowWhatEachKindShould()
    {
        PhraseBook book = Sample.Book();
        QuizFace meaning = QuizFacts.Face(book, QuizKind.Meaning, "word:石头", 0)!;
        Assert.Equal(("石头", "shítou", "stone", "Words/w_77F3_5934"), (meaning.Main, meaning.Sub, meaning.Answer, meaning.Clip));
        QuizFace reverse = QuizFacts.Face(book, QuizKind.Reverse, "mine:Stone", 0)!;
        Assert.Equal(("mine stone", "", "挖石头"), (reverse.Main, reverse.Sub, reverse.Answer));
        QuizFace listening = QuizFacts.Face(book, QuizKind.Listening, "mine:Stone", 0)!;
        Assert.Equal(("", "", "mine stone", "Phrases/mine_Stone"), (listening.Main, listening.Sub, listening.Answer, listening.Clip));
        QuizFace pinyin = QuizFacts.Face(book, QuizKind.Pinyin, "mine:Stone", 0)!;
        Assert.Equal(("挖石头", "", "wā shítou"), (pinyin.Main, pinyin.Sub, pinyin.Answer));
        QuizFace sentence = QuizFacts.Face(book, QuizKind.Sentence, "mine:Stone", 0)!;
        Assert.Equal(("我挖了石头", "I mined stone", "Sentences/mine_Stone"), (sentence.Main, sentence.Answer, sentence.Clip));
        Assert.Null(QuizFacts.Face(book, QuizKind.Sentence, "mine:Stone", 2)!.Clip);
    }

    [Fact]
    public void TheAnswerComesWithItsWordsAndSyllables()
    {
        PhraseBook book = Sample.Book();
        QuizFace phrase = QuizFacts.Face(book, QuizKind.Meaning, "mine:Stone", 0)!;
        Assert.Equal(new[] { "挖", "石头" }, phrase.Parts.Select(w => w.Hanzi));
        Assert.Equal(new[] { "wā", "shí", "tou" }, phrase.RevealSyllables);
        Assert.Empty(QuizFacts.Face(book, QuizKind.Meaning, "word:石头", 0)!.Parts);
        QuizFace sentence = QuizFacts.Face(book, QuizKind.Sentence, "mine:Stone", 0)!;
        Assert.Null(sentence.RevealSyllables); // the sentence adds words of its own
        Assert.Equal(2, sentence.Parts.Count);
    }

    [Fact]
    public void TheServerCheckRejectsMadeUpQuestions()
    {
        PhraseBook book = Sample.Book();
        string[] good = { "dig dirt", "mine stone", "dig sand" };
        Assert.Equal(1, QuizFacts.Check(book, QuizKind.Meaning, "mine:Stone", 0, good));
        Assert.Equal(-1, QuizFacts.Check(book, QuizKind.Meaning, "mine:Nothing", 0, good));
        Assert.Equal(-1, QuizFacts.Check(book, QuizKind.Meaning, "mine:Stone", 1, good));
        Assert.Equal(-1, QuizFacts.Check(book, (QuizKind)42, "mine:Stone", 0, good));
        Assert.Equal(-1, QuizFacts.Check(book, QuizKind.Meaning, "mine:Stone", 0, new[] { "dig dirt", "dig sand", "x" }));        // no right answer
        Assert.Equal(-1, QuizFacts.Check(book, QuizKind.Meaning, "mine:Stone", 0, new[] { "mine stone", "mine stone", "x" }));   // a repeat
        Assert.Equal(-1, QuizFacts.Check(book, QuizKind.Meaning, "mine:Stone", 0, new[] { "mine stone", "x" }));                  // too few
        Assert.Equal(-1, QuizFacts.Check(book, QuizKind.Meaning, "mine:Stone", 0, new[] { "mine stone", "a", "b", "c", "d" }));   // too many
        Assert.Equal(-1, QuizFacts.Check(book, QuizKind.Meaning, "mine:Stone", 0, new[] { "mine stone", " ", "b" }));
        Assert.Equal(-1, QuizFacts.Check(book, QuizKind.Meaning, "mine:Stone", 0, new[] { "mine stone", "[i:1]", "b" }));       // an icon code
        Assert.Equal(-1, QuizFacts.Check(book, QuizKind.Meaning, "mine:Stone", 0, new[] { "mine stone", "a\nb", "b" }));        // a line break
        Assert.Equal(-1, QuizFacts.Check(book, QuizKind.Tone, "mine:Stone", 0, new[] { "a", "b", QuizFacts.ToneOptions[0], "d" }));
        Assert.Equal(0, QuizFacts.Check(book, QuizKind.Tone, "mine:Stone", 0, QuizFacts.ToneOptions));
        Assert.Equal(-1, QuizFacts.Check(book, QuizKind.Sentence, "event:Night", 0, good));
        Assert.Equal(-1, QuizFacts.Check(book, QuizKind.Sentence, "word:石头", 0, good));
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

public class CountingTests
{
    private const string Words =
        "捡\tjiǎn\tjiǎn\tpick up\tverb\n" +
        "骑\tqí\tqí\tride\tverb\n" +
        "石头\tshítou\tshí tou\tstone\tmine\t块\n" +
        "木头\tmùtou\tmù tou\twood\tmine\t根\n" +
        "鱼\tyú\tyú\tfish\tfish\t条\n" +
        "兔子\ttùzi\ttù zi\trabbit\tkill\t只\n" +
        "水\tshuǐ\tshuǐ\twater\tmine\n" +
        "绿鱼\tlǜyú\tlǜ yú\tgreen fish\tfish\t条\n" +
        "块\tkuài\tkuài\t(counter for lumps and pieces)\tmeasure\n" +
        "根\tgēn\tgēn\t(counter for long thin things)\tmeasure\n" +
        "条\ttiáo\ttiáo\t(counter for long bendy things)\tmeasure\n" +
        "只\tzhī\tzhī\t(counter for animals)\tmeasure\n" +
        "个\tgè\tgè\t(general counter)\tmeasure\n" +
        "扇\tshàn\tshàn\t(counter for doors)\tmeasure\n" +
        "辆\tliàng\tliàng\t(counter for vehicles)\tmeasure\n" +
        "双\tshuāng\tshuāng\tpair of\tmeasure\n" +
        "一\tyī\tyī\tone\tnumber\n" +
        "两\tliǎng\tliǎng\ttwo (of something)\tnumber\n" +
        "二\tèr\tèr\ttwo\tnumber\n" +
        "三\tsān\tsān\tthree\tnumber\n" +
        "五\twǔ\twǔ\tfive\tnumber\n" +
        "十\tshí\tshí\tten\tnumber\n" +
        "百\tbǎi\tbǎi\thundred\tnumber\n";

    private const string Phrases =
        "pickup\tStoneBlock\t捡石头\tjiǎn shítou\tpick up stone\n" +
        "pickup\tWood\t捡木头\tjiǎn mùtou\tpick up wood\n" +
        "pickup\tBass\t捡鱼\tjiǎn yú\tpick up a fish\n" +
        "pickup\tNeonTetra\t捡绿鱼\tjiǎn lǜyú\tpick up a green fish\n" +
        "pickup\tWaterBucket\t捡水\tjiǎn shuǐ\tpick up water\n" +
        "ride\tBunny\t骑兔子\tqí tùzi\tride a rabbit\n";

    private static PhraseBook Book()
    {
        PhraseBook book = PhraseBook.Parse(Phrases, Words, out var problems);
        Assert.Empty(problems);
        return book;
    }

    [Theory]
    [InlineData(1, "一")]
    [InlineData(2, "两")]
    [InlineData(3, "三")]
    [InlineData(10, "十")]
    [InlineData(12, "十二")]
    [InlineData(20, "二十")]
    [InlineData(22, "二十二")]
    [InlineData(99, "九十九")]
    [InlineData(100, "一百")]
    [InlineData(101, "一百零一")]
    [InlineData(110, "一百一十")]
    [InlineData(112, "一百一十二")]
    [InlineData(200, "两百")]
    [InlineData(222, "两百二十二")]
    [InlineData(999, "九百九十九")]
    [InlineData(1000, "一千")]
    [InlineData(1001, "一千零一")]
    [InlineData(1010, "一千零一十")]
    [InlineData(1100, "一千一百")]
    [InlineData(2000, "两千")]
    [InlineData(2022, "两千零二十二")]
    [InlineData(9999, "九千九百九十九")]
    [InlineData(0, "")]
    [InlineData(-3, "")]
    [InlineData(10000, "")]
    public void NumbersAreWrittenAsTheyAreSaid(int n, string expected) => Assert.Equal(expected, Counting.Number(n));

    [Fact]
    public void TheCounterWordIsReadFromTheSixthColumn()
    {
        PhraseBook book = Book();
        Assert.Equal("块", book.WordByHanzi("石头")!.Measure!.Hanzi);
        Assert.Null(book.WordByHanzi("水")!.Measure);
        PhraseBook.Parse(Phrases, Words.Replace("\t根\n", "\t棵\n"), out var problems);
        Assert.Contains(problems, p => p.Contains("棵"));
    }

    [Fact]
    public void AStackIsCountedWithItsCounterWord()
    {
        PhraseBook book = Book();
        Counted three = Counting.Make(book, book.Find(ActionKind.Pickup, "StoneBlock")!, 3)!;
        Assert.Equal("捡三块石头", three.Hanzi);
        Assert.Equal("jiǎn sān kuài shítou", three.Pinyin);
        Assert.Equal("pick up stone (x3)", three.English);
        Assert.Equal(new[] { "捡", "三", "块", "石头" }, three.Words.Select(w => w.Hanzi));

        Assert.Equal("捡两根木头", Counting.Make(book, book.Find(ActionKind.Pickup, "Wood")!, 2)!.Hanzi);
        Counted fifteen = Counting.Make(book, book.Find(ActionKind.Pickup, "Bass")!, 15)!;
        Assert.Equal("捡十五条鱼", fifteen.Hanzi);
        Assert.Equal("jiǎn shíwǔ tiáo yú", fifteen.Pinyin);
        Assert.Equal("jiǎn shí'èr tiáo yú", Counting.Make(book, book.Find(ActionKind.Pickup, "Bass")!, 12)!.Pinyin);
    }

    [Fact]
    public void WhatCannotBeCountedIsLeftAlone()
    {
        PhraseBook book = Book();
        Phrase stone = book.Find(ActionKind.Pickup, "StoneBlock")!;
        Assert.Null(Counting.Make(book, stone, 1));
        Assert.Null(Counting.Make(book, stone, 0));
        Assert.Null(Counting.Make(book, stone, 10000));
        Assert.Null(Counting.Make(book, stone, 4));   // 四 is not in this small book
        Assert.Null(Counting.Make(book, book.Find(ActionKind.Pickup, "WaterBucket")!, 3)); // no counter word
    }

    [Fact]
    public void SearchFindsEnglishChineseAndPinyin()
    {
        PhraseBook book = Book();
        Word stone = book.WordByHanzi("石头")!;
        Phrase fish = book.Find(ActionKind.Pickup, "NeonTetra")!;
        Assert.True(Search.Matches(stone, ""));
        Assert.True(Search.Matches(stone, "   "));
        Assert.True(Search.Matches(stone, "STON"));
        Assert.True(Search.Matches(stone, "石"));
        Assert.True(Search.Matches(stone, "shitou"));
        Assert.True(Search.Matches(stone, "shi tou"));
        Assert.True(Search.Matches(stone, "shítou"));
        Assert.True(Search.Matches(stone, " Shi "));
        Assert.False(Search.Matches(stone, "wood"));
        Assert.False(Search.Matches(stone, "木"));
        Assert.True(Search.Matches(fish, "lvyu"));
        Assert.True(Search.Matches(fish, "lüyú"));
        Assert.True(Search.Matches(fish, "green"));
        Assert.True(Search.Matches(fish, "捡绿"));
        Assert.False(Search.Matches(fish, "!!!"));
    }

    [Fact]
    public void TheCounterQuestionAsksForTheRightCounter()
    {
        PhraseBook book = Book();
        QuizFace face = QuizFacts.Face(book, QuizKind.Measure, "word:石头", 0)!;
        Assert.Contains("石头", face.Question);
        Assert.Equal(QuizFacts.MeasureOption(book.WordByHanzi("块")!), face.Answer);
        Assert.Equal("一块石头", face.RevealHanzi);
        Assert.NotNull(Pinyin.Runs(face.RevealPinyin, face.RevealSyllables!));
        Assert.Equal(new[] { "一", "块", "石头" }, face.Parts.Select(w => w.Hanzi));
        Assert.Null(QuizFacts.Face(book, QuizKind.Measure, "word:水", 0));
        Assert.Null(QuizFacts.Face(book, QuizKind.Measure, "word:石头", 1));
        Assert.Null(QuizFacts.Face(book, QuizKind.Measure, "pickup:StoneBlock", 0));

        var seen = new Progress();
        foreach (Word w in book.Words)
            seen.MarkSeen(w.Key);
        var rows = seen.Export().Select(r => (r.Key, 2, 0, 2, 0, false)).ToList();
        Progress progress = Progress.Import(rows, 0, 0, 0, book);
        int asked = 0;
        for (int seed = 0; seed < 400; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, new QuizSettings(Rank.Master), new Random(seed))!;
            Assert.Equal(quiz.CorrectIndex, QuizFacts.Check(book, quiz.Kind, quiz.ItemKey, quiz.Variant, quiz.Options));
            if (quiz.Kind != QuizKind.Measure)
                continue;
            asked++;
            Assert.Equal(4, quiz.Options.Count);
            Assert.DoesNotContain(quiz.Options, o => o.StartsWith("个"));
            Assert.Equal(quiz.Options.Count, quiz.Options.Distinct().Count());
            // 根 and 条 are both for long things, so neither is offered against the other.
            string right = quiz.Options[quiz.CorrectIndex].Substring(0, 1);
            Assert.DoesNotContain(quiz.Options, o => o.Substring(0, 1) != right && QuizFacts.CountersOverlap(right, o.Substring(0, 1)));
        }
        Assert.True(QuizFacts.CountersOverlap("根", "条"));
        Assert.False(QuizFacts.CountersOverlap("根", "扇"));
        Assert.True(asked > 0, "the counter question was never asked");
    }
}

public class CharacterAndLessonTests
{
    [Fact]
    public void TheLookAlikeTableIsSound()
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        var common = System.Text.Encoding.GetEncoding("gb2312", new System.Text.EncoderExceptionFallback(), new System.Text.DecoderExceptionFallback());
        int entries = 0;
        foreach (var (character, alikes) in LookAlikes.All)
        {
            entries++;
            Assert.True(alikes.Length >= 2, $"{character} has fewer than two look-alikes");
            Assert.DoesNotContain(character, alikes);
            Assert.Equal(alikes.Length, alikes.Distinct().Count());
            foreach (char c in alikes)
            {
                Assert.InRange(c, (char)0x4E00, (char)0x9FFF);
                common.GetBytes(c.ToString()); // throws for a character too rare for the game's font
            }
        }
        Assert.True(entries > 400);
        Assert.Equal("", LookAlikes.For('X'));
        Assert.Contains("右头", LookAlikes.Miswritten("石头"));
        Assert.Contains("石买", LookAlikes.Miswritten("石头"));
        Assert.DoesNotContain("石头", LookAlikes.Miswritten("石头"));
        Assert.Empty(LookAlikes.Miswritten(""));
    }

    [Fact]
    public void TheCharacterQuestionOffersLookAlikes()
    {
        PhraseBook book = Sample.Book();
        QuizFace face = QuizFacts.Face(book, QuizKind.Character, "word:石头", 0)!;
        Assert.Equal("stone", face.Main);
        Assert.Equal("shítou", face.Sub);
        Assert.Equal("石头", face.Answer);
        Assert.Null(QuizFacts.Face(book, QuizKind.Character, "mine:Stone", 0)); // words only
        Assert.Null(QuizFacts.Face(book, QuizKind.Character, "word:石头", 1));

        var seen = new Progress();
        foreach (Word w in book.Words)
            seen.MarkSeen(w.Key);
        Progress progress = Progress.Import(seen.Export().Select(r => (r.Key, 2, 0, 2, 0, false)).ToList(), 0, 0, 0, book);
        int asked = 0;
        for (int seed = 0; seed < 400; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, new QuizSettings(Rank.Scholar), new Random(seed))!;
            if (quiz.Kind != QuizKind.Character)
                continue;
            asked++;
            Word word = (Word)book.Item(quiz.ItemKey)!;
            Assert.Equal(word.Hanzi, quiz.Options[quiz.CorrectIndex]);
            Assert.Equal(quiz.CorrectIndex, QuizFacts.Check(book, quiz.Kind, quiz.ItemKey, quiz.Variant, quiz.Options));
            Assert.Equal(quiz.Options.Count, quiz.Options.Distinct().Count());
            Assert.All(quiz.Options, o => Assert.Equal(word.Hanzi.Length, o.Length));
            // Each wrong choice differs from the right one in exactly one character.
            Assert.All(quiz.Options.Where(o => o != word.Hanzi), o => Assert.Equal(1, o.Where((c, i) => c != word.Hanzi[i]).Count()));
        }
        Assert.True(asked > 0, "the character question was never asked");
        // Not before Scholar.
        for (int seed = 0; seed < 200; seed++)
            Assert.NotEqual(QuizKind.Character, QuizBuilder.Build(book, progress, new QuizSettings(Rank.Apprentice), new Random(seed))!.Kind);
    }

    [Fact]
    public void ALessonAsksAboutTheWeakestThings()
    {
        PhraseBook book = Sample.Book();
        var progress = new Progress();
        Assert.Null(Lesson.Plan(book, progress, new QuizSettings(Rank.Beginner)));
        foreach (Phrase p in book.All)
            progress.MarkSeen(p.Key);
        // Know two of them well, and get one wrong repeatedly.
        progress.Record("mine:Stone", true);
        progress.Record("mine:Stone", true);
        progress.Record("mine:Dirt", true);
        progress.Record("kill:Zombie", false);
        progress.Record("kill:Zombie", false);

        List<string> weakest = progress.Weakest(3, _ => true);
        Assert.Equal("kill:Zombie", weakest[0]);
        Assert.DoesNotContain("mine:Stone", weakest);
        Assert.DoesNotContain("mine:Dirt", weakest);
        Assert.Empty(progress.Weakest(3, _ => false));

        Lesson lesson = Lesson.Plan(book, progress, new QuizSettings(Rank.Beginner))!;
        Assert.Equal(Lesson.Length, lesson.Total);
        Assert.Equal("kill:Zombie", lesson.NextKey);
        var rng = new Random(3);
        while (!lesson.Finished)
        {
            Quiz quiz = QuizBuilder.BuildAbout(book, progress, new QuizSettings(Rank.Master), rng, lesson.NextKey!)!;
            Assert.Equal(lesson.NextKey, quiz.ItemKey);
            Assert.Equal(quiz.CorrectIndex, QuizFacts.Check(book, quiz.Kind, quiz.ItemKey, quiz.Variant, quiz.Options));
            lesson.Record(true);
        }
        Assert.Null(lesson.NextKey);
        Assert.Equal(LessonReward.PraiseAndScroll, lesson.Reward);
        lesson.Record(true); // nothing more to record
        Assert.Equal(Lesson.Length, lesson.Asked);
        Assert.Null(QuizBuilder.BuildAbout(book, progress, new QuizSettings(Rank.Master), rng, "mine:NoSuchThing"));
    }

    [Theory]
    [InlineData(5, LessonReward.PraiseAndScroll)]
    [InlineData(4, LessonReward.Praise)]
    [InlineData(3, LessonReward.Encouragement)]
    [InlineData(0, LessonReward.Encouragement)]
    public void TheRewardFollowsTheScore(int right, LessonReward expected)
    {
        var lesson = new Lesson(new[] { "a", "b", "c", "d", "e" });
        for (int i = 0; i < 5; i++)
            lesson.Record(i < right);
        Assert.Equal((right, 5, true), (lesson.Right, lesson.Asked, lesson.Finished));
        Assert.Equal(expected, lesson.Reward);
    }

    [Fact]
    public void AnItemThatCannotBeAskedAboutIsLeftOutUnscored()
    {
        var lesson = new Lesson(new[] { "a", "b", "c" });
        lesson.Record(true);
        lesson.Skip();
        Assert.Equal((2, 1, "c"), (lesson.Total, lesson.Asked, lesson.NextKey));
        lesson.Record(true);
        Assert.True(lesson.Finished);
        Assert.Equal(LessonReward.PraiseAndScroll, lesson.Reward);
        lesson.Skip(); // nothing left to skip
        Assert.Equal(2, lesson.Total);

        var empty = new Lesson(new[] { "a" });
        empty.Skip();
        Assert.True(empty.Finished);
        Assert.Equal(LessonReward.Encouragement, empty.Reward);
    }

    /// <summary>Pairs that are also accepted ways of writing the same word must never be offered as wrong.</summary>
    [Theory]
    [InlineData('做', '作')]
    [InlineData('鱼', '渔')]
    [InlineData('鲨', '沙')]
    [InlineData('砂', '沙')]
    [InlineData('荧', '萤')]
    [InlineData('熔', '溶')]
    [InlineData('你', '您')]
    public void AcceptedSpellingsAreNotLookAlikes(char character, char other) =>
        Assert.DoesNotContain(other, LookAlikes.For(character));

    [Fact]
    public void DaysAreToldApart()
    {
        Assert.Equal(20261214, Lesson.DayNumber(new DateTime(2026, 12, 14, 23, 59, 0)));
        Assert.NotEqual(Lesson.DayNumber(new DateTime(2026, 12, 14)), Lesson.DayNumber(new DateTime(2026, 12, 15)));
        Assert.NotEqual(Lesson.DayNumber(new DateTime(2026, 1, 21)), Lesson.DayNumber(new DateTime(2026, 12, 1)));
    }
}

public class HearTonesTests
{
    [Fact]
    public void TonesAreOnlyAskedByEarWhenTheyAreSaidAsWritten()
    {
        PhraseBook book = PhraseDataTests.Book();
        Assert.True(QuizFacts.CanHearTones(book.Item("mine:Stone")!));
        foreach (ILearnItem item in book.All)
        {
            if (!QuizFacts.CanHearTones(item))
            {
                Assert.Null(QuizFacts.Face(book, QuizKind.HearTones, item.Key, 0));
                continue;
            }
            Assert.DoesNotContain('一', item.Hanzi);
            Assert.DoesNotContain('不', item.Hanzi);
            Assert.InRange(item.Syllables.Count, 2, 4);
            for (int i = 1; i < item.Syllables.Count; i++)
                Assert.False(Pinyin.Tone(item.Syllables[i - 1]) == 3 && Pinyin.Tone(item.Syllables[i]) == 3, item.Hanzi);
            QuizFace face = QuizFacts.Face(book, QuizKind.HearTones, item.Key, 0)!;
            Assert.Equal("", face.Main);
            Assert.Equal("", face.Sub);
            Assert.Equal(item.Pinyin, face.Answer);
            Assert.Equal(item.Clip, face.Clip);
        }
        Assert.InRange(book.All.Count(QuizFacts.CanHearTones), 300, book.All.Count());
    }

    [Fact]
    public void EveryWrongAnswerIsExactlyOneToneOff()
    {
        PhraseBook book = PhraseDataTests.Book();
        var progress = new Progress();
        foreach (ILearnItem item in book.All)
        {
            progress.Record(item.Key, true);
        }
        var settings = new QuizSettings(Rank.Master);
        int asked = 0;
        for (int seed = 0; seed < 4000; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, settings, new Random(seed))!;
            if (quiz.Kind != QuizKind.HearTones)
                continue;
            asked++;
            ILearnItem item = book.Item(quiz.ItemKey)!;
            Assert.Equal(4, quiz.Options.Count);
            Assert.Equal(item.Pinyin, quiz.Options[quiz.CorrectIndex]);
            string plain = Pinyin.Replace(item.Pinyin, item.Syllables, item.Syllables.Select(Pinyin.Plain).ToArray())!;
            foreach (string option in quiz.Options)
            {
                if (option == item.Pinyin)
                    continue;
                // The same letters, and a different mark in exactly one place.
                Assert.Equal(item.Pinyin.Length, option.Length);
                Assert.Equal(1, Enumerable.Range(0, option.Length).Count(i => option[i] != item.Pinyin[i]));
                Assert.Equal(plain.Length, option.Length);
            }
        }
        Assert.True(asked > 100, $"only {asked} tone-listening questions");
    }

    [Fact]
    public void NoToneListeningWithoutSoundOrARecording()
    {
        PhraseBook book = PhraseDataTests.Book();
        ILearnItem stone = book.Item("mine:Stone")!;
        var progress = new Progress();
        progress.Record(stone.Key, true);
        Assert.Contains(QuizKind.HearTones, QuizBuilder.KindsFor(stone, progress, new QuizSettings(Rank.Scholar)));
        Assert.DoesNotContain(QuizKind.HearTones, QuizBuilder.KindsFor(stone, progress, new QuizSettings(Rank.Apprentice)));
        Assert.DoesNotContain(QuizKind.HearTones, QuizBuilder.KindsFor(stone, progress, new QuizSettings(Rank.Scholar, CanListen: false)));
        Assert.DoesNotContain(QuizKind.HearTones, QuizBuilder.KindsFor(stone, progress, new QuizSettings(Rank.Scholar, HasClip: _ => false)));
        Assert.DoesNotContain(QuizKind.HearTones, QuizBuilder.KindsFor(stone, new Progress(), new QuizSettings(Rank.Scholar)));
    }
}

public class VariantTests
{
    [Fact]
    public void EveryLookAlikeEnemyCountsAsOneTheBookTeaches()
    {
        PhraseBook book = PhraseDataTests.Book();
        Assert.Equal("Zombie", Variants.Enemy("BaldZombie"));
        Assert.Equal("DemonEye", Variants.Enemy("SleepyEye"));
        Assert.Null(Variants.Enemy("Zombie"));
        Assert.Null(Variants.Enemy("Nothing"));
        foreach ((string other, string plain) in Variants.Enemies)
        {
            Assert.NotNull(book.Find(ActionKind.Kill, plain));
            // A look-alike with a phrase of its own would never reach the table.
            Assert.Null(book.Find(ActionKind.Kill, other));
            Assert.Null(Variants.Enemy(plain));
        }
    }
}

public class SpokenToneTests
{
    [Fact]
    public void OneAndNotAreWrittenWithTheToneTheyAreSaidWith()
    {
        // 一 is yí before a fourth tone and yì before the others; 不 is bú before a fourth tone.
        PhraseBook book = PhraseDataTests.Book();
        int checkedCount = 0;
        foreach (ILearnItem item in book.All.Cast<ILearnItem>().Concat(book.Words))
        {
            for (int i = 0; i + 1 < item.Syllables.Count && i < item.Hanzi.Length; i++)
            {
                if (item.Hanzi.Length != item.Syllables.Count)
                    break;
                int next = Pinyin.Tone(item.Syllables[i + 1]);
                if (item.Hanzi[i] == '一')
                {
                    Assert.Equal(next == 4 ? 2 : 4, Pinyin.Tone(item.Syllables[i]));
                    checkedCount++;
                }
                else if (item.Hanzi[i] == '不')
                {
                    Assert.Equal(next == 4 ? 2 : 4, Pinyin.Tone(item.Syllables[i]));
                    checkedCount++;
                }
            }
        }
        Assert.True(checkedCount >= 2);
        Assert.Equal("yī", book.WordByHanzi("一")!.Pinyin);   // on its own it keeps its first tone
        Assert.Equal("bù", book.WordByHanzi("不")!.Pinyin);
    }

    [Fact]
    public void CountingSaysOneHundredTheWayItIsSpoken()
    {
        PhraseBook book = PhraseDataTests.Book();
        Phrase stone = book.Find(ActionKind.Pickup, "StoneBlock")!;
        Assert.Equal("jiǎn yìbǎi kuài shítou", Counting.Make(book, stone, 100)!.Pinyin);
        Assert.Equal("jiǎn yìqiān kuài shítou", Counting.Make(book, stone, 1000)!.Pinyin);
        Assert.Equal("jiǎn yìbǎiyīshí kuài shítou", Counting.Make(book, stone, 110)!.Pinyin);
        Assert.Equal("jiǎn èrshíyī kuài shítou", Counting.Make(book, stone, 21)!.Pinyin);
        Assert.Equal("jiǎn liǎngqiānyìbǎi kuài shítou", Counting.Make(book, stone, 2100)!.Pinyin);
    }

    [Fact]
    public void TheCounterAnswerShowsOneWithItsSpokenTone()
    {
        PhraseBook book = PhraseDataTests.Book();
        QuizFace stone = QuizFacts.Face(book, QuizKind.Measure, book.WordByHanzi("石头")!.Key, 0)!;
        Assert.Equal("yí kuài shítou", stone.RevealPinyin);
        Assert.Equal("yí", stone.RevealSyllables![0]);
        Assert.NotNull(Pinyin.Runs(stone.RevealPinyin, stone.RevealSyllables));
        QuizFace tree = QuizFacts.Face(book, QuizKind.Measure, book.WordByHanzi("树")!.Key, 0)!;
        Assert.Equal("yì kē shù", tree.RevealPinyin);
        Assert.Equal("yí", QuizFacts.OneBefore(book.WordByHanzi("个")!));
    }
}

public class WordOrderTests
{
    [Fact]
    public void EveryPatternHasWrongOrdersThatAreTrulyWrong()
    {
        PhraseBook book = Sample.Book();
        Phrase stone = (Phrase)book.Item("mine:Stone")!;
        for (int frame = 0; frame < Sentences.Count; frame++)
        {
            Sentence sentence = Sentences.Make(stone, frame)!;
            IReadOnlyList<string> words = Sentences.WordsInOrder(stone, frame)!;
            // The pieces, put together, are the sentence itself, less its full stop.
            Assert.Equal(sentence.Hanzi.TrimEnd('。', '！', '？', '.', '!', '?'), string.Concat(words));
            string right = Sentences.RightOrder(stone, frame)!;
            List<string> wrong = Sentences.WrongOrders(stone, frame);
            Assert.True(wrong.Count >= 3, "pattern " + frame);
            Assert.DoesNotContain(right, wrong);
            Assert.Equal(wrong.Count, wrong.Distinct().Count());
            foreach (string order in wrong)
            {
                // The same pieces, each once, in another order.
                Assert.Equal(words.OrderBy(w => w, StringComparer.Ordinal),
                    order.Split(Sentences.WordGap).OrderBy(w => w, StringComparer.Ordinal));
            }
        }
        Assert.Null(Sentences.WordsInOrder(stone, Sentences.Count));
        Assert.Null(Sentences.RightOrder(stone, -1));
    }

    [Fact]
    public void TheQuestionShowsTheEnglishAndAsksForTheOrder()
    {
        PhraseBook book = Sample.Book();
        QuizFace face = QuizFacts.Face(book, QuizKind.WordOrder, "mine:Stone", 0)!;
        Phrase stone = (Phrase)book.Item("mine:Stone")!;
        Sentence sentence = Sentences.Make(stone, 0)!;
        Assert.Equal(sentence.English, face.Main);
        Assert.Equal(Sentences.RightOrder(stone, 0), face.Answer);
        Assert.Equal(sentence.Hanzi, face.RevealHanzi);
        Assert.Null(QuizFacts.Face(book, QuizKind.WordOrder, "word:石头", 0));
        Assert.Null(QuizFacts.Face(book, QuizKind.WordOrder, "mine:Stone", Sentences.Count));
    }

    [Fact]
    public void ItIsAskedOnlyWhenSentencesAre()
    {
        PhraseBook book = Sample.Book();
        var progress = new Progress();
        foreach (Phrase p in book.All)
        {
            progress.MarkSeen(p.Key);
            for (int i = 0; i < 4; i++)
                progress.Record(p.Key, true);
        }
        int asked = 0;
        for (int seed = 0; seed < 400; seed++)
        {
            Quiz quiz = QuizBuilder.Build(book, progress, new QuizSettings(Rank.Master), new Random(seed))!;
            if (quiz.Kind != QuizKind.WordOrder)
                continue;
            asked++;
            Assert.Equal(quiz.CorrectIndex, QuizFacts.Check(book, quiz.Kind, quiz.ItemKey, quiz.Variant, quiz.Options));
            Quiz off = QuizBuilder.Build(book, progress, new QuizSettings(Rank.Master, Sentences: false), new Random(seed))!;
            Assert.NotEqual(QuizKind.WordOrder, off.Kind);
        }
        Assert.True(asked > 5, "asked " + asked);
    }
}
