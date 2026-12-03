using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime.Wanted
{
    internal static class PostKnowledgeRules
    {
        internal static PostKnowledgeRead Project(List<PostIntel> facts)
        {
            var titanClaims = new Dictionary<string, (PostIntel Best, PostIntel? Other)>(StringComparer.Ordinal);
            var leaderClaims = new Dictionary<string, (PostIntel Best, PostIntel? Other)>(StringComparer.Ordinal);
            PostIntel? sighting = null;
            PostIntel? corpse = null;
            PostIntel? missing = null;
            bool trustedTitanSource = false;
            foreach (var fact in facts)
            {
                switch (fact.Kind)
                {
                    case PostIntelKind.TitanClue:
                        Index(titanClaims, fact);
                        trustedTitanSource |= fact.TrustedSource;
                        break;
                    case PostIntelKind.TitanSighting:
                        sighting = Newest(sighting, fact);
                        break;
                    case PostIntelKind.Corpse:
                        corpse = Newest(corpse, fact);
                        break;
                    case PostIntelKind.MissingPatrol:
                        missing = Newest(missing, fact);
                        break;
                    default:
                        Index(leaderClaims, fact);
                        break;
                }
            }

            PostKnowledgeIcon titan = default;
            PostKnowledgeIcon face = default;
            SubjectKnowledgeLevel k = SubjectKnowledgeLevel.K0;
            foreach (var fact in facts)
            {
                if (fact.Kind == PostIntelKind.TitanClue)
                {
                    var supporting = Match(titanClaims, fact);
                    var certainty = supporting.HasValue ? WantedCertainty.Solid : WantedCertainty.Faded;
                    if (certainty > titan.Certainty || (certainty == titan.Certainty && Prefer(fact, titan.Source.Value)))
                        titan = new PostKnowledgeIcon(certainty, fact, supporting);
                }
                else if (fact.Kind >= PostIntelKind.L1)
                {
                    var supporting = Match(leaderClaims, fact);
                    var level = fact.Kind switch
                    {
                        PostIntelKind.L1 => SubjectKnowledgeLevel.K3,
                        PostIntelKind.L2 => supporting.HasValue ? SubjectKnowledgeLevel.K3 : SubjectKnowledgeLevel.K2,
                        _ => supporting.HasValue ? SubjectKnowledgeLevel.K2 : SubjectKnowledgeLevel.K1
                    };
                    if (level > k || (level == k && Prefer(fact, face.Source.Value)))
                    {
                        k = level;
                        face = new PostKnowledgeIcon(k == SubjectKnowledgeLevel.K1 ? WantedCertainty.Faded :
                            WantedCertainty.Solid, fact, supporting);
                    }
                }
            }

            if (sighting.HasValue)
                titan = new PostKnowledgeIcon(WantedCertainty.Solid, sighting.Value);
            var deaths = corpse.HasValue ? new PostKnowledgeIcon(WantedCertainty.Solid, corpse.Value) :
                missing.HasValue ? new PostKnowledgeIcon(WantedCertainty.Faded, missing.Value) : default;
            return new PostKnowledgeRead(titan, face, deaths, k, trustedTitanSource);
        }

        private static void Index(Dictionary<string, (PostIntel Best, PostIntel? Other)> claims, in PostIntel fact)
        {
            var key = fact.MatchingClaimId;
            if (string.IsNullOrEmpty(key))
                return;
            if (!claims.TryGetValue(key, out var match))
                claims.Add(key, (fact, null));
            else if (fact.OriginalObserver.Equals(match.Best.OriginalObserver))
                claims[key] = (Prefer(fact, match.Best) ? fact : match.Best, match.Other);
            else if (Prefer(fact, match.Best))
                claims[key] = (fact, match.Best);
            else
                claims[key] = (match.Best, Newest(match.Other, fact));
        }

        private static PostIntel? Match(Dictionary<string, (PostIntel Best, PostIntel? Other)> claims,
            in PostIntel fact)
        {
            if (string.IsNullOrEmpty(fact.MatchingClaimId) || !claims.TryGetValue(fact.MatchingClaimId, out var match))
                return null;
            return fact.OriginalObserver.Equals(match.Best.OriginalObserver) ? match.Other : match.Best;
        }

        private static PostIntel Newest(PostIntel? current, in PostIntel next) =>
            !current.HasValue || Prefer(next, current.Value) ? next : current.Value;

        private static bool Prefer(in PostIntel next, in PostIntel current)
        {
            if (next.ReceivedTick != current.ReceivedTick)
                return next.ReceivedTick > current.ReceivedTick;
            int order = string.CompareOrdinal(next.SourceId, current.SourceId);
            if (order != 0)
                return order < 0;
            order = string.CompareOrdinal(next.OriginalObserver.Value, current.OriginalObserver.Value);
            return order != 0 ? order < 0 : string.CompareOrdinal(next.ObservationId, current.ObservationId) < 0;
        }
    }
}
