using System;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    // Upgrades that lose a level when used. Catch-up would refill them, so only
    // a purchase shares these.
    //   MoreUpgrades 1.7.3: Extra Life
    //   SLRUpgradePack 0.6.1: Extra Life
    public static class SpentUpgrades
    {
        private static readonly Dictionary<string, string[]> UpgradeIdsByPlugin = new()
        {
            ["bulletbot.moreupgrades"] = ["Extra Life"],
            ["SolarAaron.SLRUpgradePack"] = ["ExtraLife"]
        };

        public static bool IsSpent(string upgradeKey, Func<string, bool> isPluginLoaded)
        {
            foreach (var plugin in UpgradeIdsByPlugin)
            {
                foreach (string upgradeId in plugin.Value)
                {
                    if (UpgradeKeyMatch.IdMatchesKey(upgradeId, upgradeKey) && isPluginLoaded(plugin.Key))
                        return true;
                }
            }
            return false;
        }
    }
}
