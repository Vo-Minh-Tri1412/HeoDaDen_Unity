using System;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class TitanSandbox : MonoBehaviour
    {
        [SerializeField] private EnvironmentWorldHost environment;
        [SerializeField] private ThermalSourceProfile heat;
        [SerializeField] private FoundationItem lureEgg;
        [SerializeField] private Transform fireView;
        [SerializeField] private EnvironmentBody cookablePrefab, warmthPrefab;
        [SerializeField] private TitanScoutOrb orb;
        [SerializeField] private AudioSource worldAudio;
        [SerializeField] private AudioClip eggCue;
        [SerializeField, Min(1)] private float placementRange = 8;
        [SerializeField, Min(1)] private float heatMana = 9;
        [SerializeField, Min(1)] private float fireSeconds = 36;
        [SerializeField, Min(1)] private float cookAtCelsius = 55;
        [SerializeField, Min(.1f)] private float cookSeconds = 2.5f;
        [SerializeField] private float warmAtCelsius = 27;
        private IThermalInfluence fire;
        private EnvironmentBody foodBody, warmthBody;
        private TitanMissionHost host;
        private FoundationProgress bag;
        private FoundationItem raw, cooked;
        private readonly Guid runtimeScope = new Guid("22a491fa-283e-4fc5-a141-fdd814302cbd");
        private readonly FoundationStack[] empty = Array.Empty<FoundationStack>();
        private double nextSignal, pendingHeatSeconds;
        internal TitanScoutOrb Orb => orb;
        internal int Eggs => bag?.Count(lureEgg.Id) ?? 0;
        internal const string EggItemId = "sandbox.lure-egg";
        internal void RememberEgg(Vector3 position, string detail) =>
            State.Remember("the-blue-egg", SandboxObservationKind.Egg, position, 0, false, detail, Mission.Data.clock);
        internal int RawCount => bag?.Count(raw.Id) ?? 0;
        internal bool IsWarm { get; private set; }
        internal double FoodCelsius { get; private set; }

        internal void Bind(TitanMissionHost owner, FoundationProgress inventory, FoundationItem ingredient,
            FoundationItem meal, SimulationClock clock)
        {
            if (!environment || !heat || !lureEgg || !fireView || !cookablePrefab || !warmthPrefab || !orb ||
                owner.Session.Data.sandbox == null || !inventory.Items.ContainsKey(lureEgg.Id))
                throw new InvalidOperationException("Sandbox scene bindings are incomplete.");
            host = owner; bag = inventory; raw = ingredient; cooked = meal;
            environment.Initialize(host.Field.World, clock, true);
            // The gameplay controller encloses the thermal body; only the physical terrain and props occlude it.
            host.Actor.gameObject.layer = 2; // Ignore Raycast, also used by the other mission actors.
            warmthBody = Instantiate(warmthPrefab, host.Actor.transform);
            warmthBody.transform.localPosition = Vector3.up * .85f;
            environment.BindHierarchy(warmthBody.transform, runtimeScope);
            if (State.foodPlaced) SpawnFood();
            if (State.fireUntil > Mission.Data.clock)
            {
                if (!OpenFire(State.firePosition, State.fireSequence, out fire))
                    throw new InvalidOperationException("Cannot restore the saved heat source.");
                ShowFire(true);
            }
        }

        private MissionSession Mission => host.Session;
        private SandboxState State => Mission.Data.sandbox;

        internal void Ignite()
        {
            if (!AimAtGround(out var ground)) { host.SandboxNotice("Ngắm nền khô, đủ gần và không bị che."); return; }
            if (fire != null) { host.SandboxNotice("Nguồn nhiệt còn hoạt động. Đứng gần để sưởi hoặc đặt thức ăn."); return; }
            if (host.Actor.Mana < heatMana) { host.SandboxNotice("Không đủ MP."); return; }
            Vector3 point = ground + Vector3.up * .24f;
            int sequence = checked(State.fireSequence + 1);
            if (!OpenFire(point, sequence, out var effect)) { host.SandboxNotice(environment.LastPreparationError ?? "Vùng này chưa nhận được nguồn nhiệt."); return; }
            fire = effect;
            State.fireSequence = sequence;
            State.firePosition = point;
            State.fireUntil = Mission.Data.clock + fireSeconds;
            nextSignal = 0;
            host.Actor.RestoreResources(host.Actor.Mana - heatMana);
            ShowFire(true);
            host.SandboxNotice("Lửa đã cháy. Đặt thịt gần nguồn nhiệt bằng 2.");
        }

        private bool OpenFire(Vector3 point, int sequence, out IThermalInfluence effect)
        {
            var profile = heat.Snapshot();
            return environment.Influences.TryOpen(new SourceIdentity(runtimeScope, sequence), profile,
                new Bounds(point, Vector3.one * (2 * profile.Radius)), out effect) == ThermalFailure.None;
        }

        internal void PlaceEgg()
        {
            if (State.eggOwner != SandboxEggOwner.Player)
            { host.SandboxNotice("Tuxedo đang không giữ trứng của The Blue."); return; }
            if (!AimAtGround(out var point)) { host.SandboxNotice("Ngắm một mặt đất hợp lệ để đặt trứng."); return; }
            if (Vector3.Distance(point, Mission.Data.titan) < Mission.Tuning.safeDistance ||
                Vector3.Distance(host.Actor.transform.position, Mission.Data.titan) < Mission.Tuning.safeDistance)
            { host.SandboxNotice("The Blue ở quá gần để đặt mồi."); return; }
            if (!bag.Consume(lureEgg.Id)) { host.SandboxNotice("Đã hết trứng."); return; }
            State.eggPosition = point;
            State.eggOwner = SandboxEggOwner.Ground;
            RememberEgg(point, "Đã đặt");
            EggSound(point, 1);
            host.SandboxNotice("Đã đặt trứng của The Blue.");
        }

        internal void PlaceFood()
        {
            if (State.foodPlaced) { host.SandboxNotice("Đã có phần thịt đặt trên đất."); return; }
            if (!AimAtGround(out var point)) { host.SandboxNotice("Ngắm mặt đất bằng gần vị trí muốn nấu."); return; }
            if (bag.Count(raw.Id) < 1) { host.SandboxNotice("Cần một phần thịt sống."); return; }
            State.foodPosition = point;
            SpawnFood();
            if (!bag.Consume(raw.Id))
            { Destroy(foodBody.gameObject); foodBody = null; return; }
            State.foodPlaced = true;
            host.SandboxNotice("Đã đặt thịt. Có thể nhấn E để nhặt lại.");
        }

        private void SpawnFood()
        {
            foodBody = Instantiate(cookablePrefab, State.foodPosition + Vector3.up * .11f, Quaternion.identity, transform);
            environment.BindHierarchy(foodBody.transform, Guid.NewGuid());
            MarkFood();
        }

        internal bool Pickup()
        {
            Vector3 player = host.Actor.transform.position;
            float eggDistance = State.EggOnGround ? Vector3.Distance(player, State.eggPosition) : float.MaxValue;
            float foodDistance = State.foodPlaced ? Vector3.Distance(player, State.foodPosition) : float.MaxValue;
            if (Mathf.Min(eggDistance, foodDistance) > 2.3f) return false;
            bool takingEgg = eggDistance <= foodDistance;
            var item = takingEgg ? lureEgg : State.foodCooked ? cooked : raw;
            var target = (takingEgg ? State.eggPosition : State.foodPosition) + Vector3.up * .18f;
            if (Physics.Linecast(player + Vector3.up * 1.35f, target, host.SandboxBlockers, QueryTriggerInteraction.Ignore))
            { host.SandboxNotice("Có vật chắn chỗ nhặt."); return true; }
            if (bag.TryExchange(empty, new[] { new FoundationStack(item.Id, 1) }) != PlayerCommandResult.Ok)
            { host.SandboxNotice("Túi đầy. Vật phẩm vẫn nằm tại chỗ."); return true; }
            if (takingEgg)
            {
                State.eggOwner = SandboxEggOwner.Player;
                RememberEgg(player, "Tuxedo đang giữ");
                EggSound(State.eggPosition, 1.2f);
            }
            else
            {
                State.foodPlaced = State.foodCooked = false;
                State.foodHeatSeconds = 0;
                Destroy(foodBody.gameObject);
                foodBody = null;
            }
            host.SandboxNotice(takingEgg ? "Đã nhặt lại trứng." : "Đã nhặt thức ăn.");
            return true;
        }

        internal void Tick(SimulationClock clock, float dt)
        {
            double now = Mission.Data.clock;
            if (fire != null)
            {
                pendingHeatSeconds += Math.Min(dt, Math.Max(0, State.fireUntil - now + dt));
                bool expired = now >= State.fireUntil || !fire.IsActive;
                if (pendingHeatSeconds > 0 && (expired || clock.Tick % 6 == 0))
                {
                    expired |= fire.Apply(new SweptInfluenceInterval(State.firePosition, State.firePosition, pendingHeatSeconds)) != ThermalFailure.None;
                    pendingHeatSeconds = 0;
                }
                if (expired)
                {
                    fire.Dispose();
                    fire = null;
                    State.fireUntil = 0;
                    ShowFire(false);
                }
            }
            if (fire != null && now >= nextSignal)
            {
                nextSignal = now + 5;
                Mission.Signal(MissionClue.Light, State.firePosition, 26);
                Mission.Signal(MissionClue.Smoke, State.firePosition + Vector3.up * 1.4f, 32);
            }
            environment.Step(clock.Tick);
            IsWarm = environment.TryReadBody(warmthBody, out var body) && body.Active && body.TemperatureCelsius >= warmAtCelsius;
            if (!State.foodPlaced || !foodBody || !environment.TryReadBody(foodBody, out var food) || !food.Active) return;
            FoodCelsius = food.TemperatureCelsius;
            if (State.foodCooked || FoodCelsius < cookAtCelsius) return;
            State.foodHeatSeconds = Mathf.Min(cookSeconds, State.foodHeatSeconds + dt);
            if (State.foodHeatSeconds < cookSeconds) return;
            State.foodCooked = true;
            MarkFood();
            Mission.Signal(MissionClue.Scent, State.foodPosition, 22);
            host.SandboxNotice("Thịt đã chín. E nhặt, 4 ăn.");
        }

        private bool AimAtGround(out Vector3 point)
        {
            point = default;
            if (host.Mounted || !host.Field.HasFootSupport(host.Actor.transform.position) ||
                host.Actor.Interaction.IsCapturing) return false;
            var camera = host.View.Camera;
            if (!Physics.Raycast(camera.ViewportPointToRay(new Vector3(.5f, .5f)), out var hit,
                placementRange + 8, host.SandboxBlockers, QueryTriggerInteraction.Ignore) || hit.collider is not TerrainCollider ||
                !host.Field.TrySurface(hit.point, out var ground) || (ground.point - hit.point).sqrMagnitude > .1f ||
                Vector3.Distance(host.Actor.transform.position, hit.point) > placementRange ||
                !host.Field.AllowsPlayer(hit.point) || Vector3.Angle(ground.normal, Vector3.up) > 28) return false;
            if (Physics.Linecast(host.Actor.transform.position + Vector3.up * 1.4f,
                ground.point + Vector3.up * .16f, host.SandboxBlockers, QueryTriggerInteraction.Ignore)) return false;
            point = ground.point;
            return true;
        }

        private void ShowFire(bool active)
        {
            fireView.position = State.firePosition;
            fireView.gameObject.SetActive(active);
        }

        private void MarkFood()
        {
            var renderer = foodBody.GetComponentInChildren<Renderer>();
            if (!renderer) return;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", State.foodCooked ? new Color(.73f, .27f, .08f) : new Color(.76f, .12f, .22f));
            renderer.SetPropertyBlock(properties);
        }

        private void EggSound(Vector3 point, float pitch)
        {
            if (!worldAudio || !eggCue) return;
            worldAudio.transform.position = point;
            worldAudio.pitch = pitch;
            worldAudio.PlayOneShot(eggCue, .55f);
        }

        internal void Close()
        {
            orb?.End();
            fire?.Dispose();
            fire = null;
            if (environment) environment.Dispose();
        }
    }
}
