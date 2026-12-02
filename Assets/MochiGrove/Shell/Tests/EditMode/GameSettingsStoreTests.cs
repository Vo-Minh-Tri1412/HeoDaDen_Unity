using System;
using System.IO;
using MochiGrove.Shell.Runtime;
using NUnit.Framework;

namespace MochiGrove.Shell.Tests.EditMode
{
    public sealed class GameSettingsStoreTests
    {
        [Test]
        public void SecondApplyReplacesSettingsAndRestoresControlsAccessibilityAndAudio()
        {
            string root = Path.Combine(Path.GetTempPath(), "MochiGroveSettings-" + Guid.NewGuid().ToString("N"));
            try
            {
                using var store = new GameSettingsStore(root);
                store.Save(new GameSettingsData());
                store.Save(new GameSettingsData { textScale = 1.3f, subtitles = false, music = .4f,
                    gamepadSensitivity = 1.5f, missionOverrides = "{\"bindings\":[]}" });

                using var restarted = new GameSettingsStore(root);
                var restored = restarted.Load();
                Assert.That(restored.textScale, Is.EqualTo(1.3f));
                Assert.That(restored.subtitles, Is.False);
                Assert.That(restored.music, Is.EqualTo(.4f));
                Assert.That(restored.gamepadSensitivity, Is.EqualTo(1.5f));
                Assert.That(restored.missionOverrides, Is.EqualTo("{\"bindings\":[]}"));
                Assert.That(File.Exists(Path.Combine(root, "settings.json.tmp")), Is.False);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
