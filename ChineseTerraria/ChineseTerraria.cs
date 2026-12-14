using System.Collections.Generic;
using System.IO;
using System.Text;
using ChineseTerraria.Core;
using ChineseTerraria.Net;
using Terraria.ModLoader;

namespace ChineseTerraria;

public class ChineseTerraria : Mod
{
    /// <summary>The words and phrases, loaded once from the Data folder inside the mod file.</summary>
    public static PhraseBook Book { get; private set; } = PhraseBook.Empty;

    /// <summary>What the teacher says when spoken to.</summary>
    public static IReadOnlyList<Greeting> TeacherGreetings { get; private set; } = System.Array.Empty<Greeting>();

    public static ModKeybind? DictionaryKey { get; private set; }

    public static ModKeybind? PracticeKey { get; private set; }

    public override void Load()
    {
        string phrases = Encoding.UTF8.GetString(GetFileBytes("Data/phrases.tsv"));
        string words = Encoding.UTF8.GetString(GetFileBytes("Data/words.tsv"));
        Book = PhraseBook.Parse(phrases, words, out List<string> problems);
        foreach (string problem in problems)
            Logger.Warn(problem);
        TeacherGreetings = Greetings.Parse(Encoding.UTF8.GetString(GetFileBytes("Data/greetings.tsv")), out List<string> greetingProblems);
        foreach (string problem in greetingProblems)
            Logger.Warn(problem);
        Logger.Info($"{Book.All.Count} phrases and {Book.Words.Count} words loaded");

        if (!Terraria.Main.dedServ)
        {
            DictionaryKey = KeybindLoader.RegisterKeybind(this, "OpenDictionary", "K");
            PracticeKey = KeybindLoader.RegisterKeybind(this, "PracticeNow", "L");
        }
    }

    public override void Unload()
    {
        DictionaryKey = null;
        PracticeKey = null;
        Book = PhraseBook.Empty;
        TeacherGreetings = System.Array.Empty<Greeting>();
    }

    public override void HandlePacket(BinaryReader reader, int whoAmI) => Packets.Handle(reader, whoAmI);
}
