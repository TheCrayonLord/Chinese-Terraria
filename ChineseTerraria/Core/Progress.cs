using System.Collections.Generic;

namespace ChineseTerraria.Core;

/// <summary>What one character has seen and how they answered. Saved with the character.</summary>
public sealed class Progress
{
    private readonly Dictionary<string, (int Right, int Wrong)> _scores = new();

    public IReadOnlyCollection<string> SeenKeys => _scores.Keys;

    public void MarkSeen(string key) => _scores.TryAdd(key, (0, 0));

    public void Record(string key, bool correct)
    {
        (int right, int wrong) = Score(key);
        _scores[key] = correct ? (right + 1, wrong) : (right, wrong + 1);
    }

    public (int Right, int Wrong) Score(string key) => _scores.TryGetValue(key, out var s) ? s : (0, 0);

    public IEnumerable<(string Key, int Right, int Wrong)> Export()
    {
        foreach (var pair in _scores)
            yield return (pair.Key, pair.Value.Right, pair.Value.Wrong);
    }

    /// <summary>Rebuilds progress from a save. Phrases that are no longer in the book are dropped.</summary>
    public static Progress Import(IEnumerable<(string Key, int Right, int Wrong)> rows, PhraseBook book)
    {
        var progress = new Progress();
        foreach ((string key, int right, int wrong) in rows)
        {
            if (key != null && book.ByKey(key) != null)
                progress._scores[key] = (right < 0 ? 0 : right, wrong < 0 ? 0 : wrong);
        }
        return progress;
    }
}
