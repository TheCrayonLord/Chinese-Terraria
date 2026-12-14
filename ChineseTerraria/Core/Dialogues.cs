using System;
using System.Collections.Generic;
using System.Linq;

namespace ChineseTerraria.Core;

/// <summary>Something said in a dialogue, by the teacher or the player.</summary>
public sealed record Line(string Name, string Hanzi, string Pinyin, string English);

/// <summary>The teacher says something; one reply fits and the others do not.</summary>
public sealed record Dialogue(Line Ask, Line Right, IReadOnlyList<Line> Wrong)
{
    public string AskClip => "Dialogues/a_" + Ask.Name;
    public string ReplyClip => "Dialogues/r_" + Right.Name;

    /// <summary>How a reply is written as a choice: characters and pinyin, no English.</summary>
    public static string Option(Line reply) => $"{reply.Hanzi}  {reply.Pinyin}";
}

public static class Dialogues
{
    public const int WrongReplies = 3;

    public static List<Dialogue> Parse(string tsv, out List<Line> replies, out List<string> problems)
    {
        var dialogues = new List<Dialogue>();
        var replyList = new List<Line>();
        problems = new List<string>();
        int number = 0;
        foreach (string raw in tsv.Replace("\r", "").Split('\n'))
        {
            number++;
            string line = raw.Trim('﻿', ' ');
            if (line.Length == 0 || line.StartsWith('#'))
                continue;
            string[] f = line.Split('\t').Select(x => x.Trim()).ToArray();
            string where = $"dialogues line {number}";
            if (f.Any(x => x.Length == 0) || f.Length < 2 || !f[1].All(c => c is >= 'a' and <= 'z'))
            {
                problems.Add($"{where}: an empty field, or a name that is not lower-case letters");
            }
            else if (f[0] == "reply" && f.Length == 5)
            {
                if (replyList.Any(r => r.Name == f[1]))
                    problems.Add($"{where}: the reply {f[1]} is given twice");
                else
                    replyList.Add(new Line(f[1], f[2], f[3], f[4]));
            }
            else if (f[0] == "ask" && f.Length == 7)
            {
                Line? right = replyList.FirstOrDefault(r => r.Name == f[5]);
                List<Line?> wrong = f[6].Split(',').Select(n => replyList.FirstOrDefault(r => r.Name == n.Trim())).ToList();
                if (dialogues.Any(d => d.Ask.Name == f[1]))
                    problems.Add($"{where}: the name {f[1]} is used twice");
                else if (right == null || wrong.Any(w => w == null))
                    problems.Add($"{where}: a reply it names is not defined above it");
                else if (wrong.Count != WrongReplies || wrong.Distinct().Count() != WrongReplies || wrong.Contains(right)
                         || wrong.Any(w => w!.Hanzi == right.Hanzi))
                    problems.Add($"{where}: it needs {WrongReplies} different wrong replies, none of them the right one");
                else
                    dialogues.Add(new Dialogue(new Line(f[1], f[2], f[3], f[4]), right, wrong.Select(w => w!).ToList()));
            }
            else
            {
                problems.Add($"{where}: expected a reply line with 5 fields or an ask line with 7");
            }
        }
        replies = replyList;
        return dialogues;
    }

    /// <summary>A dialogue to have now: any but the last one had, when there is a choice.</summary>
    public static Dialogue? Pick(IReadOnlyList<Dialogue> all, string? lastName, Random rng)
    {
        List<Dialogue> fresh = all.Where(d => d.Ask.Name != lastName).ToList();
        if (fresh.Count == 0)
            fresh = all.ToList();
        return fresh.Count == 0 ? null : fresh[rng.Next(fresh.Count)];
    }

    /// <summary>The replies to choose from, in a random order, and which one is right.</summary>
    public static (List<string> Options, int CorrectIndex) Choices(Dialogue dialogue, Random rng)
    {
        List<string> options = dialogue.Wrong.Select(Dialogue.Option).ToList();
        for (int i = options.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (options[i], options[j]) = (options[j], options[i]);
        }
        int correct = rng.Next(options.Count + 1);
        options.Insert(correct, Dialogue.Option(dialogue.Right));
        return (options, correct);
    }

    /// <summary>What the question shows. The reply's English appears only with the result.</summary>
    public static QuizFace Face(Dialogue dialogue) =>
        new("The teacher says this to you. What do you say back?", dialogue.Ask.Hanzi,
            $"{dialogue.Ask.Pinyin}  ·  {dialogue.Ask.English}", Dialogue.Option(dialogue.Right), dialogue.AskClip,
            dialogue.Right.Hanzi, dialogue.Right.Pinyin, dialogue.Right.English);
}
