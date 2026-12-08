using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace RollaBallAfter.Editor
{
    /// <summary>
    /// プレイヤーのジャンプ音・着地音・強着地音をシンセ波形合成で生成し、
    /// PlayerSet.prefab および現在のシーンの PlayerController へ自動設定するユーティリティ。
    /// </summary>
    public static class PlayerAudioSynthesizer
    {
        public const string SoundDir = "Assets/Sounds";
        private const string PlayerSetPrefabPath = "Assets/Prefabs/PlayerSet.prefab";
        private const int SampleRate = 44100;

        public struct PlayerSoundSet
        {
            public AudioClip jumpClip;
            public AudioClip landClip;
            public AudioClip heavyLandClip;
        }

        public static PlayerSoundSet GeneratePlayerSounds()
        {
            if (!AssetDatabase.IsValidFolder(SoundDir))
            {
                AssetDatabase.CreateFolder("Assets", "Sounds");
            }

            WriteWav("player_jump_se.wav", SynthJump(0.24f));
            WriteWav("player_land_se.wav", SynthLand(0.22f));
            WriteWav("player_land_heavy_se.wav", SynthHeavyLand(0.32f));

            AssetDatabase.Refresh();

            return new PlayerSoundSet
            {
                jumpClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundDir}/player_jump_se.wav"),
                landClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundDir}/player_land_se.wav"),
                heavyLandClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundDir}/player_land_heavy_se.wav")
            };
        }

        public static void ApplyToPlayerSetPrefab(PlayerSoundSet sounds)
        {
            if (!File.Exists(PlayerSetPrefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerSetPrefabPath);
            try
            {
                PlayerController pc = root.GetComponentInChildren<PlayerController>(true);
                if (pc != null)
                {
                    ConfigurePlayerAudio(pc.gameObject, sounds);
                    PrefabUtility.SaveAsPrefabAsset(root, PlayerSetPrefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void ConfigurePlayerAudio(GameObject playerObj, PlayerSoundSet sounds)
        {
            if (playerObj == null) return;

            AudioSource src = playerObj.GetComponent<AudioSource>();
            if (src == null)
            {
                src = playerObj.AddComponent<AudioSource>();
            }
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;

            AudioMixerGroup masterGroup = LoadMasterMixerGroup();
            if (masterGroup != null && src.outputAudioMixerGroup == null)
            {
                src.outputAudioMixerGroup = masterGroup;
            }

            PlayerController pc = playerObj.GetComponent<PlayerController>();
            if (pc != null)
            {
                pc.jumpAudioSource = src;
                if (sounds.jumpClip != null) pc.jumpClip = sounds.jumpClip;
                if (sounds.landClip != null) pc.landClip = sounds.landClip;
                if (sounds.heavyLandClip != null) pc.heavyLandClip = sounds.heavyLandClip;
            }
        }

        private static AudioMixerGroup LoadMasterMixerGroup()
        {
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Sounds/MainAudioMixer.mixer");
            if (mixer == null) return null;
            AudioMixerGroup[] groups = mixer.FindMatchingGroups("Master");
            return groups != null && groups.Length > 0 ? groups[0] : null;
        }

        private static float[] SynthJump(float duration)
        {
            int n = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[n];
            double phase = 0.0;
            System.Random rng = new System.Random(101);

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float nt = (float)i / n;
                float freq = 220f + (620f - 220f) * Mathf.Pow(nt, 0.75f);
                phase += 2.0 * Math.PI * freq / SampleRate;

                float sine = Mathf.Sin((float)phase);
                float tri = (2f / Mathf.PI) * Mathf.Asin(Mathf.Sin((float)(phase * 2.0)));
                float pop = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 48f) * 0.25f;
                float env = Mathf.Min(1f, t / 0.008f) * Mathf.Exp(-t * 11f);
                buf[i] = (sine * 0.65f + tri * 0.25f + pop) * env * 0.75f;
            }
            return buf;
        }

        private static float[] SynthLand(float duration)
        {
            int n = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[n];
            double phase = 0.0;
            System.Random rng = new System.Random(202);

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float nt = (float)i / n;
                float freq = 165f - (165f - 58f) * Mathf.Pow(nt, 0.55f);
                phase += 2.0 * Math.PI * freq / SampleRate;

                float thud = Mathf.Sin((float)phase);
                float click = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 65f) * 0.35f;
                float env = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-t * 16f);
                buf[i] = (thud * 0.8f + click) * env * 0.8f;
            }
            return buf;
        }

        private static float[] SynthHeavyLand(float duration)
        {
            int n = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[n];
            double phase = 0.0;
            System.Random rng = new System.Random(303);
            float lastN = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float nt = (float)i / n;
                float freq = 135f - (135f - 42f) * Mathf.Pow(nt, 0.5f);
                phase += 2.0 * Math.PI * freq / SampleRate;

                float thump = Mathf.Sin((float)phase) + 0.35f * Mathf.Sin((float)(phase * 0.5));
                float raw = (float)rng.NextDouble() * 2f - 1f;
                lastN = lastN * 0.72f + raw * 0.28f;
                float burst = lastN * Mathf.Exp(-t * 28f) * 0.5f;
                float env = Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-t * 10.5f);
                buf[i] = (thump * 0.72f + burst) * env * 0.85f;
            }
            return buf;
        }

        private static void WriteWav(string fileName, float[] samples)
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), SoundDir, fileName);
            using (FileStream fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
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
                bw.Write(SampleRate);
                bw.Write(SampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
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
