using System;
using System.Collections.Generic;
using MochiGrove.Environment.Integration;
using MochiGrove.Vfx.Runtime;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class FireVfxPresenter : IDisposable
    {
        internal const int DetailLimit = 5;
        internal const int LightLimit = 2;
        internal const int VisibleLimit = 64;
        private const int TailLimit = 12;
        private const float DetailDistanceSquared = 18 * 18;
        private const float VisibleDistanceSquared = 85 * 85;
        private const string ResourcePath = "MochiGrove/FireVfx/";
        private static readonly ProfilerMarker Marker = new("MochiGrove.FireVfx.Present");

        private readonly EnvironmentWorldHost environment;
        private readonly Transform root;
        private readonly VxaPhenomenon fire;
        private readonly VxaPhenomenon steam;
        private readonly VxaPhenomenon snowMelt;
        private readonly Dictionary<VxaPhenomenon, Stack<VxaPhenomenon>> unused = new();
        private readonly Dictionary<long, VxaPhenomenon> active = new();
        private readonly List<(VxaPhenomenon View, VxaPhenomenon Prefab, float Sustain)> tails = new();
        private readonly List<FireSourceSnapshot> sources = new();
        private readonly List<FireReaction> reactions = new();
        private readonly HashSet<long> present = new();
        private readonly HashSet<long> selected = new();
        private readonly List<long> retired = new();
        private readonly Comparison<FireSourceSnapshot> compare;
        private Vector3 cameraPosition;
        private float untilRefresh;

        internal FireVfxPresenter(EnvironmentWorldHost environment, Transform owner)
        {
            this.environment = environment;
            fire = Load("Fire");
            steam = Load("Steam");
            snowMelt = Load("SnowMelt");
            root = new GameObject("World Fire VFX").transform;
            root.SetParent(owner, false);
            compare = CompareDistance;
        }

        internal void Present(Camera camera, float elapsed)
        {
            using var timing = Marker.Auto();
            if (!camera) return;
            elapsed = Mathf.Min(elapsed, .1f);
            untilRefresh -= elapsed;
            if (untilRefresh <= 0)
            {
                untilRefresh = .1f;
                cameraPosition = camera.transform.position;
                bool opaqueTexture = camera.TryGetComponent<UniversalAdditionalCameraData>(out var data) &&
                    data.requiresColorTexture;
                Synchronize(opaqueTexture);
            }

            foreach (var effect in active.Values)
                effect.Advance(elapsed, camera);
            for (int i = tails.Count - 1; i >= 0; i--)
            {
                var tail = tails[i];
                if (!environment.FireRegionActive(tail.View.transform.position))
                {
                    Return(tail.Prefab, tail.View);
                    tails.RemoveAt(i);
                    continue;
                }
                if (tail.View.Elapsed >= tail.Sustain) tail.View.Release();
                tail.View.Advance(elapsed, camera);
                if (tail.View.IsRunning) continue;
                Return(tail.Prefab, tail.View);
                tails.RemoveAt(i);
            }
        }

        private void Synchronize(bool opaqueTexture)
        {
            environment.ReadFirePresentation(sources, reactions);
            sources.Sort(compare);
            present.Clear();
            selected.Clear();
            int visible = 0;
            foreach (var source in sources)
            {
                present.Add(source.Id);
                if (visible < VisibleLimit && DistanceSquared(source.Position) <= VisibleDistanceSquared)
                {
                    selected.Add(source.Id);
                    visible++;
                }
            }

            retired.Clear();
            foreach (var (id, effect) in active)
            {
                if (selected.Contains(id)) continue;
                if (!present.Contains(id) && environment.FireRegionActive(effect.transform.position))
                {
                    effect.SetRenderOptions(false, false);
                    effect.SetFar(true);
                    effect.Release();
                    AddTail(effect, fire, 0);
                }
                else
                    Return(fire, effect);
                retired.Add(id);
            }
            foreach (long id in retired) active.Remove(id);

            for (int i = 0; i < visible; i++)
            {
                var source = sources[i];
                bool far = i >= DetailLimit || DistanceSquared(source.Position) > DetailDistanceSquared;
                bool light = !far && i < LightLimit;
                float fuel = Mathf.Round(source.Fuel * 20) / 20;
                float intensity = source.Intensity * Mathf.Lerp(.65f, 1, Mathf.Clamp01(fuel * 5));
                var parameters = new VxaParameters(intensity, fuel,
                    source.ScorchesSurface ? VxaSurface.Ground : VxaSurface.Inert);
                if (!active.TryGetValue(source.Id, out var effect))
                {
                    effect = Rent(fire, source.Position);
                    active.Add(source.Id, effect);
                    effect.SetRenderOptions(light, opaqueTexture);
                    effect.Begin(parameters, far, externalClock: true);
                }
                else
                {
                    effect.transform.position = source.Position;
                    effect.SetRenderOptions(light, opaqueTexture);
                    effect.SetFar(far);
                    effect.SetParameters(parameters);
                }
            }

            foreach (var reaction in reactions)
            {
                float distance = DistanceSquared(reaction.Position);
                if (distance > VisibleDistanceSquared || !environment.FireRegionActive(reaction.Position)) continue;
                var prefab = reaction.SnowMelt ? snowMelt : steam;
                var effect = Rent(prefab, reaction.Position);
                var surface = reaction.SnowMelt ? VxaSurface.Snow : VxaSurface.Ground;
                effect.SetRenderOptions(false, opaqueTexture);
                effect.Begin(new VxaParameters(reaction.Intensity, surface: surface),
                    distance > DetailDistanceSquared, externalClock: true);
                AddTail(effect, prefab, reaction.SnowMelt ? .75f : .45f);
            }
        }

        private void AddTail(VxaPhenomenon effect, VxaPhenomenon prefab, float sustain)
        {
            if (tails.Count >= TailLimit)
            {
                Return(tails[0].Prefab, tails[0].View);
                tails.RemoveAt(0);
            }
            tails.Add((effect, prefab, sustain));
        }

        private VxaPhenomenon Rent(VxaPhenomenon prefab, Vector3 point)
        {
            if (!unused.TryGetValue(prefab, out var pool))
                unused.Add(prefab, pool = new Stack<VxaPhenomenon>());
            var effect = pool.Count == 0 ? Object.Instantiate(prefab, root) : pool.Pop();
            effect.transform.position = point;
            effect.gameObject.SetActive(true);
            return effect;
        }

        private void Return(VxaPhenomenon prefab, VxaPhenomenon effect)
        {
            effect.gameObject.SetActive(false);
            unused[prefab].Push(effect);
        }

        private float DistanceSquared(Vector3 point) => (point - cameraPosition).sqrMagnitude;

        private int CompareDistance(FireSourceSnapshot first, FireSourceSnapshot second)
        {
            int order = DistanceSquared(first.Position).CompareTo(DistanceSquared(second.Position));
            return order == 0 ? first.Id.CompareTo(second.Id) : order;
        }

        private static VxaPhenomenon Load(string name)
        {
            var prefab = Resources.Load<GameObject>(ResourcePath + name);
            if (prefab && prefab.TryGetComponent<VxaPhenomenon>(out var effect)) return effect;
            throw new InvalidOperationException("Missing fire effect prefab: " + ResourcePath + name);
        }

        public void Dispose()
        {
            if (!root) return;
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }
    }
}
