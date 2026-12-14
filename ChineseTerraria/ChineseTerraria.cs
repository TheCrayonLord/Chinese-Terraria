using System.Collections.Generic;
using System.IO;
using System.Text;
using ChineseTerraria.Core;
using ChineseTerraria.Net;
using Terraria.ModLoader;

namespace ChineseTerraria;

public class ChineseTerraria : Mod
{
    /// <summary>The phrase list, loaded once from Data/phrases.tsv inside the mod file.</summary>
    public static PhraseBook Book { get; private set; } = PhraseBook.Parse("", out _);

    public static ModKeybind? DictionaryKey { get; private set; }

    public override void Load()
    {
        string tsv = Encoding.UTF8.GetString(GetFileBytes("Data/phrases.tsv"));
        Book = PhraseBook.Parse(tsv, out List<string> problems);
        foreach (string problem in problems)
            Logger.Warn("phrases.tsv " + problem);
        Logger.Info($"{Book.All.Count} phrases loaded");

        if (!Terraria.Main.dedServ)
            DictionaryKey = KeybindLoader.RegisterKeybind(this, "OpenDictionary", "K");
    }

    public override void Unload()
    {
        DictionaryKey = null;
        Book = PhraseBook.Parse("", out _);
    }

    public override void HandlePacket(BinaryReader reader, int whoAmI) => Packets.Handle(reader, whoAmI);
}
