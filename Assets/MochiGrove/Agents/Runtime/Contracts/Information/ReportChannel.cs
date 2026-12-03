using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Report Channel")]
    public sealed class ReportChannel : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField, Min(0)] private float rangeMeters;
        [SerializeField, Min(0)] private float checkInRangeMeters = 2;
        [SerializeField, Min(0)] private int delayTicks;
        [SerializeField, Min(1)] private int lifetimeTicks;

        public string Id => id;
        public float RangeMeters => rangeMeters;
        public float CheckInRangeMeters => checkInRangeMeters;
        public int DelayTicks => delayTicks;
        public int LifetimeTicks => lifetimeTicks;
    }
}
