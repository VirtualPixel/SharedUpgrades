using Photon.Pun;
using SharedUpgradesPlus.Configuration;
using SharedUpgradesPlus.Models;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SharedUpgradesPlus.Services
{
    // April Fools. A hit can knock an upgrade off you, it pops out in front of
    // your face and anyone can use it (no sharing). When the level ends it all
    // goes back the way it was. Host only.
    public static class UpgradeDropService
    {
        // RPC name to the upgrade item component that hands it out. No Health.
        private static readonly Dictionary<string, Type> ItemComponents = new()
        {
            ["CrouchRest"] = typeof(ItemUpgradePlayerCrouchRest),
            ["ExtraJump"] = typeof(ItemUpgradePlayerExtraJump),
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

        private const float InFront = 0.6f;

        private static readonly Dictionary<string, Item?> _items = new();
        private static readonly Dictionary<string, float> _lastDrop = new();
        private static readonly HashSet<int> _dropped = new();
        private static (string Item, int Count)? _boughtBefore;

        public static bool IsOn => UpgradeDropRules.IsOn(PluginConfig.UpgradeDrops.Value, DateTime.Now);

        public static void RegisterStats(StatsManager stats)
        {
            if (!stats.dictionaryOfDictionaries.ContainsKey(UnsharedLevels.StatsKey))
                stats.dictionaryOfDictionaries.Add(UnsharedLevels.StatsKey, new Dictionary<string, int>());
        }

        public static Dictionary<string, int>? Unshared =>
            StatsManager.instance != null && StatsManager.instance.dictionaryOfDictionaries.TryGetValue(UnsharedLevels.StatsKey, out var offsets) ? offsets : null;

        // True when this upgrade came off somebody. Using it isn't shared.
        public static bool TakeDroppedUse(ItemUpgrade upgrade, PlayerAvatar? user)
        {
            if (upgrade.upgradeDone || !upgrade.isPlayerUpgrade || upgrade.itemToggle == null || !upgrade.itemToggle.toggleState) return false;
            if (!_dropped.Remove(upgrade.gameObject.GetInstanceID())) return false;

            if (upgrade.itemAttributes != null && upgrade.itemAttributes.item != null)
            {
                string item = upgrade.itemAttributes.item.name;
                _boughtBefore = (item, StatsManager.instance.itemsPurchased.GetValueOrDefault(item, 0));
            }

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

        // Using an upgrade knocks one off the bought count, and a dropped one was
        // never bought, so put the count back or a real one in the truck goes missing.
        public static void AfterUse()
        {
            if (_boughtBefore is not (string item, int count)) return;
            _boughtBefore = null;
            if (count > 0) StatsManager.instance.itemsPurchased[item] = count;
        }

        // Level's ending, put the levels back. Whatever is still lying around goes with the level.
        public static void UndoDrops()
        {
            if (!SemiFunc.IsMasterClientOrSingleplayer() || Unshared is not Dictionary<string, int> unshared || unshared.Count == 0) return;

            foreach (var (steamID, upgradeKey, amount) in UnsharedLevels.Undo(unshared))
            {
                string name = upgradeKey.Substring(Upgrade.KeyPrefix.Length);
                SharedUpgradesPlus.LogAlways($"[AprilFools] level over, {steamID} {name} {amount:+0;-0}");

                if (StatsManager.instance.dictionaryOfDictionaries.TryGetValue(upgradeKey, out var levels))
                    levels[steamID] = Math.Max(0, levels.GetValueOrDefault(steamID, 0) + amount);
            }
        }

        public static void OnLevelChange()
        {
            _lastDrop.Clear();
            _dropped.Clear();
        }

        public static void OnHurt(PlayerAvatar player)
        {
            if (!SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.RunIsLevel() || !IsOn) return;
            if (player == null || player.deadSet || string.IsNullOrEmpty(player.steamID)) return;

            float now = Time.time;
            float? last = _lastDrop.TryGetValue(player.steamID, out float t) ? t : null;
            if (!UpgradeDropRules.CooledDown(now, last, PluginConfig.UpgradeDropCooldown.Value)) return;
            if (UnityEngine.Random.Range(0, 100) >= PluginConfig.UpgradeDropChance.Value) return;

            var levels = new Dictionary<string, int>();
            foreach (string name in ItemComponents.Keys)
            {
                if (ItemFor(name) == null) continue;
                if (StatsManager.instance.dictionaryOfDictionaries.TryGetValue(Upgrade.KeyPrefix + name, out var dict))
                    levels[name] = dict.GetValueOrDefault(player.steamID, 0);
            }

            string? upgrade = UpgradeDropRules.Pick(levels, n => UnityEngine.Random.Range(0, n));
            if (upgrade == null) return;
            if (!TryFindSpot(player, out Vector3 spot)) return;

            _lastDrop[player.steamID] = now;

            Item item = ItemFor(upgrade)!;
            Quaternion facing = Quaternion.LookRotation(-Flat(player.PlayerVisionTarget.VisionTransform.forward, player.transform.forward));
            GameObject dropped = SemiFunc.IsMultiplayer()
                ? PhotonNetwork.InstantiateRoomObject(item.prefab.ResourcePath, spot, facing, 0, [DropMarker, player.playerName])
                : UnityEngine.Object.Instantiate(item.prefab.Prefab, spot, facing);
            _dropped.Add(dropped.GetInstanceID());
            if (!SemiFunc.IsMultiplayer() && dropped.GetComponent<ItemAttributes>() is ItemAttributes attributes)
                DropName.Apply(attributes, player.playerName);

            if (Unshared is Dictionary<string, int> unshared)
                UnsharedLevels.Add(unshared, player.steamID, Upgrade.KeyPrefix + upgrade, -1);

            SharedUpgradesPlus.LogAlways($"[AprilFools] {player.playerName} dropped a {upgrade} upgrade.");
            SendLevelChange(player.steamID, upgrade, -1);
        }

        private static void SendLevelChange(string steamID, string upgrade, int amount)
        {
            if (SemiFunc.IsMultiplayer())
                PunManager.instance.GetComponent<PhotonView>().RPC("TesterUpgradeCommandRPC", RpcTarget.All, steamID, upgrade, amount);
            else
                PunManager.instance.TesterUpgradeCommandRPC(steamID, upgrade, amount);
        }

        // Face height, a bit in front of where they're looking so they see it fall.
        // Needs real floor under it (same check the game uses for enemy spawns) and no wall in between.
        private static bool TryFindSpot(PlayerAvatar player, out Vector3 spot)
        {
            int world = LayerMask.GetMask("Default");
            Vector3 eye = player.PlayerVisionTarget.VisionTransform.position;
            Vector3 ahead = Flat(player.PlayerVisionTarget.VisionTransform.forward, player.transform.forward);

            foreach (float distance in new[] { InFront, InFront / 2f })
            {
                spot = eye + ahead * distance;
                if (Physics.Linecast(eye, spot, world)) continue;
                if (!Physics.Raycast(spot, Vector3.down, out RaycastHit floor, 3f, world)) continue;
                if (NavMesh.SamplePosition(floor.point, out _, 1f, -1)) return true;
            }

            spot = default;
            return false;
        }

        private static Vector3 Flat(Vector3 direction, Vector3 fallback)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
            {
                direction = fallback;
                direction.y = 0f;
            }
            return direction.normalized;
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
