using System.IO;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ChineseTerraria.Systems;

/// <summary>Remembers, with the world, whether the teacher may move in.</summary>
public class TeacherSystem : ModSystem
{
    /// <summary>How many phrases a player must have met before the teacher comes to town.</summary>
    public const int PhrasesToArrive = 10;

    /// <summary>Someone in this world has met enough phrases. Kept by the server (or the singleplayer game).</summary>
    public static bool Unlocked { get; set; }

    public override void ClearWorld() => Unlocked = false;

    public override void SaveWorldData(TagCompound tag)
    {
        if (Unlocked)
            tag["teacherUnlocked"] = true;
    }

    public override void LoadWorldData(TagCompound tag) => Unlocked = tag.ContainsKey("teacherUnlocked");
}
