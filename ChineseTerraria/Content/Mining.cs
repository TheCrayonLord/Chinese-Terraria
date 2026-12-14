using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ChineseTerraria.Content;

/// <summary>
/// Knows when a tile is being broken by the local player's own tool or weapon swing.
/// The game does not say who broke a tile, so the mod watches the player's own digging and cutting code run:
/// a tile that breaks while that code is running was broken by this player, and nothing else was.
/// </summary>
public class Mining : ModSystem
{
    private static int _depth;

    /// <summary>The local player's tool or swing is breaking tiles at this very moment.</summary>
    public static bool ByLocalPlayer => _depth > 0;

    public override void Load()
    {
        if (Main.dedServ)
            return;
        On_Player.ItemCheck_UseMiningTools += WatchMining;
        On_Player.ItemCheck_CutTiles += WatchCutting;
        On_Projectile.CutTiles += WatchProjectileCutting;
        On_Mount.UseDrill += WatchMountDrill;
    }

    // Whips, yoyos, spears and the like cut grass through their projectile.
    private static void WatchProjectileCutting(On_Projectile.orig_CutTiles orig, Projectile self)
    {
        bool mine = self.owner == Main.myPlayer;
        if (mine)
            _depth++;
        try
        {
            orig(self);
        }
        finally
        {
            if (mine)
                _depth--;
        }
    }

    // The drill mount digs through its own code.
    private static void WatchMountDrill(On_Mount.orig_UseDrill orig, Mount self, Player mountedPlayer)
    {
        bool mine = mountedPlayer.whoAmI == Main.myPlayer;
        if (mine)
            _depth++;
        try
        {
            orig(self, mountedPlayer);
        }
        finally
        {
            if (mine)
                _depth--;
        }
    }

    public override void Unload() => _depth = 0;

    private static void WatchMining(On_Player.orig_ItemCheck_UseMiningTools orig, Player self, Item sItem)
    {
        bool mine = self.whoAmI == Main.myPlayer;
        if (mine)
            _depth++;
        try
        {
            orig(self, sItem);
        }
        finally
        {
            if (mine)
                _depth--;
        }
    }

    private static void WatchCutting(On_Player.orig_ItemCheck_CutTiles orig, Player self, Item sItem, Rectangle itemRectangle, bool[] shouldIgnore)
    {
        bool mine = self.whoAmI == Main.myPlayer;
        if (mine)
            _depth++;
        try
        {
            orig(self, sItem, itemRectangle, shouldIgnore);
        }
        finally
        {
            if (mine)
                _depth--;
        }
    }
}
