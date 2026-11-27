using System;
using System.IO;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class MissionStore : IDisposable
    {
        private readonly string primary;
        private readonly FileStream lease;
        private bool recovered;

        internal MissionStore(string directory)
        {
            Directory.CreateDirectory(directory);
            primary = Path.Combine(directory, "mission.json");
            lease = new FileStream(primary + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        internal MissionSession Load(MissionTuning tuning, Vector3 titan, Vector3 player, Action<MissionSession> validatePayload = null)
        {
            try
            {
                if (File.Exists(primary)) return Read(primary, tuning, titan, player, validatePayload);
            }
            catch (InvalidDataException) when (File.Exists(primary + ".bak"))
            {
                recovered = true;
                return Read(primary + ".bak", tuning, titan, player, validatePayload);
            }
            if (File.Exists(primary + ".bak"))
            {
                recovered = true;
                return Read(primary + ".bak", tuning, titan, player, validatePayload);
            }
            if (File.Exists(primary + ".tmp")) throw new InvalidDataException("Interrupted first save requires recovery.");
            var fresh = new MissionSession(tuning, titan, player);
            validatePayload?.Invoke(fresh);
            return fresh;
        }

        private static MissionSession Read(string path, MissionTuning tuning, Vector3 titan, Vector3 player,
            Action<MissionSession> validatePayload = null)
        {
            MissionSnapshot saved;
            try { saved = JsonUtility.FromJson<MissionSnapshot>(File.ReadAllText(path)); }
            catch (ArgumentException problem) { throw new InvalidDataException("Invalid mission JSON.", problem); }
            if (saved == null) throw new InvalidDataException("Empty mission save.");
            if (tuning.sandbox ? saved.schemaVersion != MissionSnapshot.SandboxVersion && saved.schemaVersion != MissionSnapshot.PreviousSandboxVersion :
                saved.schemaVersion != MissionSnapshot.Version && saved.schemaVersion != MissionSnapshot.PreviousVersion)
                throw new NotSupportedException("Save does not belong to the configured mission format: " + saved.schemaVersion);
            if (saved.schemaVersion == MissionSnapshot.PreviousVersion) saved.expedition = null;
            if (!tuning.sandbox) saved.sandbox = null;
            var restored = new MissionSession(tuning, titan, player, saved);
            validatePayload?.Invoke(restored);
            return restored;
        }

        internal void Save(MissionSession session)
        {
            string temporary = primary + ".tmp";
            string text = JsonUtility.ToJson(session.Capture(), true);
            using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(file))
            {
                writer.Write(text);
                writer.Flush();
                file.Flush(true);
            }
            if (File.ReadAllText(temporary) != text) throw new IOException("Mission save verification failed.");
            Read(temporary, session.Tuning, default, default);
            if (File.Exists(primary))
                File.Replace(temporary, primary, recovered ? primary + ".corrupt-" + Guid.NewGuid().ToString("N") : primary + ".bak");
            else
                File.Move(temporary, primary);
            recovered = false;
        }

        public void Dispose() => lease.Dispose();
    }
}
