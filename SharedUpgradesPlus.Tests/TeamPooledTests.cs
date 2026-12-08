using SharedUpgradesPlus.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SharedUpgradesPlus.Tests
{
    // SLRUpgradePack's Valuable Density, Object Value and Object Durability and
    // Nikki's Investor add up every player's level into one team effect. Sharing
    // them hands out a copy per player, so none of the paths may hand them out.
    public class TeamPooledTests
    {
        const string Slr = "SolarAaron.SLRUpgradePack";
        const string Nikki = "NikkiUpgrades";
        const string MoreUpgrades = "bulletbot.moreupgrades";

        const string Density = "playerUpgradeValuableDensity";
        const string ObjectValue = "playerUpgradeObjectValue";
        const string ObjectDurability = "playerUpgradeObjectDurability";
        const string Investor = "playerUpgradeInvestor";
        const string ItemValue = "playerUpgradeItem Value";
        const string ItemResist = "playerUpgradeItem Resist";
        const string Health = "playerUpgradeHealth";

        static readonly HashSet<string> AllPacks = [Slr, Nikki, MoreUpgrades];
        static readonly HashSet<string> Vanilla = [Health];

        // Built the way ConfigService.ShareRules() builds it, with
        // CompatibilityService.IsTeamPooled's setting check folded in.
        static ShareRules Rules(ISet<string>? loaded = null, bool avoid = true, Func<string, bool>? enabled = null)
        {
            loaded ??= AllPacks;
            return new ShareRules(
                isVanilla: Vanilla.Contains,
                moddedEnabled: true,
                isUpgradeEnabled: enabled ?? (_ => true),
                isTeamPooled: key => avoid && TeamPooledUpgrades.IsPooled(key, loaded.Contains),
                isSharedByMoreUpgrades: _ => false);
        }

        sealed class Dice(bool result)
        {
            public int Rolls;
            public bool Roll() { Rolls++; return result; }
        }

        static readonly (string Teammate, int Level)[] ThreeTeammates = [("b", 0), ("c", 0), ("d", 0)];

        static string[] Receivers<T>(PurchaseShare<T> plan) =>
            plan.Teammates.Where(t => t.Outcome == ShareOutcome.Receives).Select(t => t.Teammate!.ToString()!).ToArray();

        [Theory]
        [InlineData(Density)]
        [InlineData(ObjectValue)]
        [InlineData(ObjectDurability)]
        [InlineData(Investor)]
        public void ThePooledUpgradesAreFoundWhenTheirPackIsLoaded(string key)
        {
            Assert.True(TeamPooledUpgrades.IsPooled(key, AllPacks.Contains));
        }

        [Theory]
        [InlineData(Density)]
        [InlineData(Investor)]
        public void WithoutThePackTheSameKeyIsJustAnotherUpgrade(string key)
        {
            Assert.False(TeamPooledUpgrades.IsPooled(key, new HashSet<string> { MoreUpgrades }.Contains));
        }

        [Fact]
        public void AnInvestorFromSomeOtherModIsNotPooled()
        {
            Assert.False(TeamPooledUpgrades.IsPooled(Investor, new HashSet<string> { Slr, "someone.else" }.Contains));
        }

        // Item Value reads one player's level and Item Resist reads whoever holds
        // the item, so sharing doesn't multiply either of them.
        [Theory]
        [InlineData(ItemValue)]
        [InlineData(ItemResist)]
        [InlineData(Health)]
        public void PerPlayerUpgradesAreNotPooled(string key)
        {
            Assert.False(TeamPooledUpgrades.IsPooled(key, AllPacks.Contains));
        }

        // A renamed upgrade isn't on the list, so it gets shared.
        [Fact]
        public void ARenamedUpgradeIsJustAnotherUpgrade()
        {
            Assert.False(TeamPooledUpgrades.IsPooled("playerUpgradeValuableDensityV2", AllPacks.Contains));
            Assert.True(TeamPooledUpgrades.IsPooled("playerUpgradeValuable Density", AllPacks.Contains));
        }

        [Fact]
        public void TurningTheSettingOffSharesThem()
        {
            Assert.Equal(ShareBlock.None, Rules(avoid: false).ForPurchase(Density));
            Assert.Equal(ShareBlock.None, Rules(avoid: false).ForCatchUp(Investor));
        }

        [Fact]
        public void ThePerUpgradeToggleStillWinsWhenItIsOff()
        {
            var rules = Rules(enabled: key => key != Density);

            Assert.Equal(ShareBlock.Disabled, rules.ForPurchase(Density));
            Assert.Equal(ShareBlock.TeamPooled, rules.ForPurchase(Investor));
        }

        [Fact]
        public void APurchaseOfAPooledUpgradeGoesToNobody()
        {
            var dice = new Dice(true);
            var plan = PurchasePlan.For(Density, Rules(), ThreeTeammates, shareLimit: 0, wholeTeam: false, dice.Roll);

            Assert.Equal(ShareBlock.TeamPooled, plan.Block);
            Assert.Empty(plan.Teammates);
            Assert.Equal(0, dice.Rolls);
        }

        [Fact]
        public void APurchaseOfAPerPlayerUpgradeStillGoesToEveryone()
        {
            var plan = PurchasePlan.For(Health, Rules(), ThreeTeammates, shareLimit: 0, wholeTeam: false, new Dice(true).Roll);

            Assert.Equal(new[] { "b", "c", "d" }, Receivers(plan));
        }

        [Fact]
        public void APooledUpgradeFromAMissingPackIsShared()
        {
            var plan = PurchasePlan.For(Density, Rules(loaded: new HashSet<string>()), ThreeTeammates, shareLimit: 0, wholeTeam: false, new Dice(true).Roll);

            Assert.Equal(new[] { "b", "c", "d" }, Receivers(plan));
        }

        [Fact]
        public void WholeTeamModeNeverRollsForAPooledUpgrade()
        {
            var dice = new Dice(true);
            var plan = PurchasePlan.For(Investor, Rules(), ThreeTeammates, shareLimit: 0, wholeTeam: true, dice.Roll);

            Assert.Equal(ShareBlock.TeamPooled, plan.Block);
            Assert.False(plan.TeamRollFailed);
            Assert.Empty(plan.Teammates);
            Assert.Equal(0, dice.Rolls);
        }

        [Fact]
        public void AShareLimitDoesNotLetAPooledUpgradeThrough()
        {
            var plan = PurchasePlan.For(ObjectValue, Rules(), ThreeTeammates, shareLimit: 5, wholeTeam: false, new Dice(true).Roll);

            Assert.Empty(Receivers(plan));
        }

        static readonly Dictionary<string, int> TeamMax = new()
        {
            [Health] = 3,
            [Density] = 2,
            [Investor] = 1,
            [ObjectDurability] = 4
        };

        static Dictionary<string, int> Gained(List<CatchUpStep> plan) =>
            plan.Where(s => s.Block == ShareBlock.None && !s.AtLimit && s.Gained > 0)
                .ToDictionary(s => s.UpgradeKey, s => s.Gained);

        static List<CatchUpStep> CatchUp(SyncMemory memory, bool exact, bool rolls, Func<bool> roll, int limit = 0) =>
            CatchUpPlan.For("joiner", TeamMax, _ => 0, _ => limit, Rules(), memory, exact, rolls, roll);

        [Fact]
        public void ALateJoinAtFullChanceOnlyCatchesUpPerPlayerUpgrades()
        {
            var plan = CatchUp(new SyncMemory(), exact: false, rolls: false, new Dice(true).Roll);

            Assert.Equal(new Dictionary<string, int> { [Health] = 3 }, Gained(plan));
            Assert.All(plan.Where(s => s.UpgradeKey != Health), s => Assert.Equal(ShareBlock.TeamPooled, s.Block));
        }

        [Fact]
        public void ALateJoinUnderAChanceNeverRollsForPooledUpgrades()
        {
            var dice = new Dice(true);
            var plan = CatchUp(new SyncMemory(), exact: false, rolls: true, dice.Roll);

            Assert.Equal(new Dictionary<string, int> { [Health] = 3 }, Gained(plan));
            Assert.Equal(3, dice.Rolls);
        }

        [Fact]
        public void ARejoinStillGetsNoPooledLevels()
        {
            var memory = new SyncMemory();
            CatchUp(memory, exact: false, rolls: true, new Dice(false).Roll);
            var plan = CatchUp(memory, exact: false, rolls: true, new Dice(true).Roll);

            Assert.Empty(Gained(plan));
            Assert.Equal(0, memory.Rolled("joiner", Density));
        }

        // A return to the lobby without a save loads the last save, and the queue
        // catches up whoever it has nothing for. Same plan, rolled.
        [Fact]
        public void AReturnToLobbyCatchUpSkipsPooledUpgrades()
        {
            var queue = new LateJoinQueue();
            queue.SaveLoaded([7]);
            Assert.True(queue.TryPlan(7, hasAnyLevel: false, isLocalHost: false, out bool exact));

            var plan = CatchUp(new SyncMemory(), exact, rolls: false, new Dice(true).Roll);

            Assert.Equal(new Dictionary<string, int> { [Health] = 3 }, Gained(plan));
        }

        // The host on a copied save mirrors the save exactly, no rolls. Still
        // nothing pooled: the host's copy would add to the team total.
        [Fact]
        public void AHostSaveLoadCatchUpSkipsPooledUpgrades()
        {
            var queue = new LateJoinQueue();
            queue.SaveLoaded([1]);
            Assert.True(queue.TryPlan(1, hasAnyLevel: false, isLocalHost: true, out bool exact));
            Assert.True(exact);

            var plan = CatchUp(new SyncMemory(), exact, rolls: true, new Dice(false).Roll);

            Assert.Equal(new Dictionary<string, int> { [Health] = 3 }, Gained(plan));
        }

        [Fact]
        public void ACatchUpUnderAShareLimitSkipsPooledUpgrades()
        {
            var plan = CatchUp(new SyncMemory(), exact: false, rolls: false, new Dice(true).Roll, limit: 2);

            Assert.Equal(new Dictionary<string, int> { [Health] = 2 }, Gained(plan));
        }

        [Fact]
        public void APooledUpgradeIsPricedForNoCopies()
        {
            int[] levels = [0, 0, 0, 0];

            Assert.Equal(0, PriceMath.Recipients(Rules().ForPurchase(Density), levels, shareLimit: 0, sharePercent: 100));
            Assert.Equal(3, PriceMath.Recipients(Rules().ForPurchase(Health), levels, shareLimit: 0, sharePercent: 100));
        }
    }
}
