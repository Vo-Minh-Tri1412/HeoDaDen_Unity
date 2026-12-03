using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace MochiGrove.Agents.Runtime.Encounters
{
    public sealed class EncounterRandom
    {
        private readonly long attemptSeed;

        public EncounterRandom(long attemptSeed) => this.attemptSeed = attemptSeed;

        public int DrawSigned(in EncounterStep step, int slot, int variance)
        {
            if (slot < 0 || variance < 0 || variance > 100 || step.Ordinal < 0 ||
                string.IsNullOrEmpty(step.EncounterId) || string.IsNullOrEmpty(step.RulesRevision))
                throw new ArgumentException("Invalid encounter draw identity or variance.");
            if (variance == 0)
                return 0;

            ulong range = (ulong)(variance * 2 + 1);
            ulong limit = (1UL << 32) / range * range;
            using var input = new MemoryStream();
            using var writer = new BinaryWriter(input, new UTF8Encoding(false, true), true);
            writer.Write(attemptSeed);
            WriteId(writer, step.EncounterId);
            writer.Write(step.Ordinal);
            writer.Write(slot);
            WriteId(writer, step.RulesRevision);
            long offset = input.Position;

            using var sha = SHA256.Create();
            for (uint counter = 0; ; counter++)
            {
                input.Position = offset;
                writer.Write(counter);
                writer.Flush();
                var hash = sha.ComputeHash(input.GetBuffer(), 0, (int)input.Length);
                uint sample = (uint)hash[0] | ((uint)hash[1] << 8) | ((uint)hash[2] << 16) | ((uint)hash[3] << 24);
                if (sample < limit)
                    return (int)(sample % range) - variance;
            }
        }

        private static void WriteId(BinaryWriter writer, string id)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(id);
            writer.Write(bytes.Length);
            writer.Write(bytes);
        }
    }
}
