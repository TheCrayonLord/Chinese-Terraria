namespace ChineseTerraria.Core;

/// <summary>What the player did to trigger a phrase.</summary>
public enum ActionKind { Mine, Place, Craft, Pickup, Kill }

/// <summary>One line the teacher can say. Target is the tModLoader id name, for example "Stone".</summary>
public sealed record Phrase(string Key, ActionKind Kind, string Target, string Hanzi, string Pinyin, string English)
{
    /// <summary>Name of this phrase's sound clip, without extension: for example "mine_Stone".</summary>
    public string ClipName => Kind.ToString().ToLowerInvariant() + "_" + Target;

    public static string MakeKey(ActionKind kind, string target) => kind.ToString().ToLowerInvariant() + ":" + target;
}
