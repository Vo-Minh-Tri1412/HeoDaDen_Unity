namespace MochiGrove.Environment.Runtime.Burst
{
    public readonly struct BurstWaterCredit
    {
        public readonly string Id;
        public readonly double CubicMetres;

        public BurstWaterCredit(string id, double cubicMetres) => (Id, CubicMetres) = (id, cubicMetres);
    }
}
