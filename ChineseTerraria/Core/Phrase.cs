using System;
using System.Collections.Generic;
using System.Linq;

namespace ChineseTerraria.Core;

/// <summary>What the player did, or what happened, to trigger a phrase.</summary>
public enum ActionKind { Mine, Place, Craft, Pickup, Kill, Talk, Enter, Fish, Use, Buy, Sell, Event, Wear, Ride }

/// <summary>Something that can be learned and quizzed: a whole phrase or a single word.</summary>
public interface ILearnItem
{
    string Key { get; }
    string Hanzi { get; }
    string Pinyin { get; }
    /// <summary>The pinyin one syllable per Chinese character, lower case.</summary>
    IReadOnlyList<string> Syllables { get; }
    string English { get; }
    /// <summary>Items in the same group make the fairest wrong answers for each other.</summary>
    string Group { get; }
    /// <summary>Path of the voice clip inside the mod's Sounds folder, without extension.</summary>
    string Clip { get; }
}

/// <summary>One word: a verb, a thing, or a grammar word.</summary>
public sealed class Word : ILearnItem
{
    public Word(string hanzi, string pinyin, IReadOnlyList<string> syllables, string english, string group)
    {
        Hanzi = hanzi;
        Pinyin = pinyin;
        Syllables = syllables;
        English = english;
        Group = group;
        Key = "word:" + hanzi;
        Clip = "Words/w_" + string.Join("_", hanzi.Select(c => ((int)c).ToString("X4")));
    }

    public string Key { get; }
    public string Hanzi { get; }
    public string Pinyin { get; }
    public IReadOnlyList<string> Syllables { get; }
    public string English { get; }
    public string Group { get; }
    public string Clip { get; }

    /// <summary>The counter word (measure word) used when counting this thing, as 块 in 三块石头. Null when it is not counted.</summary>
    public Word? Measure { get; internal set; }
}

/// <summary>One line the teacher can say. Target is a Terraria id name ("Stone"), or one of the names in <see cref="Targets"/>.</summary>
public sealed class Phrase : ILearnItem
{
    public Phrase(ActionKind kind, string target, string hanzi, string pinyin, string english, IReadOnlyList<Word> words)
    {
        Kind = kind;
        Target = target;
        Hanzi = hanzi;
        Pinyin = pinyin;
        English = english;
        Words = words;
        Key = MakeKey(kind, target);
        Group = kind.ToString().ToLowerInvariant();
        ClipName = Group + "_" + target;
        Syllables = words.SelectMany(w => w.Syllables).ToArray();
    }

    public ActionKind Kind { get; }
    public string Target { get; }
    public string Key { get; }
    public string Hanzi { get; }
    public string Pinyin { get; }
    public IReadOnlyList<string> Syllables { get; }
    public string English { get; }
    public string Group { get; }
    public IReadOnlyList<Word> Words { get; }

    /// <summary>File name of this phrase's clips, without folder or extension: for example "mine_Stone".</summary>
    public string ClipName { get; }
    public string Clip => "Phrases/" + ClipName;

    /// <summary>True for "verb + thing" phrases, which can be turned into full sentences.</summary>
    public bool HasVerbAndObject => Kind != ActionKind.Event && Words.Count == 2;
    public Word Verb => Words[0];
    public Word Object => Words[1];

    public static string MakeKey(ActionKind kind, string target) => kind.ToString().ToLowerInvariant() + ":" + target;
}

/// <summary>Targets that are not Terraria id names.</summary>
public static class Targets
{
    /// <summary>Catch-all for fish, buy and sell phrases.</summary>
    public const string Any = "Any";

    public static readonly IReadOnlyList<string> Places = new[]
    {
        "Forest", "Jungle", "Snow", "Desert", "Ocean", "Corruption", "Crimson", "Hallow", "Dungeon", "Underworld",
        "Caverns", "Space", "Mushroom", "Meteor", "Graveyard",
    };

    /// <summary>The mod's own calligraphy, for the place action, in the order of the tile's styles.</summary>
    public static readonly IReadOnlyList<string> Calligraphy = new[]
    {
        "CalligraphyXue", "CalligraphyYong", "CalligraphyShi", "CalligraphyFu", "CalligraphyDao", "CalligraphyLong",
        "CalligraphyShou", "CalligraphyTian",
    };

    /// <summary>The mod's own teacher, for the talk action.</summary>
    public const string Teacher = "Teacher";

    /// <summary>Mounts the game reports. Every minecart counts as Minecart, every horse as PaintedHorse.</summary>
    public static readonly IReadOnlyList<string> Mounts = new[]
    {
        "Bunny", "Slime", "Bee", "Unicorn", "Turtle", "Rudolph", "Pigron", "PaintedHorse", "Minecart", "UFO",
    };

    public static readonly IReadOnlyList<string> Events = new[]
    {
        "Day", "Night", "Rain", "BloodMoon", "Eclipse", "Death", "Respawn", "Sleep",
    };
}
