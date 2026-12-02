using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class FieldNavigator : MissionNavigation
    {
        private readonly TitanV004Field field;
        private readonly LayerMask blockers;
        private readonly bool heavy;
        private readonly float radius;
        private readonly List<Vector3> route = new();
        private readonly Func<Vector3, Vector3, bool> canTraverse;
        private int cursor;
        private double nextPlan;
        private Vector3 target;
        private Vector3? lastDryGround;
        private int revision = -1;

        internal FieldNavigator(TitanV004Field field, LayerMask blockers, bool heavy, float radius)
        {
            this.field = field;
            this.blockers = blockers;
            this.heavy = heavy;
            this.radius = radius;
            canTraverse = (from, to) => field.CanNavigate(from, to, heavy, radius, blockers);
        }

        public bool Advance(Vector3 origin, Vector3 destination, double now, float distance, out Vector3 grounded)
        {
            grounded = origin;
            if (!field.InWetChannel(origin) && field.World.IsReadyAt(origin))
                lastDryGround = origin;
            else if (field.World.IsReadyAt(origin) && !(heavy ? field.AllowsTitan(origin) : field.AllowsPlayer(origin)) &&
                lastDryGround is Vector3 bank && field.World.IsReadyAt(bank))
            {
                route.Clear();
                cursor = 0;
                revision = -1;
                grounded = bank;
                return true;
            }
            // Replan immediately after terrain/ice changes. Failed paths retry at most twice a second.
            bool changed = revision != field.RouteRevision || Flat(destination - target).sqrMagnitude > 2.25f;
            if (changed || (cursor == route.Count && now >= nextPlan))
            {
                target = destination;
                revision = field.RouteRevision;
                nextPlan = now + .5;
                cursor = 0;
                field.FindRoute(origin, destination, canTraverse, route);
            }

            while (cursor < route.Count && Flat(route[cursor] - origin).sqrMagnitude <= .04f) cursor++;
            if (cursor == route.Count) return false;
            Vector3 delta = Flat(route[cursor] - origin);
            Vector3 step = origin + Vector3.ClampMagnitude(delta, distance);
            if (field.TryNavigationStep(origin, step, heavy, radius, blockers, out grounded)) return true;
            route.Clear();
            cursor = 0;
            return false;
        }

        private static Vector3 Flat(Vector3 point) => new Vector3(point.x, 0, point.z);
    }
}
