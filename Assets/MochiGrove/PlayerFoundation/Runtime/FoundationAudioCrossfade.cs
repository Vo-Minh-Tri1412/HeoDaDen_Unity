using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    internal sealed class FoundationAudioCrossfade
    {
        private readonly AudioSource[] sources;
        private string requested;
        private int incoming;
        private float start, duration, targetVolume, outgoingVolume, incomingVolume;

        internal FoundationAudioCrossfade(AudioSource first, AudioSource second) => sources = new[] { first, second };

        internal void Select(string id, float seconds, FoundationAudioCueTable table)
        {
            if (id == requested) return;
            requested = id;
            bool hasCue = table.TryCue(id, out var row);
            var clip = hasCue ? row.Select() : null;
            // Snow and plains currently share an exploration recording. Keep its playback position.
            if (clip && sources[incoming].isPlaying && sources[incoming].clip == clip) return;
            int other = 1 - incoming;
            // Keep the louder voice when a zone boundary is crossed during an existing fade.
            if (!sources[incoming].isPlaying || sources[other].isPlaying && sources[other].volume > sources[incoming].volume)
                incoming = other;
            incoming = 1 - incoming;
            var next = sources[incoming];
            next.Stop();
            next.volume = incomingVolume = 0;
            outgoingVolume = sources[1 - incoming].volume;
            targetVolume = 0;
            duration = Mathf.Max(.01f, seconds);
            start = Time.unscaledTime;
            if (!clip) return;
            next.clip = clip;
            next.outputAudioMixerGroup = table.Group(row.Bus);
            if (!next.outputAudioMixerGroup) return;
            targetVolume = row.Gain;
            next.loop = true;
            next.Play();
        }

        internal void Step()
        {
            if (duration <= 0) return;
            float t = Mathf.Clamp01((Time.unscaledTime - start) / duration);
            sources[incoming].volume = Mathf.Lerp(incomingVolume, targetVolume, t);
            var outgoing = sources[1 - incoming];
            outgoing.volume = outgoingVolume * (1 - t);
            if (t < 1) return;
            outgoing.Stop();
            duration = 0;
        }

        internal void Stop()
        {
            foreach (var source in sources)
                if (source) source.Stop();
            requested = null;
            duration = 0;
        }
    }
}
