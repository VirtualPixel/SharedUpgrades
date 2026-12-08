using System.Collections.Generic;
using System.Linq;

namespace SharedUpgradesPlus.Services
{
    // Levels that moved through a knocked off upgrade: -1 on whoever dropped it,
    // +1 on whoever used it. Catch-up counts levels without these, so a rejoin
    // doesn't hand a dropped level back and a picked up one doesn't spread.
    // Kept in the game's stats ("steamID|upgradeKey"), so it's saved with the run.
    public static class UnsharedLevels
    {
        public const string StatsKey = "sharedUpgradesPlusUnshared";

        public static void Add(Dictionary<string, int> offsets, string steamID, string upgradeKey, int amount)
        {
            string key = Key(steamID, upgradeKey);
            int total = offsets.GetValueOrDefault(key, 0) + amount;
            if (total == 0) offsets.Remove(key);
            else offsets[key] = total;
        }

        public static int Of(IReadOnlyDictionary<string, int>? offsets, string steamID, string upgradeKey) =>
            offsets?.GetValueOrDefault(Key(steamID, upgradeKey), 0) ?? 0;

        public static Dictionary<string, int> WithoutThem(IReadOnlyDictionary<string, int> levels, string upgradeKey, IReadOnlyDictionary<string, int>? offsets) =>
            levels.ToDictionary(l => l.Key, l => l.Value - Of(offsets, l.Key, upgradeKey));

        private static string Key(string steamID, string upgradeKey) => steamID + "|" + upgradeKey;
    }
}
