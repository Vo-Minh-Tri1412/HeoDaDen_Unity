using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    public interface IDialogue
    {
        DialogueSubmit Raise(in DialogueHook occurrence);
        DialogueSubmit Submit(in DialogueInput input);
        void Step(long tick);
        void Interrupt(in SubjectRef participant, long tick);
        void EndAll(long tick);
        bool TryReadView(in ActionExecutionId execution, out DialogueViewRead view, List<DialogueChoiceRead> choices);
        event Action<DialogueLineStarted> LineStarted;
        event Action<DialogueEnded> Ended;
    }
}
