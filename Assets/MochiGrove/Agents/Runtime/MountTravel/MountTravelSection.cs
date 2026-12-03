namespace MochiGrove.Agents.Runtime.MountTravel
{
    public sealed class MountTravelSection
    {
        public int Version { get; }
        public MountState[] States { get; }
        public MountOrderReceipt[] Orders { get; }

        public MountTravelSection(int version, MountState[] states, MountOrderReceipt[] orders) =>
            (Version, States, Orders) = (version, states, orders);
    }
}
