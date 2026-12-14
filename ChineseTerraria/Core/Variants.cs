using System.Collections.Generic;

namespace ChineseTerraria.Core;

/// <summary>
/// The game has dozens of zombies, eyes and skeletons that differ only in looks. Each counts as the plain one
/// the book has a phrase for, so killing a bald zombie still teaches 杀僵尸.
/// </summary>
public static class Variants
{
    private static readonly (string Plain, string[] Others)[] Groups =
    {
        ("Zombie", new[]
        {
            "ArmedTorchZombie", "ArmedZombie", "ArmedZombieCenx", "ArmedZombieEskimo", "ArmedZombiePincussion",
            "ArmedZombieSlimed", "ArmedZombieSwamp", "ArmedZombieTwiggy", "BaldZombie", "BigBaldZombie",
            "BigFemaleZombie", "BigPincushionZombie", "BigRainZombie", "BigSlimedZombie", "BigSwampZombie",
            "BigTwiggyZombie", "BigZombie", "BloodZombie", "FemaleZombie", "MaggotZombie", "PincushionZombie",
            "SlimedZombie", "SmallBaldZombie", "SmallFemaleZombie", "SmallPincushionZombie", "SmallRainZombie",
            "SmallSlimedZombie", "SmallSwampZombie", "SmallTwiggyZombie", "SmallZombie", "SwampZombie", "TorchZombie",
            "TwiggyZombie", "ZombieDoctor", "ZombieEskimo", "ZombieMushroom", "ZombieMushroomHat", "ZombiePixie",
            "ZombieRaincoat", "ZombieSuperman", "ZombieSweater", "ZombieXmas", "ZombieElf", "ZombieElfBeard",
            "ZombieElfGirl",
        }),
        ("DemonEye", new[]
        {
            "CataractEye", "CataractEye2", "DemonEye2", "DemonEyeOwl", "DemonEyeSpaceship", "DialatedEye",
            "DialatedEye2", "GreenEye", "GreenEye2", "PurpleEye", "PurpleEye2", "SleepyEye", "SleepyEye2",
        }),
        ("Skeleton", new[]
        {
            "BigSkeleton", "SmallSkeleton", "HeadacheSkeleton", "BigHeadacheSkeleton", "SmallHeadacheSkeleton",
            "MisassembledSkeleton", "BigMisassembledSkeleton", "SmallMisassembledSkeleton", "PantlessSkeleton",
            "BigPantlessSkeleton", "SmallPantlessSkeleton", "SkeletonTopHat", "SkeletonAstonaut", "SkeletonAlien",
            "BoneThrowingSkeleton", "BoneThrowingSkeleton2", "BoneThrowingSkeleton3", "BoneThrowingSkeleton4",
        }),
        ("BlueSlime", new[]
        {
            "GreenSlime", "PurpleSlime", "RedSlime", "YellowSlime", "BlackSlime", "BabySlime", "Pinky", "JungleSlime",
            "SpikedJungleSlime", "UmbrellaSlime", "SlimeMasked", "SlimeRibbonGreen", "SlimeRibbonRed",
            "SlimeRibbonWhite", "SlimeRibbonYellow", "DungeonSlime", "GoldenSlime", "CorruptSlime", "Slimeling",
            "Crimslime", "BigCrimslime", "LittleCrimslime", "IlluminantSlime", "RainbowSlime", "ShimmerSlime",
        }),
        ("IceSlime", new[] { "SpikedIceSlime" }),
        ("Hornet", new[]
        {
            "HornetFatty", "HornetHoney", "HornetLeafy", "HornetSpikey", "HornetStingy", "BigHornetFatty",
            "BigHornetHoney", "BigHornetLeafy", "BigHornetSpikey", "BigHornetStingy", "LittleHornetFatty",
            "LittleHornetHoney", "LittleHornetLeafy", "LittleHornetSpikey", "LittleHornetStingy",
        }),
        ("Bunny", new[] { "BunnySlimed", "BunnyXmas", "PartyBunny", "GoldBunny" }),
        ("CaveBat", new[] { "SporeBat", "IlluminantBat" }),
    };

    private static readonly Dictionary<string, string> PlainOf = Build();

    private static Dictionary<string, string> Build()
    {
        var map = new Dictionary<string, string>();
        foreach ((string plain, string[] others) in Groups)
        {
            foreach (string other in others)
                map.Add(other, plain);
        }
        return map;
    }

    /// <summary>Every look-alike and the plain enemy it counts as.</summary>
    public static IReadOnlyDictionary<string, string> Enemies => PlainOf;

    /// <summary>The plain enemy this one counts as, or null when it only counts as itself.</summary>
    public static string? Enemy(string name) => PlainOf.TryGetValue(name, out string? plain) ? plain : null;
}
