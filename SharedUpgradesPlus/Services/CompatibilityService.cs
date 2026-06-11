using System.Collections.Generic;
using BepInEx.Bootstrap;
using BepInEx.Configuration;

namespace SharedUpgradesPlus.Services;

// MoreUpgrades interop. MoreUpgrades has no single sharing switch; every one
// of its upgrades carries two per-upgrade config booleans ("Allow Team
// Upgrades" applies the item to the whole team, "Sync Host Upgrades" has the
// host sync it). If either is on for an upgrade and we distribute the same
// key, the team gets it twice. So: when MoreUpgrades is sharing an upgrade
// itself, we leave that key alone and keep sharing everything else.
//
// The config is read live through Chainloader (TryGetEntry, never Bind:
// Bind would write OUR default into THEIR config file when a key is absent).
// Section names are display names ("Extra Life"), stat keys are camelCase
// ("...ExtraLife"), so matching is by letters-only lowercase containment.
public static class CompatibilityService
{
    private const string MoreUpgradesGuid = "bulletbot.moreupgrades";

    private static ConfigFile? _moreUpgradesConfig;
    private static bool _resolved;

    // Per-key verdict cache, rebuilt when the registry rescans (new keys can
    // show up on RunStartStats / LoadGame, and the user can flip MoreUpgrades
    // toggles between runs via its own config UI).
    private static readonly Dictionary<string, bool> _sharedByMoreUpgrades = new();

    internal static void InvalidateCache() => _sharedByMoreUpgrades.Clear();

    // True when MoreUpgrades is already team-sharing this upgrade and the
    // user kept our avoidance on. DistributionService skips the key then.
    public static bool IsSharedByMoreUpgrades(string upgradeKey)
    {
        if (!ConfigService.IsAvoidMoreUpgradesDoubleShareEnabled()) return false;
        if (_sharedByMoreUpgrades.TryGetValue(upgradeKey, out bool cached)) return cached;

        bool shared = CheckMoreUpgradesConfig(upgradeKey);
        _sharedByMoreUpgrades[upgradeKey] = shared;
        return shared;
    }

    private static bool CheckMoreUpgradesConfig(string upgradeKey)
    {
        var config = ResolveConfig();
        if (config == null) return false;

        string needle = LettersOnly(upgradeKey);
        foreach (var def in config.Keys)
        {
            if (def.Key != "Allow Team Upgrades" && def.Key != "Sync Host Upgrades") continue;
            string section = LettersOnly(def.Section);
            if (section.Length == 0 || !needle.Contains(section)) continue;
            if (config.TryGetEntry<bool>(def, out var entry) && entry.Value)
            {
                SharedUpgradesPlus.LogInfo($"[Compat] MoreUpgrades shares '{def.Section}' itself ({def.Key}=true), leaving {upgradeKey} to it.");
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

    private static string LettersOnly(string value)
    {
        var sb = new System.Text.StringBuilder(value.Length);
        foreach (char c in value)
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }
}
