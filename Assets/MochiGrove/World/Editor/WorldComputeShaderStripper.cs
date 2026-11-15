using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    public sealed class WorldComputeShaderStripper : IPreprocessComputeShaders
    {
        public int callbackOrder => 0;

        public void OnProcessComputeShader(ComputeShader shader, string kernelName, IList<ShaderCompilerData> data)
        {
            if (!SessionState.GetBool(WorldPlayerBuild.BuildSessionKey, false) ||
                !AssetDatabase.GetAssetPath(shader).StartsWith("Packages/com.unity.ai.inference/", StringComparison.Ordinal)) return;
            // The build owner verified that no model is reachable from the world scenes.
            // This policy is scoped to its build call; Editor inference and other builds are unaffected.
            WorldPlayerBuild.ExcludedInferenceKernels++;
            data.Clear();
        }
    }
}
