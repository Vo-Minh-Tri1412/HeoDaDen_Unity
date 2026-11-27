using System;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Movement;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.Trajectory;
using UnityEngine;
namespace MochiGrove.Gameplay.Runtime.Actor
{
    // Per-character composition root. Rules/timing/queries live in the smaller modules it wires.
    public sealed class GameplayActor : MonoBehaviour, IDisposable
    {
        [SerializeField] private CharacterMovementProfile movement;
        [SerializeField] private MeleeDefinition melee;
        [SerializeField] private ProjectileAbilityDefinition projectile;
        [SerializeField] private string meleeId = "unarmed-light";
        [SerializeField] private CharacterMotor motor;
        [SerializeField] private CharacterPresentation presentation;
        [SerializeField] private ProjectileImpactPresentation projectileImpact;
        [SerializeField] private AbilityInteraction interaction;
        [SerializeField] private Transform meleeOrigin;
        [SerializeField] private Transform cameraAnchor;
        [SerializeField, Min(1)] private float maximumMana = 100;
        [SerializeField, Min(0)] private float manaPerSecond = 15;
        [SerializeField, Min(0)] private float regenerationDelay = 1;
        [SerializeField, Range(1, 64)] private int projectileCapacity = 8;
        [SerializeField] private LayerMask collisionMask = ~0;
        private ActorServices services;
        private ActionCoordinator actions;
        private AbilityBudget budget;
        private MeleeCombat combat;
        private AbilityExecutor abilities;
        private ProjectileLauncher flights;
        private GameplayInputFrame input;
        private ProjectileAbilityDefinition selectedAbility;
        private bool active, disposed, jumpQueued;
        public event Action<ActionKind, HitRequest, DamageResult> HitAccepted;
        public event Action<Vector3> ProjectileCommitted;
        public event Action<ProjectileImpact> ProjectileImpacted;
        public event Action<FootContact> FootPlanted
        {
            add => presentation.FootPlanted += value;
            remove => presentation.FootPlanted -= value;
        }
        public bool IsActive => active;
        public float Mana => budget?.Mana ?? 0;
        public float MaximumMana => budget?.MaximumMana ?? maximumMana;
        public AbilityInteraction Interaction => interaction;
        public CharacterMotor Motor => motor;
        public Transform CameraAnchor => cameraAnchor;
        public Transform ModelRoot => presentation.ModelRoot;
        public int ActiveProjectiles => flights == null ? 0 : flights.ActiveCount + flights.ReservedCount;
        public ActionKind CurrentAction => actions?.Kind ?? ActionKind.None;
        public long RemainingCooldownTicks(string id) => budget?.RemainingCooldown(id, services.Clock.Tick) ?? 0;

        public AbilityFailure TryCommitUtility(string id, float cost, int cooldownTicks)
        {
            if (!active || CurrentAction != ActionKind.None || interaction.IsCapturing || services.Input.Mode != InputMode.Camera)
                return AbilityFailure.Busy;
            return budget.TryCommit(id, cost, cooldownTicks, services.Clock.Tick);
        }
        public float BaseMeleeDamage => melee.Snapshot().Damage;
        public float BaseWalkSpeed => movement.Snapshot().Walk;

        public void ConfigureLoadout(ProjectileAbilityDefinition ability, float maxMana, float speedMultiplier, float attackBonus)
        {
            if (!active || !float.IsFinite(attackBonus) || attackBonus < 0)
                throw new InvalidOperationException("Bind the actor and supply a valid attack bonus before configuring loadout.");
            selectedAbility = ability;
            budget.SetMaximum(maxMana);
            motor.SetSpeedMultiplier(speedMultiplier);
            combat.DamageBonus = attackBonus;
        }

        public void RestoreResources(float mana) => budget.RestoreMana(mana);
        public void RestoreCooldown(string id, long ticks) => budget.RestoreCooldown(id, ticks, services.Clock.Tick);

        public void ValidateAuthoring()
        {
            if (movement == null || melee == null || projectile == null || motor == null || presentation == null || interaction == null ||
                meleeOrigin == null || cameraAnchor == null || string.IsNullOrWhiteSpace(meleeId)) throw new InvalidOperationException("Actor authoring bindings are incomplete.");
            movement.Snapshot(); melee.Snapshot(); projectile.Snapshot(); presentation.Validate();
            if (!float.IsFinite(regenerationDelay) || regenerationDelay < 0 || regenerationDelay > 600) throw new InvalidOperationException("Invalid mana delay.");
        }

        public void Bind(ActorServices context)
        {
            if (active || disposed) throw new InvalidOperationException("Create a new actor instance after disposal.");
            ValidateAuthoring(); services = context;
            if (context.Clock == null || context.Input == null || context.Time == null || context.View == null || context.MovementGate == null)
                throw new InvalidOperationException("Host gameplay services are required.");
            actions = new ActionCoordinator(); budget = new AbilityBudget(maximumMana, manaPerSecond, Mathf.RoundToInt(regenerationDelay * SimulationClock.TicksPerSecond));
            var query = new ActorPhysicsQuery(transform, collisionMask);
            presentation.BindFootContactQuery(query);
            combat = new MeleeCombat(context.ActorId, meleeId, transform, meleeOrigin, melee, actions, query);
            combat.Accepted += OnMelee;
            flights = new ProjectileLauncher(transform, context.ProjectileRoot, context.StagingRoot, projectileCapacity, collisionMask, context.ProjectileObservers);
            flights.HitAccepted += OnProjectile;
            if (projectileImpact != null) projectileImpact.Initialize();
            flights.Impacted += OnImpact;
            abilities = new AbilityExecutor(context.ActorId, actions, budget, context.Clock, context.Time, flights);
            interaction.Bind(new AbilityInteractionContext(abilities, context.Input, context.View, query, presentation.CastingSocket));
            motor.Initialize(movement.Snapshot(), context.MovementGate);
            context.View.BindTarget(cameraAnchor, true);
            active = true;
        }

        public void ProcessInput(GameplayInputFrame frame, double realtime)
        {
            if (!active) return;
            interaction.AdvanceRealtime(realtime);
            input = frame;
            if (services.Input.Mode == InputMode.UI) return;
            if (interaction.IsCapturing)
            {
                var routed = services.Input.Route(frame.Pointer);
                if (routed.Mode == InputMode.Drawing) interaction.Pointer(routed.Delta);
                // Releasing a completed stroke wins when aim and draw end in the same input frame.
                if (frame.DrawReleased)
                {
                    Vector3 origin = presentation.CastingSocket.position;
                    interaction.Release();
                    if (active && abilities.Phase == AbilityPhase.Releasing && interaction.LastFailure == AbilityFailure.None)
                        ProjectileCommitted?.Invoke(origin);
                }
                else if (!frame.Aim) interaction.Cancel();
            }
            else
            {
                services.View.SetAiming(frame.Aim);
                if (frame.Aim && frame.DrawPressed) interaction.Begin((selectedAbility ? selectedAbility : projectile).Snapshot(), realtime);
                var routed = services.Input.Route(frame.Pointer);
                if (routed.Mode == InputMode.Camera) services.View.Rotate(routed.Delta);
                if (!interaction.IsCapturing && frame.Attack) combat.TryBegin();
            }
            if (services.Input.Mode == InputMode.Camera && frame.Jump) jumpQueued = true;
        }

        public void Step()
        {
            if (!active) return;
            budget.Step(services.Clock.Tick);
            Vector3 forward = services.View.Forward, right = services.View.Right;
            forward.y = 0; right.y = 0; forward.Normalize(); right.Normalize();
            Vector3 direction = forward * input.Move.y + right * input.Move.x;
            motor.Step(new MotorCommand(direction, input.Aim ? forward : direction, input.Sprint, jumpQueued,
                combat.Execution.IsRunning || abilities.Phase == AbilityPhase.Releasing, interaction.IsCapturing));
            jumpQueued = false;
            combat.Step();
            if (!active) return;
            abilities.Step(); flights.Step();
        }

        public void Present()
        {
            if (!active) return;
            ActionKind kind = ActionKind.None; float progress = 0, blend = 0;
            var execution = combat.Execution;
            if (execution.IsRunning)
            {
                kind = ActionKind.Melee;
                progress = (float)execution.ElapsedTicks / execution.Settings.MotionTicks;
                blend = (float)(execution.ElapsedTicks - execution.Settings.MotionTicks) / execution.Settings.ExitBlendTicks;
            }
            else if (abilities.Phase == AbilityPhase.Releasing)
            {
                kind = ActionKind.Ability;
                int duration = abilities.CurrentSettings.RecoveryTicks;
                int exit = abilities.CurrentSettings.ExitBlendTicks;
                int elapsed = abilities.ReleaseElapsedTicks;
                progress = (float)elapsed / (duration - exit);
                blend = exit > 0 ? (float)(elapsed - duration + exit) / exit : 0;
            }
            presentation.Evaluate(new CharacterPose(motor.RunBlend, motor.Grounded, kind, progress, blend, motor.HorizontalSpeed),
                services.Clock.Seconds);
        }

        public void ResetState()
        {
            if (!active) return;
            interaction.Cancel(); combat.Cancel(); abilities.CancelAll(); flights.CancelAll(); actions.CancelAll();
            projectileImpact?.Clear();
            presentation.ResetFootContacts();
            budget.Reset(services.Clock.Tick); motor.ResetVelocity(); input = default; jumpQueued = false;
        }

        public void SuppressInput()
        {
            input = default;
            jumpQueued = false;
        }
        private void OnMelee(HitRequest request, DamageResult result) => HitAccepted?.Invoke(ActionKind.Melee, request, result);
        private void OnProjectile(HitRequest request, DamageResult result) => HitAccepted?.Invoke(ActionKind.Ability, request, result);
        private void OnImpact(ProjectileImpact impact)
        {
            if (projectileImpact != null) projectileImpact.Play(impact);
            ProjectileImpacted?.Invoke(impact);
        }
        public void Dispose()
        {
            if (disposed) return;
            active = false; disposed = true;
            interaction?.Cancel();
            if (combat != null) { combat.Accepted -= OnMelee; combat.Dispose(); }
            abilities?.Dispose();
            if (flights != null)
            {
                flights.HitAccepted -= OnProjectile;
                flights.Impacted -= OnImpact;
                if (projectileImpact != null) projectileImpact.Clear();
                flights.Dispose();
            }
        }
        private void OnDisable() => Dispose();
        private void OnDestroy() => Dispose();
    }
}
