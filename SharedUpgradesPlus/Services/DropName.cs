namespace SharedUpgradesPlus.Services
{
    // "Bob's Strength Upgrade". Only players with the mod see the name, the item
    // works the same for everyone.
    public static class DropName
    {
        public static string For(string playerName, string itemName) => $"{playerName}'s {itemName}";

        public static void Apply(ItemAttributes attributes, string playerName)
        {
            if (string.IsNullOrEmpty(playerName) || string.IsNullOrEmpty(attributes.cachedItemName)) return;
            attributes.cachedItemName = For(playerName, attributes.cachedItemName);
        }
    }
}
