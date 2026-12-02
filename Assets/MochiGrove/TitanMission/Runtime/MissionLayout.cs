using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/The Blue/Mission Layout")]
    public sealed class MissionLayout : ScriptableObject
    {
        [SerializeField] private string contentId;
        [SerializeField] private Vector2 boundsX, boundsZ;
        [SerializeField] private Vector3 nest, eggStart;
        [SerializeField] private bool eggStartsInNest = true;
        [SerializeField] private string openingCampId;
        [SerializeField] private MissionCampSite[] camps = Array.Empty<MissionCampSite>();
        [SerializeField] private WitnessSchedule[] witnessRoutes = Array.Empty<WitnessSchedule>();
        [SerializeField] private bool hasCitySites;
        [SerializeField] private Vector3 wallStart, wallEnd, wallVantage, gate;

        public string ContentId => contentId;
        public Vector3 Nest => nest;
        public Vector3 EggStart => eggStart;
        public bool EggStartsInNest => eggStartsInNest;
        public IReadOnlyList<MissionCampSite> Camps => camps;
        public Vector3 OpeningCamp
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(openingCampId))
                    foreach (var camp in camps)
                        if (string.Equals(camp.Id, openingCampId, StringComparison.Ordinal))
                            return camp.Position;
                throw new InvalidOperationException("Mission layout is missing its opening camp: " + openingCampId);
            }
        }
        internal WitnessSchedule[] WitnessRoutes => witnessRoutes;
        public bool HasCitySites => hasCitySites;
        public Vector3 WallStart => wallStart;
        public Vector3 WallEnd => wallEnd;
        public Vector3 WallVantage => wallVantage;
        public Vector3 Gate => gate;

        public bool Contains(Vector3 point) => Finite(point) &&
            point.x >= boundsX.x && point.x <= boundsX.y && point.z >= boundsZ.x && point.z <= boundsZ.y;

        internal void Validate()
        {
            if (string.IsNullOrWhiteSpace(contentId) || !float.IsFinite(boundsX.x) || !float.IsFinite(boundsX.y) ||
                !float.IsFinite(boundsZ.x) || !float.IsFinite(boundsZ.y) || boundsX.x >= boundsX.y || boundsZ.x >= boundsZ.y ||
                !Contains(nest) || !Contains(eggStart) || !Contains(OpeningCamp) || eggStartsInNest && eggStart != nest)
                throw new InvalidOperationException("Mission layout is missing its ID, bounds or opening sites.");
            var campIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var camp in camps)
                if (string.IsNullOrWhiteSpace(camp.Id) || !campIds.Add(camp.Id) || !Contains(camp.Position))
                    throw new InvalidOperationException("Invalid or duplicate mission camp: " + camp.Id);
            if (witnessRoutes == null) throw new InvalidOperationException("Mission layout is missing its witness routes.");
            foreach (var route in witnessRoutes)
            {
                if (route == null || !Contains(route.post) || !Contains(route.home) ||
                    route.useReturnWaypoint && !Contains(route.returnWaypoint))
                    throw new InvalidOperationException("Witness route is outside the mission layout: " + route?.id);
            }
            if (hasCitySites && (!Contains(wallStart) || !Contains(wallEnd) || wallStart == wallEnd ||
                !Contains(wallVantage) || !Contains(gate)))
                throw new InvalidOperationException("Mission layout has invalid wall or gate sites.");
        }

        private static bool Finite(Vector3 point) => float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z);
    }
}
