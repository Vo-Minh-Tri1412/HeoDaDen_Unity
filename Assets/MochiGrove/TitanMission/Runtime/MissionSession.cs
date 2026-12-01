using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    public sealed class MissionSession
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
            if (tuning.requiredGroups < 1 || tuning.minimumGroupSize < 1 || tuning.maximumGroupSize < tuning.minimumGroupSize ||
                !Positive(tuning.groupWindow) || tuning.toleratedGuardDeaths < 0 || !Positive(tuning.titanSpeed) ||
                !Positive(tuning.lureRange) || !Positive(tuning.safeDistance) || !Positive(tuning.scoutRange) ||
                !Positive(tuning.interactRadius) || !Positive(tuning.duelHp) || !Positive(tuning.titanHp) ||
                !Positive(tuning.attackInterval) || !Positive(tuning.restDuration) || !Positive(tuning.meleeThreat) ||
                !Positive(tuning.kingdomSupportInterval) || !Nonnegative(tuning.kingdomSupportDamage) ||
                !float.IsFinite(tuning.searchSightMultiplier) || tuning.searchSightMultiplier < 1 ||
                !Positive(tuning.clueLifetime) || !Positive(tuning.flameLifetime) ||
                !Nonnegative(tuning.scoutMana) || !Nonnegative(tuning.coverMana) || !Nonnegative(tuning.freezeMana) ||
                tuning.eggSlots == null || !tuning.sandbox && tuning.eggSlots.Length == 0 || !tuning.eggSlots.All(Finite) || tuning.witnesses == null)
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
                titan = titanStart, player = playerStart, tabbyHp = tuning.duelHp, titanHp = tuning.titanHp,
                schemaVersion = tuning.sandbox ? MissionSnapshot.SandboxVersion : MissionSnapshot.Version,
                sandbox = tuning.sandbox ? new SandboxState() : null
            };
            if (saved == null)
                foreach (var route in tuning.witnesses)
                    Data.witnesses.Add(new WitnessFact { id = route.id, role = route.role, health = route.health });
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
            ValidateSnapshot();
            if (tuning.sandbox)
            {
                if (!tuning.expedition || Data.sandbox == null || Data.eggSlot != -1 || !Finite(tuning.sandboxNest) || !Positive(tuning.sandboxSearchSeconds) ||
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
        }

        public bool IsField => Data.stage >= MissionStage.Campaign && Data.stage < MissionStage.Recorded;
        public bool PublicKnown => Data.publicCause != MissionCause.None;
        public bool SearchActive => Data.searchCause != MissionCause.None;
        public int SeenGroups => Data.witnesses.Count(fact => fact.role == WitnessRole.CivilianGroup && fact.seenAt >= 0);
        public int ReportedGroups => Data.witnesses.Count(fact => fact.role == WitnessRole.CivilianGroup && fact.reportedAt >= 0);
        public int Deaths => Data.witnesses.Count(fact => fact.diedAt >= 0);
        public bool AnyGuardEscaped => Data.witnesses.Any(fact => fact.escapedAt >= 0);
        internal WitnessFact PendingGuard => Data.stage == MissionStage.Campaign
            ? Data.witnesses.FirstOrDefault(fact => Military(fact) && fact.seenAt >= 0 && fact.diedAt < 0 &&
                fact.escapedAt < 0 && fact.reportedAt < 0 && !fact.questioned)
            : null;

        internal WitnessFact Fact(string id) => id != null && facts.TryGetValue(id, out var result) ? result : null;
        public MissionSnapshot Capture() => Copy(Data);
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
            if (Data.stage == MissionStage.Recorded || Data.stage == MissionStage.Respawn) return;
            Data.clock += seconds;
            for (int i = Data.clues.Count - 1; i >= 0; i--)
                if (Data.clues[i].expires <= Data.clock) Data.clues.RemoveAt(i);
        }

        public void Learn(MissionLesson lesson)
        {
            if (Data.stage != MissionStage.Hub || lesson == MissionLesson.None || (lesson & ~MissionLesson.All) != 0 ||
                (Data.lessons & lesson) == lesson) return;
            Data.lessons |= lesson;
            Notify("Lesson recorded.");
        }

        public bool CollectSchedules()
        {
            if (Data.knowsSchedules) return false;
            Data.knowsSchedules = true;
            Notify("Recorded city patrol schedules.");
            return true;
        }

        public bool MeetTabby()
        {
            if (Data.stage != MissionStage.Hub || Data.lessons != MissionLesson.All) return false;
            Transition(MissionStage.ScoutTrial, "Tabby: Tuxedo? Try out that scouting spell, then open your map.");
            return true;
        }

        public void ObserveByScout(Vector3 point)
        {
            if (!Finite(point) || (!IsField && Data.stage != MissionStage.ScoutTrial)) return;
            Data.lastObserved = point;
            Data.lastObservedAt = Data.clock;
            if (Data.stage == MissionStage.ScoutTrial) Data.trialScanned = true;
            Notify("Map updated with the observed location.");
        }

        public void ReadMap()
        {
            if (Data.stage != MissionStage.ScoutTrial || !Data.trialScanned || Data.trialMapRead) return;
            Data.trialMapRead = true;
            Notify("Tuxedo: Nice. I want to test this in the field.");
        }

        public bool AcceptPreparation()
        {
            if (Data.stage != MissionStage.ScoutTrial || !Data.trialMapRead) return false;
            Transition(MissionStage.Preparation, "Tabby: You know the terrain. Come with me.");
            return true;
        }

        public bool StartCampaign()
        {
            if (Data.stage != MissionStage.Preparation) return false;
            Data.campaignStarted = Data.clock;
            Data.lastObservedAt = -1;
            Data.lastObserved = default;
            Transition(MissionStage.Campaign, "Hide the egg and observe The Blue from a distance.");
            return true;
        }

        internal void StartRouteSlice()
        {
            if (Data.stage != MissionStage.Hub || Data.clock != 0 || Data.eggSlot != -1)
                throw new InvalidOperationException("A route slice can only start from a fresh slot.");
            Data.lessons = MissionLesson.All;
            Data.knowsSchedules = true;
            Data.stage = MissionStage.Preparation;
            StartCampaign();
        }

        public int ReadBriefing()
        {
            if (Data.stage != MissionStage.Preparation) return 0;
            Data.briefingPage = Math.Min(4, Data.briefingPage + 1);
            return Data.briefingPage;
        }

        public bool HideEgg(int slot, Vector3 player)
        {
            if (Tuning.sandbox || !IsField || (Data.stage != MissionStage.Campaign && Data.stage != MissionStage.ReturnToKingdom) ||
                slot < 0 || slot >= Tuning.eggSlots.Length || !Finite(player) ||
                Vector3.Distance(player, Tuning.eggSlots[slot]) > Tuning.interactRadius ||
                Vector3.Distance(player, Data.titan) < Tuning.safeDistance || Data.eggSlot == slot) return false;
            Data.eggSlot = slot;
            Expedition?.ResetEgg();
            Notify("Egg hidden. Step back and track The Blue.");
            return true;
        }

        internal bool TryEggPosition(out Vector3 position)
        {
            if (Data.sandbox != null)
            {
                position = Data.sandbox.eggPosition;
                return Data.sandbox.EggOnGround;
            }
            position = Data.eggSlot >= 0 ? Tuning.eggSlots[Data.eggSlot] : default;
            return Data.eggSlot >= 0;
        }

        internal bool EatEgg(bool titan)
        {
            if (Tuning.sandbox || !TryEggPosition(out _) || Expedition == null) return false;
            Data.eggSlot = -1;
            Expedition.EatEgg(titan, Data.clock);
            Notify(titan ? "The Blue ate the bait." : "Wildlife found and ate the bait. Choose another spot.");
            return true;
        }

        public void SetTitan(Vector3 position, bool nearWall)
        {
            if (!IsField || !Finite(position)) return;
            Data.titan = position;
            Data.atWall = nearWall;
        }

        public bool FreezeAt(Vector3 position)
        {
            if (!Finite(position) || Data.riverFrozen || !(IsField || Data.stage == MissionStage.Hub)) return false;
            if (Data.stage == MissionStage.Hub) Learn(MissionLesson.Freeze);
            else Data.riverFrozen = true;
            Signal(MissionClue.IceBridge, position, 19);
            Notify("Ice bridge formed. Frozen tracks leave a trail.");
            return true;
        }

        public void FireAt(Vector3 position, bool cooking, bool ate = true)
        {
            if (!Finite(position)) return;
            Data.warmUntil = Data.clock + Tuning.flameLifetime;
            Data.flamePosition = position;
            Signal(MissionClue.Light, position, 15);
            Signal(MissionClue.Smoke, position, 20);
            if (cooking) Signal(MissionClue.Scent, position, 15);
            Learn(cooking ? MissionLesson.Cook : MissionLesson.Warm);
            Notify(cooking ? (ate ? "Cooked and ate." : "Cooked.") + " Smoke and scent may draw attention." :
                "Fire lit for warmth. Light and smoke may draw attention.");
        }

        public bool CanRest(Vector3 position) =>
            Data.stage == MissionStage.Campaign && Finite(position) && Data.restUntil <= Data.clock &&
            Vector3.Distance(position, Data.titan) >= Tuning.safeDistance * 1.5f;

        public bool RestAt(Vector3 position)
        {
            if (!CanRest(position)) return false;
            Data.restUntil = Data.clock + Tuning.restDuration;
            Notify("Resting. The Blue and patrols continue moving.");
            return true;
        }

        public bool CanCover(Vector3 position) => Data.stage == MissionStage.Hub && (Data.lessons & MissionLesson.Cover) == 0 ||
            (IsField && Expedition != null && (Data.expedition.darkUntil <= Data.clock ||
                Vector3.Distance(position, Data.expedition.darkPosition) > Tuning.interactRadius * 2)) ||
            Data.clues.Any(signal => !signal.covered && VisibleTrace(signal.kind) &&
                Vector3.Distance(position, signal.position) <= Tuning.interactRadius * 2);

        public bool Cover(Vector3 position)
        {
            if (!Finite(position) || !CanCover(position)) return false;
            if (Expedition != null)
            {
                Data.expedition.darkPosition = position;
                Data.expedition.darkUntil = Data.clock + Tuning.expedition.darkSeconds;
            }
            else
            {
                foreach (var signal in Data.clues)
                    if (VisibleTrace(signal.kind) && Vector3.Distance(position, signal.position) <= Tuning.interactRadius * 2)
                        signal.covered = true;
            }
            Learn(MissionLesson.Cover);
            Notify("Used darkness to obscure nearby traces.");
            return true;
        }

        internal float LocalVisibility(Vector3 target) =>
            Expedition != null && Data.expedition.darkUntil > Data.clock &&
            Vector3.Distance(target, Data.expedition.darkPosition) <= Tuning.interactRadius * 2
                ? Tuning.expedition.darkVisionRangeFactor : 1f;

        public void Signal(MissionClue kind, Vector3 position, float range, float lifetime = 0)
        {
            if (!Finite(position) || !Positive(range) || !Nonnegative(lifetime) || Data.clues.Count >= 64) return;
            Data.clues.Add(new MissionSignal { kind = kind, position = position, range = range, created = Data.clock,
                expires = Data.clock + (lifetime > 0 ? lifetime : Tuning.clueLifetime) });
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
            StartSearch(MissionCause.GuardEscape, id);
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
            if (Military(fact)) StartSearch(MissionCause.GuardReport, id);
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

        public bool DecideGuard(string id, bool spare)
        {
            var fact = Fact(id);
            if (Data.stage != MissionStage.Campaign || fact == null || !Military(fact) || fact.seenAt < 0 ||
                fact.diedAt >= 0 || fact.questioned || fact.reportedAt >= 0 || fact.escapedAt >= 0) return false;
            fact.questioned = true;
            fact.hostile = !spare;
            if (spare)
            {
                Data.tabbyHp = Tuning.duelHp;
                Transition(MissionStage.Duel, "Tabby: I'll finish the job myself.");
            }
            else Notify("Chose to confront the guard.");
            return true;
        }

        public bool KillGuard(string id)
        {
            var fact = Fact(id);
            if (!IsField || fact == null || !Military(fact) || !fact.hostile || fact.diedAt >= 0 ||
                fact.reportedAt >= 0 || fact.arrivedAt >= 0 || fact.escapedAt >= 0)
                return false;
            fact.diedAt = Data.clock;
            fact.health = 0;
            Notify("Defeated " + schedule[id].label + ". Continue luring The Blue.");
            if (fact.role == WitnessRole.SeniorGuard) StartSearch(MissionCause.SeniorLoss, id);
            else if (Deaths > Tuning.toleratedGuardDeaths) StartSearch(MissionCause.GuardLosses, id);
            return true;
        }

        internal float DamageGuard(string id, float damage)
        {
            var fact = Fact(id);
            if (fact == null || !Positive(damage) || !fact.hostile || fact.escapedAt >= 0 || fact.arrivedAt >= 0)
                return fact?.health ?? 0;
            if (damage >= fact.health) KillGuard(id);
            else fact.health -= damage;
            return fact.health;
        }

        public void DamageTabby(float damage)
        {
            if (Data.stage != MissionStage.Duel || !Positive(damage)) return;
            Data.tabbyHp = Mathf.Max(0, Data.tabbyHp - damage);
            if (Data.tabbyHp > 0) return;
            Data.wonDuel = true;
            Transition(MissionStage.ReturnToKingdom, "Defeated Tabby. Return to the gate to intercept The Blue.");
        }

        public void PlayerDefeated()
        {
            if (Data.stage != MissionStage.Duel) return;
            Data.duelLosses++;
            Transition(MissionStage.Respawn, "Defeated by Tabby. Press E to revive.");
        }

        public bool Respawn()
        {
            if (Data.stage != MissionStage.Respawn) return false;
            Data.tabbyHp = Tuning.duelHp;
            Transition(MissionStage.Duel, "Revived. Ready for a rematch.");
            return true;
        }

        public bool JoinKingdom()
        {
            if (Data.stage != MissionStage.ReturnToKingdom || !Data.wonDuel || Data.tabbyHp != 0 || Data.helpedKingdom)
                return false;
            Data.helpedKingdom = true;
            Notify("Rejoined kingdom forces. Prepare to intercept.");
            return true;
        }

        public bool BeginIntercept(bool inDefenseRange)
        {
            if (!inDefenseRange ||
                !((Data.stage == MissionStage.Campaign && PublicKnown && PendingGuard == null) ||
                    (Data.stage == MissionStage.ReturnToKingdom && Data.helpedKingdom)))
                return false;
            Transition(MissionStage.Intercept, "Intercept The Blue. Use melee or drawn spells.");
            return true;
        }

        internal bool CanDamageTitan => Data.titanHp > 0 &&
            (Data.stage == MissionStage.Intercept || Tuning.sandbox && Data.stage == MissionStage.Campaign);

        public void DamageTitan(float damage)
        {
            if (!CanDamageTitan || !Positive(damage)) return;
            Data.titanHp = Mathf.Max(0, Data.titanHp - damage);
            if (Tuning.sandbox)
            {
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
                return;
            }
            if (Data.titanHp == 0)
            {
                Data.hasSummoning = true;
                Transition(MissionStage.Recorded, "Recorded intercept data and summoning reward.");
            }
        }

        internal void DamageTitanSupport(float damage)
        {
            if (Data.stage != MissionStage.Intercept || Data.titanHp <= 1 || !Positive(damage)) return;
            Data.titanHp = Mathf.Max(1, Data.titanHp - damage);
        }

        private void Publish(MissionCause cause, string id)
        {
            if (PublicKnown) return;
            Data.publicCause = cause; Data.publicSource = id; Data.publicAt = Data.clock;
            Notify("The public now knows about The Blue.");
        }

        private void StartSearch(MissionCause cause, string id)
        {
            if (SearchActive) return;
            Data.searchCause = cause; Data.searchSource = id; Data.searchAt = Data.clock;
            Notify("Kingdom-wide search initiated.");
        }

        private bool ValidPublicGroup(string id) => schedule[id].people >= Tuning.minimumGroupSize &&
            schedule[id].people <= Tuning.maximumGroupSize;
        private static bool VisibleTrace(MissionClue clue) =>
            clue is MissionClue.Tracks or MissionClue.IceBridge or MissionClue.Light;
        private static bool CanReport(WitnessFact fact) => fact != null && fact.seenAt >= 0 && fact.diedAt < 0;
        private static bool Military(WitnessFact fact) => fact.role == WitnessRole.Guard || fact.role == WitnessRole.SeniorGuard;
        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
        private static bool Nonnegative(float value) => float.IsFinite(value) && value >= 0;
        private static bool Finite(Vector3 value) => float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
        private void Transition(MissionStage stage, string message) { Data.stage = stage; Notify(message); }
        private void Notify(string message) => Changed?.Invoke(message);

        private void ValidateSnapshot()
        {
            if ((Tuning.sandbox ? Data.schemaVersion != MissionSnapshot.SandboxVersion :
                Data.schemaVersion != MissionSnapshot.Version && Data.schemaVersion != MissionSnapshot.PreviousVersion) ||
                !Enum.IsDefined(typeof(MissionStage), Data.stage) ||
                !Enum.IsDefined(typeof(MissionCause), Data.searchCause) || !Enum.IsDefined(typeof(MissionCause), Data.publicCause) ||
                (Data.lessons & ~MissionLesson.All) != 0 || !double.IsFinite(Data.clock) || Data.clock < 0 ||
                !Finite(Data.player) || !Finite(Data.titan) || !Finite(Data.tabby) || !Finite(Data.lastObserved) ||
                !Finite(Data.flamePosition) || Data.briefingPage < 0 || Data.briefingPage > 4 ||
                Data.witnesses == null || Data.witnesses.Count != schedule.Count || Data.clues == null || Data.clues.Count > 64 ||
                Data.eggSlot < -1 || Data.eggSlot >= Tuning.eggSlots.Length || Data.duelLosses < 0 ||
                !Nonnegative(Data.tabbyHp) || Data.tabbyHp > Tuning.duelHp || !Nonnegative(Data.titanHp) || Data.titanHp > Tuning.titanHp ||
                !TimeInHistory(Data.campaignStarted) || !TimeInHistory(Data.lastObservedAt) ||
                !TimeInHistory(Data.publicAt) || !TimeInHistory(Data.searchAt) ||
                (!Tuning.sandbox && (Data.stage == MissionStage.Recorded) != (Data.titanHp == 0)) ||
                Data.hasSummoning != (Data.stage == MissionStage.Recorded) ||
                (Data.stage >= MissionStage.Campaign) != (Data.campaignStarted >= 0) ||
                (Data.stage == MissionStage.ReturnToKingdom && !Data.wonDuel) ||
                (Data.wonDuel && (Data.stage < MissionStage.ReturnToKingdom || Data.tabbyHp != 0)) ||
                (!Data.wonDuel && Data.tabbyHp == 0) ||
                (Data.helpedKingdom && !Data.wonDuel) || (Data.wonDuel && Data.stage >= MissionStage.Intercept && !Data.helpedKingdom) ||
                !double.IsFinite(Data.warmUntil) || !double.IsFinite(Data.restUntil))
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
                    (fact.diedAt >= 0 && (!Military(fact) || !fact.hostile || !fact.questioned || fact.seenAt < 0 ||
                        fact.diedAt < fact.seenAt || fact.reportedAt >= 0 || fact.escapedAt >= 0 || fact.arrivedAt >= 0)))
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
            if (!Military(fact)) return false;
            return cause switch
            {
                MissionCause.GuardEscape => fact.escapedAt == at,
                MissionCause.GuardReport => fact.reportedAt == at,
                MissionCause.GuardLosses => fact.diedAt == at &&
                    Data.witnesses.Count(other => other.diedAt >= 0 && other.diedAt <= at) > Tuning.toleratedGuardDeaths,
                MissionCause.SeniorLoss => fact.role == WitnessRole.SeniorGuard && fact.diedAt == at,
                _ => false
            };
        }
        private bool TimeInHistory(double seconds) => seconds == -1 || (double.IsFinite(seconds) && seconds >= 0 && seconds <= Data.clock);
    }
}
