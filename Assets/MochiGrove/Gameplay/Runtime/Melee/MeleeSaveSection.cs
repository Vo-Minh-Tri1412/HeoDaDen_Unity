using System;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    /// <summary>C00 owner payload. Motor and the action gate capture pending releases and global execution cursors.</summary>
    [Serializable]
    public sealed class MeleeSaveSection
    {
        public const int CurrentVersion = 1;
        public int Version = CurrentVersion;
        public long Tick;
        public MeleeActorSave[] Actors;
        public MeleeReceiptSave[] Landings;
        public MeleePhysicalCostSave[] PhysicalCosts;
    }
}
