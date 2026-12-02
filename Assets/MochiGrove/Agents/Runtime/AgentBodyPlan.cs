using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Body Plan")]
    public sealed class AgentBodyPlan : ScriptableObject
    {
        [SerializeField] private string wholeBodyPartId;
        [SerializeField] private BodyPart[] parts = Array.Empty<BodyPart>();
        [SerializeField] private BodySocket[] sockets = Array.Empty<BodySocket>();

        public string WholeBodyPartId => wholeBodyPartId;
        public IReadOnlyList<BodyPart> Parts => parts;
        public IReadOnlyList<BodySocket> Sockets => sockets;

        public bool TryResolvePart(string partId, out BodyPart part)
        {
            foreach (var candidate in parts)
            {
                if (string.Equals(candidate.Id, partId, StringComparison.Ordinal))
                {
                    part = candidate;
                    return true;
                }
            }
            foreach (var candidate in parts)
            {
                if (string.Equals(candidate.Id, wholeBodyPartId, StringComparison.Ordinal))
                {
                    part = candidate;
                    return true;
                }
            }
            part = default;
            return false;
        }

        public void Validate()
        {
            var parents = new Dictionary<string, string>(StringComparer.Ordinal);
            int roots = 0;
            foreach (var part in parts)
            {
                if (string.IsNullOrWhiteSpace(part.Id) || !parents.TryAdd(part.Id, part.ParentId) ||
                    !FiniteNonnegative(part.HitMultiplier) || !FiniteNonnegative(part.Mass) ||
                    !FiniteNonnegative(part.ExposedArea) || !FiniteNonnegative(part.BaseInsulation))
                    throw new InvalidOperationException("Invalid or duplicate body part: " + part.Id);
                if (string.IsNullOrEmpty(part.ParentId)) roots++;
            }
            if (roots != 1 || string.IsNullOrWhiteSpace(wholeBodyPartId) || !parents.ContainsKey(wholeBodyPartId))
                throw new InvalidOperationException("Body plan needs one root and a valid fallback part.");

            foreach (var part in parts)
            {
                string parent = part.ParentId;
                int depth = 0;
                while (!string.IsNullOrEmpty(parent))
                {
                    if (++depth >= parts.Length || !parents.TryGetValue(parent, out parent))
                        throw new InvalidOperationException("Invalid body part ancestry: " + part.Id);
                }
            }
            var socketIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var socket in sockets)
            {
                if (string.IsNullOrWhiteSpace(socket.Id) || !socketIds.Add(socket.Id) ||
                    string.IsNullOrWhiteSpace(socket.PartId) || !parents.ContainsKey(socket.PartId))
                    throw new InvalidOperationException("Invalid or duplicate body socket: " + socket.Id);
            }
        }

        private static bool FiniteNonnegative(float value) => float.IsFinite(value) && value >= 0;
    }
}
