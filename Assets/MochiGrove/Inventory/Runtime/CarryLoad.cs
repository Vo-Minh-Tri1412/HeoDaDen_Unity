using System;
using UnityEngine;

namespace MochiGrove.Inventory
{
    /// <summary>
    /// Carried mass → movement multiplier. One rule shared by every creature that carries containers
    /// (player, horse). Numbers are authored placeholders until the author tunes them.
    /// </summary>
    [CreateAssetMenu(menuName = "MochiGrove/Inventory/Carry Load")]
    public sealed class CarryLoad : ScriptableObject
    {
        [SerializeField, Min(0)] private float freeKilograms = 12;
        [SerializeField, Min(.1f)] private float fullLoadKilograms = 40;
        [SerializeField, Range(.1f, 1)] private float slowestMultiplier = .45f;

        public float SpeedMultiplier(float carriedKilograms) =>
            Evaluate(carriedKilograms, freeKilograms, fullLoadKilograms, slowestMultiplier);

        public static float Evaluate(float carried, float free, float full, float slowest)
        {
            if (!float.IsFinite(carried) || carried <= free) return 1;
            if (full <= free) return slowest;
            return Mathf.Lerp(1, slowest, Mathf.Clamp01((carried - free) / (full - free)));
        }

        private void OnValidate()
        {
            if (fullLoadKilograms <= freeKilograms) fullLoadKilograms = freeKilograms + .1f;
        }
    }
}
