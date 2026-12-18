using System;
using ChineseTerraria.Content.Buffs;
using ChineseTerraria.Core;
using ChineseTerraria.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChineseTerraria.Content.Items;

/// <summary>Accessory: Teacher's Praise lasts half as long again and adds a little damage. Sold after the Eye of Cthulhu.</summary>
public class ScholarsBrush : ModItem
{
    public const float DamageBonus = 0.06f;

    public override void SetDefaults()
    {
        Item.width = Item.height = 32;
        Item.accessory = true;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.buyPrice(gold: 5);
    }

    public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<LearnerPlayer>().Brush = true;
}

/// <summary>Accessory: a wrong answer slows the wearer but no longer lowers defence. Sold after the Eater of Worlds or the Brain of Cthulhu.</summary>
public class JadePendant : ModItem
{
    public override void SetDefaults()
    {
        Item.width = Item.height = 32;
        Item.accessory = true;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.buyPrice(gold: 8);
    }

    public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<LearnerPlayer>().Pendant = true;
}

/// <summary>Five minutes of Master's Praise, the stronger praise of a hardmode world.</summary>
public class MastersScroll : ModItem
{
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 20;

    public override void SetDefaults()
    {
        Item.width = Item.height = 32;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 30;
        Item.UseSound = SoundID.Item4;
        Item.maxStack = Item.CommonMaxStack;
        Item.consumable = true;
        Item.rare = ItemRarityID.LightRed;
        Item.value = Item.buyPrice(gold: 10);
    }

    // Given here and not through the item's buff fields, so the quick-buff key does not spend scrolls.
    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer)
            player.AddBuff(ModContent.BuffType<MastersPraise>(), MastersPraise.DurationTicks);
        return true;
    }
}

/// <summary>Grinds ink for an extra lesson on what the player knows least well. Every answer right earns a scroll.</summary>
public class InkStone : ModItem
{
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 10;

    public override void SetDefaults()
    {
        Item.width = Item.height = 32;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 40;
        Item.UseSound = SoundID.Item8;
        Item.maxStack = Item.CommonMaxStack;
        Item.consumable = true;
        Item.rare = ItemRarityID.Orange;
        Item.value = Item.buyPrice(gold: 1);
    }

    // Not used up when no lesson can start: mid-question, or with too little met yet.
    public override bool CanUseItem(Player player) => player.whoAmI != Main.myPlayer || QuizSystem.CanStartExtraLesson;

    public override bool? UseItem(Player player)
    {
        if (!Main.dedServ && player.whoAmI == Main.myPlayer)
            QuizSystem.StartLesson(extra: true);
        return true;
    }
}

/// <summary>A thrown fan that comes back. Stronger the longer the thrower's run of right answers. Sold after Plantera.</summary>
public class TeachersFan : ModItem
{
    public const int FullStreak = 25;
    public const float PerAnswer = 0.02f;

    public override void SetDefaults()
    {
        Item.width = Item.height = 34;
        Item.damage = 62;
        Item.knockBack = 5f;
        Item.DamageType = DamageClass.MeleeNoSpeed;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTime = Item.useAnimation = 18;
        Item.autoReuse = true;
        Item.noMelee = true;
        Item.noUseGraphic = true;
        Item.UseSound = SoundID.Item1;
        Item.shoot = ModContent.ProjectileType<Projectiles.ThrownFan>();
        Item.shootSpeed = 14f;
        Item.rare = ItemRarityID.Lime;
        Item.value = Item.buyPrice(gold: 40);
    }

    // Two fans in the air at most.
    public override bool CanUseItem(Player player) => player.ownedProjectileCounts[Item.shoot] < 2;

    public override void ModifyWeaponDamage(Player player, ref StatModifier damage)
    {
        int streak = player.GetModPlayer<LearnerPlayer>().Progress.Streak;
        damage *= 1f + Math.Clamp(streak, 0, FullStreak) * PerAnswer;
    }
}

/// <summary>A hat for show, given once for walking the teacher's whole path.</summary>
[AutoloadEquip(EquipType.Head)]
public class GraduationCap : ModItem
{
    public override void SetStaticDefaults() => ArmorIDs.Head.Sets.DrawHatHair[Item.headSlot] = true;

    public override void SetDefaults()
    {
        Item.width = Item.height = 32;
        Item.vanity = true;
        Item.rare = ItemRarityID.Yellow;
        Item.value = Item.sellPrice(gold: 1);
    }
}

/// <summary>
/// A hanging scroll with one character in brush writing. There is one of these for each character in
/// <see cref="Tiles.Calligraphy.Pieces"/>; the mod adds them itself when it loads.
/// </summary>
[Autoload(false)]
public class CalligraphyScroll : ModItem
{
    private readonly string _name;
    private readonly int _style;

    public CalligraphyScroll(string name, int style)
    {
        _name = name;
        _style = style;
    }

    protected override bool CloneNewInstances => true;
    public override string Name => "Calligraphy" + _name;
    public override string Texture => "ChineseTerraria/Content/Items/Calligraphy" + _name;

    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<Tiles.Calligraphy>(), _style);
        Item.width = Item.height = 32;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.buyPrice(gold: 3);
    }
}
