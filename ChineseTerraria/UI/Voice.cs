using System;
using ChineseTerraria.Content;
using ChineseTerraria.Core;
using ReLogic.Utilities;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;

namespace ChineseTerraria.UI;

/// <summary>Plays the recorded Chinese. The clips are in Sounds/Phrases, Sounds/Words and Sounds/Sentences.</summary>
public static class Voice
{
    private const string Folder = "ChineseTerraria/Sounds/";

    private static SlotId _speaking = SlotId.Invalid;

    /// <summary>The player has the teacher's voice switched on.</summary>
    public static bool Enabled
    {
        get
        {
            if (Main.dedServ)
                return false;
            VoiceConfig config = ModContent.GetInstance<VoiceConfig>();
            return config.SpeakPhrases && config.VoiceVolume > 0;
        }
    }

    public static bool Has(string? clip) => clip != null && !Main.dedServ && ModContent.HasAsset(Folder + clip);

    public static void Say(ILearnItem? item) => Say(item?.Clip);

    /// <param name="clip">The clip's path inside the Sounds folder, for example "Phrases/mine_Stone".</param>
    public static void Say(string? clip)
    {
        if (!Enabled || !Has(clip))
            return; // something added without a recording is simply silent

        var style = new SoundStyle(Folder + clip)
        {
            Volume = Math.Clamp(ModContent.GetInstance<VoiceConfig>().VoiceVolume, 0, 100) / 100f,
            MaxInstances = 1,
            SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest,
        };

        // One voice at a time: a new clip cuts off the one still being spoken.
        if (SoundEngine.TryGetActiveSound(_speaking, out ActiveSound? earlier))
            earlier.Stop();
        _speaking = SoundEngine.PlaySound(style);
    }
}
