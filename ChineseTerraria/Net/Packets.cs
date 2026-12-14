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
    /// <summary>Client to server: I have met enough phrases for the teacher to move in.</summary>
    TeacherUnlock = 8,
}

public static class Packets
{
    private static ModPacket Begin(PacketId id)
    {
        ModPacket packet = ModContent.GetInstance<ChineseTerraria>().GetPacket();
        packet.Write((byte)id);
        return packet;
    }

    // ---- sending ----

    public static void SendRequest(int toClient) => Begin(PacketId.QuizRequest).Send(toClient);

    public static void SendDecline() => Begin(PacketId.QuizDecline).Send();

    public static void SendOffer(Quiz quiz)
    {
        ModPacket packet = Begin(PacketId.QuizOffer);
        Wire.WriteQuestion(packet, quiz.Kind, quiz.ItemKey, quiz.Variant, quiz.Options);
        packet.Send();
    }

    public static void SendShow(int answerer, QuizKind kind, string itemKey, int variant, IReadOnlyList<string> options, int seconds)
    {
        ModPacket packet = Begin(PacketId.QuizShow);
        packet.Write((byte)answerer);
        Wire.WriteQuestion(packet, kind, itemKey, variant, options);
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

    public static void SendTeacherUnlock() => Begin(PacketId.TeacherUnlock).Send();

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

            case PacketId.TeacherUnlock when server:
                TeacherSystem.Unlocked = true;
                break;

            case PacketId.QuizDecline when server:
                QuizSystem.ServerDeclined(whoAmI);
                break;

            case PacketId.QuizOffer when server:
            {
                (QuizKind kind, string itemKey, int variant, string[] options) = Wire.ReadQuestion(reader);
                QuizSystem.ServerOffered(whoAmI, kind, itemKey, variant, options);
                break;
            }

            case PacketId.QuizShow when !server:
            {
                int answerer = reader.ReadByte();
                (QuizKind kind, string itemKey, int variant, string[] options) = Wire.ReadQuestion(reader);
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
                string itemKey = Wire.ReadText(reader);
                int variant = reader.ReadByte();
                QuizSystem.ClientResult(answerer, chosen, correct, kind, itemKey, variant);
                break;
            }

            case PacketId.QuizCancel when !server:
                QuizSystem.ClientCancel();
                break;
        }
    }
}
