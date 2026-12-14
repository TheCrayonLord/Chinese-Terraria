using System;
using System.Collections.Generic;

namespace ChineseTerraria.Core;

/// <summary>The phrase list, read from a tab separated file: kind, target, hanzi, pinyin, english.</summary>
public sealed class PhraseBook
{
    private readonly List<Phrase> _all = new();
    private readonly Dictionary<string, Phrase> _byKey = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Phrase> _byHanzi = new(StringComparer.Ordinal);

    public IReadOnlyList<Phrase> All => _all;

    /// <summary>Reads the file. A bad line is skipped and described in <paramref name="problems"/>.</summary>
    public static PhraseBook Parse(string tsv, out List<string> problems)
    {
        var book = new PhraseBook();
        problems = new List<string>();
        string[] lines = tsv.Replace("\r", "").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (i == 0)
                line = line.TrimStart('﻿');
            if (line.Trim().Length == 0 || line.TrimStart().StartsWith('#'))
                continue;

            string[] f = line.Split('\t');
            if (f.Length != 5)
            {
                problems.Add($"line {i + 1}: expected 5 tab separated fields, found {f.Length}");
                continue;
            }
            for (int k = 0; k < f.Length; k++)
                f[k] = f[k].Trim();
            if (Array.Exists(f, s => s.Length == 0))
            {
                problems.Add($"line {i + 1}: an empty field");
                continue;
            }
            if (!Enum.TryParse(f[0], ignoreCase: true, out ActionKind kind) || !Enum.IsDefined(kind) || int.TryParse(f[0], out _))
            {
                problems.Add($"line {i + 1}: unknown action \"{f[0]}\"");
                continue;
            }

            string key = Phrase.MakeKey(kind, f[1]);
            if (book._byKey.ContainsKey(key))
            {
                problems.Add($"line {i + 1}: \"{key}\" is listed twice");
                continue;
            }
            var phrase = new Phrase(key, kind, f[1], f[2], f[3], f[4]);
            book._all.Add(phrase);
            book._byKey[key] = phrase;
            book._byHanzi.TryAdd(phrase.Hanzi, phrase);
        }
        return book;
    }

    public Phrase? Find(ActionKind kind, string target) => ByKey(Phrase.MakeKey(kind, target));

    /// <summary>Finds a phrase by its Chinese text. Used in multiplayer, where another player's question arrives as text.</summary>
    public Phrase? ByHanzi(string hanzi) => _byHanzi.TryGetValue(hanzi, out Phrase? p) ? p : null;

    public Phrase? ByKey(string key) => _byKey.TryGetValue(key, out Phrase? p) ? p : null;
}
