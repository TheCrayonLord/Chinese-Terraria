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
        // Tiles broken by other players, explosions or the world itself are not ours.
        if (!Mining.ByLocalPlayer || !TileID.Search.TryGetName(type, out string name))
            return;

        if (ChineseTerraria.Book.Find(ActionKind.Mine, name) == null)
        {
            // Every kind of tree counts as a tree, every kind of cuttable plant as grass.
            if (Main.tileAxe[type] && type != TileID.Cactus)
                name = "Trees";
            else if (Main.tileCut[type] && !TileID.Sets.TouchDamageDestroyTile[type] && type != TileID.Pots)
                name = "Plants"; // not thorns, which hurt to touch, and not pots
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
