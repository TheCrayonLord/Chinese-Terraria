using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ChineseTerraria.Core;

/// <summary>Small helpers for tone-marked Mandarin pinyin. Mandarin has four tones, plus unstressed "neutral" syllables.</summary>
public static class Pinyin
{
    private const char Macron = '̄', Acute = '́', Caron = '̌', Grave = '̀', Diaeresis = '̈';
    private static readonly char[] Marks = { Macron, Acute, Caron, Grave };

    /// <summary>The tone of one syllable: 1 to 4, or 0 for a neutral (unmarked) syllable.</summary>
    public static int Tone(string syllable)
    {
        foreach (char c in syllable.Normalize(NormalizationForm.FormD))
        {
            int mark = System.Array.IndexOf(Marks, c);
            if (mark >= 0)
                return mark + 1;
        }
        return 0;
    }

    /// <summary>The syllable without its tone mark ("shí" gives "shi"). ü keeps its dots.</summary>
    public static string Plain(string syllable)
    {
        var result = new StringBuilder();
        foreach (char c in syllable.Normalize(NormalizationForm.FormD))
        {
            if (System.Array.IndexOf(Marks, c) < 0)
                result.Append(c);
        }
        return result.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>The syllable with a different tone (1 to 4), the mark placed by the usual spelling rule.</summary>
    public static string WithTone(string syllable, int tone)
    {
        string plain = Plain(syllable).Normalize(NormalizationForm.FormD);
        int at = MarkPosition(plain);
        if (at < 0 || tone < 1 || tone > 4)
            return Plain(syllable);
        // The tone mark goes after the vowel and after its dots, if it has any.
        int insert = at + 1;
        if (insert < plain.Length && plain[insert] == Diaeresis)
            insert++;
        return plain.Insert(insert, Marks[tone - 1].ToString()).Normalize(NormalizationForm.FormC);
    }

    // a or e takes the mark; in "ou" the o does; otherwise the last vowel.
    private static int MarkPosition(string decomposed)
    {
        string lower = decomposed.ToLowerInvariant();
        int a = lower.IndexOf('a');
        if (a >= 0)
            return a;
        int e = lower.IndexOf('e');
        if (e >= 0)
            return e;
        int ou = lower.IndexOf("ou", System.StringComparison.Ordinal);
        if (ou >= 0)
            return ou;
        for (int i = lower.Length - 1; i >= 0; i--)
        {
            if ("iouü".IndexOf(lower[i]) >= 0 || lower[i] == 'u')
                return i;
        }
        return -1;
    }

    /// <summary>
    /// Rewrites pinyin text with other syllables in place of the originals, keeping its spaces and capitals.
    /// Null when the text is not spelled by exactly these syllables.
    /// </summary>
    public static string? Replace(string text, IReadOnlyList<string> syllables, IReadOnlyList<string> replacements)
    {
        var result = new StringBuilder();
        int i = 0;
        for (int s = 0; s < syllables.Count; s++)
        {
            while (i < text.Length && !char.IsLetter(text[i]))
                result.Append(text[i++]);
            string syllable = syllables[s];
            if (i + syllable.Length > text.Length
                || string.Compare(text, i, syllable, 0, syllable.Length, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase) != 0)
                return null;
            string replacement = replacements[s];
            if (char.IsUpper(text[i]) && replacement.Length > 0)
                replacement = char.ToUpperInvariant(replacement[0]) + replacement.Substring(1);
            result.Append(replacement);
            i += syllable.Length;
        }
        result.Append(text, i, text.Length - i);
        for (; i < text.Length; i++)
        {
            if (char.IsLetter(text[i]))
                return null;
        }
        return result.ToString();
    }
}
