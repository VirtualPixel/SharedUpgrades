using System.Collections.Generic;
using System.Linq;

namespace SharedUpgradesPlus.Services
{
    // Levels that moved through a knocked off upgrade: -1 on whoever dropped it,
    // +1 on whoever used it. Undone when the level ends. Until then catch-up
    // counts levels without these, so a rejoin can't refill or spread them.
    // Kept in the game's stats ("steamID|upgradeKey") so a reload still undoes them.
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

        // What it takes to put everyone back. Clears the offsets.
        public static List<(string SteamID, string UpgradeKey, int Amount)> Undo(Dictionary<string, int> offsets)
        {
            var undo = new List<(string, string, int)>();
            foreach (var offset in offsets)
            {
                int split = offset.Key.IndexOf('|');
                if (split <= 0 || offset.Value == 0) continue;
                undo.Add((offset.Key.Substring(0, split), offset.Key.Substring(split + 1), -offset.Value));
            }
            offsets.Clear();
            return undo;
        }

        private static string Key(string steamID, string upgradeKey) => steamID + "|" + upgradeKey;
    }
}
