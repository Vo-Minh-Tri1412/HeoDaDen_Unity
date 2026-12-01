using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Interaction
{
    public sealed class WorldInteraction
    {
        public string Prompt { get; }
        internal Func<Vector3?> Position { get; }
        internal Func<bool> Execute { get; }

        // A null position withdraws this action, for example after pickup or unload.
        public WorldInteraction(string prompt, Func<Vector3?> position, Func<bool> execute)
        {
            if (string.IsNullOrWhiteSpace(prompt)) throw new ArgumentException(nameof(prompt));
            Prompt = prompt;
            Position = position ?? throw new ArgumentNullException(nameof(position));
            Execute = execute ?? throw new ArgumentNullException(nameof(execute));
        }
    }
}
