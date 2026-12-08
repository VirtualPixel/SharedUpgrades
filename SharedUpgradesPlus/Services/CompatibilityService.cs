using System.Collections.Generic;
using BepInEx.Bootstrap;
using BepInEx.Configuration;

namespace SharedUpgradesPlus.Services;

// MoreUpgrades interop. MoreUpgrades has no single sharing switch; every one
// of its upgrades carries two per-upgrade config booleans. "Allow Team
// Upgrades" applies the item to the whole team, so sharing it too gives the
// team two; we leave those keys alone. "Sync Host Upgrades" only sets everyone
// to the host's level every tick, which wipes a client's purchase, so those
// still get shared: the host gets the copy and the sync carries it to the rest.
//
// The config is read live through Chainloader (TryGetEntry, never Bind:
// Bind would write OUR default into THEIR config file when a key is absent).
// Section names are display names ("Extra Life") and stat keys are camelCase
// ("...ExtraLife"), so UpgradeKeyMatch does the lining up.
public static class CompatibilityService
{
    private const string MoreUpgradesGuid = "bulletbot.moreupgrades";

    private static ConfigFile? _moreUpgradesConfig;
    private static bool _resolved;

    // Per-key verdict cache, rebuilt when the registry rescans (new keys can
    // show up on RunStartStats / LoadGame, and the user can flip MoreUpgrades
    // toggles between runs via its own config UI).
    private static readonly Dictionary<string, bool> _sharedByMoreUpgrades = new();
    private static readonly Dictionary<string, bool> _teamPooled = new();
    private static readonly Dictionary<string, bool> _spent = new();
    private static readonly Dictionary<string, bool> _syncedFromHost = new();

    internal static void InvalidateCache()
    {
        _sharedByMoreUpgrades.Clear();
        _teamPooled.Clear();
        _spent.Clear();
        _syncedFromHost.Clear();
    }

    // The upgrade's mod already adds up everyone's level (TeamPooledUpgrades), and AvoidTeamPooledMultiply is on.
    public static bool IsTeamPooled(string upgradeKey)
    {
        if (!ConfigService.IsAvoidTeamPooledMultiplyEnabled()) return false;
        if (_teamPooled.TryGetValue(upgradeKey, out bool cached)) return cached;

        bool pooled = TeamPooledUpgrades.IsPooled(upgradeKey, Chainloader.PluginInfos.ContainsKey);
        if (pooled)
            SharedUpgradesPlus.LogInfo($"[Compat] {upgradeKey} already adds up every player's level, not sharing it.");
        _teamPooled[upgradeKey] = pooled;
        return pooled;
    }

    // True for an upgrade whose levels get used up (see SpentUpgrades). Catching
    // up skips these so a spent one isn't refilled.
    public static bool IsSpent(string upgradeKey)
    {
        if (_spent.TryGetValue(upgradeKey, out bool cached)) return cached;
        bool spent = SpentUpgrades.IsSpent(upgradeKey, Chainloader.PluginInfos.ContainsKey);
        _spent[upgradeKey] = spent;
        return spent;
    }

    // The MoreUpgrades toggle that hands the item to the whole team by itself.
    public static bool SharesItself(string configKey) => configKey == "Allow Team Upgrades";

    // True when MoreUpgrades' Sync Host Upgrades is on for this upgrade.
    public static bool IsSyncedFromHost(string upgradeKey)
    {
        if (_syncedFromHost.TryGetValue(upgradeKey, out bool cached)) return cached;
        bool synced = MoreUpgradesToggleOn(upgradeKey, key => key == "Sync Host Upgrades");
        _syncedFromHost[upgradeKey] = synced;
        return synced;
    }

    // MoreUpgrades shares this one itself and AvoidMoreUpgradesDoubleShare is on.
    public static bool IsSharedByMoreUpgrades(string upgradeKey)
    {
        if (!ConfigService.IsAvoidMoreUpgradesDoubleShareEnabled()) return false;
        if (_sharedByMoreUpgrades.TryGetValue(upgradeKey, out bool cached)) return cached;

        bool shared = MoreUpgradesToggleOn(upgradeKey, SharesItself);
        _sharedByMoreUpgrades[upgradeKey] = shared;
        return shared;
    }

    private static bool MoreUpgradesToggleOn(string upgradeKey, System.Func<string, bool> isToggle)
    {
        var config = ResolveConfig();
        if (config == null) return false;

        foreach (var def in config.Keys)
        {
            if (!isToggle(def.Key)) continue;
            if (!UpgradeKeyMatch.SectionMatchesKey(def.Section, upgradeKey)) continue;
            if (config.TryGetEntry<bool>(def, out var entry) && entry.Value)
            {
                SharedUpgradesPlus.LogInfo($"[Compat] MoreUpgrades has {def.Key} on for '{def.Section}' ({upgradeKey}).");
                return true;
            }
        }
        return false;
    }

    private static ConfigFile? ResolveConfig()
    {
        if (_resolved) return _moreUpgradesConfig;
        _resolved = true;
        if (Chainloader.PluginInfos.TryGetValue(MoreUpgradesGuid, out var info) && info.Instance != null)
        {
            _moreUpgradesConfig = info.Instance.Config;
            SharedUpgradesPlus.LogInfo("[Compat] MoreUpgrades detected, double-share avoidance active.");
        }
        return _moreUpgradesConfig;
    }
}
