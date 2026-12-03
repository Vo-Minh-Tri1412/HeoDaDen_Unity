using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Tests.EditMode.Perception
{
    internal sealed class StealthPerceptionFixture
    {
        internal static readonly SubjectRef Guard = new(SubjectKind.Agent, "guard", 1);
        internal static readonly SubjectRef Civilian = new(SubjectKind.Agent, "civilian", 1);
        internal static readonly SubjectRef Target = new(SubjectKind.Agent, "subject", 2);
        internal readonly StealthPerceptionWorld World = new();
        internal AgentDetail Detail = AgentDetail.Near;
        internal bool Recognizable = true;
        internal readonly AgentPerception Perception;

        internal StealthPerceptionFixture(float identificationSeconds = 0.2f)
        {
            Profile = CreateProfile(identificationSeconds);
            World.Points.Add(Point(0, 0, 0));
            Perception = NewWriter();
        }

        internal PerceptionProfile Profile { get; }

        internal AgentPerception NewWriter() => new(World, subject => new AgentId(subject.InstanceId),
            _ => Profile, (_, _) => Detail,
            (_, subject) => new SightEvidenceProfile("fixture.sighting",
                Recognizable ? new AgentId(subject.InstanceId) : default, 0));

        // TODO(author) These values exercise the rules and do not tune the playable route.
        internal static PerceptionProfile CreateProfile(float dwell = 0.2f) =>
            new(new AgentSenses
                {
                    sightRange = 24, fieldOfView = 80, identificationSeconds = dwell, hearingThreshold = 0.15f,
                    scentThreshold = 0.10f
                },
                70, new SightBand(16, 150, 100, 0.3f), 1, 0.35f, 0.25f, 0.10f, 0.65f, 0.45f,
                12, 12, 60, 0.1f, 2, 8);

        internal static SightPoint Point(float distance, float yaw, float pitch, float transmission = 1,
            float light = 1, bool ready = true) =>
            new(1, distance, yaw, pitch, transmission, light, ready);

        internal AgentTraceCandidate Trace(string id, StimulusChannel channel, long tick = 0, float distance = 4,
            float effectiveRange = 8, float intensity = 1) =>
            new(new AgentTrace(id, "fixture.trace", new AgentWorldPoint(World.Point.RegionId, World.Point.Position),
                new AgentId(Target.InstanceId), 0, tick, 80, channel, intensity, 16, 0.5f), distance, effectiveRange);
    }
}
