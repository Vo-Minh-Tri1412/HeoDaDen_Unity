using System;
using System.IO;
using System.Security.Cryptography;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    internal static class FoodIdentity
    {
        internal static Guid PortionId(Guid attempt, in ActionEffectKey key, int output)
        {
            using var payload = new MemoryStream();
            using var writer = new BinaryWriter(payload);
            writer.Write(attempt.ToByteArray());
            WriteSubject(writer, key.Execution.Driver);
            writer.Write(key.Execution.Number);
            writer.Write(key.EffectId);
            writer.Write(key.Ordinal);
            writer.Write(key.Recipient.HasValue);
            if (key.Recipient is SubjectRef recipient) WriteSubject(writer, recipient);
            writer.Write(output);
            writer.Flush();
            using var algorithm = SHA256.Create();
            byte[] hash = algorithm.ComputeHash(payload.GetBuffer(), 0, (int)payload.Length);
            return new Guid(hash.AsSpan(0, 16));
        }

        internal static bool Valid(in SubjectRef subject, SubjectKind kind) =>
            subject.Kind == kind && subject.Generation >= 0 && !string.IsNullOrWhiteSpace(subject.InstanceId);

        internal static bool Valid(in ActionEffectKey key) =>
            key.Execution.Number >= 0 && key.Execution.Driver.Generation >= 0 &&
            !string.IsNullOrWhiteSpace(key.Execution.Driver.InstanceId) &&
            !string.IsNullOrWhiteSpace(key.EffectId) && key.Ordinal >= 0;

        private static void WriteSubject(BinaryWriter writer, in SubjectRef subject)
        {
            writer.Write((int)subject.Kind);
            writer.Write(subject.InstanceId);
            writer.Write(subject.Generation);
        }
    }
}
