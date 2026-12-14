namespace ChineseTerraria.Core;

/// <summary>What the player did to trigger a phrase.</summary>
public enum ActionKind { Mine, Place, Craft, Pickup, Kill }

/// <summary>One line the teacher can say. Target is the tModLoader id name, for example "Stone".</summary>
public sealed record Phrase(string Key, ActionKind Kind, string Target, string Hanzi, string Pinyin, string English)
{
    public static string MakeKey(ActionKind kind, string target) => kind.ToString().ToLowerInvariant() + ":" + target;
}
