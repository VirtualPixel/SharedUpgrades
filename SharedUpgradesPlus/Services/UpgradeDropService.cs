using Photon.Pun;
using SharedUpgradesPlus.Configuration;
using SharedUpgradesPlus.Models;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SharedUpgradesPlus.Services
{
    // April Fools. A hit can knock an upgrade off you, it lands next to you and
    // whoever uses it keeps it (no sharing). Host only.
    public static class UpgradeDropService
    {
        // RPC name to the upgrade item component that hands it out.
        private static readonly Dictionary<string, Type> ItemComponents = new()
        {
            ["CrouchRest"] = typeof(ItemUpgradePlayerCrouchRest),
            ["ExtraJump"] = typeof(ItemUpgradePlayerExtraJump),
            ["Health"] = typeof(ItemUpgradePlayerHealth),
            ["Launch"] = typeof(ItemUpgradePlayerTumbleLaunch),
            ["MapPlayerCount"] = typeof(ItemUpgradeMapPlayerCount),
            ["Range"] = typeof(ItemUpgradePlayerGrabRange),
            ["Speed"] = typeof(ItemUpgradePlayerSprintSpeed),
            ["Stamina"] = typeof(ItemUpgradePlayerEnergy),
            ["Strength"] = typeof(ItemUpgradePlayerGrabStrength),
            ["Throw"] = typeof(ItemUpgradePlayerGrabThrow),
            ["TumbleWings"] = typeof(ItemUpgradePlayerTumbleWings),
            ["TumbleClimb"] = typeof(ItemUpgradePlayerTumbleClimb),
            ["DeathHeadBattery"] = typeof(ItemUpgradeDeathHeadBattery)
        };

        // Goes in the spawn data so modded players see whose it was. Has to stay
        // 2 entries, PhysGrabObject reads 3+ as a scale.
        public const string DropMarker = "SharedUpgradesPlus.Drop";

        private static readonly Dictionary<string, Item?> _items = new();
        private static readonly Dictionary<string, float> _lastDrop = new();
        private static DropLedger? _ledger;
        private static Dictionary<string, int>? _ledgerCounts;

        public static bool IsOn => UpgradeDropRules.IsOn(PluginConfig.UpgradeDrops.Value, DateTime.Now);

        // Both live in the game's stats so they're saved with the run.
        public static void RegisterStats(StatsManager stats)
        {
            foreach (string key in new[] { DropLedger.StatsKey, UnsharedLevels.StatsKey })
            {
                if (!stats.dictionaryOfDictionaries.ContainsKey(key))
                    stats.dictionaryOfDictionaries.Add(key, new Dictionary<string, int>());
            }
        }

        public static Dictionary<string, int>? Unshared =>
            StatsManager.instance != null && StatsManager.instance.dictionaryOfDictionaries.TryGetValue(UnsharedLevels.StatsKey, out var offsets) ? offsets : null;

        private static DropLedger? Ledger
        {
            get
            {
                if (StatsManager.instance == null || !StatsManager.instance.dictionaryOfDictionaries.TryGetValue(DropLedger.StatsKey, out var counts)) return null;
                if (_ledger == null || !ReferenceEquals(counts, _ledgerCounts))
                {
                    _ledger = new DropLedger(counts);
                    _ledgerCounts = counts;
                }
                return _ledger;
            }
        }

        // True when this upgrade came off somebody. Using it isn't shared, this
        // level or any later one.
        public static bool TakeDroppedUse(ItemUpgrade upgrade, PlayerAvatar? user)
        {
            if (upgrade.upgradeDone || !upgrade.isPlayerUpgrade || upgrade.itemToggle == null || !upgrade.itemToggle.toggleState) return false;
            if (upgrade.itemAttributes == null || upgrade.itemAttributes.item == null) return false;
            int viewID = upgrade.photonView != null ? upgrade.photonView.ViewID : 0;
            if (!(Ledger?.TakeUse(upgrade.itemAttributes.item.name, viewID) ?? false)) return false;

            if (user != null && !string.IsNullOrEmpty(user.steamID) && Unshared is Dictionary<string, int> unshared)
            {
                foreach (var entry in ItemComponents)
                {
                    if (upgrade.GetComponent(entry.Value) == null) continue;
                    UnsharedLevels.Add(unshared, user.steamID, Upgrade.KeyPrefix + entry.Key, 1);
                    break;
                }
            }
            return true;
        }

        public static void OnLevelChange()
        {
            _lastDrop.Clear();
            Ledger?.LevelChanged();
        }

        public static void OnHurt(PlayerAvatar player)
        {
            if (!SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.RunIsLevel() || !IsOn) return;
            if (player == null || player.deadSet || string.IsNullOrEmpty(player.steamID)) return;

            float now = Time.time;
            _lastDrop.TryGetValue(player.steamID, out float last);
            if (!UpgradeDropRules.CooledDown(now, _lastDrop.ContainsKey(player.steamID) ? last : null, PluginConfig.UpgradeDropCooldown.Value)) return;
            if (UnityEngine.Random.Range(0, 100) >= PluginConfig.UpgradeDropChance.Value) return;

            var levels = new Dictionary<string, int>();
            foreach (string name in ItemComponents.Keys)
            {
                if (ItemFor(name) == null) continue;
                if (StatsManager.instance.dictionaryOfDictionaries.TryGetValue(Upgrade.KeyPrefix + name, out var dict))
                    levels[name] = dict.GetValueOrDefault(player.steamID, 0);
            }

            string? upgrade = UpgradeDropRules.Pick(levels, player.playerHealth.health, n => UnityEngine.Random.Range(0, n));
            if (upgrade == null) return;
            if (!TryFindFloor(player.transform.position, out Vector3 spot)) return;

            // Set first: losing Health hurts, and that hurt mustn't drop another one.
            _lastDrop[player.steamID] = now;

            Item item = ItemFor(upgrade)!;
            GameObject dropped = SemiFunc.IsMultiplayer()
                ? PhotonNetwork.InstantiateRoomObject(item.prefab.ResourcePath, spot, Quaternion.identity, 0, [DropMarker, player.playerName])
                : UnityEngine.Object.Instantiate(item.prefab.Prefab, spot, Quaternion.identity);
            int viewID = dropped.GetComponent<PhotonView>() is PhotonView view ? view.ViewID : 0;

            // Counted like an upgrade somebody bought and didn't use yet, so if
            // nobody uses it (or it goes down a hole) the truck brings it back.
            StatsManager.instance.itemsPurchased[item.name] = StatsManager.instance.itemsPurchased.GetValueOrDefault(item.name, 0) + 1;
            Ledger?.Dropped(item.name, viewID);
            if (Unshared is Dictionary<string, int> unshared)
                UnsharedLevels.Add(unshared, player.steamID, Upgrade.KeyPrefix + upgrade, -1);
            if (!SemiFunc.IsMultiplayer() && dropped.GetComponent<ItemAttributes>() is ItemAttributes attributes)
                DropName.Apply(attributes, player.playerName);

            SharedUpgradesPlus.LogAlways($"[AprilFools] {player.playerName} dropped a {upgrade} upgrade.");
            if (SemiFunc.IsMultiplayer())
                PunManager.instance.GetComponent<PhotonView>().RPC("TesterUpgradeCommandRPC", RpcTarget.All, player.steamID, upgrade, -1);
            else
                PunManager.instance.TesterUpgradeCommandRPC(player.steamID, upgrade, -1);
        }

        // Real floor next to the player, the same check the game uses to place
        // enemies, so it never lands over a pit. No floor nearby means no drop.
        private static bool TryFindFloor(Vector3 near, out Vector3 spot)
        {
            spot = default;
            if (!NavMesh.SamplePosition(near, out NavMeshHit hit, 1.5f, -1)) return false;
            if (!Physics.Raycast(hit.position + Vector3.up * 0.5f, Vector3.down, 5f, LayerMask.GetMask("Default"))) return false;
            spot = hit.position + Vector3.up * 0.75f;
            return true;
        }

        private static Item? ItemFor(string upgrade)
        {
            if (_items.TryGetValue(upgrade, out Item? cached)) return cached;
            Item? found = null;
            if (ItemComponents.TryGetValue(upgrade, out Type component))
            {
                foreach (Item item in StatsManager.instance.itemDictionary.Values)
                {
                    if (item == null || item.itemType != SemiFunc.itemType.item_upgrade || item.prefab?.Prefab == null) continue;
                    if (item.prefab.Prefab.GetComponent(component) != null) { found = item; break; }
                }
            }
            _items[upgrade] = found;
            return found;
        }
    }
}
