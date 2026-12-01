using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Actions
{
    [CreateAssetMenu(menuName = "MochiGrove/Gameplay/Dodge Definition")]
    public sealed class DodgeDefinition : ScriptableObject
    {
        [SerializeField, Min(0)] private float activeStartSeconds = .033333f;
        [SerializeField, Min(0)] private float activeEndSeconds = .266667f;
        [SerializeField, Min(0)] private float motionSeconds = .4f;
        [SerializeField, Min(0)] private float exitBlendSeconds = .1f;
        [SerializeField, Min(.1f)] private float distanceMetres = 2.4f;

        public (ActionTiming timing, float distance) Snapshot()
        {
            if (!float.IsFinite(distanceMetres) || distanceMetres <= 0)
                throw new InvalidOperationException("A dodge requires a positive movement distance.");
            int start = ActionTiming.ToTicks(activeStartSeconds);
            if (start < 1) throw new InvalidOperationException("A dodge requires at least one startup tick.");
            return (new ActionTiming(start, ActionTiming.ToTicks(activeEndSeconds), ActionTiming.ToTicks(motionSeconds),
                ActionTiming.ToTicks(exitBlendSeconds)), distanceMetres);
        }
    }
}
