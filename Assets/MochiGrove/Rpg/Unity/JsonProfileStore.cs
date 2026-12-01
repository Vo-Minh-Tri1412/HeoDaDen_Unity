using System;
using System.IO;
using System.Text;
using MochiGrove.Rpg.Runtime;
using UnityEngine;

namespace MochiGrove.Rpg.Unity
{
    public sealed class JsonProfileStore : IPlayerProfileStore
    {
        private readonly string path;
        private readonly FileStream lease;
        private bool loaded, recovered, disposed;
        public bool RecoveredBackup => recovered;

        public JsonProfileStore(string directory)
        {
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "profile.json");
            lease = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        public ProfileSnapshot Load()
        {
            if (disposed || loaded) throw new InvalidOperationException("Store must load once per session.");
            ProfileSnapshot snapshot = null;
            if (Exists(path))
            {
                try { snapshot = Read(path); }
                catch (InvalidDataException) when (Exists(path + ".bak"))
                {
                    snapshot = Read(path + ".bak");
                    recovered = true;
                }
            }
            else if (Exists(path + ".bak"))
            {
                snapshot = Read(path + ".bak");
                recovered = true;
            }
            else if (Exists(path + ".tmp")) throw new InvalidDataException("An interrupted first save needs recovery.");
            loaded = true;
            return snapshot;
        }

        public void Save(ProfileSnapshot snapshot)
        {
            if (disposed || !loaded) throw new InvalidOperationException("Load before saving.");
            string temporary = path + ".tmp";
            string json = JsonUtility.ToJson(snapshot, true);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.ReadAllText(temporary) != json || JsonUtility.ToJson(Read(temporary), true) != json)
                throw new InvalidDataException("Save verification failed.");

            if (Exists(path))
            {
                if (recovered)
                {
                    string archive = path + ".corrupt-" + Guid.NewGuid().ToString("N");
                    File.Replace(temporary, path, archive);
                }
                else File.Replace(temporary, path, path + ".bak");
            }
            else File.Move(temporary, path);
            recovered = false;
        }

        private static bool Exists(string file)
        {
            // File.Exists can incorrectly look like a new profile when a file is inaccessible.
            try { File.GetAttributes(file); return true; }
            catch (FileNotFoundException) { return false; }
        }

        private static ProfileSnapshot Read(string file)
        {
            ProfileSnapshot value;
            try { value = JsonUtility.FromJson<ProfileSnapshot>(File.ReadAllText(file)); }
            catch (ArgumentException error) { throw new InvalidDataException("Malformed profile JSON.", error); }
            if (value != null && value.schemaVersion != 0 && !value.IsSupported)
                throw new NotSupportedException("Unsupported profile schema version: " + value.schemaVersion);
            if (value == null || !value.IsSupported || value.slots == null || value.collectedSources == null ||
                (value.schemaVersion == ProfileSnapshot.CurrentVersion && value.quests == null))
                throw new InvalidDataException("Incomplete profile data.");
            return value;
        }

        public void Dispose() { if (!disposed) { disposed = true; lease.Dispose(); } }
    }
}
