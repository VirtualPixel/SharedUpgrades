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
    }
}
