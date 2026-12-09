using System;
using System.Collections;
using UnityEngine;
using RollaBallAfter.CameraSystem;
using RollaBallAfter.Lighting;

namespace RollaBallAfter.Demo
{
    /// <summary>
    /// GP12_13_StageShowcase シーン用の自動デモプレイ＆解説テロップ表示ディレクター。
    /// 録画ツール（GP12_13VideoRecorder）または手動 Play 時に各機能を順番に実演する。
    /// </summary>
    public class GP12_13DemoDirector : MonoBehaviour
    {
        public bool IsFinished { get; private set; }

        [Header("Video & Audio Capture Hooks (Optional)")]
        public bool enableCapture;
        public int captureWidth = 1280;
        public int captureHeight = 720;
        public int captureFps = 30;
        public GP12_13AudioTap audioTap;
        public Action<Texture2D> onFrameReady;
        public Action<float[]> onAudioReady;

        private PlayerController player;
        private Rigidbody playerRb;
        private CinemachineCameraRig cameraRig;
        private RaymarchingSpaceController spaceCtrl;

        private string chapterTitle = "";
        private string captionText = "";
        private string keyHint = "";

        private GUIStyle boxStyle;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle keyStyle;
        private Texture2D bgTex;
        private Font jpFont;

        private int origMaxAirJumps;
        private RenderTexture fixedRT;
        private Texture2D captureTex;

        private void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            playerRb = player != null ? player.GetComponent<Rigidbody>() : null;
            cameraRig = FindFirstObjectByType<CinemachineCameraRig>();
            spaceCtrl = FindFirstObjectByType<RaymarchingSpaceController>();

            if (player != null)
            {
                origMaxAirJumps = player.maxAirJumps;
                player.jumpEnable = true;
                player.jumpMode = PlayerController.JumpMode.Grounded;
                player.maxAirJumps = 1;
            }

            if (enableCapture)
            {
                StartCoroutine(CaptureLoop());
            }
            StartCoroutine(RunDemoRoutine());
        }

        private IEnumerator CaptureLoop()
        {
            fixedRT = new RenderTexture(captureWidth, captureHeight, 0, RenderTextureFormat.ARGB32);
            captureTex = new Texture2D(captureWidth, captureHeight, TextureFormat.RGBA32, false);

            float frameInterval = 1f / Mathf.Max(1, captureFps);
            float accum = 0f;

            while (!IsFinished)
            {
                yield return new WaitForEndOfFrame();
                if (IsFinished) break;

                accum += Time.unscaledDeltaTime;
                if (accum >= frameInterval)
                {
                    Texture2D raw = ScreenCapture.CaptureScreenshotAsTexture();
                    if (raw != null)
                    {
                        Graphics.Blit(raw, fixedRT);
                        RenderTexture prev = RenderTexture.active;
                        RenderTexture.active = fixedRT;
                        captureTex.ReadPixels(new Rect(0, 0, captureWidth, captureHeight), 0, 0);
                        captureTex.Apply(false);
                        RenderTexture.active = prev;
                        Destroy(raw);

                        int steps = 0;
                        while (accum >= frameInterval && steps < 3)
                        {
                            onFrameReady?.Invoke(captureTex);
                            accum -= frameInterval;
                            steps++;
                        }
                        if (accum >= frameInterval) accum = 0f;
                    }
                }

                if (audioTap != null)
                {
                    float[] samples = audioTap.DrainSamples();
                    if (samples != null && samples.Length > 0)
                    {
                        onAudioReady?.Invoke(samples);
                    }
                }
            }
        }

        private void SetBanner(string title, string caption, string keys)
        {
            chapterTitle = title;
            captionText = caption;
            keyHint = keys;
        }

        private IEnumerator RunDemoRoutine()
        {
            // Ch.1: ジャンプ噴射パーティクル（地面物理干渉）＋ 衝突速度連動 着地SE & リップルVFX
            if (cameraRig != null)
            {
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.StandardFollow);
            }
            SetBanner(
                "Chapter 1 / ジャンプ噴射パーティクル ＆ 衝突速度連動 着地SE・リップルVFX",
                "通常ジャンプ（シアン噴射＆地面反射）→ 2段ジャンプからの高速着地（3重衝撃波＆強着地SE）を比較",
                "[Space / 右クリック] ジャンプ"
            );
            yield return new WaitForSeconds(0.8f);

            if (player != null)
            {
                // 通常ジャンプ → 弱〜中着地
                player.TryJump();
                yield return new WaitForSeconds(1.8f);

                // 2段ジャンプ → 高所からの強着地
                player.TryJump();
                yield return new WaitForSeconds(0.38f);
                player.TryJump();
                yield return new WaitForSeconds(2.6f);
            }

            // Ch.2: Cinemachine 3 視点切り替え（1〜5番）
            SetBanner(
                "Chapter 2 / Cinemachine 3 カメラ視点切り替え",
                "2番(TopDown) → 1番(Standard) → 3番(Side) → 4番(WideChase) → 5番(FPS風フォロー) を順に切替",
                "[1〜5] 視点指定  [C] 順送り"
            );
            if (player != null) player.SetExternalMovement(0f, 0.35f);
            CinemachineCameraRig.CameraViewMode[] modes =
            {
                CinemachineCameraRig.CameraViewMode.TopDown,
                CinemachineCameraRig.CameraViewMode.StandardFollow,
                CinemachineCameraRig.CameraViewMode.SideView,
                CinemachineCameraRig.CameraViewMode.WideChase,
                CinemachineCameraRig.CameraViewMode.FirstPersonFollow
            };
            foreach (var mode in modes)
            {
                if (cameraRig != null) cameraRig.SetViewMode(mode);
                yield return new WaitForSeconds(1.15f);
            }
            if (player != null) player.SetExternalMovement(0f, 0f);

            // Ch.3: 屋根・洞窟での障害物回避（CinemachineDeoccluder）
            if (cameraRig != null)
            {
                cameraRig.deoccludeTopDown = true;
                cameraRig.obstacleAvoidance = CinemachineCameraRig.ObstacleAvoidanceMode.PullCameraForward;
                cameraRig.ApplyAllSettings();
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.TopDown);
            }
            SetBanner(
                "Chapter 3 / 屋根・洞窟での障害物回避（Deoccluder）",
                "TopDown視点のまま屋根(CameraTestRoof)や洞窟(CameraTestCave)に入ると、自動で天井の手前へ回避します",
                "CinemachineDeoccluder (IgnoreTag = Player)"
            );

            yield return SteerTo(new Vector3(-7.8f, 0.5f, -1.5f), 0.75f, 3.0f, 1.0f);
            yield return new WaitForSeconds(0.7f);
            yield return SteerTo(new Vector3(0f, 0.5f, -5.5f), 0.75f, 2.5f, 1.2f);
            yield return SteerTo(new Vector3(7.8f, 0.5f, -1.5f), 0.75f, 3.0f, 1.1f);
            yield return new WaitForSeconds(0.8f);

            // Ch.4: 振り子回避・隠し階段起動・MovingHead＆GodRay
            if (cameraRig != null)
            {
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.StandardFollow);
            }
            SetBanner(
                "Chapter 4 / 隠し階段・振り子ギミック ＆ MovingHead照明（GodRay）",
                "接触でせり出す隠し階段を登り、深度ソフトフェード付き GodRay を放つ MovingHead 群へ進みます",
                "HiddenStairs / PendulumGimmick / StageLightGroup"
            );

            yield return SteerTo(new Vector3(0f, 0.5f, 5.8f), 0.8f, 3.5f, 1.1f);
            yield return new WaitForSeconds(1.2f);
            yield return SteerTo(new Vector3(0f, 2.8f, 15.0f), 0.85f, 3.8f, 1.3f);

            // Ch.5: レイマーチング無限空間背景（7〜0キー）
            SetBanner(
                "Chapter 5 / レイマーチング無限空間背景（7・8・9・0キー）",
                "7:キューブ格子 → 8:サイバートンネル → 9:フラクタル空間 → 0:オーブグリッド をリアルタイム切替",
                "[7 / 8 / 9 / 0] 背景パターン切替"
            );
            RaymarchingSpaceController.SpacePattern[] patterns =
            {
                RaymarchingSpaceController.SpacePattern.InfiniteCubeLattice,
                RaymarchingSpaceController.SpacePattern.CyberTunnelRings,
                RaymarchingSpaceController.SpacePattern.FractalFoldSpace,
                RaymarchingSpaceController.SpacePattern.InfiniteOrbGrid
            };
            for (int i = 0; i < patterns.Length; i++)
            {
                if (spaceCtrl != null) spaceCtrl.SetPattern(patterns[i]);
                if (i == 2 && player != null) player.TryJump();
                yield return new WaitForSeconds(1.25f);
            }

            if (player != null) player.SetExternalMovement(0f, 0f);
            IsFinished = true;
        }

        private IEnumerator SteerTo(Vector3 targetPos, float moveScale, float maxDuration, float stopRadius)
        {
            if (player == null) yield break;

            float elapsed = 0f;
            while (elapsed < maxDuration)
            {
                Vector3 toTarget = targetPos - player.transform.position;
                toTarget.y = 0f;
                if (toTarget.magnitude <= stopRadius) break;

                Vector3 dir = toTarget.normalized;
                player.SetExternalMovement(dir.x * moveScale, dir.z * moveScale);
                elapsed += Time.deltaTime;
                yield return null;
            }
            player.SetExternalMovement(0f, 0f);

            if (playerRb != null)
            {
                Vector3 v = playerRb.linearVelocity;
                playerRb.linearVelocity = new Vector3(v.x * 0.3f, v.y, v.z * 0.3f);
            }
        }

        private void EnsureGuiStyles()
        {
            if (jpFont == null)
            {
                jpFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Yu Gothic UI", "Meiryo UI", "Meiryo", "MS Gothic" },
                    22
                );
            }
            if (bgTex == null)
            {
                bgTex = new Texture2D(1, 1);
                bgTex.SetPixel(0, 0, new Color(0.05f, 0.08f, 0.14f, 0.84f));
                bgTex.Apply();
            }
            if (boxStyle == null)
            {
                boxStyle = new GUIStyle(GUI.skin.box);
                boxStyle.normal.background = bgTex;
                boxStyle.padding = new RectOffset(20, 20, 12, 12);
            }
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label)
                {
                    font = jpFont,
                    fontSize = 22,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true
                };
                titleStyle.normal.textColor = new Color(0.35f, 0.92f, 1.0f);
            }
            if (bodyStyle == null)
            {
                bodyStyle = new GUIStyle(GUI.skin.label)
                {
                    font = jpFont,
                    fontSize = 17,
                    wordWrap = true
                };
                bodyStyle.normal.textColor = Color.white;
            }
            if (keyStyle == null)
            {
                keyStyle = new GUIStyle(GUI.skin.label)
                {
                    font = jpFont,
                    fontSize = 15,
                    alignment = TextAnchor.MiddleRight
                };
                keyStyle.normal.textColor = new Color(1.0f, 0.82f, 0.35f);
            }
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(chapterTitle)) return;

            EnsureGuiStyles();

            float margin = 24f;
            float boxWidth = Mathf.Min(Screen.width - margin * 2f, 1120f);
            float boxHeight = 96f;
            float x = (Screen.width - boxWidth) * 0.5f;
            float y = Screen.height - boxHeight - 20f;

            GUI.Box(new Rect(x, y, boxWidth, boxHeight), GUIContent.none, boxStyle);
            GUI.Label(new Rect(x + 18f, y + 10f, boxWidth - 340f, 32f), chapterTitle, titleStyle);
            GUI.Label(new Rect(x + boxWidth - 330f, y + 12f, 312f, 28f), keyHint, keyStyle);
            GUI.Label(new Rect(x + 18f, y + 44f, boxWidth - 36f, 44f), captionText, bodyStyle);
        }

        private void OnDestroy()
        {
            if (player != null)
            {
                player.SetExternalMovement(0f, 0f);
                player.maxAirJumps = origMaxAirJumps;
            }
            if (bgTex != null)
            {
                Destroy(bgTex);
            }
            if (fixedRT != null)
            {
                fixedRT.Release();
                Destroy(fixedRT);
            }
            if (captureTex != null)
            {
                Destroy(captureTex);
            }
        }
    }
}
