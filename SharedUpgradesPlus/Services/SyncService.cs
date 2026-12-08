using Photon.Pun;
using Photon.Realtime;
using SharedUpgradesPlus.Models;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SharedUpgradesPlus.Services
{
    public static class SyncService
    {
        // What each player has already been rolled for, so a rejoin only rolls the
        // levels the team gained while they were away.
        public static readonly SyncMemory Memory = new();

        private const float CatchUpDelaySeconds = 1.5f;

        // exact = no rolls, full team max. Only for the host on a copied save.
        public static IEnumerator ApplyTeamSnapshot(PlayerAvatar player, string steamID, bool exact = false)
        {
            if (StatsManager.instance == null || PunManager.instance == null) yield break;

            PhotonView photonView = PunManager.instance.GetComponent<PhotonView>();
            if (photonView == null)
            {
                SharedUpgradesPlus.Logger.LogWarning("[LateJoin] PhotonView not found on PunManager, skipping sync.");
                yield break;
            }

            PushLevelsTo(player, photonView);

            // The Semibot adds its stats on once, a few tenths in (PlayerController
            // and PhysGrabber LateStart). Send before that and it counts twice.
            yield return new WaitForSeconds(CatchUpDelaySeconds);
            if (player == null || StatsManager.instance == null) yield break;

            var teamSnapshot = SnapshotService.SnapshotTeamMaxLevels(excludeSteamID: steamID, exact: exact);
            string playerName = player.playerName;

            int chance = ConfigService.SharedUpgradesChancePercentage();
            SharedUpgradesPlus.LogAlways($"[LateJoin] syncing {playerName}: {teamSnapshot.Count} upgrade(s), chance={chance}%");

            int sent = 0;
            int skipped = 0;

            // Whole team mode keeps everyone in lockstep, so a joiner just catches
            // up to the team total, no per-level dice to reconstruct.
            bool rolls = chance < 100 && !ConfigService.IsWholeTeamChance();
            var levels = StatsManager.instance.dictionaryOfDictionaries;
            var unshared = UpgradeDropService.Unshared;

            var plan = CatchUpPlan.For(
                steamID,
                teamSnapshot,
                key => (levels.TryGetValue(key, out var upgradeDict) ? upgradeDict.GetValueOrDefault(steamID, 0) : 0) - UnsharedLevels.Of(unshared, steamID, key),
                ConfigService.UpgradeShareLimit,
                ConfigService.ShareRules(),
                Memory,
                exact,
                rolls,
                ConfigService.RollSharedUpgradesChance);

            // Late-join writes echo back into the modded upgrade detection patch
            // (PlayerUpgrade.ApplyUpgrade fires on the host when SetLevel runs).
            // Without this guard the joining player going from 0 -> teamMax would
            // be treated as a fresh purchase and re-distributed to everyone.
            DistributionService.EnterDistributing();
            try
            {
                foreach (CatchUpStep step in plan)
                {
                    string key = step.UpgradeKey;
                    SharedUpgradesPlus.LogVerbose($"[LateJoin]   {key}: counted={step.Level}, teamMax={step.TeamMax}, gained={step.Gained}");

                    if (step.Block != ShareBlock.None)
                    {
                        SharedUpgradesPlus.LogVerbose($"[LateJoin]   {key}: skipped ({DistributionService.SkipReason(step.Block)}).");
                        skipped++;
                        continue;
                    }
                    if (step.AtLimit)
                    {
                        SharedUpgradesPlus.LogInfo($"[LateJoin]   {key}: {playerName} hit share limit ({ConfigService.UpgradeShareLimit(key)}), skipping.");
                        skipped++;
                        continue;
                    }
                    if (step.Gained <= 0)
                    {
                        SharedUpgradesPlus.LogInfo($"[LateJoin]   {key}: nothing to hand over, skipping.");
                        skipped++;
                        continue;
                    }

                    int value = step.Level + step.Gained;
                    if (RegistryService.Instance.IsVanilla(key))
                    {
                        SharedUpgradesPlus.LogVerbose($"[LateJoin]   {key}: sending TesterUpgradeCommandRPC to {playerName}");
                        photonView.RPC("TesterUpgradeCommandRPC", RpcTarget.All, steamID, new Upgrade(key).CleanName, step.Gained);
                    }
                    else if (!RepoLibInterop.TrySetLevel(key, steamID, value))
                    {
                        SharedUpgradesPlus.Logger.LogWarning($"[LateJoin]   {key}: SetLevel failed for {playerName}, falling back to UpdateStatRPC.");
                        photonView.RPC("UpdateStatRPC", RpcTarget.All, key, steamID, value);
                    }

                    SharedUpgradesPlus.LogVerbose($"[LateJoin]   sent {key} (+{step.Gained}) to {playerName}.");
                    sent++;
                }
            }
            finally
            {
                DistributionService.ExitDistributing();
            }

            SharedUpgradesPlus.LogAlways($"[LateJoin] done {playerName}: sent={sent}, skipped={skipped}");
        }

        // A player who comes back mid-run has empty stats on their own client: the
        // game only sends everyone's stats when a level ends, and leaves out anyone
        // who isn't in the room then. Their avatar sets itself up from those stats
        // (max health is 100 plus 20 a level, read once), so it came up at defaults
        // until the next level, and the catch-up below only sends the difference to
        // the host's copy. Send the levels the host holds, to them alone, first.
        private static void PushLevelsTo(PlayerAvatar player, PhotonView photonView)
        {
            Player? owner = player.photonView != null ? player.photonView.Owner : null;
            if (owner == null || owner.IsLocal) return;

            var present = SnapshotService.PresentSteamIDs();
            if (present == null) return;

            var levels = UpgradeLevels.ForRoom(StatsManager.instance.dictionaryOfDictionaries, RegistryService.Instance.IsRegistered, present);
            if (levels.Count == 0) return;

            // Four stats a message, the way the game sends them.
            var chunk = new ExitGames.Client.Photon.Hashtable();
            int left = levels.Count;
            foreach (var stat in levels)
            {
                var entries = new ExitGames.Client.Photon.Hashtable();
                foreach (var entry in stat.Value) entries.Add(entry.Key, entry.Value);
                chunk.Add(stat.Key, entries);
                left--;

                if (chunk.Count == 4 || left == 0)
                {
                    photonView.RPC("ReceiveSyncData", owner, chunk, left == 0);
                    chunk = new ExitGames.Client.Photon.Hashtable();
                }
            }
            SharedUpgradesPlus.LogAlways($"[LateJoin] sent {levels.Count} upgrade stat(s) to {player.playerName}.");
        }
    }
}
