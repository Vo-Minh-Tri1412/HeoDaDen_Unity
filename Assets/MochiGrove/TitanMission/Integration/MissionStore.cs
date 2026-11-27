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
        private readonly bool forestPilot;
        private bool recovered;

        internal ForestPilotFall[] ForestFalls { get; private set; } = Array.Empty<ForestPilotFall>();

        internal MissionStore(string directory, bool forestPilot = false)
        {
            Directory.CreateDirectory(directory);
            primary = Path.Combine(directory, "mission.json");
            lease = new FileStream(primary + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            this.forestPilot = forestPilot;
        }

        internal MissionSession Load(MissionTuning tuning, Vector3 titan, Vector3 player, Action<MissionSession> validatePayload = null)
        {
            try
            {
                if (File.Exists(primary)) return LoadCheckpoint(primary);
            }
            catch (InvalidDataException) when (File.Exists(primary + ".bak"))
            {
                recovered = true;
                return LoadCheckpoint(primary + ".bak");
            }
            if (File.Exists(primary + ".bak"))
            {
                recovered = true;
                return LoadCheckpoint(primary + ".bak");
            }
            if (File.Exists(primary + ".tmp")) throw new InvalidDataException("Interrupted first save requires recovery.");
            var fresh = new MissionSession(tuning, titan, player);
            validatePayload?.Invoke(fresh);
            return fresh;

            MissionSession LoadCheckpoint(string path)
            {
                var session = Read(path, tuning, titan, player, out var falls, validatePayload);
                ForestFalls = falls;
                return session;
            }
        }

        private MissionSession Read(string path, MissionTuning tuning, Vector3 titan, Vector3 player,
            out ForestPilotFall[] falls, Action<MissionSession> validatePayload = null)
        {
            string text = File.ReadAllText(path);
            falls = Array.Empty<ForestPilotFall>();
            MissionSnapshot saved;
            if (forestPilot)
            {
                var checkpoint = Parse<ForestPilotSave>(text);
                if (checkpoint == null) throw new InvalidDataException("Empty forest checkpoint.");
                if (checkpoint.version > ForestPilotSave.CheckpointVersion)
                    throw new NotSupportedException("Unknown forest checkpoint version: " + checkpoint.version);
                if (checkpoint.version == 0)
                {
                    saved = new MissionSnapshot { schemaVersion = 0 };
                    try { JsonUtility.FromJsonOverwrite(text, saved); }
                    catch (ArgumentException problem) { throw new InvalidDataException("Invalid legacy mission JSON.", problem); }
                    if (saved.schemaVersion == 0) throw new InvalidDataException("Missing legacy mission schema version.");
                    falls = ReadLegacyForest();
                }
                else
                {
                    if (checkpoint.version != ForestPilotSave.CheckpointVersion || checkpoint.mission == null)
                        throw new InvalidDataException("Invalid forest checkpoint.");
                    saved = checkpoint.mission;
                    if (tuning.sandbox && saved.schemaVersion < MissionSnapshot.PreviousSandboxVersion)
                        throw new InvalidDataException("Missing sandbox mission payload in forest checkpoint.");
                    falls = ValidateFalls(checkpoint.fallen);
                }
            }
            else saved = Parse<MissionSnapshot>(text);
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

        private ForestPilotFall[] ReadLegacyForest()
        {
            string path = Path.Combine(Path.GetDirectoryName(primary), "forest.json");
            string backup = path + ".bak";
            try
            {
                if (File.Exists(path)) return ReadLegacyFalls(path);
            }
            catch (InvalidDataException) when (File.Exists(backup))
            {
                return ReadLegacyFalls(backup);
            }
            if (File.Exists(backup)) return ReadLegacyFalls(backup);
            return Array.Empty<ForestPilotFall>();
        }

        private static ForestPilotFall[] ReadLegacyFalls(string path)
        {
            var legacy = Parse<ForestPilotSave>(File.ReadAllText(path));
            if (legacy == null || legacy.version != 1)
                throw new InvalidDataException("Unreadable legacy forest save.");
            return ValidateFalls(legacy.fallen);
        }

        private static ForestPilotFall[] ValidateFalls(ForestPilotFall[] falls)
        {
            if (falls == null || falls.Length > 1) throw new InvalidDataException("Invalid forest tree count.");
            foreach (var fall in falls)
                if (fall == null || fall.id != ForestPilotTree.PilotStableId || !float.IsFinite(fall.yaw) ||
                    !float.IsFinite(fall.tilt) || fall.tilt < 68 || fall.tilt > 110)
                    throw new InvalidDataException("Invalid fallen tree in forest save.");
            return falls;
        }

        private static T Parse<T>(string text)
        {
            try { return JsonUtility.FromJson<T>(text); }
            catch (ArgumentException problem) { throw new InvalidDataException("Invalid mission JSON.", problem); }
        }

        internal void Save(MissionSession session, ForestPilotFall[] falls = null)
        {
            if (forestPilot != (falls != null)) throw new InvalidOperationException("Forest state must match the mission slot.");
            string temporary = primary + ".tmp";
            var snapshot = session.Capture();
            string text = forestPilot
                ? JsonUtility.ToJson(new ForestPilotSave { version = ForestPilotSave.CheckpointVersion, mission = snapshot, fallen = falls }, true)
                : JsonUtility.ToJson(snapshot, true);
            using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(file))
            {
                writer.Write(text);
                writer.Flush();
                file.Flush(true);
            }
            if (File.ReadAllText(temporary) != text) throw new IOException("Mission save verification failed.");
            Read(temporary, session.Tuning, default, default, out _);
            if (File.Exists(primary))
                File.Replace(temporary, primary, recovered ? primary + ".corrupt-" + Guid.NewGuid().ToString("N") : primary + ".bak");
            else
                File.Move(temporary, primary);
            recovered = false;
        }

        public void Dispose() => lease.Dispose();
    }
}
