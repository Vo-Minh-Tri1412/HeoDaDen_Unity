using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanV004Field : MissionField
    {
        float MissionField.Visibility => Visibility;
        float MissionField.VisibilityAt(Vector3 point) => VisibilityAt(point);
        bool MissionField.IsUnoccluded(Vector3 origin, Vector3 target, LayerMask blockers) =>
            !Physics.Linecast(origin, target, blockers, QueryTriggerInteraction.Ignore);

        bool MissionField.TrySurface(Vector3 point, out RaycastHit hit) => TrySurface(point, out hit);

        FieldReadiness MissionField.StreamAt(Vector3 point, bool includePresentation)
        {
            if (includePresentation ? IsLoadedAt(point) : world.IsReadyAt(point)) return FieldReadiness.Ready;
            return world.Definition.TryGetCell(point, out _) ? FieldReadiness.Unknown : FieldReadiness.Blocked;
        }

        FieldReadiness MissionField.SupportAt(Vector3 point, bool heavy)
        {
            if (!(heavy ? WithinMission(point) : Contains(point))) return FieldReadiness.Blocked;
            var readiness = ((MissionField)this).StreamAt(point, includePresentation: true);
            if (readiness != FieldReadiness.Ready) return readiness;
            return !InChannel(point) || SupportsCrossing(point, heavy) ? FieldReadiness.Ready : FieldReadiness.Blocked;
        }

        bool MissionField.InWetChannel(Vector3 point) => InWetChannel(point);
        bool MissionField.HasThermalCrossing => HasThermalCrossing;
        bool MissionField.TryNavigationStep(Vector3 origin, Vector3 target, bool heavy, float radius, LayerMask blockers,
            out Vector3 grounded) => TryNavigationStep(origin, target, heavy, radius, blockers, out grounded);
        MissionNavigation MissionField.CreateNavigation(LayerMask blockers, bool heavy, float radius) =>
            new FieldNavigator(this, blockers, heavy, radius);

        bool MissionField.CanTraverseTitan(Vector3 origin, Vector3 target) => CanTraverse(origin, target);
        bool MissionField.TryTitanStep(Vector3 origin, Vector3 target, out Vector3 grounded) => TryTitanStep(origin, target, out grounded);
        Vector3? MissionField.DryGroundForFall(Vector3 point) => DryGroundForFall(point);
        void MissionField.ObstacleChanged() => ObstacleChanged();
    }
}
