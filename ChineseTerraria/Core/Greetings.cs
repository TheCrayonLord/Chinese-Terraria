using System;
using System.Collections.Generic;
using System.Linq;

namespace ChineseTerraria.Core;

/// <summary>Something the teacher says when spoken to.</summary>
/// <param name="When">"any", "day" or "night".</param>
public sealed record Greeting(string Name, string When, string Hanzi, string Pinyin, string English)
{
    public string Clip => "Greetings/g_" + Name;
}

public static class Greetings
{
    /// <summary>When a line is said. The first three are greetings; the rest are what she says when a boss falls.</summary>
    public static readonly string[] Times = { "any", "day", "night", Boss, Hardmode, MoonLord, Stock };

    /// <summary>Praise for defeating a boss; for the boss that changes the world; for the last one; and "I have new things to sell".</summary>
    public const string Boss = "boss", Hardmode = "hardmode", MoonLord = "moonlord", Stock = "stock";

    public static List<Greeting> Parse(string tsv, out List<string> problems)
    {
        var list = new List<Greeting>();
        problems = new List<string>();
        int number = 0;
        foreach (string raw in tsv.Replace("\r", "").Split('\n'))
        {
            number++;
            string line = raw.Trim('﻿', ' ');
            if (line.Length == 0 || line.StartsWith('#'))
                continue;
            string[] f = line.Split('\t').Select(x => x.Trim()).ToArray();
            if (f.Length != 5 || f.Any(x => x.Length == 0))
                problems.Add($"greetings line {number}: expected 5 fields");
            else if (!f[0].All(c => c is >= 'a' and <= 'z'))
                problems.Add($"greetings line {number}: the name must be lower-case letters only");
            else if (Array.IndexOf(Times, f[1]) < 0)
                problems.Add($"greetings line {number}: when must be one of {string.Join(", ", Times)}");
            else if (list.Any(g => g.Name == f[0]))
                problems.Add($"greetings line {number}: the name {f[0]} is used twice");
            else
                list.Add(new Greeting(f[0], f[1], f[2], f[3], f[4]));
        }
        return list;
    }

    /// <summary>A greeting that fits the time of day. Null when there are none.</summary>
    public static Greeting? Pick(IReadOnlyList<Greeting> all, bool day, Random rng)
    {
        List<Greeting> fitting = all.Where(g => g.When == "any" || g.When == (day ? "day" : "night")).ToList();
        return fitting.Count == 0 ? null : fitting[rng.Next(fitting.Count)];
    }

    /// <summary>A line said on one occasion (see <see cref="Boss"/> and the others). Null when there are none.</summary>
    public static Greeting? PickFor(IReadOnlyList<Greeting> all, string when, Random rng)
    {
        List<Greeting> fitting = all.Where(g => g.When == when).ToList();
        return fitting.Count == 0 ? null : fitting[rng.Next(fitting.Count)];
    }
}
