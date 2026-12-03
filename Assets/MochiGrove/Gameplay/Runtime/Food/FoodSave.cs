using System;
using System.Collections.Generic;

namespace MochiGrove.Gameplay.Runtime.Food
{
    /// <summary>Food's C00 candidate data. Inventory, temperature and traces are captured by their owners.</summary>
    public sealed class FoodSave
    {
        public const int CurrentVersion = 1;
        public int Version { get; }
        public Guid Attempt { get; }
        public long Tick { get; }
        public IReadOnlyList<FoodPortionSave> Portions { get; }
        public IReadOnlyList<CarcassSave> Carcasses { get; }
        public IReadOnlyList<FoodActionSave> Actions { get; }

        public FoodSave(int version, Guid attempt, long tick, IEnumerable<FoodPortionSave> portions,
            IEnumerable<CarcassSave> carcasses, IEnumerable<FoodActionSave> actions)
        {
            (Version, Attempt, Tick) = (version, attempt, tick);
            Portions = new List<FoodPortionSave>(portions).AsReadOnly();
            Carcasses = new List<CarcassSave>(carcasses).AsReadOnly();
            Actions = new List<FoodActionSave>(actions).AsReadOnly();
        }
    }
}
