using System;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace MochiGrove.Training.Editor
{
    [InitializeOnLoad]
    public static class TrainingProjectSetup
    {
        private const string PendingKey = "MochiGrove.Training.InstallingPackages";
        private const string DeadlineKey = "MochiGrove.Training.PackageDeadline";
        private static AddAndRemoveRequest request;

        static TrainingProjectSetup()
        {
            if (SessionState.GetBool(PendingKey, false)) EditorApplication.update += Poll;
        }

        public static void InstallDependencies()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run this installer as a dedicated batch command.");
            if (SessionState.GetBool(PendingKey, false)) throw new InvalidOperationException("Package install already in progress.");
            SessionState.SetBool(PendingKey, true);
            SessionState.SetFloat(DeadlineKey, (float)EditorApplication.timeSinceStartup + 600);
            // Unity 6000.6 ships Cinemachine as a Core package; its supported version is 6.6.0.
            request = Client.AddAndRemove(new[] { "com.unity.cinemachine@6.6.0", "com.unity.cloud.gltfast@6.21.0" });
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup > SessionState.GetFloat(DeadlineKey, 0))
            { Finish(2, "Timed out resolving training dependencies."); return; }
            if (request != null && !request.IsCompleted) return;
            if (request != null && request.Status == StatusCode.Failure)
            { Finish(1, request.Error?.message); return; }
            bool camera = false, gltf = false;
            foreach (var package in UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages())
            {
                if (package.name == "com.unity.cinemachine" && package.version == "6.6.0") camera = true;
                if (package.name == "com.unity.cloud.gltfast" && package.version == "6.21.0") gltf = true;
            }
            if (camera && gltf) Finish(0, "Resolved Cinemachine Core 6.6.0 and glTFast 6.21.0. Separate compile/import validation is still required.");
        }

        private static void Finish(int code, string message)
        {
            SessionState.SetBool(PendingKey, false);
            EditorApplication.update -= Poll;
            if (code == 0) Debug.Log("[TrainingSetup] " + message);
            else Debug.LogError("[TrainingSetup] " + message);
            EditorApplication.Exit(code);
        }
    }
}
