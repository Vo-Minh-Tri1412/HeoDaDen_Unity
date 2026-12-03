using System.Collections.Generic;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    public interface IDialogueHistory
    {
        void Capture(List<DialogueRepeatRead> destination);
        bool TryRestore(IReadOnlyList<DialogueRepeatRead> rows, long tick);
    }
}
