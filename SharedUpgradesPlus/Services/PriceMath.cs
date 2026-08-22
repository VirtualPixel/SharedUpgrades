using System;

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

        // Whether a teammate sitting at this level would receive the upgrade.
        // The share chance is read as a gate rather than rolled: the shop has to
        // name one price before anyone rolls anything, so a chance under 100 counts
        // everyone who could receive it instead of guessing who will.
        public static bool WouldReceive(int currentLevel, int shareLimit, int sharePercent)
        {
            if (sharePercent <= 0) return false;
            return shareLimit <= 0 || currentLevel < shareLimit;
        }
    }
}
