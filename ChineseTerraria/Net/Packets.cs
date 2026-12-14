using System.Collections.Generic;
using System.IO;
using ChineseTerraria.Core;
using ChineseTerraria.Systems;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChineseTerraria.Net;

/// <summary>The messages of a multiplayer quiz. These are the only things the mod ever sends.</summary>
public enum PacketId : byte
{
    /// <summary>Server to one client: it is your turn, offer a question.</summary>
    QuizRequest = 1,
    /// <summary>Client to server: I cannot be asked right now.</summary>
    QuizDecline = 2,
    /// <summary>Client to server: here is a question about something I have met.</summary>
    QuizOffer = 3,
    /// <summary>Server to everyone: show this question.</summary>
    QuizShow = 4,
    /// <summary>Client to server: my answer.</summary>
    QuizAnswer = 5,
    /// <summary>Server to everyone: how it ended.</summary>
    QuizResult = 6,
    /// <summary>Server to everyone: the answering player left, forget the question.</summary>
    QuizCancel = 7,
}

public static class Packets
{
    private const int MaxText = 120;

    private static ModPacket Begin(PacketId id)
    {
        ModPacket packet = ModContent.GetInstance<ChineseTerraria>().GetPacket();
        packet.Write((byte)id);
        return packet;
    }

    private static string ReadText(BinaryReader reader)
    {
        string text = reader.ReadString();
        return text.Length > MaxText ? text.Substring(0, MaxText) : text;
    }

    // A question travels as its kind, the item it is about, a variant, and the options to choose from.
    // What it shows and which option is right are worked out from the book at each end.
    private static void WriteQuestion(BinaryWriter writer, QuizKind kind, string itemKey, int variant, IReadOnlyList<string> options)
    {
        writer.Write((byte)kind);
        writer.Write(itemKey);
        writer.Write((byte)variant);
        writer.Write((byte)options.Count);
        foreach (string option in options)
            writer.Write(option);
    }

    private static (QuizKind Kind, string ItemKey, int Variant, string[] Options) ReadQuestion(BinaryReader reader)
    {
        var kind = (QuizKind)reader.ReadByte();
        string itemKey = ReadText(reader);
        int variant = reader.ReadByte();
        int count = reader.ReadByte();
        // Read what was sent, but never keep more than a question can have.
        var options = new List<string>();
        for (int i = 0; i < count; i++)
        {
            string option = ReadText(reader);
            if (i <= QuizFacts.MaxOptions)
                options.Add(option);
        }
        return (kind, itemKey, variant, options.ToArray());
    }

    // ---- sending ----

    public static void SendRequest(int toClient) => Begin(PacketId.QuizRequest).Send(toClient);

    public static void SendDecline() => Begin(PacketId.QuizDecline).Send();

    public static void SendOffer(Quiz quiz)
    {
        ModPacket packet = Begin(PacketId.QuizOffer);
        WriteQuestion(packet, quiz.Kind, quiz.ItemKey, quiz.Variant, quiz.Options);
        packet.Send();
    }

    public static void SendShow(int answerer, QuizKind kind, string itemKey, int variant, IReadOnlyList<string> options, int seconds)
    {
        ModPacket packet = Begin(PacketId.QuizShow);
        packet.Write((byte)answerer);
        WriteQuestion(packet, kind, itemKey, variant, options);
        packet.Write((byte)seconds);
        packet.Send();
    }

    public static void SendAnswer(int choice)
    {
        ModPacket packet = Begin(PacketId.QuizAnswer);
        packet.Write((byte)choice);
        packet.Send();
    }

    /// <param name="chosen">The option picked, or 255 when time ran out.</param>
    public static void SendResult(int answerer, int chosen, int correctIndex, QuizKind kind, string itemKey, int variant)
    {
        ModPacket packet = Begin(PacketId.QuizResult);
        packet.Write((byte)answerer);
        packet.Write((byte)chosen);
        packet.Write((byte)correctIndex);
        packet.Write((byte)kind);
        packet.Write(itemKey);
        packet.Write((byte)variant);
        packet.Send();
    }

    public static void SendCancel() => Begin(PacketId.QuizCancel).Send();

    // ---- receiving ----

    public static void Handle(BinaryReader reader, int whoAmI)
    {
        var id = (PacketId)reader.ReadByte();
        bool server = Main.netMode == NetmodeID.Server;
        switch (id)
        {
            case PacketId.QuizRequest when !server:
                QuizSystem.ClientAsked();
                break;

            case PacketId.QuizDecline when server:
                QuizSystem.ServerDeclined(whoAmI);
                break;

            case PacketId.QuizOffer when server:
            {
                (QuizKind kind, string itemKey, int variant, string[] options) = ReadQuestion(reader);
                QuizSystem.ServerOffered(whoAmI, kind, itemKey, variant, options);
                break;
            }

            case PacketId.QuizShow when !server:
            {
                int answerer = reader.ReadByte();
                (QuizKind kind, string itemKey, int variant, string[] options) = ReadQuestion(reader);
                int seconds = reader.ReadByte();
                QuizSystem.ClientShow(answerer, kind, itemKey, variant, options, seconds);
                break;
            }

            case PacketId.QuizAnswer when server:
                QuizSystem.ServerAnswered(whoAmI, reader.ReadByte());
                break;

            case PacketId.QuizResult when !server:
            {
                int answerer = reader.ReadByte();
                int chosen = reader.ReadByte();
                int correct = reader.ReadByte();
                var kind = (QuizKind)reader.ReadByte();
                string itemKey = ReadText(reader);
                int variant = reader.ReadByte();
                QuizSystem.ShowResult(answerer, chosen, correct, kind, itemKey, variant);
                break;
            }

            case PacketId.QuizCancel when !server:
                QuizSystem.ClientCancel();
                break;
        }
    }
}
