namespace MochiGrove.Agents.Runtime
{
    internal sealed class CasualtyIncident
    {
        internal CasualtyFact FirstDeath { get; }
        internal long LastDeathTick { get; private set; }
        internal long? ThresholdTick { get; private set; }
        private int count;

        internal CasualtyIncident(in CasualtyFact firstDeath)
        {
            FirstDeath = firstDeath;
        }

        internal void RecordDeath(long tick, int threshold)
        {
            LastDeathTick = tick;
            count++;
            if (count == threshold)
                ThresholdTick = tick;
        }
    }
}
