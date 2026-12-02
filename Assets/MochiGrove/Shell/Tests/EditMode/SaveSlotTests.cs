using System;
using System.IO;
using MochiGrove.Shell.Runtime;
using NUnit.Framework;

namespace MochiGrove.Shell.Tests.EditMode
{
    public sealed class SaveSlotTests
    {
        private string root;
        private SaveSlotService slots;

        [SetUp]
        public void Prepare()
        {
            root = Path.Combine(Path.GetTempPath(), "MochiGroveSlots-" + Guid.NewGuid().ToString("N"));
            slots = new SaveSlotService(root);
        }

        [TearDown]
        public void Cleanup()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        [Test]
        public void ContinueAfterRestartUsesNewestCheckpointEvenIfMetadataIsMissing()
        {
            WriteCheckpoint(1, new DateTime(2026, 2, 3, 10, 30, 0, DateTimeKind.Utc));
            slots.Record(1, "Campaign", 13.5f, 3);
            WriteCheckpoint(3, new DateTime(2026, 2, 3, 10, 35, 0, DateTimeKind.Utc));

            var restarted = new SaveSlotService(root);
            Assert.That(restarted.MostRecent(), Is.EqualTo(3));
            Assert.That(restarted.Read(1).deaths, Is.EqualTo(3));
            Assert.That(restarted.Read(2), Is.Null);
        }

        [Test]
        public void ArchiveRemovesSlotFromContinueAndRetainsOriginalCheckpoint()
        {
            WriteCheckpoint(2, new DateTime(2026, 2, 3, 10, 30, 0, DateTimeKind.Utc));
            slots.Archive(2);

            Assert.That(slots.HasData(2), Is.False);
            Assert.That(slots.MostRecent(), Is.Zero);
            var archived = Directory.GetFiles(Path.Combine(root, "ArchivedSlots"), "mission.json", SearchOption.AllDirectories);
            Assert.That(archived, Has.Length.EqualTo(1));
            Assert.That(File.ReadAllText(archived[0]), Is.EqualTo("test checkpoint"));
        }

        private void WriteCheckpoint(int slot, DateTime modified)
        {
            string directory = slots.DirectoryFor(slot);
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "mission.json");
            File.WriteAllText(path, "test checkpoint");
            File.SetLastWriteTimeUtc(path, modified);
        }
    }
}
