using System.IO;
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
    /// <summary>Client to server: here is a question about a phrase I have seen.</summary>
    QuizOffer = 3,
    /// <summary>Server to everyone: show this question.</summary>
    QuizShow = 4,
    /// <summary>Client to server: my answer.</summary>
    QuizAnswer = 5,
    /// <summary>Server to everyone: how it ended. Everyone shares the reward or the penalty.</summary>
    QuizResult = 6,
    /// <summary>Server to everyone: the answering player left, forget the question.</summary>
    QuizCancel = 7,
}

public static class Packets
{
    public const int OptionCount = 3;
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

    // ---- sending ----

    public static void SendRequest(int toClient) => Begin(PacketId.QuizRequest).Send(toClient);

    public static void SendDecline() => Begin(PacketId.QuizDecline).Send();

    public static void SendOffer(string hanzi, string pinyin, string[] options, int correctIndex)
    {
        ModPacket packet = Begin(PacketId.QuizOffer);
        packet.Write(hanzi);
        packet.Write(pinyin);
        for (int i = 0; i < OptionCount; i++)
            packet.Write(options[i]);
        packet.Write((byte)correctIndex);
        packet.Send();
    }

    public static void SendShow(int answerer, string hanzi, string[] options, int seconds)
    {
        ModPacket packet = Begin(PacketId.QuizShow);
        packet.Write((byte)answerer);
        packet.Write(hanzi);
        for (int i = 0; i < OptionCount; i++)
            packet.Write(options[i]);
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
    public static void SendResult(int answerer, int chosen, int correctIndex, string hanzi, string pinyin, string english)
    {
        ModPacket packet = Begin(PacketId.QuizResult);
        packet.Write((byte)answerer);
        packet.Write((byte)chosen);
        packet.Write((byte)correctIndex);
        packet.Write(hanzi);
        packet.Write(pinyin);
        packet.Write(english);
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
                string hanzi = ReadText(reader);
                string pinyin = ReadText(reader);
                var options = new string[OptionCount];
                for (int i = 0; i < OptionCount; i++)
                    options[i] = ReadText(reader);
                int correct = reader.ReadByte();
                QuizSystem.ServerOffered(whoAmI, hanzi, pinyin, options, correct);
                break;
            }

            case PacketId.QuizShow when !server:
            {
                int answerer = reader.ReadByte();
                string hanzi = ReadText(reader);
                var options = new string[OptionCount];
                for (int i = 0; i < OptionCount; i++)
                    options[i] = ReadText(reader);
                int seconds = reader.ReadByte();
                QuizSystem.ClientShow(answerer, hanzi, options, seconds);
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
                string hanzi = ReadText(reader);
                string pinyin = ReadText(reader);
                string english = ReadText(reader);
                QuizSystem.ShowResult(answerer, chosen, correct, hanzi, pinyin, english);
                break;
            }

            case PacketId.QuizCancel when !server:
                QuizSystem.ClientCancel();
                break;
        }
    }
}
