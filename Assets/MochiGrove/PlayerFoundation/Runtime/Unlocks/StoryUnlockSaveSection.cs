using System;

namespace MochiGrove.PlayerFoundation.Runtime.Unlocks
{
    [Serializable]
    public sealed class StoryUnlockSaveSection
    {
        public const int Version = 1;
        public int schemaVersion;
        public string profileId;
        public string[] elementIds, abilityIds;
    }
}
