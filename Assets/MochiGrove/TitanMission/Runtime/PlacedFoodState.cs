using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class PlacedFoodState
    {
        public string instanceId;
        public string recipeId;
        public Vector3 position;
        public bool cooked;
        public float heatSeconds;
        public bool hasThermalSample;
        public double celsius, liquidFraction;

        internal static PlacedFoodState At(Vector3 point, string recipeId = null) => new PlacedFoodState
        {
            instanceId = Guid.NewGuid().ToString("N"), position = point, recipeId = recipeId
        };
    }
}
