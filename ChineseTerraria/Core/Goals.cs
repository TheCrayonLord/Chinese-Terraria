using System;
using System.Collections.Generic;
using System.Linq;

namespace ChineseTerraria.Core;

/// <summary>One thing to do on the teacher's path. Any of the alternatives counts.</summary>
public sealed record Goal(IReadOnlyList<string> Keys)
{
    public bool Done(Progress progress) => Keys.Any(progress.HasSeen);

    /// <summary>The phrase to show for this goal: the one the learner did, or else the first alternative.</summary>
    public string Shown(Progress progress) => Keys.FirstOrDefault(progress.HasSeen) ?? Keys[0];
}

/// <summary>A step on the teacher's path: a handful of things to do, with a title.</summary>
public sealed record GoalStage(string Name, string Title, IReadOnlyList<Goal> Goals)
{
    public bool Done(Progress progress) => Goals.All(g => g.Done(progress));
    public int DoneCount(Progress progress) => Goals.Count(g => g.Done(progress));
}

/// <summary>The teacher's path: what to try next, in order, so a beginner is not left to chance.</summary>
public static class GoalPath
{
    public static List<GoalStage> Parse(string tsv, PhraseBook book, out List<string> problems)
    {
        var stages = new List<GoalStage>();
        problems = new List<string>();
        var used = new HashSet<string>(StringComparer.Ordinal);
        int number = 0;
        foreach (string raw in tsv.Replace("\r", "").Split('\n'))
        {
            number++;
            string line = raw.Trim('﻿', ' ');
            if (line.Length == 0 || line.StartsWith('#'))
                continue;
            string[] f = line.Split('\t').Select(x => x.Trim()).ToArray();
            if (f.Length < 3 || f.Any(x => x.Length == 0))
            {
                problems.Add($"goals line {number}: expected a name, a title and at least one thing to do");
                continue;
            }
            if (stages.Any(s => s.Name == f[0]))
            {
                problems.Add($"goals line {number}: the name {f[0]} is used twice");
                continue;
            }
            var goals = new List<Goal>();
            bool good = true;
            foreach (string field in f.Skip(2))
            {
                string[] keys = field.Split('|').Select(x => x.Trim()).ToArray();
                foreach (string key in keys)
                {
                    if (book.Item(key) is not Phrase)
                    {
                        problems.Add($"goals line {number}: there is no phrase {key}");
                        good = false;
                    }
                    else if (!used.Add(key))
                    {
                        problems.Add($"goals line {number}: {key} is used twice");
                        good = false;
                    }
                }
                goals.Add(new Goal(keys));
            }
            if (good)
                stages.Add(new GoalStage(f[0], f[1], goals));
        }
        return stages;
    }

    /// <summary>How many stages, counted from the first, are complete without a gap.</summary>
    public static int Completed(IReadOnlyList<GoalStage> stages, Progress progress)
    {
        int done = 0;
        while (done < stages.Count && stages[done].Done(progress))
            done++;
        return done;
    }
}
