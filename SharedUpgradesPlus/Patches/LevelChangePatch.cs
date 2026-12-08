using HarmonyLib;
using SharedUpgradesPlus.Services;

namespace SharedUpgradesPlus.Patches
{
    // View IDs get reused next level.
    [HarmonyPatch(typeof(RunManager), nameof(RunManager.ChangeLevel))]
    internal class LevelChangePatch
    {
        [HarmonyPostfix]
        public static void Postfix() => UpgradeDropService.OnLevelChange();
    }
}
