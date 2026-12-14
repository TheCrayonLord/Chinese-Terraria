using System.Collections.Generic;

namespace ChineseTerraria.Core;

/// <summary>Whose turn it is to answer in multiplayer: round robin by player slot.</summary>
public sealed class TurnOrder
{
    private int _last = -1;

    /// <summary>The next player after the previous one, wrapping round. Null when nobody is playing.</summary>
    public int? Next(IReadOnlyList<int> activePlayers)
    {
        if (activePlayers.Count == 0)
            return null;
        int? best = null;
        int? lowest = null;
        foreach (int p in activePlayers)
        {
            if (lowest == null || p < lowest)
                lowest = p;
            if (p > _last && (best == null || p < best))
                best = p;
        }
        _last = (best ?? lowest)!.Value;
        return _last;
    }
}
