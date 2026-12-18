using System;
using Terraria;
using Terraria.ModLoader;

namespace ChineseTerraria.Content.Buffs;

/// <summary>Reward for a right answer.</summary>
public class TeachersPraise : ModBuff
{
    public const int DurationTicks = 2 * 60 * 60;
    private const int PerStreakTicks = 20 * 60;
    private const int LongestTicks = 5 * 60 * 60;

    /// <summary>Two minutes, and twenty seconds more for each right answer in a row before this one, up to five minutes.</summary>
    public static int DurationFor(int streak) => Math.Min(LongestTicks, DurationTicks + Math.Max(0, streak - 1) * PerStreakTicks);

    public override void Update(Player player, ref int buffIndex)
    {
        player.lifeRegen += 4;
        player.moveSpeed += 0.15f;
        player.pickSpeed -= 0.15f;
        if (player.GetModPlayer<LearnerPlayer>().Brush)
            player.GetDamage(DamageClass.Generic) += Items.ScholarsBrush.DamageBonus;
    }
}
