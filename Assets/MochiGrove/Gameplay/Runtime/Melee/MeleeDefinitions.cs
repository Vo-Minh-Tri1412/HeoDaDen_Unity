using System;
using System.Collections.Generic;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    /// <summary>Immutable runtime catalog assembled from reviewed authoring by Integration.</summary>
    public sealed class MeleeDefinitions
    {
        private readonly Dictionary<string, MeleeMove> moves;
        private readonly Dictionary<string, MeleeGuardProfile> guards;
        private readonly Dictionary<string, MeleeCoverageProfile> coverage;
        private readonly Dictionary<string, MeleeResourceProfile> resources;
        private readonly Dictionary<string, MeleeLandingProfile> landings;

        public MeleeDefinitions(IEnumerable<MeleeMove> moves, IEnumerable<MeleeGuardProfile> guards,
            IEnumerable<MeleeCoverageProfile> coverage, IEnumerable<MeleeResourceProfile> resources,
            IEnumerable<MeleeLandingProfile> landings)
        {
            this.moves = Index(moves, x => x.Id);
            this.guards = Index(guards, x => x.Id);
            this.coverage = Index(coverage, x => x.Id);
            this.resources = Index(resources, x => x.Id);
            this.landings = Index(landings, x => x.Id);
        }

        public bool TryMove(string id, out MeleeMove move) => Try(moves, id, out move);
        public bool TryGuard(string id, out MeleeGuardProfile guard) => Try(guards, id, out guard);
        public bool TryCoverage(string id, out MeleeCoverageProfile profile) => Try(coverage, id, out profile);
        public bool TryResources(string id, out MeleeResourceProfile profile) => Try(resources, id, out profile);
        public bool TryLanding(string id, out MeleeLandingProfile profile) => Try(landings, id, out profile);

        private static bool Try<T>(Dictionary<string, T> definitions, string id, out T value) where T : class
        {
            value = null;
            return id != null && definitions.TryGetValue(id, out value);
        }

        private static Dictionary<string, T> Index<T>(IEnumerable<T> definitions, Func<T, string> selector) where T : class
        {
            var result = new Dictionary<string, T>(StringComparer.Ordinal);
            foreach (T definition in definitions)
                if (definition == null || !result.TryAdd(selector(definition), definition))
                    throw new ArgumentException("Missing or duplicate Melee definition.");
            return result;
        }
    }
}
