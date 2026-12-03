namespace MochiGrove.Audio.Runtime.Contracts
{
    public readonly struct AcousticLoadRead
    {
        public readonly string ContactKindId;
        public readonly float CarriedKg, FullLoadKg, GearGain;

        public AcousticLoadRead(string contactKindId, float carriedKg, float fullLoadKg, float gearGain) =>
            (ContactKindId, CarriedKg, FullLoadKg, GearGain) = (contactKindId, carriedKg, fullLoadKg, gearGain);
    }
}
