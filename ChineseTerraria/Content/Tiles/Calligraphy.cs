using ChineseTerraria.Content.Buffs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ChineseTerraria.Content.Tiles;

/// <summary>A hanging scroll, three tiles square, one style for each character. Standing near one is calming.</summary>
public class Calligraphy : ModTile
{
    /// <summary>The characters, in the order of the tile's styles: name, character, pinyin, meaning.</summary>
    public static readonly (string Name, string Hanzi, string Pinyin, string English)[] Pieces =
    {
        ("Xue", "学", "xué", "to study"), ("Yong", "永", "yǒng", "forever"), ("Shi", "师", "shī", "teacher"),
        ("Fu", "福", "fú", "good fortune"), ("Dao", "道", "dào", "the way"), ("Long", "龙", "lóng", "dragon"),
        ("Shou", "寿", "shòu", "long life"), ("Tian", "天", "tiān", "heaven"),
    };

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileLavaDeath[Type] = true;
        TileID.Sets.FramesOnKillWall[Type] = true;
        TileID.Sets.DisableSmartCursor[Type] = true;
        DustType = DustID.WoodFurniture;

        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x3Wall);
        TileObjectData.newTile.StyleHorizontal = true;
        TileObjectData.addTile(Type);

        AddMapEntry(new Color(238, 228, 204), Language.GetText("Mods.ChineseTerraria.Tiles.Calligraphy.MapEntry"));
    }

    public override void NearbyEffects(int i, int j, bool closer)
    {
        if (closer && !Main.dedServ && Main.LocalPlayer.active && !Main.LocalPlayer.dead)
            Main.LocalPlayer.AddBuff(ModContent.BuffType<ScholarsCalm>(), 60);
    }

    /// <summary>Hanging one is something the teacher names, so its character becomes a word to learn.</summary>
    public override void PlaceInWorld(int i, int j, Item item)
    {
        if (!Main.dedServ && item.placeStyle >= 0 && item.placeStyle < Core.Targets.Calligraphy.Count)
            LearnerPlayer.Notice(Core.ActionKind.Place, Core.Targets.Calligraphy[item.placeStyle]);
    }

    /// <summary>Pointing at a scroll shows what it says.</summary>
    public override void MouseOver(int i, int j)
    {
        int style = Main.tile[i, j].TileFrameX / 54;
        if (style < 0 || style >= Pieces.Length)
            return;
        (_, string hanzi, string pinyin, string english) = Pieces[style];
        Player player = Main.LocalPlayer;
        player.noThrow = 2;
        player.cursorItemIconEnabled = true;
        player.cursorItemIconID = -1;
        player.cursorItemIconText = $"{hanzi} ({UI.Glyphs.Fit(pinyin)}): {english}";
    }
}
