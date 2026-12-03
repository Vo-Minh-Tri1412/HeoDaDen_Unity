using System;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.PlayerFoundation.Runtime.Burst;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>How a spell leaves the caster. Results come from the element's influences, never from the method.</summary>
    public enum CastDelivery
    {
        /// <summary>Hold the draw input and trace a stroke (handled by the actor's drawing interaction).</summary>
        Drawn,
        /// <summary>Aim and release along the camera ray (handled by the actor).</summary>
        Aimed,
        /// <summary>Apply the element's influences at the aimed point for a duration.</summary>
        Placed,
        /// <summary>Apply continuously at the aimed point while the trigger is held; costs mana per second.</summary>
        Channelled,
        /// <summary>Release an effect centered on the caster.</summary>
        Burst
    }

    /// <summary>
    /// One way to cast, shared by every element (draw, aim, place, channel ...). New combos are new assets: give a
    /// delivery and an input binding (any Input System binding or composite, e.g. Shift+Q). Cost model:
    /// base + per-metre of stroke (drawn/aimed) or per-second (channelled).
    /// </summary>
    [CreateAssetMenu(menuName = "MochiGrove/Magic/Cast Method")]
    public sealed class CastMethod : ScriptableObject
    {
        [SerializeField] private string id = "draw";
        [SerializeField] private string displayName = "Draw";
        [SerializeField] private CastDelivery delivery;
        [Tooltip("Trigger for Placed/Channelled methods. Drawn and Aimed use the gameplay draw/aim/attack bindings.")]
        [SerializeField] private InputAction trigger = new("Cast", InputActionType.Button);
        [SerializeField, Min(0)] private float baseMana = 8;
        [SerializeField, Min(0)] private float manaPerMetre = .4f;
        [SerializeField, Min(0)] private float manaPerSecond = 6;
        [SerializeField, Min(0)] private float cooldownSeconds = .75f;
        [SerializeField, Min(.5f)] private float range = 24;
        [SerializeField, Min(.2f)] private float radius = 2.5f;
        [SerializeField, Min(.1f)] private float seconds = 4;

        [SerializeField] private BurstMethodSettings burst;

        public BurstMethodSettings BurstSettings => burst;
        public string Id => id;
        public string DisplayName => displayName;
        public CastDelivery Delivery => delivery;
        public InputAction Trigger => trigger;
        public float BaseMana => baseMana;
        public float ManaPerMetre => manaPerMetre;
        public float ManaPerSecond => manaPerSecond;
        public int CooldownTicks => Mathf.RoundToInt(cooldownSeconds * SimulationClock.TicksPerSecond);
        public float Range => range;
        public float Radius => radius;
        public float Seconds => seconds;
        internal bool HasValidBurstSettings => BurstId.Valid(id) && !string.IsNullOrWhiteSpace(displayName) &&
            float.IsFinite(cooldownSeconds) && cooldownSeconds is >= 0 and <= 600 &&
            burst != null && burst.IsValid(baseMana, manaPerMetre);

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName) || !Enum.IsDefined(typeof(CastDelivery), delivery) ||
                !float.IsFinite(baseMana) || !float.IsFinite(manaPerMetre) || !float.IsFinite(manaPerSecond) ||
                !float.IsFinite(cooldownSeconds) || cooldownSeconds < 0 || cooldownSeconds > 600 ||
                !(range > 0) || !(radius > 0) || !(seconds > 0) ||
                (delivery is CastDelivery.Placed or CastDelivery.Channelled) && (trigger == null || trigger.bindings.Count == 0))
                throw new InvalidOperationException("Invalid cast method: " + name);
            if (delivery == CastDelivery.Burst && !HasValidBurstSettings)
                throw new InvalidOperationException("Invalid Burst method: " + name);
        }
    }
}
