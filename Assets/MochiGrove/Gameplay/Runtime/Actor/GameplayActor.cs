using System;
using System.Collections.Generic;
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
        [SerializeField] private DodgeDefinition dodge;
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
        private DodgeExecution evade;
        private readonly ActionInputBuffer actionInput = new();
        private const int ActionBufferTicks = 8;
        private AbilityExecutor abilities;
        private ProjectileLauncher flights;
        private GameplayInputFrame input;
        private ProjectileAbilityDefinition selectedAbility;
        private ProjectileSettings? elementDrawing;
        private ProjectileSettings? elementAimed;
        private readonly Dictionary<GameObject, Queue<PatchTimedVfx>> impactPool = new();
        private bool elementInput;
        private bool active, disposed, jumpQueued;
        private ICharacterActionView actionView;
        private Func<bool> startExternalMelee;
        private long externalMeleeNumber, externalMeleeStart;
        public CharacterPresentation Presentation => presentation;
        public string MeleeId => meleeId;
        public ActionTiming MeleeTiming => melee.Snapshot().Timing;
        public MeleeSettings MeleeTuning => melee.Snapshot();
        public float MeleeDamageBonus => combat.DamageBonus;
        public Vector3 MeleeContactOrigin => meleeOrigin.position;
        public LayerMask CollisionMask => collisionMask;
        public ActionCoordinator ActionGate => actions;
        public AbilityBudget Budget => budget;

        public void BindMeleeOwner(Func<bool> start) =>
            startExternalMelee = start ?? throw new ArgumentNullException(nameof(start));

        public void BeginExternalMeleePresentation()
        {
            externalMeleeNumber = actions.ActiveExecutionNumber;
            externalMeleeStart = services.Clock.Tick;
        }

        public void ReportMeleeHit(in HitRequest hit, in DamageResult damage) => OnMelee(hit, damage);

        public void BindActionView(ICharacterActionView view)
        {
            actionView = view;
            presentation.BindActionView(view);
        }
        public event Action<ActionKind, HitRequest, DamageResult> HitAccepted;
        public event Action<Vector3, bool> ProjectileCommitted;
        public event Action<AbilityFailure> AimedCastRejected;
        public event Action<ProjectileImpact> ProjectileImpacted;
        public event Action<FootContact> FootPlanted
        {
            add => presentation.FootPlanted += value;
            remove => presentation.FootPlanted -= value;
        }
        public bool IsActive => active;
        public int ActorId => services.ActorId;
        public float Mana => budget?.Mana ?? 0;
        public float MaximumMana => budget?.MaximumMana ?? maximumMana;
        public AbilityInteraction Interaction => interaction;
        public CharacterMotor Motor => motor;
        public Transform CameraAnchor => cameraAnchor;
        public Transform ModelRoot => presentation.ModelRoot;
        public int ActiveProjectiles => flights == null ? 0 : flights.ActiveCount + flights.ReservedCount;
        public ActionKind CurrentAction => actions?.Kind ?? ActionKind.None;
        public ActionPhase CurrentActionPhase
        {
            get
            {
                if (combat?.Execution.IsRunning == true) return combat.Execution.Phase;
                if (CurrentAction == ActionKind.Melee && externalMeleeNumber > 0)
                {
                    long elapsed = services.Clock.Tick - externalMeleeStart;
                    var timing = MeleeTiming;
                    return elapsed < timing.ActiveStart ? ActionPhase.Windup :
                        elapsed < timing.ActiveEnd ? ActionPhase.Active : ActionPhase.Recovery;
                }
                if (evade?.Timeline.IsRunning == true) return evade.Timeline.Phase;
                return abilities?.Phase switch
                {
                    AbilityPhase.CollectingInput => ActionPhase.Windup,
                    AbilityPhase.Releasing => ActionPhase.Recovery,
                    _ => ActionPhase.None
                };
            }
        }
        public bool EvadesHits => active && evade?.EvadesHits == true;
        public long RemainingCooldownTicks(string id) => budget?.RemainingCooldown(id, services.Clock.Tick) ?? 0;

        public AbilityFailure TryCommitUtility(string id, float cost, int cooldownTicks)
        {
            if (!active || CurrentAction != ActionKind.None || interaction.IsCapturing || services.Input.Mode != InputMode.Camera)
                return AbilityFailure.Busy;
            return budget.TryCommit(id, cost, cooldownTicks, services.Clock.Tick);
        }
        public float BaseMeleeDamage => melee.Snapshot().Damage;
        public AbilityFailure TryExecuteUtility<T>(string id, float cost, int cooldownTicks,
            PrepareAbilityEffect<T> prepare, out T effect) where T : class, IDisposable
        {
            effect = null;
            if (!active || interaction.IsCapturing || services.Input.Mode != InputMode.Camera)
                return AbilityFailure.Busy;
            return abilities.TryExecuteUtility(id, cost, cooldownTicks, prepare, out effect);
        }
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

        public void SelectElementDrawing(ProjectileSettings? drawing) => SelectElement(drawing, null);

        /// <summary>Element mode: the drawn (hold draw) and aimed (aim + attack) deliveries of the selected element.</summary>
        public void SelectElement(ProjectileSettings? drawing, ProjectileSettings? aimed)
        {
            if (interaction.IsCapturing) interaction.Cancel();
            elementInput = true;
            elementDrawing = drawing;
            elementAimed = aimed;
        }
        public void RestoreCooldown(string id, long ticks) => budget.RestoreCooldown(id, ticks, services.Clock.Tick);

        public void ValidateAuthoring()
        {
            if (movement == null || melee == null || projectile == null || motor == null || presentation == null || interaction == null ||
                meleeOrigin == null || cameraAnchor == null || string.IsNullOrWhiteSpace(meleeId)) throw new InvalidOperationException("Actor authoring bindings are incomplete.");
            movement.Snapshot(); melee.Snapshot(); projectile.Snapshot(); presentation.Validate();
            if (dodge) dodge.Snapshot();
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
            evade = dodge ? new DodgeExecution(actions, dodge) : null;
            combat.Accepted += OnMelee;
            flights = new ProjectileLauncher(transform, context.ProjectileRoot, context.StagingRoot, projectileCapacity, collisionMask, context.ProjectileObservers);
            flights.HitAccepted += OnProjectile;
            if (projectileImpact != null) projectileImpact.Initialize();
            flights.Impacted += OnImpact;
            abilities = new AbilityExecutor(context.ActorId, actions, budget, context.Clock, context.Time, flights);
            interaction.Bind(new AbilityInteractionContext(abilities, context.Input, context.View, query, presentation.CastOrigin));
            motor.Initialize(movement.Snapshot(), context.MovementGate);
            context.View.BindTarget(cameraAnchor, true);
            active = true;
        }

        public void PrewarmProjectileView(ProjectileSettings settings) =>
            flights.PrewarmFirstView(settings.VisualPrefab);

        public void ProcessInput(GameplayInputFrame frame, double realtime)
        {
            if (!active) return;
            interaction.AdvanceRealtime(realtime);
            input = frame;
            if (services.Input.Mode == InputMode.UI)
            {
                SuppressInput();
                return;
            }
            bool wantsDodge = frame.Dodge && evade != null && motor.Grounded;
            if (wantsDodge)
            {
                if (interaction.IsCapturing) interaction.Cancel();
                Vector3 direction = CameraDirection(frame.Move);
                if (direction.sqrMagnitude < .001f) direction = -transform.forward;
                actionInput.Press(ActionKind.Dodge, direction, services.Clock.Tick, ActionBufferTicks);
            }
            if (interaction.IsCapturing)
            {
                var routed = services.Input.Route(frame.Pointer);
                if (routed.Mode == InputMode.Drawing) interaction.Pointer(routed.Delta);
                // Releasing a completed stroke wins when aim and draw end in the same input frame.
                if (frame.DrawReleased)
                {
                    Vector3 origin = presentation.CastOrigin.position;
                    interaction.Release();
                    if (active && abilities.Phase == AbilityPhase.Releasing && interaction.LastFailure == AbilityFailure.None)
                        PublishCastCommit(origin, true);
                }
                else if (!elementInput && !frame.Aim) interaction.Cancel();
            }
            else
            {
                services.View.SetAiming(frame.Aim);
                if (!wantsDodge && (elementInput || frame.Aim) && frame.DrawPressed)
                {
                    var drawing = elementInput ? elementDrawing : (selectedAbility ? selectedAbility : projectile).Snapshot();
                    if (drawing.HasValue)
                    {
                        interaction.Begin(drawing.Value, realtime);
                        UpdateActionView();
                        if (interaction.IsCapturing) actionInput.Clear();
                        else if (elementInput && interaction.LastFailure != AbilityFailure.None)
                            AimedCastRejected?.Invoke(interaction.LastFailure);
                    }
                }
                var routed = services.Input.Route(frame.Pointer);
                if (routed.Mode == InputMode.Camera) services.View.Rotate(routed.Delta);
                if (!wantsDodge && !interaction.IsCapturing && frame.Attack)
                {
                    var ability = selectedAbility ? selectedAbility : projectile;
                    ProjectileSettings? aimed = elementInput ? elementAimed : ability.AllowsAimedCast ? ability.Snapshot() : null;
                    if (frame.Aim && aimed.HasValue)
                    {
                        Vector3 origin = presentation.CastOrigin.position;
                        var result = interaction.CastAimed(aimed.Value);
                        if (result == AbilityFailure.None)
                        {
                            actionInput.Clear();
                            PublishCastCommit(origin, false);
                        }
                        else AimedCastRejected?.Invoke(result);
                    }
                    else actionInput.Press(ActionKind.Melee, Vector3.zero, services.Clock.Tick, ActionBufferTicks);
                }
            }
            if (!wantsDodge && services.Input.Mode == InputMode.Camera && frame.Jump) jumpQueued = true;
            UpdateActionView();
        }

        public void Step()
        {
            if (!active) return;
            budget.Step(services.Clock.Tick);
            StartBufferedAction();
            UpdateActionView();
            Vector3 actionDisplacement = evade?.Step() ?? Vector3.zero;
            Vector3 direction = CameraDirection(input.Move);
            motor.Step(new MotorCommand(direction, input.Aim ? services.View.Forward : direction, input.Sprint, jumpQueued,
                CurrentAction == ActionKind.Melee || abilities.Phase == AbilityPhase.Releasing || evade?.Timeline.IsRunning == true,
                interaction.IsCapturing, actionDisplacement));
            jumpQueued = false;
            combat.Step();
            if (!active) return;
            abilities.Step(); flights.Step();
            UpdateActionView();
            presentation.StepLocomotion(motor.transform.position, motor.LocalVelocity, motor.Grounded,
                CurrentAction == ActionKind.None, services.Clock.Tick, motor.RunBlend);
        }

        private Vector3 CameraDirection(Vector2 move)
        {
            Vector3 forward = services.View.Forward, right = services.View.Right;
            forward.y = 0; right.y = 0;
            return forward.normalized * move.y + right.normalized * move.x;
        }

        private void StartBufferedAction()
        {
            var requested = actionInput.Read(services.Clock.Tick);
            if (requested == ActionKind.None || services.Input.Mode != InputMode.Camera) return;
            if (requested == ActionKind.Dodge)
            {
                if (!motor.Grounded)
                {
                    actionInput.Clear();
                    return;
                }
                if (combat.Execution.Phase == ActionPhase.Recovery && combat.Execution.Settings.CanDodgeInRecovery)
                    combat.Cancel();
                if (evade.TryBegin(actionInput.Direction))
                {
                    actionInput.Clear();
                    jumpQueued = false;
                }
            }
            else if (startExternalMelee == null ? combat.TryBegin() : startExternalMelee()) actionInput.Clear();
        }

        public void Present()
        {
            if (!active) return;
            ActionKind kind = ActionKind.None; float progress = 0, blend = 0;
            var execution = combat.Execution;
            if (execution.IsRunning)
            {
                kind = ActionKind.Melee;
                progress = execution.MotionProgress;
                blend = execution.ExitBlend;
            }
            else if (CurrentAction == ActionKind.Melee && externalMeleeNumber > 0)
            {
                kind = ActionKind.Melee;
                var timing = MeleeTiming;
                long elapsed = services.Clock.Tick - externalMeleeStart;
                progress = (float)elapsed / timing.MotionEnd;
                blend = timing.ExitBlend > 0 ? Mathf.Clamp01((float)(elapsed - timing.MotionEnd) / timing.ExitBlend) : 0;
            }
            else if (evade?.Timeline.IsRunning == true)
            {
                kind = ActionKind.Dodge;
                progress = evade.Timeline.MotionProgress;
                blend = evade.Timeline.ExitBlend;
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
            else if (actionView != null && abilities.Phase == AbilityPhase.CollectingInput)
            {
                kind = ActionKind.Ability;
            }
            presentation.Evaluate(new CharacterPose(motor.RunBlend, motor.Grounded, kind, progress, blend, motor.HorizontalSpeed, motor.Rising),
                services.Clock.Seconds);
        }

        public void ResetState()
        {
            if (!active) return;
            InterruptActions();
            flights.CancelAll();
            projectileImpact?.Clear();
            presentation.ResetFootContacts();
            budget.Reset(services.Clock.Tick); motor.ResetVelocity(); input = default; jumpQueued = false;
        }

        public void SuppressInput()
        {
            input = default;
            jumpQueued = false;
            actionInput.Clear();
        }

        public void InterruptActions()
        {
            if (!active) return;
            SuppressInput();
            interaction.Cancel();
            combat.Cancel();
            evade?.Timeline.Cancel();
            abilities.CancelAll();
            actions.CancelAll();
            actionView?.End(services.Clock.Tick);
        }
        private void UpdateActionView()
        {
            if (actionView == null) return;
            long tick = services.Clock.Tick;
            var execution = combat.Execution;
            if (execution.IsRunning)
                actionView.ReadMelee(meleeId, execution.ExecutionId, execution.Settings.Timing, execution.ElapsedTicks, tick);
            else if (CurrentAction == ActionKind.Melee && externalMeleeNumber > 0)
                actionView.ReadMelee(meleeId, externalMeleeNumber, MeleeTiming, (int)(tick - externalMeleeStart), tick);
            else if (abilities.Phase == AbilityPhase.CollectingInput)
                actionView.ReadCast(abilities.ExecutionNumber, tick);
            else if (abilities.Phase == AbilityPhase.None)
                actionView.End(tick);
        }

        private void PublishCastCommit(Vector3 origin, bool drawn)
        {
            var settings = abilities.CurrentSettings;
            actionView?.CommitCast(abilities.ExecutionNumber, services.Clock.Tick,
                settings.RecoveryTicks - settings.ExitBlendTicks, settings.RecoveryTicks);
            ProjectileCommitted?.Invoke(origin, drawn);
        }

        private void OnMelee(HitRequest request, DamageResult result)
        {
            if (result.Applied && actionView != null)
            {
                UpdateActionView();
                actionView.CommitMeleeContact(services.Clock.Tick);
            }
            HitAccepted?.Invoke(ActionKind.Melee, request, result);
        }
        private void OnProjectile(HitRequest request, DamageResult result) => HitAccepted?.Invoke(ActionKind.Ability, request, result);
        private void OnImpact(ProjectileImpact impact)
        {
            if (impact.VisualPrefab)
            {
                Vector3 pos = impact.Point + impact.Normal * .06f;
                Quaternion rot = impact.Normal.sqrMagnitude > 0.001f
                    ? Quaternion.FromToRotation(Vector3.up, impact.Normal.normalized)
                    : Quaternion.identity;
                if (!impactPool.TryGetValue(impact.VisualPrefab, out var queue))
                {
                    queue = new Queue<PatchTimedVfx>();
                    impactPool[impact.VisualPrefab] = queue;
                }
                PatchTimedVfx timed = null;
                while (queue.Count > 0 && timed == null)
                {
                    var candidate = queue.Dequeue();
                    if (candidate != null) timed = candidate;
                }
                if (timed != null)
                {
                    timed.Restart(pos, rot);
                }
                else
                {
                    var burst = Instantiate(impact.VisualPrefab, pos, rot, services.ProjectileRoot);
                    if (burst.TryGetComponent<PatchTimedVfx>(out var pooled))
                    {
                        var ownerQueue = queue;
                        pooled.SetPoolCallback(v =>
                        {
                            if (!disposed && v != null && ownerQueue.Count < 4)
                                ownerQueue.Enqueue(v);
                            else if (v != null)
                                Destroy(v.gameObject);
                        });
                    }
                    else
                    {
                        Destroy(burst, .4f);
                    }
                }
            }
            else if (projectileImpact != null && !impact.SuppressDefaultPresentation) projectileImpact.Play(impact);
            ProjectileImpacted?.Invoke(impact);
        }
        public void Dispose()
        {
            if (disposed) return;
            active = false; disposed = true;
            foreach (var queue in impactPool.Values)
            {
                while (queue.Count > 0)
                {
                    var item = queue.Dequeue();
                    if (item != null) Destroy(item.gameObject);
                }
            }
            impactPool.Clear();
            interaction?.Cancel();
            actionInput.Clear();
            evade?.Timeline.Cancel();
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
