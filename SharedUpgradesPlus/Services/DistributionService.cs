using Photon.Pun;
using SharedUpgradesPlus.Models;
using System;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    public static class DistributionService
    {
        // Counter rather than bool so SyncService and DistributeUpgrade can each
        // bracket their own work without one stomping the other's flag.
        private static int _distributingDepth;
        public static bool IsDistributing => _distributingDepth > 0;

        internal static void EnterDistributing() => _distributingDepth++;
        internal static void ExitDistributing() => _distributingDepth = Math.Max(0, _distributingDepth - 1);

        public static void DistributeUpgrade(UpgradeContext context, string upgradeKey, int difference)
        {
            SharedUpgradesPlus.LogVerbose($"[Distribute] {context.PlayerName} bought {upgradeKey} (+{difference})");

            int upgradeLimit = ConfigService.UpgradeShareLimit(upgradeKey);
            PhotonView photonView = PunManager.instance.GetComponent<PhotonView>();
            if (photonView == null)
            {
                SharedUpgradesPlus.Logger.LogWarning("[Distribute] PhotonView not found on PunManager, can't distribute.");
                return;
            }

            bool isVanilla = RegistryService.Instance.IsVanilla(upgradeKey);
            string? upgradeSuffix = isVanilla ? new Upgrade(upgradeKey).CleanName : null;
            int chance = ConfigService.SharedUpgradesChancePercentage();
            bool wholeTeam = ConfigService.IsWholeTeamChance();

            var plan = PurchasePlan.For(
                upgradeKey,
                ConfigService.ShareRules(),
                Teammates(context, upgradeKey),
                upgradeLimit,
                wholeTeam,
                ConfigService.RollSharedUpgradesChance,
                syncedFromHost: CompatibilityService.IsSyncedFromHost(upgradeKey) ? player => player.isLocal : null);

            if (plan.Block != ShareBlock.None)
            {
                SharedUpgradesPlus.LogInfo($"[Distribute] {upgradeKey}: {SkipReason(plan.Block)}, skipping.");
                return;
            }

            // The buyer keeps their own purchase even when the team roll fails, so
            // the heal still has to run before we bail.
            if (plan.TeamRollFailed)
            {
                SharedUpgradesPlus.LogAlways($"[Distribute] {upgradeKey}: team roll failed ({chance}%), nobody receives it.");
                HealBuyer(context, upgradeKey, difference);
                return;
            }

            SharedUpgradesPlus.LogVerbose($"[Distribute] {upgradeKey} (+{difference}): {plan.Teammates.Count} teammate(s), limit={upgradeLimit}, chance={chance}%, mode={(wholeTeam ? "whole team" : "each player")}");

            EnterDistributing();
            int sent = 0;
            int skipped = 0;

            try
            {
                foreach (var (player, playerLevel, outcome) in plan.Teammates)
                {
                    SharedUpgradesPlus.LogVerbose($"[Distribute]   {player.playerName}: level={playerLevel}, limit={upgradeLimit}");

                    if (outcome == ShareOutcome.AtLimit)
                    {
                        SharedUpgradesPlus.LogInfo($"[Distribute]   {player.playerName} hit share limit ({upgradeLimit}), skipping.");
                        skipped++;
                        continue;
                    }

                    if (outcome == ShareOutcome.RollFailed)
                    {
                        SharedUpgradesPlus.LogInfo($"[Distribute]   {player.playerName} roll failed ({chance}%), skipping.");
                        skipped++;
                        continue;
                    }

                    string steamID = player.steamID;
                    int newLevel = playerLevel + difference;
                    SharedUpgradesPlus.LogAlways($"[Distribute]   {player.playerName}: {playerLevel} -> {newLevel} (+{difference})");

                    if (isVanilla)
                    {
                        photonView.RPC("TesterUpgradeCommandRPC", RpcTarget.All, steamID, upgradeSuffix, difference);
                    }
                    else if (!RepoLibInterop.TrySetLevel(upgradeKey, steamID, newLevel))
                    {
                        // SetLevel writes the dict, runs the upgrade action on this client,
                        // and broadcasts to the rest of the room via REPOLib's NetworkedEvent.
                        // If REPOLib isn't loaded or the upgrade isn't registered, fall back
                        // to UpdateStatRPC so at least the level moves - the recipient won't
                        // get the action invoked but the team max stays in sync.
                        SharedUpgradesPlus.Logger.LogWarning($"[Distribute]   {upgradeKey}: SetLevel failed for {player.playerName}, falling back to UpdateStatRPC.");
                        photonView.RPC("UpdateStatRPC", RpcTarget.All, upgradeKey, steamID, newLevel);
                    }

                    sent++;
                }
            }
            finally
            {
                ExitDistributing();
            }

            SharedUpgradesPlus.LogVerbose($"[Distribute] done {upgradeKey}: sent={sent}, skipped={skipped}");

            // Only buyer should get the heal, not everyone getting distributed to
            HealBuyer(context, upgradeKey, difference);
        }

        // Everyone in the room but the buyer, with their level in this upgrade.
        private static IEnumerable<(PlayerAvatar Teammate, int Level)> Teammates(UpgradeContext context, string upgradeKey)
        {
            StatsManager.instance.dictionaryOfDictionaries.TryGetValue(upgradeKey, out var levels);

            foreach (PlayerAvatar player in SemiFunc.PlayerGetAll())
            {
                if (player == null || player.photonView == null) continue;
                if (player.photonView.ViewID == context.ViewID) continue;
                if (string.IsNullOrEmpty(player.steamID)) continue;

                yield return (player, levels != null ? levels.GetValueOrDefault(player.steamID, 0) : 0);
            }
        }

        internal static string SkipReason(ShareBlock block) => block switch
        {
            ShareBlock.ModdedOff => "modded and modded upgrades are off",
            ShareBlock.Disabled => "disabled in config",
            ShareBlock.TeamPooled => "its mod already adds up every player's level",
            ShareBlock.SharedByMoreUpgrades => "MoreUpgrades already team-shares it",
            ShareBlock.Spent => "it gets used up, catching up would refill it",
            _ => "not shared"
        };

        // Heal the buyer of a health upgrade to match their new max health
        private static void HealBuyer(UpgradeContext context, string upgradeKey, int difference)
        {
            if (upgradeKey != "playerUpgradeHealth" || !ConfigService.IsSharedUpgradeHealEnabled()) return;

            PlayerAvatar buyer = SemiFunc.PlayerAvatarGetFromSteamID(context.SteamID);
            if (buyer == null) return;

            int healDiff = buyer.playerHealth.maxHealth + (20 * difference) - buyer.playerHealth.health;
            SharedUpgradesPlus.LogVerbose($"[Distribute] healing {context.PlayerName}: max={buyer.playerHealth.maxHealth}, current={buyer.playerHealth.health}, healing={healDiff}");

            if (healDiff > 0)
                buyer.playerHealth.HealOther(healDiff, false);
        }
    }
}
