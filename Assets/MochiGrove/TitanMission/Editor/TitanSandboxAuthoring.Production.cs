using System;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.PlayerAvatar.Runtime;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Integration;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Integration;
using MochiGrove.World.Runtime;
using MochiGrove.World.Runtime.EnvironmentCorridor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private const string Corridor = "Assets/MochiGrove/World/BlueCorridor";
        private const string FireAbilityId = "fire-bolt-v1";
        private const string PatchEffectsMatDir = "Assets/ThirdParty/Patch/PatchEffects/Materials";

        public static void IntegrateProductionRoute()
        {
            ConfigureReactiveWorld();
            var scene = EditorSceneManager.OpenScene(SandboxScene, OpenSceneMode.Single);
            var host = scene.GetRootGameObjects().Select(root => root.GetComponent<TitanMissionHost>()).Single(item => item);
            var world = scene.GetRootGameObjects().Select(root => root.GetComponent<WorldStreamer>()).Single(item => item);
            var field = host.GetComponent<TitanV004Field>();
            var pointer = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<InputSystemUIInputModule>(true)).Single();
            Set(host, "foundationUiInput", pointer);
            ConfigureEquipment(scene, host);
            ConfigureFire(host);
            ConfigureElementMagic(host);
            ConfigureBurningPresentation();
            ConfigureCargoPresentation();
            ConfigurePatchEnvironment(host);
            if (!world.gameObject.TryGetComponent<CorridorPresentation>(out var land))
                land = world.gameObject.AddComponent<CorridorPresentation>();
            land.Configure(world, new[]
            {
                CorridorCell(4, 4, "Baked/Corridor 4_4.prefab"),
                CorridorCell(4, 5, "Baked/Corridor 4_5.prefab"),
                CorridorCell(4, 6, "Baked/Corridor 4_6.prefab"),
                CorridorCell(5, 6, "Baked/Corridor 5_6.prefab")
            }, world.transform);
            var forest = world.transform.Find("Timberline")?.GetComponent<CorridorPresentation>();
            if (!forest)
            {
                var node = new GameObject("Timberline");
                node.transform.SetParent(world.transform, false);
                forest = node.AddComponent<CorridorPresentation>();
            }
            forest.Configure(world, new[]
            {
                CorridorCell(4, 5, "Timberline/Timberline 4_5.prefab"),
                CorridorCell(4, 6, "Timberline/Timberline 4_6.prefab")
            }, forest.transform);
            EditorUtility.SetDirty(land);
            EditorUtility.SetDirty(forest);
            Array(field, "landscapes", new Object[] { land, forest });
            ConfigureLighting(host);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the integrated route.");
            AssetDatabase.SaveAssets();
            Debug.Log("[The Blue] Connected corridor/timberline cells, 3-layer lighting, and data-driven reactive matter.");
        }

        private static void ConfigureEquipment(Scene scene, TitanMissionHost host)
        {
            var gameplayCamera = (ThirdPersonView)new SerializedObject(host).FindProperty("view").objectReferenceValue;
            if (!host.TryGetComponent<EquipmentAvatarAdapter>(out var adapter)) adapter = host.gameObject.AddComponent<EquipmentAvatarAdapter>();
            if (!host.TryGetComponent<EquipmentAvatarPreview>(out var preview)) preview = host.gameObject.AddComponent<EquipmentAvatarPreview>();
            if (!host.TryGetComponent<PlayerAvatarView>(out var avatar)) avatar = host.gameObject.AddComponent<PlayerAvatarView>();
            const string sample = "Assets/MochiGrove/PlayerFoundation/Scenes/PlayerFoundation.unity";
            var template = EditorSceneManager.OpenScene(sample, OpenSceneMode.Additive);
            try
            {
                var original = template.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<EquipmentAvatarAdapter>(true)).Single();
                EditorUtility.CopySerialized(original, adapter);
                Set(adapter, "gameplayCamera", gameplayCamera.Camera);
                Set(adapter, "preview", preview);
                Set(adapter, "gameplayView", avatar);
                Set(host, "avatarAdapter", adapter);
            }
            finally
            {
                EditorSceneManager.CloseScene(template, true);
                SceneManager.SetActiveScene(scene);
            }
        }

        private static CorridorCellArt CorridorCell(int x, int z, string asset)
        {
            string path = Corridor + "/" + asset;
            Required<GameObject>(path);
            return new CorridorCellArt(new Vector2Int(x, z), AssetDatabase.AssetPathToGUID(path));
        }

        private static void ConfigureFire(TitanMissionHost host)
        {
            var visual = SaveFireProjectile();
            var contact = SaveFireImpact();
            var ability = EnsureAsset<ProjectileAbilityDefinition>(SandboxContent + "/FireBoltAbility.asset");
            Fields(ability, fields =>
            {
                fields.FindProperty("stableId").stringValue = FireAbilityId;
                fields.FindProperty("visualPrefab").objectReferenceValue = visual;
                fields.FindProperty("impactVisualPrefab").objectReferenceValue = contact;
                fields.FindProperty("damage").floatValue = 18;
                fields.FindProperty("manaCost").floatValue = 12;
                fields.FindProperty("lifetimeSeconds").floatValue = 1.12f;
                fields.FindProperty("speedMetresPerSecond").floatValue = 24;
                fields.FindProperty("suppressDefaultImpactPresentation").boolValue = true;
                fields.FindProperty("allowAimedCast").boolValue = true;
            });

            var fire = EnsureAsset<FoundationSpell>(SandboxContent + "/FireBoltSpell.asset");
            String(fire, "id", FireAbilityId);
            String(fire, "displayName", "Fire");
            String(fire, "description", "Hold RMB and press LMB (or hold Q to draw) to project fire heat and ignite flammable matter.");
            Set(fire, "ability", ability);
            Set(fire, "icon", Required<Sprite>(SandboxContent + "/FireBoltIcon.png"));
            PutOnStarterBar(fire, 6);
            Fields(host, fields => fields.FindProperty("grantNewStarterSpells").boolValue = true);

            var thermal = EnsureAsset<ThermalSourceProfile>(SandboxContent + "/FireBoltHeat.asset");
            Fields(thermal, fields =>
            {
                fields.FindProperty("wattsPerCubicMetre").doubleValue = 1080000;
                fields.FindProperty("influenceRadius").floatValue = 1.8f;
                fields.FindProperty("falloffExponent").floatValue = 1;
                fields.FindProperty("maximumSeconds").doubleValue = 3;
            });
            Fields(host.GetComponent<EnvironmentWorldHost>(), fields =>
            {
                var rows = fields.FindProperty("projectileInfluences");
                int index = 0;
                while (index < rows.arraySize && rows.GetArrayElementAtIndex(index).FindPropertyRelative("abilityId").stringValue != FireAbilityId)
                    index++;
                if (index == rows.arraySize) rows.arraySize++;
                var row = rows.GetArrayElementAtIndex(index);
                row.FindPropertyRelative("abilityId").stringValue = FireAbilityId;
                row.FindPropertyRelative("source").objectReferenceValue = thermal;
                row.FindPropertyRelative("impactExposureSeconds").floatValue = .9f;
            });
        }

        private static void PutOnStarterBar(FoundationSpell spell, int slot)
        {
            var catalog = Required<FoundationCatalog>(SandboxContent + "/Catalog.asset");
            if (!catalog.Spells.Contains(spell))
                Array(catalog, "spells", catalog.Spells.Cast<Object>().Append(spell).ToArray());
            Fields(catalog, fields =>
            {
                var row = fields.FindProperty("starterHotbar").GetArrayElementAtIndex(slot - 1);
                row.FindPropertyRelative("kind").enumValueIndex = (int)HotbarKind.Spell;
                row.FindPropertyRelative("id").stringValue = spell.Id;
            });
        }

        private static GameObject SaveFireProjectile()
        {
            string path = SandboxContent + "/FireBolt.prefab";
            var root = Object.Instantiate(Required<GameObject>(SandboxContent + "/WindGust.prefab"));
            try
            {
                root.name = "FireBolt";
                ClearPatchChildren(root.transform);
                var trail = root.GetComponent<TrailRenderer>();
                trail.startColor = new Color(1f, 0.78f, 0.28f, 1f);
                trail.endColor = new Color(0.92f, 0.20f, 0.02f, 0f);
                trail.startWidth = 0.30f;
                trail.endWidth = 0.02f;
                trail.time = 0.42f;
                var ribbon = EnsureAssetMaterial(SandboxContent + "/FireRibbon.mat", trail.sharedMaterial);
                ribbon.SetColor("_BaseColor", new Color(1f, 0.56f, 0.14f, 1f));
                if (ribbon.HasProperty("_EmissionColor")) ribbon.SetColor("_EmissionColor", new Color(2.6f, 0.72f, 0.14f));
                EditorUtility.SetDirty(ribbon);
                trail.sharedMaterial = ribbon;
                foreach (var part in root.GetComponentsInChildren<Renderer>(true))
                    if (part != trail) part.gameObject.SetActive(false);

                var fireballMat = EnsurePatchMaterial("PatchFireball3DMat", "Custom/Patch/Fireball3D");
                fireballMat.SetColor("_Tint", new Color(1.0f, 0.92f, 0.72f, 1.0f));
                fireballMat.SetFloat("_Intensity", 2.2f);
                fireballMat.SetFloat("_Soot", 0.9f);
                fireballMat.SetFloat("_Fade", 1.0f);
                EditorUtility.SetDirty(fireballMat);
                AttachPatchMeshChild(root.transform, "PatchFireballVol", PrimitiveType.Sphere, fireballMat,
                    Vector3.zero, Vector3.zero, new Vector3(0.68f, 0.68f, 1.25f));

                AttachElementPointLight(root.transform, "PatchFireLight", new Color(1.0f, 0.52f, 0.12f), 6.5f, 2.8f);
                AddElementSparkBurst(root.transform, new Color(1.0f, 0.54f, 0.12f), burst: false, worldSpace: true);
                AddSmokePlume(root.transform);
                return PrefabUtility.SaveAsPrefabAsset(root, path) ?? throw new IOException(path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject SaveFireImpact()
        {
            var root = new GameObject("FireBoltImpact");
            try
            {
                root.layer = 2;
                var timed = root.AddComponent<MochiGrove.Gameplay.Runtime.Presentation.PatchTimedVfx>();
                timed.Configure(2.4f, 0.12f, 0.75f);
                AddElementSparkBurst(root.transform, new Color(1.0f, 0.52f, 0.12f), burst: true, worldSpace: true);
                AttachElementPointLight(root.transform, "PatchImpactLight", new Color(1.0f, 0.46f, 0.10f), 8.5f, 4.8f);

                var decalMat = EnsurePatchMaterial("PatchFireDecal", "Custom/Patch/GroundDecal");
                decalMat.SetColor("_GlowColor", new Color(1.0f, 0.38f, 0.06f, 1.0f));
                decalMat.SetFloat("_CharOpacity", 0.78f);
                decalMat.SetFloat("_CrackIntensity", 2.6f);
                decalMat.SetFloat("_RingIntensity", 1.9f);
                EditorUtility.SetDirty(decalMat);
                AttachPatchMeshChild(root.transform, "PatchImpactDecal", PrimitiveType.Quad, decalMat,
                    new Vector3(0f, 0.04f, 0f), new Vector3(90f, 0f, 0f), new Vector3(3.4f, 3.4f, 1f));

                AttachShockwaveRing(root.transform, "Fire", new Color(1.0f, 0.46f, 0.08f, 1f), new Color(1.0f, 0.92f, 0.52f, 1f));

                var flareMat = EnsurePatchMaterial("PatchFireImpact3D", "Custom/Patch/Fire3D");
                flareMat.SetFloat("_Heat", 1.65f);
                flareMat.SetFloat("_Spread", 1.10f);
                flareMat.SetFloat("_Smoke", 0.95f);
                EditorUtility.SetDirty(flareMat);
                AttachPatchMeshChild(root.transform, "PatchFireVolume", PrimitiveType.Cylinder, flareMat,
                    new Vector3(0f, 0.88f, 0f), Vector3.zero, new Vector3(1.55f, 1.05f, 1.55f));

                return PrefabUtility.SaveAsPrefabAsset(root, SandboxContent + "/FireBoltImpact.prefab") ??
                    throw new IOException("Could not save the fire impact effect.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        public static void ConfigureBurningPresentation()
        {
            EnsureElementVfxPrefabs();
            string path = ObjectContent + "/Burning.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                // Attached fire uses full-height Patch 3D volumetric flame + rising embers (disable legacy sprite blobs).
                foreach (var shape in root.GetComponentsInChildren<MeshRenderer>(true))
                    if (shape.gameObject.name != "PatchFireVolume") shape.gameObject.SetActive(false);
                foreach (var legacyName in new[] { "Fire particles", "Smoke plume" })
                {
                    var legacy = root.transform.Find(legacyName);
                    if (legacy) legacy.gameObject.SetActive(false);
                }

                var fireMat = EnsurePatchMaterial("PatchBurningFire3D", "Custom/Patch/Fire3D");
                fireMat.SetFloat("_Heat", 1.32f);
                fireMat.SetFloat("_Spread", 0.95f);
                fireMat.SetFloat("_Smoke", 0.85f);
                EditorUtility.SetDirty(fireMat);
                AttachPatchMeshChild(root.transform, "PatchFireVolume", PrimitiveType.Cylinder, fireMat,
                    new Vector3(0f, 0.65f, 0f), Vector3.zero, new Vector3(1.0f, 0.68f, 1.0f));

                AddEmberSparks(root.transform, burst: false, worldSpace: true);
                if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new IOException(path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        private static GameObject EnsureParticleVfxPrefab(string name, Color startCol, Color endCol,
            bool burst, float rate, float minSpeed, float maxSpeed, float minSize, float maxSize, float lifetime)
        {
            string path = ObjectContent + "/" + name + ".prefab";
            var root = new GameObject(name);
            try
            {
                root.layer = 2;
                root.transform.localRotation = Quaternion.Euler(-90, 0, 0);
                var ps = root.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = true;
                main.loop = !burst;
                main.duration = burst ? 0.5f : 2.0f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
                main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
                main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = burst ? 28 : 24;
                main.startColor = new ParticleSystem.MinMaxGradient(startCol, endCol);

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.radius = burst ? 0.42f : 0.35f;
                shape.angle = burst ? 65f : 22f;

                var emission = ps.emission;
                emission.rateOverTime = burst ? 0f : rate;
                if (burst) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

                var fade = ps.colorOverLifetime;
                fade.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(startCol, 0f), new GradientColorKey(endCol, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.2f), new GradientAlphaKey(0f, 1f) });
                fade.color = grad;

                string matPath = SandboxContent + "/" + name + "Mat.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!mat)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                    mat.SetFloat("_Surface", 1);
                    mat.SetFloat("_ZWrite", 0);
                    mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.renderQueue = 3000;
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                mat.SetTexture("_BaseMap", Required<Texture2D>(SandboxContent + "/FireParticle.png"));
                mat.SetColor("_BaseColor", Color.white);
                EditorUtility.SetDirty(mat);
                root.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
                return SaveWorldPrefab(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void EnsureElementVfxPrefabs()
        {
            EnsureParticleVfxPrefab("FrostCrystals", new Color(0.75f, 0.93f, 1f, 0.95f), new Color(0.38f, 0.72f, 0.98f, 0.7f),
                burst: true, rate: 0, minSpeed: 0.4f, maxSpeed: 1.8f, minSize: 0.08f, maxSize: 0.22f, lifetime: 0.95f);
            EnsureParticleVfxPrefab("SteamWisps", new Color(0.92f, 0.96f, 0.99f, 0.55f), new Color(0.82f, 0.88f, 0.92f, 0.2f),
                burst: false, rate: 10f, minSpeed: 0.65f, maxSpeed: 1.45f, minSize: 0.28f, maxSize: 0.62f, lifetime: 1.4f);
            EnsureParticleVfxPrefab("SmokePuff", new Color(0.28f, 0.26f, 0.25f, 0.65f), new Color(0.14f, 0.13f, 0.12f, 0.2f),
                burst: true, rate: 0f, minSpeed: 0.5f, maxSpeed: 1.2f, minSize: 0.25f, maxSize: 0.55f, lifetime: 1.3f);
        }

        private static void AddEmberSparks(Transform root, bool burst, bool worldSpace = false)
        {
            var t = root.Find("Ember sparks");
            var node = t ? t.gameObject : new GameObject("Ember sparks");
            node.layer = 2;
            if (!t) node.transform.SetParent(root, false);
            node.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            if (!node.TryGetComponent<ParticleSystem>(out var ps)) ps = node.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = !burst;
            main.duration = burst ? 0.5f : 2.0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 1.05f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.maxParticles = 32;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.25f), new Color(1f, 0.95f, 0.65f));
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = 0.24f;
            shape.angle = burst ? 72f : 28f;
            var emission = ps.emission;
            emission.rateOverTime = burst ? 0f : 14f;
            if (burst) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
            var fireMat = AssetDatabase.LoadAssetAtPath<Material>(SandboxContent + "/FireParticles.mat");
            if (fireMat) node.GetComponent<ParticleSystemRenderer>().sharedMaterial = fireMat;
        }

        private static void AddSmokePlume(Transform root)
        {
            var t = root.Find("Smoke plume");
            var node = t ? t.gameObject : new GameObject("Smoke plume");
            node.layer = 2;
            if (!t) node.transform.SetParent(root, false);
            node.transform.localPosition = Vector3.up * 0.35f;
            node.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            if (!node.TryGetComponent<ParticleSystem>(out var ps)) ps = node.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.duration = 2.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.56f);
            main.maxParticles = 18;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.25f, 0.22f, 0.20f, 0.42f), new Color(0.16f, 0.15f, 0.15f, 0.22f));
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = 0.2f;
            shape.angle = 16f;
            var emission = ps.emission;
            emission.rateOverTime = 7f;
            var smokeMat = AssetDatabase.LoadAssetAtPath<Material>(SandboxContent + "/SmokePuffMat.mat");
            if (smokeMat) node.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMat;
        }

        private static void AddFireParticles(Transform root, bool burst)
        {
            var emitter = root.Find("Fire particles");
            var node = emitter ? emitter.gameObject : new GameObject("Fire particles");
            node.layer = 2;
            if (!emitter) node.transform.SetParent(root, false);
            node.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            if (burst) node.transform.localScale = Vector3.one * 2.5f;
            if (!node.TryGetComponent<ParticleSystem>(out var particles)) particles = node.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = true;
            main.duration = burst ? .4f : 2;
            main.loop = !burst;
            main.startLifetime = burst ? new ParticleSystem.MinMaxCurve(.19f, .37f) : new ParticleSystem.MinMaxCurve(.55f, 1.14f);
            main.startSpeed = burst ? new ParticleSystem.MinMaxCurve(1, 2.5f) : new ParticleSystem.MinMaxCurve(.6f, 1.25f);
            main.startSize = burst ? new ParticleSystem.MinMaxCurve(.05f, .14f) : new ParticleSystem.MinMaxCurve(.09f, .24f);
            main.startSize3D = !burst;
            if (!burst)
            {
                main.startSizeX = new ParticleSystem.MinMaxCurve(.20f, .43f);
                main.startSizeY = new ParticleSystem.MinMaxCurve(.48f, 1.1f);
                main.startRotation = new ParticleSystem.MinMaxCurve(-.24f, .24f);
            }
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = burst ? 36 : 66;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1, .47f, .09f), new Color(1, .86f, .38f));
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = burst ? .32f : .23f;
            shape.angle = burst ? 69 : 18;
            var emission = particles.emission;
            emission.rateOverTime = burst ? 0 : 44;
            if (burst) emission.SetBursts(new[] { new ParticleSystem.Burst(0, 22) });
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0),
                new GradientColorKey(new Color(1, .48f, .15f), .65f), new GradientColorKey(new Color(.7f, .18f, .05f), 1) },
                new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(.86f, .36f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            string materialPath = SandboxContent + "/FireParticles.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                material.SetFloat("_Surface", 1);
                material.SetFloat("_ZWrite", 0);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                material.SetOverrideTag("RenderType", "Transparent");
                material.renderQueue = 3000;
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", Required<Texture2D>(SandboxContent + "/FireParticle.png"));
            material.SetColor("_BaseColor", new Color(1.6f, 1.21f, .78f));
            EditorUtility.SetDirty(material);
            node.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        }

        private static void ConfigureCargoPresentation()
        {
            const string woodPath = SandboxContent + "/Crate timber.mat";
            var baseWood = Required<Material>(ForestArt + "Leaf Blox Wood.mat");
            var wood = EnsureAssetMaterial(woodPath, baseWood);
            wood.color = new Color(.51f, .31f, .20f);
            var rim = EnsureAssetMaterial(SandboxContent + "/Crate hardware.mat", baseWood);
            rim.color = new Color(.225f, .20f, .18f);
            var marked = EnsureAssetMaterial(SandboxContent + "/Crate seal.mat", baseWood);
            marked.color = new Color(.38f, .68f, .62f);
            EditorUtility.SetDirty(wood);
            EditorUtility.SetDirty(rim);
            EditorUtility.SetDirty(marked);
            DecorateCrate("InfusedCrate", wood, rim, marked);
            DecorateCrate("SupplyCrate", wood, rim, null);
            DecorateCrate("RiverSupplyChest", wood, rim, null);
        }

        private static void DecorateCrate(string name, Material wood, Material rim, Material seal)
        {
            string path = SandboxContent + "/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform surface = root.GetComponentInChildren<MeshRenderer>().transform;
                surface.GetComponent<MeshRenderer>().sharedMaterial = wood;
                if (!surface.Find("Battens"))
                {
                    var battens = new GameObject("Battens").transform;
                    battens.SetParent(surface, false);
                    foreach (float face in new[] { -.505f, .505f })
                    {
                        foreach (float edge in new[] { -.38f, .38f })
                        {
                            Board(battens, new Vector3(edge, 0, face), new Vector3(.10f, 1.03f, .055f), rim);
                            Board(battens, new Vector3(face, 0, edge), new Vector3(.055f, 1.03f, .10f), rim);
                            Board(battens, new Vector3(edge, face, 0), new Vector3(.10f, .055f, 1.03f), rim);
                        }
                        foreach (float level in new[] { -.19f, .18f })
                        {
                            Board(battens, new Vector3(0, level, face), new Vector3(.67f, .017f, .022f), rim);
                            Board(battens, new Vector3(face, level, 0), new Vector3(.022f, .017f, .67f), rim);
                        }
                    }
                    if (seal) Board(battens, new Vector3(0, .54f, 0), new Vector3(.30f, .05f, .27f), seal);
                }
                if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new IOException(path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void Board(Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = "Crate trim";
            piece.layer = 2;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = scale;
            piece.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(piece.GetComponent<Collider>());
        }

        private static Mesh PickUnsFoliageMesh(string fbxPath, out float rootPitchCorrection)
        {
            rootPitchCorrection = 0f;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            Mesh picked = null;
            if (go)
            {
                var mf = go.GetComponentInChildren<MeshFilter>(true);
                if (mf && mf.sharedMesh)
                {
                    rootPitchCorrection = mf.transform.rotation.eulerAngles.x;
                    picked = mf.sharedMesh;
                }
            }
            if (!picked)
            {
                var meshes = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Mesh>()
                    .Where(m => m && m.vertexCount > 0)
                    .OrderBy(m => m.triangles.Length)
                    .ToArray();
                picked = meshes.FirstOrDefault(m => m.triangles.Length / 3 <= 500) ?? meshes.FirstOrDefault();
            }
            if (picked)
            {
                var uvs = picked.uv;
                Vector2 uvMin = uvs != null && uvs.Length > 0 ? uvs[0] : Vector2.zero;
                Vector2 uvMax = uvMin;
                if (uvs != null)
                {
                    for (int i = 1; i < uvs.Length; i++)
                    {
                        uvMin = Vector2.Min(uvMin, uvs[i]);
                        uvMax = Vector2.Max(uvMax, uvs[i]);
                    }
                }
                Debug.Log($"[UNS Mesh] {fbxPath} -> {picked.name} sub={picked.subMeshCount} verts={picked.vertexCount} tris={picked.triangles.Length / 3} uvs={(uvs?.Length ?? 0)} [{uvMin}..{uvMax}] bounds={picked.bounds}");
            }
            return picked;
        }

        private static void ConfigurePatchEnvironment(TitanMissionHost host)
        {
            var sandbox = host.GetComponent<TitanSandbox>();
            if (!sandbox) return;

            var grassMeshAsset = PickUnsFoliageMesh(UnsFolder + "UNS_Grass.fbx", out _);
            var flowerMeshAsset = PickUnsFoliageMesh(UnsFolder + "UNS_Flower.fbx", out _);

            var grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>(UnsFolder + "UNS_Grass.png");
            var grassMat = EnsurePatchMaterial("PatchUnsMeadowGrass", "Custom/MochiGrove/UnsInstancedMeadow");
            if (grassTex) grassMat.SetTexture("_BaseMap", grassTex);
            grassMat.SetColor("_BaseColor", new Color(0.28f, 0.50f, 0.16f, 1f));
            grassMat.SetColor("_TipColor", new Color(0.58f, 0.80f, 0.28f, 1f));
            grassMat.SetColor("_PatchColor", new Color(0.48f, 0.62f, 0.20f, 1f));
            grassMat.SetFloat("_Cutoff", 0.36f);
            grassMat.SetFloat("_PatchAmount", 0.28f);
            grassMat.SetFloat("_BaseShade", 0.48f);
            grassMat.SetFloat("_Translucency", 0.52f);
            grassMat.SetFloat("_CullDistance", 110f);
            if (grassMeshAsset)
            {
                float h = Mathf.Max(0.1f, grassMeshAsset.bounds.size.y);
                grassMat.SetFloat("_MeshMinY", grassMeshAsset.bounds.min.y);
                grassMat.SetFloat("_MeshHeight", h);
                grassMat.SetFloat("_BaseScale", 0.58f / h);
            }
            EditorUtility.SetDirty(grassMat);

            var flowerTex = AssetDatabase.LoadAssetAtPath<Texture2D>(UnsFolder + "UNS_Flower.png");
            var flowerMat = EnsurePatchMaterial("PatchUnsMeadowFlower", "Custom/MochiGrove/UnsInstancedMeadow");
            if (flowerTex) flowerMat.SetTexture("_BaseMap", flowerTex);
            flowerMat.SetColor("_BaseColor", new Color(0.98f, 0.94f, 0.78f, 1f));
            flowerMat.SetColor("_TipColor", new Color(1.0f, 0.98f, 0.90f, 1f));
            flowerMat.SetColor("_PatchColor", new Color(0.92f, 0.84f, 0.62f, 1f));
            flowerMat.SetFloat("_Cutoff", 0.36f);
            flowerMat.SetFloat("_PatchAmount", 0.12f);
            flowerMat.SetFloat("_BaseShade", 0.56f);
            flowerMat.SetFloat("_Translucency", 0.42f);
            flowerMat.SetFloat("_CullDistance", 68f);
            if (flowerMeshAsset)
            {
                float fh = Mathf.Max(0.1f, flowerMeshAsset.bounds.size.y);
                flowerMat.SetFloat("_MeshMinY", flowerMeshAsset.bounds.min.y);
                flowerMat.SetFloat("_MeshHeight", fh);
                flowerMat.SetFloat("_BaseScale", 0.52f / fh);
            }
            EditorUtility.SetDirty(flowerMat);

            var streamer = host.GetComponentInParent<WorldStreamer>() ?? Object.FindFirstObjectByType<WorldStreamer>();
            if (streamer && streamer.Definition)
            {
                var probePt = new Vector2(1144.63f, 3924.31f);
                var g = GroundAt(streamer.Definition, probePt);
                float dx = GroundAt(streamer.Definition, probePt + Vector2.right).y - GroundAt(streamer.Definition, probePt + Vector2.left).y;
                float dz = GroundAt(streamer.Definition, probePt + Vector2.up).y - GroundAt(streamer.Definition, probePt + Vector2.down).y;
                float ny = new Vector3(-dx, 2f, -dz).normalized.y;
                var b = CreateBiomeSampler(streamer.Definition)(probePt);
                Debug.Log($"[Grass Probe @(1144.63, 3924.31)] y={g.y:F2} ny={ny:F3} meadow={b.Meadow:F3} forest={b.Forest:F3} snow={b.Snow:F3} rock={b.Rock:F3}");
            }

            if (!host.TryGetComponent<PatchMeadowGrassRenderer>(out var grass))
                grass = host.gameObject.AddComponent<PatchMeadowGrassRenderer>();
            Set(grass, "grassMesh", grassMeshAsset);
            Set(grass, "grassMaterial", grassMat);
            Set(grass, "flowerMesh", flowerMeshAsset);
            Set(grass, "flowerMaterial", flowerMat);
            Set(sandbox, "meadowGrass", grass);
            EditorUtility.SetDirty(grass);

            if (!host.TryGetComponent<InfinigenGroundScatterRenderer>(out var groundScatter))
                groundScatter = host.gameObject.AddComponent<InfinigenGroundScatterRenderer>();
            Material MakeProxyMat(string name, Color col, float smoothness)
            {
                var shader = Shader.Find("Custom/Infinigen/ProxyInstanced")
                             ?? throw new InvalidOperationException("Missing shader: Custom/Infinigen/ProxyInstanced");
                string dir = "Assets/ThirdParty/InfinigenDistribution/Materials";
                if (!AssetDatabase.IsValidFolder(dir))
                    AssetDatabase.CreateFolder("Assets/ThirdParty/InfinigenDistribution", "Materials");
                string path = dir + "/" + name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                else if (m.shader != shader) { m.shader = shader; }
                m.SetColor("_BaseColor", col);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_CullDistance", 52f);
                EditorUtility.SetDirty(m);
                return m;
            }
            groundScatter.ConfigureLayers(
                InfinigenPlaceholderFactory.EnsurePebbleMesh(),
                MakeProxyMat("ProxyInstancedPebbles", new Color(0.49f, 0.51f, 0.53f, 1f), 0.14f),
                InfinigenPlaceholderFactory.EnsureGroundLeafMesh(),
                MakeProxyMat("ProxyInstancedGroundLeaves", new Color(0.65f, 0.41f, 0.18f, 1f), 0.08f),
                InfinigenPlaceholderFactory.EnsureGroundTwigMesh(),
                MakeProxyMat("ProxyInstancedGroundTwigs", new Color(0.31f, 0.22f, 0.14f, 1f), 0.06f),
                InfinigenPlaceholderFactory.EnsurePineNeedleMesh(),
                MakeProxyMat("ProxyInstancedPineNeedles", new Color(0.56f, 0.30f, 0.14f, 1f), 0.08f));
            Set(sandbox, "groundScatter", groundScatter);
            EditorUtility.SetDirty(groundScatter);

            var fireParticlesMat = AssetDatabase.LoadAssetAtPath<Material>(SandboxContent + "/FireParticles.mat");
            if (fireParticlesMat)
            {
                var pollenMat = EnsureAssetMaterial(SandboxContent + "/AmbientPollenMat.mat", fireParticlesMat);
                pollenMat.SetColor("_BaseColor", new Color(1.0f, 0.94f, 0.72f, 0.55f));
                EditorUtility.SetDirty(pollenMat);
                Set(sandbox, "ambientPollenMaterial", pollenMat);
            }

            // Upgrade campfire fireView from placeholder primitive flame spheres to full-height Patch 3D volumetric fire + ground decal.
            var fireView = (Transform)new SerializedObject(sandbox).FindProperty("fireView").objectReferenceValue;
            if (fireView)
            {
                foreach (var childName in new[] { "Flame", "Flame core", "Fire particles", "Smoke plume" })
                {
                    var oldFlame = fireView.Find(childName);
                    if (oldFlame) oldFlame.gameObject.SetActive(false);
                }

                var campFireMat = EnsurePatchMaterial("PatchCampfire3D", "Custom/Patch/Fire3D");
                campFireMat.SetFloat("_Heat", 1.42f);
                campFireMat.SetFloat("_Spread", 0.95f);
                campFireMat.SetFloat("_Smoke", 0.88f);
                EditorUtility.SetDirty(campFireMat);
                AttachPatchMeshChild(fireView, "PatchFireVolume", PrimitiveType.Cylinder, campFireMat,
                    new Vector3(0f, 0.72f, 0f), Vector3.zero, new Vector3(1.15f, 0.76f, 1.15f));

                var campDecalMat = EnsurePatchMaterial("PatchCampDecal", "Custom/Patch/GroundDecal");
                campDecalMat.SetColor("_GlowColor", new Color(1.0f, 0.42f, 0.08f, 1.0f));
                campDecalMat.SetFloat("_CharOpacity", 0.80f);
                campDecalMat.SetFloat("_CrackIntensity", 2.1f);
                campDecalMat.SetFloat("_RingIntensity", 1.25f);
                EditorUtility.SetDirty(campDecalMat);
                AttachPatchMeshChild(fireView, "PatchCampDecal", PrimitiveType.Quad, campDecalMat,
                    new Vector3(0f, 0.03f, 0f), new Vector3(90f, 0f, 0f), new Vector3(1.85f, 1.85f, 1f));

                AddEmberSparks(fireView, burst: false, worldSpace: true);
                EditorUtility.SetDirty(fireView.gameObject);
            }
        }

        private static Material EnsurePatchArcaneRing(string name, Color primary, Color accent,
            float spinSpeed, float ringCount = 2f, float intensity = 2.2f)
        {
            var mat = EnsurePatchMaterial(name, "Custom/Patch/ArcaneRing");
            mat.SetColor("_Color", primary);
            mat.SetColor("_SecondaryColor", accent);
            mat.SetFloat("_SpinSpeed", spinSpeed);
            mat.SetFloat("_PulseSpeed", 2.6f);
            mat.SetFloat("_RingCount", ringCount);
            mat.SetFloat("_RuneDensity", 12f);
            mat.SetFloat("_Intensity", intensity);
            mat.SetFloat("_Fade", 1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsurePatchMaterial(string name, string shaderName)
        {
            if (!AssetDatabase.IsValidFolder(PatchEffectsMatDir))
                AssetDatabase.CreateFolder("Assets/ThirdParty/Patch/PatchEffects", "Materials");
            var shader = Shader.Find(shaderName) ?? throw new InvalidOperationException("Missing shader: " + shaderName);
            string path = PatchEffectsMatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            return mat;
        }

        private static void ClearPatchChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var c = parent.GetChild(i);
                if (c.name.StartsWith("Patch", StringComparison.Ordinal) || c.name == "Smoke plume")
                    Object.DestroyImmediate(c.gameObject);
            }
        }

        private static GameObject AttachCustomMeshChild(Transform parent, string childName, Mesh mesh,
            Material material, Vector3 localPos, Vector3 localRotEuler, Vector3 localScale)
        {
            var existing = parent.Find(childName);
            var go = existing ? existing.gameObject : new GameObject(childName);
            go.name = childName;
            go.layer = 2;
            if (!existing) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localRotEuler);
            go.transform.localScale = localScale;
            if (!go.TryGetComponent<MeshFilter>(out var mf)) mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            if (!go.TryGetComponent<MeshRenderer>(out var mr)) mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static void AttachShockwaveRing(Transform parent, string name, Color primary, Color accent)
        {
            var ringMat = EnsurePatchArcaneRing("Patch" + name + "ShockMat", primary, accent, 2.2f, 2.0f, 2.4f);
            AttachCustomMeshChild(parent, "PatchShockwave", PatchElementMeshFactory.EnsureShockwaveRingMesh(),
                ringMat, new Vector3(0f, 0.08f, 0f), Vector3.zero, Vector3.one * 1.45f);
        }

        private static void AttachElementPointLight(Transform parent, string childName, Color color, float range, float intensity)
        {
            var existing = parent.Find(childName);
            var go = existing ? existing.gameObject : new GameObject(childName);
            go.layer = 2;
            if (!existing) go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            if (!go.TryGetComponent<Light>(out var light)) light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.Auto;
        }

        private static void AttachElementBeam(Transform parent, string name, Color color)
        {
            var beamMat = EnsurePatchMaterial("Patch" + name + "Beam", "Custom/Patch/EnergyBeam");
            beamMat.SetColor("_Color", color);
            beamMat.SetColor("_CoreColor", Color.Lerp(color, Color.white, 0.72f));
            beamMat.SetFloat("_ScrollSpeed", 4.6f);
            beamMat.SetFloat("_Intensity", 2.5f);
            beamMat.SetFloat("_Fade", 1f);
            EditorUtility.SetDirty(beamMat);
            AttachPatchMeshChild(parent, "PatchImpactBeam", PrimitiveType.Cylinder, beamMat,
                new Vector3(0f, 1.35f, 0f), Vector3.zero, new Vector3(0.72f, 1.40f, 0.72f));
        }

        private static void AddElementSparkBurst(Transform root, Color color, bool burst, bool worldSpace = true)
        {
            var t = root.Find("Ember sparks");
            var node = t ? t.gameObject : new GameObject("Ember sparks");
            node.layer = 2;
            if (!t) node.transform.SetParent(root, false);
            node.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            if (!node.TryGetComponent<ParticleSystem>(out var ps)) ps = node.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = !burst;
            main.duration = burst ? 0.55f : 2.0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(burst ? 0.42f : 0.35f, burst ? 0.95f : 0.78f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(burst ? 2.2f : 1.1f, burst ? 4.8f : 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(burst ? 0.04f : 0.025f, burst ? 0.09f : 0.06f);
            main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.maxParticles = burst ? 24 : 18;
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.7f));
            var shape = ps.shape;
            shape.shapeType = burst ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone;
            shape.radius = burst ? 0.35f : 0.22f;
            if (!burst) shape.angle = 28f;
            var emission = ps.emission;
            emission.rateOverTime = burst ? 0f : 16f;
            if (burst) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 26) });
            var fireMat = AssetDatabase.LoadAssetAtPath<Material>(SandboxContent + "/FireParticles.mat");
            if (fireMat)
            {
                var r = node.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = fireMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        private static GameObject AttachPatchMeshChild(Transform parent, string childName, PrimitiveType shape,
            Material material, Vector3 localPos, Vector3 localRotEuler, Vector3 localScale)
        {
            var existing = parent.Find(childName);
            var go = existing ? existing.gameObject : GameObject.CreatePrimitive(shape);
            go.name = childName;
            go.layer = 2;
            if (!existing) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localRotEuler);
            go.transform.localScale = localScale;
            if (go.TryGetComponent<Collider>(out var col)) Object.DestroyImmediate(col);
            if (go.TryGetComponent<MeshRenderer>(out var mr))
            {
                mr.sharedMaterial = material;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            return go;
        }

        private static void ConfigureTrunkHeat()
        {
            // Deprecated: trees now use lazy ReactiveMatter via CorridorPrefabDecorator.
        }

        private static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material EnsureAssetMaterial(string path, Material template)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(template);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
