using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Encounters
{
    public sealed class EncounterStepReceipt
    {
        public EncounterStep Step { get; }
        public IReadOnlyList<ActionEffectKey> Effects { get; }

        public EncounterStepReceipt(EncounterStep step, IEnumerable<ActionEffectKey> effects)
        {
            var keys = effects?.ToArray() ?? throw new ArgumentNullException(nameof(effects));
            if (keys.Any(key => !InformationReadings.HasId(key.EffectId) || key.Execution.Number < 0 || key.Ordinal < 0 ||
                !InformationReadings.HasId(key.Execution.Driver.InstanceId)) || keys.Distinct().Count() != keys.Length)
                throw new ArgumentException("Invalid committed effect keys.");
            Step = step;
            Effects = Array.AsReadOnly(keys);
        }
    }
}
