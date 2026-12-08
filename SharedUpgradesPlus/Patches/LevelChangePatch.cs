using HarmonyLib;
using SharedUpgradesPlus.Services;

namespace SharedUpgradesPlus.Patches
{
    [HarmonyPatch(typeof(RunManager), nameof(RunManager.ChangeLevel))]
    internal class LevelChangePatch
    {
        [HarmonyPrefix]
        public static void Prefix() => UpgradeDropService.UndoDrops();

        // The dropped ones went with the level.
        [HarmonyPostfix]
        public static void Postfix() => UpgradeDropService.OnLevelChange();
    }
}
