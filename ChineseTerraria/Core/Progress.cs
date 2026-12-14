using System;
using System.Collections.Generic;
using System.Linq;

namespace ChineseTerraria.Core;

/// <summary>How far a learner has come. Decides which quiz types they get.</summary>
public enum Rank { Beginner, Apprentice, Scholar, Master }

public static class Ranks
{
    public const int ApprenticeAt = 8, ScholarAt = 25, MasterAt = 80;

    public static Rank For(int mastered) =>
        mastered >= MasterAt ? Rank.Master : mastered >= ScholarAt ? Rank.Scholar : mastered >= ApprenticeAt ? Rank.Apprentice : Rank.Beginner;

    /// <summary>How many mastered items the next rank needs, or 0 at the top.</summary>
    public static int NextAt(Rank rank) =>
        rank switch { Rank.Beginner => ApprenticeAt, Rank.Apprentice => ScholarAt, Rank.Scholar => MasterAt, _ => 0 };

    public static (string Hanzi, string Pinyin, string English) Title(Rank rank) => rank switch
    {
        Rank.Apprentice => ("学徒", "xuétú", "Apprentice"),
        Rank.Scholar => ("学者", "xuézhě", "Scholar"),
        Rank.Master => ("大师", "dàshī", "Master"),
        _ => ("初学者", "chūxuézhě", "Beginner"),
    };
}

/// <summary>
/// What one character has met and how well they know it. Saved with the character.
/// Review follows spaced repetition: each right answer moves an item up a box and makes it come back later;
/// a wrong answer sends it back to the start.
/// </summary>
public sealed class Progress
{
    /// <summary>How many not-yet-mastered items are in rotation at once. Newer ones wait their turn.</summary>
    public const int ActiveLimit = 12;
    public const int TopBox = 5;
    /// <summary>An item counts as mastered from this box on (three right answers in a row).</summary>
    public const int MasteredBox = 3;

    // How many quizzes later an item comes back, by the box it has just reached.
    private static readonly int[] Intervals = { 2, 2, 4, 10, 30, 90 };
    /// <summary>A mastered item answered wrong drops to this box: it needs practice again, but not from nothing.</summary>
    private const int SlipBox = 2;

    private sealed class Entry
    {
        public int Right, Wrong, Box, Due;
        public bool EverMastered;
    }

    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly List<string> _order = new();
    private string? _lastAsked;

    /// <summary>Counts the quizzes answered so far. It is the clock that review is scheduled on.</summary>
    public int Sequence { get; private set; }
    /// <summary>Right answers in a row.</summary>
    public int Streak { get; private set; }
    public int BestStreak { get; private set; }

    /// <summary>Everything met so far, oldest first.</summary>
    public IReadOnlyList<string> SeenKeys => _order;

    /// <summary>Records that an item was met. True the first time.</summary>
    public bool MarkSeen(string key)
    {
        if (_entries.ContainsKey(key))
            return false;
        _entries[key] = new Entry();
        _order.Add(key);
        return true;
    }

    public bool HasSeen(string key) => _entries.ContainsKey(key);

    public void Record(string key, bool correct)
    {
        MarkSeen(key);
        Entry e = _entries[key];
        _lastAsked = key;
        Sequence++;
        if (correct)
        {
            e.Right++;
            e.Box = Math.Min(TopBox, e.Box + 1);
            Streak++;
            BestStreak = Math.Max(BestStreak, Streak);
        }
        else
        {
            e.Wrong++;
            e.Box = e.Box >= MasteredBox ? SlipBox : 0;
            Streak = 0;
        }
        e.Due = Sequence + Intervals[e.Box];
        e.EverMastered |= e.Box >= MasteredBox;
    }

    public (int Right, int Wrong) Score(string key) => _entries.TryGetValue(key, out Entry? e) ? (e.Right, e.Wrong) : (0, 0);

    /// <summary>All answers given so far.</summary>
    public (int Right, int Wrong) Totals => (_entries.Values.Sum(e => e.Right), _entries.Values.Sum(e => e.Wrong));

    public int Box(string key) => _entries.TryGetValue(key, out Entry? e) ? e.Box : 0;

    public bool IsMastered(string key) => Box(key) >= MasteredBox;

    public int MasteredCount => _entries.Values.Count(e => e.Box >= MasteredBox);

    /// <summary>How many items have been mastered at some time. Rank follows this, so a slip never takes a rank away.</summary>
    public int EverMasteredCount => _entries.Values.Count(e => e.EverMastered);

    public Rank Rank => Ranks.For(EverMasteredCount);

    /// <summary>
    /// The items known least well, weakest first: the lowest box, then the most wrong answers over right
    /// ones, then the longest since it was met.
    /// </summary>
    public List<string> Weakest(int count, Func<string, bool> eligible) =>
        _order.Where(eligible)
            .Select((key, index) => (key, index, entry: _entries[key]))
            .OrderBy(x => x.entry.Box).ThenByDescending(x => x.entry.Wrong - x.entry.Right).ThenBy(x => x.index)
            .Take(count).Select(x => x.key).ToList();

    /// <summary>
    /// The item to ask about next. Items whose review is due come first, the most overdue before the rest;
    /// when nothing is due, one still being learned, weakest most likely.
    /// </summary>
    public string? Next(Func<string, bool> eligible, Random rng)
    {
        var learning = new List<string>();
        var review = new List<string>();
        foreach (string key in _order)
        {
            if (!eligible(key))
                continue;
            if (_entries[key].Box >= MasteredBox)
                review.Add(key);
            else if (learning.Count < ActiveLimit)
                learning.Add(key);
        }
        if (learning.Count + review.Count == 0)
            return null;

        // Reviews of mastered items take at most every other quiz while there is still something to learn,
        // so that reviewing never crowds out new material.
        List<string> due = learning.Where(k => _entries[k].Due <= Sequence).ToList();
        List<string> dueReview = review.Where(k => _entries[k].Due <= Sequence).ToList();
        if (dueReview.Count > 0 && (learning.Count == 0 || due.Count == 0 || Sequence % 2 == 0))
            due = dueReview;
        if (due.Count > 0)
        {
            int earliest = due.Min(k => _entries[k].Due);
            List<string> first = due.Where(k => _entries[k].Due == earliest).ToList();
            return first[rng.Next(first.Count)];
        }

        // Nothing is due: practise something anyway, but not what was asked a moment ago.
        if (learning.Count + review.Count > 1)
        {
            learning.Remove(_lastAsked!);
            review.Remove(_lastAsked!);
        }
        if (learning.Count == 0)
            return review[rng.Next(review.Count)];

        double total = 0;
        var weights = new double[learning.Count];
        for (int i = 0; i < learning.Count; i++)
        {
            Entry e = _entries[learning[i]];
            total += weights[i] = (1.0 + e.Wrong) / (1.0 + e.Right);
        }
        double roll = rng.NextDouble() * total;
        for (int i = 0; i < learning.Count; i++)
        {
            roll -= weights[i];
            if (roll < 0)
                return learning[i];
        }
        return learning[^1];
    }

    public IEnumerable<(string Key, int Right, int Wrong, int Box, int Due, bool EverMastered)> Export()
    {
        foreach (string key in _order)
        {
            Entry e = _entries[key];
            yield return (key, e.Right, e.Wrong, e.Box, e.Due, e.EverMastered);
        }
    }

    /// <summary>Rebuilds progress from a save. Items that are no longer in the book are dropped.</summary>
    public static Progress Import(IEnumerable<(string Key, int Right, int Wrong, int Box, int Due, bool EverMastered)> rows, int sequence,
        int streak, int bestStreak, PhraseBook book)
    {
        var progress = new Progress
        {
            Sequence = Math.Max(0, sequence),
            Streak = Math.Max(0, streak),
        };
        progress.BestStreak = Math.Max(progress.Streak, bestStreak);
        foreach ((string key, int right, int wrong, int box, int due, bool everMastered) in rows)
        {
            if (key == null || book.Item(key) == null || progress._entries.ContainsKey(key))
                continue;
            progress._entries[key] = new Entry
            {
                Right = Math.Max(0, right),
                Wrong = Math.Max(0, wrong),
                Box = Math.Clamp(box, 0, TopBox),
                Due = Math.Max(0, due),
                EverMastered = everMastered || box >= MasteredBox,
            };
            progress._order.Add(key);
        }
        return progress;
    }
}
