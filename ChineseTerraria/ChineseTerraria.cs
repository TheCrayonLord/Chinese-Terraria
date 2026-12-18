using System.Collections.Generic;
using System.IO;
using System.Linq;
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

    /// <summary>The teacher's path of goals, in order.</summary>
    public static IReadOnlyList<GoalStage> Path { get; private set; } = System.Array.Empty<GoalStage>();

    /// <summary>The short exchanges the teacher can have with the player.</summary>
    public static IReadOnlyList<Dialogue> TeacherDialogues { get; private set; } = System.Array.Empty<Dialogue>();

    /// <summary>Which recordings the audio audit found fit for which use.</summary>
    public static ClipAudit Audit { get; private set; } = ClipAudit.Clean;

    public static ModKeybind? DictionaryKey { get; private set; }

    public static ModKeybind? PracticeKey { get; private set; }

    public override void Load()
    {
        // One calligraphy item for each character; they share a class, so they are added by hand.
        for (int style = 0; style < Content.Tiles.Calligraphy.Pieces.Length; style++)
            AddContent(new Content.Items.CalligraphyScroll(Content.Tiles.Calligraphy.Pieces[style].Name, style));

        string phrases = Encoding.UTF8.GetString(GetFileBytes("Data/phrases.tsv"));
        string words = Encoding.UTF8.GetString(GetFileBytes("Data/words.tsv"));
        Book = PhraseBook.Parse(phrases, words, out List<string> problems);
        foreach (string problem in problems)
            Logger.Warn(problem);
        TeacherGreetings = Greetings.Parse(Encoding.UTF8.GetString(GetFileBytes("Data/greetings.tsv")), out List<string> greetingProblems);
        foreach (string problem in greetingProblems)
            Logger.Warn(problem);
        Path = GoalPath.Parse(Encoding.UTF8.GetString(GetFileBytes("Data/goals.tsv")), Book, out List<string> goalProblems);
        TeacherDialogues = Dialogues.Parse(Encoding.UTF8.GetString(GetFileBytes("Data/dialogues.tsv")), out _, out List<string> dialogueProblems);
        Audit = ClipAudit.Parse(Encoding.UTF8.GetString(GetFileBytes("Data/clip-audit.tsv")), out List<string> auditProblems);
        foreach (string problem in goalProblems.Concat(dialogueProblems).Concat(auditProblems))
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
        Path = System.Array.Empty<GoalStage>();
        TeacherDialogues = System.Array.Empty<Dialogue>();
        Audit = ClipAudit.Clean;
    }

    public override void HandlePacket(BinaryReader reader, int whoAmI) => Packets.Handle(reader, whoAmI);
}
