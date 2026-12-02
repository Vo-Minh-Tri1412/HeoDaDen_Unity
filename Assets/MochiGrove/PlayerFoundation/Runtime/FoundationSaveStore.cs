using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    // One writer, detached snapshots. Main-thread owner polls completions.
    public sealed class FoundationSaveStore : IDisposable
    {
        private readonly string path;
        private readonly FileStream lease;
        private Task pending;
        private FoundationSnapshot writing, next;
        private bool recovered, loaded;
        public Exception Error { get; private set; }
        public bool Dirty => pending != null || next != null;

        public FoundationSaveStore(string directory)
        {
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "profile.json");
            lease = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        public FoundationSnapshot Load()
        {
            if (loaded) throw new InvalidOperationException("Save store reads once per session.");
            FoundationSnapshot result = null;
            if (Exists(path))
            {
                try { result = Read(path); }
                catch (InvalidDataException) when (Exists(path + ".bak"))
                {
                    result = Read(path + ".bak");
                    recovered = true;
                }
            }
            else if (Exists(path + ".bak"))
            {
                result = Read(path + ".bak");
                recovered = true;
            }
            else if (Exists(path + ".tmp"))
                throw new InvalidDataException("An interrupted first save needs recovery.");
            loaded = true;
            return result;
        }

        public void Queue(FoundationSnapshot snapshot, bool retry = false)
        {
            if (!loaded || !ShapeValid(snapshot)) throw new InvalidDataException("Invalid Foundation snapshot.");
            if (retry) Error = null;
            next = snapshot;
            BeginWrite();
        }

        public void Poll()
        {
            if (pending == null || !pending.IsCompleted) return;
            try { pending.GetAwaiter().GetResult(); }
            catch (Exception exception) { Error = exception; next ??= writing; }
            pending = null;
            writing = null;
            BeginWrite();
        }

        public void Drain()
        {
            while (pending != null)
            {
                try { pending.GetAwaiter().GetResult(); } catch (Exception) { /* Poll retains the failed snapshot. */ }
                Poll();
            }
        }

        private void BeginWrite()
        {
            if (pending != null || next == null || Error != null) return;
            FoundationSnapshot snapshot = next;
            next = null;
            writing = snapshot;
            pending = Task.Run(() => Write(snapshot));
        }

        private void Write(FoundationSnapshot snapshot)
        {
            var json = JsonUtility.ToJson(snapshot, true);
            var bytes = Encoding.UTF8.GetBytes(json);
            string temporary = path + ".tmp";
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.ReadAllText(temporary) != json)
                throw new InvalidDataException("Foundation save verification failed.");
            Read(temporary);
            if (Exists(path)) File.Replace(temporary, path, recovered ? path + ".corrupt-" + Guid.NewGuid().ToString("N") : path + ".bak");
            else File.Move(temporary, path);
            recovered = false;
        }

        internal static bool ShapeValid(FoundationSnapshot value) => value != null && value.schemaVersion == FoundationSnapshot.Version &&
            value.containers != null && value.equipment != null && value.hotbar != null && value.unlocked != null &&
            value.cooldowns != null && float.IsFinite(value.health) && value.health >= 0 && float.IsFinite(value.mana) && value.mana >= 0 &&
            Meter(value.hunger) && Meter(value.thirst) && Meter(value.warmth) && Meter(value.rest) &&
            double.IsFinite(value.seconds) && value.seconds >= 0 && (!value.hasWaypoint ||
                (float.IsFinite(value.waypointUv.x) && float.IsFinite(value.waypointUv.y) && value.waypointUv.x >= 0 &&
                value.waypointUv.x <= 1 && value.waypointUv.y >= 0 && value.waypointUv.y <= 1));

        private static bool Meter(float value) => float.IsFinite(value) && value >= 0 && value <= 100;

        private static bool Exists(string file)
        {
            try { File.GetAttributes(file); return true; }
            catch (FileNotFoundException) { return false; }
        }

        private static FoundationSnapshot Read(string file)
        {
            FoundationSnapshot value;
            try { value = JsonUtility.FromJson<FoundationSnapshot>(File.ReadAllText(file)); }
            catch (ArgumentException exception) { throw new InvalidDataException("Malformed Foundation JSON.", exception); }
            if (value != null && value.schemaVersion != 0 && value.schemaVersion != FoundationSnapshot.Version)
                throw new NotSupportedException("Unsupported Foundation save version: " + value.schemaVersion);
            if (!ShapeValid(value)) throw new InvalidDataException("Incomplete or invalid Foundation save.");
            return value;
        }

        public void Dispose() { Drain(); lease.Dispose(); }
    }
}
