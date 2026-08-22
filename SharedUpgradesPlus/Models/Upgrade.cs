namespace SharedUpgradesPlus.Models
{
    public sealed class Upgrade(string Name)
    {
        // Every upgrade stat key is this plus the upgrade's own name, vanilla and
        // modded alike. REPOLib builds its keys the same way.
        public const string KeyPrefix = "playerUpgrade";

        public string Name { get; } = Name;
        public string CleanName => Name.StartsWith(KeyPrefix) ? Name[KeyPrefix.Length..] : Name;
    }
}
