using System;
using System.Collections.Generic;
using System.Linq;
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
    private static readonly Queue<string> _queue = new();

    /// <summary>
    /// Says several clips one after another: used for phrases with a number in them, which have no recording
    /// of their own and are spoken word by word.
    /// </summary>
    public static void SayInTurn(IEnumerable<string> clips)
    {
        _queue.Clear();
        if (!Enabled)
            return;
        // All or nothing: a counted phrase with its number missing would teach the wrong thing.
        List<string> all = clips.ToList();
        if (all.Count == 0 || !all.All(c => Has(c)))
            return;
        foreach (string clip in all)
            _queue.Enqueue(clip);
        Play(_queue.Dequeue());
    }

    /// <summary>The most clips that may wait their turn. Beyond this, new narration is shown but not spoken.</summary>
    private const int MaxWaiting = 8;

    /// <summary>
    /// Says these clips once whatever is being said has finished, so that two things narrated at the same moment
    /// are both heard. All or nothing, like <see cref="SayInTurn"/>.
    /// </summary>
    public static void SayAfter(IEnumerable<string> clips)
    {
        if (!Enabled)
            return;
        List<string> all = clips.ToList();
        if (all.Count == 0 || !all.All(c => Has(c)) || _queue.Count + all.Count > MaxWaiting)
            return;
        foreach (string clip in all)
            _queue.Enqueue(clip);
        if (!SoundEngine.TryGetActiveSound(_speaking, out _))
            Play(_queue.Dequeue());
    }

    /// <summary>Call every tick: starts the next clip in line when the one before has finished.</summary>
    public static void Update()
    {
        if (_queue.Count > 0 && !SoundEngine.TryGetActiveSound(_speaking, out _))
            Play(_queue.Dequeue());
    }

    public static void Clear() => _queue.Clear();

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

    /// <summary>There is a recording, and the audit did not find it unrecognisable.</summary>
    public static bool Has(string? clip) =>
        clip != null && !Main.dedServ && ChineseTerraria.Audit.Playable(clip) && ModContent.HasAsset(Folder + clip);

    public static void Say(ILearnItem? item) => Say(item?.Clip);

    /// <param name="clip">The clip's path inside the Sounds folder, for example "Phrases/mine_Stone".</param>
    public static void Say(string? clip)
    {
        _queue.Clear();
        if (!Enabled || !Has(clip))
            return; // something added without a recording is simply silent
        Play(clip!);
    }

    private static void Play(string clip)
    {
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
