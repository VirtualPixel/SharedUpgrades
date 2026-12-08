using SharedUpgradesPlus.Services;
using System.Collections.Generic;
using Xunit;

namespace SharedUpgradesPlus.Tests
{
    // REPOLib upgrades are shared by the ApplyUpgrade hook, so the ItemUpgrade hook has to skip them.
    public class PurchaseScanTests
    {
        const string Health = "playerUpgradeHealth";
        const string MapZoom = "playerUpgradeMap Zoom";
        const string NotRepoLib = "playerUpgradeHomebrew";

        static readonly HashSet<string> Registered = [Health, MapZoom, NotRepoLib];
        static readonly HashSet<string> RepoLib = [MapZoom];

        static bool HookOn(string key) => RepoLib.Contains(key);
        static bool HookOff(string key) => false;

        static Dictionary<string, int> Before(int health = 0, int zoom = 0, int other = 0) =>
            new() { [Health] = health, [MapZoom] = zoom, [NotRepoLib] = other };

        [Fact]
        public void AHostBuyingARepoLibUpgradeIsLeftToTheRepoLibHook()
        {
            var changes = PurchaseScan.Changes(Before(zoom: 1), Before(), Registered.Contains, HookOn);

            Assert.Empty(changes);
        }

        [Fact]
        public void AClientBuyingARepoLibUpgradeIsNotGuessedFromTheItemName()
        {
            Assert.Null(PurchaseScan.ItemNameFallback(MapZoom, HookOn));
        }

        [Fact]
        public void AVanillaPurchaseIsStillShared()
        {
            var changes = PurchaseScan.Changes(Before(health: 3), Before(health: 2), Registered.Contains, HookOn);

            Assert.Equal([(Health, 1)], changes);
        }

        [Fact]
        public void AModdedUpgradeREPOLibDoesNotKnowIsStillShared()
        {
            var changes = PurchaseScan.Changes(Before(other: 1), Before(), Registered.Contains, HookOn);

            Assert.Equal([(NotRepoLib, 1)], changes);
            Assert.Equal(NotRepoLib, PurchaseScan.ItemNameFallback(NotRepoLib, HookOn));
        }

        [Fact]
        public void WithoutTheREPOLibHookThisPathSharesItAlone()
        {
            var changes = PurchaseScan.Changes(Before(zoom: 1), Before(), Registered.Contains, HookOff);

            Assert.Equal([(MapZoom, 1)], changes);
            Assert.Equal(MapZoom, PurchaseScan.ItemNameFallback(MapZoom, HookOff));
        }

        [Fact]
        public void AnUnregisteredKeyIsIgnored()
        {
            var now = new Dictionary<string, int> { ["playerUpgradeSomethingElse"] = 4 };

            Assert.Empty(PurchaseScan.Changes(now, Before(), Registered.Contains, HookOff));
        }
    }
}
