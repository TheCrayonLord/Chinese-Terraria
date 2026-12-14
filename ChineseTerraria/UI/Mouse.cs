using Microsoft.Xna.Framework;
using Terraria;

namespace ChineseTerraria.UI;

/// <summary>Click detection for the mod's panels. It keeps its own state so it also works while the game is paused.</summary>
public static class Mouse
{
    private static bool _wasDown;

    /// <summary>True for the one frame in which the left button went down.</summary>
    public static bool Clicked { get; private set; }

    public static void Update()
    {
        bool down = Main.mouseLeft;
        Clicked = down && !_wasDown && Main.hasFocus;
        _wasDown = down;
    }

    public static bool Over(Rectangle area) => area.Contains(Main.mouseX, Main.mouseY);

    /// <summary>Tell the game the cursor is on our panel, so a click does not also swing the held item.</summary>
    public static void Capture() => Main.LocalPlayer.mouseInterface = true;
}
