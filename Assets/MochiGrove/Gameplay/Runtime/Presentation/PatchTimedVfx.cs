using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    /// <summary>Drives pop-in scaling, material _Fade fade-out, and pooled/destroy lifecycle for transient Patch impact VFX.</summary>
    public sealed class PatchTimedVfx : MonoBehaviour
    {
        private static readonly int FadeId = Shader.PropertyToID("_Fade");

        [SerializeField, Min(0.2f)] private float lifetimeSeconds = 2.0f;
        [SerializeField, Min(0.01f)] private float popInSeconds = 0.14f;
        [SerializeField, Min(0.05f)] private float fadeOutSeconds = 0.65f;

        private MeshRenderer[] renderers;
        private Light[] lights;
        private ParticleSystem[] particleSystems;
        private float[] baseLightIntensities;
        private Transform eruptChild;
        private Vector3 eruptBaseScale = Vector3.one;
        private Transform shockwaveChild;
        private Vector3 shockBaseScale = Vector3.one;
        private MaterialPropertyBlock block;
        private Vector3 targetScale = Vector3.one;
        private Action<PatchTimedVfx> onComplete;
        private bool initialized;
        private float age;

        public float LifetimeSeconds => lifetimeSeconds;

        public void Configure(float lifetime, float popIn = 0.14f, float fadeOut = 0.65f)
        {
            lifetimeSeconds = Mathf.Max(0.2f, lifetime);
            popInSeconds = Mathf.Max(0.01f, popIn);
            fadeOutSeconds = Mathf.Clamp(fadeOut, 0.05f, lifetimeSeconds * 0.9f);
        }

        private void Awake() => EnsureInitialized();

        private void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            targetScale = transform.localScale;
            renderers = GetComponentsInChildren<MeshRenderer>(true);
            lights = GetComponentsInChildren<Light>(true);
            particleSystems = GetComponentsInChildren<ParticleSystem>(true);
            baseLightIntensities = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++)
                baseLightIntensities[i] = lights[i] ? lights[i].intensity : 0f;
            eruptChild = transform.Find("PatchEruptCluster");
            if (eruptChild)
            {
                eruptBaseScale = eruptChild.localScale;
                eruptChild.localScale = new Vector3(eruptBaseScale.x, eruptBaseScale.y * 0.05f, eruptBaseScale.z);
            }
            shockwaveChild = transform.Find("PatchShockwave");
            if (shockwaveChild)
            {
                shockBaseScale = shockwaveChild.localScale;
                shockwaveChild.localScale = shockBaseScale * 0.35f;
            }
            block = new MaterialPropertyBlock();
            ApplyPopScale(0f);
            ApplyFade(1f);
        }

        public void SetPoolCallback(Action<PatchTimedVfx> completeCallback) => onComplete = completeCallback;

        public void Restart(Vector3 pos, Quaternion rot)
        {
            EnsureInitialized();
            age = 0f;
            transform.SetPositionAndRotation(pos, rot);
            if (eruptChild)
                eruptChild.localScale = new Vector3(eruptBaseScale.x, eruptBaseScale.y * 0.05f, eruptBaseScale.z);
            if (shockwaveChild)
                shockwaveChild.localScale = shockBaseScale * 0.35f;
            ApplyPopScale(0f);
            ApplyFade(1f);
            gameObject.SetActive(true);
            if (particleSystems != null)
            {
                for (int i = 0; i < particleSystems.Length; i++)
                {
                    var ps = particleSystems[i];
                    if (!ps) continue;
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.Play(true);
                }
            }
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= lifetimeSeconds)
            {
                if (onComplete != null)
                {
                    gameObject.SetActive(false);
                    onComplete(this);
                }
                else
                {
                    Destroy(gameObject);
                }
                return;
            }

            if (age <= popInSeconds)
            {
                ApplyPopScale(Mathf.Clamp01(age / popInSeconds));
            }
            else
            {
                transform.localScale = targetScale;
            }

            if (eruptChild)
            {
                float remaining = lifetimeSeconds - age;
                if (age < 0.20f)
                {
                    float r = Mathf.Clamp01(age / 0.20f);
                    float easeBack = 1f + 2.1f * Mathf.Pow(r - 1f, 3f) + 1.1f * Mathf.Pow(r - 1f, 2f);
                    eruptChild.localScale = new Vector3(eruptBaseScale.x, eruptBaseScale.y * Mathf.Max(0.05f, easeBack), eruptBaseScale.z);
                }
                else if (remaining < fadeOutSeconds)
                {
                    float crumble = Mathf.Clamp01(remaining / fadeOutSeconds);
                    eruptChild.localScale = new Vector3(
                        eruptBaseScale.x * Mathf.Lerp(0.55f, 1f, crumble),
                        eruptBaseScale.y * Mathf.Lerp(0.05f, 1f, crumble * crumble),
                        eruptBaseScale.z * Mathf.Lerp(0.55f, 1f, crumble));
                }
                else
                {
                    eruptChild.localScale = eruptBaseScale;
                }
            }

            if (shockwaveChild)
            {
                float swT = Mathf.Clamp01(age / 0.55f);
                float swEase = 1f - Mathf.Pow(1f - swT, 3f);
                shockwaveChild.localScale = shockBaseScale * Mathf.Lerp(0.35f, 2.85f, swEase);
                if (shockwaveChild.TryGetComponent<MeshRenderer>(out var swR) && block != null)
                {
                    swR.GetPropertyBlock(block);
                    block.SetFloat(FadeId, 1f - swT);
                    swR.SetPropertyBlock(block);
                }
            }

            float rem = lifetimeSeconds - age;
            if (rem < fadeOutSeconds)
                ApplyFade(Mathf.Clamp01(rem / fadeOutSeconds));
        }

        private void ApplyPopScale(float t)
        {
            float ease = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            transform.localScale = targetScale * Mathf.Lerp(0.35f, 1f, ease);
        }

        private void ApplyFade(float fade)
        {
            if (lights != null)
            {
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i]) lights[i].intensity = baseLightIntensities[i] * fade;
                }
            }
            if (renderers == null || block == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (!r) continue;
                r.GetPropertyBlock(block);
                block.SetFloat(FadeId, fade);
                r.SetPropertyBlock(block);
            }
        }
    }
}
