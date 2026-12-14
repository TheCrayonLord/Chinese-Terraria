using Terraria;
using Terraria.ModLoader;

namespace ChineseTerraria.Content.Buffs;

/// <summary>Reward for a right answer.</summary>
public class TeachersPraise : ModBuff
{
    public const int DurationTicks = 2 * 60 * 60;

    public override void Update(Player player, ref int buffIndex)
    {
        player.lifeRegen += 4;
        player.moveSpeed += 0.15f;
        player.pickSpeed -= 0.15f;
    }
}
