using SharedUpgradesPlus.Configuration;
using SharedUpgradesPlus.Services;
using System;
using System.Collections.Generic;
using Xunit;

namespace SharedUpgradesPlus.Tests
{
    public class UpgradeDropTests
    {
        [Fact]
        public void AutoIsOnlyAprilFirst()
        {
            Assert.True(UpgradeDropRules.IsOn(AprilFoolsMode.Auto, new DateTime(2027, 4, 1, 23, 0, 0)));
            Assert.False(UpgradeDropRules.IsOn(AprilFoolsMode.Auto, new DateTime(2027, 4, 2)));
            Assert.False(UpgradeDropRules.IsOn(AprilFoolsMode.Auto, new DateTime(2027, 3, 31)));
        }

        [Fact]
        public void OnAndOffIgnoreTheDate()
        {
            Assert.True(UpgradeDropRules.IsOn(AprilFoolsMode.On, new DateTime(2027, 7, 9)));
            Assert.False(UpgradeDropRules.IsOn(AprilFoolsMode.Off, new DateTime(2027, 4, 1)));
        }

        [Fact]
        public void OnlyUpgradesYouHaveCanComeLoose()
        {
            var levels = new Dictionary<string, int> { ["ExtraJump"] = 4, ["Strength"] = 0, ["Range"] = 2 };

            Assert.Equal("ExtraJump", UpgradeDropRules.Pick(levels, health: 100, randomBelow: _ => 0));
            Assert.Equal("Range", UpgradeDropRules.Pick(levels, health: 100, randomBelow: _ => 1));
        }

        [Fact]
        public void NothingToLoseMeansNoDrop()
        {
            Assert.Null(UpgradeDropRules.Pick(new Dictionary<string, int> { ["Strength"] = 0 }, health: 100, randomBelow: _ => 0));
        }

        [Fact]
        public void HealthWontDropWhenItCouldKillYou()
        {
            var levels = new Dictionary<string, int> { ["Health"] = 3 };

            Assert.Null(UpgradeDropRules.Pick(levels, health: 60, randomBelow: _ => 0));
            Assert.Equal("Health", UpgradeDropRules.Pick(levels, health: 61, randomBelow: _ => 0));
        }

        [Fact]
        public void TheCooldownHolds()
        {
            Assert.True(UpgradeDropRules.CooledDown(5f, null, 90f));
            Assert.False(UpgradeDropRules.CooledDown(80f, 0f, 90f));
            Assert.True(UpgradeDropRules.CooledDown(90f, 0f, 90f));
        }
    }
}
