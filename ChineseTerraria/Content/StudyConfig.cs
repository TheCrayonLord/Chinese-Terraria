using System.ComponentModel;
using ChineseTerraria.Core;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace ChineseTerraria.Content;

public enum Difficulty
{
    /// <summary>Follow the character's rank: harder kinds of question open up as they master more.</summary>
    Auto,
    Beginner,
    Apprentice,
    Scholar,
}

/// <summary>Each player's own choices about what they are taught and asked.</summary>
public class StudyConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(Difficulty.Auto)]
    [DrawTicks]
    public Difficulty Difficulty;

    [DefaultValue(true)]
    public bool WordQuizzes;

    [DefaultValue(true)]
    public bool SentenceQuizzes;

    [DefaultValue(true)]
    public bool NarrateSentences;

    [DefaultValue(true)]
    public bool CountThings;

    [DefaultValue(true)]
    public bool ColourTones;

    [DefaultValue(false)]
    public bool HideEnglishWhenMastered;

    /// <summary>The settings as the quiz builder wants them.</summary>
    public static QuizSettings For(Progress progress, bool canListen, System.Func<string, bool> hasClip)
    {
        StudyConfig config = ModContent.GetInstance<StudyConfig>();
        Rank rank = config.Difficulty switch
        {
            Difficulty.Beginner => Rank.Beginner,
            Difficulty.Apprentice => Rank.Apprentice,
            Difficulty.Scholar => Rank.Scholar,
            _ => progress.Rank,
        };
        return new QuizSettings(rank, config.WordQuizzes, config.SentenceQuizzes, canListen, hasClip, ChineseTerraria.Audit);
    }
}
