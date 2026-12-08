using System.Collections.Generic;
using System.Linq;

namespace SharedUpgradesPlus.Services
{
    public static class SnapshotService
    {
        public static Dictionary<string, int> SnapshotPlayerStats(string steamID)
        {
            if (string.IsNullOrEmpty(steamID) || StatsManager.instance is null)
                return [];

            var result = StatsManager.instance.dictionaryOfDictionaries
                .Where(kvp => RegistryService.Instance.IsRegistered(kvp.Key))
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value.GetValueOrDefault(steamID, 0));

            SharedUpgradesPlus.LogVerbose($"[Snapshot] Player snapshot for {steamID}: {result.Count} upgrade(s).");
            return result;
        }

        // Whether the loaded stats hold any level at all for this player. False for
        // a player the save never saw (joined after the last save, or a host on a
        // copied save).
        public static bool HasAnyLevel(string steamID)
        {
            if (string.IsNullOrEmpty(steamID) || StatsManager.instance is null) return false;

            foreach (var kvp in StatsManager.instance.dictionaryOfDictionaries)
            {
                if (!RegistryService.Instance.IsRegistered(kvp.Key)) continue;
                if (kvp.Value.GetValueOrDefault(steamID, 0) > 0) return true;
            }
            return false;
        }

        public static Dictionary<string, int> SnapshotTeamMaxLevels(string? excludeSteamID = null, bool exact = false)
        {
            Dictionary<string, int> result = [];
            if (StatsManager.instance is null) return result;

            var present = PresentSteamIDs();
            var unshared = UpgradeDropService.Unshared;

            foreach (var kvp in StatsManager.instance.dictionaryOfDictionaries
                .Where(k => RegistryService.Instance.IsRegistered(k.Key)))
            {
                var levels = UnsharedLevels.WithoutThem(kvp.Value, kvp.Key, unshared);
                result[kvp.Key] = TeamLevels.ForCatchUp(levels, present, excludeSteamID, exact);
            }

            SharedUpgradesPlus.LogVerbose($"[Snapshot] Team snapshot (exclude={excludeSteamID ?? "none"}): {result.Count} upgrade(s).");
            return result;
        }

        internal static HashSet<string>? PresentSteamIDs()
        {
            var players = SemiFunc.PlayerGetAll();
            if (players == null) return null;

            var ids = new HashSet<string>();
            foreach (PlayerAvatar player in players)
            {
                if (player != null && !string.IsNullOrEmpty(player.steamID)) ids.Add(player.steamID);
            }
            return ids;
        }
    }
}
