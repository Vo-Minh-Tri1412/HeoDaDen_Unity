using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime.Capture
{
    /// <summary>A candidate measured by the host along a reachable path for this escort.</summary>
    [Serializable]
    public struct CaptureRoute
    {
        [SerializeField] private string postId;
        [SerializeField] private string routeId;
        [SerializeField] private string cartId;
        [SerializeField] private string cageId;
        [SerializeField] private AgentId[] guards;
        [SerializeField] private float distanceMeters;

        public string PostId => postId;
        public string RouteId => routeId;
        public string CartId => cartId;
        public string CageId => cageId;
        public float DistanceMeters => distanceMeters;
        public int GuardCount => guards?.Length ?? 0;
        public AgentId GuardAt(int index) => guards[index];

        public CaptureRoute(string postId, string routeId, string cartId, string cageId,
            IReadOnlyList<AgentId> guards, float distanceMeters)
        {
            this.postId = postId;
            this.routeId = routeId;
            this.cartId = cartId;
            this.cageId = cageId;
            this.guards = guards == null ? Array.Empty<AgentId>() : new AgentId[guards.Count];
            for (int i = 0; i < this.guards.Length; i++)
                this.guards[i] = guards[i];
            this.distanceMeters = distanceMeters;
            if (!IsValid(default))
                throw new ArgumentException("Expected a usable route, vehicle, cage and escort.");
        }

        internal bool IsValid(AgentId subject)
        {
            if (string.IsNullOrWhiteSpace(postId) || string.IsNullOrWhiteSpace(routeId) ||
                string.IsNullOrWhiteSpace(cartId) || string.IsNullOrWhiteSpace(cageId) ||
                !float.IsFinite(distanceMeters) || distanceMeters < 0 || GuardCount == 0)
                return false;

            for (int i = 0; i < guards.Length; i++)
            {
                if (!guards[i].IsValid || guards[i].Equals(subject))
                    return false;
                for (int j = 0; j < i; j++)
                    if (guards[j].Equals(guards[i]))
                        return false;
            }
            return true;
        }

        internal bool Precedes(in CaptureRoute other)
        {
            int order = distanceMeters.CompareTo(other.distanceMeters);
            if (order != 0) return order < 0;
            order = string.CompareOrdinal(postId, other.postId);
            return order != 0 ? order < 0 : string.CompareOrdinal(routeId, other.routeId) < 0;
        }
    }
}
