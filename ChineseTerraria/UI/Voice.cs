using System;
using ChineseTerraria.Content;
using ChineseTerraria.Core;
using ReLogic.Utilities;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;

namespace ChineseTerraria.UI;

/// <summary>Plays the recorded Chinese for a phrase. The clips are in Sounds/Phrases, one per phrase.</summary>
public static class Voice
{
    private const string Folder = "ChineseTerraria/Sounds/Phrases/";

    private static SlotId _speaking = SlotId.Invalid;

    public static void Say(Phrase? phrase)
    {
        if (phrase == null || Main.dedServ)
            return;
        VoiceConfig config = ModContent.GetInstance<VoiceConfig>();
        if (!config.SpeakPhrases || config.VoiceVolume <= 0)
            return;

        string path = Folder + phrase.ClipName;
        if (!ModContent.HasAsset(path))
            return; // a phrase added without a recording is simply silent

        var clip = new SoundStyle(path)
        {
            Volume = Math.Clamp(config.VoiceVolume, 0, 100) / 100f,
            MaxInstances = 1,
            SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest,
        };

        // One voice at a time: a new phrase cuts off the one still being spoken.
        if (SoundEngine.TryGetActiveSound(_speaking, out ActiveSound? earlier))
            earlier.Stop();
        _speaking = SoundEngine.PlaySound(clip);
    }
}
