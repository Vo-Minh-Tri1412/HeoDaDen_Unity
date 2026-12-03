using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.TitanBehaviour
{
    public sealed class TitanWitnessProjection
    {
        public const int SectionVersion = 1;
        private readonly SubjectRef titan;
        private readonly List<TitanWitnessFact> facts = new();
        private readonly HashSet<(TitanWitnessKind, AgentId, string)> published = new();
        private readonly Dictionary<(AgentId, string), AgentEvidence> sightings = new();

        public event Action<TitanWitnessFact> Committed;

        public TitanWitnessProjection(in SubjectRef titan, IEnumerable<TitanWitnessFact> saved = null)
        {
            if (titan.Kind != SubjectKind.Agent || string.IsNullOrWhiteSpace(titan.InstanceId) || titan.Generation < 0)
                throw new ArgumentException("A valid Titan incarnation is required.", nameof(titan));
            this.titan = titan;
            if (saved == null) return;
            foreach (var fact in saved)
                if (!Record(fact)) throw new ArgumentException("Invalid or duplicate Titan witness fact.", nameof(saved));
        }

        public TitanWitnessFact[] Capture() => facts.ToArray();

        // The seat and wall adapters must only pass audience eligibility from C04's qualified sample.
        public bool Observe(in SubjectRef recognized, in AgentEvidence evidence, long tick, bool wallAudience)
        {
            if (!titan.Equals(recognized) || !Qualified(evidence) || tick < evidence.ObservedTick ||
                tick >= evidence.ExpiresTick) return false;
            var fact = new TitanWitnessFact(TitanWitnessKind.Recognized, evidence, null, default, tick);
            bool added = Publish(fact);
            if (wallAudience)
                added |= Publish(new TitanWitnessFact(TitanWitnessKind.WallAudience, evidence, null, default, tick));
            return added;
        }

        public bool Receive(in ReportReceipt receipt)
        {
            var delivery = receipt.Delivery;
            var report = delivery.Report;
            if (!delivery.Recipient.IsValid || string.IsNullOrWhiteSpace(delivery.DeliveryId) ||
                report.Evidence is not { } evidence || !report.OriginalObserver.Equals(evidence.Observer) ||
                receipt.ReceivedTick < delivery.QueuedTick || delivery.QueuedTick < report.CreatedTick ||
                receipt.ReceivedTick >= report.ExpiresTick)
                return false;

            return Publish(new TitanWitnessFact(TitanWitnessKind.ReportReceived, evidence,
                delivery.DeliveryId, delivery.Recipient, receipt.ReceivedTick));
        }

        private bool Publish(in TitanWitnessFact fact)
        {
            if (!Record(fact)) return false;
            Committed?.Invoke(fact);
            return true;
        }

        private bool Record(in TitanWitnessFact fact)
        {
            var evidence = fact.Evidence;
            if (!Qualified(evidence) || fact.Tick < evidence.ObservedTick) return false;

            var source = (evidence.Observer, evidence.ObservationId);
            if (fact.Kind == TitanWitnessKind.Recognized)
            {
                if (fact.Tick >= evidence.ExpiresTick || fact.DeliveryId != null || fact.Recipient.IsValid ||
                    !sightings.TryAdd(source, evidence))
                    return false;
            }
            else if (!sightings.TryGetValue(source, out var established) || !SameSighting(evidence, established) ||
                (fact.Kind switch
                {
                    TitanWitnessKind.WallAudience => fact.Tick >= evidence.ExpiresTick || fact.DeliveryId != null ||
                        fact.Recipient.IsValid,
                    TitanWitnessKind.ReportReceived => !fact.Recipient.IsValid || string.IsNullOrWhiteSpace(fact.DeliveryId),
                    _ => true
                }))
                return false;

            var id = fact.Kind == TitanWitnessKind.ReportReceived ? fact.DeliveryId : evidence.ObservationId;
            var participant = fact.Kind == TitanWitnessKind.ReportReceived ? default : evidence.Observer;
            if (!published.Add((fact.Kind, participant, id))) return false;
            facts.Add(fact);
            return true;
        }

        private bool Qualified(in AgentEvidence evidence) => evidence.Observer.IsValid &&
            evidence.Kind == AgentEvidenceKind.ConfirmedSighting && evidence.Channel == StimulusChannel.Sight &&
            evidence.RecognizedSubject.Value == titan.InstanceId && !string.IsNullOrWhiteSpace(evidence.ObservationId) &&
            evidence.ObservedTick >= 0 && evidence.ExpiresTick > evidence.ObservedTick &&
            evidence.Confidence01 > 0 && evidence.Confidence01 <= 1;

        private static bool SameSighting(in AgentEvidence left, in AgentEvidence right) =>
            left.ObservedTick == right.ObservedTick && left.ExpiresTick == right.ExpiresTick &&
            left.EvidenceTypeId == right.EvidenceTypeId && left.Location.RegionId == right.Location.RegionId &&
            left.Location.Position.Equals(right.Location.Position) && left.UncertaintyMeters == right.UncertaintyMeters &&
            left.Confidence01 == right.Confidence01;
    }
}
