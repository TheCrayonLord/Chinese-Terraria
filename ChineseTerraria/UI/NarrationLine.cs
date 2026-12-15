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

    /// <summary>When several things happen at once, this many lines are shown, the newest at the bottom.</summary>
    private const int MaxLines = 3;

    private sealed class Line
    {
        public string Text = "";
        public string Words = "";
        public int TicksLeft;
    }

    private static readonly System.Collections.Generic.List<Line> _lines = new();

    /// <summary>Adds a line under the ones still showing, which move up. The oldest goes when there are too many.</summary>
    private static void Push(string text, string words, int ticks)
    {
        _lines.RemoveAll(l => l.Text == text);
        _lines.Add(new Line { Text = text, Words = words, TicksLeft = ticks });
        while (_lines.Count > MaxLines)
            _lines.RemoveAt(0);
    }

    /// <param name="withWords">Also show the phrase word by word, for a phrase met for the first time.</param>
    /// <param name="hideEnglish">Leave the English out, for a learner who wants to recall it themselves.</param>
    public static void Show(Phrase phrase, bool withWords, bool hideEnglish = false)
    {
        string text = $"{phrase.Hanzi}  ·  {Glyphs.Fit(phrase.Pinyin)}" + (hideEnglish ? "" : $"  ·  {phrase.English}");
        string words = withWords && phrase.Words.Count > 1
            ? string.Join("   +   ", phrase.Words.Select(w => $"{w.Hanzi} {Glyphs.Fit(w.Pinyin)}: {w.English}"))
            : "";
        Push(text, words, words.Length > 0 ? WithWordsTicks : ShownTicks);
        Voice.SayAfter(new[] { phrase.Clip });
    }

    public static void Show(Sentence sentence, string clip, bool hideEnglish = false)
    {
        Push($"{sentence.Hanzi}  ·  {Glyphs.Fit(sentence.Pinyin)}" + (hideEnglish ? "" : $"  ·  {sentence.English}"), "", ShownTicks);
        Voice.SayAfter(new[] { clip });
    }

    /// <summary>A phrase with a number in it, spoken word by word.</summary>
    public static void Show(Counted counted, bool hideEnglish = false)
    {
        string text = $"{counted.Hanzi}  ·  {Glyphs.Fit(counted.Pinyin)}" + (hideEnglish ? "" : $"  ·  {counted.English}");
        string words = string.Join("   +   ", counted.Words.Skip(1).Take(counted.Words.Count - 2).Select(w => $"{w.Hanzi} {Glyphs.Fit(w.Pinyin)}: {w.English}"));
        Push(text, words, WithWordsTicks);
        Voice.SayAfter(counted.Words.Select(w => w.Clip));
    }

    public static void Update()
    {
        foreach (Line line in _lines)
            line.TicksLeft--;
        _lines.RemoveAll(l => l.TicksLeft <= 0);
    }

    public static void Clear() => _lines.Clear();

    public static void Draw(SpriteBatch spriteBatch)
    {
        float width = Main.screenWidth - 40f;
        float y = Main.screenHeight - 110f;
        // The newest line sits at the bottom; each older one is drawn above it.
        for (int i = _lines.Count - 1; i >= 0; i--)
        {
            Line line = _lines[i];
            float alpha = line.TicksLeft >= FadeTicks ? 1f : line.TicksLeft / (float)FadeTicks;
            if (line.Words.Length > 0)
            {
                Utils.DrawBorderString(spriteBatch, line.Words, new Vector2(Main.screenWidth / 2f, y + 8f), new Color(200, 215, 255) * alpha,
                    Draw2.Fit(line.Words, 0.85f, width), 0.5f, 0.5f);
                y -= 22f;
            }
            Utils.DrawBorderString(spriteBatch, line.Text, new Vector2(Main.screenWidth / 2f, y), new Color(255, 240, 170) * alpha,
                Draw2.Fit(line.Text, 1.15f, width), 0.5f, 0.5f);
            y -= 34f;
        }
    }
}
