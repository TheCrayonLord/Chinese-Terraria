using System;
using System.Collections.Generic;
using System.Linq;
using ChineseTerraria.Content.Buffs;
using ChineseTerraria.Core;
using ChineseTerraria.Systems;
using ChineseTerraria.UI;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ChineseTerraria.Content;

/// <summary>One character's learning: what they have seen, their scores, and the hooks that notice their actions.</summary>
public class LearnerPlayer : ModPlayer
{
    public Progress Progress { get; private set; } = new();

    private readonly NarrationThrottle _throttle = new();

    public static LearnerPlayer? Local =>
        Main.dedServ || Main.gameMenu || Main.myPlayer < 0 || Main.myPlayer >= Main.maxPlayers || !Main.LocalPlayer.active
            ? null
            : Main.LocalPlayer.GetModPlayer<LearnerPlayer>();

    /// <summary>The local player did something. Narrate it if there is a phrase for it.</summary>
    public static void Notice(ActionKind kind, string target)
    {
        LearnerPlayer? me = Local;
        Phrase? phrase = ChineseTerraria.Book.Find(kind, target);
        if (me == null || phrase == null)
            return;
        me.Progress.MarkSeen(phrase.Key);
        if (me._throttle.ShouldNarrate(phrase.Key, Main.GameUpdateCount / 60.0))
            NarrationLine.Show(phrase);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Player.whoAmI != Main.myPlayer || target.life > 0)
            return;
        if (NPCID.Search.TryGetName(target.type, out string name))
            Notice(ActionKind.Kill, name);
    }

    public override bool OnPickup(Item item)
    {
        if (Player.whoAmI == Main.myPlayer && ItemID.Search.TryGetName(item.type, out string name))
            Notice(ActionKind.Pickup, name);
        return true;
    }

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (ChineseTerraria.DictionaryKey?.JustPressed == true)
            DictionaryPanel.Toggle();

        // While it is this player's turn, the number keys answer the quiz and must not switch the hotbar.
        if (QuizSystem.LocalCanAnswer)
        {
            triggersSet.Hotbar1 = false;
            triggersSet.Hotbar2 = false;
            triggersSet.Hotbar3 = false;
        }
    }

    /// <summary>Reward or penalty. In multiplayer every player gets it, whoever answered.</summary>
    public void ApplyResult(bool correct)
    {
        if (Player.whoAmI != Main.myPlayer || !Player.active)
            return;
        if (correct)
        {
            Player.AddBuff(ModContent.BuffType<TeachersPraise>(), TeachersPraise.DurationTicks, quiet: false);
            return;
        }

        Player.AddBuff(ModContent.BuffType<TeachersScolding>(), TeachersScolding.DurationTicks, quiet: false);
        if (!ModContent.GetInstance<LearnConfig>().HarshMode || Player.dead || Player.ghost)
            return;

        int loss = Math.Min(Player.statLifeMax2 / 4, Player.statLife - 1);
        if (loss <= 0)
            return;
        Player.statLife -= loss;
        CombatText.NewText(Player.Hitbox, CombatText.DamagedFriendly, loss);
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.PlayerLifeMana, number: Player.whoAmI);
    }

    public override void SaveData(TagCompound tag)
    {
        List<(string Key, int Right, int Wrong)> rows = Progress.Export().ToList();
        tag["keys"] = rows.Select(r => r.Key).ToList();
        tag["right"] = rows.Select(r => r.Right).ToList();
        tag["wrong"] = rows.Select(r => r.Wrong).ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        Progress = new Progress();
        if (!tag.ContainsKey("keys") || !tag.ContainsKey("right") || !tag.ContainsKey("wrong"))
            return;
        IList<string> keys = tag.GetList<string>("keys");
        IList<int> right = tag.GetList<int>("right");
        IList<int> wrong = tag.GetList<int>("wrong");
        int count = Math.Min(keys.Count, Math.Min(right.Count, wrong.Count));
        var rows = new List<(string, int, int)>();
        for (int i = 0; i < count; i++)
            rows.Add((keys[i], right[i], wrong[i]));
        Progress = Progress.Import(rows, ChineseTerraria.Book);
    }
}
