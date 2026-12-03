using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime.Wanted
{
    /// <summary>Indexes evidence admitted at each post. It neither receives in-transit reports nor owns C.</summary>
    public sealed class PostKnowledge
    {
        private readonly Dictionary<string, AgentId> receivers = new(StringComparer.Ordinal);
        private readonly Dictionary<(string Post, AgentId Subject), List<PostIntel>> facts = new();
        private readonly Dictionary<(string Post, AgentId Subject), PostKnowledgeRead> views = new();

        public PostKnowledge(IEnumerable<CommandNode> posts)
        {
            if (posts == null)
                throw new ArgumentNullException(nameof(posts));

            foreach (var post in posts)
                if (!InformationReadings.HasId(post.NodeId) || !post.Receiver.IsValid ||
                    !receivers.TryAdd(post.NodeId, post.Receiver))
                    throw new ArgumentException("Invalid or duplicate post.", nameof(posts));
        }

        /// <summary>
        /// Call after the receipt commits. The host classifies evidence and supplies a shared claim ID only
        /// when the reports' subject, content and scope agree. Trust belongs to the original observer.
        /// </summary>
        public bool AcceptReceipt(string postId, AgentId subject, in ReportReceipt receipt,
            PostIntelKind kind, string matchingClaimId = null, bool trustedSource = false)
        {
            var delivery = receipt.Delivery;
            var report = delivery.Report;
            if (postId == null || !receivers.TryGetValue(postId, out var receiver) ||
                !receiver.Equals(delivery.Recipient) || !delivery.Sender.IsValid ||
                delivery.Sender.Equals(receiver) || !InformationReadings.HasId(delivery.ChannelId) ||
                !AgentReportDelivery.ValidReport(report) || delivery.QueuedTick < report.CreatedTick ||
                receipt.ReceivedTick < delivery.QueuedTick || receipt.ReceivedTick >= report.ExpiresTick)
                return false;

            string observationId = report.Evidence?.ObservationId;
            if (kind == PostIntelKind.TitanSighting && report.Evidence?.Kind != AgentEvidenceKind.ConfirmedSighting)
                return false;
            if (observationId == null && kind >= PostIntelKind.L1 && kind <= PostIntelKind.L5)
                observationId = report.Encounter?.EncounterId;

            return Remember(new PostIntel(postId, subject, kind, delivery.DeliveryId, observationId,
                report.OriginalObserver, matchingClaimId, trustedSource, receipt.ReceivedTick));
        }

        /// <summary>Call after Command accepts the witness's return to a secure post.</summary>
        public bool RecordSecuredSighting(AgentId subject, in SecureEscapeFact escape)
        {
            var sighting = escape.Sighting;
            return sighting.Kind == AgentEvidenceKind.ConfirmedSighting && InformationReadings.IsObservation(sighting) &&
                escape.EscapeTick >= sighting.ObservedTick &&
                Remember(new PostIntel(escape.SecuredAtNodeId, subject, PostIntelKind.TitanSighting, escape.EscapeId,
                    sighting.ObservationId, sighting.Observer, null, true, escape.EscapeTick));
        }

        /// <summary>Call after the post records the missed check-in. A successful check-in is a different fact.</summary>
        public bool RecordMissedCheckIn(AgentId subject, in RoutineCheckIn checkIn) =>
            checkIn.DueTick >= 0 && checkIn.MissedTick > checkIn.DueTick &&
            Remember(new PostIntel(checkIn.NodeId, subject, PostIntelKind.MissingPatrol, checkIn.CheckInId,
                checkIn.CheckInId, checkIn.Actor, null, false, checkIn.MissedTick));

        public PostKnowledgeRead Read(string postId, AgentId subject)
        {
            var key = (postId, subject);
            if (views.TryGetValue(key, out var view))
                return view;
            if (!facts.TryGetValue(key, out var evidence))
                return default;

            view = PostKnowledgeRules.Project(evidence);
            views.Add(key, view);
            return view;
        }

        public PostKnowledgeSaveSection CaptureSave()
        {
            var rows = new List<PostIntel>();
            foreach (var group in facts.Values)
                rows.AddRange(group);
            rows.Sort(CompareFacts);
            return new PostKnowledgeSaveSection { facts = rows.ToArray() };
        }

        public static PostKnowledge Restore(IEnumerable<CommandNode> posts, PostKnowledgeSaveSection saved)
        {
            var knowledge = new PostKnowledge(posts);
            if (saved == null)
                return knowledge;
            if (saved.version != PostKnowledgeSaveSection.CurrentVersion || saved.facts == null)
                throw new ArgumentException("Invalid post knowledge section.", nameof(saved));

            foreach (var fact in saved.facts)
                if (!knowledge.Remember(fact))
                    throw new ArgumentException("Invalid or duplicate post knowledge fact.", nameof(saved));
            return knowledge;
        }

        private bool Remember(in PostIntel fact)
        {
            if (fact.PostId == null || !receivers.ContainsKey(fact.PostId) || !fact.Subject.IsValid ||
                !fact.OriginalObserver.IsValid || !InformationReadings.HasId(fact.SourceId) ||
                !InformationReadings.HasId(fact.ObservationId) || fact.ReceivedTick < 0 ||
                fact.Kind < PostIntelKind.TitanClue || fact.Kind > PostIntelKind.L5 ||
                (!string.IsNullOrEmpty(fact.MatchingClaimId) && !InformationReadings.HasId(fact.MatchingClaimId)))
                return false;

            var key = (fact.PostId, fact.Subject);
            if (!facts.TryGetValue(key, out var group))
            {
                group = new List<PostIntel>();
                facts.Add(key, group);
            }

            foreach (var previous in group)
                if (previous.Kind == fact.Kind && previous.ObservationId == fact.ObservationId &&
                    previous.OriginalObserver.Equals(fact.OriginalObserver))
                    return false;

            group.Add(fact);
            views.Remove(key);
            return true;
        }

        private static int CompareFacts(PostIntel first, PostIntel second)
        {
            int order = first.ReceivedTick.CompareTo(second.ReceivedTick);
            if (order != 0) return order;
            order = string.CompareOrdinal(first.PostId, second.PostId);
            if (order != 0) return order;
            order = string.CompareOrdinal(first.Subject.Value, second.Subject.Value);
            if (order != 0) return order;
            order = first.Kind.CompareTo(second.Kind);
            if (order != 0) return order;
            order = string.CompareOrdinal(first.OriginalObserver.Value, second.OriginalObserver.Value);
            return order != 0 ? order : string.CompareOrdinal(first.ObservationId, second.ObservationId);
        }
    }
}
