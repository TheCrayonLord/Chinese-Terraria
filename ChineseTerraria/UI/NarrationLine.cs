using System.Linq;
using ChineseTerraria.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ChineseTerraria.UI;

/// <summary>The teacher naming what the player just did, near the bottom of the screen.</summary>
public static class NarrationLine
{
    private const int ShownTicks = 60 * 4;
    private const int WithWordsTicks = 60 * 6;
    private const int FadeTicks = 30;

    private static string _text = "";
    private static string _words = "";
    private static int _ticksLeft;

    /// <param name="withWords">Also show the phrase word by word, for a phrase met for the first time.</param>
    /// <param name="hideEnglish">Leave the English out, for a learner who wants to recall it themselves.</param>
    public static void Show(Phrase phrase, bool withWords, bool hideEnglish = false)
    {
        _text = $"{phrase.Hanzi}  ·  {Glyphs.Fit(phrase.Pinyin)}" + (hideEnglish ? "" : $"  ·  {phrase.English}");
        _words = withWords && phrase.Words.Count > 1
            ? string.Join("   +   ", phrase.Words.Select(w => $"{w.Hanzi} {Glyphs.Fit(w.Pinyin)}: {w.English}"))
            : "";
        _ticksLeft = _words.Length > 0 ? WithWordsTicks : ShownTicks;
        Voice.Say(phrase);
    }

    public static void Show(Sentence sentence, string clip, bool hideEnglish = false)
    {
        _text = $"{sentence.Hanzi}  ·  {Glyphs.Fit(sentence.Pinyin)}" + (hideEnglish ? "" : $"  ·  {sentence.English}");
        _words = "";
        _ticksLeft = ShownTicks;
        Voice.Say(clip);
    }

    /// <summary>A phrase with a number in it, spoken word by word.</summary>
    public static void Show(Counted counted, bool hideEnglish = false)
    {
        _text = $"{counted.Hanzi}  ·  {Glyphs.Fit(counted.Pinyin)}" + (hideEnglish ? "" : $"  ·  {counted.English}");
        _words = string.Join("   +   ", counted.Words.Skip(1).Take(counted.Words.Count - 2).Select(w => $"{w.Hanzi} {Glyphs.Fit(w.Pinyin)}: {w.English}"));
        _ticksLeft = WithWordsTicks;
        Voice.SayInTurn(counted.Words.Select(w => w.Clip));
    }

    public static void Update()
    {
        if (_ticksLeft > 0)
            _ticksLeft--;
    }

    public static void Clear() => _ticksLeft = 0;

    public static void Draw(SpriteBatch spriteBatch)
    {
        if (_ticksLeft <= 0)
            return;
        float alpha = _ticksLeft >= FadeTicks ? 1f : _ticksLeft / (float)FadeTicks;
        float width = Main.screenWidth - 40f;
        var position = new Vector2(Main.screenWidth / 2f, Main.screenHeight - (_words.Length > 0 ? 132f : 110f));
        Utils.DrawBorderString(spriteBatch, _text, position, new Color(255, 240, 170) * alpha, Draw2.Fit(_text, 1.15f, width), 0.5f, 0.5f);
        if (_words.Length > 0)
            Utils.DrawBorderString(spriteBatch, _words, position + new Vector2(0, 30f), new Color(200, 215, 255) * alpha, Draw2.Fit(_words, 0.85f, width), 0.5f, 0.5f);
    }
}
