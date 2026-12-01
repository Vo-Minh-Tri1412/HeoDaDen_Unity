using System;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [DisallowMultipleComponent]
    public sealed class WorldEnvironmentBinding : MonoBehaviour
    {
        public EnvironmentWorldHost Owner { get; private set; }
        internal void Claim(EnvironmentWorldHost owner)
        {
            if (Owner != null && Owner != owner) throw new InvalidOperationException("This world already has an environment owner. Borrow its services instead of creating parallel state.");
            Owner = owner;
        }
        internal void Release(EnvironmentWorldHost owner) { if (Owner == owner) Owner = null; }
        private void OnDisable() { if (Owner != null) Owner.Dispose(); }
    }
}
