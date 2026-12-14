using System;
using System.Collections.Generic;
using System.Linq;

namespace ChineseTerraria.Core;

/// <summary>One question: a phrase and three English meanings, one of them right.</summary>
public sealed record Quiz(string PhraseKey, string Hanzi, string Pinyin, string[] Options, int CorrectIndex);

public static class QuizBuilder
{
    /// <summary>A character needs to have seen this many phrases before the teacher asks anything.</summary>
    public const int MinSeen = 3;
    public const int OptionCount = 3;

    /// <summary>Builds a question about a phrase the player has seen, or null when that is not possible yet.</summary>
    public static Quiz? Build(PhraseBook book, Progress progress, Random rng)
    {
        List<Phrase> seen = progress.SeenKeys.Select(book.ByKey).Where(p => p != null).Select(p => p!).ToList();
        if (seen.Count < MinSeen)
            return null;
        // A stable order, so the same random seed always gives the same question.
        seen.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));

        Phrase asked = PickWeighted(seen, progress, rng);

        // Wrong answers: other meanings, never equal to the right one or to each other.
        List<string> others = book.All.Select(p => p.English)
            .Where(e => !SameMeaning(e, asked.English))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (others.Count < OptionCount - 1)
            return null;

        var options = new List<string>();
        for (int i = 0; i < OptionCount - 1; i++)
        {
            int pick = rng.Next(others.Count);
            options.Add(others[pick]);
            others.RemoveAt(pick);
        }
        int correctIndex = rng.Next(OptionCount);
        options.Insert(correctIndex, asked.English);
        return new Quiz(asked.Key, asked.Hanzi, asked.Pinyin, options.ToArray(), correctIndex);
    }

    private static bool SameMeaning(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>Phrases answered wrong more often than right come up more.</summary>
    private static Phrase PickWeighted(List<Phrase> seen, Progress progress, Random rng)
    {
        var weights = new double[seen.Count];
        double total = 0;
        for (int i = 0; i < seen.Count; i++)
        {
            (int right, int wrong) = progress.Score(seen[i].Key);
            weights[i] = (1.0 + wrong) / (1.0 + right);
            total += weights[i];
        }
        double roll = rng.NextDouble() * total;
        for (int i = 0; i < seen.Count; i++)
        {
            roll -= weights[i];
            if (roll < 0)
                return seen[i];
        }
        return seen[^1];
    }
}
