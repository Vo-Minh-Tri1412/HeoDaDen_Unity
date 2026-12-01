using System;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    // Phase is authoritative in ThermalWorld. This component exposes the resulting support.
    public sealed class ThermalSupportTile : MonoBehaviour
    {
        [SerializeField] private EnvironmentBody water;
        [SerializeField] private BoxCollider deck;
        [SerializeField] private Renderer ice;
        [SerializeField, Range(0, 1)] private float minimumSolidFraction = .85f;
        private float solidFraction;
        private bool bound;

        public EnvironmentBody WaterBody => water;
        public bool SupportsLoad(float requiredSolidFraction) => deck.enabled && solidFraction >= requiredSolidFraction;

        public void ConfigureRuntime(EnvironmentBody waterBody, BoxCollider solidDeck, Renderer iceRenderer, float minSolid)
        {
            water = waterBody;
            deck = solidDeck;
            ice = iceRenderer;
            minimumSolidFraction = minSolid;
        }

        public void Bind(EnvironmentWorldHost environment, Guid id)
        {
            if (bound) return;
            if (!water || !deck || !ice || !float.IsFinite(minimumSolidFraction) || minimumSolidFraction <= 0 ||
                minimumSolidFraction > 1)
                throw new InvalidOperationException("An ice tile requires surface bindings and a support threshold.");
            deck.enabled = ice.enabled = false;
            environment.BindHierarchy(transform, id);
            bound = true;
        }

        public void ReadPhase(EnvironmentWorldHost environment)
        {
            solidFraction = environment.TryReadBody(water, out var sample) && sample.Active &&
                sample.Phase != ThermalPhase.NoTransition ? (float)(1 - sample.LiquidFraction) : 0;
            bool solid = solidFraction >= minimumSolidFraction;
            if (deck.enabled != solid) deck.enabled = ice.enabled = solid;
        }

        public bool Supports(Vector3 worldPoint, float requiredSolidFraction)
        {
            if (!SupportsLoad(requiredSolidFraction)) return false;
            Vector3 local = deck.transform.InverseTransformPoint(worldPoint) - deck.center;
            return Mathf.Abs(local.x) <= deck.size.x * .5f + .001f && Mathf.Abs(local.z) <= deck.size.z * .5f + .001f;
        }

        public bool TrySurface(Vector3 point, out RaycastHit hit)
        {
            hit = default;
            return Supports(point, 0) && deck.Raycast(new Ray(new Vector3(point.x, deck.bounds.max.y + 1, point.z), Vector3.down),
                out hit, 2);
        }
    }
}
