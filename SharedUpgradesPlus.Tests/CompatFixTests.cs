using SharedUpgradesPlus.Services;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SharedUpgradesPlus.Tests
{
    public class CompatFixTests
    {
        const string MoreUpgrades = "bulletbot.moreupgrades";
        const string Slr = "SolarAaron.SLRUpgradePack";
        const string SlrExtraLife = "playerUpgradeExtraLife";
        const string ExtraLife = "playerUpgradeExtra Life";
        const string MapZoom = "playerUpgradeMap Zoom";
        const string Health = "playerUpgradeHealth";

        static ShareRules Rules(ISet<string> loaded) => new(
            isVanilla: key => key == Health,
            moddedEnabled: true,
            isUpgradeEnabled: _ => true,
            isTeamPooled: _ => false,
            isSharedByMoreUpgrades: _ => false,
            isSpent: key => SpentUpgrades.IsSpent(key, loaded.Contains));

        [Fact]
        public void ARejoinerWhoSpentTheirExtraLifeDoesNotGetItBack()
        {
            var teamMax = new Dictionary<string, int> { [ExtraLife] = 1, [MapZoom] = 2 };
            var levels = new Dictionary<string, int> { [ExtraLife] = 0, [MapZoom] = 2 };

            var plan = CatchUpPlan.For("rejoiner", teamMax, k => levels[k], _ => 0,
                Rules(new HashSet<string> { MoreUpgrades }), new SyncMemory(),
                exact: false, rolls: false, roll: () => true);

            var life = plan.Single(s => s.UpgradeKey == ExtraLife);
            Assert.Equal(ShareBlock.Spent, life.Block);
            Assert.Equal(0, life.Gained);
        }

        [Fact]
        public void BuyingAnExtraLifeIsStillShared()
        {
            Assert.Equal(ShareBlock.None, Rules(new HashSet<string> { MoreUpgrades }).ForPurchase(ExtraLife));
        }

        [Fact]
        public void SlrsExtraLifeIsNotRefilledEither()
        {
            Assert.Equal(ShareBlock.Spent, Rules(new HashSet<string> { Slr }).ForCatchUp(SlrExtraLife));
        }

        [Fact]
        public void AnExtraLifeWithNoPackLoadedIsCaughtUpLikeAnyUpgrade()
        {
            Assert.Equal(ShareBlock.None, Rules(new HashSet<string>()).ForCatchUp(ExtraLife));
        }

        [Fact]
        public void SharingStopsAtTheModsOwnMaximum()
        {
            Assert.Equal(3, ModMaxLevel.Combine(configured: 0, modMax: 3));
        }

        [Fact]
        public void TheLowerOfTheSliderAndTheModsMaximumWins()
        {
            Assert.Equal(2, ModMaxLevel.Combine(configured: 2, modMax: 3));
            Assert.Equal(3, ModMaxLevel.Combine(configured: 5, modMax: 3));
        }

        [Fact]
        public void NoMaximumAnywhereMeansNoLimit()
        {
            Assert.Equal(0, ModMaxLevel.Combine(configured: 0, modMax: 0));
            Assert.Equal(4, ModMaxLevel.Combine(configured: 4, modMax: 0));
        }

        [Fact]
        public void SlrsMaximumLevelSectionLinesUpWithItsKey()
        {
            Assert.True(ModMaxLevel.SlrSectionNames("Inventory Slot Upgrade", "Maximum Level", "playerUpgradeInventorySlot"));
            Assert.False(ModMaxLevel.SlrSectionNames("Inventory Slot Upgrade", "Starting Amount", "playerUpgradeInventorySlot"));
            Assert.False(ModMaxLevel.SlrSectionNames("Inventory Slot Upgrade", "Maximum Level", "playerUpgradeInventorySlotPlus"));
        }

        [Fact]
        public void SyncHostAloneIsSharedHere()
        {
            Assert.False(CompatibilityService.SharesItself("Sync Host Upgrades"));
        }

        [Fact]
        public void AllowTeamUpgradesIsStillLeftToMoreUpgrades()
        {
            Assert.True(CompatibilityService.SharesItself("Allow Team Upgrades"));
        }

        [Fact]
        public void TheHostSyncSettingAClientsLevelIsNotAPurchase()
        {
            Assert.False(PurchaseGate.Counts(setOnHost: true, inPurchase: false));
        }

        [Fact]
        public void APurchaseWindowClosesEvenWithAnExtraExit()
        {
            PurchaseGate.Enter();
            PurchaseGate.Enter();
            PurchaseGate.Exit();
            Assert.True(PurchaseGate.InPurchase);
            PurchaseGate.Exit();
            PurchaseGate.Exit();
            Assert.False(PurchaseGate.InPurchase);
            PurchaseGate.Enter();
            Assert.True(PurchaseGate.InPurchase);
            PurchaseGate.Exit();
        }

        [Fact]
        public void ALevelSetHereIsToldApartFromOneThatCameOverTheEvent()
        {
            Assert.Equal((2, true), PurchaseGate.Before(2, () => 9));
            Assert.Equal((9, false), PurchaseGate.Before(null, () => 9));
        }

        static readonly (string, int)[] HostAndTwo = [("host", 3), ("b", 1), ("c", 1)];

        [Fact]
        public void TheHostGetsAClientsSyncedPurchaseWhenItsRollFails()
        {
            var plan = PurchasePlan.For(MapZoom, Rules(new HashSet<string> { MoreUpgrades }), HostAndTwo,
                shareLimit: 0, wholeTeam: false, roll: () => false, syncedFromHost: p => p == "host");

            Assert.Equal(ShareOutcome.Receives, plan.Teammates.Single(t => t.Teammate == "host").Outcome);
            Assert.All(plan.Teammates.Where(t => t.Teammate != "host"), t => Assert.Equal(ShareOutcome.RollFailed, t.Outcome));
        }

        [Fact]
        public void TheHostGetsItWhenTheWholeTeamRollFailsOrItsAtTheLimit()
        {
            var team = PurchasePlan.For(MapZoom, Rules(new HashSet<string> { MoreUpgrades }), HostAndTwo,
                shareLimit: 0, wholeTeam: true, roll: () => false, syncedFromHost: p => p == "host");
            Assert.False(team.TeamRollFailed);
            Assert.Equal(["host"], team.Teammates.Where(t => t.Outcome == ShareOutcome.Receives).Select(t => t.Teammate));

            var limit = PurchasePlan.For(MapZoom, Rules(new HashSet<string> { MoreUpgrades }), HostAndTwo,
                shareLimit: 3, wholeTeam: false, roll: () => true, syncedFromHost: p => p == "host");
            Assert.Equal(ShareOutcome.Receives, limit.Teammates.Single(t => t.Teammate == "host").Outcome);
        }

        [Fact]
        public void WithoutTheSyncAFailedTeamRollStillStopsEveryone()
        {
            var plan = PurchasePlan.For(MapZoom, Rules(new HashSet<string> { MoreUpgrades }), HostAndTwo,
                shareLimit: 0, wholeTeam: true, roll: () => false);
            Assert.True(plan.TeamRollFailed);
            Assert.Empty(plan.Teammates);
        }

        [Fact]
        public void TheHostBuyingAndAClientBuyingStillCount()
        {
            Assert.True(PurchaseGate.Counts(setOnHost: true, inPurchase: true));
            Assert.True(PurchaseGate.Counts(setOnHost: false, inPurchase: false));
        }
    }
}
