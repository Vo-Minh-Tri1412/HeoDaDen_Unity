using System;
using System.IO;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Integration;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private enum ElementIconKind
        {
            Shadow,
            Earth,
            Light,
            Water,
            Orb
        }

        private static FoundationSpell MakeDrawing(string name, string title, FoundationSpell template,
            Color colour, ElementIconKind iconKind, string englishDescription)
        {
            var ability = EnsureAsset<ProjectileAbilityDefinition>(ElementAssets + "/" + name + "Drawing.asset");
            EditorUtility.CopySerialized(template.Ability, ability);
            ability.name = name + "Drawing";
            string id = "element." + name.ToLowerInvariant() + ".draw";
            String(ability, "stableId", id);
            var shot = Object.Instantiate(Required<GameObject>(SandboxContent + "/WindGust.prefab"));
            try
            {
                shot.name = name + "Trace";
                UpgradeElementShotVisuals(shot, name, colour);
                Set(ability, "visualPrefab", PrefabUtility.SaveAsPrefabAsset(shot, ElementAssets + "/" + name + "Trace.prefab"));
            }
            finally { Object.DestroyImmediate(shot); }

            Set(ability, "impactVisualPrefab", EnsureElementImpactPrefab(name, colour));

            var spell = EnsureAsset<FoundationSpell>(ElementAssets + "/" + name + "Spell.asset");
            String(spell, "id", id);
            String(spell, "displayName", title);
            String(spell, "description", englishDescription);
            Set(spell, "ability", ability);
            Set(spell, "icon", EnsureElementIcon(name, colour, iconKind));
            EditorUtility.SetDirty(spell);
            return spell;
        }

        private static void UpgradeElementShotVisuals(GameObject shot, string name, Color colour)
        {
            ClearPatchChildren(shot.transform);
            var trail = shot.GetComponent<TrailRenderer>();
            if (trail)
            {
                var ribbon = EnsureAssetMaterial(ElementAssets + "/" + name + "Ribbon.mat", trail.sharedMaterial);
                ribbon.SetColor("_BaseColor", colour);
                if (ribbon.HasProperty("_EmissionColor")) ribbon.SetColor("_EmissionColor", colour * 2.0f);
                var tail = colour;
                tail.a = 0f;
                trail.startColor = Color.Lerp(colour, Color.white, 0.45f);
                trail.endColor = tail;
                trail.startWidth = 0.26f;
                trail.endWidth = 0.02f;
                trail.time = 0.40f;
                trail.sharedMaterial = ribbon;
                EditorUtility.SetDirty(ribbon);
            }
            foreach (var part in shot.GetComponentsInChildren<MeshRenderer>(true))
                if (!part.gameObject.name.StartsWith("Patch", StringComparison.Ordinal))
                    part.gameObject.SetActive(false);

            switch (name)
            {
                case "Ice":
                {
                    var mat = EnsurePatchMaterial("PatchIceCrystalMat", "Custom/Patch/IceCrystal");
                    mat.SetColor("_Color", new Color(0.14f, 0.62f, 0.94f, 1f));
                    mat.SetColor("_GlowColor", new Color(0.62f, 0.96f, 1f, 1f));
                    mat.SetColor("_RimColor", new Color(0.90f, 0.97f, 1f, 1f));
                    mat.SetFloat("_GlintPower", 2.2f);
                    mat.SetFloat("_Intensity", 2.0f);
                    EditorUtility.SetDirty(mat);
                    AttachCustomMeshChild(shot.transform, "PatchIceShard", PatchElementMeshFactory.EnsureIceShardMesh(),
                        mat, Vector3.zero, Vector3.zero, Vector3.one * 1.05f);
                    break;
                }
                case "Earth":
                {
                    var mat = EnsurePatchMaterial("PatchEarthRockMat", "Custom/Patch/EarthRock");
                    mat.SetColor("_RockColor", new Color(0.32f, 0.27f, 0.23f, 1f));
                    mat.SetColor("_AshColor", new Color(0.50f, 0.42f, 0.34f, 1f));
                    mat.SetColor("_MagmaColor", new Color(1.0f, 0.38f, 0.06f, 1f));
                    mat.SetColor("_HotColor", new Color(1.0f, 0.86f, 0.34f, 1f));
                    mat.SetFloat("_Heat", 1.75f);
                    EditorUtility.SetDirty(mat);
                    AttachCustomMeshChild(shot.transform, "PatchEarthBoulder", PatchElementMeshFactory.EnsureEarthBoulderMesh(),
                        mat, Vector3.zero, Vector3.zero, Vector3.one * 0.72f);
                    break;
                }
                case "Water":
                {
                    var mat = EnsurePatchMaterial("PatchWaterFluidMat", "Custom/Patch/WaterFluid");
                    mat.SetColor("_DeepColor", new Color(0.04f, 0.32f, 0.64f, 1f));
                    mat.SetColor("_ShallowColor", new Color(0.16f, 0.76f, 0.96f, 1f));
                    mat.SetFloat("_WaveAmp", 0.08f);
                    mat.SetFloat("_Intensity", 1.85f);
                    EditorUtility.SetDirty(mat);
                    AttachPatchMeshChild(shot.transform, "PatchWaterOrb", PrimitiveType.Sphere, mat,
                        Vector3.zero, Vector3.zero, Vector3.one * 0.46f);
                    break;
                }
                case "Wind":
                {
                    var mat = EnsurePatchMaterial("PatchWindBladeMat", "Custom/Patch/ElementalSpell");
                    mat.SetColor("_CoreColor", new Color(0.92f, 1.0f, 0.96f, 1f));
                    mat.SetColor("_RimColor", new Color(0.38f, 0.96f, 0.76f, 1f));
                    mat.SetFloat("_ScrollSpeed", 5.5f);
                    mat.SetFloat("_Turbulence", 5.5f);
                    mat.SetFloat("_Intensity", 2.0f);
                    EditorUtility.SetDirty(mat);
                    AttachCustomMeshChild(shot.transform, "PatchWindBlade", PatchElementMeshFactory.EnsureWindBladeMesh(),
                        mat, Vector3.zero, Vector3.zero, Vector3.one * 0.92f);
                    break;
                }
                case "Darkness":
                {
                    var mat = EnsurePatchMaterial("PatchVoidOrbMat", "Custom/Patch/VoidSingularity");
                    mat.SetColor("_DiskOuterColor", new Color(0.48f, 0.16f, 0.94f, 1f));
                    mat.SetColor("_DiskInnerColor", new Color(0.95f, 0.85f, 1.0f, 1f));
                    mat.SetFloat("_ShadowRadius", 0.145f);
                    mat.SetFloat("_Intensity", 2.8f);
                    EditorUtility.SetDirty(mat);
                    AttachPatchMeshChild(shot.transform, "PatchVoidOrb", PrimitiveType.Sphere, mat,
                        Vector3.zero, Vector3.zero, Vector3.one * 0.78f);
                    break;
                }
                case "Light":
                default:
                {
                    var mat = EnsurePatchMaterial("Patch" + name + "Orb", "Custom/Patch/ElementalSpell");
                    mat.SetColor("_CoreColor", Color.Lerp(colour, Color.white, 0.72f));
                    mat.SetColor("_RimColor", colour);
                    mat.SetFloat("_ScrollSpeed", 3.6f);
                    mat.SetFloat("_Turbulence", 4.5f);
                    mat.SetFloat("_Intensity", 2.75f);
                    EditorUtility.SetDirty(mat);
                    AttachPatchMeshChild(shot.transform, "PatchSpellCore", PrimitiveType.Sphere, mat,
                        Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.28f, 0.82f));
                    break;
                }
            }

            AttachElementPointLight(shot.transform, "PatchElementLight", colour, 6.0f, 2.6f);
            AddElementSparkBurst(shot.transform, colour, burst: false, worldSpace: true);
        }

        private static GameObject EnsureElementImpactPrefab(string name, Color colour, GameObject secondaryVfx = null)
        {
            string path = ElementAssets + "/" + name + "Impact.prefab";
            var root = new GameObject(name + "Impact");
            try
            {
                root.layer = 2;
                var timed = root.AddComponent<MochiGrove.Gameplay.Runtime.Presentation.PatchTimedVfx>();
                timed.Configure(2.4f, 0.12f, 0.75f);
                AttachElementPointLight(root.transform, "PatchImpactLight", colour, 8.5f, 4.6f);
                AddElementSparkBurst(root.transform, colour, burst: true, worldSpace: true);

                var decalMat = EnsurePatchMaterial("Patch" + name + "Decal", "Custom/Patch/GroundDecal");
                decalMat.SetColor("_GlowColor", colour);
                decalMat.SetFloat("_CharOpacity", name == "Darkness" ? 0.85f : (name == "Water" || name == "Light" ? 0.08f : 0.35f));
                decalMat.SetFloat("_CrackIntensity", name == "Earth" ? 3.2f : 2.2f);
                decalMat.SetFloat("_RingIntensity", 1.85f);
                decalMat.SetFloat("_Fade", 1f);
                EditorUtility.SetDirty(decalMat);
                AttachPatchMeshChild(root.transform, "PatchImpactDecal", PrimitiveType.Quad, decalMat,
                    new Vector3(0f, 0.04f, 0f), new Vector3(90f, 0f, 0f), new Vector3(3.5f, 3.5f, 1f));

                var accent = Color.Lerp(colour, Color.white, 0.65f);
                AttachShockwaveRing(root.transform, name, colour, accent);

                switch (name)
                {
                    case "Ice":
                    {
                        var iceMat = EnsurePatchMaterial("PatchIceCrystalMat", "Custom/Patch/IceCrystal");
                        AttachCustomMeshChild(root.transform, "PatchEruptCluster", PatchElementMeshFactory.EnsureIceSpikeClusterMesh(),
                            iceMat, Vector3.zero, Vector3.zero, Vector3.one * 1.15f);
                        break;
                    }
                    case "Earth":
                    {
                        var earthMat = EnsurePatchMaterial("PatchEarthRockMat", "Custom/Patch/EarthRock");
                        AttachCustomMeshChild(root.transform, "PatchEruptCluster", PatchElementMeshFactory.EnsureEarthSpikeClusterMesh(),
                            earthMat, Vector3.zero, Vector3.zero, Vector3.one * 1.15f);
                        break;
                    }
                    case "Water":
                    {
                        var waterMat = EnsurePatchMaterial("PatchWaterFluidMat", "Custom/Patch/WaterFluid");
                        AttachCustomMeshChild(root.transform, "PatchEruptCluster", PatchElementMeshFactory.EnsureWaterCrownMesh(),
                            waterMat, Vector3.zero, Vector3.zero, Vector3.one * 1.25f);
                        break;
                    }
                    case "Wind":
                    {
                        var funnelMat = EnsurePatchMaterial("PatchWindFunnelMat", "Custom/Patch/WindFunnel");
                        funnelMat.SetColor("_DustColor", new Color(0.62f, 0.80f, 0.72f, 1f));
                        funnelMat.SetColor("_EdgeGlow", new Color(0.68f, 0.98f, 0.84f, 1f));
                        funnelMat.SetFloat("_Density", 2.2f);
                        funnelMat.SetFloat("_SpinSpeed", 5.8f);
                        EditorUtility.SetDirty(funnelMat);
                        AttachPatchMeshChild(root.transform, "PatchWindFunnelVol", PrimitiveType.Cylinder, funnelMat,
                            new Vector3(0f, 1.75f, 0f), Vector3.zero, new Vector3(2.2f, 1.85f, 2.2f));

                        var helixMat = EnsurePatchMaterial("PatchWindBladeMat", "Custom/Patch/ElementalSpell");
                        AttachCustomMeshChild(root.transform, "PatchEruptCluster", PatchElementMeshFactory.EnsureWindHelixMesh(),
                            helixMat, Vector3.zero, Vector3.zero, Vector3.one * 0.95f);
                        break;
                    }
                    case "Light":
                    {
                        var beamMat = EnsurePatchMaterial("PatchLightJudgmentMat", "Custom/Patch/LightJudgment");
                        beamMat.SetColor("_GlowColor", new Color(1.0f, 0.78f, 0.24f, 1f));
                        beamMat.SetColor("_CoreColor", new Color(1.0f, 0.98f, 0.86f, 1f));
                        beamMat.SetFloat("_Intensity", 3.4f);
                        beamMat.SetFloat("_ScrollSpeed", 4.5f);
                        EditorUtility.SetDirty(beamMat);
                        AttachPatchMeshChild(root.transform, "PatchLightJudgmentVol", PrimitiveType.Cylinder, beamMat,
                            new Vector3(0f, 2.65f, 0f), Vector3.zero, new Vector3(2.15f, 2.75f, 2.15f));

                        var groundRingMat = EnsurePatchArcaneRing("PatchLightImpactRing", colour, accent, 1.8f, 3f, 2.45f);
                        AttachPatchMeshChild(root.transform, "PatchImpactRing", PrimitiveType.Quad, groundRingMat,
                            new Vector3(0f, 0.07f, 0f), new Vector3(90f, 0f, 0f), new Vector3(3.6f, 3.6f, 1f));
                        break;
                    }
                    case "Darkness":
                    default:
                    {
                        var voidMat = EnsurePatchMaterial("PatchVoidOrbMat", "Custom/Patch/VoidSingularity");
                        AttachPatchMeshChild(root.transform, "PatchVoidSingularity", PrimitiveType.Sphere, voidMat,
                            new Vector3(0f, 0.90f, 0f), Vector3.zero, Vector3.one * 1.85f);

                        var tendrilMat = EnsurePatchMaterial("PatchVoidTendrilMat", "Custom/Patch/ElementalSpell");
                        tendrilMat.SetColor("_CoreColor", new Color(0.82f, 0.54f, 1.0f, 1f));
                        tendrilMat.SetColor("_RimColor", new Color(0.24f, 0.06f, 0.52f, 1f));
                        tendrilMat.SetFloat("_ScrollSpeed", 4.2f);
                        tendrilMat.SetFloat("_Turbulence", 5.2f);
                        tendrilMat.SetFloat("_Intensity", 2.2f);
                        EditorUtility.SetDirty(tendrilMat);
                        AttachCustomMeshChild(root.transform, "PatchEruptCluster", PatchElementMeshFactory.EnsureVoidTendrilsMesh(),
                            tendrilMat, Vector3.zero, Vector3.zero, Vector3.one * 1.1f);
                        break;
                    }
                }

                if (secondaryVfx)
                {
                    var fx = Object.Instantiate(secondaryVfx, root.transform);
                    fx.name = secondaryVfx.name;
                    fx.transform.localPosition = Vector3.up * 0.12f;
                }
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void UpgradeElementCoreAndImpact(ProjectileAbilityDefinition ability, string name, Color colour, GameObject secondaryVfx = null)
        {
            if (!ability) return;
            var sourceVisual = new SerializedObject(ability).FindProperty("visualPrefab").objectReferenceValue as GameObject;
            if (sourceVisual)
            {
                string tracePath = ElementAssets + "/" + name + "Trace.prefab";
                var shot = Object.Instantiate(sourceVisual);
                try
                {
                    shot.name = name + "Trace";
                    UpgradeElementShotVisuals(shot, name, colour);
                    Set(ability, "visualPrefab", PrefabUtility.SaveAsPrefabAsset(shot, tracePath));
                }
                finally { Object.DestroyImmediate(shot); }
            }
            Set(ability, "impactVisualPrefab", EnsureElementImpactPrefab(name, colour, secondaryVfx));
        }

        private static Sprite EnsureElementIcon(string name, Color tint, ElementIconKind kind)
        {
            string pngPath = ElementAssets + "/" + name + "Icon.png";
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = (new Vector2(x + 0.5f, y + 0.5f) - center) / (size * 0.5f);
                    float r = p.magnitude;
                    float glow = Mathf.Clamp01(1f - r * 1.05f);
                    float intensity = 0f;

                    switch (kind)
                    {
                        case ElementIconKind.Shadow:
                        {
                            float moonOuter = 1f - Mathf.SmoothStep(0.48f, 0.56f, r);
                            float cut = Mathf.SmoothStep(0.32f, 0.42f, Vector2.Distance(p, new Vector2(0.24f, 0.16f)));
                            float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.68f) / 0.08f);
                            intensity = Mathf.Max(moonOuter * cut, ring * 0.45f) + glow * 0.22f;
                            break;
                        }
                        case ElementIconKind.Earth:
                        {
                            float dx = Mathf.Abs(p.x);
                            float tri1 = (p.y > -0.48f && p.y < 0.52f - dx * 1.45f) ? 1f : 0f;
                            float tri2 = (p.y > -0.48f && p.y < 0.34f - Mathf.Abs(p.x - 0.28f) * 1.6f) ? 0.78f : 0f;
                            float baseBar = (p.y < -0.36f && p.y > -0.52f && dx < 0.68f) ? 1f : 0f;
                            intensity = Mathf.Max(Mathf.Max(tri1, tri2), baseBar) + glow * 0.18f;
                            break;
                        }
                        case ElementIconKind.Light:
                        {
                            float ax = Mathf.Abs(p.x), ay = Mathf.Abs(p.y);
                            float star = Mathf.Clamp01(1f - Mathf.Pow(ax, 0.45f) * Mathf.Pow(ay, 0.45f) * 2.3f) *
                                         Mathf.Clamp01(1.05f - r);
                            float core = 1f - Mathf.SmoothStep(0.18f, 0.28f, r);
                            intensity = Mathf.Max(star, core) + glow * 0.28f;
                            break;
                        }
                        case ElementIconKind.Water:
                        {
                            Vector2 dp = new Vector2(p.x * (p.y > 0f ? 1.55f + p.y : 1.1f), p.y - 0.04f);
                            float drop = 1f - Mathf.SmoothStep(0.42f, 0.52f, dp.magnitude);
                            float wave = Mathf.Clamp01(1f - Mathf.Abs(p.y + 0.44f - Mathf.Sin(p.x * 7f) * 0.06f) / 0.09f) *
                                         (Mathf.Abs(p.x) < 0.72f ? 1f : 0f);
                            intensity = Mathf.Max(drop, wave * 0.75f) + glow * 0.2f;
                            break;
                        }
                        case ElementIconKind.Orb:
                        default:
                        {
                            float core = 1f - Mathf.SmoothStep(0.24f, 0.34f, r);
                            float orbit = Mathf.Clamp01(1f - Mathf.Abs(Vector2.Distance(p, Vector2.zero) - 0.58f) / 0.07f);
                            intensity = Mathf.Max(core, orbit * 0.85f) + glow * 0.26f;
                            break;
                        }
                    }

                    intensity = Mathf.Clamp01(intensity);
                    Color c = Color.Lerp(tint, Color.white, Mathf.Clamp01((intensity - 0.65f) * 1.5f));
                    c.a = intensity;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(pngPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(pngPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
        }

        private static void TranslateCatalogAssets()
        {
            void UpdateAsset(string path, string displayName, string description)
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (!asset) return;
                String(asset, "displayName", displayName);
                String(asset, "description", description);
                EditorUtility.SetDirty(asset);
            }

            UpdateAsset(SandboxContent + "/LureEgg.asset", "Titan Egg", "G to place on the ground. E to pick up while on the ground.");
            UpdateAsset(SandboxContent + "/BoiledWaterItem.asset", "Boiled Water", "Water boiled over a campfire; drink to quench thirst or deliver to the outpost.");
            UpdateAsset(SandboxContent + "/CampfireSpell.asset", "Campfire", "Lights a fire at your aim point for warmth and cooking. Shortcut: Z.");
            UpdateAsset(SandboxContent + "/RiverChillSpell.asset", "Channel Frost", "Stand on the bank and aim across the channel to freeze a crossing. Shortcut: Y.");
            UpdateAsset(Content + "/mission.raw-meat.asset", "Raw Meat", "Raw meat cut carried for cooking or field rations.");
            UpdateAsset(Content + "/mission.cooked-meat.asset", "Cooked Meat", "Warm cooked meat restored over fire; satisfies hunger and outpost requests.");
            UpdateAsset(Content + "/mission.hide.asset", "Beast Hide", "Durable pelt gathered from hunted wildlife.");

            const string foundationAuth = "Assets/MochiGrove/PlayerFoundation/Authoring/";
            UpdateAsset(foundationAuth + "armor.field-coat.asset", "Field Coat", "Boosts defense and keeps you warm in cold mountain winds.");
            UpdateAsset(foundationAuth + "armor.wool-cap.asset", "Wool Cap", "Insulating cap that retains warmth in misty peaks.");
            UpdateAsset(foundationAuth + "drink.water-flask.asset", "Water Flask", "Restores thirst when consumed.");
            UpdateAsset(foundationAuth + "food.travel-ration.asset", "Travel Ration", "Restores hunger while exploring the valley.");
            UpdateAsset(foundationAuth + "ice-drawn-focused-v1.asset", "Focused Ice", "Higher mana cost with concentrated frost impact.");
            UpdateAsset(foundationAuth + "ice-drawn-v1.asset", "Ice Shard", "Hold RMB and Q to draw the casting path.");
            UpdateAsset(foundationAuth + "material.frost-shard.asset", "Frost Shard", "Crafting and spellcasting catalyst.");
            UpdateAsset(foundationAuth + "skill.insight.asset", "Insight Shard", "Used to unlock new spells inside the Spellbook.");
            UpdateAsset(foundationAuth + "weapon.training-blade.asset", "Training Blade", "Increases melee attack damage.");

            var tuning = AssetDatabase.LoadAssetAtPath<Runtime.MissionTuning>(SandboxContent + "/Tuning.asset");
            if (tuning && tuning.witnesses != null)
            {
                foreach (var w in tuning.witnesses)
                {
                    w.label = w.id switch
                    {
                        "guard-route" => "Scout Guard",
                        "trusted-route" => "Route Guide",
                        "guard-companion" => "Companion Guard",
                        _ => w.label
                    };
                }
                EditorUtility.SetDirty(tuning);
            }
        }

        private static IlluminationInfluenceProfile MakeIllumination(string name, float strength)
        {
            var profile = EnsureAsset<IlluminationInfluenceProfile>(ElementAssets + "/" + name + ".asset");
            Fields(profile, fields => fields.FindProperty("strength").floatValue = strength);
            return profile;
        }

        private static EarthShapingProfile MakeEarthShaping(string name, EnvironmentalMaterialDefinition material)
        {
            var profile = EnsureAsset<EarthShapingProfile>(ElementAssets + "/" + name + ".asset");
            var soilView = ElementSurfaceMaterial("Soil", new Color(0.36f, 0.25f, 0.16f, 1f), isWater: false);
            Set(profile, "earthMaterial", material);
            Set(profile, "earthVisualMaterial", soilView);
            return profile;
        }

        private static WaterFlowProfile MakeWaterFlow(string name, EnvironmentalMaterialDefinition material)
        {
            var profile = EnsureAsset<WaterFlowProfile>(ElementAssets + "/" + name + ".asset");
            var waterView = ElementSurfaceMaterial("Water", new Color(0.12f, 0.42f, 0.58f, 1f), isWater: true);
            var iceView = Required<Material>(Content + "/Ice.mat");
            Set(profile, "waterMaterial", material);
            Set(profile, "waterVisualMaterial", waterView);
            Set(profile, "iceVisualMaterial", iceView);
            return profile;
        }

        private static void PlaceElementReceivers(TitanMissionHost host, EnvironmentWorldHost environment,
            EnvironmentalMaterialDefinition earth, EnvironmentalMaterialDefinition water)
        {
            const string rootName = "Vật liệu nguyên tố";
            var old = host.transform.Find(rootName);
            if (old) Object.DestroyImmediate(old.gameObject);
            Set(host.GetComponent<TitanSandbox>(), "placedMatter", null);
            Array(environment, "phaseSurfaces", System.Array.Empty<Object>());
        }

        private static Material ElementSurfaceMaterial(string name, Color colour, bool isWater)
        {
            string path = ElementAssets + "/" + name + "Surface.mat";
            var shader = Shader.Find("Custom/Patch/DynamicMatter") ?? Shader.Find("Universal Render Pipeline/Lit");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (shader && material.shader != shader)
            {
                material.shader = shader;
            }

            if (shader && shader.name == "Custom/Patch/DynamicMatter")
            {
                material.SetFloat("_Mode", isWater ? 1f : 0f);
                material.SetColor("_BaseColor", colour);
                material.SetColor("_AccentColor", isWater ? new Color(0.22f, 0.62f, 0.76f, 1f) : new Color(0.24f, 0.22f, 0.17f, 1f));
                material.SetColor("_FoamColor", new Color(0.80f, 0.94f, 0.98f, 1f));
                material.SetFloat("_Scale", isWater ? 2.4f : 1.8f);
                material.SetFloat("_WaveSpeed", 2.0f);
            }
            else
            {
                material.color = colour;
            }
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
