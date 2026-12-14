using ChineseTerraria.Core;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChineseTerraria.Content;

/// <summary>Notices the local player crafting.</summary>
public class ActionItems : GlobalItem
{
    public override void OnCreated(Item item, ItemCreationContext context)
    {
        if (Main.dedServ || context is not RecipeItemCreationContext)
            return;
        if (ItemID.Search.TryGetName(item.type, out string name))
            LearnerPlayer.Notice(ActionKind.Craft, name);
    }
}
