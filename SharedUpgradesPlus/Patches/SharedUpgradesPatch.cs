using HarmonyLib;
using SharedUpgradesPlus.Models;
using SharedUpgradesPlus.Services;
using System.Collections.Generic;
using System.Linq;

namespace SharedUpgradesPlus.Patches
{
    [HarmonyPatch(typeof(ItemUpgrade), "PlayerUpgrade")]
    internal class SharedUpgradesPatch
    {
        private static PlayerAvatar? GetUpgradePlayer(ItemUpgrade instance, out int viewID)
        {
            viewID = 0;

            if (instance.itemToggle is not ItemToggle { toggleState: true })
                return null;

            viewID = instance.itemToggle.playerTogglePhotonID;
            return SemiFunc.PlayerAvatarGetFromPhotonID(viewID);
        }

        [HarmonyPrefix]
        public static void Prefix(ItemUpgrade __instance, out UpgradeContext? __state)
        {
            __state = default;

            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;

            PlayerAvatar? avatar = GetUpgradePlayer(__instance, out int viewID);
            if (UpgradeDropService.TakeDroppedUse(__instance, avatar))
            {
                SharedUpgradesPlus.LogVerbose("[Purchase] that one got knocked off somebody, not sharing it.");
                return;
            }

            if (!ConfigService.IsSharedUpgradesEnabled()) return;

            if (avatar is null)
            {
                SharedUpgradesPlus.LogVerbose("[Purchase] upgrade interaction fired but couldn't find a player, skipping.");
                return;
            }

            string steamID = avatar.steamID;
            if (string.IsNullOrEmpty(steamID)) return;

            string? itemName = null;
            if (__instance.itemAttributes is ItemAttributes attrs && attrs.item != null)
                itemName = attrs.item.name;

            SharedUpgradesPlus.LogVerbose($"[Purchase] {avatar.playerName} is buying '{itemName}'");

            // Track upgrade levels before the purchase goes through
            __state = new UpgradeContext
            (
                steamID: steamID,
                playerName: avatar.playerName,
                viewID: viewID,
                levelsBefore: SnapshotService.SnapshotPlayerStats(steamID),
                itemName: itemName
            );
        }

        [HarmonyPostfix]
        public static void Postfix(UpgradeContext? __state)
        {
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (__state is null) return;

            SharedUpgradesPlus.LogVerbose($"[Purchase] checking what {__state.PlayerName} just bought (item='{__state.ItemName}')");

            // REPOLib upgrades are shared by PlayerUpgradePatches when its hook is in.
            HashSet<string> repoLibKeys = PlayerUpgradePatches.IsHooked ? RepoLibInterop.GetModdedUpgradeKeys() : [];
            bool LeftToRepoLib(string key) => repoLibKeys.Contains(key) && !RegistryService.Instance.IsVanilla(key);

            var changes = PurchaseScan.Changes(
                StatsManager.instance.dictionaryOfDictionaries.Select(kvp => new KeyValuePair<string, int>(kvp.Key, kvp.Value.GetValueOrDefault(__state.SteamID, 0))),
                __state.LevelsBefore,
                RegistryService.Instance.IsRegistered,
                LeftToRepoLib);

            bool distributed = changes.Count > 0;
            foreach (var (key, difference) in changes)
            {
                SharedUpgradesPlus.LogAlways($"[Purchase] {__state.PlayerName} bought {key} (+{difference}), distributing...");
                DistributionService.DistributeUpgrade(
                    context: __state,
                    upgradeKey: key,
                    difference: difference
                );
            }

            SharedUpgradesPlus.LogVerbose($"[Purchase] scan done, distributed={distributed}");

            // Match the item name against registered modded upgrades to identify the purchase
            if (!distributed && __state.ItemName != null && ConfigService.IsModdedUpgradesEnabled())
            {
                SharedUpgradesPlus.LogVerbose($"[Purchase] no vanilla upgrades changed, checking modded match for '{__state.ItemName}'");

                string? matchedKey = PurchaseScan.ItemNameFallback(MatchItemNameToModdedUpgrade(__state.ItemName), LeftToRepoLib);
                if (matchedKey != null)
                {
                    SharedUpgradesPlus.LogInfo($"[Purchase] {__state.PlayerName} ({__state.SteamID}) bought modded {matchedKey} (+1), distributing...");
                    DistributionService.DistributeUpgrade(
                        context: __state,
                        upgradeKey: matchedKey,
                        difference: 1
                    );
                }
                else
                {
                    SharedUpgradesPlus.LogVerbose($"[Purchase] no match for '{__state.ItemName}', nothing to distribute.");
                }
            }
        }

        private static string? MatchItemNameToModdedUpgrade(string itemName)
        {
            foreach (Upgrade upgrade in RegistryService.Instance.ModdedUpgrades)
            {
                if (UpgradeKeyMatch.ItemNameMatches(itemName, upgrade.CleanName))
                    return upgrade.Name;
            }
            return null;
        }
    }
}
