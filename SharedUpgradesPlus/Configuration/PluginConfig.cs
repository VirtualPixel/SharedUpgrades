using BepInEx.Configuration;

namespace SharedUpgradesPlus.Configuration
{
    public enum VerbosityLevel
    {
        Off = 0,
        Debug = 1,
        Verbose = 2
    }

    internal static class PluginConfig
    {
        public const string ChanceEachPlayer = "Each player";
        public const string ChanceWholeTeam = "Whole team";

        public static ConfigEntry<bool> EnableSharedUpgrades = null!;
        public static ConfigEntry<int> SharedUpgradeChance = null!;
        public static ConfigEntry<string> SharedUpgradeChanceMode = null!;
        public static ConfigEntry<bool> EnableLateJoinSync = null!;
        public static ConfigEntry<bool> EnableModdedUpgrades = null!;
        public static ConfigEntry<bool> AvoidMoreUpgradesDoubleShare = null!;
        public static ConfigEntry<bool> ScalePriceWithSharing = null!;
        public static ConfigEntry<int> PricePerExtraCopy = null!;
        public static ConfigEntry<bool> EnableSharedUpgradeHeal = null!;
        public static ConfigEntry<bool> EnableShareNotification = null!;
        public static ConfigEntry<VerbosityLevel> LoggingLevel = null!;
        public static ConfigFile? ConfigFile;

        public static void Init(ConfigFile config)
        {
            ConfigFile = config;

            EnableSharedUpgrades = config.Bind<bool>(
                "General",
                "EnableSharedUpgrades",
                true,
                "Enable or disable all upgrade sharing"
            );

            SharedUpgradeChance = config.Bind<int>(
                "General",
                "SharedUpgradesChance",
                100,
                new ConfigDescription(
                    "Chance per upgrade level to be shared with each player",
                    new AcceptableValueRange<int>(0, 100)
                )
            );

            SharedUpgradeChanceMode = config.Bind(
                "General",
                "SharedUpgradesChanceMode",
                ChanceEachPlayer,
                new ConfigDescription(
                    "How the share chance is rolled. 'Each player' rolls separately for every teammate, so the team spreads out. 'Whole team' rolls once per purchase, so the whole team gets the upgrade or nobody does.",
                    new AcceptableValueList<string>(ChanceEachPlayer, ChanceWholeTeam)
                )
            );

            EnableLateJoinSync = config.Bind<bool>(
                "General",
                "LateJoinSync",
                true,
                "Sync upgrades to players who join mid-run"
            );

            EnableModdedUpgrades = config.Bind<bool>(
                "General",
                "EnableModdedUpgrades",
                true,
                "Sync upgrades added by other mods"
            );

            AvoidMoreUpgradesDoubleShare = config.Bind<bool>(
                "General",
                "AvoidMoreUpgradesDoubleShare",
                true,
                "When MoreUpgrades is set to team-share one of its own upgrades (its per-upgrade 'Allow Team Upgrades' or 'Sync Host Upgrades' toggles), skip sharing that upgrade here so the team doesn't get it twice"
            );

            ScalePriceWithSharing = config.Bind<bool>(
                "General",
                "ScalePriceWithSharing",
                false,
                "Charge for the copies. One purchase kits out the whole team, so the shop price of an upgrade goes up by how many teammates would receive it. Off by default, prices stay vanilla"
            );

            PricePerExtraCopy = config.Bind<int>(
                "General",
                "PricePerExtraCopy",
                100,
                new ConfigDescription(
                    "Percent of the base price added per teammate who would receive the upgrade. 100 means an upgrade going out to three teammates costs four times base. Only used when ScalePriceWithSharing is on",
                    new AcceptableValueRange<int>(0, 300)
                )
            );

            EnableSharedUpgradeHeal = config.Bind<bool>(
                "Effects",
                "EnableSharedUpgradeHeal",
                false,
                "Heal players to full HP when receiving a shared health upgrade"
            );

            EnableShareNotification = config.Bind<bool>(
                "Effects",
                "EnableShareNotification",
                true,
                "Provide a visual effect when upgrades are shared with you"
            );

            LoggingLevel = config.Bind<VerbosityLevel>(
                "General",
                "LogLevel",
                VerbosityLevel.Off,
                "Off: key events only (sync start/result, purchases). Debug: per-player distribution results and skips. Verbose: full trace of every step."
            );
        }
    }
}
