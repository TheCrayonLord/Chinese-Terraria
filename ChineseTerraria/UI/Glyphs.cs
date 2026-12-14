using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ReLogic.Graphics;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ChineseTerraria.UI;

/// <summary>
/// Makes text safe for the game's font. Terraria's font has Chinese characters, but may lack some pinyin tone
/// letters (the third tone, as in ǎ, and toned ü). A missing letter is swapped for the closest one the font has.
/// </summary>
public static class Glyphs
{
    private static readonly Dictionary<char, char> Closest = new()
    {
        // Third tone: the breve looks almost the same as the caron.
        ['ǎ'] = 'ă', ['ě'] = 'ĕ', ['ǐ'] = 'ĭ', ['ǒ'] = 'ŏ', ['ǔ'] = 'ŭ',
        ['Ǎ'] = 'Ă', ['Ě'] = 'Ĕ', ['Ǐ'] = 'Ĭ', ['Ǒ'] = 'Ŏ', ['Ǔ'] = 'Ŭ',
        // Toned ü loses its tone mark but stays ü.
        ['ǖ'] = 'ü', ['ǘ'] = 'ü', ['ǚ'] = 'ü', ['ǜ'] = 'ü',
    };

    private static readonly Dictionary<string, string> Cache = new();
    private static readonly HashSet<char> Reported = new();

    public static string Fit(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;
        if (Cache.TryGetValue(text, out string? fitted))
            return fitted;

        DynamicSpriteFont font = FontAssets.MouseText.Value;
        var result = new StringBuilder(text.Length);
        foreach (char c in text)
            result.Append(font.IsCharacterSupported(c) ? c : Replace(c, font));
        fitted = result.ToString();
        if (Cache.Count < 4096)
            Cache[text] = fitted;
        return fitted;
    }

    private static char Replace(char c, DynamicSpriteFont font)
    {
        char replacement = c;
        if (Closest.TryGetValue(c, out char close) && font.IsCharacterSupported(close))
        {
            replacement = close;
        }
        else
        {
            // Last resort: the plain letter without its mark.
            foreach (char part in c.ToString().Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(part) != UnicodeCategory.NonSpacingMark && font.IsCharacterSupported(part))
                {
                    replacement = part;
                    break;
                }
            }
        }

        if (Reported.Add(c))
            ModContent.GetInstance<ChineseTerraria>().Logger.Info($"The game font has no '{c}' (U+{(int)c:X4}); showing '{replacement}' instead.");
        return replacement;
    }
}
