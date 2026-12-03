using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Unlocks
{
    [Serializable]
    public sealed class StoryUnlockSet
    {
        [SerializeField] private string[] elementIds = Array.Empty<string>();
        [SerializeField] private string[] abilityIds = Array.Empty<string>();

        internal IEnumerable<string> ElementIds => elementIds;
        internal IEnumerable<string> AbilityIds => abilityIds;

        public StoryUnlockSet(IEnumerable<string> elementIds = null, IEnumerable<string> abilityIds = null)
        {
            this.elementIds = elementIds?.ToArray() ?? Array.Empty<string>();
            this.abilityIds = abilityIds?.ToArray() ?? Array.Empty<string>();
        }
    }
}
