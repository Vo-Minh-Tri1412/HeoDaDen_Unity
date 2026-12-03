using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Agents.Runtime;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.TitanMission.Runtime.Attempts;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class MissionStore : IDisposable
    {
        private readonly string primary;
        private readonly FileStream lease;
        private readonly bool includesWorldObjects;
        private bool recovered;
        private string migrationSource;
        private int migrationVersion;

        internal WorldObjectChange[] WorldObjects { get; private set; } = Array.Empty<WorldObjectChange>();

        internal MissionStore(string directory, bool includesWorldObjects = false)
        {
            this.includesWorldObjects = includesWorldObjects;
            Directory.CreateDirectory(directory);
            primary = Path.Combine(directory, "mission.json");
            lease = new FileStream(primary + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        internal MissionSession Load(MissionTuning tuning, Vector3 titan, Vector3 player,
            Action<MissionSession, WorldObjectChange[]> validatePayload = null, bool requireCheckpoint = false)
        {
            try
            {
                if (File.Exists(primary)) return LoadFile(primary, tuning, titan, player, validatePayload);
            }
            catch (InvalidDataException) when (File.Exists(primary + ".bak"))
            {
                var candidate = LoadFile(primary + ".bak", tuning, titan, player, validatePayload);
                recovered = true;
                return candidate;
            }
            if (File.Exists(primary + ".bak"))
            {
                var candidate = LoadFile(primary + ".bak", tuning, titan, player, validatePayload);
                recovered = true;
                return candidate;
            }
            if (File.Exists(primary + ".tmp")) throw new InvalidDataException("Interrupted first save requires recovery.");
            if (requireCheckpoint) throw new FileNotFoundException("The selected checkpoint is missing.", primary);
            var fresh = new MissionSession(tuning, titan, player);
            validatePayload?.Invoke(fresh, Array.Empty<WorldObjectChange>());
            return fresh;
        }

        private MissionSession LoadFile(string path, MissionTuning tuning, Vector3 titan, Vector3 player,
            Action<MissionSession, WorldObjectChange[]> validatePayload)
        {
            var session = Read(path, tuning, titan, player, out int version, out var changes);
            validatePayload?.Invoke(session, changes);
            WorldObjects = changes;
            migrationSource = tuning.sandbox && version < MissionSnapshot.SandboxVersion ? path : null;
            migrationVersion = version;
            if (migrationSource != null && tuning.flow && IsOlderSandbox(version))
                Debug.LogWarning($"[Titan save] Sandbox v{version} predates the authored mission flow. Starting a fresh mission.");
            return session;
        }

        private MissionSession Read(string path, MissionTuning tuning, Vector3 titan, Vector3 player, out int version,
            out WorldObjectChange[] changes)
        {
            MissionSnapshot saved;
            changes = Array.Empty<WorldObjectChange>();
            try
            {
                string text = File.ReadAllText(path);
                if (includesWorldObjects)
                {
                    var checkpoint = JsonUtility.FromJson<MissionCheckpoint>(text);
                    if (checkpoint != null && checkpoint.version > MissionCheckpoint.CurrentVersion)
                        throw new NotSupportedException("Unsupported world checkpoint version.");
                    if (checkpoint == null || checkpoint.version != MissionCheckpoint.CurrentVersion ||
                        checkpoint.worldObjects == null || checkpoint.mission == null)
                        throw new InvalidDataException("Invalid v004 world checkpoint.");
                    if (tuning.sandbox && tuning.flow && IsOlderSandbox(checkpoint.mission.schemaVersion))
                    {
                        version = checkpoint.mission.schemaVersion;
                        return new MissionSession(tuning, titan, player);
                    }
                    if (checkpoint.mission.schemaVersion > MissionSnapshot.SandboxVersion)
                        throw new NotSupportedException("Unsupported v004 world checkpoint mission version.");
                    if (checkpoint.mission.schemaVersion < MissionSnapshot.ThermalSandboxVersion)
                        throw new InvalidDataException("Invalid mission version in a v004 world checkpoint.");
                    var ids = new HashSet<Guid>();
                    foreach (var change in checkpoint.worldObjects)
                        if (change == null || !change.IsValid() || !ids.Add(Guid.ParseExact(change.id, "N")))
                            throw new InvalidDataException("Invalid or duplicate world object change.");
                    changes = checkpoint.worldObjects;
                    saved = checkpoint.mission;
                }
                else saved = JsonUtility.FromJson<MissionSnapshot>(text);
            }
            catch (ArgumentException problem) { throw new InvalidDataException("Invalid mission JSON.", problem); }
            if (saved == null) throw new InvalidDataException("Empty mission save.");
            version = saved.schemaVersion;
            if (tuning.sandbox && tuning.flow && IsOlderSandbox(version))
                return new MissionSession(tuning, titan, player);
            if (tuning.sandbox && version < MissionSnapshot.LegacyEggVersion)
                throw new InvalidDataException("Invalid sandbox mission version.");
            if (tuning.sandbox ? version > MissionSnapshot.SandboxVersion :
                saved.schemaVersion != MissionSnapshot.Version && saved.schemaVersion != MissionSnapshot.PreviousVersion)
                throw new NotSupportedException("Save does not belong to the configured mission format: " + saved.schemaVersion);
            if (version >= MissionSnapshot.ThermalSandboxVersion && tuning.sandbox && (saved.sandbox?.portions == null ||
                saved.sandbox.portions.Exists(portion => portion == null || !portion.hasThermalSample)))
                throw new InvalidDataException("A v5 or later save must include the thermal sample for every placed portion.");
            if (saved.schemaVersion == MissionSnapshot.PreviousVersion) saved.expedition = null;
            if (!tuning.sandbox) saved.sandbox = null;
            if (tuning.sandbox)
                AgentMissionCheckpoint.Read(saved.agentData, (long)Math.Round(saved.clock * SimulationClock.TicksPerSecond));
            return new MissionSession(tuning, titan, player, saved);
        }

        private static bool IsOlderSandbox(int version) =>
            version >= MissionSnapshot.LegacyEggVersion && version < MissionSnapshot.FlowSandboxVersion;

        internal void Save(MissionSession session, WorldObjectChange[] changes = null,
            Action<MissionSession, WorldObjectChange[]> validatePayload = null, AttemptTerminal? terminal = null)
        {
            string temporary = primary + ".tmp";
            var mission = session.Capture();
            mission.clues.Clear(); // Current checkpoints carry the trace owner's data.
            var checkpoint = includesWorldObjects
                ? new MissionCheckpoint
                {
                    version = MissionCheckpoint.CurrentVersion,
                    mission = mission,
                    worldObjects = changes ?? throw new ArgumentNullException(nameof(changes))
                } : null;
            string text = checkpoint != null ? JsonUtility.ToJson(checkpoint, true) : JsonUtility.ToJson(mission, true);
            using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(file))
            {
                writer.Write(text);
                writer.Flush();
                file.Flush(true);
            }
            if (File.ReadAllText(temporary) != text) throw new IOException("Mission save verification failed.");
            var written = Read(temporary, session.Tuning, default, default, out _, out var writtenChanges);
            validatePayload?.Invoke(written, writtenChanges);
            if (migrationSource != null)
            {
                // Keep the validated input even when it came from .bak. Ordinary autosaves rotate .bak.
                string boundary = migrationVersion switch
                {
                    MissionSnapshot.AgentSandboxVersion => "v8",
                    MissionSnapshot.FlowSandboxVersion => "v7",
                    _ => session.Tuning.flow ? "v6" : "v5"
                };
                string backup = primary + ".pre-" + boundary + "-" + Guid.NewGuid().ToString("N");
                using (var input = File.OpenRead(migrationSource))
                using (var output = new FileStream(backup + ".partial", FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    input.CopyTo(output);
                    output.Flush(true);
                }
                File.Move(backup + ".partial", backup);
                migrationSource = null;
            }
            // Replace archives the original file bytes and keeps the known-good .bak after recovery.
            if (File.Exists(primary))
                File.Replace(temporary, primary, recovered ? primary + ".corrupt-" + Guid.NewGuid().ToString("N") : primary + ".bak");
            else
                File.Move(temporary, primary);
            recovered = false;
            if (terminal.HasValue)
                CommitTerminal(terminal.Value.AttemptId, terminal.Value.Generation, checkpoint);
        }

        internal void CommitTerminal(string attemptId, long generation, MissionCheckpoint checkpoint)
        {
            if (!includesWorldObjects || checkpoint?.mission?.sandbox?.eggOwner != SandboxEggOwner.Lost ||
                !Guid.TryParseExact(attemptId, "N", out _) || generation < 0 || !lease.CanRead)
                throw new InvalidOperationException("Invalid terminal checkpoint.");
            long tick = (long)Math.Round(checkpoint.mission.clock * SimulationClock.TicksPerSecond);
            var payload = AgentMissionCheckpoint.Read(checkpoint.mission.agentData, tick);
            if (payload?.attemptId != attemptId || payload.egg == null || payload.egg.loss == EggLoss.None)
                throw new InvalidDataException("Terminal checkpoint identity or egg loss does not match.");
            string archive = primary + ".terminal-" + attemptId + "-" +
                generation.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (File.Exists(archive)) return;
            byte[] bytes = File.ReadAllBytes(primary);
            using (var reader = new StreamReader(new MemoryStream(bytes)))
                if (reader.ReadToEnd() != JsonUtility.ToJson(checkpoint, true))
                    throw new IOException("The terminal checkpoint is not the committed primary.");
            string pending = archive + ".partial";
            using (var file = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }
            File.Move(pending, archive);
        }

        public void Dispose() => lease.Dispose();
    }
}
