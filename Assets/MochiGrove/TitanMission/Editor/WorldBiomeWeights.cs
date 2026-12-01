namespace MochiGrove.TitanMission.Editor
{
    /// <summary>Terrain splat weights sampled at a world XZ coordinate for ecological dressing.</summary>
    public readonly struct WorldBiomeWeights
    {
        public readonly float Meadow;
        public readonly float Forest;
        public readonly float Snow;
        public readonly float Rock;
        public readonly float Sand;

        public WorldBiomeWeights(float meadow, float forest, float snow, float rock, float sand)
        {
            Meadow = meadow;
            Forest = forest;
            Snow = snow;
            Rock = rock;
            Sand = sand;
        }

        public float GrassSum => Meadow + Forest;
    }
}
