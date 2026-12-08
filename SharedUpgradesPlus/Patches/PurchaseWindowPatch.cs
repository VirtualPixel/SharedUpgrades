using HarmonyLib;
using SharedUpgradesPlus.Services;
using System;

namespace SharedUpgradesPlus.Patches
{
    // Marks the stretch where a bought upgrade is applied, so PlayerUpgradePatches
    // can tell a purchase from a mod setting levels itself.
    [HarmonyPatch(typeof(ItemUpgrade), "PlayerUpgrade")]
    internal class PurchaseWindowPatch
    {
        [HarmonyPrefix]
        public static void Prefix() => PurchaseGate.Enter();

        [HarmonyFinalizer]
        public static Exception? Finalizer(Exception? __exception)
        {
            PurchaseGate.Exit();
            UpgradeDropService.AfterUse();
            return __exception;
        }
    }
}
