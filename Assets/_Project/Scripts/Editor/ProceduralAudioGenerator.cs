using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TidyRoom.Editor
{
    /// <summary>
    /// Generates clean, gentle procedural WAV audio clips (SFX + cozy music loop)
    /// in Assets/_Project/Audio/ so the game ships with real audio out of the box.
    /// </summary>
    public static class ProceduralAudioGenerator
    {
        private const string AudioFolder = "Assets/_Project/Audio";
        private const int SampleRate = 22050;

        public static void GenerateAllAudio()
        {
            Directory.CreateDirectory(AudioFolder);

            WriteToneSequence(Path.Combine(AudioFolder, "sfx_click.wav"), new[] { 680f }, 0.04f, 0.25f);
            WriteToneSequence(Path.Combine(AudioFolder, "sfx_pick.wav"), new[] { 440f, 554.37f }, 0.05f, 0.28f);
            WriteToneSequence(Path.Combine(AudioFolder, "sfx_place.wav"), new[] { 523.25f, 659.25f }, 0.09f, 0.35f);
            WriteToneSequence(Path.Combine(AudioFolder, "sfx_reject.wav"), new[] { 220f, 185f }, 0.08f, 0.25f);
            WriteToneSequence(Path.Combine(AudioFolder, "sfx_coin.wav"), new[] { 987.77f, 1318.51f }, 0.07f, 0.30f);
            WriteToneSequence(Path.Combine(AudioFolder, "sfx_star.wav"), new[] { 783.99f, 1046.50f }, 0.09f, 0.32f);
            WriteToneSequence(Path.Combine(AudioFolder, "sfx_win.wav"), new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.14f, 0.40f);
            WriteToneSequence(Path.Combine(AudioFolder, "sfx_fail.wav"), new[] { 330f, 261.63f, 220f }, 0.14f, 0.32f);
            // Preserve the hand-scored loop and sound effects in Tools/ComposeTidyRoom.cjs.
            if (!File.Exists(Path.Combine(AudioFolder, "bgm_cozy.wav")))
                WriteCozyLoop(Path.Combine(AudioFolder, "bgm_cozy.wav"), 4.0f, 0.14f);

            AssetDatabase.Refresh();
        }

        private static void WriteToneSequence(string filePath, float[] freqs, float noteDuration, float volume)
        {
            if (File.Exists(filePath)) return;
            int samplesPerNote = Mathf.RoundToInt(SampleRate * noteDuration);
            int totalSamples = samplesPerNote * freqs.Length;
            float[] data = new float[totalSamples];

            for (int n = 0; n < freqs.Length; n++)
            {
                float freq = freqs[n];
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = i / (float)SampleRate;
                    float env = Mathf.Sin((i / (float)samplesPerNote) * Mathf.PI);
                    data[n * samplesPerNote + i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * volume;
                }
            }

            WriteWav(filePath, data, SampleRate);
        }

        private static void WriteCozyLoop(string filePath, float durationSeconds, float volume)
        {
            int totalSamples = Mathf.RoundToInt(SampleRate * durationSeconds);
            float[] data = new float[totalSamples];
            float[] chord = { 261.63f, 329.63f, 392.00f, 493.88f };

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)totalSamples;
                float loopEnv = Mathf.Sin(norm * Mathf.PI);
                float sample = 0f;
                for (int c = 0; c < chord.Length; c++)
                {
                    sample += Mathf.Sin(2f * Mathf.PI * chord[c] * t) * 0.25f;
                }
                data[i] = sample * loopEnv * volume;
            }

            WriteWav(filePath, data, SampleRate);
        }

        private static void WriteWav(string filePath, float[] samples, int sampleRate)
        {
            using (FileStream fs = new FileStream(filePath, FileMode.Create))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                int byteLength = samples.Length * 2;
                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + byteLength);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)1);
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(byteLength);

                for (int i = 0; i < samples.Length; i++)
                {
                    short val = (short)Mathf.Clamp(samples[i] * 32767f, -32768f, 32767f);
                    bw.Write(val);
                }
            }
        }
    }
}
