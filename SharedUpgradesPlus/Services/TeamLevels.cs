using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    public static class TeamLevels
    {
        // Highest level among the people actually in the room. The host keeps a
        // leaver's levels for the rest of the run, so counting everyone in the stats
        // drags every later joiner up to whatever somebody who left once had.
        // No room list (or an empty one, which is what you get mid-load) falls back
        // to everyone, same as before.
        public static int Max(IReadOnlyDictionary<string, int> levels, ISet<string>? present, string? excludeSteamID)
        {
            bool filter = present != null && present.Count > 0;
            int max = 0;
            foreach (var kvp in levels)
            {
                if (!string.IsNullOrEmpty(excludeSteamID) && kvp.Key == excludeSteamID) continue;
                if (filter && !present!.Contains(kvp.Key)) continue;
                if (kvp.Value > max) max = kvp.Value;
            }
            return max;
        }
    }
}
