using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ChineseTerraria.Core;
using Xunit;

namespace ChineseTerraria.Tests;

/// <summary>
/// The whole thing end to end, without the game: several pretend players play a long multiplayer session over
/// the real word and phrase lists. They meet phrases, the referee takes turns asking them, questions and answers
/// travel through the real message format, and some players misbehave, cheat, stall or leave.
/// </summary>
public class SessionTests
{
    private static readonly string Data = AppContext.BaseDirectory;
    private static readonly string ModFolder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../ChineseTerraria"));

    private sealed class Learner
    {
        public Progress Progress = new();
        public Quiz? Offered;
        public double Accuracy;
        public int Asked, Answered;
    }

    private static T OverTheWire<T>(Action<BinaryWriter> write, Func<BinaryReader, T> read)
    {
        var stream = new MemoryStream();
        var writer = new BinaryWriter(stream);
        write(writer);
        writer.Flush();
        stream.Position = 0;
        return read(new BinaryReader(stream));
    }

    [Fact]
    public void ALongMultiplayerSessionRunsCleanly()
    {
        PhraseBook book = PhraseBook.Parse(File.ReadAllText(Path.Combine(Data, "phrases.tsv")), File.ReadAllText(Path.Combine(Data, "words.tsv")), out var problems);
        Assert.Empty(problems);

        var rng = new Random(2026);
        var host = new FakeHost();
        var referee = new Referee(book, host);
        var learners = new Dictionary<int, Learner>
        {
            [0] = new Learner { Accuracy = 0.95 },
            [1] = new Learner { Accuracy = 0.80 },
            [3] = new Learner { Accuracy = 0.60 },
        };
        foreach (int p in learners.Keys)
            host.Present.Add(p);

        const int interval = 20, answerSeconds = 1, totalTicks = 400_000;
        var kindsShown = new HashSet<QuizKind>();
        var optionCounts = new HashSet<int>();
        int shows = 0, results = 0, cancels = 0, forged = 0, timeouts = 0, rightAnswers = 0;
        bool questionOpen = false, forgedPending = false;
        int openAnswerer = -1, openCorrect = -1, answerAtTick = -1;
        var rejoinAt = new Dictionary<int, int>();
        string[] openOptions = Array.Empty<string>();

        for (int tick = 0; tick < totalTicks; tick++)
        {
            // Play: now and then somebody does something the teacher has a phrase for.
            if (tick % 7 == 0)
            {
                Learner someone = learners[learners.Keys.ElementAt(rng.Next(learners.Count))];
                Phrase met = book.All[rng.Next(book.All.Count)];
                someone.Progress.MarkSeen(met.Key);
                foreach (Word w in met.Words)
                    someone.Progress.MarkSeen(w.Key);
            }
            foreach (int back in rejoinAt.Where(r => r.Value == tick).Select(r => r.Key).ToList())
            {
                host.Present.Add(back);
                rejoinAt.Remove(back);
            }
            host.BossAlive = tick % 50_000 > 49_000; // a boss fight now and then

            // The answering player answers after a moment's thought.
            if (questionOpen && tick == answerAtTick)
            {
                Learner l = learners[openAnswerer];
                int pick = rng.NextDouble() < l.Accuracy ? openCorrect : (openCorrect + 1 + rng.Next(openOptions.Length - 1)) % openOptions.Length;
                referee.Answered(openAnswerer, pick);
            }

            referee.Tick(interval, answerSeconds);

            while (host.Outbox.Count > 0)
            {
                var m = host.Outbox.Dequeue();
                switch (m.What)
                {
                    case "request":
                    {
                        Assert.False(questionOpen, "asked a player while a question was open");
                        Assert.False(host.BossAlive, "asked during a boss fight");
                        forgedPending = false;
                        Learner l = learners[m.Player];
                        l.Asked++;
                        double roll = rng.NextDouble();
                        if (roll < 0.05)
                            break; // this player's game never replies
                        Rank rank = l.Progress.Rank;
                        Quiz? quiz = QuizBuilder.Build(book, l.Progress, new QuizSettings(rank), rng);
                        if (quiz == null || roll < 0.10)
                        {
                            referee.Declined(m.Player);
                            break;
                        }
                        l.Offered = quiz;
                        var options = quiz.Options.ToList();
                        QuizKind kind = quiz.Kind;
                        string key = quiz.ItemKey;
                        if (roll < 0.18)
                        {
                            // A cheat: swap the right answer for something else, or ask about a made-up item.
                            forged++;
                            forgedPending = true;
                            if (rng.Next(2) == 0)
                                options[quiz.CorrectIndex] = "the answer I would like";
                            else
                                key = "mine:NoSuchThing";
                        }
                        var sent = OverTheWire(w => Wire.WriteQuestion(w, kind, key, quiz.Variant, options), Wire.ReadQuestion);
                        referee.Offered(m.Player, sent.Kind, sent.ItemKey, sent.Variant, sent.Options);
                        break;
                    }

                    case "show":
                    {
                        Assert.False(forgedPending, "a forged question was shown");
                        Assert.False(questionOpen);
                        shows++;
                        // Every player's game receives it over the wire and must be able to draw it.
                        var got = OverTheWire(w => Wire.WriteQuestion(w, m.Kind, m.Key, m.Variant, m.Options), Wire.ReadQuestion);
                        QuizFace face = QuizFacts.Face(book, got.Kind, got.ItemKey, got.Variant)!;
                        Assert.NotNull(face);
                        Assert.False(string.IsNullOrWhiteSpace(face.Question));
                        Assert.False(string.IsNullOrWhiteSpace(face.RevealHanzi));
                        Assert.Contains(face.Answer, got.Options);
                        Assert.Equal(got.Options.Length, got.Options.Distinct().Count());
                        if (got.Kind is not (QuizKind.Listening or QuizKind.HearTones))
                            Assert.False(string.IsNullOrWhiteSpace(face.Main));
                        if (got.Kind is QuizKind.Meaning or QuizKind.Listening or QuizKind.Sentence && face.Clip != null)
                            Assert.True(File.Exists(Path.Combine(ModFolder, "Sounds", face.Clip + ".ogg")) || got.Kind == QuizKind.Sentence, face.Clip);
                        if (got.Kind is QuizKind.Listening or QuizKind.HearTones)
                            Assert.True(File.Exists(Path.Combine(ModFolder, "Sounds", face.Clip + ".ogg")), "no recording for " + face.Clip);
                        if (face.RevealSyllables != null)
                            Assert.NotNull(Pinyin.Runs(face.RevealPinyin, face.RevealSyllables));

                        Quiz mine = learners[m.Player].Offered!;
                        Assert.Equal((mine.Kind, mine.ItemKey, mine.Variant), (got.Kind, got.ItemKey, got.Variant));
                        Assert.True(learners[m.Player].Progress.HasSeen(got.ItemKey), "asked about something the player never met");

                        kindsShown.Add(got.Kind);
                        optionCounts.Add(got.Options.Length);
                        questionOpen = true;
                        openAnswerer = m.Player;
                        openCorrect = mine.CorrectIndex;
                        openOptions = got.Options;
                        double fate = rng.NextDouble();
                        answerAtTick = fate < 0.08 ? -1 : tick + 1 + rng.Next(40); // sometimes: no answer at all
                        if (fate > 0.97)
                        {
                            // The answering player disconnects.
                            host.Present.Remove(m.Player);
                            rejoinAt[m.Player] = tick + 500;
                            answerAtTick = -1;
                        }
                        break;
                    }

                    case "result":
                    {
                        Assert.True(questionOpen, "a result without a question");
                        Assert.Equal(openAnswerer, m.Player);
                        Assert.Equal(openCorrect, m.B); // the server's idea of the right answer matches the honest client's
                        results++;
                        bool correct = m.A == m.B;
                        if (m.A == Referee.TimedOut)
                            timeouts++;
                        if (correct)
                            rightAnswers++;
                        Learner l = learners[m.Player];
                        l.Answered++;
                        l.Progress.Record(l.Offered!.ItemKey, correct);
                        questionOpen = false;
                        break;
                    }

                    case "cancel":
                        Assert.True(questionOpen, "a cancel without a question");
                        Assert.False(host.Present.Contains(openAnswerer));
                        cancels++;
                        questionOpen = false;
                        break;
                }
            }
        }

        // Every question shown ended exactly once, one way or the other.
        Assert.InRange(shows - results - cancels, 0, 1);
        Assert.True(shows > 2000, $"only {shows} questions in the whole session");
        Assert.True(forged > 100 && timeouts > 50 && cancels > 20, $"forged {forged}, timeouts {timeouts}, cancels {cancels}");
        Assert.True(rightAnswers > shows / 2);

        // Turns were shared fairly.
        int most = learners.Values.Max(l => l.Asked), fewest = learners.Values.Min(l => l.Asked);
        Assert.True(most - fewest <= most / 5, $"turns were uneven: {fewest} to {most}");

        // Every kind of question came up, with three and with four choices, and learning happened.
        // (All but the conversation, which is never a team question.)
        Assert.Equal(Enum.GetValues<QuizKind>().Length - 1, kindsShown.Count);
        Assert.DoesNotContain(QuizKind.Dialogue, kindsShown);
        Assert.Equal(new[] { 3, 4 }, optionCounts.OrderBy(c => c));
        Assert.Equal(Rank.Master, learners[0].Progress.Rank);
        Assert.True(learners[3].Progress.Rank >= Rank.Apprentice, "the weakest player never left Beginner");
        Assert.True(learners[0].Progress.EverMasteredCount > learners[3].Progress.EverMasteredCount);

        // And all of it survives being saved and loaded.
        foreach (Learner l in learners.Values)
        {
            Progress p = l.Progress;
            Progress loaded = Progress.Import(p.Export().ToList(), p.Sequence, p.Streak, p.BestStreak, book);
            Assert.Equal(p.SeenKeys, loaded.SeenKeys);
            Assert.Equal((p.Rank, p.MasteredCount, p.EverMasteredCount, p.Totals), (loaded.Rank, loaded.MasteredCount, loaded.EverMasteredCount, loaded.Totals));
            Assert.Equal(p.Next(_ => true, new Random(5)), loaded.Next(_ => true, new Random(5)));
        }
    }

    /// <summary>A singleplayer learner going through every rank: every question must be well formed.</summary>
    [Fact]
    public void ASingleplayerLearnerSeesOnlyWellFormedQuestionsAtEveryRank()
    {
        PhraseBook book = PhraseBook.Parse(File.ReadAllText(Path.Combine(Data, "phrases.tsv")), File.ReadAllText(Path.Combine(Data, "words.tsv")), out _);
        var rng = new Random(99);
        var progress = new Progress();
        var perRank = new Dictionary<Rank, HashSet<QuizKind>>();
        var itemsAsked = new HashSet<string>();
        for (int quizNumber = 0; quizNumber < 6000; quizNumber++)
        {
            for (int n = 0; n < 2; n++)
            {
                Phrase met = book.All[rng.Next(book.All.Count)];
                progress.MarkSeen(met.Key);
                foreach (Word w in met.Words)
                    progress.MarkSeen(w.Key);
            }
            Rank rank = progress.Rank;
            Quiz quiz = QuizBuilder.Build(book, progress, new QuizSettings(rank), rng)!;
            Assert.NotNull(quiz);
            Assert.Equal(quiz.CorrectIndex, QuizFacts.Check(book, quiz.Kind, quiz.ItemKey, quiz.Variant, quiz.Options));
            Assert.Equal(rank >= Rank.Apprentice ? 4 : 3, quiz.Options.Count);
            Assert.All(quiz.Options, o => Assert.True(o.Length <= Wire.MaxText, "an option too long to send: " + o));
            if (!perRank.TryGetValue(rank, out var kinds))
                perRank[rank] = kinds = new HashSet<QuizKind>();
            kinds.Add(quiz.Kind);
            itemsAsked.Add(quiz.ItemKey);
            progress.Record(quiz.ItemKey, rng.NextDouble() < 0.9);
        }
        Assert.Equal(new[] { QuizKind.Meaning }, perRank[Rank.Beginner]);
        Assert.Equal(4, perRank[Rank.Apprentice].Count);
        Assert.Contains(QuizKind.Measure, perRank[Rank.Apprentice]);
        Assert.Equal(10, perRank[Rank.Scholar].Count);
        Assert.Contains(QuizKind.Character, perRank[Rank.Scholar]);
        Assert.Equal(10, perRank[Rank.Master].Count);
        Assert.Contains(QuizKind.WordOrder, perRank[Rank.Scholar]);
        Assert.Contains(QuizKind.HearTones, perRank[Rank.Scholar]);
        Assert.Contains(itemsAsked, k => k.StartsWith("word:"));
        Assert.True(itemsAsked.Count > 300, $"only {itemsAsked.Count} different items were ever asked about");
    }
}
