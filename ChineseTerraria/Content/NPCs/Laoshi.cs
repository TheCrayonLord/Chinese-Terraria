using System.Collections.Generic;
using System.Linq;
using ChineseTerraria.Content.Items;
using ChineseTerraria.Core;
using ChineseTerraria.Systems;
using ChineseTerraria.UI;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.Personalities;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChineseTerraria.Content.NPCs;

/// <summary>
/// 老师, the teacher. She moves into a free house once a player has met ten phrases, greets you in Mandarin,
/// asks a practice question when you want one, and sells a few study things.
/// </summary>
[AutoloadHead]
public class Laoshi : ModNPC
{
    public const string ShopName = "Shop";

    /// <summary>The clip of the greeting she last gave, so it can be said again after the narration.</summary>
    public static string? LastGreetingClip { get; private set; }

    private static readonly System.Random Rng = new();

    public override void SetStaticDefaults()
    {
        // The sheet has the same layout as the Merchant's. See scripts/art/teacher.py.
        Main.npcFrameCount[Type] = 25;
        NPCID.Sets.ExtraFramesCount[Type] = 9;
        NPCID.Sets.AttackFrameCount[Type] = 4;
        NPCID.Sets.DangerDetectRange[Type] = 500;
        NPCID.Sets.AttackType[Type] = 0; // throws
        NPCID.Sets.AttackTime[Type] = 90;
        NPCID.Sets.AttackAverageChance[Type] = 30;
        NPCID.Sets.HatOffsetY[Type] = 2;

        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers { Velocity = 1f, Direction = 1 });

        NPC.Happiness
            .SetBiomeAffection<ForestBiome>(AffectionLevel.Like)
            .SetBiomeAffection<UndergroundBiome>(AffectionLevel.Dislike)
            .SetNPCAffection(NPCID.Guide, AffectionLevel.Like)
            .SetNPCAffection(NPCID.Wizard, AffectionLevel.Like)
            .SetNPCAffection(NPCID.GoblinTinkerer, AffectionLevel.Dislike);
    }

    public override void SetDefaults()
    {
        NPC.townNPC = true;
        NPC.friendly = true;
        NPC.width = 18;
        NPC.height = 40;
        NPC.aiStyle = NPCAIStyleID.Passive;
        NPC.damage = 10;
        NPC.defense = 15;
        NPC.lifeMax = 250;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
        NPC.knockBackResist = 0.5f;
        AnimationType = NPCID.Merchant;
    }

    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
    {
        bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
        {
            BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Surface,
            new FlavorTextBestiaryInfoElement("Mods.ChineseTerraria.Bestiary.Laoshi"),
        });
    }

    public override bool CanTownNPCSpawn(int numTownNPCs) => TeacherSystem.Unlocked;

    public override List<string> SetNPCNameList() => new() { "Li Laoshi", "Wang Laoshi", "Zhang Laoshi", "Chen Laoshi", "Liu Laoshi" };

    public override string GetChat()
    {
        LastGreetingClip = null;
        if (Main.dedServ)
            return "";
        Greeting? greeting = Greetings.Pick(ChineseTerraria.TeacherGreetings, Main.dayTime, Rng);
        LearnerPlayer? me = LearnerPlayer.Local;
        string progress = me == null ? "" : ProgressLine(me);
        if (greeting == null)
            return progress;
        // Said aloud by LearnerPlayer once it has narrated the conversation, so it is not started twice.
        LastGreetingClip = greeting.Clip;
        return $"{greeting.Hanzi}\n{Glyphs.Fit(greeting.Pinyin)}\n\"{greeting.English}\"\n\n{progress}";
    }

    private static string ProgressLine(LearnerPlayer me)
    {
        Progress p = me.Progress;
        int met = p.SeenKeys.Count;
        if (met < QuizBuilder.MinSeen)
            return "Go and mine, build and fight. I will name what you do.";
        string path = "";
        int done = GoalPath.Completed(ChineseTerraria.Path, p);
        if (done < ChineseTerraria.Path.Count)
        {
            GoalStage stage = ChineseTerraria.Path[done];
            Goal? next = stage.Goals.FirstOrDefault(g => !g.Done(p));
            Phrase? phrase = next == null ? null : ChineseTerraria.Book.Item(next.Keys[0]) as Phrase;
            if (phrase != null)
                path = $"Next on your path (\"{stage.Title}\", {stage.DoneCount(p)} of {stage.Goals.Count} done): "
                    + $"{phrase.Hanzi} ({Glyphs.Fit(phrase.Pinyin)}), {phrase.English}. ";
        }
        // Kept short: the game's conversation window shows about ten lines.
        return path + $"You have met {met} phrases and words and mastered {p.MasteredCount}. "
            + (me.LessonReady ? "Today's lesson is ready." : "Shall we chat in Chinese?");
    }

    public override void SetChatButtons(ref string button, ref string button2)
    {
        button = LearnerPlayer.Local is { LessonReady: true } ? "Today's lesson" : "Chat in Chinese";
        button2 = "Shop";
    }

    public override void OnChatButtonClicked(bool firstButton, ref string shopName)
    {
        if (!firstButton)
        {
            shopName = ShopName;
            return;
        }
        // The game is still drawing the conversation when this runs, so it is closed on the next update,
        // and the question opens then.
        if (LearnerPlayer.Local is { LessonReady: true })
            QuizSystem.LessonAfterChat = true;
        else
            QuizSystem.DialogueAfterChat = true;
    }

    public override void AddShops()
    {
        // She stocks more as the world's bosses fall; each step also brings a new piece of calligraphy.
        int Scroll(string name) => Mod.Find<ModItem>("Calligraphy" + name).Type;
        new NPCShop(Type, ShopName)
            .Add<PocketDictionary>()
            .Add<QuizBell>()
            .Add<PraiseScroll>()
            .Add(Scroll("Xue"))
            .Add<ScholarsBrush>(Condition.DownedEyeOfCthulhu)
            .Add(Scroll("Yong"), Condition.DownedEyeOfCthulhu)
            .Add<JadePendant>(Condition.DownedEowOrBoc)
            .Add<InkStone>(Condition.DownedSkeletron)
            .Add(Scroll("Shi"), Condition.DownedSkeletron)
            .Add<MastersScroll>(Condition.Hardmode)
            .Add(Scroll("Fu"), Condition.Hardmode)
            .Add(Scroll("Dao"), Condition.DownedMechBossAny)
            .Add<TeachersFan>(Condition.DownedPlantera)
            .Add(Scroll("Long"), Condition.DownedPlantera)
            .Add(Scroll("Shou"), Condition.DownedGolem)
            .Add(Scroll("Tian"), Condition.DownedMoonLord)
            .Register();
    }

    public override void TownNPCAttackStrength(ref int damage, ref float knockback)
    {
        damage = 16;
        knockback = 4f;
    }

    public override void TownNPCAttackCooldown(ref int cooldown, ref int randExtraCooldown)
    {
        cooldown = 30;
        randExtraCooldown = 30;
    }

    public override void TownNPCAttackProj(ref int projType, ref int attackDelay)
    {
        projType = ModContent.ProjectileType<Projectiles.ThrownBook>();
        attackDelay = 1;
    }

    public override void TownNPCAttackProjSpeed(ref float multiplier, ref float gravityCorrection, ref float randomOffset)
    {
        multiplier = 11f;
        randomOffset = 1.5f;
    }
}
