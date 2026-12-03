using MochiGrove.Agents.Runtime;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    public readonly struct DialogueAccessRead
    {
        public AgentWorldPoint VoicePoint { get; }
        public float DistanceMeters { get; }
        public float LocalReachMeters { get; }
        public bool SpeakerReady { get; }
        public bool SpeakerCanSpeak { get; }
        public bool ListenerReady { get; }
        public bool ListenerCanHearSpeech { get; }
        public bool ListenerCanUnderstand { get; }
        public bool ChannelQualified { get; }
        public bool ParticipationAllowed { get; }

        public DialogueAccessRead(AgentWorldPoint voicePoint, float distanceMeters, float localReachMeters, bool speakerReady, bool speakerCanSpeak, bool listenerReady, bool listenerCanHearSpeech, bool listenerCanUnderstand, bool channelQualified, bool participationAllowed)
        {
            VoicePoint = voicePoint;
            DistanceMeters = distanceMeters;
            LocalReachMeters = localReachMeters;
            SpeakerReady = speakerReady;
            SpeakerCanSpeak = speakerCanSpeak;
            ListenerReady = listenerReady;
            ListenerCanHearSpeech = listenerCanHearSpeech;
            ListenerCanUnderstand = listenerCanUnderstand;
            ChannelQualified = channelQualified;
            ParticipationAllowed = participationAllowed;
        }
    }
}
