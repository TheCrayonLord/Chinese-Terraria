using Terraria;
using Terraria.ModLoader;

namespace ChineseTerraria.Content.Buffs;

/// <summary>Penalty for a wrong answer.</summary>
public class TeachersScolding : ModBuff
{
    public const int DurationTicks = 60 * 60;

    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
    }

    public override void Update(Player player, ref int buffIndex)
    {
        player.moveSpeed -= 0.15f;
        if (!player.GetModPlayer<LearnerPlayer>().Pendant)
            player.statDefense -= 6;
    }
}
