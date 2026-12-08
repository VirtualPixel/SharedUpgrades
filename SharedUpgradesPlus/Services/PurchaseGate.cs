namespace SharedUpgradesPlus.Services
{
    // A level the host sets itself only counts as a purchase inside
    // ItemUpgrade.PlayerUpgrade. Anything else is a mod setting levels
    // (MoreUpgrades' sync, Starting Amount). A client's purchase comes in over
    // REPOLib's event and always counts.
    public static class PurchaseGate
    {
        private static int _purchaseDepth;

        public static bool InPurchase => _purchaseDepth > 0;

        public static void Enter() => _purchaseDepth++;
        public static void Exit() => _purchaseDepth = System.Math.Max(0, _purchaseDepth - 1);

        public static bool Counts(bool setOnHost, bool inPurchase) => !setOnHost || inPurchase;

        // SetLevel stashes the level it's about to overwrite. No stash means the
        // change came in over REPOLib's event, so read the level as it stands.
        public static (int Prior, bool SetHere) Before(int? stashed, System.Func<int> readCurrent) =>
            stashed.HasValue ? (stashed.Value, true) : (readCurrent(), false);
    }
}
