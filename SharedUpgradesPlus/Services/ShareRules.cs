using System;

namespace SharedUpgradesPlus.Services
{
    // Why an upgrade isn't handed out to the team at all. None means it is.
    public enum ShareBlock
    {
        None,
        ModdedOff,
        Disabled,
        TeamPooled,
        SharedByMoreUpgrades,
        Spent
    }

    // Which upgrades get shared at all, before rolls and limits.
    public sealed class ShareRules(
        Func<string, bool> isVanilla,
        bool moddedEnabled,
        Func<string, bool> isUpgradeEnabled,
        Func<string, bool> isTeamPooled,
        Func<string, bool> isSharedByMoreUpgrades,
        Func<string, bool>? isSpent = null)
    {
        // Catch-up only lifts a player to the team's level, so MoreUpgrades' own
        // sharing can't double it. Spent upgrades are skipped or they'd refill.
        public ShareBlock ForCatchUp(string upgradeKey)
        {
            ShareBlock block = Common(upgradeKey);
            if (block != ShareBlock.None) return block;
            if (!isVanilla(upgradeKey) && isSpent != null && isSpent(upgradeKey)) return ShareBlock.Spent;
            return ShareBlock.None;
        }

        // A purchase adds its levels on top of what each teammate has, so it also
        // has to stay off what MoreUpgrades already shares.
        public ShareBlock ForPurchase(string upgradeKey)
        {
            ShareBlock block = Common(upgradeKey);
            if (block != ShareBlock.None) return block;
            if (!isVanilla(upgradeKey) && isSharedByMoreUpgrades(upgradeKey)) return ShareBlock.SharedByMoreUpgrades;
            return ShareBlock.None;
        }

        private ShareBlock Common(string upgradeKey)
        {
            bool vanilla = isVanilla(upgradeKey);
            if (!vanilla && !moddedEnabled) return ShareBlock.ModdedOff;
            if (!isUpgradeEnabled(upgradeKey)) return ShareBlock.Disabled;
            if (!vanilla && isTeamPooled(upgradeKey)) return ShareBlock.TeamPooled;
            return ShareBlock.None;
        }
    }
}
