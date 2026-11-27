using System;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.Environment.Editor
{
    public static class EnvironmentReadabilityPrefabs
    {
        public static void Apply()
        {
            var ability = EnvironmentAssetFiles.CreateOnce(EnvironmentReadabilityAssets.Root + "/IceAbility.asset", () =>
                UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<ProjectileAbilityDefinition>("Assets/MochiGrove/Training/Authoring/IceAbility.asset")));
            EnvironmentAssetFiles.Reference(ability, "visualPrefab", EnvironmentReadabilityAssets.Projectile());
            string path = EnvironmentAssetFiles.Root + "/Prefabs/Player.prefab";
            var player = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var actor = player.GetComponent<GameplayActor>();
                EnvironmentAssetFiles.Reference(actor, "projectile", ability);
                var impact = player.GetComponent<ProjectileImpactPresentation>(); if (impact == null) impact = player.AddComponent<ProjectileImpactPresentation>();
                var emitter = player.transform.Find("FrostImpact");
                if (emitter == null) { emitter = new GameObject("FrostImpact").transform; emitter.SetParent(player.transform, false); }
                var particles = emitter.GetComponent<ParticleSystem>(); if (particles == null) particles = emitter.gameObject.AddComponent<ParticleSystem>();
                ConfigureParticles(particles);
                EnvironmentAssetFiles.Reference(impact, "particles", particles); EnvironmentAssetFiles.Reference(actor, "projectileImpact", impact);
                var interaction = player.GetComponent<DrawnAbilityInteraction>(); if (interaction == null) interaction = player.GetComponentInChildren<DrawnAbilityInteraction>(true);
                if (interaction == null) throw new InvalidOperationException("Authored draw interaction missing.");
                var fields = new SerializedObject(interaction);
                var clear = (LineRenderer)fields.FindProperty("clearLine").objectReferenceValue;
                var blocked = (LineRenderer)fields.FindProperty("blockedLine").objectReferenceValue;
                clear.sharedMaterial = EnvironmentReadabilityAssets.Load("PreviewClear"); blocked.sharedMaterial = EnvironmentReadabilityAssets.Load("PreviewBlocked");
                clear.startWidth = clear.endWidth = blocked.startWidth = blocked.endWidth = 0.075f;
                PrefabUtility.SaveAsPrefabAsset(player, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
            SurfacePrefabs(); AssetDatabase.SaveAssets();
        }
        private static void ConfigureParticles(ParticleSystem particles)
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main; main.loop = false; main.playOnAwake = false; main.duration = 1;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.9f); main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.23f); main.startColor = new Color(0.7f, 0.95f, 1);
            main.gravityModifier = 0.4f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 384;
            var emission = particles.emission; emission.enabled = false;
            var shape = particles.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.12f;
            var size = particles.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
            var renderer = particles.GetComponent<ParticleSystemRenderer>(); renderer.renderMode = ParticleSystemRenderMode.Mesh;
            var primitive = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            try { renderer.mesh = primitive.GetComponent<MeshFilter>().sharedMesh; }
            finally { UnityEngine.Object.DestroyImmediate(primitive); }
            renderer.sharedMaterial = EnvironmentReadabilityAssets.Load("FrostBurst"); renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        }
        private static void SurfacePrefabs()
        {
            string areaPath = EnvironmentAssetFiles.Root + "/Prefabs/Area.prefab"; var area = PrefabUtility.LoadPrefabContents(areaPath);
            try
            {
                foreach (var renderer in area.GetComponentsInChildren<Renderer>(true))
                {
                    string surface = renderer.name == "PracticeObstruction" ? "Rock" : "Wood";
                    renderer.sharedMaterial = EnvironmentReadabilityAssets.Load(surface);
                }
                PrefabUtility.SaveAsPrefabAsset(area, areaPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(area); }
            string dummyPath = EnvironmentAssetFiles.Root + "/Prefabs/Dummy.prefab"; var dummy = PrefabUtility.LoadPrefabContents(dummyPath);
            try
            {
                foreach (var renderer in dummy.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = EnvironmentReadabilityAssets.Load("Wood");
                PrefabUtility.SaveAsPrefabAsset(dummy, dummyPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(dummy); }
        }
    }
}
