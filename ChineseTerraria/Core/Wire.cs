using System.Collections.Generic;
using System.IO;

namespace ChineseTerraria.Core;

/// <summary>
/// How a question is written into a multiplayer message: its kind, the item it is about, a variant, and the
/// options to choose from. What it shows and which option is right are worked out from the book at each end.
/// </summary>
public static class Wire
{
    public const int MaxText = 120;

    public static void WriteQuestion(BinaryWriter writer, QuizKind kind, string itemKey, int variant, IReadOnlyList<string> options)
    {
        writer.Write((byte)kind);
        writer.Write(itemKey);
        writer.Write((byte)variant);
        writer.Write((byte)options.Count);
        foreach (string option in options)
            writer.Write(option);
    }

    /// <summary>
    /// Reads a question. Over-long text is cut, and no more than one option beyond the most a question can
    /// have is kept: enough for <see cref="QuizFacts.Check"/> to see there are too many and refuse it.
    /// </summary>
    public static (QuizKind Kind, string ItemKey, int Variant, string[] Options) ReadQuestion(BinaryReader reader)
    {
        var kind = (QuizKind)reader.ReadByte();
        string itemKey = ReadText(reader);
        int variant = reader.ReadByte();
        int count = reader.ReadByte();
        var options = new List<string>();
        for (int i = 0; i < count; i++)
        {
            string option = ReadText(reader);
            if (options.Count <= QuizFacts.MaxOptions)
                options.Add(option);
        }
        return (kind, itemKey, variant, options.ToArray());
    }

    public static string ReadText(BinaryReader reader)
    {
        string text = reader.ReadString();
        return text.Length > MaxText ? text.Substring(0, MaxText) : text;
    }
}
