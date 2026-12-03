namespace MochiGrove.Environment.Runtime.Burst
{
    public readonly struct BurstWaterSample
    {
        public readonly string Id;
        public readonly double Distance, Weight, Amount, Capacity;

        public BurstWaterSample(string id, double distance, double weight, double amount, double capacity) =>
            (Id, Distance, Weight, Amount, Capacity) = (id, distance, weight, amount, capacity);
    }
}
