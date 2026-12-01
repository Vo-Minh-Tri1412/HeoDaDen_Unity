using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    /// <summary>Wakes dormant world objects inside an influence footprint so they can participate lazily in simulation.</summary>
    public interface IWorldMatterActivator
    {
        void ActivateMatter(Bounds footprint);
    }
}
