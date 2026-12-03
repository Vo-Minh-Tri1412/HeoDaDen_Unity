using System;
using MochiGrove.Agents.Runtime.Letters;

namespace MochiGrove.Agents.Runtime.Companions.Content
{
    public sealed class StoryletMapClaim
    {
        public string Id { get; }
        public string LabelKey { get; }
        public LetterMapClaim AuthoredClaim { get; }

        public StoryletMapClaim(string id, string labelKey = null, LetterMapClaim authoredClaim = null)
        {
            if (!InformationReadings.HasId(id) ||
                (authoredClaim != null && (!authoredClaim.IsAuthored || authoredClaim.ClaimId != id)))
                throw new ArgumentException("Invalid authored claim.");
            (Id, LabelKey, AuthoredClaim) = (id, labelKey, authoredClaim);
        }
    }
}
