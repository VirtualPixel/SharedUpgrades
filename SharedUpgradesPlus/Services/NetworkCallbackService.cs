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
        private readonly LateJoinQueue _queue = new();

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

            QueueSaveCatchUp();
        }

        // A host running on a copied save (someone else's saves folder) loads its
        // upgrade levels keyed under the original owner's steamID, so the host's
        // own steamID is empty and the host's Semibot gets none of them. Clients
        // still receive the team max through late-join sync, but the host never
        // does because that path only ever targets other players. Queue everyone
        // in the room, host included, for a save-load catch-up. When the loaded
        // save already holds levels for a player the plan skips them.
        public void QueueSaveCatchUp()
        {
            if (!ConfigService.IsLateJoinSyncEnabled() || !ConfigService.IsSharedUpgradesEnabled()) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (!PhotonNetwork.InRoom) return;

            var actors = new List<int>();
            foreach (Player player in PhotonNetwork.PlayerList)
                actors.Add(player.ActorNumber);

            _queue.SaveLoaded(actors);
            SharedUpgradesPlus.LogAlways($"Save-load catch-up: {actors.Count} player(s) in room queued, anyone the save already knows is skipped. ({_queue.Count} pending)");
        }

        public override void OnPlayerEnteredRoom(Player newPlayer)
        {
            SharedUpgradesPlus.LogVerbose($"OnPlayerEnteredRoom: {newPlayer.NickName} (isMaster={SemiFunc.IsMasterClientOrSingleplayer()} lateJoin={ConfigService.IsLateJoinSyncEnabled()})");

            if (!ConfigService.IsLateJoinSyncEnabled() || !ConfigService.IsSharedUpgradesEnabled()) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;

            _queue.Joined(newPlayer.ActorNumber);
            SharedUpgradesPlus.LogAlways($"Deferred sync: {newPlayer.NickName} joined, queued. ({_queue.Count} pending)");
        }

        public override void OnPlayerLeftRoom(Player otherPlayer)
        {
            bool wasPending = _queue.IsPending(otherPlayer.ActorNumber);
            _queue.Left(otherPlayer.ActorNumber);
            SharedUpgradesPlus.LogVerbose($"OnPlayerLeftRoom: {otherPlayer.NickName} (was pending: {wasPending}, pending count: {_queue.Count})");

            // One fewer teammate to hand copies to. PUN may not have torn their
            // avatar down yet, so name the actor that is leaving.
            PricingService.RepriceShopItems(otherPlayer.ActorNumber);
        }

        // Actor numbers restart in the next room, so nothing pending may carry over.
        public override void OnLeftRoom()
        {
            SharedUpgradesPlus.LogVerbose($"OnLeftRoom: dropping {_queue.Count} pending sync(s).");
            _queue.Clear();
            SyncService.Memory.Clear();
        }

        // The old host's queue died with it, and it may have been part way through
        // catching someone up. Re-queue the room: anyone the stats already hold a
        // level for is skipped, so in the normal case this costs nothing.
        public override void OnMasterClientSwitched(Player newMasterClient)
        {
            SharedUpgradesPlus.LogVerbose($"OnMasterClientSwitched: {newMasterClient.NickName} (isMaster={PhotonNetwork.IsMasterClient})");
            QueueSaveCatchUp();
        }

        // Decide what a freshly spawned avatar gets. False when it isn't waiting
        // on a sync, or the loaded save already covers it. Consumes the queue
        // entry either way, so a second SetupDone in the same level can't start
        // a duplicate sync while the first is still running.
        public static bool TryPlanSync(PlayerAvatar avatar, out bool exact)
        {
            exact = false;
            if (Instance == null) return false;

            Player? owner = avatar.photonView.Owner;
            if (owner == null) return false;

            bool hasAnyLevel = SnapshotService.HasAnyLevel(avatar.steamID);
            return Instance._queue.TryPlan(owner.ActorNumber, hasAnyLevel, avatar.photonView.IsMine, out exact);
        }

        public IEnumerator LateSyncPlayer(PlayerAvatar avatar, string steamID, Dictionary<string, int> teamSnapshot, bool exact)
        {
            yield return SyncService.ApplyTeamSnapshot(avatar, steamID, teamSnapshot, exact);
        }

        private void Awake()
        {
            Instance = this;
            CatchUpExistingPlayers();
        }

        // Covers the service spawning after the host is already in a room, where
        // neither OnJoinedRoom nor OnPlayerEnteredRoom will fire for anyone present.
        private void CatchUpExistingPlayers()
        {
            if (!ConfigService.IsLateJoinSyncEnabled() || !ConfigService.IsSharedUpgradesEnabled()) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;

            foreach (var player in PhotonNetwork.PlayerListOthers)
            {
                _queue.Joined(player.ActorNumber);
                SharedUpgradesPlus.LogAlways($"Catch-up sync: {player.NickName} was already in room, queued. ({_queue.Count} pending)");
            }

            QueueSaveCatchUp();
        }
    }
}
