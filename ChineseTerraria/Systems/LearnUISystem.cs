using System.Collections.Generic;
using ChineseTerraria.UI;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace ChineseTerraria.Systems;

/// <summary>Draws the narration line, the quiz and the dictionary on top of the game.</summary>
public class LearnUISystem : ModSystem
{
    public override void UpdateUI(GameTime gameTime)
    {
        NarrationLine.Update();
        Voice.Update();
        DictionaryPanel.Update();

        // Checked here, not in the player update, so the dictionary also opens while dead or while the game is paused.
        bool typing = Main.drawingPlayerChat || Main.editSign || Main.editChest || Main.blockInput || DictionaryPanel.Typing;
        if (!Main.gameMenu && !typing && ChineseTerraria.DictionaryKey?.JustPressed == true)
            DictionaryPanel.Toggle();
        if (!Main.gameMenu && !typing && ChineseTerraria.PracticeKey?.JustPressed == true)
            QuizSystem.StartPractice();
    }

    public override void OnWorldUnload()
    {
        NarrationLine.Clear();
        Voice.Clear();
        DictionaryPanel.Close();
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        if (index < 0)
            index = layers.Count;

        layers.Insert(index, new LegacyGameInterfaceLayer("ChineseTerraria: Teacher", () =>
        {
            Mouse.Update();
            NarrationLine.Draw(Main.spriteBatch);
            DictionaryPanel.Draw(Main.spriteBatch);
            QuizPanel.Draw(Main.spriteBatch);
            return true;
        }, InterfaceScaleType.UI));
    }
}
