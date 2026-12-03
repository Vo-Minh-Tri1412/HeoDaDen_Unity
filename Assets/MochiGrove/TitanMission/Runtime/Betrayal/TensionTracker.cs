using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Wanted;

namespace MochiGrove.TitanMission.Runtime.Betrayal
{
    public sealed class TensionTracker
    {
        private readonly string attempt;
        private readonly AgentId titan;
        private readonly TensionDefinition definition;
        private Dictionary<(TensionFactKind, string), TensionFactSave> facts = new();
        private TensionSaveSection state;

        public TensionTracker(string attempt, AgentId titan, TensionDefinition definition)
        {
            if (!HasId(attempt) || !titan.IsValid || definition == null || !definition.IsValid)
                throw new ArgumentException("Invalid chapter tension binding.");
            this.attempt = attempt;
            this.titan = titan;
            this.definition = definition;
            state = EmptySection();
        }

        public bool RecordSoldierDeath(in CasualtyFact casualty, string rankId) =>
            casualty.Deceased.IsValid && Add(new TensionFactSave
                { kind = TensionFactKind.SoldierDied, id = casualty.DeathId, rankId = rankId, tick = casualty.DeathTick });

        public bool RecordTitanDamage(string damageFactId, float damageCausedByTitan, long tick) =>
            Add(new TensionFactSave { kind = TensionFactKind.TitanCausedDamage, id = damageFactId, damage = damageCausedByTitan, tick = tick });

        // The host submits the first actual crossing of the authored mission limit.
        public bool RecordTitanOverrun(string factId, long tick) =>
            Add(new TensionFactSave { kind = TensionFactKind.TitanOverran, id = factId, tick = tick });

        public bool RecordKnowledge(SubjectKnowledgeLevel knowledge, long tick)
        {
            if (!Enum.IsDefined(typeof(SubjectKnowledgeLevel), knowledge) || tick < 0 ||
                knowledge < state.knowledge || tick < state.knowledgeAt)
                return false;
            if (knowledge == state.knowledge)
                return true;
            state.knowledge = knowledge;
            state.knowledgeAt = tick;
            return true;
        }

        // The eyewitness group and its population come from the authoritative encounter.
        public bool RecordPublicSighting(string groupId, int people, in AgentEvidence sighting)
        {
            if (!IsDirectTitanSighting(sighting))
                return false;
            return Add(new TensionFactSave
                { kind = TensionFactKind.PublicSawTitan, id = groupId, people = people, tick = sighting.ObservedTick });
        }

        // Integration qualifies the sighting as an eyewitness of this interception, in this group.
        public bool RecordPublicInterception(string interceptionId, string groupId, long interceptionAt,
            long lastTimelyTick, in AgentEvidence sighting)
        {
            if (state.interceptedAt >= 0)
                return state.interceptionId == interceptionId && state.interceptionGroup == groupId &&
                    state.interceptedAt == interceptionAt && state.interceptionWitnessedAt == sighting.ObservedTick;
            if (!HasId(interceptionId) || !HasId(groupId) || !IsDirectTitanSighting(sighting) ||
                interceptionAt < 0 || interceptionAt > lastTimelyTick || sighting.ObservedTick < interceptionAt ||
                !facts.TryGetValue((TensionFactKind.PublicSawTitan, groupId), out var group) || group.tick > sighting.ObservedTick)
                return false;

            state.interceptionId = interceptionId;
            state.interceptionGroup = groupId;
            state.interceptedAt = interceptionAt;
            state.interceptionWitnessedAt = sighting.ObservedTick;
            return true;
        }

        public TensionSummary ReadForOutcome()
        {
            var deaths = new Dictionary<string, int>(StringComparer.Ordinal);
            int groups = 0;
            long people = 0;
            double war = 0, damage = 0;
            bool overran = false;

            foreach (var fact in OrderedFacts())
            {
                switch (fact.kind)
                {
                    case TensionFactKind.SoldierDied:
                        deaths.TryGetValue(fact.rankId, out var count);
                        deaths[fact.rankId] = count + 1;
                        if (!definition.TryReadRankWeight(fact.rankId, out var weight))
                            throw new InvalidOperationException("A recorded rank has no chapter tension weight.");
                        war += weight;
                        break;
                    case TensionFactKind.TitanCausedDamage:
                        damage += fact.damage;
                        break;
                    case TensionFactKind.TitanOverran:
                        overran = true;
                        break;
                    case TensionFactKind.PublicSawTitan:
                        groups++;
                        people += fact.people;
                        break;
                }
            }

            war += damage * definition.WarPerDamage;
            if (overran)
                war += definition.OverrunWar;
            if (state.knowledge == SubjectKnowledgeLevel.K3)
                war += definition.ConfirmedLureWar;
            double support = (double)groups * definition.SupportPerPublicGroup;
            if (state.interceptedAt >= 0)
                support += definition.WitnessedInterceptionSupport;

            return new TensionSummary(state, deaths, war, support, damage, overran, groups, people);
        }

        public TensionSaveSection CaptureSection()
        {
            var result = state.CopyProgress();
            result.facts = OrderedFacts().Select(fact => fact.Copy()).ToArray();
            return result;
        }

        public void RestoreSection(TensionSaveSection section, long checkpointTick)
        {
            var restored = new Dictionary<(TensionFactKind, string), TensionFactSave>();
            if (section != null)
            {
                if (section.version != TensionSaveSection.CurrentVersion || section.attempt != attempt ||
                    section.titan != titan.Value || section.facts == null ||
                    !Enum.IsDefined(typeof(SubjectKnowledgeLevel), section.knowledge) ||
                    (section.knowledge == SubjectKnowledgeLevel.K0 ? section.knowledgeAt != -1
                        : section.knowledgeAt < 0 || section.knowledgeAt > checkpointTick))
                    throw new ArgumentException("Invalid chapter tension checkpoint.", nameof(section));

                foreach (var fact in section.facts)
                {
                    if (fact == null || !Valid(fact, checkpointTick) || !restored.TryAdd(Key(fact), fact.Copy()))
                        throw new ArgumentException("Invalid tension fact in checkpoint.", nameof(section));
                }

                if (section.interceptedAt == -1
                    ? section.interceptionWitnessedAt != -1 || HasId(section.interceptionId) || HasId(section.interceptionGroup)
                    : section.interceptedAt < 0 || section.interceptedAt > section.interceptionWitnessedAt ||
                      section.interceptionWitnessedAt > checkpointTick || !HasId(section.interceptionId) ||
                      !HasId(section.interceptionGroup) ||
                      !restored.TryGetValue((TensionFactKind.PublicSawTitan, section.interceptionGroup), out var group) ||
                      group.tick > section.interceptionWitnessedAt)
                    throw new ArgumentException("Invalid public interception in checkpoint.", nameof(section));
            }

            facts = restored;
            state = section == null ? EmptySection() : section.CopyProgress();
        }

        private bool Add(TensionFactSave fact)
        {
            if (!Valid(fact, long.MaxValue))
                return false;
            var key = Key(fact);
            if (facts.TryGetValue(key, out var prior))
                return prior.id == fact.id && prior.tick == fact.tick && prior.rankId == fact.rankId &&
                    prior.damage == fact.damage && prior.people == fact.people;
            facts.Add(key, fact);
            return true;
        }

        private bool Valid(TensionFactSave fact, long checkpointTick)
        {
            if (!HasId(fact.id) || fact.tick < 0 || fact.tick > checkpointTick)
                return false;

            return fact.kind switch
            {
                TensionFactKind.SoldierDied => definition.TryReadRankWeight(fact.rankId, out _) && fact.damage == 0 && fact.people == 0,
                TensionFactKind.TitanCausedDamage => float.IsFinite(fact.damage) && fact.damage > 0 && fact.people == 0 && !HasId(fact.rankId),
                TensionFactKind.TitanOverran => fact.damage == 0 && fact.people == 0 && !HasId(fact.rankId),
                TensionFactKind.PublicSawTitan => fact.damage == 0 && fact.people > 0 && !HasId(fact.rankId),
                _ => false
            };
        }

        private IOrderedEnumerable<TensionFactSave> OrderedFacts() =>
            facts.Values.OrderBy(fact => fact.kind).ThenBy(fact => fact.id, StringComparer.Ordinal);

        private static (TensionFactKind, string) Key(TensionFactSave fact) =>
            (fact.kind, fact.kind == TensionFactKind.TitanOverran ? null : fact.id);

        private TensionSaveSection EmptySection() => new() { attempt = attempt, titan = titan.Value };

        private bool IsDirectTitanSighting(in AgentEvidence sighting) =>
            sighting.Channel == StimulusChannel.Sight && sighting.Kind == AgentEvidenceKind.ConfirmedSighting &&
            sighting.RecognizedSubject.Equals(titan) && sighting.Observer.IsValid && HasId(sighting.ObservationId) &&
            sighting.Confidence01 > 0f && sighting.Confidence01 <= 1f &&
            sighting.ObservedTick >= 0 && sighting.ObservedTick < sighting.ExpiresTick;

        private static bool HasId(string value) => !string.IsNullOrWhiteSpace(value);
    }
}
