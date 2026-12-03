namespace MochiGrove.Agents.Runtime.MountTravel
{
    public readonly struct MountFrame
    {
        public readonly AgentWorldPoint Position;
        public readonly float Speed, BodyKg, CargoKg, LoadMultiplier, LegMultiplier, TerrainMultiplier;
        public readonly bool Living, SeatUsable;

        public MountFrame(AgentWorldPoint position, float speed, float bodyKg, float cargoKg, float loadMultiplier,
            float legMultiplier, float terrainMultiplier, bool living, bool seatUsable) =>
            (Position, Speed, BodyKg, CargoKg, LoadMultiplier, LegMultiplier, TerrainMultiplier, Living, SeatUsable) =
            (position, speed, bodyKg, cargoKg, loadMultiplier, legMultiplier, terrainMultiplier, living, seatUsable);
    }
}
