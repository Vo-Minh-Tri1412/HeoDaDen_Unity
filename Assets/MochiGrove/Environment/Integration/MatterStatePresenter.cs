using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    /// <summary>Applies material tinting and pooled VFX transitions for a ReactiveMatter instance.</summary>
    internal sealed class MatterStatePresenter
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly ReactiveMatter matter;
        private readonly ReactiveVfxPool vfxPool;
        private readonly bool sharedFirePresentation;
        private readonly Renderer[] renderers;
        private readonly MaterialPropertyBlock block = new();
        private GameObject persistentVfx;
        private MatterState lastState = (MatterState)(-1);

        internal MatterStatePresenter(ReactiveMatter owner, ReactiveVfxPool pool, bool sharedFirePresentation)
        {
            matter = owner;
            vfxPool = pool;
            this.sharedFirePresentation = sharedFirePresentation;
            var root = owner.VisualRoot ? owner.VisualRoot : owner.transform;
            renderers = root.GetComponentsInChildren<Renderer>(true);
        }

        internal void Apply(MatterState state)
        {
            if (state == lastState) return;
            MatterState previous = lastState;
            lastState = state;

            if (persistentVfx)
            {
                vfxPool?.Return(persistentVfx);
                persistentVfx = null;
            }

            var profile = matter.Profile;
            StateVisual visual = default;
            bool hasVisual = profile && profile.TryGetVisual(state, out visual);

            if (state == MatterState.Charred && profile && profile.ConsumedOnBurn)
            {
                if (matter.VisualRoot) matter.VisualRoot.gameObject.SetActive(false);
                if (matter.VolumeCollider) matter.VolumeCollider.enabled = false;
                if (matter.RuntimeBody) matter.RuntimeBody.enabled = false;
            }
            else if (state == MatterState.Melted)
            {
                if (matter.VolumeCollider) matter.VolumeCollider.enabled = false;
                if (matter.RuntimeBody) matter.RuntimeBody.enabled = false;
                foreach (var renderer in renderers)
                    if (renderer) renderer.enabled = false;
            }
            else if (previous == MatterState.Charred && state == MatterState.Normal)
            {
                if (matter.VisualRoot) matter.VisualRoot.gameObject.SetActive(true);
                if (matter.VolumeCollider) matter.VolumeCollider.enabled = true;
            }

            Color tint = hasVisual && visual.tint.a > 0.001f ? visual.tint : Color.white;
            ApplyTint(state == MatterState.Normal ? Color.white : tint, clear: state == MatterState.Normal && tint == Color.white);

            bool sharedEffect = sharedFirePresentation && state is MatterState.Burning or MatterState.Charred or MatterState.Melted;
            if (!sharedEffect && hasVisual && visual.vfxPrefab && vfxPool != null)
            {
                Transform anchor = matter.EffectAnchor ? matter.EffectAnchor : matter.transform;
                Vector3 pos = matter.ContactPoint ?? anchor.position;
                Vector3 scale = visual.vfxScale.sqrMagnitude > 0.0001f ? visual.vfxScale : anchor.localScale;
                if (visual.persistentVfx)
                {
                    persistentVfx = vfxPool.Rent(visual.vfxPrefab, anchor, pos, Quaternion.identity, scale, 0f);
                }
                else
                {
                    vfxPool.Rent(visual.vfxPrefab, null, pos, Quaternion.identity, scale, 2.2f);
                }
            }
        }

        private void ApplyTint(Color tint, bool clear)
        {
            if (renderers == null) return;
            for (int r = 0; r < renderers.Length; r++)
            {
                var renderer = renderers[r];
                if (!renderer) continue;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var mat = materials[i];
                    if (!mat) continue;
                    int prop = mat.HasProperty(BaseColorId) ? BaseColorId : mat.HasProperty(ColorId) ? ColorId : -1;
                    if (prop < 0) continue;
                    renderer.GetPropertyBlock(block, i);
                    if (clear) block.Clear();
                    else block.SetColor(prop, mat.GetColor(prop) * tint);
                    renderer.SetPropertyBlock(block, i);
                }
            }
        }

        internal void Cleanup()
        {
            if (persistentVfx)
            {
                vfxPool?.Return(persistentVfx);
                persistentVfx = null;
            }
            if (lastState == MatterState.Normal || lastState == (MatterState)(-1)) return;
            ApplyTint(Color.white, clear: true);
            lastState = MatterState.Normal;
        }
    }
}
