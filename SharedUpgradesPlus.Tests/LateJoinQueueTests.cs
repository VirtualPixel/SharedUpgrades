using SharedUpgradesPlus.Services;
using Xunit;

namespace SharedUpgradesPlus.Tests
{
    public class LateJoinQueueTests
    {
        [Fact]
        public void JoinedPlayerSyncsEvenWithLevels()
        {
            var queue = new LateJoinQueue();
            queue.Joined(2);

            Assert.True(queue.TryPlan(2, hasAnyLevel: true, isLocalHost: false, out bool exact));
            Assert.False(exact);
        }

        [Fact]
        public void UnqueuedPlayerIsIgnored()
        {
            var queue = new LateJoinQueue();

            Assert.False(queue.TryPlan(5, hasAnyLevel: false, isLocalHost: false, out _));
        }

        [Fact]
        public void LeavingClearsTheEntry()
        {
            var queue = new LateJoinQueue();
            queue.Joined(3);
            queue.Left(3);

            Assert.False(queue.IsPending(3));
        }

        // Issue #17: a save loaded under the room leaves players the save never
        // saw at zero. Those get the team's upgrades; players the save knows are
        // left alone so they don't get a second roll at the team max.
        [Fact]
        public void SaveLoadQueuesTheRoomAndOnlySyncsPlayersTheSaveDoesNotKnow()
        {
            var queue = new LateJoinQueue();
            queue.SaveLoaded([1, 2, 3]);

            Assert.True(queue.TryPlan(3, hasAnyLevel: false, isLocalHost: false, out bool exact));
            Assert.False(exact);

            Assert.False(queue.TryPlan(2, hasAnyLevel: true, isLocalHost: false, out _));
            Assert.False(queue.IsPending(2));
        }

        // Copied save: the host's steamID is not in the save, so the host catches
        // up exactly. An owner-host already has its levels and is left alone.
        [Fact]
        public void HostCatchesUpExactlyOnlyWhenTheSaveHasNothingForIt()
        {
            var queue = new LateJoinQueue();
            queue.SaveLoaded([1]);
            Assert.True(queue.TryPlan(1, hasAnyLevel: false, isLocalHost: true, out bool exact));
            Assert.True(exact);

            queue.SaveLoaded([1]);
            Assert.False(queue.TryPlan(1, hasAnyLevel: true, isLocalHost: true, out _));
        }

        [Fact]
        public void JoinOutranksSaveLoad()
        {
            var queue = new LateJoinQueue();
            queue.Joined(4);
            queue.SaveLoaded([4]);

            Assert.True(queue.TryPlan(4, hasAnyLevel: true, isLocalHost: false, out _));
        }

        // ApplyTeamSnapshot runs as a coroutine, so a second SetupDone in the same
        // level would otherwise start a duplicate sync while the first is in flight.
        [Fact]
        public void PlanningConsumesTheEntry()
        {
            var queue = new LateJoinQueue();
            queue.Joined(7);

            Assert.True(queue.TryPlan(7, hasAnyLevel: false, isLocalHost: false, out _));
            Assert.False(queue.TryPlan(7, hasAnyLevel: false, isLocalHost: false, out _));
            Assert.False(queue.IsPending(7));
        }

        [Fact]
        public void ClearDropsEveryone()
        {
            var queue = new LateJoinQueue();
            queue.Joined(1);
            queue.SaveLoaded([2, 3]);
            queue.Clear();

            Assert.Equal(0, queue.Count);
        }
    }
}
