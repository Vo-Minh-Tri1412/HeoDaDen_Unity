using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    // One reusable presentation voice. The host owns the foot-contact event and voice selection.
    public sealed class MeadowFootContactVfx : MonoBehaviour
    {
        private static readonly int PhaseId = Shader.PropertyToID("_Phase");

        [SerializeField] private MeshRenderer graphic;
        [SerializeField, Min(0.01f)] private float duration = 0.22f;
        [SerializeField, Min(0f)] private float groundClearance = 0.025f;

        private MaterialPropertyBlock properties;
        private float elapsed;

        private void Awake() => properties = new MaterialPropertyBlock();

        public void Play(Vector3 point, Vector3 normal)
        {
            transform.SetPositionAndRotation(point + normal * groundClearance,
                Quaternion.FromToRotation(Vector3.back, normal));
            elapsed = 0;
            SetPhase(0);
            graphic.enabled = true;
            enabled = true;
        }

        public void Stop() => enabled = false;

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                Stop();
                return;
            }

            SetPhase(elapsed / duration);
        }

        private void OnDisable() => graphic.enabled = false;

        private void SetPhase(float phase)
        {
            properties.SetFloat(PhaseId, phase);
            graphic.SetPropertyBlock(properties);
        }
    }
}
