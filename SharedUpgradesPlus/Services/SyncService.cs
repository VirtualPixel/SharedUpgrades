using Photon.Pun;
using Photon.Realtime;
using SharedUpgradesPlus.Models;
using System;
using System.Collections;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    public static class SyncService
    {
        // What each player has already been rolled for, so a rejoin only rolls the
        // levels the team gained while they were away.
        public static readonly SyncMemory Memory = new();

        // exact=true skips the per-level chance roll and applies the full team max.
        // Used for the host's own catch-up on a copied save: the host is the save's
        // reference loadout, not a teammate catching up, so it should mirror the save
        // exactly the way a real owner-host would, not get a randomised fraction.
        public static IEnumerator ApplyTeamSnapshot(PlayerAvatar player, string steamID, Dictionary<string, int> teamSnapshot, bool exact = false)
        {
            if (StatsManager.instance == null || PunManager.instance == null) yield break;

            PhotonView photonView = PunManager.instance.GetComponent<PhotonView>();
            if (photonView == null)
            {
                SharedUpgradesPlus.Logger.LogWarning("[LateJoin] PhotonView not found on PunManager, skipping sync.");
                yield break;
            }

            PushLevelsTo(player, photonView);

            string playerName = player.playerName;

            int chance = ConfigService.SharedUpgradesChancePercentage();
            SharedUpgradesPlus.LogAlways($"[LateJoin] syncing {playerName}: {teamSnapshot.Count} upgrade(s), chance={chance}%");

            int sent = 0;
            int skipped = 0;

            // Late-join writes echo back into the modded upgrade detection patch
            // (PlayerUpgrade.ApplyUpgrade fires on the host when SetLevel runs).
            // Without this guard the joining player going from 0 -> teamMax would
            // be treated as a fresh purchase and re-distributed to everyone.
            DistributionService.EnterDistributing();
            try
            {
                foreach (var kvp in teamSnapshot)
                {
                    int upgradeLimit = ConfigService.UpgradeShareLimit(kvp.Key);
                    bool isVanilla = RegistryService.Instance.IsVanilla(kvp.Key);

                    SharedUpgradesPlus.LogVerbose($"[LateJoin]   {kvp.Key}: teamMax={kvp.Value}, isVanilla={isVanilla}, limit={upgradeLimit}");

                    // If modded upgrade and modded upgrades are disabled, skip it
                    if (!isVanilla && !ConfigService.IsModdedUpgradesEnabled())
                    {
                        SharedUpgradesPlus.LogVerbose($"[LateJoin]   {kvp.Key}: skipped (modded upgrades disabled).");
                        skipped++;
                        continue;
                    }
                    if (!ConfigService.IsUpgradeEnabled(kvp.Key))
                    {
                        SharedUpgradesPlus.LogVerbose($"[LateJoin]   {kvp.Key}: skipped (disabled in config).");
                        skipped++;
                        continue;
                    }

                    int playerLevel = StatsManager.instance.dictionaryOfDictionaries
                        .TryGetValue(kvp.Key, out var upgradeDict)
                        ? upgradeDict.GetValueOrDefault(steamID, 0)
                        : 0;

                    if (upgradeLimit > 0 && upgradeLimit <= playerLevel)
                    {
                        SharedUpgradesPlus.LogInfo($"[LateJoin]   {kvp.Key}: {playerName} hit share limit ({upgradeLimit}), skipping.");
                        skipped++;
                        continue;
                    }

                    int value = kvp.Value;
                    int difference = value - playerLevel;

                    // Cap difference based on share limit
                    if (upgradeLimit > 0)
                        difference = Math.Min(difference, upgradeLimit - playerLevel);

                    SharedUpgradesPlus.LogVerbose($"[LateJoin]   {kvp.Key}: level={playerLevel}, teamMax={kvp.Value}, diff={difference} (pre-roll)");

                    int alreadyRolled = Math.Max(0, Memory.Rolled(steamID, kvp.Key) - playerLevel);
                    if (!exact)
                        difference = SimulateRealisticLevelling(difference, alreadyRolled);
                    Memory.Record(steamID, kvp.Key, kvp.Value);
                    value = playerLevel + difference;

                    if (difference <= 0)
                    {
                        SharedUpgradesPlus.LogInfo($"[LateJoin]   {kvp.Key}: rolled 0 after chance simulation, skipping.");
                        skipped++;
                        continue;
                    }

                    if (isVanilla)
                    {
                        SharedUpgradesPlus.LogVerbose($"[LateJoin]   {kvp.Key}: sending TesterUpgradeCommandRPC to {playerName}");
                        photonView.RPC("TesterUpgradeCommandRPC", RpcTarget.All, steamID, new Upgrade(kvp.Key).CleanName, difference);
                    }
                    else if (!RepoLibInterop.TrySetLevel(kvp.Key, steamID, value))
                    {
                        SharedUpgradesPlus.Logger.LogWarning($"[LateJoin]   {kvp.Key}: SetLevel failed for {playerName}, falling back to UpdateStatRPC.");
                        photonView.RPC("UpdateStatRPC", RpcTarget.All, kvp.Key, steamID, value);
                    }

                    SharedUpgradesPlus.LogVerbose($"[LateJoin]   sent {kvp.Key} (+{difference}) to {playerName}.");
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

        private static int SimulateRealisticLevelling(int value, int alreadyRolled)
        {
            int chance = ConfigService.SharedUpgradesChancePercentage();

            // Whole team mode keeps everyone in lockstep, so a joiner just catches
            // up to the team total - no per-level dice to reconstruct.
            bool rolls = chance < 100 && !ConfigService.IsWholeTeamChance();
            int result = LateJoinRoll.Levels(value, alreadyRolled, rolls, ConfigService.RollSharedUpgradesChance);

            if (rolls)
                SharedUpgradesPlus.LogVerbose($"[LateJoin] roll simulation: gap={value}, already rolled={alreadyRolled}, chance={chance}%, result={result}");
            return result;
        }
    }
}
