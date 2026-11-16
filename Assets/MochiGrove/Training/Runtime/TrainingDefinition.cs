using System;
using MochiGrove.Gameplay.Runtime.Actor;
using UnityEngine;
namespace MochiGrove.Training.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Training/Training Definition")]
    public sealed class TrainingDefinition : ScriptableObject
    {
        [SerializeField] private string trainingId = "meadow-free-training-v1";
        [SerializeField] private Vector2 siteXZ = new Vector2(200, -1300);
        [SerializeField] private TrainingAreaView areaPrefab;
        [SerializeField] private GameplayActor playerPrefab;
        [SerializeField] private TrainingDummy dummyPrefab;
        [SerializeField, Min(1)] private float readinessTimeout = 120;
        public string Id => trainingId;
        public Vector2 SiteXZ => siteXZ;
        public TrainingAreaView Area => areaPrefab;
        public GameplayActor Player => playerPrefab;
        public TrainingDummy Dummy => dummyPrefab;
        public float ReadinessTimeout => readinessTimeout;
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(trainingId) || !float.IsFinite(siteXZ.x) || !float.IsFinite(siteXZ.y) ||
                areaPrefab == null || playerPrefab == null || dummyPrefab == null || !float.IsFinite(readinessTimeout) || readinessTimeout <= 0)
                throw new InvalidOperationException("Training content/bindings are incomplete.");
            areaPrefab.Validate(); playerPrefab.ValidateAuthoring(); dummyPrefab.Validate();
        }
    }
}
