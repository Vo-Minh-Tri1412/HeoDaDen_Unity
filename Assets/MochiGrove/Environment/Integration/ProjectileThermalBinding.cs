using System;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [Serializable]
    public sealed class ProjectileThermalBinding
    {
        [SerializeField] private string abilityId;
        [SerializeField] private ThermalSourceProfile source;
        public string AbilityId => abilityId;
        public ThermalSourceSnapshot Snapshot()
        {
            if (string.IsNullOrWhiteSpace(abilityId) || source == null) throw new InvalidOperationException("Projectile influence requires an explicit ability ID and source profile.");
            return source.Snapshot();
        }
    }
}
