using System;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    public static class UpgradeLevels
    {
        // The upgrade levels the host holds for everyone in the room, in the shape
        // the game's own stat sync sends them: stat key, then steamID to level.
        // Zero levels and people who have left are left out, as the game does.
        public static Dictionary<string, Dictionary<string, int>> ForRoom(
            IReadOnlyDictionary<string, Dictionary<string, int>> all,
            Func<string, bool> isUpgrade,
            ISet<string> present)
        {
            Dictionary<string, Dictionary<string, int>> result = [];
            foreach (var stat in all)
            {
                if (!isUpgrade(stat.Key)) continue;

                Dictionary<string, int> levels = [];
                foreach (var entry in stat.Value)
                {
                    if (entry.Value > 0 && present.Contains(entry.Key)) levels[entry.Key] = entry.Value;
                }
                if (levels.Count > 0) result[stat.Key] = levels;
            }
            return result;
        }
    }
}
