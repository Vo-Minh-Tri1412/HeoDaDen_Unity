using System;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public readonly struct MeleeWindow
    {
        public readonly string Id;
        public readonly int Start, End;

        // Relative to admission. End is exclusive.
        public MeleeWindow(string id, int start, int end)
        {
            if (string.IsNullOrWhiteSpace(id) || start < 0 || end <= start)
                throw new ArgumentException("Invalid Melee hit window.");
            (Id, Start, End) = (id, start, end);
        }
    }
}
