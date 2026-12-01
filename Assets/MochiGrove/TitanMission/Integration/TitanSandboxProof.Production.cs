using System;
using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Trajectory;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.World.Runtime.EnvironmentCorridor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanSandboxProof
    {
        private IEnumerator ProbeProductionRoute()
        {
            if (!Check(host.Field.UsesIslandRoute && FindObjectsByType<CorridorPresentation>(FindObjectsInactive.Exclude)
                .Any(layer => layer.BoundCellCount > 0), "live player and production route share the v004 streamer")) yield break;
            yield return ProbePanelPointer();
            if (failed) yield break;
            CaptureWorldFrame("alder-run-camera.png");

            const string fire = "fire-bolt-v1";
            if (!Check(host.State.Hotbar[5].Id == fire && host.State.Hotbar[5].Icon,
                "Fire is visible on the fresh hotbar")) yield break;
            if (!Check(host.State.Hotbar[6].Id == "sandbox.ignite" && host.State.Hotbar[7].Id == "sandbox.river-cold",
                "campfire and river chill share the spell catalogue and hotbar")) yield break;
            yield return Tap(Key.Digit6);
            float mana = host.Actor.Mana;
            yield return AimAndClick(host.Actor.transform.position + Vector3.up * 18 + host.View.Forward * 10);
            yield return Wait(() => host.Actor.Mana < mana && host.Actor.ActiveProjectiles > 0, 2,
                "a click shoots into open sky with no target requirement");
            if (failed) yield break;
            yield return Wait(() => host.Actor.ActiveProjectiles == 0 && host.Actor.RemainingCooldownTicks(fire) == 0,
                3, "a missed shot ends and releases its slot");
            if (failed) yield break;
            var tree = FindObjectsByType<ReactiveMatter>(FindObjectsInactive.Exclude)
                .Where(item => item.name == "Alder trunk support")
                .OrderBy(item => (item.transform.position - host.Actor.transform.position).sqrMagnitude)
                .FirstOrDefault(item => FindTreeShot(item, out _));
            if (!Check(tree && FindTreeShot(tree, out _), "original Alder Run trunks have thermal bodies")) yield break;
            var target = tree.transform.position;
            FindTreeShot(tree, out var origin);
            host.Place(origin);
            yield return Wait(() => host.Actor.Motor.Grounded, 4, "stands by a tree in the Alder Run landscape");
            if (failed) yield break;
            ProjectileImpact? hit = null;
            void OnImpact(ProjectileImpact value) { if (value.AbilityId == fire) hit = value; }
            host.Actor.ProjectileImpacted += OnImpact;
            try
            {
                yield return AimAndClick(target + Vector3.up * 1.65f);
                yield return Wait(() => hit?.Collider && hit.Value.Collider.gameObject == tree.gameObject && tree.IsBurning,
                    8, "a projectile hits the trunk above its base and starts visible fire");
                if (failed) yield break;
                yield return new WaitForSeconds(.55f);
                var flame = tree.GetComponentsInChildren<ParticleSystem>().FirstOrDefault();
                if (!Check(flame && Vector3.Distance(flame.transform.position, hit.Value.Point) < 1.25f &&
                    !tree.GetComponent<Collider>().bounds.Contains(flame.transform.position),
                    "the visible flame sits on the exposed bark at the impact point")) yield break;
                CaptureWorldFrame("fire-on-alder.png", target + Vector3.up * 1.3f);
            }
            finally { host.Actor.ProjectileImpacted -= OnImpact; }

            yield return Wait(() => host.Actor.ActiveProjectiles == 0 && host.Actor.RemainingCooldownTicks(fire) == 0,
                3, "the cast has recovered before using a campfire");
            if (failed) yield break;
            if (!Check(TryFindPlacement(host.Actor.transform.position + host.View.Forward * 2, out var camp),
                "dry ground beside the trail can hold a campfire")) yield break;
            yield return AimAndTap(Key.Digit7, camp);
            if (!Check(World.fireSequence == 1, "Campfire casts from slot seven using the same ground rules")) yield break;

            var destinations = new[]
            {
                (new Vector3(1273.7f, 0, 4116.6f), "Timberline"),
                (new Vector3(288.5f, 0, 841.27f), "Gate of the Kingdom of Light")
            };
            foreach (var (destination, name) in destinations)
            {
                bool moved = false;
                yield return host.Field.World.Teleport(host.Actor.transform, destination, result => moved = result);
                if (!Check(moved, name + " can be reached on the same world stream")) yield break;
                yield return Wait(() => host.Field.IsLoadedAt(destination), 22, name + " has its route art and terrain loaded");
                if (failed) yield break;
                if (!Check(host.Field.TrySurface(destination, out var support) && host.CanEnter(support.point),
                    name + " is beyond the old mission rectangle and has walkable ground")) yield break;
                host.Place(support.point + Vector3.up * .11f);
                yield return Wait(() => host.Actor.Motor.Grounded, 5, name + " has physical support under the character");
                if (failed) yield break;
            }
        }

        private bool FindTreeShot(ReactiveMatter tree, out Vector3 feet)
        {
            feet = default;
            var trunk = tree.GetComponent<CapsuleCollider>();
            Vector3 target = tree.transform.position + Vector3.up * 1.65f;
            for (int i = 0; i < 12; i++)
            {
                var at = tree.transform.position + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * 4;
                if (!host.Field.TrySurface(at, out var surface) || !host.CanEnter(surface.point)) continue;
                var eye = surface.point + Vector3.up * 1.7f;
                if (!Physics.Linecast(eye, target, out var hit, host.SandboxBlockers, QueryTriggerInteraction.Ignore) ||
                    hit.collider != trunk || Physics.CheckSphere(surface.point + Vector3.up, .38f, host.SandboxBlockers,
                        QueryTriggerInteraction.Ignore)) continue;
                feet = surface.point + Vector3.up * .11f;
                return true;
            }
            return false;
        }

        private bool TrySetUpReachableBait(out Vector3 placement)
        {
            placement = default;
            Vector3 titan = Mission.Data.titan;
            float safe = Mission.Tuning.safeDistance;
            for (int i = 0; i < 12; i++)
            {
                Vector3 direction = Quaternion.Euler(0, i * 30, 0) * Vector3.forward;
                Vector3 approach = titan + direction * (safe + 4);
                if (!host.Field.TrySurface(approach, out var support) || !host.CanEnter(support.point) ||
                    Physics.CheckSphere(support.point + Vector3.up, .35f, host.SandboxBlockers, QueryTriggerInteraction.Ignore))
                    continue;
                host.Place(support.point + Vector3.up * .11f);
                Vector3 preferred = titan + direction * (safe + 1.5f);
                if (TryFindPlacement(preferred, out placement, accept: point =>
                    Vector3.Distance(point, titan) > safe &&
                    host.Field.CanNavigate(titan, point, true, 1.35f, host.SandboxBlockers)))
                    return true;
            }
            return false;
        }

        private bool TryFindPlacement(Vector3 preferred, out Vector3 placement, Vector3? awayFrom = null,
            Func<Vector3, bool> accept = null)
        {
            Vector3 actor = host.Actor.transform.position;
            Vector3 eye = actor + Vector3.up * 1.65f;
            for (int ring = 0; ring <= 6; ring++)
            for (int step = 0; step < (ring == 0 ? 1 : 12); step++)
            {
                var at = preferred + Quaternion.Euler(0, step * 30, 0) * Vector3.forward * (ring * .65f);
                if (!host.Field.TrySurface(at, out var surface) || !host.CanEnter(surface.point) ||
                    Vector3.Angle(surface.normal, Vector3.up) > 26 || Vector3.Distance(actor, surface.point) > 6.5f ||
                    awayFrom.HasValue && Vector3.Distance(awayFrom.Value, surface.point) < 1)
                    continue;
                Vector3 offset = surface.point - eye;
                if (Physics.Linecast(actor + Vector3.up * 1.4f,
                        surface.point + Vector3.up * .16f, host.SandboxBlockers, QueryTriggerInteraction.Ignore))
                    continue;
                if (!Physics.Raycast(eye, offset.normalized, out var hit, offset.magnitude + .1f, host.SandboxBlockers,
                    QueryTriggerInteraction.Ignore) || hit.collider != surface.collider ||
                    (hit.point - surface.point).sqrMagnitude > .06f || accept?.Invoke(surface.point) == false) continue;
                placement = surface.point;
                return true;
            }
            placement = default;
            return false;
        }

        private IEnumerator ProbePanelPointer()
        {
            yield return Tap(Key.I);
            if (!Check(host.FoundationPanel == PlayerPanel.Inventory && EventSystem.current &&
                EventSystem.current.currentInputModule != null &&
                Cursor.visible && Cursor.lockState == CursorLockMode.None, "I enters inventory with a real mouse pointer")) yield break;
            string ration = "food.travel-ration";
            int index = Array.FindIndex(host.State.Inventory.ToArray(), item => item.Id == ration);
            if (!Check(index >= 0, "a ration is available to select")) yield break;
            double pausedAt = Mission.Data.clock;
            int count = host.Inventory.Single(item => item.Key == ration).Value;
            yield return ClickControl("Item" + (index + 1), MouseButton.Left);
            yield return Wait(() => GameObject.Find("UseItem"), 2, "mouse selects the inventory item and reveals Use");
            if (failed) yield break;
            yield return ClickControl("UseItem", MouseButton.Left);
            if (!Check(host.FoundationPanel == PlayerPanel.None &&
                host.Inventory.Single(item => item.Key == ration).Value == count - 1 && Mission.Data.clock < pausedAt + .2,
                "mouse uses the selected item and returns to gameplay")) yield break;
            yield return Tap(Key.I);
            int coat = Array.FindIndex(host.State.Inventory.ToArray(), item => item.Id == "armor.field-coat");
            if (!Check(coat >= 0 && host.State.EquipmentAvailable, "equipment is available in the inventory")) yield break;
            yield return ClickControl("Item" + (coat + 1), MouseButton.Left);
            yield return ClickControl("EquipItem", MouseButton.Left);
            if (!Check(host.State.Equipment.Any(item => item.Item.Id == "armor.field-coat"),
                "mouse equips the selected coat")) yield break;
            yield return ClickControl("Equipment", MouseButton.Left);
            yield return Wait(() => host.FoundationPanel == PlayerPanel.Equipment && host.EquipmentPreview, 2,
                "equipment tab opens the shared live avatar preview");
            if (failed) yield break;

            yield return Tap(Key.M);
            yield return Wait(() => host.FoundationPanel == PlayerPanel.WorldMap, 2, "M opens the v004 world map");
            if (failed) yield break;
            var map = (RectTransform)GameObject.Find("MapContent").transform;
            Vector2 oldSize = map.sizeDelta;
            yield return ClickControl("ZoomIn", MouseButton.Left);
            if (!Check(map.sizeDelta.x > oldSize.x, "map zoom button responds to the mouse")) yield break;
            yield return ClickControl("MapViewport", MouseButton.Right, new Vector2(.59f, .43f));
            yield return Wait(() => host.State.Waypoint.HasValue, 2, "right click on the map sets a waypoint");
            if (failed) yield break;
            yield return ClickControl("Back", MouseButton.Left);
            yield return Wait(() => host.FoundationPanel == PlayerPanel.None, 2, "mouse closes the map and returns control");
        }

        private IEnumerator ClickControl(string name, MouseButton button, Vector2 offset = default)
        {
            var rect = GameObject.Find(name)?.GetComponent<RectTransform>();
            if (!Check(rect, "pointer finds " + name)) yield break;
            yield return null;
            Canvas.ForceUpdateCanvases();
            if (offset == Vector2.zero) offset = new Vector2(.5f, .5f);
            Vector2 position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(
                new Vector2(Mathf.Lerp(rect.rect.xMin, rect.rect.xMax, offset.x),
                    Mathf.Lerp(rect.rect.yMin, rect.rect.yMax, offset.y))));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(button));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            yield return null;
            yield return null;
        }

        private IEnumerator AimAndClick(Vector3 target)
        {
            var camera = host.View.Camera.transform;
            Vector3 before = camera.position;
            Quaternion facing = camera.rotation;
            using var lease = host.View.Freeze();
            camera.position = host.Actor.transform.position + Vector3.up * 1.6f;
            camera.rotation = Quaternion.LookRotation(target - camera.position);
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right).WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
            camera.SetPositionAndRotation(before, facing);
        }

        private void CaptureWorldFrame(string file, Vector3? aim = null)
        {
            var camera = host.View.Camera;
            var frame = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            var target = RenderTexture.GetTemporary(frame.width, frame.height, 24);
            var previous = RenderTexture.active;
            var rotation = camera.transform.rotation;
            try
            {
                if (aim.HasValue) camera.transform.rotation = Quaternion.LookRotation(aim.Value - camera.transform.position);
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) return;
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
                frame.Apply();
                File.WriteAllBytes(Path.Combine(output, file), frame.EncodeToPNG());
            }
            catch (Exception error) { Debug.LogWarning("Could not capture the gameplay camera: " + error.Message); }
            finally
            {
                camera.transform.rotation = rotation;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Destroy(frame);
            }
        }
    }
}
