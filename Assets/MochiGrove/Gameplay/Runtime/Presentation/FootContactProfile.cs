using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    [CreateAssetMenu(menuName = "MochiGrove/Gameplay/Foot Contact Profile")]
    public sealed class FootContactProfile : ScriptableObject
    {
        [SerializeField] private FootContactTrack walk;
        [SerializeField] private FootContactTrack run;
        [SerializeField] private FootContactTrack sprint;
        [SerializeField, Min(.01f)] private float minimumSpeed = .16f;
        [SerializeField, Min(.01f)] private float probeAboveSole = .15f;
        [SerializeField, Min(.01f)] private float probeBelowSole = .20f;

        internal bool Matches(CharacterClipSet clips) => walk != null && run != null &&
            walk.Matches(clips.Walk) && run.Matches(clips.Run) &&
            (!clips.Sprint || sprint != null && sprint.Matches(clips.Sprint)) &&
            minimumSpeed > 0f && float.IsFinite(minimumSpeed) &&
            probeAboveSole > 0f && float.IsFinite(probeAboveSole) &&
            probeBelowSole > 0f && float.IsFinite(probeBelowSole);
        internal bool IsMoving(float speed) => speed >= minimumSpeed;
        internal double Advance(float speed, float runWeight, float sprintWeight, double elapsed) =>
            speed * elapsed / Mathf.Lerp(Mathf.Lerp(walk.MetersPerContact, run.MetersPerContact, runWeight),
                sprintWeight > 0f ? sprint.MetersPerContact : run.MetersPerContact, sprintWeight);
        internal double WalkSeconds(double stepPhase) => walk.ClipSeconds(stepPhase);
        internal double RunSeconds(double stepPhase) => run.ClipSeconds(stepPhase);
        internal double SprintSeconds(double stepPhase) => sprint.ClipSeconds(stepPhase);
        internal Vector3 SupportOffset(long step, float runWeight, float sprintWeight)
        {
            var offset = Vector3.Lerp(walk.SupportOffset(step), run.SupportOffset(step), runWeight);
            return sprintWeight > 0f ? Vector3.Lerp(offset, sprint.SupportOffset(step), sprintWeight) : offset;
        }
        internal float ProbeTop => probeAboveSole;
        internal float ProbeLength => probeAboveSole + probeBelowSole;
    }
}
