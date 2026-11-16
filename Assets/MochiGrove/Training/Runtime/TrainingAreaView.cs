using System;
using UnityEngine;
namespace MochiGrove.Training.Runtime
{
    public sealed class TrainingAreaView : MonoBehaviour
    {
        [SerializeField] private Transform playerSpawn;
        [SerializeField] private Transform dummySpawn;
        [SerializeField] private Transform actors;
        [SerializeField] private Transform projectiles;
        [SerializeField] private Transform inactiveStaging;
        [SerializeField] private Vector2 boundsMetres = new Vector2(80, 80);
        public Transform PlayerSpawn => playerSpawn;
        public Transform DummySpawn => dummySpawn;
        public Transform Actors => actors;
        public Transform Projectiles => projectiles;
        public Transform Staging => inactiveStaging;
        public void Validate()
        {
            if (playerSpawn == null || dummySpawn == null || actors == null || projectiles == null || inactiveStaging == null ||
                inactiveStaging.gameObject.activeSelf || boundsMetres.x <= 0 || boundsMetres.y <= 0 ||
                Vector3.Distance(playerSpawn.localPosition, dummySpawn.localPosition) < 2)
                throw new InvalidOperationException("Area requires separated spawns, runtime roots, inactive staging and positive bounds.");
        }
        public bool Contains(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= boundsMetres.x * 0.5f && Mathf.Abs(local.z) <= boundsMetres.y * 0.5f && local.y >= -5;
        }
    }
}
