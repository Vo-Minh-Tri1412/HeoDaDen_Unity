using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    // Attached to the scene listener only by the Windows verification run.
    internal sealed class FoundationAudioCapture : MonoBehaviour
    {
        private readonly object bufferLock = new object();
        private float[] samples;
        private int sampleRate, channels, length;

        internal void Begin()
        {
            sampleRate = AudioSettings.outputSampleRate;
            lock (bufferLock) samples = new float[sampleRate * 2 * 60];
        }

        private void OnAudioFilterRead(float[] data, int channelCount)
        {
            lock (bufferLock)
            {
                if (samples == null || channelCount < 1 || (channels != 0 && channels != channelCount)) return;
                channels = channelCount;
                int count = Math.Min(data.Length, samples.Length - length);
                count -= count % channels;
                Array.Copy(data, 0, samples, length, count);
                length += count;
            }
        }

        internal float Write(string path)
        {
            float[] captured;
            lock (bufferLock)
            {
                captured = samples;
                samples = null;
            }
            if (length == 0) return 0;

            float peak = 0;
            using var file = File.Create(path);
            using var writer = new BinaryWriter(file, Encoding.ASCII);
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + length * 2);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((ushort)1);
            writer.Write((ushort)channels);
            writer.Write(sampleRate);
            writer.Write(sampleRate * channels * 2);
            writer.Write((ushort)(channels * 2));
            writer.Write((ushort)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(length * 2);
            for (int i = 0; i < length; i++)
            {
                float sample = Mathf.Clamp(captured[i], -1, 1);
                peak = Mathf.Max(peak, Mathf.Abs(sample));
                writer.Write((short)Mathf.RoundToInt(sample * 32767));
            }
            return peak;
        }
    }
}
