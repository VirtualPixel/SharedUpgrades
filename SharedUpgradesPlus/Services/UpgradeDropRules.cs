using SharedUpgradesPlus.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SharedUpgradesPlus.Services
{
    // Rules for the April Fools drop.
    public static class UpgradeDropRules
    {
        public static bool IsOn(AprilFoolsMode mode, DateTime now) => mode switch
        {
            AprilFoolsMode.On => true,
            AprilFoolsMode.Off => false,
            _ => now.Month == 4 && now.Day == 1
        };

        // levels: the player's vanilla upgrades by RPC name ("Strength"). Never
        // Health, losing a level of it hurts and so does giving one back.
        public static string? Pick(IReadOnlyDictionary<string, int> levels, Func<int, int> randomBelow)
        {
            var candidates = levels
                .Where(l => l.Value > 0 && l.Key != "Health")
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
