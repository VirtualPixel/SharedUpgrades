using System;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    // How high the team max was the last time somebody got caught up on an upgrade.
    // Everything up to there has had its dice rolled already, win or lose, so a
    // rejoin shouldn't roll it again. Cleared with the room and with every run.
    public sealed class SyncMemory
    {
        private readonly Dictionary<(string steamID, string key), int> _rolled = [];

        public int Rolled(string steamID, string key) => _rolled.GetValueOrDefault((steamID, key), 0);

        public void Record(string steamID, string key, int teamMax)
        {
            _rolled[(steamID, key)] = Math.Max(Rolled(steamID, key), teamMax);
        }

        public void Clear() => _rolled.Clear();

        // A loaded save is everything already rolled: each player in it got their
        // chance at the save's best level back when it happened. The save leaves
        // out zeros, so anyone in any upgrade or in its name list counts for all of them.
        public void RecordSave(IReadOnlyDictionary<string, Dictionary<string, int>> stats, Func<string, bool> isRegistered, IEnumerable<string>? names = null)
        {
            var inSave = new HashSet<string>(names ?? []);
            foreach (var stat in stats)
            {
                if (isRegistered(stat.Key)) inSave.UnionWith(stat.Value.Keys);
            }

            foreach (var stat in stats)
            {
                if (!isRegistered(stat.Key) || stat.Value.Count == 0) continue;
                int max = 0;
                foreach (int level in stat.Value.Values) max = Math.Max(max, level);
                foreach (string steamID in inSave) Record(steamID, stat.Key, max);
            }
        }
    }
}
