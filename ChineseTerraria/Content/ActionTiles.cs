using System;
using ChineseTerraria.Core;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChineseTerraria.Content;

/// <summary>Notices the local player mining and placing blocks.</summary>
public class ActionTiles : GlobalTile
{
    public override void KillTile(int i, int j, int type, ref bool fail, ref bool effectOnly, ref bool noItem)
    {
        if (fail || effectOnly || Main.dedServ || Main.gameMenu || WorldGen.gen)
            return;

        // The game does not say who broke a tile. Count it as ours when we are swinging something and it is within reach;
        // tiles broken by other players, explosions or the world itself are ignored.
        Player player = Main.LocalPlayer;
        if (!player.active || player.dead || player.itemAnimation <= 0)
            return;
        Item held = player.HeldItem;
        if (held.pick <= 0 && held.axe <= 0 && held.hammer <= 0 && held.damage <= 0)
            return;
        float dx = Math.Abs(i * 16f + 8f - player.Center.X) / 16f;
        float dy = Math.Abs(j * 16f + 8f - player.Center.Y) / 16f;
        if (dx > Player.tileRangeX + 12 || dy > Player.tileRangeY + 12)
            return;

        if (!TileID.Search.TryGetName(type, out string name))
            return;
        if (ChineseTerraria.Book.Find(ActionKind.Mine, name) == null)
        {
            // Every kind of tree counts as a tree, every kind of cuttable plant as grass.
            if (Main.tileAxe[type] && type != TileID.Cactus)
                name = "Trees";
            else if (Main.tileCut[type])
                name = "Plants";
        }
        LearnerPlayer.Notice(ActionKind.Mine, name);
    }

    public override void PlaceInWorld(int i, int j, int type, Item item)
    {
        if (Main.dedServ || !TileID.Search.TryGetName(type, out string name))
            return;
        LearnerPlayer.Notice(ActionKind.Place, name);
    }
}
