using ChineseTerraria.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ChineseTerraria.UI;

/// <summary>The teacher naming what the player just did, near the bottom of the screen.</summary>
public static class NarrationLine
{
    private const int ShownTicks = 60 * 4;
    private const int FadeTicks = 30;

    private static string _text = "";
    private static int _ticksLeft;

    public static void Show(Phrase phrase)
    {
        _text = $"{phrase.Hanzi}  ·  {Glyphs.Fit(phrase.Pinyin)}  ·  {phrase.English}";
        _ticksLeft = ShownTicks;
        Voice.Say(phrase);
    }

    public static void Update()
    {
        if (_ticksLeft > 0)
            _ticksLeft--;
    }

    public static void Clear() => _ticksLeft = 0;

    public static void Draw(SpriteBatch spriteBatch)
    {
        if (_ticksLeft <= 0)
            return;
        float alpha = _ticksLeft >= FadeTicks ? 1f : _ticksLeft / (float)FadeTicks;
        var position = new Vector2(Main.screenWidth / 2f, Main.screenHeight - 110f);
        Utils.DrawBorderString(spriteBatch, _text, position, new Color(255, 240, 170) * alpha, 1.15f, 0.5f, 0.5f);
    }
}
