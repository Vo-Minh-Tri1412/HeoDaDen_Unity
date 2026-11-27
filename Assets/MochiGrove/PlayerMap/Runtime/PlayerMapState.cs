using UnityEngine;

namespace MochiGrove.PlayerMap.Runtime
{
    // One instance per player session. UI views can share it across open/close cycles.
    public sealed class PlayerMapState
    {
        public MapFilter VisibleFilters { get; private set; } = MapFilter.All;
        public Vector2? WaypointXZ { get; private set; }

        public bool IsFilterVisible(MapFilter filter) =>
            filter != MapFilter.None && (VisibleFilters & filter) == filter;

        public void SetFilterVisible(MapFilter filter, bool visible)
        {
            filter &= MapFilter.All;
            VisibleFilters = visible ? VisibleFilters | filter : VisibleFilters & ~filter;
        }

        public bool IsPoiVisible(MapPointOfInterest poi) => poi != null && IsFilterVisible(poi.Filter);

        public bool TrySetWaypoint(PlayerMapDefinition map, Vector2 worldXZ)
        {
            if (map == null || !map.ContainsWorld(worldXZ))
                return false;

            WaypointXZ = worldXZ;
            return true;
        }

        public void ClearWaypoint() => WaypointXZ = null;
    }
}
