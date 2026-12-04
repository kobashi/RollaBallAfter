using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MarbleGimmicks.Editor
{
    /// <summary>
    /// ギミック用の作動音・イベント音を数学的シンセサイザーで合成し、
    /// WAVファイルとして Assets/Sounds/Gimmicks/ に生成するエディタユーティリティ。
    /// </summary>
    public static class GimmickAudioSynthesizer
    {
        public const string SoundDir = "Assets/Sounds/Gimmicks";
        private const int SampleRate = 44100;

        public struct SoundSet
        {
            public AudioClip boostLoop;
            public AudioClip boostBurst;
            public AudioClip trapLoop;
            public AudioClip trapEscape;
            public AudioClip iceShimmerLoop;
            public AudioClip iceScrapeLoop;
            public AudioClip trampolineBounce;
            public AudioClip doorMotorLoop;
            public AudioClip doorLatch;
            public AudioClip doorBump;
            public AudioClip sweeperWhooshLoop;
            public AudioClip sweeperHit;
            public AudioClip platformServoLoop;
            public AudioClip stickyLock;
            public AudioClip stickyUnlock;
            public AudioClip conveyorBeltLoop;
            public AudioClip conveyorRollerLoop;
            public AudioClip conveyorGripLoop;
        }

        public static SoundSet GenerateAllSounds()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Sounds"))
            {
                AssetDatabase.CreateFolder("Assets", "Sounds");
            }
            if (!AssetDatabase.IsValidFolder(SoundDir))
            {
                AssetDatabase.CreateFolder("Assets/Sounds", "Gimmicks");
            }

            // シンセ波形生成＆WAV保存
            WriteWav("boost_loop.wav", SynthBoostLoop(2.0f));
            WriteWav("boost_burst.wav", SynthBoostBurst(0.45f));
            WriteWav("trap_loop.wav", SynthTrapLoop(2.0f));
            WriteWav("trap_escape.wav", SynthTrapEscape(0.30f));
            WriteWav("ice_shimmer_loop.wav", SynthIceShimmerLoop(2.0f));
            WriteWav("ice_scrape_loop.wav", SynthIceScrapeLoop(1.5f));
            WriteWav("trampoline_bounce.wav", SynthTrampolineBounce(0.55f));
            WriteWav("door_motor_loop.wav", SynthDoorMotorLoop(1.0f));
            WriteWav("door_latch.wav", SynthDoorLatch(0.25f));
            WriteWav("door_bump.wav", SynthDoorBump(0.25f));
            WriteWav("sweeper_whoosh_loop.wav", SynthSweeperWhooshLoop(1.0f));
            WriteWav("sweeper_hit.wav", SynthSweeperHit(0.35f));
            WriteWav("platform_servo_loop.wav", SynthPlatformServoLoop(1.5f));
            WriteWav("sticky_lock.wav", SynthStickyLock(0.28f));
            WriteWav("sticky_unlock.wav", SynthStickyUnlock(0.25f));
            WriteWav("conveyor_belt_loop.wav", SynthConveyorBeltLoop(1.0f));
            WriteWav("conveyor_roller_loop.wav", SynthConveyorRollerLoop(1.0f));
            WriteWav("conveyor_grip_loop.wav", SynthConveyorGripLoop(1.0f));

            AssetDatabase.Refresh();

            return new SoundSet
            {
                boostLoop = LoadClip("boost_loop.wav"),
                boostBurst = LoadClip("boost_burst.wav"),
                trapLoop = LoadClip("trap_loop.wav"),
                trapEscape = LoadClip("trap_escape.wav"),
                iceShimmerLoop = LoadClip("ice_shimmer_loop.wav"),
                iceScrapeLoop = LoadClip("ice_scrape_loop.wav"),
                trampolineBounce = LoadClip("trampoline_bounce.wav"),
                doorMotorLoop = LoadClip("door_motor_loop.wav"),
                doorLatch = LoadClip("door_latch.wav"),
                doorBump = LoadClip("door_bump.wav"),
                sweeperWhooshLoop = LoadClip("sweeper_whoosh_loop.wav"),
                sweeperHit = LoadClip("sweeper_hit.wav"),
                platformServoLoop = LoadClip("platform_servo_loop.wav"),
                stickyLock = LoadClip("sticky_lock.wav"),
                stickyUnlock = LoadClip("sticky_unlock.wav"),
                conveyorBeltLoop = LoadClip("conveyor_belt_loop.wav"),
                conveyorRollerLoop = LoadClip("conveyor_roller_loop.wav"),
                conveyorGripLoop = LoadClip("conveyor_grip_loop.wav")
            };
        }

        private static AudioClip LoadClip(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(SoundDir + "/" + fileName);
        }

        // ------------------------------------------------------------------
        // Synth Generators (整数周期でシームレスループ対応)
        // ------------------------------------------------------------------

        private static float[] SynthBoostLoop(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float lfo = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 3f * t);
                float f1 = Mathf.Sin(2f * Mathf.PI * 110f * t);
                float f2 = 0.5f * Mathf.Sin(2f * Mathf.PI * 165f * t);
                float f3 = 0.3f * Triangle(220f * t);
                buf[i] = (f1 + f2 + f3) * lfo * 0.45f;
            }
            return Normalize(buf, 0.7f);
        }

        private static float[] SynthBoostBurst(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float freq = Mathf.Lerp(240f, 1280f, 1f - Mathf.Pow(1f - p, 2f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float mod = Mathf.Sin(phase * 2.0f) * (1.2f * (1f - p));
                float env = EnvAD(p, 0.04f, 0.96f);
                buf[i] = (Mathf.Sin(phase + mod) + 0.35f * Saw(phase * 0.5f / (2f * Mathf.PI))) * env;
            }
            return Normalize(buf, 0.9f);
        }

        private static float[] SynthTrapLoop(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float fm = 2.5f * Mathf.Sin(2f * Mathf.PI * 2f * t);
                float w1 = Mathf.Sin(2f * Mathf.PI * 64f * t + fm);
                float w2 = 0.6f * Mathf.Sin(2f * Mathf.PI * 65.5f * t);
                float w3 = 0.3f * Mathf.Sin(2f * Mathf.PI * 128f * t);
                buf[i] = (w1 + w2 + w3) * 0.4f;
            }
            return Normalize(buf, 0.65f);
        }

        private static float[] SynthTrapEscape(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float freq = Mathf.Lerp(150f, 620f, Mathf.Pow(p, 0.6f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = EnvAD(p, 0.08f, 0.92f);
                buf[i] = Mathf.Sin(phase) * env;
            }
            return Normalize(buf, 0.85f);
        }

        private static float[] SynthIceShimmerLoop(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float lfo1 = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 1.5f * t);
                float lfo2 = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 2.5f * t + 1.2f);
                float s1 = Mathf.Sin(2f * Mathf.PI * 880f * t) * lfo1;
                float s2 = 0.6f * Mathf.Sin(2f * Mathf.PI * 1318f * t) * lfo2;
                float s3 = 0.4f * Mathf.Sin(2f * Mathf.PI * 1760f * t);
                buf[i] = (s1 + s2 + s3) * 0.25f;
            }
            return Normalize(buf, 0.45f);
        }

        private static float[] SynthIceScrapeLoop(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] raw = new float[n];
            System.Random rng = new System.Random(1024);
            float lp = 0f;
            float hp = 0f;
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.25f * (white - lp);
                hp = 0.85f * (hp + lp - prev);
                prev = lp;
                raw[i] = hp;
            }
            return MakeSeamlessLoop(Normalize(raw, 0.8f), (int)(0.1f * SampleRate));
        }

        private static float[] SynthTrampolineBounce(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float t = (float)i / SampleRate;
                // 立ち上がりの急上昇＋バネのビブラート
                float baseFreq = Mathf.Lerp(110f, 380f, Mathf.Min(1f, p * 4f)) - 120f * p;
                float vibrato = 35f * Mathf.Sin(2f * Mathf.PI * 24f * t) * (1f - p);
                phase += 2f * Mathf.PI * Mathf.Max(60f, baseFreq + vibrato) / SampleRate;
                float env = EnvAD(p, 0.02f, 0.98f);
                buf[i] = (Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f)) * env;
            }
            return Normalize(buf, 0.92f);
        }

        private static float[] SynthDoorMotorLoop(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float gear = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 16f * t);
                float raw = (Saw(115f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 230f * t)) * gear;
                lp += 0.12f * (raw - lp);
                buf[i] = lp;
            }
            return Normalize(buf, 0.7f);
        }

        private static float[] SynthDoorLatch(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            System.Random rng = new System.Random(2048);
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float t = (float)i / SampleRate;
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(160f, 55f, p) * t) * Mathf.Exp(-p * 12f);
                float click = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-p * 28f) * 0.7f;
                float ring = Mathf.Sin(2f * Mathf.PI * 620f * t) * Mathf.Exp(-p * 16f) * 0.35f;
                buf[i] = thud + click + ring;
            }
            return Normalize(buf, 0.9f);
        }

        private static float[] SynthDoorBump(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float t = (float)i / SampleRate;
                float body = Mathf.Sin(2f * Mathf.PI * 130f * t) * Mathf.Exp(-p * 10f);
                float metal = Mathf.Sin(2f * Mathf.PI * 415f * t) * Mathf.Exp(-p * 14f) * 0.45f;
                buf[i] = body + metal;
            }
            return Normalize(buf, 0.9f);
        }

        private static float[] SynthSweeperWhooshLoop(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] raw = new float[n];
            System.Random rng = new System.Random(3072);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float whooshLfo = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 2f * t), 2f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.10f * (noise - lp);
                float hum = 0.45f * Mathf.Sin(2f * Mathf.PI * 82f * t);
                raw[i] = (lp * 1.4f + hum) * whooshLfo;
            }
            return MakeSeamlessLoop(Normalize(raw, 0.75f), (int)(0.08f * SampleRate));
        }

        private static float[] SynthSweeperHit(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float t = (float)i / SampleRate;
                float fm = 2.5f * Mathf.Exp(-p * 12f) * Mathf.Sin(2f * Mathf.PI * 310f * t);
                float ring = Mathf.Sin(2f * Mathf.PI * 260f * t + fm) * Mathf.Exp(-p * 7f);
                float punch = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(220f, 65f, p) * t) * Mathf.Exp(-p * 14f);
                buf[i] = ring * 0.7f + punch * 0.8f;
            }
            return Normalize(buf, 0.92f);
        }

        private static float[] SynthPlatformServoLoop(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float s1 = Triangle(132f * t);
                float s2 = 0.4f * Mathf.Sin(2f * Mathf.PI * 264f * t);
                float s3 = 0.2f * Mathf.Sin(2f * Mathf.PI * 396f * t);
                float pulse = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 6f * t);
                buf[i] = (s1 + s2 + s3) * pulse * 0.4f;
            }
            return Normalize(buf, 0.65f);
        }

        private static float[] SynthStickyLock(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float freq = Mathf.Lerp(420f, 880f, Mathf.Pow(p, 0.5f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = EnvAD(p, 0.05f, 0.95f);
                buf[i] = (Mathf.Sin(phase) + 0.4f * Mathf.Sin(phase * 1.5f)) * env;
            }
            return Normalize(buf, 0.85f);
        }

        private static float[] SynthStickyUnlock(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float freq = Mathf.Lerp(780f, 290f, p);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = EnvAD(p, 0.04f, 0.96f);
                buf[i] = Mathf.Sin(phase) * env;
            }
            return Normalize(buf, 0.82f);
        }

        private static float[] SynthConveyorBeltLoop(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float slatTick = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 12f * t), 6f);
                float motor = Saw(92f * t) * 0.5f + Triangle(184f * t) * 0.35f;
                float raw = motor * (0.65f + 0.35f * slatTick) + slatTick * 0.25f * Mathf.Sin(2f * Mathf.PI * 320f * t);
                lp += 0.16f * (raw - lp);
                buf[i] = lp;
            }
            return Normalize(buf, 0.7f);
        }

        private static float[] SynthConveyorRollerLoop(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float clack = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 7f * t), 8f);
                float bearing = Triangle(78f * t) * 0.5f;
                float raw = bearing + clack * 0.6f * Mathf.Sin(2f * Mathf.PI * 260f * t);
                lp += 0.18f * (raw - lp);
                buf[i] = lp;
            }
            return Normalize(buf, 0.7f);
        }

        private static float[] SynthConveyorGripLoop(float duration)
        {
            int n = Mathf.RoundToInt(duration * SampleRate);
            float[] raw = new float[n];
            System.Random rng = new System.Random(4096);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.15f * (white - lp);
                float rub = Mathf.Sin(2f * Mathf.PI * 150f * t) * 0.3f;
                raw[i] = lp + rub;
            }
            return MakeSeamlessLoop(Normalize(raw, 0.75f), (int)(0.08f * SampleRate));
        }

        // ------------------------------------------------------------------
        // DSP & WAV Writer Helpers
        // ------------------------------------------------------------------

        private static float Triangle(float x)
        {
            float f = x - Mathf.Floor(x);
            return 4f * Mathf.Abs(f - 0.5f) - 1f;
        }

        private static float Saw(float x)
        {
            float f = x - Mathf.Floor(x);
            return 2f * f - 1f;
        }

        private static float EnvAD(float p, float attackRatio, float decayRatio)
        {
            if (p < attackRatio) return p / Mathf.Max(0.0001f, attackRatio);
            float d = (p - attackRatio) / Mathf.Max(0.0001f, decayRatio);
            return Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f);
        }

        private static float[] Normalize(float[] samples, float targetPeak)
        {
            float max = 0.0001f;
            for (int i = 0; i < samples.Length; i++)
            {
                float a = Mathf.Abs(samples[i]);
                if (a > max) max = a;
            }
            float scale = targetPeak / max;
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] *= scale;
            }
            return samples;
        }

        private static float[] MakeSeamlessLoop(float[] samples, int crossfadeSamples)
        {
            int n = samples.Length;
            int cf = Mathf.Min(crossfadeSamples, n / 4);
            float[] outBuf = new float[n];
            Array.Copy(samples, outBuf, n);
            for (int i = 0; i < cf; i++)
            {
                float w = (float)i / cf;
                int tailIdx = n - cf + i;
                outBuf[i] = samples[i] * w + samples[tailIdx] * (1f - w);
                outBuf[tailIdx] = samples[tailIdx] * w + samples[i] * (1f - w);
            }
            return outBuf;
        }

        private static void WriteWav(string fileName, float[] samples)
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), SoundDir, fileName);
            using (FileStream fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                int byteLength = samples.Length * 2;
                // RIFF header
                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + byteLength);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                // fmt chunk
                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(SampleRate);
                bw.Write(SampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                // data chunk
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(byteLength);

                for (int i = 0; i < samples.Length; i++)
                {
                    short val = (short)Mathf.Clamp(samples[i] * 32767f, -32767f, 32767f);
                    bw.Write(val);
                }
            }
        }
    }
}
