using System;
using System.Globalization;
using System.Text;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Audio.Runtime
{
    /// <summary>Length-prefixed, ordinal identities with culture-independent numbers.</summary>
    public static class AcousticIdentity
    {
        public static string Effect(in ActionEffectKey key)
        {
            if (!Valid(key.Execution.Driver) || key.Execution.Number < 0 || key.Ordinal < 0 ||
                !AcousticValue.Id(key.EffectId) || (key.Recipient.HasValue && !Valid(key.Recipient.Value)))
                throw new ArgumentException("Invalid committed effect key.", nameof(key));

            return Encode("effect", Subject(key.Execution.Driver), Number(key.Execution.Number),
                key.EffectId, Number(key.Ordinal), key.Recipient.HasValue ? Subject(key.Recipient.Value) : "");
        }

        public static string Generation(string sourceInstanceId, long generation)
        {
            if (!AcousticValue.Id(sourceInstanceId) || generation < 0)
                throw new ArgumentException("Invalid source generation.");

            return Encode("generation", sourceInstanceId, Number(generation));
        }

        internal static string Encode(params string[] fields)
        {
            var result = new StringBuilder();
            foreach (string field in fields)
                result.Append(Number(field.Length)).Append(':').Append(field);
            return result.ToString();
        }

        internal static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

        private static string Subject(in SubjectRef value) =>
            Encode(Number((int)value.Kind), value.InstanceId, Number(value.Generation));

        private static bool Valid(in SubjectRef value) =>
            AcousticValue.Id(value.InstanceId) && value.Generation >= 0 &&
            Enum.IsDefined(typeof(SubjectKind), value.Kind);
    }
}
