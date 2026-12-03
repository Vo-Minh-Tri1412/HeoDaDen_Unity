using System;
using MochiGrove.Agents.Runtime;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class SandboxThermalProduction
    {
        private readonly TitanMissionHost host;
        private readonly FoundationProgress bag;
        private readonly WorldObjectRegistry objects;
        private readonly EnvironmentWorldHost environment;
        private readonly SandboxThermalRecipe[] recipes;
        private readonly Dictionary<string, SandboxThermalRecipe> byId = new(StringComparer.Ordinal);
        private readonly Dictionary<PlacedFoodState, EnvironmentBody> bodies = new();
        private readonly Action changed;
        private List<PlacedFoodState> Portions => host.Session.Data.sandbox.portions;

        internal SandboxThermalProduction(TitanMissionHost host, FoundationProgress bag, WorldObjectRegistry objects,
            EnvironmentWorldHost environment, SandboxThermalRecipe[] recipes, Action changed)
        {
            this.host = host;
            this.bag = bag;
            this.objects = objects;
            this.environment = environment;
            this.recipes = recipes;
            this.changed = changed;
            if (recipes == null || recipes.Length == 0) throw new InvalidDataException("Thermal recipes have not been authored.");
            foreach (var recipe in recipes)
            {
                if (recipe == null || string.IsNullOrWhiteSpace(recipe.id) || string.IsNullOrWhiteSpace(recipe.rawName) ||
                    string.IsNullOrWhiteSpace(recipe.readyName) || !recipe.ingredient || !recipe.product || !recipe.prefab ||
                    !bag.Items.ContainsKey(recipe.ingredient.Id) || !bag.Items.ContainsKey(recipe.product.Id) ||
                    !float.IsFinite(recipe.minimumCelsius) || !float.IsFinite(recipe.seconds) || recipe.seconds <= 0 ||
                    !float.IsFinite(recipe.placementHeight) || recipe.placementHeight <= 0 ||
                    !float.IsFinite(recipe.scentRange) || recipe.scentRange < 0 || !byId.TryAdd(recipe.id, recipe))
                    throw new InvalidDataException("Invalid thermal recipe data.");
            }
            foreach (var portion in Portions) Spawn(portion, Resolve(portion));
        }

        internal int IngredientCount(int slot) => slot < recipes.Length ? bag.Count(recipes[slot].ingredient.Id) : 0;

        internal void Place(int slot, Vector3 point)
        {
            if (slot >= recipes.Length) return;
            SandboxThermalRecipe recipe = recipes[slot];
            if (bag.Count(recipe.ingredient.Id) == 0)
            {
                host.SandboxNotice(GameStrings.Format("notice.recipe_need_ingredient", recipe.rawName));
                return;
            }

            var portion = PlacedFoodState.At(point, recipe.id);
            Spawn(portion, recipe);
            if (!bag.Consume(recipe.ingredient.Id))
            {
                Despawn(portion);
                return;
            }
            Portions.Add(portion);
            changed();
            host.SandboxNotice(GameStrings.Format("notice.recipe_placed", recipe.rawName, host.BindingDisplay(MissionAction.Interact)));
        }

        internal void AddInteractions(List<WorldInteraction> actions)
        {
            foreach (var portion in Portions)
            {
                var recipe = Resolve(portion);
                actions.Add(new WorldInteraction("pickup.food", "interact.pickup_item",
                    () => portion.position, () => Collect(portion, recipe),
                    promptArg: () => portion.cooked ? recipe.readyName : recipe.rawName));
            }
        }

        internal void Step(float dt)
        {
            bool finished = false;
            foreach (var pair in bodies)
            {
                var portion = pair.Key;
                if (portion.cooked || !environment.TryReadBody(pair.Value, out var sample) || !sample.Active) continue;
                var recipe = Resolve(portion);
                if (sample.TemperatureCelsius < recipe.minimumCelsius) continue;
                portion.heatSeconds = Mathf.Min(recipe.seconds, portion.heatSeconds + dt);
                if (portion.heatSeconds < recipe.seconds) continue;
                portion.cooked = true;
                Paint(pair.Value, recipe.readyColor);
                if (recipe.scentRange > 0) host.Session.Signal(MissionClue.Scent, portion.position, recipe.scentRange, 19,
                    new AgentId(portion.instanceId));
                host.SandboxNotice(GameStrings.Format("notice.recipe_ready", recipe.readyName, host.BindingDisplay(MissionAction.Interact)));
                finished = true;
            }
            if (finished) changed();
        }

        internal bool TryAnimalEat(Vector3 point)
        {
            for (int i = 0; i < Portions.Count; i++)
            {
                var portion = Portions[i];
                if (!portion.cooked || Resolve(portion).product.Kind != ItemKind.Food ||
                    (point - portion.position).sqrMagnitude > .8f ||
                    Physics.Linecast(point + Vector3.up * .35f, portion.position + Vector3.up * .2f,
                        host.SandboxBlockers, QueryTriggerInteraction.Ignore)) continue;
                Remove(portion);
                return true;
            }
            return false;
        }

        internal void Capture()
        {
            foreach (var pair in bodies)
            {
                if (!environment.TryReadBody(pair.Value, out var sample))
                    throw new InvalidOperationException("Cannot capture a missing thermal portion.");
                pair.Key.celsius = sample.TemperatureCelsius;
                pair.Key.liquidFraction = sample.LiquidFraction;
                pair.Key.hasThermalSample = true;
            }
        }

        private SandboxThermalRecipe Resolve(PlacedFoodState portion)
        {
            if (string.IsNullOrEmpty(portion.recipeId)) return recipes[0];
            if (byId.TryGetValue(portion.recipeId, out var recipe)) return recipe;
            throw new InvalidDataException("Missing thermal recipe " + portion.recipeId);
        }

        private void Spawn(PlacedFoodState portion, SandboxThermalRecipe recipe)
        {
            var scope = Guid.ParseExact(portion.instanceId, "N");
            var body = objects.Spawn(scope, recipe.prefab, portion.position + Vector3.up * recipe.placementHeight);
            try
            {
                if (portion.hasThermalSample) environment.BindRestoredBody(body, scope, portion.celsius, portion.liquidFraction);
                else environment.BindHierarchy(body.transform, scope);
                if (portion.cooked) Paint(body, recipe.readyColor);
                bodies.Add(portion, body);
            }
            catch { objects.Despawn(scope); throw; }
        }

        private bool Collect(PlacedFoodState portion, SandboxThermalRecipe recipe)
        {
            string id = (portion.cooked ? recipe.product : recipe.ingredient).Id;
            if (bag.TryExchange(Array.Empty<FoundationStack>(), new[] { new FoundationStack(id, 1) }) != PlayerCommandResult.Ok)
            {
                host.SandboxNotice(GameStrings.Get("notice.inventory_full_item"));
                return false;
            }
            Remove(portion);
            host.SandboxNotice(GameStrings.Format("notice.recipe_picked_up", portion.cooked ? recipe.readyName : recipe.rawName));
            return true;
        }

        private void Remove(PlacedFoodState portion)
        {
            Portions.Remove(portion);
            Despawn(portion);
            changed();
        }

        private void Despawn(PlacedFoodState portion)
        {
            bodies.Remove(portion);
            objects.Despawn(Guid.ParseExact(portion.instanceId, "N"));
        }

        private static void Paint(EnvironmentBody body, Color color)
        {
            var renderer = body.GetComponentInChildren<Renderer>();
            if (!renderer) return;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(properties);
        }
    }
}
