using HarmonyLib;
using SharedUpgradesPlus.Services;

namespace SharedUpgradesPlus.Patches
{
    [HarmonyPatch(typeof(PlayerAvatar), "Start")]
    internal class PlayerAvatarStartPatch
    {
        [HarmonyPrefix]
        public static void Prefix(PlayerAvatar __instance)
        {
            if (!SemiFunc.IsMultiplayer() || !SemiFunc.IsMasterClient()) return;

            var owner = __instance.photonView?.Owner;
            if (owner == null || string.IsNullOrEmpty(owner.NickName)) return;

            string? steamID = OwnerSteamID.ToForce(__instance.steamID, __instance.photonView!.IsMine, GameManager.instance.localTest, owner.UserId);
            if (steamID == null) return;

            SharedUpgradesPlus.LogVerbose($"[Spawn] {owner.NickName}'s Semibot spawned before its steamID came in, setting it from Photon.");
            __instance.AddToStatsManagerForced(owner.NickName, steamID);
        }
    }
}
