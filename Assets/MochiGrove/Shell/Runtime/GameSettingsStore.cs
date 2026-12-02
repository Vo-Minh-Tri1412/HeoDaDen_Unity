using System;
using System.IO;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MochiGrove.Shell.Runtime
{
    public sealed class GameSettingsStore : IDisposable
    {
        public static GameSettingsData Current { get; private set; } = new();
        public static event Action<GameSettingsData> Changed;
        private readonly string path;
        private RenderPipelineAsset originalPipeline;
        private UniversalRenderPipelineAsset ownedPipeline;

        public GameSettingsStore(string root) => path = Path.Combine(root, "settings.json");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Current = new GameSettingsData();
            Changed = null;
        }

        public GameSettingsData Load()
        {
            if (!File.Exists(path)) return new GameSettingsData();
            try { return JsonUtility.FromJson<GameSettingsData>(File.ReadAllText(path)) ?? new GameSettingsData(); }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning("[Shell] Settings could not be read: " + problem.Message);
                return new GameSettingsData();
            }
        }

        public void Save(GameSettingsData data) => WriteJson(path, data);

        internal static void WriteJson(string file, object data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temporary = file + ".tmp";
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream))
            {
                writer.Write(JsonUtility.ToJson(data, true));
                writer.Flush();
                stream.Flush(true);
            }
            if (File.Exists(file)) File.Replace(temporary, file, null);
            else File.Move(temporary, file);
        }

        public static void ApplyDisplay(GameSettingsData data)
        {
            var mode = data.displayMode switch
            {
                1 => FullScreenMode.ExclusiveFullScreen,
                2 => FullScreenMode.Windowed,
                _ => FullScreenMode.FullScreenWindow
            };
            var desktop = Screen.currentResolution;
            Screen.SetResolution(data.width > 0 ? data.width : desktop.width,
                data.height > 0 ? data.height : desktop.height, mode);
        }

        public void Apply(GameSettingsData data, AudioMixer mixer)
        {
            Current = JsonUtility.FromJson<GameSettingsData>(JsonUtility.ToJson(data));
            QualitySettings.vSyncCount = data.vsync ? 1 : 0;
            Application.targetFrameRate = data.frameLimit;
            QualitySettings.lodBias = data.quality switch { 0 => .7f, 1 => 1f, _ => 1.35f };
            QualitySettings.shadowDistance = Mathf.Clamp(data.shadowDistance, 30, 140);
            if (!ownedPipeline && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset current)
            {
                originalPipeline = QualitySettings.renderPipeline;
                ownedPipeline = UnityEngine.Object.Instantiate(current);
                QualitySettings.renderPipeline = ownedPipeline;
            }
            if (ownedPipeline) ownedPipeline.shadowDistance = QualitySettings.shadowDistance;
            ApplyVolumes(mixer, data);
            Changed?.Invoke(Current);
        }

        public static void ApplyVolumes(AudioMixer mixer, GameSettingsData data)
        {
            if (!mixer) return;
            mixer.SetFloat("MasterVolume", Decibels(data.master));
            mixer.SetFloat("MusicVolume", Decibels(data.music));
            mixer.SetFloat("SfxVolume", Decibels(data.sfx));
            mixer.SetFloat("AmbienceVolume", Decibels(data.ambience));
            mixer.SetFloat("UiVolume", Decibels(data.ui));
        }

        private static float Decibels(float linear) => Mathf.Log10(Mathf.Max(.0001f, Mathf.Clamp01(linear))) * 20;

        public void Dispose()
        {
            if (!ownedPipeline) return;
            if (QualitySettings.renderPipeline == ownedPipeline) QualitySettings.renderPipeline = originalPipeline;
            UnityEngine.Object.Destroy(ownedPipeline);
        }
    }
}
