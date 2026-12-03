using System;
using MochiGrove.Dialogue.Runtime.Ports;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class SandboxDialogueSave
    {
        public string dialogueId, speaker, listener;
        public long nextEligibleTick;
        public bool completedOnce;

        internal SandboxDialogueSave(DialogueRepeatRead row) =>
            (dialogueId, speaker, listener, nextEligibleTick, completedOnce) =
            (row.DialogueId, row.SpeakerAgentId, row.ListenerAgentId, row.NextEligibleTick, row.CompletedOnce);

        internal DialogueRepeatRead Read() => new(dialogueId, speaker, listener, nextEligibleTick, completedOnce);
    }
}
