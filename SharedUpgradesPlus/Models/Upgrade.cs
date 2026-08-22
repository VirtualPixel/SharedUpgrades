using System;

namespace SharedUpgradesPlus.Models
{
    public sealed class Upgrade(string Name) : IEquatable<Upgrade>
    {
        // Every upgrade stat key is this plus the upgrade's own name, vanilla and
        // modded alike. REPOLib builds its keys the same way.
        public const string KeyPrefix = "playerUpgrade";

        public string Name { get; } = Name;
        public string CleanName => Name.StartsWith(KeyPrefix) ? Name[KeyPrefix.Length..] : Name;
        public bool Equals(Upgrade? other) => other is not null && other.Name == Name;
        public override bool Equals(object? obj) => Equals(obj as Upgrade);
        public override int GetHashCode() => Name.GetHashCode();
    }
}
