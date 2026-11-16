using System;
using UnityEngine;

namespace MochiGrove.Training.Editor
{
    [Serializable]
    public sealed class TrainingModelReport
    {
        [SerializeField] private string sourceHash;
        [SerializeField] private int meshCount;
        [SerializeField] private int boneCount;
        [SerializeField] private string[] clips;
        [SerializeField] private float sampledWalkRotationDegrees;
        public TrainingModelReport(string hash, int meshes, int bones, string[] clipNames, float rotation)
        { sourceHash = hash; meshCount = meshes; boneCount = bones; clips = clipNames; sampledWalkRotationDegrees = rotation; }
    }
}
