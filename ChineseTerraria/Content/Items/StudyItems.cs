using ChineseTerraria.Content.Buffs;
using ChineseTerraria.Systems;
using ChineseTerraria.UI;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChineseTerraria.Content.Items;

/// <summary>Opens the dictionary, like the dictionary key.</summary>
public class PocketDictionary : ModItem
{
    public override void SetDefaults()
    {
        Item.width = Item.height = 28;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 30;
        Item.UseSound = SoundID.MenuOpen;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.buyPrice(silver: 10);
    }

    public override bool? UseItem(Player player)
    {
        if (!Main.dedServ && player.whoAmI == Main.myPlayer)
            DictionaryPanel.Toggle();
        return true;
    }
}

/// <summary>Rings for a practice question, like the practice key.</summary>
public class QuizBell : ModItem
{
    public override void SetDefaults()
    {
        Item.width = Item.height = 28;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 40;
        Item.UseSound = SoundID.Item35;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.buyPrice(silver: 50);
    }

    public override bool? UseItem(Player player)
    {
        if (!Main.dedServ && player.whoAmI == Main.myPlayer)
            QuizSystem.StartPractice();
        return true;
    }
}

/// <summary>A note of praise from the teacher: two minutes of Teacher's Praise without a question.</summary>
public class PraiseScroll : ModItem
{
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 20;

    public override void SetDefaults()
    {
        Item.width = Item.height = 28;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 30;
        Item.UseSound = SoundID.Item4;
        Item.maxStack = Item.CommonMaxStack;
        Item.consumable = true;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.buyPrice(gold: 2);
    }

    // Given here and not through the item's buff fields, so the quick-buff key does not spend scrolls.
    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer)
            player.AddBuff(ModContent.BuffType<TeachersPraise>(), TeachersPraise.DurationTicks);
        return true;
    }
}
