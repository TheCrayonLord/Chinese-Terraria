using System.ComponentModel;
using Terraria;
using Terraria.Localization;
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

    /// <summary>In multiplayer only the host may change the settings, since they affect everyone.</summary>
    public override bool AcceptClientChanges(ModConfig pendingConfig, int whoAmI, ref NetworkText message)
    {
        if (NetMessage.DoesPlayerSlotCountAsAHost(whoAmI))
            return true;
        message = NetworkText.FromLiteral("Only the host can change the Chinese Terraria settings.");
        return false;
    }
}
