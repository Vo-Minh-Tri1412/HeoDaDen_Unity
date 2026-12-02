using System;
using System.IO;
using UnityEngine;

namespace MochiGrove.Shell.Runtime
{
    public sealed class SaveSlotService
    {
        public const int Count = 3;
        private readonly string root;

        public SaveSlotService(string root) => this.root = root;

        public string DirectoryFor(int slot)
        {
            if (slot < 1 || slot > Count) throw new ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(root, "Slot" + slot);
        }

        public bool HasData(int slot) => File.Exists(Path.Combine(DirectoryFor(slot), "mission.json")) ||
            File.Exists(Path.Combine(DirectoryFor(slot), "mission.json.bak")) ||
            File.Exists(Path.Combine(DirectoryFor(slot), "mission.json.tmp"));

        public SaveSlotSummary Read(int slot)
        {
            string directory = DirectoryFor(slot);
            string primary = Path.Combine(directory, "mission.json");
            string checkpoint = File.Exists(primary) ? primary : primary + ".bak";
            if (!File.Exists(checkpoint)) return null;
            long ticks = File.GetLastWriteTimeUtc(checkpoint).Ticks;
            var summary = new SaveSlotSummary { savedUtcTicks = ticks };
            try
            {
                string path = Path.Combine(directory, "slot-meta.json");
                if (File.Exists(path))
                {
                    var candidate = JsonUtility.FromJson<SaveSlotSummary>(File.ReadAllText(path));
                    if (candidate != null && candidate.savedUtcTicks >= ticks &&
                        candidate.savedUtcTicks <= DateTime.MaxValue.Ticks &&
                        float.IsFinite(candidate.worldHour) && candidate.worldHour >= 0 &&
                        candidate.worldHour < 24 && candidate.deaths >= 0) return candidate;
                }
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning("[Shell] Could not read slot metadata: " + problem.Message);
            }
            return summary;
        }

        public int MostRecent()
        {
            long newest = 0;
            int selected = 0;
            for (int slot = 1; slot <= Count; slot++)
            {
                var summary = Read(slot);
                if (summary == null || summary.savedUtcTicks <= newest) continue;
                newest = summary.savedUtcTicks;
                selected = slot;
            }
            return selected;
        }

        public void Record(int slot, string stage, float worldHour, int deaths)
        {
            string directory = DirectoryFor(slot);
            var summary = new SaveSlotSummary
            {
                stage = stage,
                worldHour = Mathf.Repeat(worldHour, 24),
                deaths = deaths,
                savedUtcTicks = File.GetLastWriteTimeUtc(Path.Combine(directory, "mission.json")).Ticks
            };
            GameSettingsStore.WriteJson(Path.Combine(directory, "slot-meta.json"), summary);
        }

        public void Archive(int slot)
        {
            string directory = DirectoryFor(slot);
            if (!Directory.Exists(directory)) return;
            string archive = Path.Combine(root, "ArchivedSlots");
            Directory.CreateDirectory(archive);
            string target = Path.Combine(archive, "Slot" + slot + "-" + Guid.NewGuid().ToString("N"));
            // Opening the mission lock proves there is no active host. Dispose before the rename on Windows.
            using (new FileStream(Path.Combine(directory, "mission.json.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None)) { }
            Directory.Move(directory, target);
        }
    }
}
