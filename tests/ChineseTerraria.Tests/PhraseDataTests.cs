using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ChineseTerraria.Core;
using Xunit;

namespace ChineseTerraria.Tests;

/// <summary>Checks on the real phrase list that ships with the mod.</summary>
public class PhraseDataTests
{
    private static readonly string Tsv = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "phrases.tsv"));

    [Fact]
    public void TheShippedListLoadsWithoutProblems()
    {
        PhraseBook book = PhraseBook.Parse(Tsv, out List<string> problems);
        Assert.Empty(problems);
        Assert.True(book.All.Count >= 150, $"only {book.All.Count} phrases");
        Assert.True(book.All.Select(p => p.English).Distinct(StringComparer.OrdinalIgnoreCase).Count() >= 3);
    }

    [Fact]
    public void EveryPhraseHasChineseCharactersAndToneMarkedPinyin()
    {
        PhraseBook book = PhraseBook.Parse(Tsv, out _);
        foreach (Phrase p in book.All)
        {
            Assert.True(p.Hanzi.All(c => c >= 0x4E00 && c <= 0x9FFF), $"{p.Key}: \"{p.Hanzi}\" is not all Chinese characters");
            Assert.True(p.Pinyin.All(c => char.IsLetter(c) || c == ' ' || c == '\''), $"{p.Key}: odd character in pinyin \"{p.Pinyin}\"");
            Assert.True(p.Pinyin.Any(c => c > 127), $"{p.Key}: pinyin \"{p.Pinyin}\" has no tone marks");
            Assert.True(p.English.All(c => c < 128), $"{p.Key}: English \"{p.English}\" is not plain text");
        }
    }

    [Fact]
    public void NoTwoPhrasesShareAnEnglishMeaning()
    {
        PhraseBook book = PhraseBook.Parse(Tsv, out _);
        var repeated = book.All.GroupBy(p => p.English, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key);
        Assert.Empty(repeated);
    }

    /// <summary>In multiplayer a question is matched to its sound clip by its Chinese text, so that text must be unique.</summary>
    [Fact]
    public void NoTwoPhrasesShareTheSameChineseText()
    {
        PhraseBook book = PhraseBook.Parse(Tsv, out _);
        Assert.Empty(book.All.GroupBy(p => p.Hanzi).Where(g => g.Count() > 1).Select(g => g.Key));
    }

    /// <summary>Every phrase should have a recording, and there should be no recordings left over from removed phrases.</summary>
    [Fact]
    public void EveryPhraseHasASoundClip()
    {
        string folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../ChineseTerraria/Sounds/Phrases"));
        PhraseBook book = PhraseBook.Parse(Tsv, out _);
        var wanted = book.All.Select(p => p.ClipName + ".ogg").OrderBy(n => n, StringComparer.Ordinal).ToList();
        var found = Directory.GetFiles(folder, "*.ogg").Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToList();
        Assert.Equal(wanted, found);
        Assert.All(Directory.GetFiles(folder, "*.ogg"), f => Assert.True(new FileInfo(f).Length > 2000, f + " looks empty"));
    }

    /// <summary>Every target must be a real Terraria id name, or the phrase could never be triggered.</summary>
    [Fact]
    public void EveryTargetIsARealTerrariaId()
    {
        string dll = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../.tml/tModLoader/tModLoader.dll"));
        if (!File.Exists(dll))
            return; // tModLoader has not been downloaded (scripts/setup-dev.sh); nothing to check against.

        Assembly tml = Assembly.LoadFrom(dll);
        var idClass = new Dictionary<ActionKind, Type>
        {
            [ActionKind.Mine] = tml.GetType("Terraria.ID.TileID", true)!,
            [ActionKind.Place] = tml.GetType("Terraria.ID.TileID", true)!,
            [ActionKind.Craft] = tml.GetType("Terraria.ID.ItemID", true)!,
            [ActionKind.Pickup] = tml.GetType("Terraria.ID.ItemID", true)!,
            [ActionKind.Kill] = tml.GetType("Terraria.ID.NPCID", true)!,
        };

        PhraseBook book = PhraseBook.Parse(Tsv, out _);
        var unknown = book.All
            .Where(p => idClass[p.Kind].GetField(p.Target, BindingFlags.Public | BindingFlags.Static) is not { IsLiteral: true })
            .Select(p => p.Key);
        Assert.Empty(unknown);
    }
}
