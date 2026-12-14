using System;
using System.Collections.Generic;

namespace ChineseTerraria.Core;

/// <summary>How a recording did when it was played back to speech recognisers (see docs/audit).</summary>
public enum ClipGrade
{
    /// <summary>Heard as written, tones included.</summary>
    Good,
    /// <summary>The syllables were heard; the tones could not be confirmed. Not used for tone listening.</summary>
    TonesUnconfirmed,
    /// <summary>Most recognisers heard something else, or something extra. Not used for any listening question.</summary>
    Unclear,
    /// <summary>No recogniser could find the word in it. Never played.</summary>
    Mute,
}

/// <summary>
/// The result of the audio audit: which recordings are fit for which use. A recording that is not listed is good.
/// The file has one recording per line: its path inside Sounds, a tab, and "tones", "unclear" or "mute".
/// </summary>
public sealed class ClipAudit
{
    private readonly Dictionary<string, ClipGrade> _grades = new(StringComparer.Ordinal);

    /// <summary>An audit that found nothing wrong.</summary>
    public static readonly ClipAudit Clean = new();

    public int Count => _grades.Count;

    public IEnumerable<string> Listed => _grades.Keys;

    public static ClipAudit Parse(string text, out List<string> problems)
    {
        var audit = new ClipAudit();
        problems = new List<string>();
        int number = 0;
        foreach (string raw in text.Split('\n'))
        {
            number++;
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#')
                continue;
            string[] fields = line.Split('\t');
            ClipGrade? grade = fields.Length < 2 ? null : fields[1].Trim() switch
            {
                "tones" => ClipGrade.TonesUnconfirmed,
                "unclear" => ClipGrade.Unclear,
                "mute" => ClipGrade.Mute,
                _ => null,
            };
            if (grade == null || fields[0].Trim().Length == 0)
                problems.Add($"clip-audit.tsv line {number}: expected a recording and tones, unclear or mute");
            else
                audit._grades[fields[0].Trim()] = grade.Value;
        }
        return audit;
    }

    public ClipGrade Grade(string? clip) =>
        clip != null && _grades.TryGetValue(clip, out ClipGrade grade) ? grade : ClipGrade.Good;

    /// <summary>Fit to be played at all.</summary>
    public bool Playable(string? clip) => Grade(clip) != ClipGrade.Mute;

    /// <summary>Fit for "listen and pick the meaning".</summary>
    public bool Clear(string? clip) => Grade(clip) <= ClipGrade.TonesUnconfirmed;

    /// <summary>Fit for "listen and pick the tones".</summary>
    public bool TonesClear(string? clip) => Grade(clip) == ClipGrade.Good;
}
