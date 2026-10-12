using SharedUpgradesPlus.Services;
using System.Collections.Generic;
using Xunit;

namespace SharedUpgradesPlus.Tests
{
    public class RejoinSyncTests
    {
        // ---- team max ----

        static Dictionary<string, int> Levels(params (string id, int level)[] entries)
        {
            var d = new Dictionary<string, int>();
            foreach (var (id, level) in entries) d[id] = level;
            return d;
        }

        [Fact]
        public void ATeamMaxIgnoresSomeoneWhoHasLeft()
        {
            var levels = Levels(("host", 4), ("joiner", 2), ("gone", 8));
            var present = new HashSet<string> { "host", "joiner" };

            Assert.Equal(4, TeamLevels.Max(levels, present, excludeSteamID: "joiner"));
        }

        [Fact]
        public void ATeamMaxStillSkipsTheJoinerThemselves()
        {
            var levels = Levels(("host", 4), ("joiner", 9));
            var present = new HashSet<string> { "host", "joiner" };

            Assert.Equal(4, TeamLevels.Max(levels, present, excludeSteamID: "joiner"));
        }

        [Fact]
        public void WithNoRoomListItFallsBackToEveryone()
        {
            var levels = Levels(("a", 3), ("b", 5));

            Assert.Equal(5, TeamLevels.Max(levels, present: null, excludeSteamID: null));
        }

        [Fact]
        public void AnEmptyRoomListAlsoFallsBackToEveryone()
        {
            var levels = Levels(("a", 3), ("b", 5));

            Assert.Equal(5, TeamLevels.Max(levels, new HashSet<string>(), excludeSteamID: null));
        }

        [Fact]
        public void NobodyElsePresentMeansZero()
        {
            var levels = Levels(("joiner", 6), ("gone", 8));
            var present = new HashSet<string> { "joiner" };

            Assert.Equal(0, TeamLevels.Max(levels, present, excludeSteamID: "joiner"));
        }

        // ---- not re-rolling what was already rolled ----

        sealed class Dice
        {
            public int Rolls;
            readonly bool _result;
            public Dice(bool result) => _result = result;
            public bool Roll() { Rolls++; return _result; }
        }

        [Fact]
        public void AFirstJoinRollsEveryMissingLevel()
        {
            var dice = new Dice(true);

            Assert.Equal(5, LateJoinRoll.Levels(gap: 5, alreadyRolled: 0, rolls: true, dice.Roll));
            Assert.Equal(5, dice.Rolls);
        }

        [Fact]
        public void ARejoinOnlyRollsTheLevelsItHasNotRolledBefore()
        {
            var dice = new Dice(true);

            // Five missing, three of them already rolled (and failed) last time.
            Assert.Equal(2, LateJoinRoll.Levels(gap: 5, alreadyRolled: 3, rolls: true, dice.Roll));
            Assert.Equal(2, dice.Rolls);
        }

        [Fact]
        public void NothingNewMeansNoRolls()
        {
            var dice = new Dice(true);

            Assert.Equal(0, LateJoinRoll.Levels(gap: 3, alreadyRolled: 3, rolls: true, dice.Roll));
            Assert.Equal(0, dice.Rolls);
        }

        [Fact]
        public void WithoutChanceTheWholeGapIsGivenAsBefore()
        {
            var dice = new Dice(false);

            Assert.Equal(5, LateJoinRoll.Levels(gap: 5, alreadyRolled: 3, rolls: false, dice.Roll));
            Assert.Equal(0, dice.Rolls);
        }

        // ---- the memory ----

        [Fact]
        public void TheMemoryKeepsTheHighestTeamMaxPerPlayerAndUpgrade()
        {
            var memory = new SyncMemory();
            memory.Record("p1", "playerUpgradeHealth", 4);
            memory.Record("p1", "playerUpgradeHealth", 3);

            Assert.Equal(4, memory.Rolled("p1", "playerUpgradeHealth"));
            Assert.Equal(0, memory.Rolled("p2", "playerUpgradeHealth"));
            Assert.Equal(0, memory.Rolled("p1", "playerUpgradeSpeed"));
        }

        [Fact]
        public void ClearingForgetsEverything()
        {
            var memory = new SyncMemory();
            memory.Record("p1", "playerUpgradeHealth", 4);
            memory.Clear();

            Assert.Equal(0, memory.Rolled("p1", "playerUpgradeHealth"));
        }
    }
}
