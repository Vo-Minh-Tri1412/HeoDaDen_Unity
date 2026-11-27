using MochiGrove.Environment.Integration;
using UnityEngine;

namespace MochiGrove.Environment.Editor
{
    public sealed class EnvironmentFixtureSet
    {
        public Transform Root { get; set; }
        public EnvironmentBody Water { get; set; }
        public EnvironmentThermalEmitter Heat { get; set; }
        public EnvironmentThermalEmitter Cold { get; set; }
        public EnvironmentDamagePolicy Damage { get; set; }
    }
}
