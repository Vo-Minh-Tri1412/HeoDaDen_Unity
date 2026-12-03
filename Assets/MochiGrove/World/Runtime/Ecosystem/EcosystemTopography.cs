namespace MochiGrove.World.Runtime.Ecosystem
{
    public readonly struct EcosystemTopography
    {
        public readonly float NorthExposure;
        public readonly float Hollow;
        public readonly float Moisture;

        public EcosystemTopography(float northExposure, float hollow, float moisture)
        {
            NorthExposure = northExposure;
            Hollow = hollow;
            Moisture = moisture;
        }
    }
}
