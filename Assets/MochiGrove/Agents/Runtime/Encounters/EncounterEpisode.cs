using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime.Encounters
{
    internal sealed class EncounterEpisode
    {
        internal readonly EncounterContactWindow Window;
        internal readonly string Id;
        internal readonly Dictionary<int, EncounterStepReceipt> Receipts = new();
        internal int Ordinal, Exchanges;
        internal EncounterPhase Phase;
        internal long NextTick;
        internal bool NearOwned, Closed;
        internal string SideA, SideB;

        internal EncounterEpisode(EncounterContactWindow window, string id, long tick) =>
            (Window, Id, NextTick) = (window, id, tick);

        internal EncounterEpisode Fork()
        {
            var copy = new EncounterEpisode(Window, Id, NextTick)
            {
                Ordinal = Ordinal,
                Exchanges = Exchanges,
                Phase = Phase,
                NearOwned = NearOwned,
                Closed = Closed,
                SideA = SideA,
                SideB = SideB
            };
            foreach (var pair in Receipts)
                copy.Receipts.Add(pair.Key, pair.Value);
            return copy;
        }
    }
}
