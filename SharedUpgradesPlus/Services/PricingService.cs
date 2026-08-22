using Photon.Pun;
using SharedUpgradesPlus.Models;
using System.Collections.Generic;
using UnityEngine;

namespace SharedUpgradesPlus.Services
{
    // Optional shop pricing. Vanilla charges each player for their own upgrade;
    // sharing turns one purchase into a whole set, so the price can follow.
    // Everything here is a no-op unless the config asks for it.
    public static class PricingService
    {
        private sealed class PricedUpgrade(ItemAttributes attributes, string upgradeKey, int basePrice)
        {
            public ItemAttributes Attributes { get; } = attributes;
            public string UpgradeKey { get; } = upgradeKey;
            public int BasePrice { get; } = basePrice;
        }

        // The applier component on a vanilla upgrade item is the only thing that
        // says which stat it feeds; the Item asset itself carries no upgrade name.
        // Each one drives exactly one PunManager.Upgrade* call, which writes one
        // StatsManager dictionary. Modded upgrades come from REPOLib instead and
        // are resolved by item reference, so they never need a line here.
        private static readonly Dictionary<string, string> VanillaAppliers = new()
        {
            ["ItemUpgradePlayerHealth"] = "playerUpgradeHealth",
            ["ItemUpgradePlayerEnergy"] = "playerUpgradeStamina",
            ["ItemUpgradePlayerExtraJump"] = "playerUpgradeExtraJump",
            ["ItemUpgradePlayerTumbleLaunch"] = "playerUpgradeLaunch",
            ["ItemUpgradePlayerTumbleClimb"] = "playerUpgradeTumbleClimb",
            ["ItemUpgradePlayerTumbleWings"] = "playerUpgradeTumbleWings",
            ["ItemUpgradePlayerSprintSpeed"] = "playerUpgradeSpeed",
            ["ItemUpgradePlayerCrouchRest"] = "playerUpgradeCrouchRest",
            ["ItemUpgradePlayerGrabStrength"] = "playerUpgradeStrength",
            ["ItemUpgradePlayerGrabRange"] = "playerUpgradeRange",
            ["ItemUpgradePlayerGrabThrow"] = "playerUpgradeThrow",
            ["ItemUpgradeDeathHeadBattery"] = "playerUpgradeDeathHeadBattery",
            ["ItemUpgradeMapPlayerCount"] = "playerUpgradeMapPlayerCount"
        };

        private static readonly List<PricedUpgrade> _priced = [];

        // ItemAttributes.GetValue is the only caller of UpgradeValueGet that names a
        // price anyone pays; the other two are the shop's stocking filter and the
        // upgrade stand's reroll weighting. This says which call we are inside.
        internal static ItemAttributes? PricingItem;

        // A new shop is a new set of items, so the old ledger is dead.
        internal static void Reset()
        {
            _priced.Clear();
            PricingItem = null;
        }

        // Runs off ShopManager.UpgradeValueGet, which vanilla calls from
        // ItemAttributes.GetValue ten lines before it stores the value and sends it
        // out. Changing the number here means the vanilla GetValueRPC carries it,
        // so clients see the right price with nothing installed.
        internal static float ScaleUpgradePrice(float vanillaPrice)
        {
            if (!ConfigService.IsPriceScalingEnabled()) return vanillaPrice;
            if (PricingItem == null) return vanillaPrice;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return vanillaPrice;

            ItemAttributes attributes = PricingItem;
            if (!TryResolveUpgradeKey(attributes, out string upgradeKey))
            {
                SharedUpgradesPlus.LogInfo($"[Price] couldn't tell which upgrade '{attributes.item?.name}' is, leaving its price alone.");
                return vanillaPrice;
            }

            int basePrice = (int)vanillaPrice;
            _priced.Add(new PricedUpgrade(attributes, upgradeKey, basePrice));

            int scaled = PriceMath.Scale(basePrice, ConfigService.PricePerExtraCopyPercentage(), RecipientCount(upgradeKey));
            SharedUpgradesPlus.LogInfo($"[Price] {upgradeKey}: {basePrice}K -> {scaled}K");
            return scaled;
        }

        // The roster changed while the shop is open. Vanilla never re-prices, so
        // this re-sends the price on the item's own view the same way GetValue did.
        // ignoreActor drops a player who is on their way out of the room but whose
        // avatar PUN has not torn down yet.
        internal static void RepriceShopItems(int ignoreActor = 0)
        {
            if (!ConfigService.IsPriceScalingEnabled()) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.RunIsShop()) return;

            int percent = ConfigService.PricePerExtraCopyPercentage();

            for (int i = _priced.Count - 1; i >= 0; i--)
            {
                PricedUpgrade priced = _priced[i];
                ItemAttributes attributes = priced.Attributes;
                if (attributes == null)
                {
                    _priced.RemoveAt(i);
                    continue;
                }

                int value = PriceMath.Scale(priced.BasePrice, percent, RecipientCount(priced.UpgradeKey, ignoreActor));
                if (value == attributes.value) continue;

                SharedUpgradesPlus.LogAlways($"[Price] roster changed, {priced.UpgradeKey}: {attributes.value}K -> {value}K");
                attributes.value = value;

                if (GameManager.Multiplayer() && attributes.photonView != null && attributes.photonView.ViewID != 0)
                    attributes.photonView.RPC("GetValueRPC", RpcTarget.Others, value);
            }
        }

        // How many teammates one purchase would hand a copy to, under the config as
        // it stands. Everyone who could receive it counts, minus one for whoever
        // ends up buying it: the shop names a single price before anyone touches
        // the item, so it cannot know which of them that is.
        private static int RecipientCount(string upgradeKey, int ignoreActor = 0)
        {
            if (!ConfigService.IsSharedUpgradesEnabled() || StatsManager.instance == null) return 0;

            bool isVanilla = RegistryService.Instance.IsVanilla(upgradeKey);
            if (!isVanilla && !ConfigService.IsModdedUpgradesEnabled()) return 0;
            if (!ConfigService.IsUpgradeEnabled(upgradeKey)) return 0;
            if (!isVanilla && CompatibilityService.IsSharedByMoreUpgrades(upgradeKey)) return 0;

            int shareLimit = ConfigService.UpgradeShareLimit(upgradeKey);
            int chance = ConfigService.SharedUpgradesChancePercentage();
            StatsManager.instance.dictionaryOfDictionaries.TryGetValue(upgradeKey, out Dictionary<string, int> levels);

            int eligible = 0;
            foreach (PlayerAvatar player in SemiFunc.PlayerGetAll())
            {
                if (player == null || string.IsNullOrEmpty(player.steamID)) continue;
                if (ignoreActor != 0 && player.photonView != null && player.photonView.Owner?.ActorNumber == ignoreActor) continue;

                int level = levels != null ? levels.GetValueOrDefault(player.steamID, 0) : 0;
                if (PriceMath.WouldReceive(level, shareLimit, chance)) eligible++;
            }

            return Mathf.Max(0, eligible - 1);
        }

        private static bool TryResolveUpgradeKey(ItemAttributes attributes, out string upgradeKey)
        {
            upgradeKey = string.Empty;

            foreach (MonoBehaviour component in attributes.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null) continue;
                if (VanillaAppliers.TryGetValue(component.GetType().Name, out string vanillaKey))
                {
                    upgradeKey = vanillaKey;
                    return true;
                }
            }

            if (attributes.item == null) return false;
            if (RepoLibInterop.TryGetUpgradeKeyForItem(attributes.item, out upgradeKey)) return true;

            // Nothing registered claims the item. Fall back to the name match the
            // purchase detection uses, which is how modded upgrades were found
            // before REPOLib exposed them.
            foreach (Upgrade upgrade in RegistryService.Instance.ModdedUpgrades)
            {
                if (!UpgradeKeyMatch.ItemNameMatches(attributes.item.name, upgrade.CleanName)) continue;
                upgradeKey = upgrade.Name;
                return true;
            }

            return false;
        }
    }
}
