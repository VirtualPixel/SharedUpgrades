using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    public class NetworkCallbackService : MonoBehaviourPunCallbacks
    {
        public static NetworkCallbackService? Instance { get; private set; }
        private readonly HashSet<Player> _pendingSync = [];

        public override void OnJoinedRoom()
        {
            SharedUpgradesPlus.LogVerbose($"OnJoinedRoom (isMaster={PhotonNetwork.IsMasterClient})");
            try
            {
                if (!PhotonNetwork.IsMasterClient) return;
                var props = new ExitGames.Client.Photon.Hashtable { { WatermarkService.RoomKey, BuildInfo.Version } };
                PhotonNetwork.CurrentRoom.SetCustomProperties(props);
                SharedUpgradesPlus.LogVerbose($"Set room property: {WatermarkService.RoomKey}={BuildInfo.Version}");
            }
            catch (Exception e)
            {
                SharedUpgradesPlus.Logger.LogWarning($"Couldn't set room properties: {e.Message}");
            }

            QueueHostSelfSync();
        }

        // A host running on a copied save (someone else's saves folder) loads its
        // upgrade levels keyed under the original owner's steamID, so the host's
        // own steamID is empty and the host's Semibot gets none of them. Clients
        // still receive the team max through late-join sync, but the host never
        // does because that path only ever targets other players. Queue the host's
        // own avatar for the same catch-up so its steamID is brought up to the
        // loaded team max. When the host is the original owner this is a no-op:
        // their steamID already holds the team max, so the computed diff is 0.
        private void QueueHostSelfSync()
        {
            if (!ConfigService.IsLateJoinSyncEnabled() || !ConfigService.IsSharedUpgradesEnabled()) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (!PhotonNetwork.InRoom) return;

            // HashSet.Add is idempotent, so being reached from both OnJoinedRoom and
            // CatchUpExistingPlayers (depending on when the service spawned) is fine.
            _pendingSync.Add(PhotonNetwork.LocalPlayer);
            SharedUpgradesPlus.LogAlways($"Host self-sync: queued {PhotonNetwork.LocalPlayer.NickName} to catch up to the loaded save's team max.");
        }

        public override void OnPlayerEnteredRoom(Player newPlayer)
        {
            SharedUpgradesPlus.LogVerbose($"OnPlayerEnteredRoom: {newPlayer.NickName} (isMaster={SemiFunc.IsMasterClientOrSingleplayer()} lateJoin={ConfigService.IsLateJoinSyncEnabled()})");

            if (!ConfigService.IsLateJoinSyncEnabled() || !ConfigService.IsSharedUpgradesEnabled()) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;

            _pendingSync.Add(newPlayer);
            SharedUpgradesPlus.LogAlways($"Deferred sync: {newPlayer.NickName} joined, queued. ({_pendingSync.Count} pending)");
        }

        public override void OnPlayerLeftRoom(Player otherPlayer)
        {
            bool removed = _pendingSync.Remove(otherPlayer);
            SharedUpgradesPlus.LogVerbose($"OnPlayerLeftRoom: {otherPlayer.NickName} (was pending: {removed}, pending count: {_pendingSync.Count})");
        }

        public static bool IsPlayerPendingSync(Player player)
        {
            return Instance != null && Instance._pendingSync.Contains(player);
        }

        public IEnumerator LateSyncPlayer(PlayerAvatar avatar, string steamID, Dictionary<string, int> teamSnapshot, bool exact = false)
        {
            yield return SyncService.ApplyTeamSnapshot(avatar, steamID, teamSnapshot, exact);
            _pendingSync.Remove(avatar.photonView.Owner);
        }

        private void Awake()
        {
            Instance = this;
            CatchUpExistingPlayers();
        }

        private void CatchUpExistingPlayers()
        {
            if (!ConfigService.IsLateJoinSyncEnabled() || !ConfigService.IsSharedUpgradesEnabled()) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;

            foreach (var player in PhotonNetwork.PlayerListOthers)
            {
                _pendingSync.Add(player);
                SharedUpgradesPlus.LogAlways($"Catch-up sync: {player.NickName} was already in room, queued. ({_pendingSync.Count} pending)");
            }

            // If the service spawned after the host had already joined the room,
            // OnJoinedRoom won't fire for us. Queue the host here too. The InRoom
            // gate in QueueHostSelfSync skips this when the service spawns at boot
            // before any room exists; OnJoinedRoom covers that path instead.
            QueueHostSelfSync();
        }
    }
}
