using System;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Unlocks
{
    [Serializable]
    public sealed class StoryUnlockGrant
    {
        [SerializeField] private string eventId;
        [SerializeField] private StoryUnlockSet unlocks;

        internal string EventId => eventId;
        internal StoryUnlockSet Unlocks => unlocks;

        public StoryUnlockGrant(string eventId, StoryUnlockSet unlocks) =>
            (this.eventId, this.unlocks) = (eventId, unlocks);
    }
}
