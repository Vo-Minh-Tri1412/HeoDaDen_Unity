using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.TitanBehaviour
{
    public sealed class TitanUtilityTerm
    {
        private readonly AnimationCurve curve;
        public TitanDrive Drive { get; }
        public float Weight { get; }

        public TitanUtilityTerm(TitanDrive drive, float weight, AnimationCurve curve)
        {
            if (!Enum.IsDefined(typeof(TitanDrive), drive) || !float.IsFinite(weight) || weight < 0 ||
                curve == null || curve.length < 2 || curve[0].time > 0 || curve[curve.length - 1].time < 1)
                throw new ArgumentException("Invalid Titan utility curve.");
            foreach (var key in curve.keys)
                if (!float.IsFinite(key.time) || !(key.value >= 0 && key.value <= 1))
                    throw new ArgumentException("Invalid Titan utility curve key.");
            Drive = drive;
            Weight = weight;
            this.curve = new AnimationCurve(curve.keys);
        }

        internal float Score(float input) => Mathf.Clamp01(curve.Evaluate(input)) * Weight;
    }
}
