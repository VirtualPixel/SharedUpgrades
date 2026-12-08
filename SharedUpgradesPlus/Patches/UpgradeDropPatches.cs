using HarmonyLib;
using SharedUpgradesPlus.Services;

namespace SharedUpgradesPlus.Patches
{
    // The host hears about a hit two ways: its own Semibot runs Hurt locally,
    // everyone else's health comes in over UpdateHealthRPC.
    [HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.Hurt))]
    internal class HostHurtPatch
    {
        [HarmonyPrefix]
        public static void Prefix(PlayerHealth __instance, out int __state) => __state = __instance.health;

        [HarmonyPostfix]
        public static void Postfix(PlayerHealth __instance, int __state)
        {
            if (__instance.health < __state && __instance.health > 0)
                UpgradeDropService.OnHurt(__instance.playerAvatar);
        }
    }

    // The first update each level only sets health (healthSet is false until
    // then), so it isn't a hit. Reading health after the call also skips any
    // update the game turned down.
    [HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.UpdateHealthRPC))]
    internal class RemoteHurtPatch
    {
        [HarmonyPrefix]
        public static void Prefix(PlayerHealth __instance, out int __state) => __state = __instance.healthSet ? __instance.health : 0;

        [HarmonyPostfix]
        public static void Postfix(PlayerHealth __instance, bool effect, int __state)
        {
            if (effect && __instance.health < __state && __instance.health > 0)
                UpgradeDropService.OnHurt(__instance.playerAvatar);
        }
    }
}
