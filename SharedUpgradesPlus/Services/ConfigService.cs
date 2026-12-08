using SharedUpgradesPlus.Configuration;
using System.Collections.Generic;
using BepInEx.Configuration;
using SharedUpgradesPlus.Models;

namespace SharedUpgradesPlus.Services
{
    public static class ConfigService
    {
        private static readonly Dictionary<string, ConfigEntry<bool>> upgradeToggles = [];
        private static readonly Dictionary<string, ConfigEntry<int>> limitSliders = [];
        private static readonly HashSet<string> _disabledByDefault =
        [
            "playerUpgradeObjectValue",
            "playerUpgradeObjectDurability"
        ];

        public static bool IsSharedUpgradesEnabled()
        {
            return PluginConfig.EnableSharedUpgrades.Value;
        }

        public static bool IsAvoidMoreUpgradesDoubleShareEnabled()
        {
            return PluginConfig.AvoidMoreUpgradesDoubleShare.Value;
        }

        public static bool IsAvoidTeamPooledMultiplyEnabled()
        {
            return PluginConfig.AvoidTeamPooledMultiply.Value;
        }

        // Built per call so REPOConfig changes apply right away.
        public static ShareRules ShareRules()
        {
            return new ShareRules(
                isVanilla: RegistryService.Instance.IsVanilla,
                moddedEnabled: IsModdedUpgradesEnabled(),
                isUpgradeEnabled: IsUpgradeEnabled,
                isTeamPooled: CompatibilityService.IsTeamPooled,
                isSharedByMoreUpgrades: CompatibilityService.IsSharedByMoreUpgrades,
                isSpent: CompatibilityService.IsSpent);
        }

        public static bool IsPriceScalingEnabled()
        {
            return PluginConfig.ScalePriceWithSharing.Value;
        }

        public static int PricePerExtraCopyPercentage()
        {
            return PluginConfig.PricePerExtraCopy.Value;
        }

        public static bool IsModdedUpgradesEnabled()
        {
            return PluginConfig.EnableModdedUpgrades.Value;
        }

        public static bool IsLateJoinSyncEnabled()
        {
            return PluginConfig.EnableLateJoinSync.Value;
        }

        public static bool IsSharedUpgradeHealEnabled()
        {
            return PluginConfig.EnableSharedUpgradeHeal.Value;
        }

        public static bool IsShareNotificationEnabled()
        {
            return PluginConfig.EnableShareNotification.Value;
        }

        public static int SharedUpgradesChancePercentage()
        {
            return PluginConfig.SharedUpgradeChance.Value;
        }

        public static bool RollSharedUpgradesChance()
        {
            return Roll(PluginConfig.SharedUpgradeChance.Value);
        }

        public static bool IsWholeTeamChance()
        {
            return PluginConfig.SharedUpgradeChanceMode.Value == PluginConfig.ChanceWholeTeam;
        }

        private static bool Roll(int chance)
        {
            return UnityEngine.Random.Range(0, 100) < chance;
        }

        public static bool IsDebugLoggingEnabled() => PluginConfig.LoggingLevel.Value >= Configuration.VerbosityLevel.Debug;
        public static bool IsVerboseLoggingEnabled() => PluginConfig.LoggingLevel.Value >= Configuration.VerbosityLevel.Verbose;

        public static bool IsUpgradeEnabled(string upgradeKey)
        {
            if (upgradeToggles.TryGetValue(upgradeKey, out var toggle))
                return toggle.Value;

            return true;
        }

        public static int UpgradeShareLimit(string upgradeKey)
        {
            int configured = limitSliders.TryGetValue(upgradeKey, out var limit) ? limit.Value : 0;
            return ModMaxLevel.Combine(configured, ModMaxLevel.For(upgradeKey));
        }

        public static void LoadModsIntoConfig()
        {
            if (PluginConfig.ConfigFile == null) return;

            RegisterToggles(RegistryService.Instance.VanillaUpgrades, "Vanilla Upgrades");
            RegisterToggles(RegistryService.Instance.ModdedUpgrades, "Modded Upgrades");
        }

        private static void RegisterToggles(IEnumerable<Upgrade> upgrades, string section)
        {
            foreach (Upgrade upgrade in upgrades)
            {
                if (upgradeToggles.ContainsKey(upgrade.Name)) continue;

                upgradeToggles[upgrade.Name] = PluginConfig.ConfigFile!.Bind(
                    section,
                    upgrade.CleanName,
                    !_disabledByDefault.Contains(upgrade.Name),
                    $"Enable sharing for {upgrade.CleanName}"
                );

                limitSliders[upgrade.Name] = PluginConfig.ConfigFile!.Bind(
                    section,
                    upgrade.CleanName + " Share Limit",
                    0,
                    new ConfigDescription(
                        "Others won't receive this upgrade past this level (0 = unlimited). Also stops at the upgrade's own max level if its mod has one",
                        new AcceptableValueRange<int>(0, 100)
                    )
                );
            }
        }
    }
}
