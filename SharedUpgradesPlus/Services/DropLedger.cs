using System.Collections.Generic;
using System.Linq;

namespace SharedUpgradesPlus.Services
{
    // Upgrade items that got knocked off somebody. Using one doesn't share.
    // counts is saved with the run (item name, how many still unused). View IDs only last the level.
    public sealed class DropLedger(Dictionary<string, int> counts)
    {
        public const string StatsKey = "sharedUpgradesPlusDropped";

        private readonly Dictionary<int, string> _tagged = new();

        public void Dropped(string itemName, int viewID)
        {
            counts[itemName] = counts.GetValueOrDefault(itemName, 0) + 1;
            if (viewID > 0) _tagged[viewID] = itemName;
        }

        // True when this use is one of the dropped ones: not shared.
        public bool TakeUse(string itemName, int viewID)
        {
            int left = counts.GetValueOrDefault(itemName, 0);
            if (left <= 0) return false;

            bool tagged = _tagged.TryGetValue(viewID, out string? taggedName) && taggedName == itemName;
            int taggedAlive = _tagged.Values.Count(n => n == itemName);
            if (!tagged && left <= taggedAlive) return false;

            _tagged.Remove(viewID);
            if (left == 1) counts.Remove(itemName);
            else counts[itemName] = left - 1;
            return true;
        }

        public void LevelChanged() => _tagged.Clear();
    }
}
