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

/// <summary>Everything this character has met, with how well they know each: phrases on one tab, words on the other.</summary>
public static class DictionaryPanel
{
    private const int Width = 700;
    private const int Height = 480;
    private const int RowHeight = 26;
    private const int Pad = 14;
    private const int HeaderHeight = 138;
    private const int MaxSearch = 24;

    private enum Sort { Pinyin, Weakest, Newest }

    private static readonly string[] SortNames = { "A to Z", "Weakest first", "Newest first" };

    private static List<ILearnItem> _rows = new();
    private static int _scroll;
    private static bool _words;
    private static bool _path;
    private static Sort _sort;
    private static int _seenWhenBuilt = -1;
    private static string _search = "";
    private static bool _searching;

    public static bool Visible { get; private set; }

    /// <summary>The player is typing in the search box, so letter keys are text and not commands.</summary>
    public static bool Typing => Visible && _searching;

    public static void Toggle()
    {
        Visible = !Visible;
        _searching = false;
        if (Visible)
            Refresh();
    }

    public static void Close()
    {
        Visible = false;
        _searching = false;
    }

    private static void Refresh()
    {
        _scroll = 0;
        _rows = new List<ILearnItem>();
        LearnerPlayer? me = LearnerPlayer.Local;
        if (me == null)
            return;
        Progress progress = me.Progress;
        _seenWhenBuilt = progress.SeenKeys.Count;

        // SeenKeys is oldest first, and the sorts below keep that order among equals.
        IEnumerable<ILearnItem> seen = progress.SeenKeys.Select(ChineseTerraria.Book.Item)
            .Where(item => item != null && item is Word == _words && Search.Matches(item, _search)).Select(item => item!);
        _rows = _sort switch
        {
            Sort.Weakest => seen.OrderBy(i => progress.Box(i.Key)).ThenByDescending(i => progress.Score(i.Key).Wrong).ToList(),
            Sort.Newest => seen.Reverse().ToList(),
            _ => seen.OrderBy(i => i.Pinyin, StringComparer.InvariantCultureIgnoreCase).ToList(),
        };
    }

    private static Rectangle PanelArea =>
        new((Main.screenWidth - Width) / 2, Math.Max(10, (Main.screenHeight - Height) / 2), Width, Height);

    /// <summary>
    /// Reads the mouse wheel. This must run in the interface update, because the game clears the wheel value
    /// before anything is drawn.
    /// </summary>
    public static void Update()
    {
        if (Visible && Mouse.Over(PanelArea))
            _scroll -= Math.Sign(PlayerInput.ScrollWheelDeltaForUI) * 3;

        // The panel is only drawn while the interface is shown; do not keep the keyboard when it is hidden.
        if (Main.hideUI || Main.gameMenu || !Visible)
            _searching = false;
        if (_searching)
        {
            // Every update, not only every draw: the game forgets this each tick, and with it set, typed
            // letters are not also read as game keys and Enter does not open the chat.
            PlayerInput.WritingText = true;
            Main.CurrentInputTextTakerOverride = InputTaker;
            Main.chatRelease = false;
        }
    }

    private static readonly object InputTaker = new();

    /// <summary>Square brackets and backslashes would be read as chat codes (icons, colours) when drawn.</summary>
    private static string Clean(string typed) =>
        new string(typed.Where(c => c != '[' && c != ']' && c != '\\' && !char.IsControl(c)).ToArray());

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
        Progress progress = me.Progress;
        if (_seenWhenBuilt != progress.SeenKeys.Count)
        {
            int keep = _scroll;
            Refresh();
            _scroll = keep;
        }

        Rectangle panel = PanelArea;
        Draw2.Panel(spriteBatch, panel, Draw2.PanelBlue * 0.96f);
        bool over = Mouse.Over(panel);
        if (over)
            Mouse.Capture();

        // Title, rank and streak.
        (string rankHanzi, _, string rankEnglish) = Ranks.Title(progress.Rank);
        Utils.DrawBorderString(spriteBatch, "词典 Dictionary", new Vector2(panel.X + Pad, panel.Y + Pad), Draw2.Gold, 0.95f);
        (int allRight, int allWrong) = progress.Totals;
        string accuracy = allRight + allWrong > 0 ? $"     Right: {100 * allRight / (allRight + allWrong)}%" : "";
        string standing = $"Rank: {rankHanzi} {rankEnglish}     Streak: {progress.Streak} (best {progress.BestStreak}){accuracy}";
        Utils.DrawBorderString(spriteBatch, standing, new Vector2(panel.X + Pad + 170, panel.Y + Pad + 2), Color.White,
            Draw2.Fit(standing, 0.8f, Width - Pad * 2 - 170 - 80));
        if (Draw2.Button(spriteBatch, new Rectangle(panel.Right - Pad - 70, panel.Y + Pad - 4, 70, 26), "Close"))
        {
            Visible = false;
            return;
        }

        // Progress towards the next rank.
        int mastered = progress.EverMasteredCount;
        int goal = Ranks.NextAt(progress.Rank);
        var bar = new Rectangle(panel.X + Pad, panel.Y + Pad + 32, Width - Pad * 2, 18);
        Utils.DrawInvBG(spriteBatch, bar, new Color(20, 26, 60));
        if (goal > 0 && mastered > 0)
        {
            int filled = Math.Max(8, (int)((bar.Width - 4) * Math.Min(1f, mastered / (float)goal)));
            Utils.DrawInvBG(spriteBatch, new Rectangle(bar.X + 2, bar.Y + 2, filled, bar.Height - 4), new Color(70, 170, 95));
        }
        string barText = goal > 0
            ? $"{mastered} of {goal} mastered for the next rank ({Ranks.Title(progress.Rank + 1).English})"
            : $"{mastered} mastered. This is the highest rank.";
        Utils.DrawBorderString(spriteBatch, barText, new Vector2(bar.Center.X, bar.Center.Y + 4), Color.White, 0.7f, 0.5f, 0.5f);

        // Tabs and sorting.
        int by = panel.Y + Pad + 60;
        int phraseCount = progress.SeenKeys.Count(k => ChineseTerraria.Book.Item(k) is Phrase);
        int wordCount = progress.SeenKeys.Count(k => ChineseTerraria.Book.Item(k) is Word);
        bool changed = false;
        if (Draw2.Button(spriteBatch, new Rectangle(panel.X + Pad, by, 150, 28), $"Phrases ({phraseCount})", selected: !_words) && _words)
            (_words, changed) = (false, true);
        if (Draw2.Button(spriteBatch, new Rectangle(panel.X + Pad + 156, by, 150, 28), $"Words ({wordCount})", selected: _words) && !_words)
            (_words, changed) = (true, true);
        for (int i = 0; i < SortNames.Length; i++)
        {
            var button = new Rectangle(panel.Right - Pad - (SortNames.Length - i) * 116 + 6, by, 110, 28);
            if (Draw2.Button(spriteBatch, button, SortNames[i], selected: (int)_sort == i) && (int)_sort != i)
                (_sort, changed) = ((Sort)i, true);
        }

        // Search: click the searchBox and type English, pinyin without tones, or Chinese.
        var searchBox = new Rectangle(panel.X + Pad, by + 34, 330, 28);
        Draw2.Panel(spriteBatch, searchBox, (_searching ? new Color(70, 86, 160) : new Color(24, 31, 70)) * 0.95f);
        if (Mouse.Clicked)
            _searching = Mouse.Over(searchBox);
        if (_searching)
        {
            PlayerInput.WritingText = true;
            Main.instance.HandleIME();
            string typed = Clean(Main.GetInputText(_search));
            Main.instance.DrawWindowsIMEPanel(new Vector2(searchBox.X, searchBox.Bottom + 4), 0f);
            if (typed.Length > MaxSearch)
                typed = typed.Substring(0, MaxSearch);
            if (typed != _search)
                (_search, changed) = (typed, true);
            if (Main.inputTextEnter || Main.inputTextEscape)
                _searching = false;
        }
        string shown = _search.Length == 0 && !_searching
            ? "Search: click here and type"
            : _search + (_searching && Main.GameUpdateCount / 30 % 2 == 0 ? "|" : "");
        Utils.DrawBorderString(spriteBatch, shown, new Vector2(searchBox.X + 10, searchBox.Center.Y + 4), _search.Length == 0 && !_searching ? Color.Gray : Color.White,
            Draw2.Fit(shown, 0.85f, searchBox.Width - 20), 0f, 0.5f);
        if (_search.Length > 0 && Draw2.Button(spriteBatch, new Rectangle(searchBox.Right + 6, searchBox.Y, 70, 28), "Clear"))
            (_search, _searching, changed) = ("", false, true);
        if (_search.Length > 0)
        {
            string found = $"{_rows.Count} found";
            Utils.DrawBorderString(spriteBatch, found, new Vector2(searchBox.Right + 90, searchBox.Center.Y + 4), Color.LightGray, 0.8f, 0f, 0.5f);
        }

        // The teacher's path of goals takes the place of the list.
        int pathDone = GoalPath.Completed(ChineseTerraria.Path, progress);
        if (ChineseTerraria.Path.Count == 0)
            _path = false;
        else if (Draw2.Button(spriteBatch, new Rectangle(panel.Right - Pad - 150, by + 34, 150, 28),
                     $"Path ({pathDone} of {ChineseTerraria.Path.Count})", selected: _path))
            (_path, _searching) = (!_path, false);

        if (changed)
        {
            // Choosing a tab, a sort order or a search goes back to the list.
            _path = false;
            Refresh();
        }

        int top = panel.Y + Pad + HeaderHeight;
        if (over)
            PlayerInput.LockVanillaMouseScroll("ChineseTerraria/Dictionary");
        if (_path)
        {
            DrawPath(spriteBatch, panel, top, progress, pathDone);
            return;
        }

        int visibleRows = (panel.Bottom - Pad - 22 - top) / RowHeight;
        int maxScroll = Math.Max(0, _rows.Count - visibleRows);
        if (over)
            PlayerInput.LockVanillaMouseScroll("ChineseTerraria/Dictionary");
        _scroll = Math.Clamp(_scroll, 0, maxScroll);

        if (_rows.Count == 0)
        {
            Utils.DrawBorderString(spriteBatch, _search.Length > 0 ? "Nothing you have met matches that."
                    : "Nothing yet. Mine, build, craft, fish or fight and the teacher will name what you do.",
                new Vector2(panel.Center.X, panel.Center.Y + 30), new Color(220, 220, 220), 0.85f, 0.5f, 0.5f);
            return;
        }

        const int pinyinX = 170, englishX = 360, levelX = 110;
        for (int i = 0; i < visibleRows && _scroll + i < _rows.Count; i++)
        {
            ILearnItem item = _rows[_scroll + i];
            (int right, int wrong) = progress.Score(item.Key);
            int box = progress.Box(item.Key);
            float y = top + i * RowHeight;
            var row = new Rectangle(panel.X + Pad - 4, (int)y - 3, Width - Pad * 2 + 8, RowHeight);
            if (Mouse.Over(row))
            {
                Utils.DrawInvBG(spriteBatch, row, new Color(70, 90, 160) * 0.6f);
                if (Mouse.Clicked)
                    Voice.Say(item);
            }
            Utils.DrawBorderString(spriteBatch, item.Hanzi, new Vector2(panel.X + Pad, y), Color.White, Draw2.Fit(item.Hanzi, 0.9f, pinyinX - 8));
            Draw2.Pinyin(spriteBatch, item.Pinyin, item.Syllables, new Vector2(panel.X + Pad + pinyinX, y), Draw2.PinyinBlue,
                0.8f, englishX - pinyinX - 8, 0f, 0f);
            Utils.DrawBorderString(spriteBatch, item.English, new Vector2(panel.X + Pad + englishX, y), new Color(225, 225, 225),
                Draw2.Fit(item.English, 0.8f, Width - Pad * 2 - englishX - levelX - 70));

            // How well it is known: five steps, gold once mastered.
            for (int step = 0; step < Progress.TopBox; step++)
            {
                var pip = new Rectangle(panel.Right - Pad - levelX - 62 + step * 12, (int)y + 5, 9, 9);
                Color colour = step >= box ? new Color(20, 26, 60) : box >= Progress.MasteredBox ? new Color(240, 200, 80) : new Color(120, 200, 235);
                Utils.DrawInvBG(spriteBatch, pip, colour);
            }
            Utils.DrawBorderString(spriteBatch, right.ToString(), new Vector2(panel.Right - Pad - 44, y), new Color(120, 230, 140), 0.8f, 1f);
            Utils.DrawBorderString(spriteBatch, wrong.ToString(), new Vector2(panel.Right - Pad, y), new Color(240, 120, 110), 0.8f, 1f);
        }

        string more = maxScroll > 0 ? $" Scroll for more ({_scroll + 1} to {Math.Min(_rows.Count, _scroll + visibleRows)} of {_rows.Count})." : "";
        string practiceKey = ChineseTerraria.PracticeKey?.GetAssignedKeys().FirstOrDefault() ?? "the practice key";
        string footer = $"Click a row to hear it.{more} Squares: how well you know it. Press {practiceKey} to practise.";
        Utils.DrawBorderString(spriteBatch, footer, new Vector2(panel.Center.X, panel.Bottom - Pad - 6), new Color(200, 200, 200),
            Draw2.Fit(footer, 0.75f, Width - Pad * 2), 0.5f, 0.5f);
    }

    /// <summary>The stage of the teacher's path the player is on: what to do, and what is already done.</summary>
    private static void DrawPath(SpriteBatch spriteBatch, Rectangle panel, int top, Progress progress, int done)
    {
        IReadOnlyList<GoalStage> path = ChineseTerraria.Path;
        if (done >= path.Count)
        {
            Utils.DrawBorderString(spriteBatch, "You have walked the whole path. 很好!", new Vector2(panel.Center.X, panel.Center.Y + 30),
                Draw2.Gold, 0.95f, 0.5f, 0.5f);
            return;
        }
        GoalStage stage = path[done];
        string title = $"Goal {done + 1} of {path.Count}: {stage.Title}   ({stage.DoneCount(progress)} of {stage.Goals.Count} done)";
        Utils.DrawBorderString(spriteBatch, title, new Vector2(panel.X + Pad, top), Draw2.Gold, Draw2.Fit(title, 0.95f, Width - Pad * 2));

        const int statusX = 0, hanziX = 70, pinyinX = 250, englishX = 440, rowHeight = 34;
        for (int i = 0; i < stage.Goals.Count; i++)
        {
            Goal goal = stage.Goals[i];
            if (ChineseTerraria.Book.Item(goal.Shown(progress)) is not Phrase phrase)
                continue;
            bool isDone = goal.Done(progress);
            float y = top + 40 + i * rowHeight;
            var row = new Rectangle(panel.X + Pad - 4, (int)y - 4, Width - Pad * 2 + 8, rowHeight - 2);
            if (Mouse.Over(row))
            {
                Utils.DrawInvBG(spriteBatch, row, new Color(70, 90, 160) * 0.6f);
                if (Mouse.Clicked)
                    Voice.Say(phrase);
            }
            Utils.DrawBorderString(spriteBatch, isDone ? "done" : "to do", new Vector2(panel.X + Pad + statusX, y),
                isDone ? new Color(120, 230, 140) : new Color(170, 170, 185), 0.8f);
            Color ink = isDone ? new Color(170, 170, 185) : Color.White;
            Utils.DrawBorderString(spriteBatch, phrase.Hanzi, new Vector2(panel.X + Pad + hanziX, y), ink,
                Draw2.Fit(phrase.Hanzi, 0.95f, pinyinX - hanziX - 8));
            Draw2.Pinyin(spriteBatch, phrase.Pinyin, phrase.Syllables, new Vector2(panel.X + Pad + pinyinX, y), Draw2.PinyinBlue,
                0.85f, englishX - pinyinX - 8, 0f, 0f);
            string english = phrase.English + (goal.Keys.Count > 1 && !isDone ? " (or something like it)" : "");
            Utils.DrawBorderString(spriteBatch, english, new Vector2(panel.X + Pad + englishX, y), ink,
                Draw2.Fit(english, 0.85f, Width - Pad * 2 - englishX));
        }

        string footer = "Do these in the world and the teacher will name them. Each goal finished earns a Praise Scroll. Click a row to hear it.";
        Utils.DrawBorderString(spriteBatch, footer, new Vector2(panel.Center.X, panel.Bottom - Pad - 6), new Color(200, 200, 200),
            Draw2.Fit(footer, 0.75f, Width - Pad * 2), 0.5f, 0.5f);
    }
}
