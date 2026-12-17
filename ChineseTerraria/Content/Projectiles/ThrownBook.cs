using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChineseTerraria.Content.Projectiles;

/// <summary>The book the teacher throws at enemies that come too close. It flies and spins like a shuriken.</summary>
public class ThrownBook : ModProjectile
{
    public override void SetDefaults()
    {
        Projectile.CloneDefaults(ProjectileID.Shuriken);
        AIType = ProjectileID.Shuriken;
        Projectile.width = 14;
        Projectile.height = 14;
        Projectile.penetrate = 1;
    }
}
