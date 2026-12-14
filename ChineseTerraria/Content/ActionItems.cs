using ChineseTerraria.Core;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChineseTerraria.Content;

/// <summary>Notices the local player crafting things and using them.</summary>
public class ActionItems : GlobalItem
{
    public override void OnCreated(Item item, ItemCreationContext context)
    {
        if (Main.dedServ || context is not RecipeItemCreationContext)
            return;
        if (ItemID.Search.TryGetName(item.type, out string name))
            LearnerPlayer.Notice(ActionKind.Craft, name, count: item.stack);
    }

    public override bool? UseItem(Item item, Player player)
    {
        // Runs for every player's items; only our own count. Null leaves the item's behaviour alone.
        if (!Main.dedServ && player.whoAmI == Main.myPlayer && ItemID.Search.TryGetName(item.type, out string name))
            LearnerPlayer.Notice(ActionKind.Use, name);
        return null;
    }
}
