using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace ChineseTerraria.Content;

/// <summary>Each player's own sound settings.</summary>
public class VoiceConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(true)]
    public bool SpeakPhrases;

    [DefaultValue(80)]
    [Range(0, 100)]
    [Slider]
    public int VoiceVolume;
}
