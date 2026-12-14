using System.Collections.Generic;

namespace ChineseTerraria.Core;

/// <summary>Stops the same phrase from being narrated over and over while the player repeats an action.</summary>
public sealed class NarrationThrottle
{
    public const double CooldownSeconds = 20;

    private readonly Dictionary<string, double> _last = new();

    public bool ShouldNarrate(string key, double nowSeconds)
    {
        if (_last.TryGetValue(key, out double last) && nowSeconds >= last && nowSeconds - last < CooldownSeconds)
            return false;
        _last[key] = nowSeconds;
        return true;
    }
}
