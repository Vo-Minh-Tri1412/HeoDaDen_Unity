using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Trajectory
{
    [CreateAssetMenu(menuName = "MochiGrove/Gameplay/Trajectory Profile")]
    public sealed class TrajectoryProfile : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float rangeMetres = 25;
        [SerializeField, Min(0.1f)] private float maximumLengthMetres = 40;
        [SerializeField, Min(0.01f)] private float sampleSpacingMetres = 0.2f;
        [SerializeField, Min(0.01f)] private float minimumRadiusMetres = 0.75f;
        [SerializeField, Range(2, 256)] private int maximumRawPoints = 256;
        [SerializeField, Range(2, 256)] private int maximumWorldPoints = 256;
        [SerializeField, Min(0.1f)] private float strokeSpacingAt1080 = 4;
        [SerializeField, Min(0.1f)] private float minimumStrokeAt1080 = 24;
        [SerializeField, Range(0, 100)] private float cursorMarginAt1080 = 8;

        public TrajectorySettings Snapshot() => new TrajectorySettings(rangeMetres, maximumLengthMetres,
            sampleSpacingMetres, minimumRadiusMetres, maximumRawPoints, maximumWorldPoints,
            strokeSpacingAt1080, minimumStrokeAt1080, cursorMarginAt1080);
    }
}
