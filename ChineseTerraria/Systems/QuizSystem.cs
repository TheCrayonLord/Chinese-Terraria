using System;
using System.Linq;
using System.Collections.Generic;
using ChineseTerraria.Content;
using ChineseTerraria.Core;
using ChineseTerraria.Net;
using ChineseTerraria.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Graphics.Capture;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChineseTerraria.Systems;

/// <summary>
/// Decides when the teacher asks, and referees the answer.
/// Singleplayer: everything happens here and the game pauses while the question is open.
/// Multiplayer: the server takes turns asking one player; the result is shared by everyone.
/// </summary>
public class QuizSystem : ModSystem
{
    /// <summary>The question as this client sees it.</summary>
    public sealed class View
    {
        public int Answerer;
        public QuizKind Kind;
        public string ItemKey = "";
        /// <summary>What the question shows, worked out from this player's own book.</summary>
        public QuizFace Face = null!;
        public IReadOnlyList<string> Options = Array.Empty<string>();
        public bool CanAnswer;
        /// <summary>Ticks left to answer, or -1 when there is no timer.</summary>
        public int TicksLeft = -1;
        /// <summary>The option picked, -1 while unanswered, 255 when time ran out.</summary>
        public int Chosen = -1;
        /// <summary>The right option, known once the result is in; -1 before that.</summary>
        public int Correct = -1;
        public int ResultTicks;
        /// <summary>Input is ignored for a moment after the panel appears, so a click or key meant for the game is not taken as an answer.</summary>
        public int GraceTicks = 30;
        /// <summary>The teacher has read the question aloud.</summary>
        public bool Spoken;
        /// <summary>The player asked for this question themselves: it is theirs alone, with no reward or penalty.</summary>
        public bool Practice;
        /// <summary>"Lesson 2 of 5" for a question in the teacher's lesson; empty otherwise.</summary>
        public string LessonLabel = "";
        /// <summary>For a conversation with the teacher: the exchange, whose reply is said aloud with the result.</summary>
        public Dialogue? Dialogue;

        /// <summary>The clip the player may hear before answering, or null when hearing it would give the answer away.</summary>
        public string? QuestionClip =>
            Kind is QuizKind.Meaning or QuizKind.Listening or QuizKind.Sentence or QuizKind.Character or QuizKind.Dialogue or QuizKind.HearTones ? Face.Clip : null;

        /// <summary>The pinyin is part of the answer, so it stays hidden until the result is in.</summary>
        public bool PinyinHidden => Correct < 0 && Kind is QuizKind.Meaning or QuizKind.Sentence;
    }

    private static View? MakeView(int answerer, QuizKind kind, string itemKey, int variant, IReadOnlyList<string> options, int seconds)
    {
        QuizFace? face = QuizFacts.Face(ChineseTerraria.Book, kind, itemKey, variant);
        if (face == null)
            return null;
        return new View
        {
            Answerer = answerer,
            Kind = kind,
            ItemKey = itemKey,
            Face = face,
            Options = options,
            CanAnswer = answerer == Main.myPlayer,
            TicksLeft = seconds > 0 ? seconds * 60 : -1,
        };
    }

    private const int ResultShownTicks = 60 * 4;
    private const int RetryTicks = Referee.RetryTicks;
    private const int HostileRangeTiles = 60;

    private static readonly Random Rng = new();

    public static View? Current { get; private set; }

    /// <summary>It is this player's turn and they have not answered yet.</summary>
    public static bool LocalCanAnswer => Current is { CanAnswer: true, Chosen: < 0, Correct: < 0 };

    /// <summary>The player can answer right now: it is their turn and the panel has been up for a moment.</summary>
    public static bool AcceptingInput => LocalCanAnswer && Current!.GraceTicks <= 0;

    /// <summary>The number keys belong to the quiz, not the hotbar: while it is our turn, and until the answering key is let go.</summary>
    public static bool SuppressHotbarKeys => LocalCanAnswer || _swallowNumberKeys;

    /// <summary>Singleplayer only: the world stands still while a question is waiting and can be seen.</summary>
    public static bool PausesGame =>
        Main.netMode == NetmodeID.SinglePlayer && !Main.gameMenu && !Main.hideUI && !Main.mapFullscreen && LocalCanAnswer;

    // The question this client built, kept so the result can be recorded in its own progress.
    private static Quiz? _myQuiz;

    private static int _ticksSinceQuiz;
    private static readonly Keys[] AnswerKeys = { Keys.D1, Keys.D2, Keys.D3, Keys.D4 };
    private static readonly bool[] _keyWasDown = new bool[AnswerKeys.Length];
    private static bool _swallowNumberKeys;

    // The settings screen limits these, but a hand-edited settings file does not.
    private static int IntervalTicks => Math.Clamp(ModContent.GetInstance<LearnConfig>().QuizIntervalMinutes, 1, 30) * 60 * 60;

    private static int AnswerSeconds => Math.Clamp(ModContent.GetInstance<LearnConfig>().AnswerSeconds, 5, 60);

    public override void Load()
    {
        if (!Main.dedServ)
            On_Main.CanPauseGame += PauseForQuiz;
    }

    private static bool PauseForQuiz(On_Main.orig_CanPauseGame orig) => orig() || PausesGame;

    public override void OnWorldLoad() => Reset();

    public override void OnWorldUnload()
    {
        PracticeAfterChat = false;
        LessonAfterChat = false;
        DialogueAfterChat = false;
        Reset();
    }

    private static void Reset()
    {
        _lesson = null;
        Current = null;
        _myQuiz = null;
        _ticksSinceQuiz = 0;
        _referee = null;
        _swallowNumberKeys = false;
    }

    public override void PostUpdateEverything()
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
            UpdateSingleplayer();
        else if (Main.netMode == NetmodeID.Server)
            UpdateServer();
    }

    // ------------------------------------------------------------------ safety

    private static bool BossAlive()
    {
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.boss)
                return true;
        }
        return false;
    }

    /// <summary>The teacher never asks a player who is dead, fighting, or about to be attacked.</summary>
    private static bool SafeToAsk(Player player)
    {
        if (!player.active || player.dead || player.ghost || BossAlive())
            return false;
        float range = HostileRangeTiles * 16f;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.friendly && !npc.townNPC && !npc.CountsAsACritter && npc.damage > 0 && npc.lifeMax > 5
                && npc.DistanceSQ(player.Center) < range * range)
                return false;
        }
        return true;
    }

    /// <summary>The player could not see or use the quiz panel right now, so the teacher waits.</summary>
    private static bool ScreenBusy() =>
        Main.mapFullscreen || Main.hideUI || Main.ingameOptionsWindow || Main.inFancyUI || Main.drawingPlayerChat
        || Main.editSign || Main.editChest || Main.LocalPlayer.talkNPC >= 0 || CaptureManager.Instance.Active;

    // ------------------------------------------------------------------ singleplayer

    private static void UpdateSingleplayer()
    {
        if (Current != null)
            return;
        if (++_ticksSinceQuiz < IntervalTicks)
            return;

        LearnerPlayer? me = LearnerPlayer.Local;
        Quiz? quiz = me != null && !ScreenBusy() && SafeToAsk(me.Player) ? BuildFor(me) : null;
        View? view = quiz == null ? null : MakeView(Main.myPlayer, quiz.Kind, quiz.ItemKey, quiz.Variant, quiz.Options, 0);
        if (view == null)
        {
            _ticksSinceQuiz = Math.Max(0, IntervalTicks - RetryTicks);
            return;
        }

        _myQuiz = quiz;
        Current = view;
    }

    /// <summary>The player asks for a question now. Nothing is won or lost, but the answer counts towards what they know.</summary>
    /// <summary>Set by the teacher's "Quiz me" button: close the conversation, then ask.</summary>
    public static bool PracticeAfterChat { get; set; }

    /// <summary>Set by the teacher's "Today's lesson" button: close the conversation, then begin.</summary>
    public static bool LessonAfterChat { get; set; }

    /// <summary>Set by the teacher's "Chat in Chinese" button: close the conversation window, then begin.</summary>
    public static bool DialogueAfterChat { get; set; }

    private static string? _lastDialogue;

    /// <summary>
    /// A short exchange with the teacher: she says something and the player picks what to say back.
    /// The player's own, like a practice question, and it does not count for or against any word.
    /// </summary>
    public static void StartDialogue()
    {
        if (LearnerPlayer.Local == null || Current != null || _lesson != null || ScreenBusy())
            return;
        Dialogue? dialogue = Dialogues.Pick(ChineseTerraria.TeacherDialogues, _lastDialogue, Rng);
        if (dialogue == null)
            return;
        _lastDialogue = dialogue.Ask.Name;
        (List<string> options, int correct) = Dialogues.Choices(dialogue, Rng);
        _myQuiz = new Quiz(QuizKind.Dialogue, "dialogue:" + dialogue.Ask.Name, 0, options, correct);
        Current = new View
        {
            Answerer = Main.myPlayer,
            Kind = QuizKind.Dialogue,
            ItemKey = _myQuiz.ItemKey,
            Face = Dialogues.Face(dialogue),
            Options = options,
            CanAnswer = true,
            Practice = true,
            LessonLabel = "a conversation",
            Dialogue = dialogue,
        };
    }

    /// <summary>The teacher's lesson in progress, if any.</summary>
    private static Lesson? _lesson;

    /// <summary>Begins the teacher's lesson: a few practice questions in a row on what the player knows least well.</summary>
    /// <param name="extra">Started with an Ink Stone: rewarded differently, and it does not count as today's lesson.</param>
    public static void StartLesson(bool extra = false)
    {
        LearnerPlayer? me = LearnerPlayer.Local;
        if (me == null || Current != null || ScreenBusy())
            return;
        _lesson = Lesson.Plan(ChineseTerraria.Book, me.Progress, StudyConfig.For(me.Progress, Voice.Enabled, Voice.Has));
        me.ExtraLesson = extra && _lesson != null;
        if (_lesson == null)
        {
            // Too little met for a lesson yet: one question instead.
            StartPractice();
            return;
        }
        Main.NewText(extra
            ? $"老师: an extra lesson, {_lesson.Total} questions on what you know least well. All right earns a scroll."
            : $"老师: today's lesson is {_lesson.Total} questions on what you know least well. Nothing is lost for a mistake.", Draw2.Gold);
        NextLessonQuestion();
    }

    /// <summary>An Ink Stone can start a lesson now: nothing is on screen and enough has been met for one.</summary>
    public static bool CanStartExtraLesson =>
        LearnerPlayer.Local is { } me && Current == null && _lesson == null && !ScreenBusy()
        && Lesson.Plan(ChineseTerraria.Book, me.Progress, StudyConfig.For(me.Progress, false, _ => false)) != null;

    /// <summary>Asks the lesson's next question, or ends the lesson when there are none left.</summary>
    private static void NextLessonQuestion()
    {
        LearnerPlayer? me = LearnerPlayer.Local;
        Lesson? lesson = _lesson;
        if (me == null || lesson == null)
        {
            _lesson = null;
            return;
        }
        while (!lesson.Finished)
        {
            Quiz? quiz = QuizBuilder.BuildAbout(ChineseTerraria.Book, me.Progress,
                StudyConfig.For(me.Progress, Voice.Enabled, Voice.Has), Rng, lesson.NextKey!);
            View? view = quiz == null ? null : MakeView(Main.myPlayer, quiz.Kind, quiz.ItemKey, quiz.Variant, quiz.Options, 0);
            if (view == null)
            {
                lesson.Skip(); // cannot be asked about; leave it out
                continue;
            }
            view.Practice = true;
            view.LessonLabel = $"lesson, question {lesson.Asked + 1} of {lesson.Total}";
            _myQuiz = quiz;
            Current = view;
            return;
        }
        _lesson = null;
        me.FinishLesson(lesson);
    }

    public static void StartPractice()
    {
        LearnerPlayer? me = LearnerPlayer.Local;
        if (me == null || Current != null || ScreenBusy())
            return;
        Quiz? quiz = BuildFor(me);
        View? view = quiz == null ? null : MakeView(Main.myPlayer, quiz.Kind, quiz.ItemKey, quiz.Variant, quiz.Options, 0);
        if (view == null)
        {
            Main.NewText($"老师: there is nothing to practise yet. Meet at least {QuizBuilder.MinSeen} things first.", Color.LightGray);
            return;
        }
        view.Practice = true;
        _myQuiz = quiz;
        Current = view;
    }

    private static Quiz? BuildFor(LearnerPlayer me) =>
        QuizBuilder.Build(ChineseTerraria.Book, me.Progress, StudyConfig.For(me.Progress, Voice.Enabled, Voice.Has), Rng);

    // ------------------------------------------------------------------ this client

    /// <summary>The local player picked an option.</summary>
    public static void Answer(int choice)
    {
        if (!AcceptingInput || choice < 0 || choice >= Current!.Options.Count)
            return;
        Current.Chosen = choice;
        _swallowNumberKeys = true;

        if (Main.netMode == NetmodeID.SinglePlayer || Current.Practice)
        {
            // Nobody else is involved: the answer is checked here.
            Quiz quiz = _myQuiz!;
            if (Current.LessonLabel.Length > 0 && Current.Dialogue == null)
                _lesson?.Record(choice == quiz.CorrectIndex);
            ShowResult(Main.myPlayer, choice, quiz.CorrectIndex, quiz.Kind, quiz.ItemKey, quiz.Variant);
        }
        else
        {
            Packets.SendAnswer(choice);
        }
    }

    /// <summary>Multiplayer: the server says it is our turn. Offer a question, or decline.</summary>
    public static void ClientAsked()
    {
        LearnerPlayer? me = LearnerPlayer.Local;
        Quiz? quiz = me != null && Current == null && !ScreenBusy() && SafeToAsk(me.Player) ? BuildFor(me) : null;
        if (quiz == null)
        {
            Packets.SendDecline();
            return;
        }
        _myQuiz = quiz;
        Packets.SendOffer(quiz);
    }

    public static void ClientShow(int answerer, QuizKind kind, string itemKey, int variant, string[] options, int seconds)
    {
        // Null only if this game's book differs from the server's, which the game does not allow for this mod.
        if (Current is { Practice: true })
        {
            _myQuiz = null; // a real question takes the place of a practice one
            if (_lesson is { Finished: true } done)
            {
                // The last answer was already in; only its result was still on screen.
                _lesson = null;
                LearnerPlayer.Local?.FinishLesson(done);
            }
            else if (_lesson != null)
            {
                _lesson = null;
                Main.NewText("老师: the lesson stops here for a real question. Ask me again afterwards.", Color.LightGray);
            }
        }
        Current = MakeView(answerer, kind, itemKey, variant, options, Math.Max(1, seconds));
    }

    public static void ClientCancel()
    {
        // A practice question on screen means this player never saw the question being cancelled.
        if (Current == null || Current.Practice)
            return;
        Current = null;
        _myQuiz = null;
        Main.NewText("老师: the question was cancelled.", Color.LightGray);
    }

    /// <summary>Replays the question's clip, for the "hear it again" button.</summary>
    public static void SayQuestion()
    {
        if (Current is { Correct: < 0 } view)
            Voice.Say(view.QuestionClip);
    }

    /// <summary>The server says how a question ended.</summary>
    public static void ClientResult(int answerer, int chosen, int correctIndex, QuizKind kind, string itemKey, int variant)
    {
        // A real question replaces a practice one on screen. If a practice question is still there, this player
        // joined in the middle of the real one and never saw it: its result is not theirs.
        if (Current is { Practice: true })
            return;
        ShowResult(answerer, chosen, correctIndex, kind, itemKey, variant);
    }

    /// <summary>The answer is in. Rewards are shared by every player on this world; so are penalties, unless the server softens them.</summary>
    public static void ShowResult(int answerer, int chosen, int correctIndex, QuizKind kind, string itemKey, int variant)
    {
        bool correct = chosen == correctIndex;
        bool timedOut = chosen == byte.MaxValue;
        bool mine = answerer == Main.myPlayer;

        // Normally the question is on screen. Someone who joined in the middle of it has only the result.
        bool sawQuestion = Current != null;
        // A practice question is this player's own. A result from the server always belongs to a real question,
        // which would have replaced a practice one on screen.
        bool practice = Current is { Practice: true };
        QuizFace? face = Current?.Face ?? QuizFacts.Face(ChineseTerraria.Book, kind, itemKey, variant);
        if (Current != null)
        {
            Current.Chosen = chosen;
            Current.Correct = correctIndex;
            Current.CanAnswer = false;
            Current.TicksLeft = -1;
            Current.ResultTicks = ResultShownTicks;
        }

        // Say the right answer: the reply in a conversation; otherwise the sentence if it has a recording,
        // or else the phrase or word itself.
        Dialogue? dialogue = practice ? Current?.Dialogue : null;
        if (dialogue != null)
            Voice.Say(dialogue.ReplyClip);
        else
            Voice.Say(Voice.Has(face?.Clip) ? face!.Clip : ChineseTerraria.Book.Item(itemKey)?.Clip);

        LearnerPlayer? me = LearnerPlayer.Local;
        if (me != null)
        {
            // A conversation is not about any one word, so it leaves the scores alone.
            if (mine && _myQuiz != null && _myQuiz.Kind != QuizKind.Dialogue)
                me.RecordAnswer(_myQuiz.ItemKey, correct);
            // Someone who joined in the middle never saw the question, and is left out of its result.
            if (!practice && (mine || sawQuestion))
                me.ApplyResult(correct, mine);
        }
        _myQuiz = null;
        if (!practice)
            _ticksSinceQuiz = 0;

        bool alone = Main.netMode == NetmodeID.SinglePlayer || practice;
        bool softened = ModContent.GetInstance<LearnConfig>().SharedPenalty == SharedPenalty.Softened;
        string who = alone || answerer < 0 || answerer >= Main.maxPlayers ? "You" : Main.player[answerer].name;
        string verdict = correct ? "answered right" : timedOut ? "ran out of time" : "answered wrong";
        string fate = practice ? " (Practice: no reward or penalty.)" : alone ? "" : correct ? " Everyone is praised." : softened ? "" : " Everyone is scolded.";
        string reveal = face == null ? "" : $" {face.RevealHanzi} ({Glyphs.Fit(face.RevealPinyin)}) = {face.RevealEnglish.TrimEnd('.')}.";
        // In a conversation, also say what the reply the player picked would have meant.
        if (dialogue != null && !correct && chosen >= 0 && Current != null && chosen < Current.Options.Count
            && dialogue.Wrong.FirstOrDefault(w => Core.Dialogue.Option(w) == Current.Options[chosen]) is { } picked)
            reveal += $" You said: {picked.Hanzi} = {picked.English}";
        Main.NewText($"老师: {who} {verdict}.{reveal}{fate}", correct ? new Color(120, 230, 140) : new Color(240, 120, 110));
    }

    public override void UpdateUI(GameTime gameTime)
    {
        // The lesson goes on once the last result has left the screen and nothing else is open.
        if (_lesson != null && Current == null && !ScreenBusy())
            NextLessonQuestion();

        if (DialogueAfterChat)
        {
            DialogueAfterChat = false;
            Main.CloseNPCChatOrSign();
            StartDialogue();
        }
        if (LessonAfterChat)
        {
            LessonAfterChat = false;
            Main.CloseNPCChatOrSign();
            StartLesson();
        }
        if (PracticeAfterChat)
        {
            PracticeAfterChat = false;
            Main.CloseNPCChatOrSign();
            StartPractice();
        }

        // Track the number keys every tick, quiz or not, so a key already held when a question appears is not an answer.
        int pressed = -1;
        bool anyDown = false;
        for (int i = 0; i < AnswerKeys.Length; i++)
        {
            bool down = Main.keyState.IsKeyDown(AnswerKeys[i]);
            if (down && !_keyWasDown[i] && pressed < 0)
                pressed = i;
            _keyWasDown[i] = down;
            anyDown |= down;
        }
        if (!anyDown)
            _swallowNumberKeys = false;

        View? view = Current;
        if (view == null)
            return;

        if (view.Correct >= 0)
        {
            if (--view.ResultTicks <= 0)
                Current = null;
            return;
        }
        if (view.TicksLeft > 0)
            view.TicksLeft--;
        if (view.GraceTicks > 0)
            view.GraceTicks--;

        // Read the question aloud a moment after it appears. In singleplayer the game pauses its sounds on the tick
        // the pause begins, so a clip started any earlier would be cut off until the game resumes.
        if (!view.Spoken && view.GraceTicks <= 15)
        {
            view.Spoken = true;
            Voice.Say(view.QuestionClip);
        }

        // The number keys answer, unless the player is typing.
        bool typing = Main.drawingPlayerChat || Main.editSign || Main.editChest || Main.blockInput || DictionaryPanel.Typing;
        if (pressed >= 0 && !typing)
            Answer(pressed);
    }

    // ------------------------------------------------------------------ server

    /// <summary>The referee's view of the game. The rules themselves are in Core/Referee.cs.</summary>
    private sealed class Host : IRefereeHost
    {
        public IReadOnlyList<int> PlayersWhoCanBeAsked()
        {
            var players = new List<int>();
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                if (Main.player[i].active && !Main.player[i].dead)
                    players.Add(i);
            }
            return players;
        }

        public bool IsPresent(int player) => player >= 0 && player < Main.maxPlayers && Main.player[player].active;

        public bool BossAlive => QuizSystem.BossAlive();

        public void SendRequest(int toPlayer) => Packets.SendRequest(toPlayer);

        public void SendShow(int answerer, QuizKind kind, string itemKey, int variant, IReadOnlyList<string> options, int seconds) =>
            Packets.SendShow(answerer, kind, itemKey, variant, options, seconds);

        public void SendResult(int answerer, int chosen, int correctIndex, QuizKind kind, string itemKey, int variant) =>
            Packets.SendResult(answerer, chosen, correctIndex, kind, itemKey, variant);

        public void SendCancel() => Packets.SendCancel();
    }

    private static Referee? _referee;

    private static Referee Server => _referee ??= new Referee(ChineseTerraria.Book, new Host());

    private static void UpdateServer() => Server.Tick(IntervalTicks, AnswerSeconds);

    public static void ServerDeclined(int from) => Server.Declined(from);

    public static void ServerOffered(int from, QuizKind kind, string itemKey, int variant, string[] options) =>
        Server.Offered(from, kind, itemKey, variant, options);

    public static void ServerAnswered(int from, int choice) => Server.Answered(from, choice);
}
