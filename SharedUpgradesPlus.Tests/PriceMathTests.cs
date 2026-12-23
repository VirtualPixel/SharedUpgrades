using SharedUpgradesPlus.Services;
using Xunit;

namespace SharedUpgradesPlus.Tests
{
    public class PriceMathTests
    {
        // Prices are whole thousands, so 10 reads as $10K in the shop.
        [Theory]
        [InlineData(10, 100, 0, 10)]   // solo, or nobody eligible: vanilla price
        [InlineData(10, 100, 1, 20)]   // one teammate gets a copy, so two copies
        [InlineData(10, 100, 5, 60)]   // full lobby
        [InlineData(10, 50, 2, 20)]    // half price per copy
        [InlineData(10, 300, 5, 160)]  // the top of the slider
        [InlineData(7, 33, 1, 10)]     // 9.31 rounds up the way vanilla does
        public void ScaleChargesForEveryCopy(int basePrice, int percent, int recipients, int expected)
        {
            Assert.Equal(expected, PriceMath.Scale(basePrice, percent, recipients));
        }

        [Theory]
        [InlineData(10, 0, 3)]     // percent 0 means the extra copies are free
        [InlineData(10, 100, -1)]  // never below the base price
        [InlineData(0, 100, 3)]    // nothing to scale
        public void ScaleLeavesThePriceAlone(int basePrice, int percent, int recipients)
        {
            Assert.Equal(basePrice, PriceMath.Scale(basePrice, percent, recipients));
        }

        // The shopkeeper knocks money off the item itself, so a re-price has to
        // carry that over to the new shelf price.
        [Theory]
        [InlineData(16, 40, 30, 12)]  // 60% off stays 60% off when somebody leaves
        [InlineData(16, 40, 50, 20)]  // and when somebody joins
        [InlineData(0, 40, 30, 0)]    // free stays free
        [InlineData(40, 40, 30, 30)]  // no discount, just the new price
        public void RepriceKeepsTheShopkeeperDiscount(int current, int oldShelf, int newShelf, int expected)
        {
            Assert.Equal(expected, PriceMath.Reprice(current, oldShelf, newShelf));
        }

        [Theory]
        [InlineData(0, 0, 100)]    // no limit set
        [InlineData(2, 3, 100)]    // under the limit
        // A chance below 100 counts as eligible: the price is fixed before anyone
        // rolls, so the count is who could receive it, not who will.
        [InlineData(0, 0, 25)]
        public void WouldReceiveCountsAnEligibleTeammate(int level, int limit, int chance)
        {
            Assert.True(PriceMath.WouldReceive(level, limit, chance));
        }

        [Theory]
        [InlineData(3, 3, 100)]    // at the share limit
        [InlineData(4, 3, 100)]    // past it
        [InlineData(0, 0, 0)]      // sharing is off at 0 percent
        public void WouldReceiveSkipsATeammateWhoCannotGetIt(int level, int limit, int chance)
        {
            Assert.False(PriceMath.WouldReceive(level, limit, chance));
        }
    }
}
