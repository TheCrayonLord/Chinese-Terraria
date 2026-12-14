using System;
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

        /// <summary>The clip the player may hear before answering, or null when hearing it would give the answer away.</summary>
        public string? QuestionClip =>
            Kind is QuizKind.Meaning or QuizKind.Listening or QuizKind.Sentence ? Face.Clip : null;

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
    private const int RetryTicks = 60 * 10;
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

    public override void OnWorldUnload() => Reset();

    private static void Reset()
    {
        Current = null;
        _myQuiz = null;
        _ticksSinceQuiz = 0;
        _phase = Phase.Idle;
        _askedThisRound.Clear();
        _turns = new TurnOrder();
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

        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            Quiz quiz = _myQuiz!;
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
        Current = MakeView(answerer, kind, itemKey, variant, options, Math.Max(1, seconds));
    }

    public static void ClientCancel()
    {
        if (Current == null)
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

    /// <summary>The answer is in. Rewards are shared by every player on this world; so are penalties, unless the server softens them.</summary>
    public static void ShowResult(int answerer, int chosen, int correctIndex, QuizKind kind, string itemKey, int variant)
    {
        bool correct = chosen == correctIndex;
        bool timedOut = chosen == byte.MaxValue;
        bool mine = answerer == Main.myPlayer;

        // Normally the question is on screen. Someone who joined in the middle of it has only the result.
        bool sawQuestion = Current != null;
        QuizFace? face = Current?.Face ?? QuizFacts.Face(ChineseTerraria.Book, kind, itemKey, variant);
        if (Current != null)
        {
            Current.Chosen = chosen;
            Current.Correct = correctIndex;
            Current.CanAnswer = false;
            Current.TicksLeft = -1;
            Current.ResultTicks = ResultShownTicks;
        }

        // Say the right answer: the sentence if it has a recording, otherwise the phrase or word itself.
        Voice.Say(Voice.Has(face?.Clip) ? face!.Clip : ChineseTerraria.Book.Item(itemKey)?.Clip);

        LearnerPlayer? me = LearnerPlayer.Local;
        if (me != null)
        {
            if (mine && _myQuiz != null)
                me.RecordAnswer(_myQuiz.ItemKey, correct);
            // Someone who joined in the middle never saw the question, and is left out of its result.
            if (mine || sawQuestion)
                me.ApplyResult(correct, mine);
        }
        _myQuiz = null;
        _ticksSinceQuiz = 0;

        bool alone = Main.netMode == NetmodeID.SinglePlayer;
        bool softened = ModContent.GetInstance<LearnConfig>().SharedPenalty == SharedPenalty.Softened;
        string who = alone || answerer < 0 || answerer >= Main.maxPlayers ? "You" : Main.player[answerer].name;
        string verdict = correct ? "answered right" : timedOut ? "ran out of time" : "answered wrong";
        string fate = alone ? "" : correct ? " Everyone is praised." : softened ? "" : " Everyone is scolded.";
        string reveal = face == null ? "" : $" {face.RevealHanzi} ({Glyphs.Fit(face.RevealPinyin)}) = {face.RevealEnglish}.";
        Main.NewText($"老师: {who} {verdict}.{reveal}{fate}", correct ? new Color(120, 230, 140) : new Color(240, 120, 110));
    }

    public override void UpdateUI(GameTime gameTime)
    {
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
        bool typing = Main.drawingPlayerChat || Main.editSign || Main.editChest || Main.blockInput;
        if (pressed >= 0 && !typing)
            Answer(pressed);
    }

    // ------------------------------------------------------------------ server

    private enum Phase { Idle, Asking, Running }

    private const int AskTimeoutTicks = 60 * 3;

    private static Phase _phase;
    private static TurnOrder _turns = new();
    private static readonly HashSet<int> _askedThisRound = new();
    private static int _phasePlayer;
    private static int _phaseTicks;
    private static QuizKind _kind;
    private static string _itemKey = "";
    private static int _variant, _optionCount, _correctIndex;

    private static void UpdateServer()
    {
        switch (_phase)
        {
            case Phase.Idle:
                if (++_ticksSinceQuiz < IntervalTicks)
                    return;
                if (BossAlive())
                {
                    _ticksSinceQuiz = Math.Max(0, IntervalTicks - RetryTicks);
                    return;
                }
                _askedThisRound.Clear();
                AskNextPlayer();
                break;

            case Phase.Asking:
                if (--_phaseTicks <= 0 || !Main.player[_phasePlayer].active)
                    AskNextPlayer();
                break;

            case Phase.Running:
                if (!Main.player[_phasePlayer].active)
                {
                    Packets.SendCancel();
                    EndRound(0);
                }
                else if (--_phaseTicks <= 0)
                {
                    FinishRunning(byte.MaxValue);
                }
                break;
        }
    }

    /// <summary>Ask the next player in turn who has not been asked this round; give up for a while when nobody is left.</summary>
    private static void AskNextPlayer()
    {
        var candidates = new List<int>();
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player player = Main.player[i];
            if (player.active && !player.dead && !_askedThisRound.Contains(i))
                candidates.Add(i);
        }

        int? next = _turns.Next(candidates);
        if (next == null)
        {
            EndRound(Math.Max(0, IntervalTicks - RetryTicks));
            return;
        }

        _askedThisRound.Add(next.Value);
        _phase = Phase.Asking;
        _phasePlayer = next.Value;
        _phaseTicks = AskTimeoutTicks;
        Packets.SendRequest(next.Value);
    }

    private static void EndRound(int ticksAlreadyWaited)
    {
        _phase = Phase.Idle;
        _ticksSinceQuiz = ticksAlreadyWaited;
        _askedThisRound.Clear();
    }

    public static void ServerDeclined(int from)
    {
        if (_phase == Phase.Asking && from == _phasePlayer)
            AskNextPlayer();
    }

    public static void ServerOffered(int from, QuizKind kind, string itemKey, int variant, string[] options)
    {
        if (_phase != Phase.Asking || from != _phasePlayer)
            return;

        // The server works out the right answer itself, from its own copy of the book.
        // A question it could not have asked is treated as "cannot be asked right now".
        int correctIndex = QuizFacts.Check(ChineseTerraria.Book, kind, itemKey, variant, options);
        if (correctIndex < 0)
        {
            AskNextPlayer();
            return;
        }

        int seconds = AnswerSeconds;
        _phase = Phase.Running;
        _phaseTicks = seconds * 60;
        _kind = kind;
        _itemKey = itemKey;
        _variant = variant;
        _optionCount = options.Length;
        _correctIndex = correctIndex;
        Packets.SendShow(from, kind, itemKey, variant, options, seconds);
    }

    public static void ServerAnswered(int from, int choice)
    {
        if (_phase == Phase.Running && from == _phasePlayer && choice >= 0 && choice < _optionCount)
            FinishRunning(choice);
    }

    private static void FinishRunning(int chosen)
    {
        Packets.SendResult(_phasePlayer, chosen, _correctIndex, _kind, _itemKey, _variant);
        EndRound(0);
    }
}
