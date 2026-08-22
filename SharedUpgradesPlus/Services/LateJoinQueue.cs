using System.Collections.Generic;

namespace SharedUpgradesPlus.Services
{
    // Why a player is waiting for a catch-up sync.
    public enum PendingSyncReason
    {
        // Entered the room. Catches up to the team no matter what they already have.
        Joined,
        // A save was loaded while they were in the room, or they are the host
        // and the save was loaded under them.
        SaveLoaded
    }

    // The late-join queue, keyed by Photon actor number so it has no Unity or
    // Photon dependency and the decision table can be pinned by the tests.
    // NetworkCallbackService owns the instance and feeds it room callbacks.
    public sealed class LateJoinQueue
    {
        private readonly Dictionary<int, PendingSyncReason> _pending = [];

        public int Count => _pending.Count;

        public bool IsPending(int actorNumber) => _pending.ContainsKey(actorNumber);

        // A join outranks a save-load entry: a rejoining player always catches up.
        public void Joined(int actorNumber) => _pending[actorNumber] = PendingSyncReason.Joined;

        public void SaveLoaded(IEnumerable<int> actorsInRoom)
        {
            foreach (int actor in actorsInRoom)
            {
                if (!_pending.ContainsKey(actor))
                    _pending[actor] = PendingSyncReason.SaveLoaded;
            }
        }

        public void Left(int actorNumber) => _pending.Remove(actorNumber);

        public void Clear() => _pending.Clear();

        // Called once the pending player's avatar is spawned. hasAnyLevel says
        // whether the loaded stats already hold a level for them. Returns whether
        // to sync at all; exact says whether to skip the chance roll. Either way
        // the entry is spent: nothing re-queues an actor until the next join or
        // the next save load.
        public bool TryPlan(int actorNumber, bool hasAnyLevel, bool isLocalHost, out bool exact)
        {
            exact = false;
            if (!_pending.TryGetValue(actorNumber, out PendingSyncReason reason)) return false;
            _pending.Remove(actorNumber);

            if (reason == PendingSyncReason.Joined) return true;

            // A save load only rescues players the save has nothing for. Anyone it
            // does know keeps what it gave them, so a chance-mode teammate who is
            // deliberately behind the team doesn't get a second run at the max.
            if (hasAnyLevel) return false;

            // A host reading a save that isn't theirs is the save's reference
            // loadout rather than a teammate catching up, so it mirrors the save
            // instead of rolling for it.
            exact = isLocalHost;
            return true;
        }
    }
}
