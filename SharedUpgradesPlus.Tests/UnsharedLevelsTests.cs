using SharedUpgradesPlus.Services;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SharedUpgradesPlus.Tests
{
    public class UnsharedLevelsTests
    {
        const string Strength = "playerUpgradeStrength";

        // Everyone had 3. Bob dropped one (2 now), Alice used it (4 now).
        static Dictionary<string, int> Levels() => new() { ["bob"] = 2, ["alice"] = 4, ["carl"] = 3 };

        static Dictionary<string, int> Offsets()
        {
            var offsets = new Dictionary<string, int>();
            UnsharedLevels.Add(offsets, "bob", Strength, -1);
            UnsharedLevels.Add(offsets, "alice", Strength, 1);
            return offsets;
        }

        static int CatchUp(string steamID, Dictionary<string, int> levels, Dictionary<string, int> offsets)
        {
            var counted = UnsharedLevels.WithoutThem(levels, Strength, offsets);
            var teamMax = new Dictionary<string, int> { [Strength] = TeamLevels.Max(counted, null, steamID) };
            var rules = new ShareRules(_ => true, true, _ => true, _ => false, _ => false);
            var plan = CatchUpPlan.For(steamID, teamMax, _ => counted.GetValueOrDefault(steamID, 0), _ => 0,
                rules, new SyncMemory(), exact: false, rolls: false, roll: () => true);
            return plan.Single().Gained;
        }

        [Fact]
        public void RejoiningDoesntHandBackADroppedLevel()
        {
            Assert.Equal(0, CatchUp("bob", Levels(), Offsets()));
        }

        [Fact]
        public void APickedUpLevelDoesntSpreadToLateJoiners()
        {
            var levels = Levels();
            levels["dana"] = 0;

            Assert.Equal(3, CatchUp("dana", levels, Offsets()));
        }

        [Fact]
        public void TheLevelEndingPutsEveryoneBack()
        {
            var offsets = Offsets();

            var undo = UnsharedLevels.Undo(offsets);

            Assert.Contains(("bob", Strength, 1), undo);
            Assert.Contains(("alice", Strength, -1), undo);
            Assert.Equal(2, undo.Count);
            Assert.Empty(offsets);
        }

        [Fact]
        public void UsingYourOwnDropCancelsOut()
        {
            var offsets = new Dictionary<string, int>();
            UnsharedLevels.Add(offsets, "bob", Strength, -1);
            UnsharedLevels.Add(offsets, "bob", Strength, 1);

            Assert.Empty(offsets);
        }
    }
}
