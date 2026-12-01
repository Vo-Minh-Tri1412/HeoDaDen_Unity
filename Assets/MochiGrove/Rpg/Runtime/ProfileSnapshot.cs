using System;

namespace MochiGrove.Rpg.Runtime
{
    [Serializable]
    public sealed class ProfileSnapshot
    {
        public const int CurrentVersion = 2;
        public const int InventoryOnlyVersion = 1;
        public int schemaVersion;
        public ItemStack[] slots;
        public string[] collectedSources;
        public QuestProgress[] quests;

        public bool IsSupported => schemaVersion == InventoryOnlyVersion || schemaVersion == CurrentVersion;
    }
}
