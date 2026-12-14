using System;
using System.Collections.Generic;
using ChineseTerraria.Content;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ChineseTerraria.UI;

/// <summary>Drawing helpers shared by the mod's panels.</summary>
public static class Draw2
{
    public static readonly Color PanelBlue = new(33, 43, 90);
    public static readonly Color Gold = new(255, 240, 170);
    public static readonly Color PinyinBlue = new(200, 215, 255);

    private const string PanelPath = "ChineseTerraria/Images/Panel";
    private const string TeacherPath = "ChineseTerraria/Images/Teacher";
    private const int Corner = 12;

    /// <summary>The largest scale, up to <paramref name="scale"/>, at which the text fits the width.</summary>
    public static float Fit(string text, float scale, float width)
    {
        if (text.Length == 0)
            return scale;
        float natural = FontAssets.MouseText.Value.MeasureString(text).X;
        return natural * scale <= width || natural <= 0 ? scale : Math.Max(0.45f, width / natural);
    }

    private static readonly Color[] ToneColours =
    {
        new(205, 205, 205), // neutral
        new(255, 120, 120), // 1st: high and level
        new(255, 195, 95),  // 2nd: rising
        new(125, 225, 135), // 3rd: dipping
        new(125, 175, 255), // 4th: falling
    };

    /// <summary>
    /// Draws pinyin, each syllable in the colour of its tone when the player wants that and the syllables are known;
    /// otherwise in one colour. The text shrinks to fit the width.
    /// </summary>
    public static void Pinyin(SpriteBatch spriteBatch, string pinyin, IReadOnlyList<string>? syllables, Vector2 position, Color plain,
        float maxScale, float width, float anchorX, float anchorY)
    {
        string whole = Glyphs.Fit(pinyin);
        float scale = Fit(whole, maxScale, width);
        List<(string Text, int Tone)>? runs = syllables != null && ModContent.GetInstance<StudyConfig>().ColourTones
            ? Core.Pinyin.Runs(pinyin, syllables)
            : null;
        if (runs == null)
        {
            Utils.DrawBorderString(spriteBatch, whole, position, plain, scale, anchorX, anchorY);
            return;
        }

        var pieces = new List<(string Text, float Width, int Tone)>();
        float total = 0;
        foreach ((string text, int tone) in runs)
        {
            string fitted = Glyphs.Fit(text);
            float w = FontAssets.MouseText.Value.MeasureString(fitted).X * scale;
            pieces.Add((fitted, w, tone));
            total += w;
        }
        float x = position.X - total * anchorX;
        foreach ((string text, float w, int tone) in pieces)
        {
            if (text.Trim().Length > 0)
                Utils.DrawBorderString(spriteBatch, text, new Vector2(x, position.Y), ToneColours[Math.Clamp(tone, 0, 4)], scale, 0f, anchorY);
            x += w;
        }
    }

    /// <summary>A framed panel. Falls back to the game's plain box if the mod's picture is missing.</summary>
    public static void Panel(SpriteBatch spriteBatch, Rectangle area, Color color)
    {
        if (ModContent.HasAsset(PanelPath))
        {
            Texture2D texture = ModContent.Request<Texture2D>(PanelPath, AssetRequestMode.ImmediateLoad).Value;
            Utils.DrawSplicedPanel(spriteBatch, texture, area.X, area.Y, area.Width, area.Height, Corner, Corner, Corner, Corner, color);
        }
        else
        {
            Utils.DrawInvBG(spriteBatch, area, color);
        }
    }

    /// <summary>The teacher's portrait, 48 pixels square. Draws nothing if the picture is missing.</summary>
    public static void Teacher(SpriteBatch spriteBatch, Vector2 topLeft)
    {
        if (!ModContent.HasAsset(TeacherPath))
            return;
        Texture2D texture = ModContent.Request<Texture2D>(TeacherPath, AssetRequestMode.ImmediateLoad).Value;
        spriteBatch.Draw(texture, topLeft, Color.White);
    }

    /// <summary>A small clickable label. True when it was clicked this frame.</summary>
    public static bool Button(SpriteBatch spriteBatch, Rectangle area, string label, bool selected = false, bool enabled = true)
    {
        bool hover = enabled && Mouse.Over(area);
        Color fill = selected ? new Color(95, 115, 200) : hover ? new Color(80, 98, 175) : new Color(52, 64, 125);
        Panel(spriteBatch, area, fill * (enabled ? 1f : 0.5f));
        Utils.DrawBorderString(spriteBatch, label, new Vector2(area.Center.X, area.Center.Y + 4), enabled ? Color.White : Color.Gray,
            Fit(label, 0.8f, area.Width - 10), 0.5f, 0.5f);
        return hover && Mouse.Clicked;
    }
}
