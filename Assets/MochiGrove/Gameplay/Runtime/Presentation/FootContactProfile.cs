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
        [SerializeField] private bool groundFeet;
        [SerializeField, Tooltip("Motor speeds in m/s at full walk, run and sprint weight.")]
        private Vector3 gaitSpeeds;

        internal bool Matches(CharacterClipSet clips) => walk != null && run != null &&
            walk.Matches(clips.Walk) && run.Matches(clips.Run) &&
            (!clips.Sprint || sprint != null && sprint.Matches(clips.Sprint)) &&
            minimumSpeed > 0f && float.IsFinite(minimumSpeed) &&
            probeAboveSole > 0f && float.IsFinite(probeAboveSole) &&
            probeBelowSole > 0f && float.IsFinite(probeBelowSole) &&
            (!groundFeet || float.IsFinite(gaitSpeeds.x) && float.IsFinite(gaitSpeeds.y) &&
                gaitSpeeds.x > minimumSpeed && gaitSpeeds.y > gaitSpeeds.x &&
                (!clips.Sprint || float.IsFinite(gaitSpeeds.z) && gaitSpeeds.z > gaitSpeeds.y));
        internal bool GroundFeet => groundFeet;
        internal void BlendBySpeed(float speed, bool hasSprint, out float idleWeight, out float walkWeight,
            out float runWeight, out float sprintWeight)
        {
            idleWeight = 1f - Mathf.InverseLerp(minimumSpeed, gaitSpeeds.x, speed);
            float running = Mathf.InverseLerp(gaitSpeeds.x, gaitSpeeds.y, speed);
            walkWeight = 1f - idleWeight - running;
            sprintWeight = hasSprint ? Mathf.InverseLerp(gaitSpeeds.y, gaitSpeeds.z, speed) : 0f;
            runWeight = running - sprintWeight;
        }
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
