using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Damage
{
    [RequireComponent(typeof(Collider))]
    public sealed class Hurtbox : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour receiver;
        public IDamageReceiver Receiver => receiver != null ? receiver as IDamageReceiver : null;
        public void Bind(MonoBehaviour target) { receiver = target; Validate(); }
        public void Validate()
        {
            if (Receiver == null) throw new InvalidOperationException("Hurtbox requires a bound IDamageReceiver component.");
        }
        private void Awake() => Validate();
    }
}
