using System;
using ChineseTerraria.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace ChineseTerraria.UI;

/// <summary>The question: a Chinese phrase and three meanings to choose from.</summary>
public static class QuizPanel
{
    private const int Width = 440;
    private const int RowHeight = 36;
    private const int Pad = 14;

    public static void Draw(SpriteBatch spriteBatch)
    {
        QuizSystem.View? view = QuizSystem.Current;
        if (view == null)
            return;

        int height = Pad + 26 + 56 + 30 + view.Options.Length * (RowHeight + 6) + 30 + Pad;
        var panel = new Rectangle((Main.screenWidth - Width) / 2, Math.Max(90, (int)(Main.screenHeight * 0.2f)), Width, height);
        Utils.DrawInvBG(spriteBatch, panel, new Color(33, 43, 90) * 0.95f);
        if (Mouse.Over(panel))
            Mouse.Capture();

        bool multiplayer = Main.netMode != NetmodeID.SinglePlayer;
        bool resultIn = view.Correct >= 0;
        string name = view.Answerer >= 0 && view.Answerer < Main.maxPlayers ? Main.player[view.Answerer].name : "?";

        int y = panel.Y + Pad;
        string title = multiplayer ? $"老师 asks {name}" : "老师 asks";
        Utils.DrawBorderString(spriteBatch, title, new Vector2(panel.X + Pad, y), new Color(255, 240, 170), 0.9f);
        y += 26;

        Utils.DrawBorderString(spriteBatch, view.Hanzi, new Vector2(panel.Center.X, y + 28), Color.White, 1.9f, 0.5f, 0.5f);
        y += 56;

        // The pinyin is the reveal: it appears with the answer.
        if (resultIn)
            Utils.DrawBorderString(spriteBatch, Glyphs.Fit(view.Pinyin), new Vector2(panel.Center.X, y + 10), new Color(200, 215, 255), 1f, 0.5f, 0.5f);
        y += 30;

        for (int i = 0; i < view.Options.Length; i++)
        {
            var row = new Rectangle(panel.X + Pad, y, Width - Pad * 2, RowHeight);
            bool hover = QuizSystem.AcceptingInput && Mouse.Over(row);

            Color fill = new Color(60, 75, 140) * 0.9f;
            if (resultIn && i == view.Correct)
                fill = new Color(40, 140, 70);
            else if (resultIn && i == view.Chosen)
                fill = new Color(160, 55, 55);
            else if (!resultIn && i == view.Chosen)
                fill = new Color(110, 110, 150);
            else if (hover)
                fill = new Color(90, 110, 190);
            Utils.DrawInvBG(spriteBatch, row, fill);

            string label = $"[{i + 1}]  {view.Options[i]}";
            Utils.DrawBorderString(spriteBatch, label, new Vector2(row.X + 12, row.Center.Y + 3), Color.White, 0.95f, 0f, 0.5f);

            if (hover && Mouse.Clicked)
                QuizSystem.Answer(i);
            y += RowHeight + 6;
        }

        string footer;
        if (resultIn)
            footer = view.Chosen == view.Correct ? "Right!" : view.Chosen == byte.MaxValue ? "Out of time" : "Wrong";
        else if (!view.CanAnswer)
            footer = $"{name} is answering. You share the result.  {SecondsLeft(view)}s";
        else if (view.TicksLeft >= 0)
            footer = $"Click or press 1 to 3.  {SecondsLeft(view)}s left";
        else
            footer = "Click or press 1 to 3. The game is paused.";
        Utils.DrawBorderString(spriteBatch, footer, new Vector2(panel.Center.X, y + 14), new Color(220, 220, 220), 0.8f, 0.5f, 0.5f);
    }

    private static int SecondsLeft(QuizSystem.View view) => (int)Math.Ceiling(Math.Max(0, view.TicksLeft) / 60.0);
}
