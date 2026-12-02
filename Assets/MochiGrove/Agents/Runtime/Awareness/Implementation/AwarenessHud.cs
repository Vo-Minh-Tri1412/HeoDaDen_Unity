using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Awareness
{
    public sealed class AwarenessHud : MonoBehaviour, IAwarenessHud
    {
        [SerializeField, Min(1)] private int hitDurationTicks = 30;
        [SerializeField, Range(0, 45)] private float hitOverlapDegrees = 12f;
        [SerializeField] private Color suspiciousColor = Color.yellow;
        [SerializeField] private Color alarmColor = Color.red;
        [SerializeField] private Color hitColor = new(0.55f, 0f, 0f);

        private readonly List<AgentAttention> activeObservers = new();
        private Camera viewCamera;
        private RectTransform edge;
        private AwarenessHudSlot[] observerSlots = Array.Empty<AwarenessHudSlot>();
        private AwarenessHudSlot hitSlot;
        private AwarenessHit pendingHit;
        private AgentId player;
        private string regionId;
        private long lastTick = -1;

        /// <summary>The edge rect defines the inset bounds. Slots face up at zero rotation;
        /// the dedicated hit slot supplies the thicker art.</summary>
        public void Bind(Camera camera, RectTransform edgeBounds, IReadOnlyList<AwarenessHudSlot> observerViews,
            AwarenessHudSlot hitView)
        {
            if (!camera) throw new ArgumentNullException(nameof(camera));
            if (!edgeBounds) throw new ArgumentNullException(nameof(edgeBounds));
            if (observerViews == null || observerViews.Count == 0)
                throw new ArgumentException("Expected authored observer slots.", nameof(observerViews));
            if (hitView == null || !hitView.IsBoundTo(edgeBounds, false))
                throw new ArgumentException("Expected an authored hit slot under the edge bounds.", nameof(hitView));

            var roots = new HashSet<RectTransform> { hitView.Root };
            var slots = new AwarenessHudSlot[observerViews.Count];
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = observerViews[i];
                if (slot == null || !slot.IsBoundTo(edgeBounds, true) || !roots.Add(slot.Root))
                    throw new ArgumentException("Expected distinct observer slots with filled images under the edge bounds.",
                        nameof(observerViews));
                slots[i] = slot;
            }

            Clear();
            viewCamera = camera;
            edge = edgeBounds;
            observerSlots = slots;
            hitSlot = hitView;
            Clear();
        }

        public void ShowHit(in AwarenessHit hit)
        {
            if (!isActiveAndEnabled || !viewCamera || !edge || !hit.Victim.IsValid || hit.Tick < 0 ||
                string.IsNullOrWhiteSpace(hit.SourcePosition.RegionId) ||
                (player.IsValid && (!player.Equals(hit.Victim) || regionId != hit.SourcePosition.RegionId)) ||
                (pendingHit.Victim.IsValid && hit.Tick < pendingHit.Tick))
                return;
            pendingHit = hit;
        }

        public void Render(AgentId playerId, AgentWorldPoint playerPosition, long tick,
            IReadOnlyList<AgentAttention> observers)
        {
            if (!isActiveAndEnabled || !viewCamera || !edge || !playerId.IsValid || tick < 0 ||
                string.IsNullOrWhiteSpace(playerPosition.RegionId))
            {
                Clear();
                return;
            }

            if (player.IsValid && (!player.Equals(playerId) || regionId != playerPosition.RegionId || tick < lastTick))
                Clear();
            player = playerId;
            regionId = playerPosition.RegionId;
            lastTick = tick;

            var forward = Vector3.ProjectOnPlane(viewCamera.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.ProjectOnPlane(viewCamera.transform.up, Vector3.up);
            forward.Normalize();
            var right = Vector3.Cross(Vector3.up, forward);
            var rect = edge.rect;
            if (rect.width <= 0f || rect.height <= 0f)
            {
                HideSlots();
                return;
            }

            bool showingHit = RenderHit(playerPosition, tick, forward, right, rect, out var hitDirection);
            float hitOverlap = Mathf.Cos(hitOverlapDegrees * Mathf.Deg2Rad);
            activeObservers.Clear();
            for (int i = 0; observers != null && i < observers.Count; i++)
            {
                var observer = observers[i];
                if (observer.Observer.IsValid && !observer.Observer.Equals(player) &&
                    observer.ObservedActor.Equals(player) && observer.ObserverPosition.RegionId == regionId &&
                    observer.SampleTick <= tick && tick < observer.ExpiresTick &&
                    observer.Attitude >= AgentAttitude.Normal && observer.Attitude <= AgentAttitude.Hostile)
                    activeObservers.Add(observer);
            }
            activeObservers.Sort(CompareObservers);

            int used = 0;
            foreach (var observer in activeObservers)
            {
                if (used == observerSlots.Length) break;
                var direction = Bearing(observer.ObserverPosition.Position - playerPosition.Position, forward, right);
                if (direction == Vector2.zero || (showingHit && Vector2.Dot(direction, hitDirection) >= hitOverlap))
                    continue;

                bool suspicious = observer.Attitude == AgentAttitude.Suspicious;
                var color = suspicious ? suspiciousColor : observer.Attitude >= AgentAttitude.Alarmed ? alarmColor : Color.white;
                float fill = suspicious && float.IsFinite(observer.Detection01) ? Mathf.Clamp01(observer.Detection01) : 0f;
                observerSlots[used++].Show(EdgePoint(rect, direction), direction, color, fill);
            }
            for (int i = used; i < observerSlots.Length; i++)
                observerSlots[i].Hide();
        }

        public void Clear()
        {
            player = default;
            regionId = null;
            lastTick = -1;
            pendingHit = default;
            activeObservers.Clear();
            HideSlots();
        }

        private void HideSlots()
        {
            foreach (var slot in observerSlots) slot.Hide();
            hitSlot?.Hide();
        }

        private void OnDisable() => Clear();

        private bool RenderHit(AgentWorldPoint position, long tick, Vector3 forward, Vector3 right, Rect rect,
            out Vector2 direction)
        {
            direction = Vector2.zero;
            int duration = Mathf.Max(1, hitDurationTicks);
            if (pendingHit.Victim.Equals(player) && pendingHit.SourcePosition.RegionId == regionId)
            {
                if (tick >= pendingHit.Tick)
                {
                    long age = tick - pendingHit.Tick;
                    direction = Bearing(pendingHit.SourcePosition.Position - position.Position, forward, right);
                    if (age < duration && direction != Vector2.zero)
                    {
                        var color = hitColor;
                        color.a *= 1f - (float)age / duration;
                        hitSlot.Show(EdgePoint(rect, direction), direction, color, 0f);
                        return true;
                    }
                    if (age >= duration) pendingHit = default;
                }
            }
            else
            {
                pendingHit = default;
            }
            hitSlot.Hide();
            return false;
        }

        private static Vector2 Bearing(Vector3 offset, Vector3 forward, Vector3 right)
        {
            var direction = new Vector2(Vector3.Dot(offset, right), Vector3.Dot(offset, forward));
            return float.IsFinite(direction.x) && float.IsFinite(direction.y) ? direction.normalized : Vector2.zero;
        }

        private static Vector2 EdgePoint(Rect rect, Vector2 direction)
        {
            var halfSize = rect.size * 0.5f;
            float scale = Mathf.Max(Mathf.Abs(direction.x) / halfSize.x, Mathf.Abs(direction.y) / halfSize.y);
            return rect.center + direction / scale;
        }

        private static int CompareObservers(AgentAttention a, AgentAttention b)
        {
            int attitude = b.Attitude.CompareTo(a.Attitude);
            if (attitude != 0) return attitude;
            int detection = b.Detection01.CompareTo(a.Detection01);
            return detection != 0 ? detection : string.CompareOrdinal(a.Observer.Value, b.Observer.Value);
        }
    }
}
