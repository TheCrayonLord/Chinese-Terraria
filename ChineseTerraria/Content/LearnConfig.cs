using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace ChineseTerraria.Content;

/// <summary>Settings. In multiplayer the server's values apply to everyone.</summary>
public class LearnConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    [DefaultValue(3)]
    [Range(1, 30)]
    public int QuizIntervalMinutes;

    [DefaultValue(15)]
    [Range(5, 60)]
    public int AnswerSeconds;

    [DefaultValue(false)]
    public bool HarshMode;
}
