using System;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Integration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private const string ElementAssets = SandboxContent + "/Elements";

        public static void ConfigureElementMagic()
        {
            ConfigureReactiveWorld();
            var scene = EditorSceneManager.OpenScene(SandboxScene, OpenSceneMode.Single);
            var host = scene.GetRootGameObjects().Select(root => root.GetComponent<TitanMissionHost>()).Single(entry => entry);
            ConfigureElementMagic(host);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the elemental spell bindings.");
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureElementMagic(TitanMissionHost host)
        {
            if (!AssetDatabase.IsValidFolder(ElementAssets)) AssetDatabase.CreateFolder(SandboxContent, "Elements");
            var catalogue = Required<FoundationCatalog>(SandboxContent + "/Catalog.asset");
            var coldTemplate = catalogue.Spells.Single(spell => spell.Id == "ice-drawn-v1");
            var coldAbility = EnsureAsset<ProjectileAbilityDefinition>(ElementAssets + "/ColdDrawing.asset");
            EditorUtility.CopySerialized(coldTemplate.Ability, coldAbility);
            coldAbility.name = "ColdDrawing";
            String(coldAbility, "stableId", "element.cold.draw");
            var cold = EnsureAsset<FoundationSpell>(ElementAssets + "/ColdSpell.asset");
            EditorUtility.CopySerialized(coldTemplate, cold);
            cold.name = "ColdSpell";
            String(cold, "id", "element.cold.draw");
            String(cold, "displayName", "Ice");
            String(cold, "description", "Draws heat away along the cast path, freezing water and chilling matter.");
            Set(cold, "ability", coldAbility);

            var fire = Required<FoundationSpell>(SandboxContent + "/FireBoltSpell.asset");
            String(fire, "displayName", "Fire");
            String(fire, "description", "Projects heat along the drawn path, igniting dry fuel and melting snow.");
            Fields(fire.Ability, fields => fields.FindProperty("allowAimedCast").boolValue = false);
            var wind = Required<FoundationSpell>(SandboxContent + "/WindGustSpell.asset");
            String(wind, "displayName", "Wind");
            String(wind, "description", "Pushes creatures, loose objects, and foliage along the cast direction.");
            Fields(wind.Ability, fields => fields.FindProperty("lifetimeSeconds").floatValue = 2);
            EnsureElementVfxPrefabs();
            var frostVfx = AssetDatabase.LoadAssetAtPath<GameObject>(ObjectContent + "/FrostCrystals.prefab");
            UpgradeElementCoreAndImpact(coldAbility, "Ice", new Color(0.35f, 0.82f, 1.0f), frostVfx);
            UpgradeElementCoreAndImpact(wind.Ability, "Wind", new Color(0.42f, 0.94f, 0.72f));
            var orb = Required<FoundationSpell>(SandboxContent + "/ScoutOrb.asset");
            String(orb, "displayName", "Scout Orb");
            String(orb, "description", "Control an aerial scout orb to recon the valley. Esc returns to Tuxedo.");
            Set(orb, "icon", EnsureElementIcon("ScoutOrb", new Color(1f, 0.92f, 0.56f), ElementIconKind.Orb));

            TranslateCatalogAssets();

            var coldSource = EnsureAsset<ThermalSourceProfile>(ElementAssets + "/ElementColdSource.asset");
            Fields(coldSource, fields =>
            {
                fields.FindProperty("wattsPerCubicMetre").doubleValue = -2400000;
                fields.FindProperty("influenceRadius").floatValue = 2.2f;
                fields.FindProperty("falloffExponent").floatValue = 1;
                fields.FindProperty("maximumSeconds").doubleValue = 10;
            });
            var cooling = BuildHeatTransfer("Cooling", coldSource, .9f);
            var heating = BuildHeatTransfer("Heating", Required<ThermalSourceProfile>(SandboxContent + "/FireBoltHeat.asset"), .9f);
            var earthMaterial = Required<EnvironmentalMaterialDefinition>(ThermalAssets + "Materials/TestGround.asset");
            var waterMaterial = Required<EnvironmentalMaterialDefinition>(ThermalAssets + "Materials/TestWater.asset");
            var dark = MakeDrawing("Darkness", "Shadow", wind, new Color(.56f, .31f, .92f), ElementIconKind.Shadow,
                "Shrouds the path in shadow, lowering local visibility.");
            var earth = MakeDrawing("Earth", "Earth", wind, new Color(.80f, .50f, .24f), ElementIconKind.Earth,
                "Raises earthen mounds and cover along the drawn terrain.");
            var light = MakeDrawing("Light", "Light", wind, new Color(1f, .92f, .55f), ElementIconKind.Light,
                "Illuminates dark zones and sharpens long-range visibility.");
            var water = MakeDrawing("Water", "Water", wind, new Color(.25f, .72f, 1f), ElementIconKind.Water,
                "Pours water that forms freezable pools and quenches fire.");
            Array(catalogue, "spells", catalogue.Spells.Concat(new[] { cold, dark, earth, light, water })
                .Distinct().Cast<Object>().ToArray());
            Fields(catalogue, fields =>
            {
                var bar = fields.FindProperty("starterHotbar");
                for (int i = 0; i < bar.arraySize; i++)
                {
                    var row = bar.GetArrayElementAtIndex(i);
                    row.FindPropertyRelative("kind").enumValueIndex = (int)HotbarKind.Empty;
                    row.FindPropertyRelative("id").stringValue = "";
                }
            });

            var entries = new[]
            {
                MakeElement("Ice", "ice", "Ice", cold, influence: cooling),
                MakeElement("Fire", "fire", "Fire", fire, influence: heating),
                MakeElement("Darkness", "darkness", "Shadow", dark, influence: MakeIllumination("Shade", -.8f)),
                MakeElement("Earth", "earth", "Earth", earth, influence: MakeEarthShaping("LooseSoil", earthMaterial)),
                MakeElement("Wind", "wind", "Wind", wind, influence: Required<WindImpulseProfile>(SandboxContent + "/PushWind.asset")),
                MakeElement("Light", "light", "Light", light, orb, MakeIllumination("Glow", .55f)),
                MakeElement("Water", "water", "Water", water, influence: MakeWaterFlow("Flow", waterMaterial))
            };
            var palette = EnsureAsset<ElementPalette>(ElementAssets + "/Palette.asset");
            Array(palette, "slots", entries.Cast<Object>().ToArray());
            Set(host, "elements", palette);
            Fields(host, fields => fields.FindProperty("grantNewStarterSpells").boolValue = false);

            var sandbox = host.GetComponent<TitanSandbox>();
            Set(sandbox, "campfireSpell", null);
            Set(sandbox, "riverChillSpell", null);
            var environment = host.GetComponent<EnvironmentWorldHost>();
            Fields(environment, fields => fields.FindProperty("projectileInfluences").arraySize = 0);
            var simulation = EnsureAsset<EnvironmentalSimulationProfile>(ElementAssets + "/WorldSimulation.asset");
            EditorUtility.CopySerialized(Required<EnvironmentalSimulationProfile>(ThermalAssets + "Simulation.asset"), simulation);
            simulation.name = "WorldSimulation";
            Fields(simulation, fields =>
            {
                fields.FindProperty("maximumSources").intValue = 24;
                fields.FindProperty("solveEveryTicks").intValue = 12;
                fields.FindProperty("useLocalHeat").boolValue = true;
            });
            Set(environment, "simulationProfile", simulation);
            Fields(environment, fields => fields.FindProperty("maximumBodies").intValue = 2048);
            ConfigureFuelHeat();
            var grassHeat = AssetDatabase.LoadAssetAtPath<ThermalSourceProfile>(ElementAssets + "/BurningFuelHeat.asset");
            if (environment && grassHeat) Set(environment, "grassFireHeat", grassHeat);
            PlaceElementReceivers(host, environment, earthMaterial, waterMaterial);
            ConfigureLighting(host);
            Debug.Log("[Element magic] Bound English palette, element icons, lazy reactive profiles, and 3-layer lighting.");
        }

        private static MagicElement MakeElement(string asset, string id, string title,
            FoundationSpell drawing = null, FoundationSpell alternate = null, WorldInfluenceProfile influence = null)
        {
            var element = EnsureAsset<MagicElement>(ElementAssets + "/" + asset + ".asset");
            String(element, "id", id);
            String(element, "displayName", title);
            Set(element, "icon", drawing ? drawing.Icon : alternate ? alternate.Icon : null);
            Set(element, "drawing", drawing);
            Set(element, "alternate", alternate);
            Array(element, "influences", influence ? new Object[] { influence } : System.Array.Empty<Object>());
            return element;
        }

        private static ThermalInfluenceProfile BuildHeatTransfer(string name,
            ThermalSourceProfile source, float contactSeconds)
        {
            var effect = EnsureAsset<ThermalInfluenceProfile>(ElementAssets + "/" + name + ".asset");
            Set(effect, "source", source);
            Fields(effect, fields => fields.FindProperty("impactExposureSeconds").floatValue = contactSeconds);
            return effect;
        }

        private static void ConfigureFuelHeat()
        {
            var heat = EnsureAsset<ThermalSourceProfile>(ElementAssets + "/BurningFuelHeat.asset");
            Fields(heat, fields =>
            {
                fields.FindProperty("wattsPerCubicMetre").doubleValue = 170000;
                fields.FindProperty("influenceRadius").floatValue = 2.2f;
                fields.FindProperty("falloffExponent").floatValue = 1;
                fields.FindProperty("maximumSeconds").doubleValue = 90;
            });
            Set(Required<CombustibleMaterial>(ObjectContent + "/Timber.asset"), "heatWhileBurning", heat);
            Set(Required<CombustibleMaterial>(ObjectContent + "/Dry Fine Fuel.asset"), "heatWhileBurning", heat);
            Set(Required<CombustibleMaterial>(ObjectContent + "/Dry Brush.asset"), "heatWhileBurning", heat);
            Fields(Required<CombustibleMaterial>(ObjectContent + "/Timber.asset"), fields =>
                fields.FindProperty("burnSeconds").floatValue = 24);
        }
    }
}
