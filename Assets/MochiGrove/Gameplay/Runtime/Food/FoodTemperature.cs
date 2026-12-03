namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct FoodTemperature
    {
        public readonly double Celsius;
        public readonly bool AmbientOnly;
        // Stable between changes of holder/site or cover. Environment and the ledger provide it together.
        public readonly long SiteRevision;

        public FoodTemperature(double celsius, bool ambientOnly, long siteRevision) =>
            (Celsius, AmbientOnly, SiteRevision) = (celsius, ambientOnly, siteRevision);
    }
}
