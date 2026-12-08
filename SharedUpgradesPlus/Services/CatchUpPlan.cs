using System;
using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    // One upgrade for one player catching up. Gained <= 0 means nothing gets sent.
    public sealed class CatchUpStep(string upgradeKey, int level, int teamMax, int gained, ShareBlock block, bool atLimit)
    {
        public string UpgradeKey { get; } = upgradeKey;
        public int Level { get; } = level;
        public int TeamMax { get; } = teamMax;
        public int Gained { get; } = gained;
        public ShareBlock Block { get; } = block;
        public bool AtLimit { get; } = atLimit;
    }

    // Late join, rejoin and save-load catch-up.
    public static class CatchUpPlan
    {
        // exact skips the chance roll and hands over the full gap (the host on a
        // copied save). rolls is false at 100% or in whole team mode, where the
        // gap goes through without dice either way.
        public static List<CatchUpStep> For(
            string steamID,
            IReadOnlyDictionary<string, int> teamMax,
            Func<string, int> levelOf,
            Func<string, int> shareLimitOf,
            ShareRules rules,
            SyncMemory memory,
            bool exact,
            bool rolls,
            Func<bool> roll)
        {
            var steps = new List<CatchUpStep>(teamMax.Count);

            foreach (var kvp in teamMax)
            {
                string key = kvp.Key;
                int level = levelOf(key);

                ShareBlock block = rules.ForCatchUp(key);
                if (block != ShareBlock.None)
                {
                    steps.Add(new CatchUpStep(key, level, kvp.Value, 0, block, atLimit: false));
                    continue;
                }

                int limit = shareLimitOf(key);
                if (limit > 0 && limit <= level)
                {
                    steps.Add(new CatchUpStep(key, level, kvp.Value, 0, ShareBlock.None, atLimit: true));
                    continue;
                }

                int gap = kvp.Value - level;
                if (limit > 0)
                    gap = Math.Min(gap, limit - level);

                int alreadyRolled = Math.Max(0, memory.Rolled(steamID, key) - level);
                int gained = exact ? gap : LateJoinRoll.Levels(gap, alreadyRolled, rolls, roll);
                memory.Record(steamID, key, kvp.Value);

                steps.Add(new CatchUpStep(key, level, kvp.Value, gained, ShareBlock.None, atLimit: false));
            }

            return steps;
        }
    }
}
