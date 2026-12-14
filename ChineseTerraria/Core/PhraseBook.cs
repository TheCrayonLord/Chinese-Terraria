using System;
using System.Collections.Generic;
using System.Linq;

namespace ChineseTerraria.Core;

/// <summary>
/// The word list and the phrase list, read from two tab separated files.
/// words: Chinese, pinyin, syllables, English, group, and optionally a counter word.
/// phrases: action, target, Chinese, pinyin, English.
/// </summary>
public sealed class PhraseBook
{
    private readonly List<Phrase> _all = new();
    private readonly List<Word> _words = new();
    private readonly Dictionary<string, Phrase> _byKey = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Phrase> _byHanzi = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Word> _wordByHanzi = new(StringComparer.Ordinal);
    private int _longestWord = 1;

    public IReadOnlyList<Phrase> All => _all;
    public IReadOnlyList<Word> Words => _words;

    public static PhraseBook Empty => new();

    /// <summary>Reads both files. A bad line is skipped and described in <paramref name="problems"/>.</summary>
    public static PhraseBook Parse(string phrasesTsv, string wordsTsv, out List<string> problems)
    {
        var book = new PhraseBook();
        problems = new List<string>();

        var measures = new List<(int Line, Word Word, string Measure)>();
        foreach ((int line, string[] f) in Rows(wordsTsv, 5, "words", problems, optionalFields: 1))
        {
            string[] syllables = f[2].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (syllables.Length != f[0].Length)
                problems.Add($"words line {line}: \"{f[0]}\" has {f[0].Length} characters but {syllables.Length} syllables");
            else if (!book._wordByHanzi.TryAdd(f[0], new Word(f[0], f[1], syllables, f[3], f[4])))
                problems.Add($"words line {line}: \"{f[0]}\" is listed twice");
            else
            {
                book._words.Add(book._wordByHanzi[f[0]]);
                book._longestWord = Math.Max(book._longestWord, f[0].Length);
                if (f.Length > 5)
                    measures.Add((line, book._wordByHanzi[f[0]], f[5]));
            }
        }
        foreach ((int line, Word word, string measure) in measures)
        {
            if (book._wordByHanzi.TryGetValue(measure, out Word? counter))
                word.Measure = counter;
            else
                problems.Add($"words line {line}: the counter word \"{measure}\" of \"{word.Hanzi}\" is not in the word list");
        }

        foreach ((int line, string[] f) in Rows(phrasesTsv, 5, "phrases", problems))
        {
            if (!Enum.TryParse(f[0], ignoreCase: true, out ActionKind kind) || !Enum.IsDefined(kind) || int.TryParse(f[0], out _))
            {
                problems.Add($"phrases line {line}: unknown action \"{f[0]}\"");
                continue;
            }
            string key = Phrase.MakeKey(kind, f[1]);
            if (book._byKey.ContainsKey(key))
            {
                problems.Add($"phrases line {line}: \"{key}\" is listed twice");
                continue;
            }
            List<Word>? words = book.Segment(f[2]);
            if (words == null)
            {
                problems.Add($"phrases line {line}: \"{f[2]}\" uses a word that is not in the word list");
                continue;
            }
            var phrase = new Phrase(kind, f[1], f[2], f[3], f[4], words);
            book._all.Add(phrase);
            book._byKey[key] = phrase;
            book._byHanzi.TryAdd(phrase.Hanzi, phrase);
        }
        return book;
    }

    private static IEnumerable<(int Line, string[] Fields)> Rows(string tsv, int fieldCount, string file, List<string> problems,
        int optionalFields = 0)
    {
        string[] lines = tsv.Replace("\r", "").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = i == 0 ? lines[i].TrimStart('﻿') : lines[i];
            if (line.Trim().Length == 0 || line.TrimStart().StartsWith('#'))
                continue;
            string[] f = line.Split('\t');
            if (f.Length < fieldCount || f.Length > fieldCount + optionalFields)
            {
                problems.Add($"{file} line {i + 1}: expected {fieldCount} tab separated fields, found {f.Length}");
                continue;
            }
            for (int k = 0; k < f.Length; k++)
                f[k] = f[k].Trim();
            if (Array.Exists(f, s => s.Length == 0))
            {
                problems.Add($"{file} line {i + 1}: an empty field");
                continue;
            }
            yield return (i + 1, f);
        }
    }

    /// <summary>Splits Chinese text into known words, longest first. Null when some part is not a known word.</summary>
    public List<Word>? Segment(string hanzi)
    {
        var result = new List<Word>();
        int i = 0;
        while (i < hanzi.Length)
        {
            Word? found = null;
            for (int n = Math.Min(_longestWord, hanzi.Length - i); n > 0 && found == null; n--)
                _wordByHanzi.TryGetValue(hanzi.Substring(i, n), out found);
            if (found == null)
                return null;
            result.Add(found);
            i += found.Hanzi.Length;
        }
        return result.Count > 0 ? result : null;
    }

    public Phrase? Find(ActionKind kind, string target) => ByKey(Phrase.MakeKey(kind, target));

    public Phrase? ByKey(string key) => _byKey.TryGetValue(key, out Phrase? p) ? p : null;

    /// <summary>Finds a phrase by its Chinese text.</summary>
    public Phrase? ByHanzi(string hanzi) => _byHanzi.TryGetValue(hanzi, out Phrase? p) ? p : null;

    public Word? WordByHanzi(string hanzi) => _wordByHanzi.TryGetValue(hanzi, out Word? w) ? w : null;

    /// <summary>A phrase or a word by its key ("mine:Stone", "word:石头").</summary>
    public ILearnItem? Item(string key)
    {
        if (key.StartsWith("word:", StringComparison.Ordinal))
            return WordByHanzi(key.Substring(5));
        return ByKey(key);
    }
}
