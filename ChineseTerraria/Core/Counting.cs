using System;
using System.Collections.Generic;
using System.Linq;

namespace ChineseTerraria.Core;

/// <summary>A phrase with a number in it: 捡三块石头, "pick up three stones".</summary>
public sealed record Counted(string Hanzi, string Pinyin, string English, IReadOnlyList<Word> Words);

/// <summary>Chinese numbers, and phrases that count things with their counter word (measure word).</summary>
public static class Counting
{
    public const int Largest = 9999;

    private static readonly string[] Digits = { "零", "一", "二", "三", "四", "五", "六", "七", "八", "九" };

    /// <summary>
    /// The number in Chinese characters, as said before a counter word: 2 is 两, 12 is 十二, 105 is 一百零五.
    /// Empty when the number is out of range (1 to 9999).
    /// </summary>
    public static string Number(int n)
    {
        if (n < 1 || n > Largest)
            return "";
        if (n == 2)
            return "两";
        int thousands = n / 1000, hundreds = n / 100 % 10, tens = n / 10 % 10, ones = n % 10;
        var s = new System.Text.StringBuilder();
        if (thousands > 0)
            s.Append(thousands == 2 ? "两" : Digits[thousands]).Append('千');
        if (hundreds > 0)
            s.Append(hundreds == 2 && thousands == 0 ? "两" : Digits[hundreds]).Append('百');
        else if (thousands > 0 && (tens > 0 || ones > 0))
            s.Append('零');
        if (tens > 0)
        {
            // Ten to nineteen is just 十, but inside a larger number it is 一十.
            if (tens > 1 || n > 100)
                s.Append(Digits[tens]);
            s.Append('十');
        }
        else if (hundreds > 0 && ones > 0)
        {
            s.Append('零');
        }
        if (ones > 0)
            s.Append(Digits[ones]);
        return s.ToString();
    }

    /// <summary>
    /// The phrase with a number and the thing's counter word between the verb and the thing.
    /// Null when the phrase is not "verb + thing", the thing has no counter word, or the number is out of range.
    /// </summary>
    public static Counted? Make(PhraseBook book, Phrase phrase, int count)
    {
        if (count < 2 || count > Largest || !phrase.HasVerbAndObject || phrase.Object.Measure is not { } measure)
            return null;
        var numerals = new List<Word>();
        foreach (char c in Number(count))
        {
            if (book.WordByHanzi(c.ToString()) is not { } numeral)
                return null;
            numerals.Add(numeral);
        }

        // Pinyin: the number's syllables are written together; a syllable that starts with a vowel gets an apostrophe.
        var number = new System.Text.StringBuilder();
        foreach (Word numeral in numerals)
        {
            if (number.Length > 0 && "aeo".Contains(Pinyin.Plain(numeral.Pinyin)[0]))
                number.Append('\'');
            number.Append(numeral.Pinyin);
        }
        // Tones as they are said: 一 falls before 百 and 千 (yìbǎi, yìqiān). As the last digit, and in 一十, it stays yī.
        string spoken = number.ToString().Replace("yībǎi", "yìbǎi").Replace("yīqiān", "yìqiān");

        var words = new List<Word> { phrase.Verb };
        words.AddRange(numerals);
        words.Add(measure);
        words.Add(phrase.Object);
        return new Counted(
            phrase.Verb.Hanzi + Number(count) + measure.Hanzi + phrase.Object.Hanzi,
            $"{phrase.Verb.Pinyin} {spoken} {measure.Pinyin} {phrase.Object.Pinyin}",
            $"{phrase.English} (x{count})",
            words);
    }
}

/// <summary>Finding things in the dictionary by typing.</summary>
public static class Search
{
    /// <summary>
    /// True when the item matches what was typed: part of its English, its Chinese characters, or its pinyin.
    /// Pinyin can be typed without tone marks and without spaces ("shitou"); v stands for ü.
    /// </summary>
    public static bool Matches(ILearnItem item, string query)
    {
        query = query.Trim().ToLowerInvariant();
        if (query.Length == 0)
            return true;
        if (item.English.ToLowerInvariant().Contains(query) || item.Hanzi.Contains(query))
            return true;
        string typed = Squash(query);
        return typed.Length > 0 && Squash(string.Concat(item.Syllables)).Contains(typed);
    }

    private static string Squash(string pinyin) =>
        new string(Pinyin.Plain(pinyin).ToLowerInvariant().Where(char.IsLetter).ToArray()).Replace('ü', 'v');
}
