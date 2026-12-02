using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal interface MissionField
    {
        float Visibility { get; }
        float VisibilityAt(Vector3 point);
        bool IsUnoccluded(Vector3 origin, Vector3 target, LayerMask blockers);
        bool TrySurface(Vector3 point, out RaycastHit hit);
        FieldReadiness StreamAt(Vector3 point, bool includePresentation = false);
        FieldReadiness SupportAt(Vector3 point, bool heavy);
        bool InWetChannel(Vector3 point);
        bool HasThermalCrossing { get; }
        bool TryNavigationStep(Vector3 origin, Vector3 target, bool heavy, float radius, LayerMask blockers, out Vector3 grounded);
        MissionNavigation CreateNavigation(LayerMask blockers, bool heavy, float radius);
        bool CanTraverseTitan(Vector3 origin, Vector3 target);
        bool TryTitanStep(Vector3 origin, Vector3 target, out Vector3 grounded);
        Vector3? DryGroundForFall(Vector3 point);
        void ObstacleChanged();
    }
}
