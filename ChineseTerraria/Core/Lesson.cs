using System;
using System.Collections.Generic;
using System.Linq;

namespace ChineseTerraria.Core;

/// <summary>What the teacher gives at the end of a lesson.</summary>
public enum LessonReward { Encouragement, Praise, PraiseAndScroll }

/// <summary>
/// The teacher's daily lesson: a few questions in a row about the things the learner knows least well.
/// Nothing is lost for a wrong answer; doing well is rewarded. One lesson a day.
/// </summary>
public sealed class Lesson
{
    public const int Length = 5;

    private readonly List<string> _keys;

    public Lesson(IEnumerable<string> keys) => _keys = keys.ToList();

    public int Total => _keys.Count;
    /// <summary>Questions answered so far.</summary>
    public int Asked { get; private set; }
    public int Right { get; private set; }
    public bool Finished => Asked >= Total;
    /// <summary>The item the next question is about, or null when the lesson is over.</summary>
    public string? NextKey => Finished ? null : _keys[Asked];

    public void Record(bool correct)
    {
        if (Finished)
            return;
        Asked++;
        if (correct)
            Right++;
    }

    /// <summary>Leaves out the next item without scoring it, when no question can be made about it.</summary>
    public void Skip()
    {
        if (!Finished)
            _keys.RemoveAt(Asked);
    }

    /// <summary>All right earns praise and a scroll; one slip still earns praise.</summary>
    public LessonReward Reward =>
        Total == 0 ? LessonReward.Encouragement
        : Right >= Total ? LessonReward.PraiseAndScroll : Right >= Total - 1 ? LessonReward.Praise : LessonReward.Encouragement;

    /// <summary>A lesson on the learner's weakest items, or null when they have not met enough yet.</summary>
    public static Lesson? Plan(PhraseBook book, Progress progress, QuizSettings settings)
    {
        List<string> keys = progress.Weakest(Length, key => book.Item(key) is { } item && (settings.Words || item is Phrase));
        return keys.Count < Length ? null : new Lesson(keys);
    }

    /// <summary>A number for the calendar day, to remember when the last lesson was: 20261214.</summary>
    public static int DayNumber(DateTime day) => day.Year * 10000 + day.Month * 100 + day.Day;
}
