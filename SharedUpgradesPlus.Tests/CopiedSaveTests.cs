using SharedUpgradesPlus.Services;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SharedUpgradesPlus.Tests
{
    // A hosts, sends the save to B, B hosts it, people trickle in.
    public class CopiedSaveTests
    {
        const string Strength = "playerUpgradeStrength";

        static Dictionary<string, int> Levels(params (string id, int level)[] entries) =>
            entries.ToDictionary(e => e.id, e => e.level);

        static ShareRules AllShared() => new(
            isVanilla: _ => true, moddedEnabled: true, isUpgradeEnabled: _ => true,
            isTeamPooled: _ => false, isSharedByMoreUpgrades: _ => false);

        [Fact]
        public void TheNewHostMirrorsTheSaveWithNobodyElseThere()
        {
            var save = Levels(("A", 5), ("C", 4), ("D", 5));

            Assert.Equal(5, TeamLevels.ForCatchUp(save, new HashSet<string> { "B" }, excludeSteamID: "B", exact: true));
        }

        [Fact]
        public void EveryoneElseStillOnlyCatchesUpToWhosHere()
        {
            var save = Levels(("A", 5), ("C", 4), ("D", 5));

            Assert.Equal(0, TeamLevels.ForCatchUp(save, new HashSet<string> { "E" }, excludeSteamID: "E", exact: false));
        }

        [Fact]
        public void SomeoneTheSaveKnowsDoesntRollAgainAfterALoad()
        {
            var stats = new Dictionary<string, Dictionary<string, int>> { [Strength] = Levels(("A", 5), ("C", 3)) };
            var memory = new SyncMemory();
            memory.RecordSave(stats, _ => true);

            var same = CatchUpPlan.For("C", new Dictionary<string, int> { [Strength] = 5 }, _ => 3, _ => 0,
                AllShared(), memory, exact: false, rolls: true, roll: () => true);
            Assert.Equal(0, same.Single().Gained);

            var higher = CatchUpPlan.For("C", new Dictionary<string, int> { [Strength] = 6 }, _ => 3, _ => 0,
                AllShared(), memory, exact: false, rolls: true, roll: () => true);
            Assert.Equal(1, higher.Single().Gained);
        }

        [Fact]
        public void SomeoneAtZeroInTheSaveDoesntRollAgainEither()
        {
            // The save leaves out zero levels, so Bob is only in Health.
            var stats = new Dictionary<string, Dictionary<string, int>>
            {
                [Strength] = new() { ["alice"] = 2 },
                ["playerUpgradeHealth"] = new() { ["alice"] = 1, ["bob"] = 1 }
            };
            var memory = new SyncMemory();
            memory.RecordSave(stats, _ => true);

            Assert.Equal(2, memory.Rolled("bob", Strength));
        }

        [Fact]
        public void SomeoneWithNothingInTheSaveIsStillKnownByName()
        {
            var stats = new Dictionary<string, Dictionary<string, int>> { [Strength] = new() { ["alice"] = 2 } };
            var memory = new SyncMemory();
            memory.RecordSave(stats, _ => true, ["alice", "bob"]);

            Assert.Equal(2, memory.Rolled("bob", Strength));
        }

        [Fact]
        public void ASaveOnlyCountsUpgradesWeShare()
        {
            var stats = new Dictionary<string, Dictionary<string, int>> { ["playerUpgradeSomethingElse"] = Levels(("C", 9)) };
            var memory = new SyncMemory();
            memory.RecordSave(stats, key => key == Strength);

            Assert.Equal(0, memory.Rolled("C", "playerUpgradeSomethingElse"));
        }
    }
}
