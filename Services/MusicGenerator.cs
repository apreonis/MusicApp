using System;
using System.IO;
using System.Text;

namespace MusicStoreApp.Services;

public class MusicGenerator
{
    private const int SampleRate = 44100;
    private const short BitsPerSample = 16;
    private const short Channels = 2;
    private readonly int[][][] _chordProgressions = new[]
    {
        new[] { new[] { 60, 64, 67 }, new[] { 65, 69, 72 }, new[] { 62, 65, 69 }, new[] { 60, 64, 67 } },
        new[] { new[] { 55, 59, 62 }, new[] { 60, 64, 67 }, new[] { 57, 60, 64 }, new[] { 55, 59, 62 } },
        new[] { new[] { 57, 60, 64 }, new[] { 62, 65, 69 }, new[] { 64, 67, 71 }, new[] { 57, 60, 64 } },
        new[] { new[] { 53, 57, 60 }, new[] { 58, 62, 65 }, new[] { 60, 64, 67 }, new[] { 53, 57, 60 } }
    };

    public byte[] GenerateMusic(long seed, int index)
    {
        long combined = seed + index * 1000003L;
        var rng = new Random((int)combined);
        float duration = 6.0f;
        int sampleCount = (int)(SampleRate * duration);
        float[] samplesLeft = new float[sampleCount];
        float[] samplesRight = new float[sampleCount];
        var progression = _chordProgressions[rng.Next(_chordProgressions.Length)];
        int beatsPerChord = (int)(SampleRate * 1.5f);
        int totalChords = progression.Length;
        for (int chordIdx = 0; chordIdx < totalChords; chordIdx++)
        {
            int start = chordIdx * beatsPerChord;
            int end = Math.Min((chordIdx + 1) * beatsPerChord, sampleCount);
            var chord = progression[chordIdx];
            for (int i = start; i < end; i++)
            {
                float t = (i - start) / (float)SampleRate;
                int noteIndex = (int)(t * 4) % 4;
                int note = chord[noteIndex % chord.Length];
                float freq = 440f * MathF.Pow(2f, (note - 69) / 12f);
                float value = MathF.Sin(2 * MathF.PI * freq * t);
                float envelope = 0.5f;
                if (i - start < SampleRate * 0.05f)
                    envelope = (i - start) / (SampleRate * 0.05f) * 0.5f;
                if (end - i < SampleRate * 0.05f)
                    envelope = (end - i) / (SampleRate * 0.05f) * 0.5f;
                samplesLeft[i] += value * envelope * 0.2f;
                samplesRight[i] += value * envelope * 0.2f;
            }
        }
        for (int chordIdx = 0; chordIdx < totalChords; chordIdx++)
        {
            int start = chordIdx * beatsPerChord;
            int end = Math.Min((chordIdx + 1) * beatsPerChord, sampleCount);
            int root = progression[chordIdx][0] - 12;
            for (int i = start; i < end; i++)
            {
                float t = (i - start) / (float)SampleRate;
                float freq = 440f * MathF.Pow(2f, (root - 69) / 12f);
                float value = 2f * (t * freq % 1f) - 1f;
                samplesLeft[i] += value * 0.15f;
                samplesRight[i] += value * 0.15f;
            }
        }
        int bpm = 120;
        int beatLength = (int)(SampleRate * 60f / bpm);
        for (int beat = 0; beat < duration * (bpm / 60f); beat++)
        {
            int pos = beat * beatLength;
            if (pos >= sampleCount) break;
            if (beat % 4 == 0)
            {
                for (int i = 0; i < SampleRate * 0.1f && pos + i < sampleCount; i++)
                {
                    float t = i / (float)SampleRate;
                    float kick = MathF.Sin(2 * MathF.PI * 60f * t) * MathF.Exp(-t * 20f);
                    samplesLeft[pos + i] += kick * 0.3f;
                    samplesRight[pos + i] += kick * 0.3f;
                }
            }
            for (int i = 0; i < SampleRate * 0.05f && pos + i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (rng.NextSingle() * 2f - 1f) * MathF.Exp(-t * 50f);
                samplesLeft[pos + i] += noise * 0.1f;
                samplesRight[pos + i] += noise * 0.1f;
            }
        }
        int delaySamples = (int)(SampleRate * 0.03f);
        for (int i = 0; i < sampleCount - delaySamples; i++)
        {
            samplesLeft[i + delaySamples] += samplesLeft[i] * 0.3f;
            samplesRight[i + delaySamples] += samplesRight[i] * 0.3f;
        }
        float max = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            if (Math.Abs(samplesLeft[i]) > max) max = Math.Abs(samplesLeft[i]);
            if (Math.Abs(samplesRight[i]) > max) max = Math.Abs(samplesRight[i]);
        }
        float gain = max > 0.99f ? 0.99f / max : 1f;
        short[] shortSamples = new short[sampleCount * 2];
        for (int i = 0; i < sampleCount; i++)
        {
            shortSamples[i * 2] = (short)(samplesLeft[i] * gain * short.MaxValue);
            shortSamples[i * 2 + 1] = (short)(samplesRight[i] * gain * short.MaxValue);
        }
        using var ms = new MemoryStream();
        WriteWavHeader(ms, sampleCount, shortSamples);
        foreach (var sample in shortSamples)
            ms.Write(BitConverter.GetBytes(sample), 0, 2);
        ms.Position = 0;
        return ms.ToArray();
    }

    private void WriteWavHeader(MemoryStream stream, int sampleCount, short[] samples)
    {
        int byteRate = SampleRate * Channels * (BitsPerSample / 8);
        int dataSize = sampleCount * Channels * (BitsPerSample / 8);
        stream.Write(Encoding.ASCII.GetBytes("RIFF"), 0, 4);
        stream.Write(BitConverter.GetBytes(36 + dataSize), 0, 4);
        stream.Write(Encoding.ASCII.GetBytes("WAVE"), 0, 4);
        stream.Write(Encoding.ASCII.GetBytes("fmt "), 0, 4);
        stream.Write(BitConverter.GetBytes(16), 0, 4);
        stream.Write(BitConverter.GetBytes((short)1), 0, 2);
        stream.Write(BitConverter.GetBytes(Channels), 0, 2);
        stream.Write(BitConverter.GetBytes(SampleRate), 0, 4);
        stream.Write(BitConverter.GetBytes(byteRate), 0, 4);
        stream.Write(BitConverter.GetBytes((short)(Channels * (BitsPerSample / 8))), 0, 2);
        stream.Write(BitConverter.GetBytes(BitsPerSample), 0, 2);
        stream.Write(Encoding.ASCII.GetBytes("data"), 0, 4);
        stream.Write(BitConverter.GetBytes(dataSize), 0, 4);
    }
}