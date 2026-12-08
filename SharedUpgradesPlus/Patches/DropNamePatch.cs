using HarmonyLib;
using SharedUpgradesPlus.Services;

namespace SharedUpgradesPlus.Patches
{
    [HarmonyPatch(typeof(ItemAttributes), "RefreshLocalizations")]
    internal class DropNamePatch
    {
        [HarmonyPostfix]
        public static void Postfix(ItemAttributes __instance)
        {
            object[]? data = __instance.photonView != null ? __instance.photonView.InstantiationData : null;
            if (data is not { Length: 2 } || data[0] as string != UpgradeDropService.DropMarker) return;
            DropName.Apply(__instance, data[1] as string ?? "");
        }
    }
}
