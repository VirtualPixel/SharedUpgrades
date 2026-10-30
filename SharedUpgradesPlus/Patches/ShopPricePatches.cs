using System.Collections.Generic;
using HarmonyLib;
using SharedUpgradesPlus.Services;

namespace SharedUpgradesPlus.Patches
{
    // Vanilla settles an item's price in ItemAttributes.Start and sends it to
    // everyone in the same method, with nothing in between, so there is no window
    // to rewrite it afterwards. Marking which item is being priced lets the
    // UpgradeValueGet patch below change the number before vanilla stores it.
    [HarmonyPatch(typeof(ItemAttributes), nameof(ItemAttributes.GetValue))]
    internal class ItemAttributesGetValuePatch
    {
        [HarmonyPrefix]
        public static void Prefix(ItemAttributes __instance) => PricingService.PricingItem = __instance;

        [HarmonyPostfix]
        public static void Postfix() => PricingService.PricingItem = null;
    }

    // UpgradeValueGet also runs for the shop's stocking filter and for the upgrade
    // stand's reroll weighting, and neither of those is a price anyone pays. Only
    // the call that comes from GetValue gets touched.
    [HarmonyPatch(typeof(ShopManager), nameof(ShopManager.UpgradeValueGet))]
    internal class ShopManagerUpgradeValueGetPatch
    {
        [HarmonyPostfix]
        public static void Postfix(ref float __result) => __result = PricingService.ScaleUpgradePrice(__result);
    }

    // A fresh shop means a fresh set of items, so the previous one's prices go. The game has two
    // overloads and the plain one just calls this one with null, so this catches both.
    [HarmonyPatch(typeof(ShopManager), nameof(ShopManager.ShopInitialize), new[] { typeof(List<PunManager.ItemSpawn>) })]
    internal class ShopManagerShopInitializePatch
    {
        [HarmonyPrefix]
        public static void Prefix() => PricingService.Reset();
    }
}
