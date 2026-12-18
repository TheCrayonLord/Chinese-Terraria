using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChineseTerraria.Content.Projectiles;

/// <summary>The Teacher's Fan in the air: it flies out and comes back like a boomerang.</summary>
public class ThrownFan : ModProjectile
{
    public override void SetDefaults()
    {
        Projectile.CloneDefaults(ProjectileID.WoodenBoomerang);
        AIType = ProjectileID.WoodenBoomerang;
        Projectile.width = 26;
        Projectile.height = 26;
    }
}
