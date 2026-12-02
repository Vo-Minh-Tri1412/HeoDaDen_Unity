using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Feedback;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.Trajectory;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.NpcReaction.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        private ActionTiming titanStrikeTiming;
        private FoundationHealthReceiver sandboxPlayerHealth;
        private CombatFeedbackPresenter combatFeedback;
        private FoundationAudioPresenter feedbackAudio;
        private CharacterPresentation characterFeedback;
        private Func<Vector3, Vector3> strikeGround;
        private ActionKind previousFeedbackAction;
        private PlayerPanel previousFeedbackPanel;
        private SandboxEggOwner previousFeedbackEggOwner;
        private readonly HashSet<PlacedInfluence> presentedPlacements = new();
        private CastMethod lastPresentedChannel;
        private Vector3 previousPlayerPoint, previousTitanPoint;
        private float fallSpeed, titanStride;
        private bool hasFeedbackSample, previousGrounded, previousRecovery;
        private bool previousFeedbackAim;
        private bool previousFeedbackOrb;
        private int previousFireSequence;
        private MissionStage previousFeedbackStage;
        private int drawCommitFrame = -1;
        public CombatFeedbackBus Feedback { get; } = new();
        internal ActionPhase TitanStrikePhase => titan.Strike.Phase;
        internal int TitanStrikeTicksUntilContact => titan.Strike.Phase == ActionPhase.Windup
            ? titan.Strike.Timing.ActiveStart - titan.Strike.ElapsedTicks : 0;

        private void BindSandboxCombat()
        {
            sandboxPlayerHealth = actor.GetComponent<FoundationHealthReceiver>();
            if (!sandboxPlayerHealth) throw new InvalidOperationException("The sandbox actor needs a bound combat damage receiver.");
            // Preserve the sandbox's flat armor mitigation. Health ownership and evasion are shared.
            sandboxPlayerHealth.Bind(vitals, inventory, (damage, defense) => Mathf.Max(1, damage - defense));
            int windup = Mathf.Max(1, ActionTiming.ToTicks(tuning.sandboxStrikeWindup));
            int recovery = Mathf.Max(1, ActionTiming.ToTicks(tuning.attackInterval));
            titanStrikeTiming = new ActionTiming(windup, windup + 1, windup + 1, recovery - 1);
            BindSandboxFeedback();
        }

        private void BindSandboxFeedback()
        {
            var camera = view.Camera;
            camera.TryGetComponent(out combatFeedback);
            camera.TryGetComponent(out feedbackAudio);
            characterFeedback = actor.GetComponentInChildren<CharacterPresentation>();
            combatFeedback?.Bind(Feedback, time, characterFeedback ? characterFeedback.CastingSocket : actor.transform,
                actor.Interaction, () => CurrentElement ? CurrentElement.Id : null, characterFeedback);
            feedbackAudio?.Bind(Feedback);
            strikeGround = GroundForTelegraph;
            previousFeedbackEggOwner = Session.Data.sandbox.eggOwner;
            previousFireSequence = Session.Data.sandbox.fireSequence;
            previousFeedbackStage = Session.Data.stage;
            Feedback.Received += view.ReceiveMovementFeedback;
            actor.HitAccepted += PublishAttackFeedback;
            actor.ProjectileCommitted += PublishProjectileCommit;
            actor.ProjectileImpacted += PublishImpactFeedback;
            actor.AimedCastRejected += PublishCastRejection;
            actor.FootPlanted += PublishFootstep;
            Changed += PublishPanelFeedback;
        }

        private void PublishAttackFeedback(ActionKind action, HitRequest hit, DamageResult damage)
        {
            if (!damage.Applied) return;
            string element = action == ActionKind.Ability ? FeedbackElement(hit.AbilityId) : null;
            Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.DamageDealt, hit.Point, hit.Direction,
                damage.AppliedDamage, element, isKill: damage.RemainingHealth <= 0));
        }

        private void PublishProjectileCommit(Vector3 point)
        {
            int frame = Time.frameCount;
            bool drawn = view.LastCaptureReleaseFrame == frame && drawCommitFrame != frame;
            if (drawn) drawCommitFrame = frame;
            Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.CastCommitted, point, -view.Forward,
                elementId: CurrentElement ? CurrentElement.Id : null,
                delivery: drawn ? FeedbackDelivery.Drawn : FeedbackDelivery.Aimed));
        }

        private void PublishImpactFeedback(ProjectileImpact impact) =>
            Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.Impact, impact.Point, impact.Normal,
                elementId: FeedbackElement(impact.AbilityId), collider: impact.Collider));

        private void PublishCastRejection(AbilityFailure failure)
        {
            if (failure is AbilityFailure.None or AbilityFailure.Cancelled) return;
            Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.CastRejected));
        }

        private static string FeedbackElement(string abilityId)
        {
            if (string.IsNullOrEmpty(abilityId)) return null;
            const string legacyPrefix = "element.";
            int start = abilityId.StartsWith(legacyPrefix, StringComparison.Ordinal) ? legacyPrefix.Length : 0;
            int end = abilityId.IndexOf('.', start);
            if (end <= start) return null;
            string id = abilityId.Substring(start, end - start);
            return id == "cold" ? "ice" : id;
        }

        private void PublishFootstep(FootContact contact)
        {
            if (Mounted) return;
            string surface = FootstepSurface(contact);
            Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.Footstep, contact.Position, contact.Normal,
                cueId: "move.footstep." + surface, intensity: Mathf.Lerp(.65f, 1, contact.MovementBlend)));
        }

        private string FootstepSurface(FootContact contact)
        {
            if (!contact.Collider) return field.Progress(contact.Position) < .5f ? "snow" : "grass";
            if (contact.Collider is TerrainCollider terrain && terrain.terrainData)
            {
                var data = terrain.terrainData;
                var size = data.size;
                var local = contact.Position - terrain.transform.position;
                int x = Mathf.Clamp((int)(local.x / size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
                int z = Mathf.Clamp((int)(local.z / size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);
                float[,,] weights = data.GetAlphamaps(x, z, 1, 1);
                int strongest = 0;
                for (int i = 1; i < weights.GetLength(2); i++)
                    if (weights[0, 0, i] > weights[0, 0, strongest]) strongest = i;
                var layers = data.terrainLayers;
                if (strongest < layers.Length && layers[strongest] && TrySurfaceCue(layers[strongest].name, out var surface))
                    return surface;
                return field.Progress(contact.Position) < .5f ? "snow" : "grass";
            }
            var material = contact.Collider.sharedMaterial;
            return TrySurfaceCue(material ? material.name : contact.Collider.name, out var cue) ? cue : "stone";
        }

        private static bool TrySurfaceCue(string name, out string surface)
        {
            foreach (var candidate in FootstepSurfaces)
            {
                if (!name.Contains(candidate, StringComparison.OrdinalIgnoreCase)) continue;
                surface = candidate;
                return true;
            }
            surface = null;
            return false;
        }

        private static readonly string[] FootstepSurfaces = { "snow", "grass", "dirt", "stone", "wood", "ice", "water" };

        private void PublishPanelFeedback()
        {
            if (State.Panel == previousFeedbackPanel) return;
            string cue = State.Panel == PlayerPanel.None ? "ui.panel_close" :
                previousFeedbackPanel == PlayerPanel.None ? "ui.panel_open" : "ui.tab_switch";
            previousFeedbackPanel = State.Panel;
            Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.Ui, cueId: cue));
        }

        private void ApplySandboxThreat()
        {
            var data = Session.Data;
            var behavior = data.sandbox;
            var strike = titan.Strike;
            if (!Session.IsField || !behavior.titanPursuing || data.titanHp <= 0)
            {
                strike.Cancel();
                return;
            }
            if (strike.IsRunning)
            {
                strike.Step();
                if (strike.Phase != ActionPhase.Active) return;
            }
            Vector3 player = actor.transform.position;
            bool canStrike = Vector3.Distance(player, data.titan) <= tuning.sandboxStrikeRange &&
                !Physics.Linecast(data.titan + Vector3.up * 2.25f, player + Vector3.up, blockers, QueryTriggerInteraction.Ignore);
            if (!strike.IsRunning)
            {
                if (canStrike && titan.BeginTelegraphedStrike(titanStrikeTiming))
                    Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.TitanWindup, data.titan));
                return;
            }
            Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.TitanSlam, data.titan, Vector3.down, heavy: true));
            if (!canStrike)
            {
                Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.TitanMiss, data.titan));
                Say("The Blue missed.");
                return;
            }

            const int titanActorId = 2;
            var contact = new HitRequest(titanActorId, strike.ExecutionId, "the-blue.strike", tuning.meleeThreat,
                player + Vector3.up, (player - data.titan).normalized);
            var damage = sandboxPlayerHealth.ReceiveHit(contact);
            if (damage.Evaded)
            {
                Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.Evaded, contact.Point, contact.Direction,
                    heavy: true));
                Say("Dodged The Blue's strike.");
                return;
            }
            if (!damage.Applied) return;
            bool lethal = damage.RemainingHealth <= 0;
            Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.DamageTaken, contact.Point, contact.Direction,
                damage.AppliedDamage, isKill: lethal, heavy: true));
            Say("The Blue counterattacked.");
            if (damage.RemainingHealth > 0) return;
            behavior.titanPursuing = false;
            strike.Cancel();
            CheckDeath();
        }

        private Vector3 GroundForTelegraph(Vector3 point)
        {
            if (field.TrySurface(point, out var surface)) point.y = Mathf.Max(point.y - 12, surface.point.y);
            return point + Vector3.up * .08f;
        }

        private void ObserveFeedback()
        {
            var data = Session.Data;
            Vector3 player = actor.transform.position;
            float hour = sandbox.WorldHour;
            feedbackAudio?.SetArea(field.Progress(player) < .5f, hour < 6 || hour >= 19, data.sandbox.titanPursuing);
            feedbackAudio?.SetChannelMana(actor.MaximumMana > 0 ? actor.Mana / actor.MaximumMana : 1);
            if (combatFeedback)
            {
                if (titan.Strike.Phase == ActionPhase.Windup)
                {
                    int left = TitanStrikeTicksUntilContact;
                    combatFeedback.ShowStrike(data.titan, tuning.sandboxStrikeRange,
                        1 - (float)left / titanStrikeTiming.ActiveStart, left * SimulationClock.StepSeconds <= .08,
                        strikeGround);
                }
                else combatFeedback.HideStrike();
                combatFeedback.UpdateChannel(channel?.Point);
            }

            if (channelMethod != lastPresentedChannel)
            {
                if (lastPresentedChannel != null) Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.ChannelEnded));
                lastPresentedChannel = channelMethod;
                if (channel != null && channelElement)
                    Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.CastCommitted, channel.Point, elementId: channelElement.Id,
                        delivery: FeedbackDelivery.Channelled, radius: channelCast.Radius));
            }

            presentedPlacements.RemoveWhere(effect => !effect.IsActive);
            foreach (var placement in placed)
            {
                if (!presentedPlacements.Add(placement)) continue;
                var method = FirstMethod(CastDelivery.Placed);
                Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.CastCommitted, placement.Point,
                    elementId: CurrentElement ? CurrentElement.Id : null, delivery: FeedbackDelivery.Placed,
                    radius: method ? method.Radius : 0));
            }

            var eggOwner = data.sandbox.eggOwner;
            if (eggOwner != previousFeedbackEggOwner)
            {
                if (eggOwner == SandboxEggOwner.Player)
                    Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.Pickup, player, heavy: true, cueId: "world.egg_pickup"));
                else if (previousFeedbackEggOwner == SandboxEggOwner.Player && eggOwner == SandboxEggOwner.Ground && !recovering)
                    Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.Use, data.sandbox.eggPosition, heavy: true, cueId: "world.egg_place"));
                previousFeedbackEggOwner = eggOwner;
            }
            if (sandbox.Orb.Active != previousFeedbackOrb)
            {
                previousFeedbackOrb = sandbox.Orb.Active;
                Feedback.Publish(new CombatFeedbackEvent(previousFeedbackOrb ? FeedbackKind.CastCommitted : FeedbackKind.Use,
                    player, elementId: "light", delivery: previousFeedbackOrb ? FeedbackDelivery.Placed : FeedbackDelivery.None,
                    cueId: previousFeedbackOrb ? "magic.orb_enter" : "magic.orb_exit"));
            }
            if (data.sandbox.fireSequence != previousFireSequence)
            {
                previousFireSequence = data.sandbox.fireSequence;
                if (data.sandbox.fireUntil > data.clock)
                    Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.CastCommitted, data.sandbox.firePosition,
                        elementId: "fire", delivery: FeedbackDelivery.Placed, cueId: "magic.campfire_ignite"));
            }
            if (data.stage != previousFeedbackStage)
            {
                previousFeedbackStage = data.stage;
                if (data.stage == MissionStage.Recorded)
                    Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.Ui, cueId: "mus.outcome_recorded"));
            }

            bool grounded = actor.Motor.Grounded;
            Vector3 displacement = player - previousPlayerPoint;
            float ySpeed = displacement.y / (float)SimulationClock.StepSeconds;
            if (hasFeedbackSample && !recovering && !previousRecovery && displacement.sqrMagnitude < 4)
            {
                if (!grounded && previousGrounded && ySpeed > .5f)
                    Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.Jump, player));
                else if (grounded && !previousGrounded && fallSpeed >= 4)
                    Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.Land, player, heavy: fallSpeed > 8));
                fallSpeed = grounded ? 0 : Mathf.Max(fallSpeed, -ySpeed);
            }
            else fallSpeed = 0;
            if (previousRecovery && !recovering && characterFeedback) characterFeedback.ClearReaction();
            previousPlayerPoint = player;
            previousGrounded = grounded;
            previousRecovery = recovering;

            bool running = actor.Motor.RunBlend > .82f && !recovering;
            view.UpdateMovementFeel(running && !Mounted, running && Mounted);
            bool aiming = view.IsAiming && !view.IsFrozen;
            if (aiming && !previousFeedbackAim)
                Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.AimStarted, player));
            previousFeedbackAim = aiming;
            ActionKind action = actor.CurrentAction;
            if (action != previousFeedbackAction)
            {
                if (action == ActionKind.Dodge) Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.Dodge, player));
                else if (action == ActionKind.Melee) Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.MeleeSwing, player));
                previousFeedbackAction = action;
            }

            float travel = Vector3.Distance(previousTitanPoint, data.titan);
            if (hasFeedbackSample && travel < 2) titanStride += travel;
            previousTitanPoint = data.titan;
            hasFeedbackSample = true;
            if (titanStride >= 2.4f)
            {
                titanStride -= 2.4f;
                Feedback.Publish(new CombatFeedbackEvent(FeedbackKind.TitanFootstep, data.titan));
            }
        }

        private void CheckOddEgg(SandboxState state, double now)
        {
            if (state.guardCheckedEgg && (state.guardCheckedPosition - state.eggPosition).sqrMagnitude < .36f) return;
            foreach (var guard in witnesses)
            {
                if (!guard.CanInvestigate(Session) || !guard.SeesObject(sandboxEggTarget)) continue;
                state.guardCheckedEgg = true;
                state.guardCheckedPosition = state.eggPosition;
                guard.Investigate(state.eggPosition, now, ClueOrigin.Perceived);
                bool companion = RelayInvestigation(guard, state.eggPosition, now);
                Say(companion ? "Guard spotted something strange and called backup." : "Guard is inspecting something strange.");
                return;
            }
        }

        private void RelayFieldStimulus(MissionWitnessView origin, MissionSignal signal) =>
            RelayInvestigation(origin, signal.position, Session.Data.clock);

        private bool RelayInvestigation(MissionWitnessView origin, Vector3 point, double now)
        {
            MissionWitnessView recipient = null;
            float nearest = 18 * 18;
            foreach (var other in witnesses)
            {
                if (other == origin || !other.CanInvestigate(Session) || other.HasLiveInvestigation(now) ||
                    !field.World.IsReadyAt(other.transform.position)) continue;
                float distance = (other.transform.position - origin.transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                recipient = other;
                nearest = distance;
            }
            if (!recipient) return false;
            recipient.Investigate(point, now, ClueOrigin.Reported, origin.Identity);
            return true;
        }

        private void ObserveSandbox()
        {
            ObserveFeedback();
            double now = Session.Data.clock;
            if (now < nextObservation) return;
            nextObservation = now + .2;
            Transform eyes = view.Camera.transform;
            float range = (sandbox.Orb.Active ? sandbox.Orb.SightRange : tuning.scoutRange) * field.Visibility;
            var state = Session.Data.sandbox;

            Record(titanTarget, "the-blue", SandboxObservationKind.TheBlue, true, titan.Activity);
            foreach (var guard in sandbox.Orb.WatchTargets)
            {
                if (!guard || !guard.TryGetComponent<MissionWitnessView>(out var witness) || !witness.Presence) continue;
                Record(guard, witness.Identity, SandboxObservationKind.Guard, true, "Spotted");
            }
            string eggDetail = state.eggOwner switch
            {
                SandboxEggOwner.TheBlue => "Held by The Blue",
                SandboxEggOwner.Nest => "In nest",
                _ => "On the ground"
            };
            Record(sandboxEggTarget, "the-blue-egg", SandboxObservationKind.Egg, false, eggDetail);
            if (state.EggOnGround) CheckOddEgg(state, now);

            void Record(ReactionTarget target, string id, SandboxObservationKind kind, bool heading, string detail)
            {
                if (!target || !target.isActiveAndEnabled) return;
                var sight = scout.Sample(eyes, target, range, Mathf.Clamp(view.Camera.fieldOfView, 1, 170), blockers);
                if (!sight.Visible) return;
                var point = target.transform.position;
                state.Remember(id, kind, point, heading ? target.transform.eulerAngles.y : 0, heading, detail, now);
            }
        }
    }
}
