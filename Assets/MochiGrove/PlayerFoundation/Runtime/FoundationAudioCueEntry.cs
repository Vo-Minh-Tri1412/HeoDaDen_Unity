using System;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [Serializable]
    internal sealed class FoundationAudioCueEntry
    {
        [SerializeField] private string id;
        [SerializeField] private string bus = "SFX";
        [SerializeField] private AudioClip[] clips;
        [SerializeField, Range(0, 1)] private float gain = 1;
        [SerializeField, Range(1, 8)] private int maxPolyphony = 1;
        [SerializeField, Min(0)] private float cooldownSeconds;
        [SerializeField, Range(0, .2f)] private float pitchVariation;
        [SerializeField, Range(0, .2f)] private float volumeVariation;
        [SerializeField, Min(0)] private float maxDistance = 22;

        internal string Id => id;
        internal string Bus => bus;
        internal float Gain => gain;
        internal int MaxPolyphony => maxPolyphony;
        internal float CooldownSeconds => cooldownSeconds;
        internal float MaxDistance => maxDistance;
        internal float Pitch => 1 + UnityEngine.Random.Range(-pitchVariation, pitchVariation);
        internal float Volume => 1 + UnityEngine.Random.Range(-volumeVariation, volumeVariation);
        internal void Preload()
        {
            if (clips == null) return;
            foreach (var clip in clips)
                if (clip && clip.loadType != AudioClipLoadType.Streaming && clip.loadState == AudioDataLoadState.Unloaded)
                    clip.LoadAudioData();
        }

        internal AudioClip Select() => clips != null && clips.Length > 0 ? clips[UnityEngine.Random.Range(0, clips.Length)] : null;
    }
}
