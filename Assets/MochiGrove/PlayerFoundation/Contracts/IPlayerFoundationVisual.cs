using System.Collections.Generic;
using UnityEngine;
namespace MochiGrove.PlayerFoundation.Contracts
{
    public interface IPlayerFoundationVisual
    {
        Animator GameplayAnimator { get; }
        void ApplyEquipment(IReadOnlyList<EquipmentView> equipment);
        void ResetVisuals();
    }
}
