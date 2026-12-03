using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    public sealed partial class MissionSession
    {
        private readonly Dictionary<string, WitnessSchedule> schedule = new Dictionary<string, WitnessSchedule>(StringComparer.Ordinal);
        private readonly Dictionary<string, WitnessFact> facts = new Dictionary<string, WitnessFact>(StringComparer.Ordinal);
        internal MissionSnapshot Data { get; }
        internal ExpeditionRules Expedition { get; }
        public MissionTuning Tuning { get; }
        internal bool UpgradedSandbox { get; }
        public event Action<string> Changed;

        public MissionSession(MissionTuning tuning, Vector3 titanStart, Vector3 playerStart, MissionSnapshot saved = null)
        {
            Tuning = tuning ? tuning : throw new ArgumentNullException(nameof(tuning));
            if (tuning.Layout) tuning.Layout.Validate();
            var objectiveIds = tuning.flow ? tuning.flow.Validate() : null;
            if (tuning.requiredGroups < 1 || tuning.minimumGroupSize < 1 || tuning.maximumGroupSize < tuning.minimumGroupSize ||
                !Positive(tuning.groupWindow) || tuning.toleratedGuardDeaths < 0 || !Positive(tuning.titanSpeed) ||
                !Positive(tuning.lureRange) || !Positive(tuning.safeDistance) || !Positive(tuning.scoutRange) ||
                !Positive(tuning.interactRadius) || !Positive(tuning.titanHp) ||
                !Positive(tuning.attackInterval) || !Positive(tuning.restDuration) || !Positive(tuning.meleeThreat) ||
                !float.IsFinite(tuning.searchSightMultiplier) || tuning.searchSightMultiplier < 1 ||
                !Positive(tuning.clueLifetime) || tuning.witnesses == null)
                throw new InvalidOperationException("Invalid Titan Mission tuning.");
            foreach (var route in tuning.witnesses)
            {
                if (route == null || string.IsNullOrWhiteSpace(route.id) || route.people < 1 ||
                    !Enum.IsDefined(typeof(WitnessRole), route.role) || !Finite(route.post) || !Finite(route.home) ||
                    (route.useReturnWaypoint && !Finite(route.returnWaypoint)) ||
                    !Nonnegative(route.departure) || !Positive(route.transit) || !Positive(route.fieldDuration) ||
                    !Nonnegative(route.reactionDelay) || !Positive(route.recurrence) || !Positive(route.health) ||
                    !schedule.TryAdd(route.id, route))
                    throw new InvalidOperationException("Invalid or duplicate witness route.");
            }

            Data = saved != null ? Copy(saved) : new MissionSnapshot
            {
                titan = titanStart, player = playerStart, titanHp = tuning.titanHp,
                schemaVersion = tuning.sandbox ? MissionSnapshot.SandboxVersion : MissionSnapshot.Version,
                sandbox = tuning.sandbox ? new SandboxState() : null
            };
            if (saved == null)
            {
                foreach (var route in tuning.witnesses)
                    Data.witnesses.Add(new WitnessFact { id = route.id, role = route.role, health = route.health });
                if (tuning.sandbox && tuning.flow)
                {
                    if (tuning.Layout && !tuning.Layout.EggStartsInNest)
                    {
                        Data.sandbox.eggOwner = SandboxEggOwner.Ground;
                        Data.sandbox.eggPosition = tuning.Layout.EggStart;
                    }
                    else ReturnEggToNest();
                }
            }
            if (tuning.sandbox && tuning.flow && saved != null && Data.schemaVersion < MissionSnapshot.FlowSandboxVersion)
                throw new InvalidDataException("This authored mission flow requires a version 6 sandbox save.");
            UpgradedSandbox = tuning.sandbox && Data.schemaVersion == MissionSnapshot.LegacyEggVersion;
            if (UpgradedSandbox)
            {
                if (Data.sandbox == null) throw new InvalidDataException("Missing v3 sandbox payload.");
                Data.sandbox.Upgrade(Data.clock, Data.lastObserved, Data.lastObservedAt);
                if (schedule.TryGetValue("guard-companion", out var companion) && Data.witnesses != null &&
                    !Data.witnesses.Any(fact => fact?.id == companion.id))
                    Data.witnesses.Add(new WitnessFact { id = companion.id, role = companion.role, health = companion.health });
                Data.schemaVersion = MissionSnapshot.PreviousSandboxVersion;
            }
            if (tuning.sandbox && Data.schemaVersion == MissionSnapshot.PreviousSandboxVersion)
            {
                if (Data.sandbox == null) throw new InvalidDataException("Missing v4 sandbox payload.");
                Data.sandbox.UpgradeFood();
                Data.schemaVersion = MissionSnapshot.SandboxVersion;
            }
            if (tuning.sandbox && Data.schemaVersion is MissionSnapshot.ThermalSandboxVersion or
                MissionSnapshot.FlowSandboxVersion or MissionSnapshot.AgentSandboxVersion)
                Data.schemaVersion = MissionSnapshot.SandboxVersion;
            ValidateSnapshot();
            ValidateFlowProgress(objectiveIds);
            if (tuning.sandbox)
            {
                if (!tuning.expedition || Data.sandbox == null || !Finite(tuning.sandboxNest) || !Positive(tuning.sandboxSearchSeconds) ||
                    !Positive(tuning.sandboxNestGuardRadius) || !Positive(tuning.sandboxNestGuardSeconds) ||
                    !Positive(tuning.sandboxNestRestSeconds) ||
                    !Positive(tuning.sandboxPursuitRange) || !Positive(tuning.sandboxStrikeRange) ||
                    tuning.sandboxStrikeRange >= tuning.sandboxPursuitRange || !Positive(tuning.sandboxStrikeWindup))
                    throw new InvalidDataException("Sandbox requires its own expedition state.");
                Data.sandbox.Validate(Data.clock);
            }
            bool legacy = Data.schemaVersion == MissionSnapshot.PreviousVersion;
            if (legacy && Data.expedition != null || (!legacy && saved != null && tuning.expedition && Data.expedition == null) ||
                (!tuning.expedition && Data.expedition != null))
                throw new InvalidDataException("Invalid expedition version or missing authored tuning.");
            if (tuning.expedition)
            {
                Expedition = new ExpeditionRules(tuning.expedition, Data.expedition, tuning.sandbox);
                Data.expedition = Expedition.State;
                foreach (var animal in Data.expedition.wildlife)
                    if (animal.diedAt > Data.clock) throw new InvalidDataException("Wildlife death timestamp is in the future.");
            }
            if (!tuning.sandbox) Data.schemaVersion = MissionSnapshot.Version;
            foreach (var fact in Data.witnesses) facts.Add(fact.id, fact);
            RestoreMissionTraces();
        }

        public bool IsField => Data.stage == MissionStage.Campaign;
        public bool PublicKnown => Data.publicCause != MissionCause.None;
        public bool SearchActive => Data.searchCause != MissionCause.None;
        internal bool AgentInformationOwnsSearch { get; set; }
        public int SeenGroups => Data.witnesses.Count(fact => fact.role == WitnessRole.CivilianGroup && fact.seenAt >= 0);
        public int ReportedGroups => Data.witnesses.Count(fact => fact.role == WitnessRole.CivilianGroup && fact.reportedAt >= 0);
        public int Deaths => Data.witnesses.Count(fact => fact.diedAt >= 0);
        public bool AnyGuardEscaped => Data.witnesses.Any(fact => fact.escapedAt >= 0);
        internal WitnessFact PendingGuard => Data.stage == MissionStage.Campaign
            ? Data.witnesses.FirstOrDefault(fact => Military(fact) && fact.seenAt >= 0 && fact.diedAt < 0 &&
                fact.escapedAt < 0 && fact.reportedAt < 0)
            : null;

        internal WitnessFact Fact(string id) => id != null && facts.TryGetValue(id, out var result) ? result : null;
        public MissionSnapshot Capture()
        {
            var copy = Copy(Data);
            CaptureMissionTraces(copy);
            return copy;
        }
        private static MissionSnapshot Copy(MissionSnapshot source)
        {
            var copy = JsonUtility.FromJson<MissionSnapshot>(JsonUtility.ToJson(source));
            // Unity inline serialization can materialize an empty object for an absent optional payload.
            if (source.expedition == null) copy.expedition = null;
            if (source.sandbox == null) copy.sandbox = null;
            else if (source.sandbox.observations == null) copy.sandbox.observations = null;
            return copy;
        }

        public void Advance(double seconds)
        {
            if (!double.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            Data.clock += seconds;
        }

        internal void StartRouteSlice()
        {
            if (Data.stage != MissionStage.Hub || Data.clock != 0)
                throw new InvalidOperationException("A route slice can only start from a fresh slot.");
            EnterStage(Tuning.flow ? Tuning.flow.First : MissionStage.Campaign);
            TickFlow(Data.player);
        }

        internal bool TryEggPosition(out Vector3 position)
        {
            if (Data.sandbox != null)
            {
                position = Data.sandbox.eggPosition;
                return Data.sandbox.EggOnGround;
            }
            position = default;
            return false;
        }

        public void SetTitan(Vector3 position, bool nearWall)
        {
            if (!IsField || !Finite(position)) return;
            Data.titan = position;
            Data.atWall = nearWall;
        }

        public bool CanRest(Vector3 position) =>
            Data.stage == MissionStage.Campaign && Finite(position) && Data.restUntil <= Data.clock &&
            Vector3.Distance(position, Data.titan) >= Tuning.safeDistance * 1.5f;

        public bool RestAt(Vector3 position)
        {
            if (!CanRest(position)) return false;
            Data.restUntil = Data.clock + Tuning.restDuration;
            Data.restPoint = position;
            Data.hasRestPoint = true;
            Notify("Resting. The Blue and patrols continue moving.");
            return true;
        }

        internal float LocalVisibility(Vector3 target) =>
            Expedition != null && Data.expedition.darkUntil > Data.clock &&
            Vector3.Distance(target, Data.expedition.darkPosition) <= Tuning.interactRadius * 2
                ? Tuning.expedition.darkVisionRangeFactor : 1f;

        /// <summary>Unnatural darkness lowers sight inside it (and is itself a suspicious sign, emitted as a Darkness clue).</summary>
        public void Darken(Vector3 position, double seconds)
        {
            if (Expedition == null || !Finite(position) || !double.IsFinite(seconds) || seconds <= 0) return;
            Data.expedition.darkPosition = position;
            Data.expedition.darkUntil = Math.Max(Data.expedition.darkUntil, Data.clock + seconds);
        }

        public bool Witness(string id)
        {
            var fact = Fact(id);
            if (!IsField || fact == null || fact.seenAt >= 0 || fact.diedAt >= 0 ||
                (fact.role == WitnessRole.WallPublic && !Data.atWall)) return false;
            fact.seenAt = Data.clock;
            Notify(Military(fact) ? "A guard has spotted The Blue." : schedule[id].label + " spotted The Blue.");
            if (fact.role == WitnessRole.WallPublic) Publish(MissionCause.WallSight, id);
            return true;
        }

        public bool Escape(string id)
        {
            var fact = Fact(id);
            if (!IsField || !CanReport(fact) || !Military(fact) || fact.escapedAt >= 0) return false;
            fact.escapedAt = Data.clock;
            if (!AgentInformationOwnsSearch) StartSearch(MissionCause.GuardEscape, id);
            Notify(schedule[id].label + " escaped toward the city.");
            return true;
        }

        public bool Report(string id)
        {
            var fact = Fact(id);
            if (!IsField || !CanReport(fact) || fact.arrivedAt < 0 || fact.reportedAt >= 0 || fact.role == WitnessRole.WallPublic)
                return false;
            fact.reportedAt = Data.clock;
            Notify(schedule[id].label + " reported the sighting.");
            if (Military(fact))
            {
                if (!AgentInformationOwnsSearch) StartSearch(MissionCause.GuardReport, id);
            }
            else if (fact.role == WitnessRole.Trusted) Publish(MissionCause.TrustedReport, id);
            else if (Data.witnesses.Count(other => other.role == WitnessRole.CivilianGroup && other.reportedAt >= 0 &&
                Data.clock - other.reportedAt <= Tuning.groupWindow && ValidPublicGroup(other.id)) >= Tuning.requiredGroups)
                Publish(MissionCause.GroupReports, id);
            return true;
        }

        public bool Arrived(string id)
        {
            var fact = Fact(id);
            if (!IsField || !CanReport(fact) || fact.arrivedAt >= 0 || fact.role == WitnessRole.WallPublic)
                return false;
            fact.arrivedAt = Data.clock;
            return true;
        }

        /// <summary>
        /// Any witness creature can be killed at any time (systemic: creatures take damage, objects react).
        /// Military losses can trigger a search directly; every body can later be found and escalate suspicion.
        /// </summary>
        public bool Kill(string id, Vector3 body)
        {
            var fact = Fact(id);
            if (!IsField || fact == null || fact.diedAt >= 0 || fact.role == WitnessRole.WallPublic ||
                fact.reportedAt >= 0 || fact.arrivedAt >= 0 || fact.escapedAt >= 0 || !Finite(body))
                return false;
            fact.diedAt = Data.clock;
            fact.health = 0;
            fact.bodyPosition = body;
            Notify(schedule[id].label + " is dead.");
            if (!AgentInformationOwnsSearch)
            {
                if (fact.role == WitnessRole.SeniorGuard) StartSearch(MissionCause.SeniorLoss, id);
                else if (Military(fact) && MilitaryDeaths > Tuning.toleratedGuardDeaths) StartSearch(MissionCause.GuardLosses, id);
            }
            return true;
        }

        internal float DamageWitness(string id, float damage, Vector3 at)
        {
            var fact = Fact(id);
            if (fact == null || !Positive(damage) || fact.diedAt >= 0 || fact.escapedAt >= 0 || fact.arrivedAt >= 0 ||
                fact.role == WitnessRole.WallPublic)
                return fact?.health ?? 0;
            if (damage >= fact.health) Kill(id, at);
            else fact.health -= damage;
            return fact.health;
        }

        /// <summary>A living witness found a body. Enough discovered bodies escalate into a kingdom-wide search.</summary>
        public bool DiscoverBody(string deadId, string finderId)
        {
            var dead = Fact(deadId);
            var finder = Fact(finderId);
            if (!IsField || dead == null || finder == null || dead.diedAt < 0 || dead.bodyFoundAt >= 0 || finder.diedAt >= 0) return false;
            dead.bodyFoundAt = Data.clock;
            dead.bodyFoundBy = finderId;
            Notify(schedule[finderId].label + " found a body.");
            if (!AgentInformationOwnsSearch && Data.witnesses.Count(fact => fact.bodyFoundAt >= 0) >= Tuning.bodiesForSearch)
                StartSearch(MissionCause.BodiesFound, deadId);
            return true;
        }

        private int MilitaryDeaths => Data.witnesses.Count(fact => fact.diedAt >= 0 && Military(fact));

        internal bool CanDamageTitan => Data.titanHp > 0 && Data.stage == MissionStage.Campaign;

        public void DamageTitan(float damage)
        {
            if (!CanDamageTitan || !Positive(damage)) return;
            Data.titanHp = Mathf.Max(0, Data.titanHp - damage);
            if (Data.sandbox == null) return;
            if (Data.titanHp == 0)
            {
                var state = Data.sandbox;
                state.titanPursuing = false;
                state.titanStrikeAt = -1;
                if (state.eggOwner == SandboxEggOwner.TheBlue)
                {
                    state.eggPosition = Data.titan;
                    state.eggOwner = SandboxEggOwner.Ground;
                }
                Notify("The Blue fell in the sandbox slice.");
            }
            else
            {
                Data.sandbox.titanPursuing = true;
                Notify($"The Blue is pursuing · {Data.titanHp:0}/{Tuning.titanHp:0} HP");
            }
        }

        private void Publish(MissionCause cause, string id)
        {
            if (PublicKnown) return;
            Data.publicCause = cause; Data.publicSource = id; Data.publicAt = Data.clock;
            Notify("The public now knows about The Blue.");
        }

        internal void StartSearch(MissionCause cause, string id)
        {
            if (SearchActive) return;
            Data.searchCause = cause; Data.searchSource = id; Data.searchAt = Data.clock;
            Notify("Kingdom-wide search initiated.");
        }

        internal void DeploySearch(in SearchOrder order, MissionCause cause, string source)
        {
            if (SearchActive) return;
            Data.searchTriggerTick = order.TriggerTick;
            Data.searchDecisionTick = order.DecisionTick;
            Data.searchDeploymentTick = order.DeployTick;
            StartSearch(cause, source);
        }

        private bool ValidPublicGroup(string id) => schedule[id].people >= Tuning.minimumGroupSize &&
            schedule[id].people <= Tuning.maximumGroupSize;
        private static bool CanReport(WitnessFact fact) => fact != null && fact.seenAt >= 0 && fact.diedAt < 0;
        private static bool Military(WitnessFact fact) => fact.role == WitnessRole.Guard || fact.role == WitnessRole.SeniorGuard;
        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
        private static bool Nonnegative(float value) => float.IsFinite(value) && value >= 0;
        private static bool Finite(Vector3 value) => float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
        private void Notify(string message) => Changed?.Invoke(message);

        private void ValidateSnapshot()
        {
            if ((Tuning.sandbox ? Data.schemaVersion != MissionSnapshot.SandboxVersion :
                Data.schemaVersion != MissionSnapshot.Version && Data.schemaVersion != MissionSnapshot.PreviousVersion) ||
                !Enum.IsDefined(typeof(MissionStage), Data.stage) ||
                !Enum.IsDefined(typeof(MissionCause), Data.searchCause) || !Enum.IsDefined(typeof(MissionCause), Data.publicCause) ||
                !double.IsFinite(Data.clock) || Data.clock < 0 ||
                !Finite(Data.player) || !Finite(Data.titan) ||
                Data.witnesses == null || Data.witnesses.Count != schedule.Count || Data.clues == null ||
                string.IsNullOrEmpty(Data.traceData) && Data.clues.Count > 64 ||
                !Nonnegative(Data.titanHp) || Data.titanHp > Tuning.titanHp ||
                !TimeInHistory(Data.campaignStarted) ||
                !TimeInHistory(Data.publicAt) || !TimeInHistory(Data.searchAt) ||
                (Data.stage is MissionStage.Campaign or MissionStage.Recorded) && Data.campaignStarted < 0 ||
                Data.stage == MissionStage.Hub && Data.campaignStarted >= 0 ||
                !Tuning.flow && Data.stage is not (MissionStage.Hub or MissionStage.Campaign) ||
                !double.IsFinite(Data.restUntil))
                throw new InvalidDataException("Invalid or unsupported Titan Mission save.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var fact in Data.witnesses)
            {
                if (fact == null || fact.id == null || !schedule.TryGetValue(fact.id, out var route) || !ids.Add(fact.id) ||
                    route.role != fact.role || !Nonnegative(fact.health) || fact.health > route.health ||
                    (fact.health == 0) != (fact.diedAt >= 0) || !TimeInHistory(fact.seenAt) || !TimeInHistory(fact.reportedAt) ||
                    !TimeInHistory(fact.escapedAt) || !TimeInHistory(fact.arrivedAt) || !TimeInHistory(fact.diedAt) ||
                    (fact.arrivedAt >= 0 && (fact.seenAt < 0 || fact.arrivedAt < fact.seenAt || fact.role == WitnessRole.WallPublic)) ||
                    (fact.reportedAt >= 0 && (fact.arrivedAt < 0 || fact.reportedAt < fact.arrivedAt)) ||
                    (fact.escapedAt >= 0 && (!Military(fact) || fact.seenAt < 0 || fact.escapedAt < fact.seenAt)) ||
                    (fact.escapedAt >= 0 && fact.arrivedAt >= 0 && fact.escapedAt > fact.arrivedAt) ||
                    (fact.diedAt >= 0 && (fact.reportedAt >= 0 || fact.escapedAt >= 0 || fact.arrivedAt >= 0 || !Finite(fact.bodyPosition))) ||
                    !TimeInHistory(fact.bodyFoundAt) || (fact.bodyFoundAt >= 0 && (fact.diedAt < 0 || fact.bodyFoundAt < fact.diedAt)))
                    throw new InvalidDataException("Invalid mission witness data.");
            }
            foreach (var clue in Data.clues)
                if (clue == null || !Finite(clue.position) || !Positive(clue.range) || !TimeInHistory(clue.created) ||
                    !double.IsFinite(clue.expires) || clue.expires <= clue.created || !Enum.IsDefined(typeof(MissionClue), clue.kind))
                    throw new InvalidDataException("Invalid mission clue.");
            if (!ValidCause(Data.publicCause, Data.publicSource, Data.publicAt, publicity: true) ||
                !ValidCause(Data.searchCause, Data.searchSource, Data.searchAt, publicity: false))
                throw new InvalidDataException("Invalid mission outcome cause.");
        }

        private bool ValidCause(MissionCause cause, string id, double at, bool publicity)
        {
            if (cause == MissionCause.None) return string.IsNullOrEmpty(id) && at == -1;
            var fact = Data.witnesses.FirstOrDefault(value => value.id == id);
            if (at < 0 || fact == null) return false;
            if (publicity)
                return cause switch
                {
                    MissionCause.GroupReports => fact.role == WitnessRole.CivilianGroup && fact.reportedAt == at &&
                        Data.witnesses.Count(other => other.role == WitnessRole.CivilianGroup && other.reportedAt >= 0 &&
                            other.reportedAt <= at && at - other.reportedAt <= Tuning.groupWindow &&
                            ValidPublicGroup(other.id)) >= Tuning.requiredGroups,
                    MissionCause.TrustedReport => fact.role == WitnessRole.Trusted && fact.reportedAt == at,
                    MissionCause.WallSight => fact.role == WitnessRole.WallPublic && fact.seenAt == at,
                    _ => false
                };
            if (cause == MissionCause.BodiesFound)
                return fact.bodyFoundAt == at && Data.witnesses.Count(other => other.bodyFoundAt >= 0 && other.bodyFoundAt <= at) >= Tuning.bodiesForSearch;
            if (cause == MissionCause.CasualtyReport) return fact.bodyFoundAt >= 0 && fact.bodyFoundAt <= at;
            if (cause == MissionCause.MassCasualties) return fact.diedAt >= 0 && fact.diedAt <= at;
            if (!Military(fact)) return false;
            bool deployed = Data.searchTriggerTick >= 0 && Data.searchDecisionTick >= Data.searchTriggerTick &&
                Data.searchDeploymentTick >= Data.searchDecisionTick &&
                Data.searchDeploymentTick <= Math.Round(at * MochiGrove.Gameplay.Runtime.Timing.SimulationClock.TicksPerSecond);
            return cause switch
            {
                MissionCause.GuardEscape => fact.escapedAt == at || deployed && fact.escapedAt >= 0 && fact.escapedAt <= at,
                MissionCause.GuardReport => fact.reportedAt == at || deployed && fact.reportedAt >= 0 && fact.reportedAt <= at,
                MissionCause.GuardLosses => fact.diedAt == at &&
                    Data.witnesses.Count(other => other.diedAt >= 0 && other.diedAt <= at && Military(other)) > Tuning.toleratedGuardDeaths,
                MissionCause.SeniorLoss => fact.role == WitnessRole.SeniorGuard && fact.diedAt == at,
                _ => false
            };
        }
        private bool TimeInHistory(double seconds) => seconds == -1 || (double.IsFinite(seconds) && seconds >= 0 && seconds <= Data.clock);
    }
}
