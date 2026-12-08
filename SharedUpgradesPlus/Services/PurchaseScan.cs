using System;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    // Upgrades the buyer went up in. REPOLib ones are left to PlayerUpgradePatches
    // or they'd go out twice.
    public static class PurchaseScan
    {
        public static List<(string Key, int Difference)> Changes(
            IEnumerable<KeyValuePair<string, int>> levelsNow,
            IReadOnlyDictionary<string, int> levelsBefore,
            Func<string, bool> isRegistered,
            Func<string, bool> leftToRepoLib)
        {
            var changes = new List<(string, int)>();
            foreach (var (key, now) in levelsNow)
            {
                if (!isRegistered(key) || leftToRepoLib(key)) continue;
                levelsBefore.TryGetValue(key, out int before);
                if (now > before) changes.Add((key, now - before));
            }
            return changes;
        }

        // The shop item name guess, only for an upgrade nothing else will share.
        public static string? ItemNameFallback(string? matchedKey, Func<string, bool> leftToRepoLib)
        {
            if (matchedKey == null || leftToRepoLib(matchedKey)) return null;
            return matchedKey;
        }
    }
}
