using System;

namespace MochiGrove.Agents.Runtime
{
    public interface IAgentCommand
    {
        event Action<SearchOrder> SearchDecided;
        event Action<SearchOrder> SearchDeployed;
        bool RecordCasualty(in CasualtyFact casualty);
        bool RecordCasualtyObservation(in CasualtyObservation observation);
        bool RecordSecureEscape(in SecureEscapeFact escape);
        bool AcceptReceipt(string commandNodeId, in ReportReceipt receipt);
        bool RecordMissedCheckIn(in RoutineCheckIn checkIn);
        void Step(long tick);
    }
}
