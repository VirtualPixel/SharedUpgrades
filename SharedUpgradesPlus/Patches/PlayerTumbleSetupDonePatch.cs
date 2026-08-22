using HarmonyLib;
using SharedUpgradesPlus.Services;

namespace SharedUpgradesPlus.Patches
{
    // Fires once a player's avatar is fully wired up, which is the earliest point
    // a late-join sync can address them.
    [HarmonyPatch(typeof(PlayerTumble), "SetupDone")]
    internal class PlayerTumbleSetupDonePatch
    {
        [HarmonyPostfix]
        public static void Postfix(PlayerTumble __instance)
        {
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (!ConfigService.IsLateJoinSyncEnabled() || !ConfigService.IsSharedUpgradesEnabled()) return;

            PlayerAvatar avatar = __instance.playerAvatar;
            if (string.IsNullOrEmpty(avatar.steamID)) return;
            if (!NetworkCallbackService.TryPlanSync(avatar, out bool exact)) return;

            SharedUpgradesPlus.LogAlways($"[LateJoin] {avatar.playerName} spawned, syncing (exact={exact}).");
            var teamSnapshot = SnapshotService.SnapshotTeamMaxLevels(excludeSteamID: avatar.steamID);

            NetworkCallbackService.Instance!.StartCoroutine(
                NetworkCallbackService.Instance.LateSyncPlayer(avatar, avatar.steamID, teamSnapshot, exact));
        }
    }
}
