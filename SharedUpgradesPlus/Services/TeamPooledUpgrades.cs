using System;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    // Upgrades whose mod sums every player's level into one team effect.
    // Sharing these multiplies them by the player count.
    //   SLRUpgradePack 0.6.1: Valuable Density, Object Value, Object Durability
    //   NikkiUpgrades 1.1.0: Investor
    // Matched on plugin GUID too so a same-named upgrade from another mod isn't caught.
    public static class TeamPooledUpgrades
    {
        private static readonly Dictionary<string, string[]> UpgradeIdsByPlugin = new()
        {
            ["SolarAaron.SLRUpgradePack"] = ["ValuableDensity", "ObjectValue", "ObjectDurability"],
            ["NikkiUpgrades"] = ["Investor"]
        };

        public static bool IsPooled(string upgradeKey, Func<string, bool> isPluginLoaded)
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
