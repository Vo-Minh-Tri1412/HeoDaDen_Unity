using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    public readonly struct DialogueLineStarted
    {
        public ActionExecutionId Execution { get; }
        public long Revision { get; }
        public SubjectRef Speaker { get; }
        public string VoiceProfileId { get; }
        public AgentWorldPoint Position { get; }
        public long Tick { get; }

        public DialogueLineStarted(ActionExecutionId execution, long revision, SubjectRef speaker, string voiceProfileId, AgentWorldPoint position, long tick)
        {
            Execution = execution;
            Revision = revision;
            Speaker = speaker;
            VoiceProfileId = voiceProfileId;
            Position = position;
            Tick = tick;
        }
    }
}
