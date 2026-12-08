using System;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    public enum ShareOutcome
    {
        Receives,
        AtLimit,
        RollFailed
    }

    // Who gets a copy. Empty when blocked or the team roll failed.
    public sealed class PurchaseShare<T>(ShareBlock block, bool teamRollFailed, List<(T Teammate, int Level, ShareOutcome Outcome)> teammates)
    {
        public ShareBlock Block { get; } = block;
        public bool TeamRollFailed { get; } = teamRollFailed;
        public IReadOnlyList<(T Teammate, int Level, ShareOutcome Outcome)> Teammates { get; } = teammates;
    }

    // teammates = everyone but the buyer, with their level.
    public static class PurchasePlan
    {
        public static PurchaseShare<T> For<T>(
            string upgradeKey,
            ShareRules rules,
            IEnumerable<(T Teammate, int Level)> teammates,
            int shareLimit,
            bool wholeTeam,
            Func<bool> roll,
            Func<T, bool>? syncedFromHost = null)
        {
            var outcomes = new List<(T Teammate, int Level, ShareOutcome Outcome)>();

            ShareBlock block = rules.ForPurchase(upgradeKey);
            if (block != ShareBlock.None)
                return new PurchaseShare<T>(block, teamRollFailed: false, outcomes);

            // One roll for the whole share, not one per teammate.
            bool teamRollFailed = wholeTeam && !roll();
            if (teamRollFailed && syncedFromHost == null)
                return new PurchaseShare<T>(ShareBlock.None, teamRollFailed: true, outcomes);

            // MoreUpgrades' Sync Host Upgrades sets everyone to the host's level,
            // so the host always gets a client's purchase or it's wiped.
            foreach (var (teammate, level) in teammates)
            {
                ShareOutcome outcome;
                if (syncedFromHost != null && syncedFromHost(teammate))
                    outcome = ShareOutcome.Receives;
                else if (teamRollFailed)
                    outcome = ShareOutcome.RollFailed;
                else if (shareLimit > 0 && shareLimit <= level)
                    outcome = ShareOutcome.AtLimit;
                else if (!wholeTeam && !roll())
                    outcome = ShareOutcome.RollFailed;
                else
                    outcome = ShareOutcome.Receives;

                outcomes.Add((teammate, level, outcome));
            }

            return new PurchaseShare<T>(ShareBlock.None, teamRollFailed: false, outcomes);
        }
    }
}
