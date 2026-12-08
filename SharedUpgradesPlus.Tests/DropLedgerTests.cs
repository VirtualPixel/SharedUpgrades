using SharedUpgradesPlus.Services;
using System.Collections.Generic;
using Xunit;

namespace SharedUpgradesPlus.Tests
{
    public class DropLedgerTests
    {
        const string Strength = "Item Upgrade Player Grab Strength";

        [Fact]
        public void UsingTheDroppedOneIsNotShared()
        {
            var ledger = new DropLedger(new Dictionary<string, int>());
            ledger.Dropped(Strength, viewID: 7);

            Assert.True(ledger.TakeUse(Strength, viewID: 7));
        }

        [Fact]
        public void ABoughtOneNextToItStillShares()
        {
            var ledger = new DropLedger(new Dictionary<string, int>());
            ledger.Dropped(Strength, viewID: 7);

            Assert.False(ledger.TakeUse(Strength, viewID: 9));
            Assert.True(ledger.TakeUse(Strength, viewID: 7));
        }

        [Fact]
        public void ItStillWontShareNextLevelOrAfterAReload()
        {
            var counts = new Dictionary<string, int>();
            new DropLedger(counts).Dropped(Strength, viewID: 7);

            // The truck spawns it again with a new view ID, or the save was loaded fresh.
            var reloaded = new DropLedger(new Dictionary<string, int>(counts));
            Assert.True(reloaded.TakeUse(Strength, viewID: 31));
            Assert.False(reloaded.TakeUse(Strength, viewID: 32));
        }

        [Fact]
        public void ALevelChangeKeepsTheCountButDropsTheTags()
        {
            var counts = new Dictionary<string, int>();
            var ledger = new DropLedger(counts);
            ledger.Dropped(Strength, viewID: 7);
            ledger.LevelChanged();

            Assert.True(ledger.TakeUse(Strength, viewID: 7000));
            Assert.Empty(counts);
        }

        [Fact]
        public void EachDropOnlyStopsOneShare()
        {
            var ledger = new DropLedger(new Dictionary<string, int>());
            ledger.Dropped(Strength, viewID: 7);
            ledger.Dropped(Strength, viewID: 8);

            Assert.True(ledger.TakeUse(Strength, viewID: 8));
            Assert.True(ledger.TakeUse(Strength, viewID: 7));
            Assert.False(ledger.TakeUse(Strength, viewID: 9));
        }
    }
}
