using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Wanted
{
    [Serializable]
    public struct PostIntel
    {
        [SerializeField] private string postId;
        [SerializeField] private AgentId subject;
        [SerializeField] private PostIntelKind kind;
        [SerializeField] private string sourceId;
        [SerializeField] private string observationId;
        [SerializeField] private AgentId originalObserver;
        [SerializeField] private string matchingClaimId;
        [SerializeField] private bool trustedSource;
        [SerializeField] private long receivedTick;

        public string PostId => postId;
        public AgentId Subject => subject;
        public PostIntelKind Kind => kind;
        public string SourceId => sourceId;
        public AgentId OriginalObserver => originalObserver;
        public long ReceivedTick => receivedTick;
        internal string ObservationId => observationId;
        internal string MatchingClaimId => matchingClaimId;
        internal bool TrustedSource => trustedSource;

        internal PostIntel(string postId, AgentId subject, PostIntelKind kind, string sourceId,
            string observationId, AgentId originalObserver, string matchingClaimId, bool trustedSource,
            long receivedTick)
        {
            this.postId = postId;
            this.subject = subject;
            this.kind = kind;
            this.sourceId = sourceId;
            this.observationId = observationId;
            this.originalObserver = originalObserver;
            this.matchingClaimId = matchingClaimId;
            this.trustedSource = trustedSource;
            this.receivedTick = receivedTick;
        }
    }
}
