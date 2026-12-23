using System;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    // Price arithmetic, kept clear of Unity so the tests can pin it.
    public static class PriceMath
    {
        // One purchase hands the upgrade to the whole team, so the shop can ask for
        // the copies as well: the base price plus percentPerExtraCopy of it for
        // every teammate who would receive it. Shop prices are whole thousands and
        // vanilla rounds them up, so this does too.
        public static int Scale(int basePrice, int percentPerExtraCopy, int recipients)
        {
            if (basePrice <= 0 || recipients <= 0 || percentPerExtraCopy <= 0) return basePrice;

            double scaled = basePrice * (1d + percentPerExtraCopy / 100d * recipients);
            return (int)Math.Ceiling(scaled);
        }

        // Anything under the old shelf price is the shopkeeper's discount, so the
        // new shelf price gets the same cut.
        public static int Reprice(int current, int oldShelf, int newShelf)
        {
            if (oldShelf <= 0 || current >= oldShelf) return newShelf;
            return (newShelf * current + oldShelf - 1) / oldShelf;
        }

        // Whether a teammate sitting at this level would receive the upgrade.
        // The share chance is read as a gate rather than rolled: the shop has to
        // name one price before anyone rolls anything, so a chance under 100 counts
        // everyone who could receive it instead of guessing who will.
        public static bool WouldReceive(int currentLevel, int shareLimit, int sharePercent)
        {
            if (sharePercent <= 0) return false;
            return shareLimit <= 0 || currentLevel < shareLimit;
        }

        // How many teammates one purchase would hand a copy to. Everyone who could
        // receive it counts, minus one for whoever ends up buying it: the shop
        // names a single price before anyone touches the item, so it can't know
        // which of them that is. An upgrade that isn't shared has no copies.
        public static int Recipients(ShareBlock block, IEnumerable<int> playerLevels, int shareLimit, int sharePercent)
        {
            if (block != ShareBlock.None) return 0;

            int eligible = 0;
            foreach (int level in playerLevels)
            {
                if (WouldReceive(level, shareLimit, sharePercent)) eligible++;
            }
            return Math.Max(0, eligible - 1);
        }
    }
}
