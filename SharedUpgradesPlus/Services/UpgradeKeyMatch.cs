using SharedUpgradesPlus.Models;
using System;
using System.Text;

namespace SharedUpgradesPlus.Services
{
    // The same upgrade shows up under three different names: the StatsManager key
    // ("playerUpgradeMapZoom"), the shop item ("Modded Item Upgrade Player Map
    // Zoom") and, when MoreUpgrades is installed, a config section ("Map Zoom", or
    // "Map Zoom (REPOLib)" for one it imported from REPOLib). Comparing letters and
    // digits only lines the three up whatever the spacing is, and anchoring at the
    // end stops a "Map Zoom Plus" from answering for "Map Zoom".
    public static class UpgradeKeyMatch
    {
        private const string RepoLibSectionSuffix = " (REPOLib)";

        // Does a shop item name end in this upgrade's name?
        public static bool ItemNameMatches(string itemName, string upgradeName)
        {
            return EndsWith(Normalize(itemName), Normalize(upgradeName));
        }

        // Does a MoreUpgrades config section name this upgrade key? MoreUpgrades
        // names its sections after the REPOLib upgrade id, which is the key minus
        // the prefix, and tags the ones it imported from REPOLib.
        public static bool SectionMatchesKey(string section, string upgradeKey)
        {
            if (section == null) return false;
            if (section.EndsWith(RepoLibSectionSuffix, StringComparison.Ordinal))
                section = section[..^RepoLibSectionSuffix.Length];

            return IdMatchesKey(section, upgradeKey);
        }

        // Is this the stat key REPOLib builds for an upgrade id? Spacing and case
        // don't count, so "Valuable Density" and "ValuableDensity" both answer.
        public static bool IdMatchesKey(string upgradeId, string upgradeKey)
        {
            return EndsWith(Normalize(upgradeKey), Normalize(Upgrade.KeyPrefix) + Normalize(upgradeId));
        }

        private static bool EndsWith(string haystack, string needle)
        {
            return needle.Length > 0 && haystack.EndsWith(needle, StringComparison.Ordinal);
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            var sb = new StringBuilder(value.Length);
            foreach (char c in value)
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }
    }
}
