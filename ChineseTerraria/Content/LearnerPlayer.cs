using System;
using System.Collections.Generic;
using System.Linq;
using ChineseTerraria.Content.Buffs;
using ChineseTerraria.Core;
using ChineseTerraria.Systems;
using ChineseTerraria.UI;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ChineseTerraria.Content;

/// <summary>One character's learning: what they have met, how well they know it, and the hooks that notice what they do.</summary>
public class LearnerPlayer : ModPlayer
{
    public Progress Progress { get; private set; } = new();

    private readonly NarrationThrottle _throttle = new();

    /// <summary>Wearing the Scholar's Brush: praise lasts half as long again and adds a little damage.</summary>
    public bool Brush;
    /// <summary>Wearing the Jade Pendant: a scolding does not lower defence.</summary>
    public bool Pendant;
    /// <summary>The lesson in progress was started with an Ink Stone, not by the teacher.</summary>
    public bool ExtraLesson;

    public override void ResetEffects()
    {
        Brush = false;
        Pendant = false;
    }

    /// <summary>How long a praise of this length lasts for this player.</summary>
    public int PraiseTicks(int ticks) => Brush ? ticks * 3 / 2 : ticks;

    public static LearnerPlayer? Local =>
        Main.dedServ || Main.gameMenu || Main.myPlayer < 0 || Main.myPlayer >= Main.maxPlayers || !Main.LocalPlayer.active
            ? null
            : Main.LocalPlayer.GetModPlayer<LearnerPlayer>();

    /// <summary>
    /// The local player did something. Narrate it if there is a phrase for it.
    /// <paramref name="fallback"/> is tried when there is no phrase for the exact target.
    /// </summary>
    /// <param name="count">How many things were involved. From two up, the teacher counts them: 捡三块石头.</param>
    public static void Notice(ActionKind kind, string target, string? fallback = null, int count = 1)
    {
        LearnerPlayer? me = Local;
        if (me == null)
            return;
        Phrase? phrase = ChineseTerraria.Book.Find(kind, target);
        if (phrase == null && fallback != null)
            phrase = ChineseTerraria.Book.Find(kind, fallback);
        if (phrase == null)
            return;

        bool first = me.Progress.MarkSeen(phrase.Key);
        foreach (Word word in phrase.Words)
            me.Progress.MarkSeen(word.Key);
        if (!me._throttle.ShouldNarrate(phrase.Key, Main.GameUpdateCount / 60.0))
            return;

        // Once a phrase has been answered right, the teacher says it as a whole sentence: "I mined stone".
        StudyConfig study = ModContent.GetInstance<StudyConfig>();
        bool hideEnglish = study.HideEnglishWhenMastered && me.Progress.IsMastered(phrase.Key);
        Sentence? sentence = null;
        if (!first && me.Progress.Box(phrase.Key) >= 1 && study.NarrateSentences)
            sentence = Sentences.Make(phrase, Sentences.Past);
        // Not the first time: a new phrase is introduced word by word before it is counted.
        Counted? counted = !first && count >= 2 && study.CountThings ? Counting.Make(ChineseTerraria.Book, phrase, count) : null;
        if (counted != null)
        {
            // The number and the counter word are words to learn too.
            foreach (Word word in counted.Words)
                me.Progress.MarkSeen(word.Key);
            NarrationLine.Show(counted, hideEnglish);
        }
        else if (sentence != null)
        {
            foreach (string grammar in sentence.GrammarWords)
            {
                if (ChineseTerraria.Book.WordByHanzi(grammar) is { } word)
                    me.Progress.MarkSeen(word.Key);
            }
            NarrationLine.Show(sentence, "Sentences/" + phrase.ClipName, hideEnglish);
        }
        else
        {
            NarrationLine.Show(phrase, withWords: first, hideEnglish);
        }
    }

    // ------------------------------------------------------------------ things the player does

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Player.whoAmI != Main.myPlayer || target.life > 0)
            return;
        if (NPCID.Search.TryGetName(target.type, out string name))
            Notice(ActionKind.Kill, name, Variants.Enemy(name));
    }

    public override bool OnPickup(Item item)
    {
        if (Player.whoAmI == Main.myPlayer && ItemID.Search.TryGetName(item.type, out string name))
            Notice(ActionKind.Pickup, name, count: item.stack);
        return true;
    }

    public override void ModifyCaughtFish(Item fish)
    {
        if (Player.whoAmI == Main.myPlayer && ItemID.Search.TryGetName(fish.type, out string name))
            Notice(ActionKind.Fish, name, Targets.Any);
    }

    public override void PostBuyItem(NPC vendor, Item[] shopInventory, Item item)
    {
        if (Player.whoAmI == Main.myPlayer)
            Notice(ActionKind.Buy, ItemID.Search.TryGetName(item.type, out string name) ? name : Targets.Any, Targets.Any);
    }

    public override void PostSellItem(NPC vendor, Item[] shopInventory, Item item)
    {
        if (Player.whoAmI == Main.myPlayer)
            Notice(ActionKind.Sell, ItemID.Search.TryGetName(item.type, out string name) ? name : Targets.Any, Targets.Any);
    }

    public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource)
    {
        if (Player.whoAmI == Main.myPlayer)
            Notice(ActionKind.Event, "Death");
    }

    public override void OnRespawn()
    {
        if (Player.whoAmI == Main.myPlayer)
            Notice(ActionKind.Event, "Respawn");
    }

    // ------------------------------------------------------------------ things that happen around the player

    private const int PlaceCheckTicks = 60;

    private int _talkingTo = -1;
    private string? _place, _placeSeen;
    private int _placeTimer;
    private bool _worldKnown, _day, _rain, _bloodMoon, _eclipse, _asleep;

    // Armour and accessory slots that do something (the rest of the array is vanity and dye).
    private const int WornSlots = 10;
    private readonly int[] _worn = new int[WornSlots];
    private bool _wornKnown;
    private int _mount = -1;
    private bool _teacherAsked;

    private static Dictionary<int, string>? _mountNames;

    /// <summary>The game's own name for a mount. Minecarts and horses come in many kinds, which all count as one.</summary>
    private static string? MountName(int type)
    {
        if (_mountNames == null)
        {
            _mountNames = new Dictionary<int, string>();
            foreach (System.Reflection.FieldInfo field in typeof(MountID).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                if (field.IsLiteral && field.GetRawConstantValue() is int id)
                    _mountNames.TryAdd(id, field.Name);
            }
        }
        if (!_mountNames.TryGetValue(type, out string? name))
            return null;
        if (name.Contains("Minecart"))
            return "Minecart";
        return name.Contains("Horse") ? "PaintedHorse" : name;
    }

    public override void OnEnterWorld()
    {
        _talkingTo = -1;
        _place = _placeSeen = null;
        _worldKnown = false;
        _wornKnown = false;
        _mount = -1;
        _teacherAsked = false;
        _bossesDown = null;

        if (Player.whoAmI == Main.myPlayer && Progress.SeenKeys.Count == 0)
        {
            string dictionary = ChineseTerraria.DictionaryKey?.GetAssignedKeys().FirstOrDefault() ?? "K";
            string practice = ChineseTerraria.PracticeKey?.GetAssignedKeys().FirstOrDefault() ?? "L";
            Main.NewText("老师 (lǎoshī, teacher): 你好! I will name what you do in Mandarin. Mine, build, craft or fight to begin.", new Color(255, 225, 120));
            Main.NewText($"老师: press {dictionary} for your dictionary and {practice} to practise. Every few minutes I will ask you a question.", new Color(255, 225, 120));
        }
    }

    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer || Main.dedServ)
            return;

        WatchBosses();

        // Talking to a townsperson.
        int talking = Player.talkNPC;
        if (talking != _talkingTo)
        {
            _talkingTo = talking;
            if (talking >= 0 && talking < Main.maxNPCs && Main.npc[talking].active)
            {
                if (Main.npc[talking].type == ModContent.NPCType<NPCs.Laoshi>())
                {
                    Notice(ActionKind.Talk, Targets.Teacher);
                    // She has just greeted the player aloud; the greeting is heard, not the narration.
                    Voice.Say(NPCs.Laoshi.LastGreetingClip);
                }
                else if (NPCID.Search.TryGetName(Main.npc[talking].type, out string name))
                {
                    Notice(ActionKind.Talk, name);
                }
            }
        }

        // Walking into a different kind of place. It has to hold for two checks, so a border does not flicker.
        if (++_placeTimer >= PlaceCheckTicks)
        {
            _placeTimer = 0;
            string? now = Player.dead ? null : CurrentPlace();
            if (now != null && now == _placeSeen && now != _place)
            {
                _place = now;
                Notice(ActionKind.Enter, now);
            }
            _placeSeen = now;
        }

        if (Main.GameUpdateCount % 120 == 7)
            CheckGoals();

        // The teacher moves in once someone has met enough phrases. The world remembers.
        if (!_teacherAsked && Main.GameUpdateCount % 60 == 0
            && Progress.SeenKeys.Count(k => !k.StartsWith("word:")) >= TeacherSystem.PhrasesToArrive)
        {
            _teacherAsked = true;
            if (Main.netMode == NetmodeID.MultiplayerClient)
                Net.Packets.SendTeacherUnlock();
            else
                TeacherSystem.Unlocked = true;
        }

        // Putting on armour or an accessory. The first look only remembers what is already worn. Something
        // moved from one slot to another is not new, and when several things change in the same instant
        // (a loadout swap) only the first is named, armour before accessories.
        string? putOn = null;
        int[] before = (int[])_worn.Clone();
        for (int slot = 0; slot < WornSlots && slot < Player.armor.Length; slot++)
        {
            int type = Player.armor[slot]?.type ?? 0;
            if (type != _worn[slot])
            {
                _worn[slot] = type;
                if (_wornKnown && putOn == null && type > 0 && Array.IndexOf(before, type) < 0
                    && ItemID.Search.TryGetName(type, out string item)
                    && ChineseTerraria.Book.Find(ActionKind.Wear, item) != null)
                    putOn = item;
            }
        }
        _wornKnown = true;
        if (putOn != null)
            Notice(ActionKind.Wear, putOn);

        // Getting on a mount.
        int mount = Player.mount.Active ? Player.mount.Type : -1;
        if (mount != _mount)
        {
            _mount = mount;
            if (mount >= 0 && MountName(mount) is { } mountName)
                Notice(ActionKind.Ride, mountName);
        }

        // The sky and the player's own state. The first look only remembers; after that, changes are spoken.
        bool day = Main.dayTime, rain = Main.raining, bloodMoon = Main.bloodMoon, eclipse = Main.eclipse;
        bool asleep = Player.sleeping.isSleeping;
        if (_worldKnown)
        {
            if (eclipse && !_eclipse)
                Notice(ActionKind.Event, "Eclipse");
            else if (bloodMoon && !_bloodMoon)
                Notice(ActionKind.Event, "BloodMoon");
            else if (day != _day)
                Notice(ActionKind.Event, day ? "Day" : "Night");
            else if (rain && !_rain && Player.ZoneOverworldHeight)
                Notice(ActionKind.Event, "Rain");
            else if (asleep && !_asleep)
                Notice(ActionKind.Event, "Sleep");
        }
        // Rain counts as noticed only once the player has been on the surface in it, so that coming up from
        // a cave into the rain is still named.
        bool rainNoticed = rain && (_rain || Player.ZoneOverworldHeight);
        (_worldKnown, _day, _rain, _bloodMoon, _eclipse, _asleep) = (true, day, rainNoticed, bloodMoon, eclipse, asleep);
    }

    /// <summary>The most particular place the player is in; one of the names in <see cref="Targets.Places"/>.</summary>
    private string? CurrentPlace()
    {
        Player p = Player;
        if (p.ZoneUnderworldHeight) return "Underworld";
        if (p.ZoneDungeon) return "Dungeon";
        if (p.ZoneMeteor) return "Meteor";
        if (p.ZoneGlowshroom) return "Mushroom";
        if (p.ZoneCorrupt) return "Corruption";
        if (p.ZoneCrimson) return "Crimson";
        if (p.ZoneHallow) return "Hallow";
        if (p.ZoneGraveyard) return "Graveyard";
        if (p.ZoneJungle) return "Jungle";
        if (p.ZoneSnow) return "Snow";
        if (p.ZoneSkyHeight) return "Space";
        if (p.ZoneBeach) return "Ocean";
        if (p.ZoneDesert) return "Desert";
        if (p.ZoneRockLayerHeight) return "Caverns";
        if (p.ZoneForest) return "Forest";
        return null;
    }

    // ------------------------------------------------------------------ bosses

    /// <summary>
    /// The world's record of each boss having been defeated, what the teacher starts selling then, and which of
    /// her lines fits. Read from the world's own flags, which every player's game has, so this needs no messages
    /// in multiplayer.
    /// </summary>
    private static readonly (Func<bool> Down, string When, string? NewStock)[] Bosses =
    {
        (() => NPC.downedSlimeKing, Greetings.Boss, null),
        (() => NPC.downedBoss1, Greetings.Boss, "the Scholar's Brush, and calligraphy 永"),
        (() => NPC.downedBoss2, Greetings.Boss, "the Jade Pendant"),
        (() => NPC.downedQueenBee, Greetings.Boss, null),
        (() => NPC.downedDeerclops, Greetings.Boss, null),
        (() => NPC.downedBoss3, Greetings.Boss, "the Ink Stone, and calligraphy 师"),
        (() => Main.hardMode, Greetings.Hardmode, "the Master's Scroll, and calligraphy 福"),
        (() => NPC.downedQueenSlime, Greetings.Boss, null),
        (() => NPC.downedMechBossAny, Greetings.Boss, "calligraphy 道"),
        (() => NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3, Greetings.Boss, null),
        (() => NPC.downedPlantBoss, Greetings.Boss, "the Teacher's Fan, and calligraphy 龙"),
        (() => NPC.downedGolemBoss, Greetings.Boss, "calligraphy 寿"),
        (() => NPC.downedFishron, Greetings.Boss, null),
        (() => NPC.downedEmpressOfLight, Greetings.Boss, null),
        (() => NPC.downedAncientCultist, Greetings.Boss, null),
        (() => NPC.downedMoonlord, Greetings.MoonLord, "calligraphy 天"),
    };

    private static readonly Random BossRng = new();
    private bool[]? _bossesDown;

    /// <summary>When a boss is defeated for the first time in this world, the teacher says so, and what is new in her shop.</summary>
    private void WatchBosses()
    {
        if (_bossesDown == null)
        {
            // Just arrived: what is already defeated is not news.
            _bossesDown = Bosses.Select(b => b.Down()).ToArray();
            return;
        }
        string? when = null;
        var stock = new List<string>();
        for (int i = 0; i < Bosses.Length; i++)
        {
            if (_bossesDown[i] || !Bosses[i].Down())
                continue;
            _bossesDown[i] = true;
            // The rarest occasion wins when two are recorded at once.
            if (when == null || Bosses[i].When != Greetings.Boss)
                when = Bosses[i].When;
            if (Bosses[i].NewStock != null)
                stock.Add(Bosses[i].NewStock!);
        }
        if (when == null)
            return;

        var clips = new List<string>();
        Greeting? praise = Greetings.PickFor(ChineseTerraria.TeacherGreetings, when, BossRng);
        if (praise != null)
        {
            Main.NewText($"老师: {Glyphs.Fit(praise.Hanzi)} ({Glyphs.Fit(praise.Pinyin)}) {praise.English}", Draw2.Gold);
            clips.Add(praise.Clip);
        }
        Greeting? news = stock.Count > 0 ? Greetings.PickFor(ChineseTerraria.TeacherGreetings, Greetings.Stock, BossRng) : null;
        if (news != null)
        {
            Main.NewText($"老师: {Glyphs.Fit(news.Hanzi)} ({Glyphs.Fit(news.Pinyin)}) {news.English} "
                + $"New in my shop: {string.Join("; ", stock)}.", Draw2.Gold);
            clips.Add(news.Clip);
        }
        Voice.SayAfter(clips);
    }

    // ------------------------------------------------------------------ the quiz

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        // The number keys answer the quiz and must not also switch the hotbar.
        if (QuizSystem.SuppressHotbarKeys)
        {
            triggersSet.Hotbar1 = false;
            triggersSet.Hotbar2 = false;
            triggersSet.Hotbar3 = false;
            triggersSet.Hotbar4 = false;
        }
    }

    /// <summary>
    /// Reward or penalty. In multiplayer every player gets the reward, whoever answered; whether the
    /// others share the penalty is the server's choice.
    /// </summary>
    /// <param name="answeredByMe">This player is the one who was asked.</param>
    public void ApplyResult(bool correct, bool answeredByMe)
    {
        if (Player.whoAmI != Main.myPlayer || !Player.active)
            return;
        if (correct)
        {
            int ticks = answeredByMe ? TeachersPraise.DurationFor(Progress.Streak) : TeachersPraise.DurationTicks;
            Player.AddBuff(ModContent.BuffType<TeachersPraise>(), PraiseTicks(ticks), quiet: false);
            return;
        }

        LearnConfig config = ModContent.GetInstance<LearnConfig>();
        if (!answeredByMe && config.SharedPenalty == SharedPenalty.Softened)
            return;

        Player.AddBuff(ModContent.BuffType<TeachersScolding>(), TeachersScolding.DurationTicks, quiet: false);
        if (!config.HarshMode || Player.dead || Player.ghost)
            return;

        int loss = Math.Min(Player.statLifeMax2 / 4, Player.statLife - 1);
        if (loss <= 0)
            return;
        Player.statLife -= loss;
        CombatText.NewText(Player.Hitbox, CombatText.DamagedFriendly, loss);
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.PlayerLifeMana, number: Player.whoAmI);
    }

    /// <summary>Records the local player's own answer, and cheers for streaks and new ranks.</summary>
    public void RecordAnswer(string itemKey, bool correct)
    {
        Rank before = Progress.Rank;
        Progress.Record(itemKey, correct);
        if (!correct)
            return;

        var gold = new Color(255, 225, 120);
        (string hanzi, string pinyin, string english)? cheer = Progress.Streak switch
        {
            3 => ("连对三次", "lián duì sān cì", "three right in a row"),
            5 => ("连对五次", "lián duì wǔ cì", "five right in a row"),
            10 => ("连对十次", "lián duì shí cì", "ten right in a row"),
            20 => ("连对二十次", "lián duì èrshí cì", "twenty right in a row"),
            _ => null,
        };
        if (cheer is { } c)
            Main.NewText($"老师: {c.hanzi}! ({Glyphs.Fit(c.pinyin)}: {c.english}). Your praise lasts longer.", gold);

        Rank after = Progress.Rank;
        if (after > before)
        {
            (string hanzi, string pinyin, string english) = Ranks.Title(after);
            string news = after switch
            {
                Rank.Apprentice => "The teacher will now also ask by ear and from English to Chinese.",
                Rank.Scholar => "The teacher will now also ask about pinyin, tones and whole sentences.",
                _ => "You have mastered a great deal. Keep going!",
            };
            Main.NewText($"老师: you are now {hanzi} ({Glyphs.Fit(pinyin)}), {english}. {news}", gold);
        }
    }

    // ------------------------------------------------------------------ saving

    /// <summary>How many stages of the teacher's path this character has been rewarded for.</summary>
    public int GoalsClaimed { get; private set; }
    /// <summary>The graduation cap for finishing the path has been handed over.</summary>
    public bool CapGiven { get; private set; }

    /// <summary>Rewards each stage of the path the first time it is found complete.</summary>
    private void CheckGoals()
    {
        IReadOnlyList<GoalStage> path = ChineseTerraria.Path;
        int done = GoalPath.Completed(path, Progress);
        if (!CapGiven && path.Count > 0 && done >= path.Count)
        {
            // Once, for the whole path; also for a character who finished it before the cap existed.
            CapGiven = true;
            Player.QuickSpawnItem(Player.GetSource_GiftOrReward(), ModContent.ItemType<Items.GraduationCap>());
            Main.NewText("老师: 毕业了! (bìyè le, you have graduated!) This cap is yours.", Draw2.Gold);
        }
        if (GoalsClaimed >= done)
            return;
        // Usually one goal at a time; a character from before the path existed may have finished several already.
        int earned = done - GoalsClaimed;
        GoalStage last = path[done - 1];
        GoalsClaimed = done;
        Player.QuickSpawnItem(Player.GetSource_GiftOrReward(), ModContent.ItemType<Items.PraiseScroll>(), earned);
        string what = earned == 1
            ? $"goal {done} of {path.Count} done: \"{last.Title}\". A scroll for you."
            : $"you have already done {earned} goals of my path, up to \"{last.Title}\". {earned} scrolls for you.";
        string next = done < path.Count
            ? $"Next: \"{path[done].Title}\". The dictionary shows what to do."
            : "That was the last one. You have walked the whole path!";
        Main.NewText($"老师: {what} {next}", Draw2.Gold);
    }

    /// <summary>The calendar day of the last finished lesson (see <see cref="Lesson.DayNumber"/>), and how many were finished.</summary>
    public int LessonDay { get; private set; }
    public int LessonsDone { get; private set; }

    /// <summary>The teacher has a lesson for this player today.</summary>
    public bool LessonAvailable => LessonDay != Lesson.DayNumber(DateTime.Now);

    /// <summary>There is a lesson today and the player has met enough for one.</summary>
    public bool LessonReady =>
        LessonAvailable && Lesson.Plan(ChineseTerraria.Book, Progress, StudyConfig.For(Progress, false, _ => false)) != null;

    /// <summary>The lesson is over: remember the day and hand out the reward.</summary>
    public void FinishLesson(Lesson lesson)
    {
        if (ExtraLesson)
        {
            // An Ink Stone's lesson: no daily reward, but a scroll for a perfect score.
            ExtraLesson = false;
            LessonsDone++;
            bool perfect = lesson.Total > 0 && lesson.Right >= lesson.Total;
            if (perfect)
                Player.QuickSpawnItem(Player.GetSource_GiftOrReward(),
                    Main.hardMode ? ModContent.ItemType<Items.MastersScroll>() : ModContent.ItemType<Items.PraiseScroll>());
            Main.NewText($"老师: extra lesson over. {lesson.Right} of {lesson.Total} right. "
                + (perfect ? "很好! (hěn hǎo, very good!) A scroll for a perfect score." : "加油! (jiāyóu, keep it up!) All right earns a scroll."), Draw2.Gold);
            return;
        }
        bool first = LessonAvailable;
        LessonDay = Lesson.DayNumber(DateTime.Now);
        LessonsDone++;
        string score = $"{lesson.Right} of {lesson.Total} right.";
        // The reward is for the first lesson of the day only.
        LessonReward reward = first ? lesson.Reward : LessonReward.Encouragement;
        if (reward >= LessonReward.Praise)
            Player.AddBuff(ModContent.BuffType<TeachersPraise>(), PraiseTicks(TeachersPraise.DurationFor(100)), quiet: false);
        if (reward == LessonReward.PraiseAndScroll)
            Player.QuickSpawnItem(Player.GetSource_GiftOrReward(), ModContent.ItemType<Items.PraiseScroll>());
        string words = reward switch
        {
            LessonReward.PraiseAndScroll => "很好! (hěn hǎo, very good!) Take this scroll, and my praise.",
            LessonReward.Praise => "很好! (hěn hǎo, very good!) You have my praise.",
            _ => "加油! (jiāyóu, keep it up!) Come back tomorrow for another lesson.",
        };
        Main.NewText($"老师: lesson over. {score} {Glyphs.Fit(words)}", Draw2.Gold);
    }

    public override void SaveData(TagCompound tag)
    {
        tag["goalsClaimed"] = GoalsClaimed;
        tag["capGiven"] = CapGiven;
        tag["lessonDay"] = LessonDay;
        tag["lessonsDone"] = LessonsDone;
        var rows = Progress.Export().ToList();
        tag["keys"] = rows.Select(r => r.Key).ToList();
        tag["right"] = rows.Select(r => r.Right).ToList();
        tag["wrong"] = rows.Select(r => r.Wrong).ToList();
        tag["box"] = rows.Select(r => r.Box).ToList();
        tag["due"] = rows.Select(r => r.Due).ToList();
        tag["sequence"] = Progress.Sequence;
        tag["streak"] = Progress.Streak;
        tag["bestStreak"] = Progress.BestStreak;
        tag["everMastered"] = rows.Select(r => r.EverMastered).ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        Progress = new Progress();
        GoalsClaimed = tag.ContainsKey("goalsClaimed") ? tag.GetInt("goalsClaimed") : 0;
        CapGiven = tag.ContainsKey("capGiven") && tag.GetBool("capGiven");
        LessonDay = tag.ContainsKey("lessonDay") ? tag.GetInt("lessonDay") : 0;
        LessonsDone = tag.ContainsKey("lessonsDone") ? tag.GetInt("lessonsDone") : 0;
        if (!tag.ContainsKey("keys") || !tag.ContainsKey("right") || !tag.ContainsKey("wrong"))
            return;
        IList<string> keys = tag.GetList<string>("keys");
        IList<int> right = tag.GetList<int>("right");
        IList<int> wrong = tag.GetList<int>("wrong");
        // Saves from before spaced repetition have no boxes: start those from the scores.
        IList<int>? box = tag.ContainsKey("box") ? tag.GetList<int>("box") : null;
        IList<int>? due = tag.ContainsKey("due") ? tag.GetList<int>("due") : null;
        IList<bool>? ever = tag.ContainsKey("everMastered") ? tag.GetList<bool>("everMastered") : null;
        int count = Math.Min(keys.Count, Math.Min(right.Count, wrong.Count));
        var rows = new List<(string, int, int, int, int, bool)>();
        for (int i = 0; i < count; i++)
        {
            int b = box != null && i < box.Count ? box[i] : Math.Clamp(right[i] - wrong[i], 0, 2);
            rows.Add((keys[i], right[i], wrong[i], b, due != null && i < due.Count ? due[i] : 0, ever != null && i < ever.Count && ever[i]));
        }
        PhraseBook book = ChineseTerraria.Book;
        Progress = Progress.Import(rows, tag.GetInt("sequence"), tag.GetInt("streak"), tag.GetInt("bestStreak"), book);

        // Older saves know phrases only; their words count as met too.
        foreach (string key in Progress.SeenKeys.ToList())
        {
            if (book.ByKey(key) is { } phrase)
            {
                foreach (Word word in phrase.Words)
                    Progress.MarkSeen(word.Key);
            }
        }
    }
}
