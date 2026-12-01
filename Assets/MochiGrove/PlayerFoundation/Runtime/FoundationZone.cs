using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class FoundationZone : MonoBehaviour
    {
        [SerializeField] private bool shelter;
        [SerializeField, Range(0, 100)] private float exposure;
        private BoxCollider volume;
        public bool Shelter => shelter;
        public float Exposure => exposure;

        private void Awake()
        {
            volume = GetComponent<BoxCollider>();
            if (!volume.isTrigger) throw new System.InvalidOperationException("Foundation climate zone requires a trigger.");
        }

        public bool Contains(Vector3 point)
        {
            if (!isActiveAndEnabled || !volume) return false;
            var offset = transform.InverseTransformPoint(point) - volume.center;
            var half = volume.size * .5f;
            return Mathf.Abs(offset.x) <= half.x && Mathf.Abs(offset.y) <= half.y && Mathf.Abs(offset.z) <= half.z;
        }
    }
}
