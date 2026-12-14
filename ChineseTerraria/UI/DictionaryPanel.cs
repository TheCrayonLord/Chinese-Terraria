using System;
using System.Collections.Generic;
using System.Linq;
using ChineseTerraria.Content;
using ChineseTerraria.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameInput;

namespace ChineseTerraria.UI;

/// <summary>Every phrase this character has met, with their score on each.</summary>
public static class DictionaryPanel
{
    private const int Width = 620;
    private const int Height = 440;
    private const int RowHeight = 26;
    private const int Pad = 14;
    private const int HeaderHeight = 40;

    private static List<Phrase> _rows = new();
    private static int _scroll;

    public static bool Visible { get; private set; }

    public static void Toggle()
    {
        Visible = !Visible;
        if (Visible)
            Refresh();
    }

    public static void Close() => Visible = false;

    private static void Refresh()
    {
        LearnerPlayer? me = LearnerPlayer.Local;
        _rows = me == null
            ? new List<Phrase>()
            : me.Progress.SeenKeys.Select(ChineseTerraria.Book.ByKey).Where(p => p != null).Select(p => p!)
                .OrderBy(p => p.Pinyin, StringComparer.InvariantCultureIgnoreCase).ToList();
        _scroll = 0;
    }

    private static Rectangle PanelArea =>
        new((Main.screenWidth - Width) / 2, (Main.screenHeight - Height) / 2, Width, Height);

    /// <summary>
    /// Reads the mouse wheel. This must run in the interface update, because the game clears the wheel value
    /// before anything is drawn.
    /// </summary>
    public static void Update()
    {
        if (Visible && Mouse.Over(PanelArea))
            _scroll -= Math.Sign(PlayerInput.ScrollWheelDeltaForUI) * 3;
    }

    public static void Draw(SpriteBatch spriteBatch)
    {
        if (!Visible)
            return;
        LearnerPlayer? me = LearnerPlayer.Local;
        if (me == null)
        {
            Visible = false;
            return;
        }
        if (_rows.Count != me.Progress.SeenKeys.Count)
        {
            int keep = _scroll;
            Refresh();
            _scroll = keep;
        }

        Rectangle panel = PanelArea;
        Utils.DrawInvBG(spriteBatch, panel, new Color(33, 43, 90) * 0.95f);
        bool over = Mouse.Over(panel);
        if (over)
            Mouse.Capture();

        Utils.DrawBorderString(spriteBatch, $"词典 Dictionary   {_rows.Count} of {ChineseTerraria.Book.All.Count} phrases",
            new Vector2(panel.X + Pad, panel.Y + Pad), new Color(255, 240, 170), 0.95f);

        var close = new Rectangle(panel.Right - Pad - 70, panel.Y + Pad - 4, 70, 26);
        bool overClose = Mouse.Over(close);
        Utils.DrawBorderString(spriteBatch, "Close", new Vector2(close.Center.X, close.Center.Y + 3), overClose ? Color.White : new Color(200, 200, 200), 0.9f, 0.5f, 0.5f);
        if (overClose && Mouse.Clicked)
        {
            Visible = false;
            return;
        }

        int top = panel.Y + Pad + HeaderHeight;
        int visibleRows = (panel.Bottom - Pad - 22 - top) / RowHeight;
        int maxScroll = Math.Max(0, _rows.Count - visibleRows);
        if (over)
            PlayerInput.LockVanillaMouseScroll("ChineseTerraria/Dictionary");
        _scroll = Math.Clamp(_scroll, 0, maxScroll);

        if (_rows.Count == 0)
        {
            Utils.DrawBorderString(spriteBatch, "Nothing yet. Mine, build, craft or fight and the teacher will name what you do.",
                new Vector2(panel.Center.X, panel.Center.Y), new Color(220, 220, 220), 0.85f, 0.5f, 0.5f);
            return;
        }

        for (int i = 0; i < visibleRows && _scroll + i < _rows.Count; i++)
        {
            Phrase phrase = _rows[_scroll + i];
            (int right, int wrong) = me.Progress.Score(phrase.Key);
            float y = top + i * RowHeight;
            var row = new Rectangle(panel.X + Pad - 4, (int)y - 3, Width - Pad * 2 + 8, RowHeight);
            if (Mouse.Over(row))
            {
                Utils.DrawInvBG(spriteBatch, row, new Color(70, 90, 160) * 0.6f);
                if (Mouse.Clicked)
                    Voice.Say(phrase);
            }
            Utils.DrawBorderString(spriteBatch, phrase.Hanzi, new Vector2(panel.X + Pad, y), Color.White, 0.9f);
            Utils.DrawBorderString(spriteBatch, Glyphs.Fit(phrase.Pinyin), new Vector2(panel.X + Pad + 150, y), new Color(200, 215, 255), 0.8f);
            Utils.DrawBorderString(spriteBatch, phrase.English, new Vector2(panel.X + Pad + 340, y), new Color(225, 225, 225), 0.8f);
            Utils.DrawBorderString(spriteBatch, right.ToString(), new Vector2(panel.Right - Pad - 44, y), new Color(120, 230, 140), 0.8f, 1f);
            Utils.DrawBorderString(spriteBatch, wrong.ToString(), new Vector2(panel.Right - Pad, y), new Color(240, 120, 110), 0.8f, 1f);
        }

        string footer = maxScroll > 0
            ? $"Click a phrase to hear it. Scroll for more ({_scroll + 1} to {Math.Min(_rows.Count, _scroll + visibleRows)}). Green: right. Red: wrong."
            : "Click a phrase to hear it. Green: right answers. Red: wrong answers.";
        Utils.DrawBorderString(spriteBatch, footer, new Vector2(panel.Center.X, panel.Bottom - Pad - 6), new Color(200, 200, 200), 0.75f, 0.5f, 0.5f);
    }
}
