using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Tutorial
{
    // TODO(author): author the opening order, dialogue/camera IDs, title, and timing in the sequence asset.
    [CreateAssetMenu(menuName = "MochiGrove/Tutorial/Opening Sequence")]
    public sealed class OpeningSequenceDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private OpeningStepDefinition[] steps = Array.Empty<OpeningStepDefinition>();

        public string Id => id;
        public IReadOnlyList<OpeningStepDefinition> Steps => steps;

        internal void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || steps == null || steps.Length == 0)
                throw new ArgumentException("An opening sequence needs an ID and at least one step.");

            foreach (var step in steps)
            {
                if (step == null)
                    throw new ArgumentException($"Missing step in opening sequence '{id}'.");
                step.Validate();
            }
        }
    }
}
