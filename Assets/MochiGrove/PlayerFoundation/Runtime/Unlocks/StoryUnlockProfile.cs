using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Unlocks
{
    [Serializable]
    public sealed class StoryUnlockProfile
    {
        [SerializeField] private string id;
        [SerializeField] private StoryUnlockSet initial = new StoryUnlockSet();
        [SerializeField] private StoryUnlockGrant[] grants = Array.Empty<StoryUnlockGrant>();
        [SerializeField] private bool grantEntireCatalog;

        internal string Id => id;
        internal bool GrantEntireCatalog => grantEntireCatalog;
        internal StoryUnlockSet Initial => initial;
        internal IEnumerable<StoryUnlockGrant> Grants => grants;

        public StoryUnlockProfile(string id, StoryUnlockSet initial, IEnumerable<StoryUnlockGrant> grants)
        {
            this.id = id;
            this.initial = initial ?? new StoryUnlockSet();
            this.grants = grants?.ToArray() ?? Array.Empty<StoryUnlockGrant>();
        }

        public static StoryUnlockProfile Sandbox(string id) => new StoryUnlockProfile(id, null, null)
        {
            grantEntireCatalog = true
        };
    }
}
