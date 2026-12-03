using System;
using MochiGrove.Gameplay.Runtime.Localization;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MochiGrove.TitanMission.Integration
{
    /// <summary>
    /// Element x cast method dispatch. The selected element (hotbar 1-7) chooses WHAT is cast; each authored
    /// <see cref="CastMethod"/> chooses HOW (draw, aim, place, channel, and future combos). Results come from the
    /// element's influences meeting the world; this class only delivers them and emits the traces the world can read.
    /// </summary>
    public sealed partial class TitanMissionHost
    {
        [Tooltip("Cast methods available to every element. Add an asset to add a combo.")]
        [SerializeField] private CastMethod[] castMethods = Array.Empty<CastMethod>();
        private readonly List<PlacedInfluence> placed = new();
        private readonly Dictionary<string, InputAction> castInputs = new(StringComparer.Ordinal);
        private PlacedInfluence channel;
        private CastMethod channelMethod;
        private PlacedCast channelCast;
        private MagicElement channelElement;
        private long castSequence;

        private void EnableCastMethods()
        {
            foreach (var method in castMethods)
            {
                if (!method) throw new InvalidOperationException("Cast method list has an empty entry.");
                method.Validate();
                if (method.Delivery is not (CastDelivery.Placed or CastDelivery.Channelled)) continue;
                var trigger = method.Trigger.Clone();
                castInputs.Add(method.Id, trigger);
                trigger.Enable();
            }
            for (int slot = 1; slot <= elements.Count; slot++)
            {
                var element = elements.Get(slot);
                if (element.Drawing && inventory.Unlocked(element.Drawing.Id))
                    actor.PrewarmProjectileView(element.CreateDrawing());
            }
            actor.ProjectileCommitted += OnElementProjectileCommitted;
        }

        private void DisableCastMethods()
        {
            foreach (var trigger in castInputs.Values) trigger.Dispose();
            castInputs.Clear();
            if (actor) actor.ProjectileCommitted -= OnElementProjectileCommitted;
            EndChannel();
            foreach (var effect in placed) effect.Dispose();
            placed.Clear();
        }

        private CastMethod FirstMethod(CastDelivery delivery)
        {
            foreach (var method in castMethods) if (method && method.Delivery == delivery) return method;
            return null;
        }

        /// <summary>Drawn and aimed deliveries are run by the actor; give it the composed settings for this element.</summary>
        private void UpdateElementDrawing(MagicElement element)
        {
            if (!element || !element.Drawing || !inventory.Unlocked(element.Drawing.Id)) { actor.SelectElement(null, null); return; }
            var drawn = FirstMethod(CastDelivery.Drawn);
            var aimed = FirstMethod(CastDelivery.Aimed);
            actor.SelectElement(drawn ? SpellComposer.Projectile(element, drawn) : element.CreateDrawing(),
                aimed ? SpellComposer.Projectile(element, aimed) : null);
        }

        /// <summary>True when a modifier-based trigger is being held, so a plain draw must not start.</summary>
        private bool CastModifierHeld => commands.AlternateModifier;

        private void ReadCastMethods()
        {
            var element = CurrentElement;
            if (!element || actor.Interaction.IsCapturing || Session.Data.restUntil > Session.Data.clock) { EndChannel(); return; }
            foreach (var method in castMethods)
            {
                if (!castInputs.TryGetValue(method.Id, out var trigger)) continue;
                if (method.Delivery == CastDelivery.Placed && trigger.WasPerformedThisFrame()) CastPlaced(element, method);
                else if (method.Delivery == CastDelivery.Channelled)
                {
                    if (trigger.WasPressedThisFrame()) BeginChannel(element, method);
                    else if (channelMethod == method && !trigger.IsPressed()) EndChannel();
                }
            }
        }

        private void CastPlaced(MagicElement element, CastMethod method)
        {
            if (SpellComposer.TryOverride(element, method, HasProgressFlag, out var special))
            {
                if (!inventory.Unlocked(special.Id)) { Say(GameStrings.Get("notice.cast_spell_locked")); return; }
                sandbox.ReleaseMatter();
                var outcome = sandbox.CastUtility(special);
                if (outcome != AbilityFailure.None) OnAimedCastRejected(outcome);
                else RecordAgentCast(element.Id, CastDelivery.Placed);
                return;
            }
            if (!element.Drawing || !inventory.Unlocked(element.Drawing.Id)) { Say(GameStrings.Get("notice.cast_element_locked")); return; }
            var cast = SpellComposer.Placed(element, method);
            if (!cast.HasValue) { Say(GameStrings.Format("notice.cast_no_placement", element.DisplayName)); return; }
            if (!AimPoint(cast.Value.Range, out var point, out var heading)) { Say(GameStrings.Get("notice.cast_target_out_of_reach")); return; }
            var result = actor.TryExecuteUtility(cast.Value.SkillId, cast.Value.Mana, cast.Value.CooldownTicks,
                (out PlacedInfluence effect) => Open(cast.Value, point, heading, out effect), out var opened);
            if (result != AbilityFailure.None) { OnAimedCastRejected(result); return; }
            placed.Add(opened);
            RecordAgentCast(element.Id, CastDelivery.Placed);
            EmitTraces(element, point, cast.Value.Seconds);
        }

        private void BeginChannel(MagicElement element, CastMethod method)
        {
            EndChannel();
            if (!element.Drawing || !inventory.Unlocked(element.Drawing.Id)) { Say(GameStrings.Get("notice.cast_element_locked")); return; }
            var cast = SpellComposer.Placed(element, method);
            if (!cast.HasValue || !AimPoint(cast.Value.Range, out var point, out var heading)) return;
            var result = actor.TryExecuteUtility(cast.Value.SkillId, cast.Value.Mana, cast.Value.CooldownTicks,
                (out PlacedInfluence effect) => Open(cast.Value, point, heading, out effect), out var opened);
            if (result != AbilityFailure.None) { OnAimedCastRejected(result); return; }
            channel = opened; channelMethod = method; channelCast = cast.Value; channelElement = element;
            channelQualifiers = new[] { element.Id, DeliveryTag(CastDelivery.Channelled) };
            EmitTraces(element, point, cast.Value.Seconds);
        }

        private void EndChannel()
        {
            channel?.Dispose();
            channel = null; channelMethod = null; channelElement = null;
        }

        /// <summary>Simulation tick: advance placed effects; a held channel follows the aim and drains mana per second.</summary>
        private void StepCasting(float dt)
        {
            for (int i = placed.Count - 1; i >= 0; i--)
            {
                placed[i].Step(dt);
                if (!placed[i].IsActive) { placed[i].Dispose(); placed.RemoveAt(i); }
            }
            if (channel == null) return;
            if (actor.TryCommitUtility(channelCast.SkillId + ".hold", channelCast.ManaPerSecond * dt, 0) != AbilityFailure.None)
            { Say(GameStrings.Get("notice.cast_channel_mana")); EndChannel(); return; }
            if (AimPoint(channelCast.Range, out var point, out var heading)) channel.MoveTo(point, heading);
            channel.Step(dt);
            if (!channel.IsActive)
            {
                // Re-open the next segment while the trigger stays held (influences have bounded lifetimes).
                var element = channelElement;
                channel.Dispose();
                channel = null;
                if (Open(channelCast, point, heading, out var next) != AbilityFailure.None) { EndChannel(); return; }
                channel = next;
                EmitTraces(element, point, channelCast.Seconds);
            }
        }

        private AbilityFailure Open(in PlacedCast cast, Vector3 point, Vector3 heading, out PlacedInfluence effect)
        {
            effect = null;
            try
            {
                effect = PlacedInfluence.Open(cast.Influences, sandbox.InfluenceWorld, blockers, actor.ActorId, ++castSequence,
                    point, heading, cast.Radius, cast.Seconds);
                return AbilityFailure.None;
            }
            catch (Exception problem)
            {
                Debug.LogWarning("[Titan Mission] Placed cast could not open: " + problem.Message, this);
                return AbilityFailure.InvalidRequest;
            }
        }

        private bool AimPoint(float range, out Vector3 point, out Vector3 heading)
        {
            var ray = view.Camera.ViewportPointToRay(new Vector3(.5f, .5f));
            heading = ray.direction;
            float reach = range + Vector3.Distance(ray.origin, actor.transform.position);
            if (Physics.Raycast(ray, out var hit, reach, blockers, QueryTriggerInteraction.Ignore) &&
                Vector3.Distance(hit.point, actor.transform.position) <= range)
            {
                point = hit.point + hit.normal * .1f;
                return true;
            }
            point = default;
            return false;
        }

        private void OnElementProjectileCommitted(Vector3 origin, bool drawn)
        {
            var element = CurrentElement;
            if (!element) return;
            RecordAgentCast(element.Id, drawn ? CastDelivery.Drawn : CastDelivery.Aimed);
            EmitTraces(element, origin, 0);
        }

        /// <summary>Elements declare what the world can notice (light, smoke, darkness...). Perception reads the signals.</summary>
        private void EmitTraces(MagicElement element, Vector3 point, double seconds)
        {
            foreach (string trace in element.Traces)
            {
                if (!Enum.TryParse(trace, true, out MissionClue clue)) continue;
                Session.Signal(clue, point, element.TraceRange, (float)Math.Max(seconds, 0), PlayerAgentId);
                if (clue == MissionClue.Darkness) Session.Darken(point, Math.Max(seconds, 1));
            }
        }

        /// <summary>Progress flags for gated special skills. None are defined yet; the author adds them with progression.</summary>
        private bool HasProgressFlag(string flag) => false;
    }
}
