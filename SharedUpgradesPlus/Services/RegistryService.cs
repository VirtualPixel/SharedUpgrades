using SharedUpgradesPlus.Models;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    public sealed class RegistryService
    {
        public IReadOnlyCollection<Upgrade> VanillaUpgrades => vanillaUpgrades.Values;
        public IReadOnlyCollection<Upgrade> ModdedUpgrades => moddedUpgrades.Values;

        // Keyed by stat key: every purchase walks the whole stats dictionary asking
        // whether each entry is one of ours, so these want to be lookups.
        private readonly Dictionary<string, Upgrade> vanillaUpgrades = [];
        private readonly Dictionary<string, Upgrade> moddedUpgrades = [];

        public static RegistryService Instance { get; } = new();

        private RegistryService() { }

        public void RegisterAll(DiscoveredUpgradesResult result)
        {
            foreach (string key in result.Vanilla)
                vanillaUpgrades[key] = new Upgrade(key);
            foreach (string key in result.Modded)
                moddedUpgrades[key] = new Upgrade(key);

            CompatibilityService.InvalidateCache();
            ModMaxLevel.InvalidateCache();
            SharedUpgradesPlus.Logger.LogInfo($"Discovered {vanillaUpgrades.Count} vanilla and {moddedUpgrades.Count} modded upgrade(s).");

            if (result.Vanilla.Count > 0)
                SharedUpgradesPlus.LogVerbose($"Vanilla: {string.Join(", ", result.Vanilla)}");
            if (result.Modded.Count > 0)
                SharedUpgradesPlus.LogVerbose($"Modded: {string.Join(", ", result.Modded)}");
        }

        public void Clear()
        {
            SharedUpgradesPlus.LogVerbose($"Registry cleared ({vanillaUpgrades.Count} vanilla, {moddedUpgrades.Count} modded).");
            vanillaUpgrades.Clear();
            moddedUpgrades.Clear();
        }

        public bool IsVanilla(string key) => vanillaUpgrades.ContainsKey(key);

        public bool IsRegistered(string key) => vanillaUpgrades.ContainsKey(key) || moddedUpgrades.ContainsKey(key);
    }
}
