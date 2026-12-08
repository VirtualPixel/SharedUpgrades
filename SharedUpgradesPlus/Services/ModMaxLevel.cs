using BepInEx.Bootstrap;
using BepInEx.Configuration;
using System;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    // The level an upgrade's own mod stops at, so sharing doesn't go past it.
    //   SLRUpgradePack 0.6.1: section "<Name> Upgrade", key "Maximum Level"
    // TryGetEntry, never Bind, or we'd write into their config.
    public static class ModMaxLevel
    {
        private const string SlrGuid = "SolarAaron.SLRUpgradePack";
        private const string SlrSectionSuffix = " Upgrade";
        private const string SlrKey = "Maximum Level";

        private static readonly Dictionary<string, int> _cache = new();

        internal static void InvalidateCache() => _cache.Clear();

        // 0 when the upgrade's mod sets no maximum.
        public static int For(string upgradeKey)
        {
            if (_cache.TryGetValue(upgradeKey, out int cached)) return cached;

            int max = 0;
            if (Chainloader.PluginInfos.TryGetValue(SlrGuid, out var slr) && slr.Instance != null)
            {
                ConfigFile config = slr.Instance.Config;
                foreach (var def in config.Keys)
                {
                    if (!SlrSectionNames(def.Section, def.Key, upgradeKey)) continue;
                    if (config.TryGetEntry<int>(def, out var entry)) max = entry.Value;
                    break;
                }
            }

            _cache[upgradeKey] = max;
            return max;
        }

        public static bool SlrSectionNames(string section, string key, string upgradeKey)
        {
            if (key != SlrKey || section == null || !section.EndsWith(SlrSectionSuffix, StringComparison.Ordinal))
                return false;
            return UpgradeKeyMatch.IdMatchesKey(section[..^SlrSectionSuffix.Length], upgradeKey);
        }

        // The share limit an upgrade ends up with: the lower of the config slider
        // and its mod's own maximum, where 0 means that side sets none.
        public static int Combine(int configured, int modMax)
        {
            if (configured <= 0) return Math.Max(0, modMax);
            if (modMax <= 0) return configured;
            return Math.Min(configured, modMax);
        }
    }
}
