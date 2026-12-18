using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ChineseTerraria.Core;
using Xunit;

namespace ChineseTerraria.Tests;

/// <summary>Checks on the real phrase and word lists that ship with the mod.</summary>
public class PhraseDataTests
{
    private static readonly string Phrases = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "phrases.tsv"));
    private static readonly string Words = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "words.tsv"));
    private static readonly string ModFolder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../ChineseTerraria"));

    internal static PhraseBook Book() => PhraseBook.Parse(Phrases, Words, out _);

    private static bool IsChinese(string text) => text.Length > 0 && text.All(c => c >= 0x4E00 && c <= 0x9FFF);

    [Fact]
    public void TheShippedListsLoadWithoutProblems()
    {
        PhraseBook book = PhraseBook.Parse(Phrases, Words, out List<string> problems);
        Assert.Empty(problems);
        Assert.True(book.All.Count >= 400, $"only {book.All.Count} phrases");
        Assert.True(book.Words.Count >= 300, $"only {book.Words.Count} words");
    }

    [Fact]
    public void EveryPhraseAndWordHasChineseCharactersAndPinyinThatMatchesItsSyllables()
    {
        PhraseBook book = Book();
        foreach (ILearnItem item in book.All.Cast<ILearnItem>().Concat(book.Words))
        {
            Assert.True(IsChinese(item.Hanzi), $"{item.Key}: \"{item.Hanzi}\" is not all Chinese characters");
            Assert.True(item.Pinyin.All(c => char.IsLetter(c) || c == ' ' || c == '\''), $"{item.Key}: odd character in pinyin \"{item.Pinyin}\"");
            Assert.Equal(item.Hanzi.Length, item.Syllables.Count);
            Assert.True(Pinyin.Replace(item.Pinyin, item.Syllables, item.Syllables) == item.Pinyin,
                $"{item.Key}: pinyin \"{item.Pinyin}\" is not spelled by its syllables \"{string.Join(" ", item.Syllables)}\"");
            Assert.True(item.English.Length > 0 && item.English.All(c => c >= 32 && c < 127), $"{item.Key}: English \"{item.English}\" is not plain text");
        }
        foreach (Phrase p in book.All)
            Assert.True(p.Pinyin.Any(c => c > 127), $"{p.Key}: pinyin \"{p.Pinyin}\" has no tone marks");
    }

    /// <summary>Mandarin has four tones. Every syllable must carry one of them, or none (the neutral tone).</summary>
    [Fact]
    public void EverySyllableHasOneOfTheFourMandarinTonesOrIsNeutral()
    {
        foreach (Word w in Book().Words)
        {
            foreach (string syllable in w.Syllables)
            {
                int tone = Pinyin.Tone(syllable);
                Assert.InRange(tone, 0, 4);
                if (tone > 0)
                    Assert.True(Pinyin.WithTone(syllable, tone) == syllable, $"{w.Key}: the tone mark in \"{syllable}\" is on the wrong letter");
                Assert.True(Pinyin.Plain(syllable).All(c => (c >= 'a' && c <= 'z') || c == 'ü'), $"{w.Key}: odd letter in \"{syllable}\"");
            }
        }
    }

    [Fact]
    public void NoTwoPhrasesShareAnEnglishMeaningOrTheSameChineseText()
    {
        PhraseBook book = Book();
        Assert.Empty(book.All.GroupBy(p => p.English, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key));
        Assert.Empty(book.All.GroupBy(p => p.Hanzi).Where(g => g.Count() > 1).Select(g => g.Key));
    }

    [Fact]
    public void EveryActionPhraseIsAVerbAndAThingAndCanBecomeEverySentence()
    {
        PhraseBook book = Book();
        foreach (Phrase p in book.All.Where(p => p.Kind != ActionKind.Event))
        {
            Assert.True(p.HasVerbAndObject, $"{p.Key}: \"{p.Hanzi}\" is not one verb and one thing");
            Assert.True(p.Verb.Group == "verb", $"{p.Key}: \"{p.Verb.Hanzi}\" is not listed as a verb");
            Assert.True(Sentences.CanMake(p), $"{p.Key}: no sentence forms for the English verb in \"{p.English}\"");
            for (int f = 0; f < Sentences.Count; f++)
            {
                Sentence s = Sentences.Make(p, f)!;
                Assert.NotNull(book.Segment(s.Hanzi.TrimEnd('!', '?')));
            }
        }
    }

    [Fact]
    public void EveryWordIsUsedSomewhere()
    {
        PhraseBook book = Book();
        var used = book.All.SelectMany(p => p.Words).Select(w => w.Hanzi).ToHashSet();
        Phrase any = book.All.First(p => p.Kind == ActionKind.Mine);
        for (int f = 0; f < Sentences.Count; f++)
        {
            foreach (string g in Sentences.Make(any, f)!.GrammarWords)
            {
                Assert.True(book.WordByHanzi(g) != null, $"the sentence word \"{g}\" is not in the word list");
                used.Add(g);
            }
        }
        // Counter words and numbers are used when things are counted, not in the phrase list itself.
        foreach (Word w in book.Words)
        {
            if (w.Measure != null)
                used.Add(w.Measure.Hanzi);
        }
        Assert.Empty(book.Words.Where(w => !used.Contains(w.Hanzi) && w.Group != "number" && w.Group != "measure").Select(w => w.Hanzi));
        Assert.Empty(book.Words.Where(w => w.Group == "measure" && !used.Contains(w.Hanzi)).Select(w => w.Hanzi));
    }

    /// <summary>Every phrase that can be counted must come out as a sayable counted phrase, for small and large numbers.</summary>
    [Fact]
    public void EveryCountablePhraseCanBeCounted()
    {
        PhraseBook book = Book();
        int counted = 0;
        foreach (Phrase p in book.All.Where(p => p.HasVerbAndObject && p.Object.Measure != null))
        {
            foreach (int n in new[] { 2, 3, 10, 15, 99, 100, 101, 250, 999, 1000, 2022, 9999 })
            {
                Counted c = Counting.Make(book, p, n)!;
                Assert.NotNull(c);
                Assert.StartsWith(p.Verb.Hanzi, c.Hanzi);
                Assert.EndsWith(p.Object.Hanzi, c.Hanzi);
                Assert.Equal(c.Hanzi, string.Concat(c.Words.Select(w => w.Hanzi)));
            }
            counted++;
        }
        Assert.True(counted > 150, $"only {counted} phrases can be counted");
        // Things that are picked up and crafted are the ones that get counted in play.
        var uncounted = book.All.Where(p => p.Kind is ActionKind.Pickup or ActionKind.Craft && p.HasVerbAndObject && p.Object.Measure == null)
            .Select(p => p.Key).ToList();
        Assert.True(uncounted.Count <= 5, "no counter word for: " + string.Join(", ", uncounted));
    }

    /// <summary>The numbers one to ten, hundred and thousand, and a zero, must all be words with recordings.</summary>
    [Fact]
    public void EveryNumberWordExists()
    {
        PhraseBook book = Book();
        foreach (char c in "一两三四五六七八九十百千零")
            Assert.True(book.WordByHanzi(c.ToString()) is { Group: "number" }, $"{c} is not a number word");
    }

    private static readonly string[] Folders = { "Phrases", "Words", "Sentences", "Greetings", "Dialogues" };

    private static List<Dialogue> TeacherDialogues(out List<Line> replies)
    {
        List<Dialogue> dialogues = Dialogues.Parse(File.ReadAllText(Path.Combine(ModFolder, "Data", "dialogues.tsv")), out replies, out var problems);
        Assert.Empty(problems);
        return dialogues;
    }

    private static int Syllables(string pinyin)
    {
        const string vowels = "aeiouü";
        string plain = Pinyin.Plain(pinyin).ToLowerInvariant();
        int count = 0;
        for (int i = 0; i < plain.Length; i++)
        {
            if (vowels.Contains(plain[i]) && (i == 0 || !vowels.Contains(plain[i - 1])))
                count++;
        }
        return count;
    }

    /// <summary>The teacher's path: every goal is a real phrase, used once, and a new character starts at the start.</summary>
    [Fact]
    public void TheGoalPathIsWellFormed()
    {
        PhraseBook book = Book();
        List<GoalStage> path = GoalPath.Parse(File.ReadAllText(Path.Combine(ModFolder, "Data", "goals.tsv")), book, out var problems);
        Assert.Empty(problems);
        Assert.True(path.Count >= 10);
        Assert.All(path, s => Assert.InRange(s.Goals.Count, 3, 6));
        Assert.Equal(path.Count, path.Select(s => s.Title).Distinct().Count());

        var progress = new Progress();
        Assert.Equal(0, GoalPath.Completed(path, progress));
        // Doing the last alternative of everything in stage one finishes it, and only it.
        foreach (Goal goal in path[0].Goals)
        {
            Assert.False(goal.Done(progress));
            progress.MarkSeen(goal.Keys[^1]);
            Assert.True(goal.Done(progress));
            Assert.Equal(goal.Keys[^1], goal.Shown(progress));
        }
        Assert.Equal(1, GoalPath.Completed(path, progress));
        // A later stage done out of order does not count until the ones before it are done.
        foreach (Goal goal in path[2].Goals)
            progress.MarkSeen(goal.Keys[0]);
        Assert.Equal(1, GoalPath.Completed(path, progress));
        Assert.Equal(path[1].Goals[0].Keys[0], path[1].Goals[0].Shown(progress));
        foreach (GoalStage stage in path)
        {
            foreach (Goal goal in stage.Goals)
                progress.MarkSeen(goal.Keys[0]);
        }
        Assert.Equal(path.Count, GoalPath.Completed(path, progress));
    }

    [Fact]
    public void BadGoalLinesAreReported()
    {
        PhraseBook book = Book();
        List<GoalStage> good = GoalPath.Parse("# c\r\nfirst\tFirst\tmine:Dirt\tmine:Copper|mine:Tin\r\n", book, out var none);
        Assert.Empty(none);
        Assert.Equal(new[] { "mine:Copper", "mine:Tin" }, Assert.Single(good).Goals[1].Keys);
        GoalPath.Parse("a\tTitle\n" +                         // nothing to do
                       "b\tTitle\tmine:NoSuchThing\n" +       // not a phrase
                       "c\tTitle\tmine:Dirt\n" +
                       "c\tTitle\tmine:Stone\n" +             // the name again
                       "d\tTitle\tmine:Dirt\n", book, out var problems); // the phrase again
        Assert.Equal(4, problems.Count);
    }

    /// <summary>The conversations: one syllable per character, replies that differ, and choices that work.</summary>
    [Fact]
    public void TheDialoguesAreWellFormed()
    {
        List<Dialogue> dialogues = TeacherDialogues(out List<Line> replies);
        Assert.True(dialogues.Count >= 12);
        foreach (Line line in replies.Concat(dialogues.Select(d => d.Ask)))
        {
            int characters = line.Hanzi.Count(c => c >= 0x4E00 && c <= 0x9FFF);
            // 哪儿 is two characters said as one syllable.
            int expected = characters - (line.Hanzi.Contains("哪儿") ? 1 : 0);
            Assert.True(Syllables(line.Pinyin) == expected, $"{line.Hanzi}: {expected} syllables expected in {line.Pinyin}");
            Assert.DoesNotContain('[', line.Hanzi + line.Pinyin + line.English);
            Assert.True(Dialogue.Option(line).Length <= Wire.MaxText);
        }
        // Every reply is used somewhere, as a right answer or a wrong one.
        Assert.Empty(replies.Where(r => !dialogues.Any(d => d.Right == r || d.Wrong.Contains(r))).Select(r => r.Name));

        var rng = new Random(4);
        string? last = null;
        var met = new HashSet<string>();
        for (int i = 0; i < 400; i++)
        {
            Dialogue d = Dialogues.Pick(dialogues, last, rng)!;
            Assert.NotEqual(last, d.Ask.Name);
            last = d.Ask.Name;
            met.Add(last);
            (List<string> options, int correct) = Dialogues.Choices(d, rng);
            Assert.Equal(4, options.Count);
            Assert.Equal(4, options.Distinct().Count());
            QuizFace face = Dialogues.Face(d);
            Assert.Equal(face.Answer, options[correct]);
            Assert.Equal(d.Right.Hanzi, face.RevealHanzi);
            Assert.Equal(d.Ask.Hanzi, face.Main);
            if (d.Right.Hanzi != d.Ask.Hanzi) // unless the reply is the same words back, its meaning is not given away
                Assert.DoesNotContain(d.Right.English, face.Sub);
        }
        Assert.Equal(dialogues.Count, met.Count);
        Assert.Null(Dialogues.Pick(new List<Dialogue>(), null, rng));
        Assert.Equal(dialogues[0], Dialogues.Pick(new[] { dialogues[0] }, dialogues[0].Ask.Name, rng));
        // The server never accepts a conversation as a team question.
        Assert.Null(QuizFacts.Face(Book(), QuizKind.Dialogue, "dialogue:hello", 0));
    }

    [Fact]
    public void BadDialogueLinesAreReported()
    {
        const string replies = "reply\ta\t你好！\tnǐ hǎo!\tHello!\nreply\tb\t再见！\tzàijiàn!\tBye!\n" +
                               "reply\tc\t谢谢！\txièxie!\tThanks!\nreply\td\t晚安！\twǎn'ān!\tNight!\n";
        Assert.Single(Dialogues.Parse(replies + "ask\thi\t你好！\tnǐ hǎo!\tHello!\ta\tb,c,d\n", out _, out var none));
        Assert.Empty(none);
        Dialogues.Parse(replies +
            "reply\ta\t你好！\tnǐ hǎo!\tHello!\n" +                         // the reply again
            "ask\tone\t你好！\tnǐ hǎo!\tHello!\ta\tb,c\n" +                // too few wrong replies
            "ask\ttwo\t你好！\tnǐ hǎo!\tHello!\ta\ta,b,c\n" +              // the right reply among the wrong
            "ask\tthree\t你好！\tnǐ hǎo!\tHello!\tz\tb,c,d\n" +            // an unknown reply
            "ask\tfour\t你好！\tnǐ hǎo!\tHello!\ta\n" +                     // too few fields
            "say\tfive\t你好！\tnǐ hǎo!\tHello!\n", out _, out var problems); // not a kind of line
        Assert.Equal(6, problems.Count);
    }

    private static List<Greeting> TeacherGreetings()
    {
        List<Greeting> greetings = Greetings.Parse(File.ReadAllText(Path.Combine(ModFolder, "Data", "greetings.tsv")), out var problems);
        Assert.Empty(problems);
        return greetings;
    }

    /// <summary>The teacher's greetings: one pinyin syllable per character, and something to say by day and by night.</summary>
    [Fact]
    public void TheGreetingsAreWellFormed()
    {
        List<Greeting> greetings = TeacherGreetings();
        Assert.True(greetings.Count >= 8);
        Assert.NotNull(Book().Find(ActionKind.Talk, Targets.Teacher));
        const string vowels = "aeiouü";
        foreach (Greeting g in greetings)
        {
            int characters = g.Hanzi.Count(c => c >= 0x4E00 && c <= 0x9FFF);
            Assert.Equal(g.Hanzi.Length - 1, characters); // exactly one punctuation mark, at the end
            // Count syllables as runs of vowels in the toneless pinyin.
            string plain = Pinyin.Plain(g.Pinyin).ToLowerInvariant();
            int syllables = 0;
            for (int i = 0; i < plain.Length; i++)
            {
                if (vowels.Contains(plain[i]) && (i == 0 || !vowels.Contains(plain[i - 1])))
                    syllables++;
            }
            Assert.True(syllables == characters, $"{g.Hanzi}: {characters} characters but {syllables} syllables in {g.Pinyin}");
            Assert.False(g.English.Contains('[') || g.Hanzi.Contains('['));
        }
        var rng = new Random(1);
        for (int i = 0; i < 200; i++)
        {
            Assert.NotEqual("night", Greetings.Pick(greetings, day: true, rng)!.When);
            Assert.NotEqual("day", Greetings.Pick(greetings, day: false, rng)!.When);
        }
        Assert.Null(Greetings.Pick(new List<Greeting>(), true, rng));
        // What she says when a boss falls is never a greeting, and there is a line for each occasion.
        for (int i = 0; i < 200; i++)
            Assert.Contains(Greetings.Pick(greetings, i % 2 == 0, rng)!.When, new[] { "any", "day", "night" });
        foreach (string when in new[] { Greetings.Boss, Greetings.Hardmode, Greetings.MoonLord, Greetings.Stock })
            Assert.Equal(when, Greetings.PickFor(greetings, when, rng)!.When);
        Assert.True(greetings.Count(g => g.When == Greetings.Boss) >= 4);
        Assert.Null(Greetings.PickFor(greetings, "never", rng));
    }

    [Fact]
    public void BadGreetingLinesAreReported()
    {
        List<Greeting> good = Greetings.Parse("\uFEFF# comment\r\nhello\tany\t你好！\tnǐ hǎo!\tHello!\r\n\r\n", out var none);
        Assert.Empty(none);
        Assert.Equal("Greetings/g_hello", Assert.Single(good).Clip);
        Greetings.Parse("hello\tany\t你好！\tnǐ hǎo!\n" +            // too few fields
                        "Hello World\tany\t你好！\tnǐ hǎo!\tHello!\n" + // a bad name
                        "hi\tnoon\t你好！\tnǐ hǎo!\tHello!\n" +         // a bad time
                        "ok\tany\t你好！\tnǐ hǎo!\tHello!\n" +
                        "ok\tday\t你好！\tnǐ hǎo!\tHello!\n", out var problems); // a repeat
        Assert.Equal(4, problems.Count);
    }

    /// <summary>Everything should have a recording, and there should be no recordings left over from removed lines.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void EveryClipExistsAndNoneIsLeftOver(int which)
    {
        PhraseBook book = Book();
        IEnumerable<string> names = which switch
        {
            0 => book.All.Select(p => p.ClipName),
            1 => book.Words.Select(w => w.Clip.Substring("Words/".Length)),
            3 => TeacherGreetings().Select(g => g.Clip.Substring("Greetings/".Length)),
            4 => TeacherDialogues(out List<Line> replies).Select(d => "a_" + d.Ask.Name).Concat(replies.Select(r => "r_" + r.Name)),
            _ => book.All.Where(Sentences.CanMake).Select(p => p.ClipName),
        };
        string folder = Path.Combine(ModFolder, "Sounds", Folders[which]);
        var wanted = names.Select(n => n + ".ogg").OrderBy(n => n, StringComparer.Ordinal).ToList();
        var found = Directory.GetFiles(folder, "*.ogg").Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToList();
        Assert.Equal(wanted, found);
        Assert.All(Directory.GetFiles(folder, "*.ogg"), f => Assert.True(new FileInfo(f).Length > 2000, f + " looks empty"));
    }

    [Fact]
    public void EveryPlaceAndEventTheGameReportsHasAPhrase()
    {
        PhraseBook book = Book();
        Assert.Empty(Targets.Places.Where(t => book.Find(ActionKind.Enter, t) == null));
        Assert.Empty(Targets.Events.Where(t => book.Find(ActionKind.Event, t) == null));
        Assert.Empty(Targets.Mounts.Where(t => book.Find(ActionKind.Ride, t) == null));
        Assert.NotNull(book.Find(ActionKind.Fish, Targets.Any));
        Assert.NotNull(book.Find(ActionKind.Buy, Targets.Any));
        Assert.NotNull(book.Find(ActionKind.Sell, Targets.Any));
    }

    /// <summary>Every target must be a real Terraria id name or one of the mod's own names, or the phrase could never be triggered.</summary>
    [Fact]
    public void EveryTargetIsReal()
    {
        string dll = Path.GetFullPath(Path.Combine(ModFolder, "../.tml/tModLoader/tModLoader.dll"));
        if (!File.Exists(dll))
            return; // tModLoader has not been downloaded (scripts/setup-dev.sh); nothing to check against.

        Assembly tml = Assembly.LoadFrom(dll);
        Type tiles = tml.GetType("Terraria.ID.TileID", true)!, items = tml.GetType("Terraria.ID.ItemID", true)!, npcs = tml.GetType("Terraria.ID.NPCID", true)!,
            mounts = tml.GetType("Terraria.ID.MountID", true)!;
        bool Has(Type ids, string name) => ids.GetField(name, BindingFlags.Public | BindingFlags.Static) is { IsLiteral: true };

        bool Real(Phrase p) => p.Kind switch
        {
            ActionKind.Place when Targets.Calligraphy.Contains(p.Target) => true,
            ActionKind.Mine or ActionKind.Place => Has(tiles, p.Target),
            ActionKind.Craft or ActionKind.Pickup or ActionKind.Use or ActionKind.Wear => Has(items, p.Target),
            ActionKind.Ride => Targets.Mounts.Contains(p.Target) && Has(mounts, p.Target),
            ActionKind.Kill => Has(npcs, p.Target),
            ActionKind.Talk => p.Target == Targets.Teacher || Has(npcs, p.Target),
            ActionKind.Fish or ActionKind.Buy or ActionKind.Sell => p.Target == Targets.Any || Has(items, p.Target),
            ActionKind.Enter => Targets.Places.Contains(p.Target),
            ActionKind.Event => Targets.Events.Contains(p.Target),
            _ => false,
        };
        Assert.Empty(Book().All.Where(p => !Real(p)).Select(p => p.Key));
    }

    [Fact]
    public void TheClipAuditNamesRealRecordingsAndLeavesEnoughToAsk()
    {
        ClipAudit audit = ClipAudit.Parse(File.ReadAllText(Path.Combine(ModFolder, "Data", "clip-audit.tsv")), out var problems);
        Assert.Empty(problems);
        Assert.True(audit.Count > 0);
        foreach (string clip in audit.Listed)
            Assert.True(File.Exists(Path.Combine(ModFolder, "Sounds", clip + ".ogg")), "no such recording: " + clip);

        PhraseBook book = Book();
        // Only short single words are ever silenced; every phrase is still spoken.
        Assert.All(book.All, p => Assert.True(audit.Playable(p.Clip), p.Hanzi));
        Assert.All(book.Words.Where(w => !audit.Playable(w.Clip)), w => Assert.True(w.Syllables.Count <= 2, w.Hanzi));
        Assert.InRange(book.Words.Count(w => !audit.Playable(w.Clip)), 0, 40);

        // Plenty is left for both listening questions.
        var settings = new QuizSettings(Rank.Master, Audit: audit);
        var progress = new Progress();
        foreach (Phrase p in book.All)
            progress.Record(p.Key, true);
        Assert.True(book.All.Count(p => QuizBuilder.KindsFor(p, progress, settings).Contains(QuizKind.Listening)) > 400);
        Assert.True(book.All.Count(p => QuizBuilder.KindsFor(p, progress, settings).Contains(QuizKind.HearTones)) > 150);
    }

    [Fact]
    public void ADoubtfulRecordingIsNotAskedAboutByEar()
    {
        PhraseBook book = Book();
        Phrase stone = book.Find(ActionKind.Mine, "Stone")!;
        var progress = new Progress();
        progress.Record(stone.Key, true);
        ClipAudit Audit(string grade) => ClipAudit.Parse(stone.Clip + "\t" + grade + "\n", out _);

        List<QuizKind> good = QuizBuilder.KindsFor(stone, progress, new QuizSettings(Rank.Master, Audit: ClipAudit.Clean));
        Assert.Contains(QuizKind.Listening, good);
        Assert.Contains(QuizKind.HearTones, good);

        List<QuizKind> tones = QuizBuilder.KindsFor(stone, progress, new QuizSettings(Rank.Master, Audit: Audit("tones")));
        Assert.Contains(QuizKind.Listening, tones);
        Assert.DoesNotContain(QuizKind.HearTones, tones);

        foreach (string grade in new[] { "unclear", "mute" })
        {
            List<QuizKind> kinds = QuizBuilder.KindsFor(stone, progress, new QuizSettings(Rank.Master, Audit: Audit(grade)));
            Assert.DoesNotContain(QuizKind.Listening, kinds);
            Assert.DoesNotContain(QuizKind.HearTones, kinds);
            Assert.Contains(QuizKind.Meaning, kinds);
        }
        Assert.True(Audit("unclear").Playable(stone.Clip));
        Assert.False(Audit("mute").Playable(stone.Clip));

        ClipAudit.Parse("Phrases/x\tloud\nonly-one-field\n# a comment\n", out var problems);
        Assert.Equal(2, problems.Count);
    }
}
