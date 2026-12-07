using System;
using System.Collections.Generic;
using System.IO;
using CodeBot.Audio;
using UnityEditor;
using UnityEngine;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Sintetizează efectele sonore și muzica de fundal (unde sinusoidale, triunghiulare, zgomot, anvelope)
    /// și le salvează ca fișiere WAV (16 bit, mono). Toate sunetele sunt originale, create de acest cod.
    /// </summary>
    public static class AudioGen
    {
        public const string Folder = "Assets/CodeBot/Generated/Audio";
        private const int Rate = 22050;

        private static float Sine(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t);
        private static float Tri(float t, float f) => 2f * Mathf.Abs(2f * (t * f - Mathf.Floor(t * f + 0.5f))) - 1f;
        private static float Square(float t, float f) => Sine(t, f) >= 0 ? 1f : -1f;

        private static System.Random _rng = new System.Random(42);
        private static float Noise() => (float)(_rng.NextDouble() * 2 - 1);

        /// <summary>Anvelopă simplă: atac liniar + descreștere exponențială.</summary>
        private static float Env(float t, float len, float attack = 0.005f, float decay = 5f)
        {
            if (t < attack) return t / attack;
            float rel = Mathf.Clamp01(1f - (t - len * 0.9f) / (len * 0.1f + 1e-4f));
            return Mathf.Exp(-decay * (t - attack) / len) * rel;
        }

        private static float[] Render(float seconds, Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var s = new float[n];
            for (int i = 0; i < n; i++) s[i] = f(i / (float)Rate);
            return s;
        }

        private static float Sweep(float t, float len, float f0, float f1, ref float phase)
        {
            float f = Mathf.Lerp(f0, f1, t / len);
            phase += 2f * Mathf.PI * f / Rate;
            return Mathf.Sin(phase);
        }

        private static float[] Notes(float[] freqs, float noteLen, float gap, Func<float, float, float> voice)
        {
            var all = new List<float>();
            foreach (var f in freqs)
            {
                all.AddRange(Render(noteLen, t => voice(t, f) * Env(t, noteLen, 0.005f, 3.5f)));
                all.AddRange(new float[Mathf.CeilToInt(gap * Rate)]);
            }
            return all.ToArray();
        }

        // ------------------------------------------------------------------ fișiere WAV

        private static string SaveWav(string name, float[] samples, float gain = 0.8f)
        {
            GenGuard.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.wav";
            if (!GenGuard.CanWrite(path)) return path;
            float peak = 1e-4f;
            foreach (var s in samples) peak = Mathf.Max(peak, Mathf.Abs(s));
            float k = gain / peak;
            using (var bw = new BinaryWriter(File.Create(path)))
            {
                int dataLen = samples.Length * 2;
                bw.Write(new[] { 'R', 'I', 'F', 'F' }); bw.Write(36 + dataLen);
                bw.Write(new[] { 'W', 'A', 'V', 'E' }); bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(Rate); bw.Write(Rate * 2);
                bw.Write((short)2); bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' }); bw.Write(dataLen);
                foreach (var s in samples) bw.Write((short)Mathf.Clamp(s * k * 32767f, -32768f, 32767f));
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            GenGuard.Record(path);
            return path;
        }

        private static void Configure(string path, bool music)
        {
            var imp = (AudioImporter)AssetImporter.GetAtPath(path);
            if (imp == null) return;
            var s = imp.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.6f : 0.8f;
            imp.defaultSampleSettings = s;
            imp.forceToMono = true;
            imp.SaveAndReimport();
        }

        // ------------------------------------------------------------------ generare

        public static SoundLibrary GenerateAll()
        {
            _rng = new System.Random(42);
            var clips = new Dictionary<Sfx, (string path, float vol)>();
            void Add(Sfx id, string name, float[] data, float vol = 0.8f)
            {
                var p = SaveWav(name, data);
                Configure(p, false);
                clips[id] = (p, vol);
            }

            Add(Sfx.Click, "ui_click", Render(0.05f, t => Sine(t, 1400) * Env(t, 0.05f, 0.001f, 8f)), 0.5f);
            Add(Sfx.AddCommand, "ui_add", Render(0.12f, t => Sine(t, t < 0.05f ? 660 : 990) * Env(t, 0.12f, 0.002f, 4f)), 0.6f);
            Add(Sfx.RemoveCommand, "ui_remove", Render(0.12f, t => Sine(t, t < 0.05f ? 700 : 440) * Env(t, 0.12f, 0.002f, 4f)), 0.6f);
            Add(Sfx.Error, "ui_error", Render(0.22f, t => (Square(t, 140) * 0.5f + Sine(t, 147)) * Env(t, 0.22f, 0.005f, 2f)), 0.5f);

            float ph = 0;
            Add(Sfx.Move, "robot_move", Render(0.22f, t => (Sine(t, 180 + 40 * Mathf.Sin(t * 40)) * 0.5f + Noise() * 0.15f) * Env(t, 0.22f, 0.02f, 2f)), 0.45f);
            ph = 0;
            Add(Sfx.Turn, "robot_turn", Render(0.18f, t => Sweep(t, 0.18f, 300, 500, ref ph) * 0.6f * Env(t, 0.18f, 0.02f, 2f)), 0.4f);
            ph = 0;
            Add(Sfx.Jump, "robot_jump", Render(0.28f, t => Sweep(t, 0.28f, 260, 980, ref ph) * Env(t, 0.28f, 0.01f, 2.5f)), 0.6f);
            Add(Sfx.Land, "robot_land", Render(0.16f, t => (Sine(t, 85) + Noise() * 0.3f) * Env(t, 0.16f, 0.002f, 6f)), 0.6f);
            Add(Sfx.Collect, "energy_collect", Notes(new[] { 880f, 1175f, 1568f }, 0.12f, 0.0f, (t, f) => Sine(t, f) * 0.7f + Sine(t, f * 2) * 0.2f), 0.7f);
            Add(Sfx.Interact, "console_beep", Notes(new[] { 1046f, 1318f }, 0.07f, 0.03f, (t, f) => Square(t, f) * 0.3f + Sine(t, f) * 0.5f), 0.5f);
            ph = 0;
            Add(Sfx.Mechanism, "mechanism", Render(0.55f, t => (Sweep(t, 0.55f, 90, 140, ref ph) * 0.6f + Noise() * 0.25f * Mathf.Sin(t * 30)) * Env(t, 0.55f, 0.03f, 1.5f)), 0.6f);
            ph = 0;
            Add(Sfx.Teleport, "teleport", Render(0.5f, t => Sweep(t, 0.5f, 400, 1600, ref ph) * (0.6f + 0.4f * Sine(t, 18)) * Env(t, 0.5f, 0.01f, 1.5f)), 0.55f);
            ph = 0;
            Add(Sfx.LaserZap, "laser_zap", Render(0.35f, t => (Sweep(t, 0.35f, 1600, 180, ref ph) * 0.7f + Noise() * 0.3f) * Env(t, 0.35f, 0.002f, 2.5f)), 0.6f);
            Add(Sfx.Bump, "bump", Render(0.18f, t => (Sine(t, 70) + Noise() * 0.5f * Mathf.Exp(-t * 60)) * Env(t, 0.18f, 0.001f, 5f)), 0.7f);
            Add(Sfx.Splash, "splash", Render(0.6f, t =>
            {
                float n = Noise();
                return n * Env(t, 0.6f, 0.005f, 3f) * (0.6f + 0.4f * Sine(t, 9));
            }), 0.6f);
            Add(Sfx.Fail, "fail", Notes(new[] { 440f, 370f, 294f }, 0.18f, 0.02f, (t, f) => Tri(t, f) * 0.7f + Sine(t, f * 0.5f) * 0.3f), 0.6f);
            Add(Sfx.Success, "success", Notes(new[] { 523f, 659f, 784f, 1046f }, 0.16f, 0.01f, (t, f) => Sine(t, f) * 0.6f + Tri(t, f) * 0.3f), 0.7f);
            Add(Sfx.Wait, "wait_tick", Render(0.18f, t => Sine(t, 900) * (Env(t, 0.04f, 0.001f, 6f) + (t > 0.1f ? Env(t - 0.1f, 0.04f, 0.001f, 6f) * 0.6f : 0f))), 0.4f);
            ph = 0;
            Add(Sfx.Run, "run_program", Render(0.3f, t => Sweep(t, 0.3f, 200, 800, ref ph) * 0.5f * Env(t, 0.3f, 0.01f, 2f) + Sine(t, 1200) * 0.2f * Env(t, 0.3f, 0.2f, 3f)), 0.5f);
            Add(Sfx.GameComplete, "game_complete", Notes(new[] { 523f, 659f, 784f, 1046f, 784f, 1046f, 1318f }, 0.22f, 0.02f,
                (t, f) => Sine(t, f) * 0.5f + Tri(t, f * 0.5f) * 0.3f + Sine(t, f * 1.5f) * 0.1f), 0.8f);

            string musicPath = SaveWav("music_ambient", Music(), 0.6f);
            Configure(musicPath, true);

            // biblioteca de sunete
            GenGuard.EnsureFolder("Assets/CodeBot/Generated/Data");
            string libPath = "Assets/CodeBot/Generated/Data/SoundLibrary.asset";
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(libPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<SoundLibrary>(); AssetDatabase.CreateAsset(lib, libPath); }
            else if (!GenGuard.CanWrite(libPath)) return lib;
            lib.music = AssetDatabase.LoadAssetAtPath<AudioClip>(musicPath);
            var entries = new List<SoundLibrary.Entry>();
            foreach (var kv in clips)
                entries.Add(new SoundLibrary.Entry { id = kv.Key, clip = AssetDatabase.LoadAssetAtPath<AudioClip>(kv.Value.path), volume = kv.Value.vol });
            lib.effects = entries.ToArray();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssetIfDirty(lib);
            GenGuard.Record(libPath);
            return lib;
        }

        /// <summary>
        /// Muzică ambientală discretă, ~32 s în buclă: acorduri lente (La minor – Fa – Do – Sol),
        /// un bas moale și un arpegiu ușor. Capetele se potrivesc pentru o buclă fără tăieturi.
        /// </summary>
        private static float[] Music()
        {
            float bpm = 90f, beat = 60f / bpm;
            int bars = 12; float barLen = beat * 4;
            float total = bars * barLen;
            float[][] chords =
            {
                new[] { 220f, 261.6f, 329.6f },  // Am
                new[] { 174.6f, 220f, 261.6f },  // F
                new[] { 196f, 261.6f, 329.6f },  // C/G
                new[] { 196f, 246.9f, 293.7f },  // G
            };
            var outS = new float[Mathf.CeilToInt(total * Rate)];
            for (int i = 0; i < outS.Length; i++)
            {
                float t = i / (float)Rate;
                int bar = Mathf.FloorToInt(t / barLen) % bars;
                var ch = chords[bar % chords.Length];
                float inBar = Mathf.Max(0f, t - Mathf.Floor(t / barLen) * barLen);
                // pad: triunghiulare ușor dezacordate, cu fade la schimbarea acordului
                float padEnv = Mathf.Clamp01(inBar / 0.4f) * Mathf.Clamp01((barLen - inBar) / 0.4f);
                float pad = 0f;
                foreach (var f in ch) pad += Tri(t, f * 0.5f) * 0.18f + Sine(t, f * 1.003f) * 0.12f;
                // bas
                float bass = Sine(t, ch[0] * 0.25f) * 0.35f * (0.6f + 0.4f * Mathf.Exp(-(inBar % beat) * 2f));
                // arpegiu (optimi)
                float eighth = beat / 2f;
                int step = Mathf.Max(0, Mathf.FloorToInt(inBar / eighth));
                float et = inBar - step * eighth;
                float af = ch[step % 3] * 2f;
                float arp = (bar % 4 >= 1) ? Sine(t, af) * 0.12f * Mathf.Exp(-et * 6f) : 0f;
                float v = pad * padEnv + bass + arp;
                // fade la capetele buclei
                float edge = Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01((total - t) / 0.5f);
                outS[i] = v * Mathf.Lerp(0.6f, 1f, edge);
            }
            return outS;
        }
    }
}
