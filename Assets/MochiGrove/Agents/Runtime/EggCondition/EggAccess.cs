namespace MochiGrove.Agents.Runtime.EggCondition
{
    public readonly struct EggAccess
    {
        public readonly bool ActorAlive, Contact, InReach, SourceOpen, TargetOpen, HasRoom, SocketUsable,
            Guarded, Supported, InMotionDanger, Loose, ActorFleeing, VerifiedDeathDrop;

        public EggAccess(bool actorAlive, bool contact, bool inReach, bool sourceOpen, bool targetOpen, bool hasRoom,
            bool socketUsable, bool guarded, bool supported, bool inMotionDanger, bool loose, bool actorFleeing,
            bool verifiedDeathDrop) =>
            (ActorAlive, Contact, InReach, SourceOpen, TargetOpen, HasRoom, SocketUsable, Guarded, Supported,
                InMotionDanger, Loose, ActorFleeing, VerifiedDeathDrop) =
            (actorAlive, contact, inReach, sourceOpen, targetOpen, hasRoom, socketUsable, guarded, supported,
                inMotionDanger, loose, actorFleeing, verifiedDeathDrop);
    }
}
