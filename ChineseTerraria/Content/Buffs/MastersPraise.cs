using Terraria;
using Terraria.ModLoader;

namespace ChineseTerraria.Content.Buffs;

/// <summary>The stronger praise of a Master's Scroll.</summary>
public class MastersPraise : ModBuff
{
    public const int DurationTicks = 5 * 60 * 60;

    public override void Update(Player player, ref int buffIndex)
    {
        player.lifeRegen += 8;
        player.moveSpeed += 0.2f;
        player.pickSpeed -= 0.2f;
        player.statDefense += 6;
        player.GetDamage(DamageClass.Generic) += 0.05f;
    }
}
