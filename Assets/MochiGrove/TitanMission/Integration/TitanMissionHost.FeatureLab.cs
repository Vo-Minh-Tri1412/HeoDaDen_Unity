using System.Collections.Generic;
using System.Text;
using MochiGrove.Agents.Runtime;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Feedback;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        private HitResolved? labHit;
        private readonly Dictionary<string, int> labContactsInSwing = new();
        private AgentTrace labSound;
        private string labSoundCue;
        private CombatFeedbackEvent labCast, labImpact;
        private BurstPlan? labBurst;
        private long labBurstReleaseTick;
        private readonly Vector3[] labFootfalls = new Vector3[8];
        private int labFootfallCount;
        private string labFootSurface;
        private float labFrameSeconds;
        private string labTabbyReply, labTakedown;
        private float labManaBefore, labManaSpent;
        internal bool IsFeatureLab => featureLab;

        internal void SetLabWind(Vector3 wind)
        {
            if (featureLab) sandbox.Wind.Field.LabWind = wind;
        }

        private void RecordLabMeleeHit(in HitResolved hit)
        {
            if (labHit?.Key.Execution.Number != hit.Key.Execution.Number) labContactsInSwing.Clear();
            labHit = hit;
            if (hit.Key.Recipient is not { } recipient) return;
            labContactsInSwing.TryGetValue(recipient.InstanceId, out int count);
            labContactsInSwing[recipient.InstanceId] = count + 1;
        }

        private void ReadLabFeedback(CombatFeedbackEvent value)
        {
            if (value.Kind == FeedbackKind.Footstep)
            {
                labFootfalls[labFootfallCount++ % labFootfalls.Length] = value.Point;
                labFootSurface = value.CueId;
            }
            if (value.Kind == FeedbackKind.CastCommitted)
            {
                // A radial Burst also uses PlacedInfluence and publishes its presentation cue in this tick.
                if (value.Delivery == FeedbackDelivery.Placed && labBurst is { } burst &&
                    clock.Tick == labBurstReleaseTick && value.Point == burst.Origin) return;
                labCast = value;
                labManaSpent = Mathf.Max(0, labManaBefore - actor.Mana);
                labImpact = default;
                labBurst = null;
            }
            if (value.Kind == FeedbackKind.Impact) labImpact = value;
        }

        internal void DescribeLab(StringBuilder text, List<(Transform, string)> labels,
            ReactiveMatter[] materials, LineRenderer[] lines)
        {
            switch (featureLab.Index)
            {
                case 0:
                    text.AppendLine($"LMB  Punch   |   {BindingDisplay(MissionAction.Sneak)} + LMB  Takedown");
                    if (labHit is { } hit)
                        text.AppendLine($"Swing {hit.Key.Execution.Number} · {hit.Key.Recipient?.InstanceId ?? "world"}"
                            + $"\nContact {hit.Contact.Kind} · part {hit.Contact.PartId ?? "none"}"
                            + $"\nDamage {hit.Health.appliedHp:0.0} · HP left {hit.Health.remainingHp:0.0}");
                    else text.AppendLine("No committed hit yet.");
                    text.AppendLine("The sandbox punch reports whole-body hits. Armour coverage is unavailable for punches.");
                    foreach (var target in labContactsInSwing)
                        text.AppendLine($"Hits this swing on {target.Key} · {target.Value}");
                    text.AppendLine(labTakedown ?? "Try a takedown while the target is unaware.");
                    DescribeWitnesses(text, labels, lines);
                    break;
                case 1:
                    text.AppendLine("Walk, sprint, sneak, cast, pick up the egg, or equip the training blade in Gear.");
                    text.AppendLine("The current sandbox reports spellcasting and acting as explicit appearance signals.");
                    text.AppendLine("Other P signals and intermediate area alert levels have no live reading here.");
                    DescribeWitnesses(text, labels, lines);
                    break;
                case 2:
                    text.AppendLine(sandbox.IsWarm ? "Player is being warmed." : "Player is outside the effective heat.");
                    text.AppendLine($"Warmth {vitals.Warmth:0.0} · {(sandbox.IsChilled ? "Chilled" : "Not chilled")}");
                    if (Session.Data.sandbox.fireUntil > Session.Data.clock)
                        text.AppendLine($"Campfire heat radius {sandbox.LabCampfireRadius:0.0} m");
                    if (featureLab.TorchTip)
                        text.AppendLine($"Torch heat radius {featureLab.TorchRadius:0.0} m");
                    DescribeLabMaterials(text, materials);
                    break;
                case 3:
                    var state = tabby.CaptureSection();
                    text.AppendLine($"Tabby is {(tabbyState.responding ? "answering a flare" : state.phase.ToString())} · affinity {TabbyAffinity}");
                    text.AppendLine(state.active == null ? "Task and route · none" :
                        $"Task {state.active.job} · step {state.step} · goal {state.active.goal:F1}");
                    text.AppendLine(labTabbyReply ?? "Ask Tabby to scout with E after selecting a waypoint.");
                    text.AppendLine($"Knowledge · {state.evidence.Length} evidence records, {state.traces.Length} traces");
                    if (tabbyState.packetId != null)
                        text.AppendLine($"Scouted position · {tabbyState.reportAt:F1}");
                    text.AppendLine(tabbyState.packetId == null ? "No scout report yet" :
                        tabbyState.packetLost ? "Scout report lost in transit" :
                        tabbyState.receivedTick >= 0 ? "Scout report received" : "Scout report in transit");
                    if (state.active != null)
                        LabLine(lines[0], tabbyAvatar.position, state.active.goal + Vector3.up * .1f, Color.cyan);
                    labels.Add((tabbyAvatar, "Tabby"));
                    break;
                case 4:
                    text.AppendLine("Walk or sprint past the guard. Compare the lit yard with the shade behind the tall screen.");
                    text.AppendLine($"Visibility at Tuxedo · {SightRangeScale(actor.transform.position):0%}");
                    DescribeWitnesses(text, labels, lines);
                    if (!string.IsNullOrEmpty(labSound.TraceId) && AgentTick < labSound.ExpiresTick)
                        LabRing(lines[3], labSound.Location.Position + Vector3.up * .04f, labSound.RangeMeters, Color.cyan);
                    break;
                case 5:
                    text.AppendLine("1–7  Element   |   RMB + LMB  Aimed cast   |   Shift + Q + E  Burst");
                    text.AppendLine($"Selected {CurrentElement.Id} · Mana {actor.Mana:0.0}/{actor.MaximumMana:0.0}");
                    text.AppendLine(labCast.Kind != FeedbackKind.CastCommitted ? "No cast released yet." :
                        $"Last cast {labCast.ElementId} · {(labCast.Heavy ? "Burst" : labCast.Delivery.ToString())} · mana spent {labManaSpent:0.0}");
                    if (labImpact.Kind == FeedbackKind.Impact)
                        text.AppendLine($"Projectile contacted {(labImpact.Collider ? labImpact.Collider.name : "world")} at {labImpact.Point:F1}");
                    if (labBurst is { } plan)
                    {
                        text.AppendLine($"Burst effect · {plan.ProfileId} · radius {plan.RadiusMeters:0.0} m");
                        if (plan.RadiusMeters > 0) LabRing(lines[0],
                            new Vector3(plan.Origin.x, .04f, plan.Origin.z), plan.RadiusMeters, Color.cyan);
                    }
                    if (riverBurstWater && bankBurstWater)
                    {
                        text.AppendLine($"Water volumes · source {riverBurstWater.Amount:0.00} · receiver {bankBurstWater.Amount:0.00}");
                        labels.Add((riverBurstWater.transform, "Water source"));
                        labels.Add((bankBurstWater.transform, "Water receiver"));
                    }
                    DescribeLabMaterials(text, materials);
                    foreach (var target in materials)
                        if (target) labels.Add((target.EffectAnchor, target.name));
                    break;
                case 6:
                    labFrameSeconds = Mathf.Lerp(labFrameSeconds, Time.unscaledDeltaTime, .2f);
                    text.AppendLine($"{1 / Mathf.Max(.001f, labFrameSeconds):0} FPS · {labFrameSeconds * 1000:0.0} ms/frame");
                    Vector3 feet = actor.transform.position;
                    var eye = view.Camera.transform;
                    text.AppendLine("Under crosshair · " + LabMaterialAt(eye.position, eye.forward, 60));
                    text.AppendLine("Under feet · " + LabMaterialAt(feet + Vector3.up * .25f, Vector3.down, 2));
                    text.AppendLine($"Last footfall · {labFootSurface?.Replace("move.footstep.", "") ?? "none"}");
                    for (int i = 0; i < Mathf.Min(labFootfallCount, labFootfalls.Length); i++)
                        LabRing(lines[i], labFootfalls[i] + Vector3.up * .035f, .105f, Color.cyan);
                    DescribeLabMaterials(text, materials);
                    break;
            }
            if (featureLab.HasWindControls)
            {
                var wind = sandbox.Wind;
                Vector3 direction = wind.PlayerWind.normalized;
                text.AppendLine($"Wind {wind.PlayerWind.magnitude:0.0} m/s · direction X {direction.x:+0.00;-0.00;0}, Z {direction.z:+0.00;-0.00;0}");
                text.AppendLine($"Exposure {wind.PlayerExposure:0%} · push {wind.PlayerLoad.Force.magnitude:0} N / footing {wind.PlayerLoad.Support:0} N");
                if (featureLab.Index is 1 or 2 or 5)
                    text.AppendLine($"Nearest smoke drift · X {wind.LabSmokeOffset.x:+0.0;-0.0;0} m, Z {wind.LabSmokeOffset.z:+0.0;-0.0;0} m");
            }
        }

        private void DescribeWitnesses(StringBuilder text, List<(Transform, string)> labels, LineRenderer[] lines)
        {
            foreach (var witness in witnesses)
            {
                if (!witness.Presence) continue;
                var subject = WitnessSubject(witness);
                missionPerception.TryReadSight(subject, TravellerSubject, AgentTick, out var sight);
                var observer = new AgentId(witness.Identity);
                var alert = appraisal.ReadAlert(observer, AgentTick);
                var attitude = witness.PlayerDecision.Attitude;
                string response = witness.PlayerDecision.IntentId
                    ?? witness.Objective.ToString();
                string seen = DescribeLabSight(witness, sight);
                string heard = !string.IsNullOrEmpty(labSound.TraceId) && WitnessHeardTrace(witness, labSound.TraceId)
                    ? $"heard {labSoundCue}" : "no recent sound contact";
                string reason = witness.Objective == GuardObjective.Investigate &&
                    appraisal.TryGetInvestigation(observer, AgentTick, out var clue) ? clue.EvidenceTypeId :
                    string.IsNullOrEmpty(witness.PlayerDecision.DialogueHookId) ? seen :
                    GameStrings.Get(witness.PlayerDecision.DialogueHookId);
                string area = Session.SearchActive ? "C3 Search active" : "C0 No area search";
                string row = featureLab.Index == 1
                    ? $"{witness.name} · {attitude}\n{area} · {seen} · {heard}\n{response} · {reason}"
                    : $"{witness.name} · {sight.Detection01:0%}";
                labels.Add((witness.Eyes, row));
                text.AppendLine($"{witness.name} · {seen} · {heard} · detection {sight.Detection01:0%} · {area}");
                if (featureLab.Index == 0)
                    text.AppendLine($"{witness.name} · sight {sight.Status}, {alert} alert"
                        + (witness.Role == WitnessRole.SeniorGuard ? " · helmet and neck armour for physical actions" : ""));
                if (featureLab.Index != 4) continue;
                Vector3 origin = witness.Eyes.position;
                float radius = witness.ReactionProfile.SightRange;
                float half = witness.ReactionProfile.FieldOfView * .5f;
                LabLine(lines[0], origin, origin + Quaternion.Euler(0, -half, 0) * witness.Eyes.forward * radius, Color.yellow);
                LabLine(lines[1], origin, origin + Quaternion.Euler(0, half, 0) * witness.Eyes.forward * radius, Color.yellow);
                if (sight.LastSeen is { } last)
                {
                    text.AppendLine($"Last seen position · {last.Position:F1}");
                    LabRing(lines[2], last.Position + Vector3.up * .06f, .4f, Color.red);
                }
            }
        }

        private string DescribeLabSight(MissionWitnessView witness, in SightReading sight)
        {
            if (sight.Status != SightStatus.Visible) return "no sight of Tuxedo";
            if (missionPerception.TryReadActorSample(WitnessSubject(witness), TravellerSubject, AgentTick,
                    out var reading, out _))
                foreach (var signal in reading.Signals)
                {
                    var value = signal.Value;
                    if (castingSignal && value.SignalId == castingSignal.Id)
                        return $"sees casting (P4) · {string.Join(" ", value.QualifierIds)}";
                    if (acting != null && acting.TryReadSightCandidate(AgentTick, out var candidate) &&
                        value.SignalId == candidate.SignalId)
                        return $"sees acting (P12) · {string.Join(" ", value.QualifierIds)}";
                }
            return "sees Tuxedo";
        }

        private static void DescribeLabMaterials(StringBuilder text, ReactiveMatter[] materials)
        {
            foreach (var matter in materials)
            {
                if (!matter) continue;
                string condition = $"{matter.Profile.name} · {matter.CurrentState} · {matter.LastCelsius:0} °C";
                text.AppendLine($"{matter.name} · {condition} · {(matter.Profile.CanBurn ? "can burn" : "noncombustible")}");
            }
        }

        private string LabMaterialAt(Vector3 origin, Vector3 direction, float range)
        {
            if (!Physics.Raycast(origin, direction, out var hit, range, blockers, QueryTriggerInteraction.Ignore))
                return "none";
            if (hit.collider.GetComponentInParent<ReactiveMatter>() is { } matter) return matter.Profile.name;
            if (sandbox.InfluenceWorld is EnvironmentWorldHost environment &&
                environment.TrySampleSurfaceProfile(hit.point, out var profile) && profile) return profile.name;
            return FootstepSurface(hit.collider, hit.point);
        }

        private static void LabLine(LineRenderer line, Vector3 a, Vector3 b, Color color)
        {
            line.positionCount = 2;
            line.SetPosition(0, a);
            line.SetPosition(1, b);
            line.startColor = line.endColor = color;
            line.enabled = true;
        }

        private static void LabRing(LineRenderer line, Vector3 center, float radius, Color color)
        {
            const int segments = 48;
            line.positionCount = segments + 1;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                line.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius);
            }
            line.startColor = line.endColor = color;
            line.enabled = true;
        }
    }
}

