using Terraria;
using Terraria.ModLoader;

namespace ChineseTerraria.Content.Buffs;

/// <summary>Standing near hung calligraphy: a little healing, and a scolding passes twice as fast.</summary>
public class ScholarsCalm : ModBuff
{
    public override void SetStaticDefaults()
    {
        Main.buffNoTimeDisplay[Type] = true;
        Main.buffNoSave[Type] = true;
    }

    public override void Update(Player player, ref int buffIndex)
    {
        player.lifeRegen += 1;
        int scolding = player.FindBuffIndex(ModContent.BuffType<TeachersScolding>());
        if (scolding >= 0 && player.buffTime[scolding] > 2)
            player.buffTime[scolding]--;
    }
}
