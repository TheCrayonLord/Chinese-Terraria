using System;
using System.Linq;
using ChineseTerraria.Content;
using ChineseTerraria.Core;
using ChineseTerraria.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace ChineseTerraria.UI;

/// <summary>The question: something in Chinese or English, and three or four answers to choose from.</summary>
public static class QuizPanel
{
    private const int Width = 500;
    private const int RowHeight = 36;
    private const int Pad = 14;
    private const int Portrait = 48;
    private const int ExplainHeight = 24;

    public static void Draw(SpriteBatch spriteBatch)
    {
        QuizSystem.View? view = QuizSystem.Current;
        if (view == null)
            return;
        QuizFace face = view.Face;

        int height = Pad + Portrait + 10 + 60 + 30 + ExplainHeight + view.Options.Count * (RowHeight + 6) + 30 + Pad;
        var panel = new Rectangle((Main.screenWidth - Width) / 2, Math.Max(90, (int)(Main.screenHeight * 0.16f)), Width, height);
        Draw2.Panel(spriteBatch, panel, Draw2.PanelBlue * 0.96f);
        if (Mouse.Over(panel))
            Mouse.Capture();

        bool multiplayer = Main.netMode != NetmodeID.SinglePlayer;
        bool resultIn = view.Correct >= 0;
        string name = view.Answerer >= 0 && view.Answerer < Main.maxPlayers ? Main.player[view.Answerer].name : "?";
        float inner = Width - Pad * 2;

        // The teacher, who is being asked, and what is being asked.
        int y = panel.Y + Pad;
        Draw2.Teacher(spriteBatch, new Vector2(panel.X + Pad, y));
        float textX = panel.X + Pad + Portrait + 10;
        string title = view.LessonLabel.Length > 0 ? "老师: " + view.LessonLabel : view.Practice ? "老师: practice" : multiplayer ? $"老师 asks {name}" : "老师 asks";
        Utils.DrawBorderString(spriteBatch, title, new Vector2(textX, y + 2), Draw2.Gold, 0.9f);
        Utils.DrawBorderString(spriteBatch, face.Question, new Vector2(textX, y + 26), Color.White,
            Draw2.Fit(face.Question, 0.9f, inner - Portrait - 10));
        y += Portrait + 10;

        // The thing asked about. A listening question shows nothing until it is answered.
        bool listening = view.Kind is QuizKind.Listening or QuizKind.HearTones && !resultIn;
        string main = listening ? "?  ?  ?" : resultIn ? face.RevealHanzi : face.Main;
        float mainScale = Draw2.Fit(main, view.Kind is QuizKind.Reverse or QuizKind.Character && !resultIn ? 1.3f : 1.9f, inner);
        Utils.DrawBorderString(spriteBatch, main, new Vector2(panel.Center.X, y + 30), Color.White, mainScale, 0.5f, 0.5f);
        y += 60;

        if (resultIn)
        {
            Draw2.Pinyin(spriteBatch, face.RevealPinyin, face.RevealSyllables, new Vector2(panel.Center.X, y + 10), Draw2.PinyinBlue,
                1f, inner, 0.5f, 0.5f);
        }
        else if (!view.PinyinHidden && !listening && face.Sub.Length > 0)
        {
            string sub = Glyphs.Fit(face.Sub);
            Utils.DrawBorderString(spriteBatch, sub, new Vector2(panel.Center.X, y + 10), Draw2.PinyinBlue, Draw2.Fit(sub, 1f, inner), 0.5f, 0.5f);
        }

        // "Hear it again", when hearing it does not give the answer away.
        if (!resultIn && Voice.Enabled && Voice.Has(view.QuestionClip))
        {
            var again = new Rectangle(panel.Right - Pad - 120, y - 2, 120, 26);
            if (Draw2.Button(spriteBatch, again, "Hear it again"))
                QuizSystem.SayQuestion();
        }
        else if (listening && !Voice.Enabled)
        {
            const string hint = "(a listening question: the teacher's voice is switched off here)";
            Utils.DrawBorderString(spriteBatch, hint, new Vector2(panel.Center.X, y + 10), Color.LightGray, Draw2.Fit(hint, 0.75f, inner), 0.5f, 0.5f);
        }
        y += 30;

        // With the answer: what it means, and the words it is made of.
        if (resultIn)
        {
            string explain = face.RevealEnglish;
            if (face.Parts.Count > 0)
                explain += "   (" + string.Join(" + ", face.Parts.Select(w => $"{w.Hanzi} {w.English}")) + ")";
            Utils.DrawBorderString(spriteBatch, explain, new Vector2(panel.Center.X, y + 8), new Color(225, 225, 225),
                Draw2.Fit(explain, 0.85f, inner), 0.5f, 0.5f);
        }
        y += ExplainHeight;

        for (int i = 0; i < view.Options.Count; i++)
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
            Draw2.Panel(spriteBatch, row, fill);

            string label = $"[{i + 1}]  {Glyphs.Fit(view.Options[i])}";
            Utils.DrawBorderString(spriteBatch, label, new Vector2(row.X + 12, row.Center.Y + 3), Color.White,
                // Look-alike characters are drawn larger, so the differences can be seen.
                Draw2.Fit(label, view.Kind == QuizKind.Character ? 1.3f : 0.95f, row.Width - 24), 0f, 0.5f);

            if (hover && Mouse.Clicked)
                QuizSystem.Answer(i);
            y += RowHeight + 6;
        }

        string keys = $"Click or press 1 to {view.Options.Count}.";
        string footer;
        if (resultIn)
            footer = view.Chosen == view.Correct ? "Right!" : view.Chosen == byte.MaxValue ? "Out of time" : "Wrong";
        else if (!view.CanAnswer)
            footer = Watching(view, name);
        else if (view.TicksLeft >= 0)
            footer = $"{keys}  {SecondsLeft(view)}s left";
        else if (multiplayer)
            footer = $"{keys} No time limit, but the game goes on.";
        else
            footer = $"{keys} The game is paused.";
        Utils.DrawBorderString(spriteBatch, footer, new Vector2(panel.Center.X, y + 14), new Color(220, 220, 220), Draw2.Fit(footer, 0.8f, inner), 0.5f, 0.5f);
    }

    private static string Watching(QuizSystem.View view, string name)
    {
        bool softened = Terraria.ModLoader.ModContent.GetInstance<LearnConfig>().SharedPenalty == SharedPenalty.Softened;
        string stake = softened ? "You share the praise." : "You share the result.";
        return $"{name} is answering. {stake}  {SecondsLeft(view)}s";
    }

    private static int SecondsLeft(QuizSystem.View view) => (int)Math.Ceiling(Math.Max(0, view.TicksLeft) / 60.0);
}
