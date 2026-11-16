namespace MochiGrove.Gameplay.Runtime.Abilities
{
    public readonly struct AbilityHandle
    {
        internal AbilityExecutor Owner { get; }
        public long Value { get; }
        internal AbilityHandle(AbilityExecutor owner, long value) { Owner = owner; Value = value; }
    }
}
