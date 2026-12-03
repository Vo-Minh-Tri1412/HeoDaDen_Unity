namespace MochiGrove.Agents.Runtime.Wanted
{
    public readonly struct PostKnowledgeRead
    {
        public PostKnowledgeIcon Titan { get; }
        public PostKnowledgeIcon Face { get; }
        public PostKnowledgeIcon Deaths { get; }
        public SubjectKnowledgeLevel K { get; }
        public bool ShowConfirmedFaceMark => K == SubjectKnowledgeLevel.K3;

        private readonly bool trustedTitanSource;

        internal PostKnowledgeRead(PostKnowledgeIcon titan, PostKnowledgeIcon face,
            PostKnowledgeIcon deaths, SubjectKnowledgeLevel k, bool trustedTitanSource)
        {
            Titan = titan;
            Face = face;
            Deaths = deaths;
            K = k;
            this.trustedTitanSource = trustedTitanSource;
        }

        /// <summary>H6 allows a response under high alert even while TN1 remains uncertain.</summary>
        public bool CanActOnTitanReport(PostAlertLevel alert) =>
            Titan.Certainty == WantedCertainty.Solid ||
            (Titan.Certainty == WantedCertainty.Faded &&
                (trustedTitanSource || alert is PostAlertLevel.C2 or PostAlertLevel.C3));
    }
}
