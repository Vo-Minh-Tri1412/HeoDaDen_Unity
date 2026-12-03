using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Letters.Transport
{
    public interface IOrbRouteWorld
    {
        /// <summary>Read verified dispatcher position, route or re-route, channel/range and current recipient
        /// in the single simulation tick. Origin seeds position only when launching.</summary>
        OrbRouteRead Read(in OrbMessageRef message, AgentWorldPoint? position, long tick);
        bool CanDisclosePosition(in OrbMessageRef message, in SubjectRef viewer, in AgentWorldPoint position, long tick);
    }
}
