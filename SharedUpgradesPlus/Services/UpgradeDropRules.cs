using SharedUpgradesPlus.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SharedUpgradesPlus.Services
{
    // The April Fools upgrade drop: when it's on, which upgrade comes loose, and
    // the per-player cooldown.
    public static class UpgradeDropRules
    {
        // Losing a Health level hurts for 20. The host's copy of a client's health
        // can be a hit behind, so leave a lot of room.
        public const int MinHealthToDropHealth = 60;

        public static bool IsOn(AprilFoolsMode mode, DateTime now) => mode switch
        {
            AprilFoolsMode.On => true,
            AprilFoolsMode.Off => false,
            _ => now.Month == 4 && now.Day == 1
        };

        // levels: the player's vanilla upgrades by RPC name ("Strength"), only
        // the ones there's a shop item for. Null when there's nothing to lose.
        public static string? Pick(IReadOnlyDictionary<string, int> levels, int health, Func<int, int> randomBelow)
        {
            var candidates = levels
                .Where(l => l.Value > 0)
                .Where(l => l.Key != "Health" || health > MinHealthToDropHealth)
                .Select(l => l.Key)
                .OrderBy(k => k, StringComparer.Ordinal)
                .ToList();
            if (candidates.Count == 0) return null;
            return candidates[randomBelow(candidates.Count)];
        }

        public static bool CooledDown(float now, float? lastDrop, float cooldownSeconds) =>
            !lastDrop.HasValue || now - lastDrop.Value >= cooldownSeconds;
    }
}
