using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    public interface IElementalReactive
    {
        void ApplyThermal(float deltaCelsius, Vector3 sourcePoint);
        void ApplyWet(float durationSeconds, Vector3 sourcePoint);
        void ApplyWindPush(Vector3 impulse);
        void ApplyIllumination(float lightDelta, Vector3 sourcePoint);
    }
}
