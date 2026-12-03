using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Audio/Cue Table")]
    public sealed class FoundationAudioCueTable : ScriptableObject
    {
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private FoundationAudioCueEntry[] cues;
        private Dictionary<string, FoundationAudioCueEntry> index;
        private Dictionary<string, AudioMixerGroup> groups;

        public bool SetBusVolume(string bus, float linear)
        {
            string parameter = bus switch
            {
                "SFX" => "SfxVolume",
                "UI" => "UiVolume",
                "Master" or "Ambience" or "Music" or "Voice" => bus + "Volume",
                _ => null
            };
            return mixer && parameter != null && float.IsFinite(linear) &&
                mixer.SetFloat(parameter, 20 * Mathf.Log10(Mathf.Max(.0001f, Mathf.Clamp01(linear))));
        }

        internal bool TryCue(string id, out FoundationAudioCueEntry cue)
        {
            cue = null;
            if (string.IsNullOrEmpty(id)) return false;
            if (index == null)
            {
                index = new Dictionary<string, FoundationAudioCueEntry>(StringComparer.Ordinal);
                if (cues != null)
                    foreach (var entry in cues)
                        if (entry != null && !string.IsNullOrWhiteSpace(entry.Id) && !index.TryAdd(entry.Id, entry))
                            Debug.LogError($"Duplicate audio cue '{entry.Id}'.", this);
            }
            return index.TryGetValue(id, out cue);
        }

        internal void PreloadShortCues()
        {
            if (cues == null) return;
            foreach (var cue in cues)
            {
                if (cue == null || cue.Bus is not ("SFX" or "UI")) continue;
                cue.Preload();
                Group(cue.Bus);
            }
        }

        internal void CollectSpatialCues(List<(string Id, float Range)> destination)
        {
            if (cues == null) return;
            foreach (var cue in cues)
                if (cue != null && cue.Bus is "SFX" or "Voice" && cue.MaxDistance > 0)
                    destination.Add((cue.Id, cue.MaxDistance));
        }

        internal AudioMixerGroup Group(string bus)
        {
            groups ??= new Dictionary<string, AudioMixerGroup>(StringComparer.Ordinal);
            if (groups.TryGetValue(bus, out var cached)) return cached;
            string path = bus == "Master" ? "Master" : "Master/" + bus;
            var matches = mixer ? mixer.FindMatchingGroups(path) : Array.Empty<AudioMixerGroup>();
            foreach (var group in matches)
                if (group.name == bus) return groups[bus] = group;
            Debug.LogError($"Audio mixer is missing bus '{bus}'.", this);
            return groups[bus] = null;
        }

        private void OnValidate()
        {
            index = null;
            groups = null;
        }
    }
}
