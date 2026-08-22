using SharedUpgradesPlus.Services;
using Xunit;

namespace SharedUpgradesPlus.Tests
{
    public class UpgradeKeyMatchTests
    {
        [Theory]
        [InlineData("Modded Item Upgrade Player Map Zoom", "MapZoom")]
        [InlineData("Item Upgrade Player Health", "Health")]
        [InlineData("ValuableDensity", "Valuable Density")]
        public void ItemNameMatchesTheUpgradeItNamed(string itemName, string upgradeName)
        {
            Assert.True(UpgradeKeyMatch.ItemNameMatches(itemName, upgradeName));
        }

        [Theory]
        [InlineData("Modded Item Upgrade Player Map Zoom Plus", "MapZoom")]
        [InlineData("Item Upgrade Player Health", "Stamina")]
        [InlineData("Item Upgrade Player Health", "")]
        public void ItemNameDoesNotMatchSomethingElse(string itemName, string upgradeName)
        {
            Assert.False(UpgradeKeyMatch.ItemNameMatches(itemName, upgradeName));
        }

        [Theory]
        [InlineData("Map Zoom", "playerUpgradeMapZoom")]
        [InlineData("Extra Life", "playerUpgradeExtraLife")]
        // MoreUpgrades tags the upgrades it imported from REPOLib, and the tag is
        // not part of the id the stat key is built from.
        [InlineData("Map Zoom (REPOLib)", "playerUpgradeMapZoom")]
        public void SectionMatchesItsOwnKey(string section, string upgradeKey)
        {
            Assert.True(UpgradeKeyMatch.SectionMatchesKey(section, upgradeKey));
        }

        // A third-party upgrade whose id happens to end with a MoreUpgrades section
        // name must not be mistaken for it, or we would leave it unshared.
        [Theory]
        [InlineData("Map Zoom", "playerUpgradeMapZoomPlus")]
        [InlineData("Map Zoom", "playerUpgradeExtraLife")]
        [InlineData("", "playerUpgradeMapZoom")]
        [InlineData("! REPOLib Configuration !", "playerUpgradeMapZoom")]
        public void SectionDoesNotMatchAnotherKey(string section, string upgradeKey)
        {
            Assert.False(UpgradeKeyMatch.SectionMatchesKey(section, upgradeKey));
        }
    }
}
