namespace MochiGrove.Gameplay.Runtime.Contracts.Melee
{
    /// <summary>The hit commit adapter classifies effect transaction outcomes for Melee.</summary>
    public enum HitCommitStatus { Committed, AlreadyCommitted, Rejected, Stale, Unavailable }
}
