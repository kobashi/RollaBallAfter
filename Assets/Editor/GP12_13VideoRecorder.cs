using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using RollaBallAfter.Demo;

namespace RollaBallAfter.Editor
{
    /// <summary>
    /// Unity Editor 標準内蔵の UnityEditor.Media.MediaEncoder（追加パッケージ不要）を用いて
    /// GP12・GP13 ショーケースの音声付きプレイ解説動画（MP4）をワンクリックで自動録画するツール。
    /// </summary>
    [InitializeOnLoad]
    public static class GP12_13VideoRecorder
    {
        private const string SessionKey = "GP12_13_AutoRecordDemo";
        private const string ShowcaseScenePath = "Assets/Scenes/GP12_13_StageShowcase.unity";

        private static MediaEncoder mediaEncoder;
        private static GP12_13DemoDirector activeDirector;
        private static GP12_13AudioTap activeAudioTap;
        private static ushort audioChannels = 2;
        private static bool isDisposing;
        private static bool prevRunInBackground;
        private static bool hasSavedRunInBackground;
        private static int prevTargetFrameRate;
        private static bool hasSavedTargetFrameRate;

        static GP12_13VideoRecorder()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("Tools/RollaBallAfter/Record GP12-13 Audio-Video Demo (MP4)")]
        public static void StartAutoRecordDemo()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[GP12_13VideoRecorder] Play モードを終了してから実行してください。");
                return;
            }

            if (!File.Exists(ShowcaseScenePath))
            {
                GP12_13ShowcaseBuilder.BuildAll();
            }

            EditorSceneManager.OpenScene(ShowcaseScenePath, OpenSceneMode.Single);

            string videoDir = Path.Combine(Directory.GetCurrentDirectory(), "docs", "videos");
            if (!Directory.Exists(videoDir))
            {
                Directory.CreateDirectory(videoDir);
            }

            SessionState.SetBool(SessionKey, true);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                if (!SessionState.GetBool(SessionKey, false)) return;
                SessionState.SetBool(SessionKey, false);

                BeginRecordingAndDemo();
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                StopRecordingCleanup();
            }
        }

        private static void BeginRecordingAndDemo()
        {
            string videoDir = Path.Combine(Directory.GetCurrentDirectory(), "docs", "videos");
            if (!Directory.Exists(videoDir))
            {
                Directory.CreateDirectory(videoDir);
            }
            string outputPath = Path.Combine(videoDir, "gp12_13_demo.mp4");

            GameObject listenerObj = Camera.main != null ? Camera.main.gameObject : null;
            if (listenerObj == null)
            {
                AudioListener listener = Object.FindFirstObjectByType<AudioListener>();
                if (listener != null) listenerObj = listener.gameObject;
            }
            if (listenerObj != null)
            {
                activeAudioTap = listenerObj.AddComponent<GP12_13AudioTap>();
            }

            int sampleRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            audioChannels = (ushort)(AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2);

            var videoAttr = new VideoTrackAttributes
            {
                frameRate = new MediaRational(30, 1),
                width = 1280,
                height = 720,
                includeAlpha = false
            };
            var audioAttr = new AudioTrackAttributes
            {
                sampleRate = new MediaRational(sampleRate, 1),
                channelCount = audioChannels,
                language = "ja"
            };

            isDisposing = false;
            prevRunInBackground = Application.runInBackground;
            hasSavedRunInBackground = true;
            Application.runInBackground = true;
            prevTargetFrameRate = Application.targetFrameRate;
            hasSavedTargetFrameRate = true;
            Application.targetFrameRate = 30;
            mediaEncoder = new MediaEncoder(outputPath, videoAttr, audioAttr);

            GameObject directorGo = new GameObject("GP12_13DemoDirector_Auto");
            activeDirector = directorGo.AddComponent<GP12_13DemoDirector>();
            activeDirector.enableCapture = true;
            activeDirector.captureWidth = 1280;
            activeDirector.captureHeight = 720;
            activeDirector.captureFps = 30;
            activeDirector.audioTap = activeAudioTap;

            activeDirector.onFrameReady = tex =>
            {
                if (mediaEncoder != null && !isDisposing && tex != null)
                {
                    mediaEncoder.AddFrame(tex);
                }
            };

            activeDirector.onAudioReady = samples =>
            {
                if (mediaEncoder == null || isDisposing || samples == null) return;
                int ch = Mathf.Max(1, (int)audioChannels);
                int validLen = (samples.Length / ch) * ch;
                if (validLen <= 0) return;

                using (var na = new NativeArray<float>(validLen, Allocator.Temp))
                {
                    NativeArray<float>.Copy(samples, na, validLen);
                    mediaEncoder.AddSamples(na);
                }
            };

            EditorApplication.update += MonitorDemoCompletion;
            EditorApplication.QueuePlayerLoopUpdate();
            Debug.Log("[GP12_13VideoRecorder] Recording started (MediaEncoder) -> docs/videos/gp12_13_demo.mp4");
        }

        private static void MonitorDemoCompletion()
        {
            if (!EditorApplication.isPlaying)
            {
                StopRecordingCleanup();
                return;
            }

            if (activeDirector != null && activeDirector.IsFinished)
            {
                StopRecordingCleanup();
                EditorApplication.isPlaying = false;
                Debug.Log("[GP12_13VideoRecorder] Saved audio-video demo MP4 to: docs/videos/gp12_13_demo.mp4");
            }
            else if (EditorApplication.isPlaying && activeDirector != null)
            {
                // Keep GameView / PlayerLoop pumping even when the Editor window is unfocused.
                EditorApplication.QueuePlayerLoopUpdate();
            }
        }

        private static void StopRecordingCleanup()
        {
            EditorApplication.update -= MonitorDemoCompletion;
            isDisposing = true;

            if (activeDirector != null && activeAudioTap != null && mediaEncoder != null)
            {
                float[] tail = activeAudioTap.DrainSamples();
                int ch = Mathf.Max(1, (int)audioChannels);
                int validLen = (tail.Length / ch) * ch;
                if (validLen > 0)
                {
                    using (var na = new NativeArray<float>(validLen, Allocator.Temp))
                    {
                        NativeArray<float>.Copy(tail, na, validLen);
                        mediaEncoder.AddSamples(na);
                    }
                }
            }

            if (mediaEncoder != null)
            {
                mediaEncoder.Dispose();
                mediaEncoder = null;
            }

            if (activeAudioTap != null)
            {
                Object.DestroyImmediate(activeAudioTap);
                activeAudioTap = null;
            }

            activeDirector = null;

            if (hasSavedRunInBackground)
            {
                Application.runInBackground = prevRunInBackground;
                hasSavedRunInBackground = false;
            }
            if (hasSavedTargetFrameRate)
            {
                Application.targetFrameRate = prevTargetFrameRate;
                hasSavedTargetFrameRate = false;
            }
        }
    }
}
