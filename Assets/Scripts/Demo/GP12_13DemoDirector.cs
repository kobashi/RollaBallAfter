using System;
using System.Collections;
using UnityEngine;
using MarbleGimmicks;
using RollaBallAfter.CameraSystem;
using RollaBallAfter.Lighting;

namespace RollaBallAfter.Demo
{
    /// <summary>
    /// GP12_13_StageShowcase シーン用の自動デモプレイ＆解説テロップ表示ディレクター。
    /// PD速度制御と自動ブレーキによりステージ外への落下を防ぎ、字幕の閲覧時間と
    /// 各機能間の「間」を確保しながら全機能を順番に丁寧に実演する。
    /// </summary>
    public class GP12_13DemoDirector : MonoBehaviour
    {
        public bool IsFinished { get; private set; }
        public int CapturedFrames { get; private set; }
        public int RenderedTicks { get; private set; }
        public float RecentFps { get; private set; }
        public bool HasNonBlackFrame { get; private set; }
        public string CurrentChapter => chapterTitle;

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
        private HiddenStairs hiddenStairs;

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
        private float origJumpPower;
        private float origStairAutoResetDelay;
        private RenderTexture fixedRT;
        private Texture2D captureTex;

        private void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            playerRb = player != null ? player.GetComponent<Rigidbody>() : null;
            cameraRig = FindFirstObjectByType<CinemachineCameraRig>();
            spaceCtrl = FindFirstObjectByType<RaymarchingSpaceController>();
            hiddenStairs = FindFirstObjectByType<HiddenStairs>();

            if (player != null)
            {
                origMaxAirJumps = player.maxAirJumps;
                origJumpPower = player.jumpPower;
                player.jumpEnable = true;
                player.jumpMode = PlayerController.JumpMode.Grounded;
                player.maxAirJumps = 1;
            }

            if (hiddenStairs != null)
            {
                origStairAutoResetDelay = hiddenStairs.autoResetDelay;
                hiddenStairs.autoResetDelay = 60f;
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

            float captureStartUnscaled = Time.unscaledTime;

            while (!IsFinished)
            {
                yield return new WaitForEndOfFrame();
                if (IsFinished) break;

                RenderedTicks++;
                float instFps = 1f / Mathf.Max(0.001f, Time.unscaledDeltaTime);
                RecentFps = RecentFps <= 0f ? instFps : Mathf.Lerp(RecentFps, instFps, 0.2f);

                int desiredFrames = Mathf.FloorToInt((Time.unscaledTime - captureStartUnscaled) * captureFps) + 1;
                int framesToEmit = Mathf.Clamp(desiredFrames - CapturedFrames, 0, 15);
                if (framesToEmit > 0)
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

                        for (int i = 0; i < framesToEmit; i++)
                        {
                            onFrameReady?.Invoke(captureTex);
                            CapturedFrames++;
                        }
                        if (!HasNonBlackFrame && CapturedFrames >= 5)
                        {
                            float[] grid = { 0.25f, 0.5f, 0.75f };
                            for (int gx = 0; gx < grid.Length && !HasNonBlackFrame; gx++)
                            {
                                for (int gy = 0; gy < grid.Length && !HasNonBlackFrame; gy++)
                                {
                                    Color c = captureTex.GetPixel(
                                        Mathf.Clamp((int)(captureWidth * grid[gx]), 0, captureWidth - 1),
                                        Mathf.Clamp((int)(captureHeight * grid[gy]), 0, captureHeight - 1)
                                    );
                                    if (c.r + c.g + c.b > 0.05f)
                                    {
                                        HasNonBlackFrame = true;
                                    }
                                }
                            }
                        }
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
            Debug.Log($"[GP12_13DemoDirector] {title}");
        }

        private IEnumerator RunDemoRoutine()
        {
            // Intro
            if (cameraRig != null)
            {
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.TopDown);
            }
            SetBanner(
                "RollaBallAfter / GP12・GP13 発展機能 プレイ解説",
                "ジャンプ拡張・効果音＆VFX・Cinemachineカメラ・ギミック・ステージ照明・レイマーチング背景を順に紹介します。",
                "GP12_13_StageShowcase"
            );
            yield return new WaitForSeconds(3.5f);

            // =================================================================
            // Chapter 1: ジャンプ噴射パーティクル ＆ 衝突速度連動 着地SE・リップルVFX
            // =================================================================
            if (cameraRig != null)
            {
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.WideChase);
            }
            SetBanner(
                "Chapter 1-1 / ジャンプ噴射パーティクル（地面との物理干渉）",
                "ワールド下向きにシアン粒子を噴射。粒子が床面にぶつかって跳ね返り、軽めの通常着地音と波紋が出ます。",
                "[Space / 右クリック] ジャンプ"
            );
            yield return new WaitForSeconds(2.5f);

            if (player != null)
            {
                player.TryJump();
                yield return new WaitForSeconds(3.0f);
            }

            SetBanner(
                "Chapter 1-2 / 2段ジャンプ ＆ 衝突速度連動の着地SE・リップルVFX",
                "空中で再ジャンプ（オレンジ噴射）して高所から着地すると、速度に応じて3重の強い衝撃波と重めの着地音に変化します。",
                "高所着地：3重リップル＋強着地SE"
            );
            yield return new WaitForSeconds(2.5f);

            if (player != null)
            {
                player.TryJump();
                yield return new WaitForSeconds(0.38f);
                player.TryJump();
                yield return new WaitForSeconds(3.5f);
            }

            yield return new WaitForSeconds(1.8f);

            // =================================================================
            // Chapter 2: Cinemachine 3 カメラ 5視点切り替え
            // =================================================================
            if (cameraRig != null)
            {
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.TopDown);
            }
            SetBanner(
                "Chapter 2-1 / Cinemachine 3：2番 TopDown（デフォルト視点）",
                "ステージ全体を上から見下ろす Roll a Ball 標準のプレイ視点です（1〜5キーまたはCキーで切替可能）。",
                "[2] TopDown（デフォルト）"
            );
            yield return new WaitForSeconds(3.0f);

            if (cameraRig != null)
            {
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.StandardFollow);
            }
            SetBanner(
                "Chapter 2-2 / Cinemachine 3：1番 StandardFollow（ステージ俯瞰）",
                "斜め後方からステージの奥行きやギミック全体を見渡しやすい標準フォロー視点です。",
                "[1] StandardFollow"
            );
            yield return new WaitForSeconds(3.0f);

            if (cameraRig != null)
            {
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.SideView);
            }
            SetBanner(
                "Chapter 2-3 / Cinemachine 3：3番 SideView（横視点）",
                "真横からボールの高さ・ジャンプ軌道・階段の段差を確認できるサイドビュー視点です。",
                "[3] SideView"
            );
            yield return new WaitForSeconds(3.0f);

            if (cameraRig != null)
            {
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.WideChase);
            }
            SetBanner(
                "Chapter 2-4 / Cinemachine 3：4番 WideChase（後方チェイス）",
                "低い角度からボールと前方の障害物を追う、障害物回避の挙動が見やすいチェイス視点です。",
                "[4] WideChase"
            );
            yield return new WaitForSeconds(3.0f);

            if (cameraRig != null)
            {
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.FirstPersonFollow);
            }
            SetBanner(
                "Chapter 2-5 / Cinemachine 3：5番 FirstPersonFollow（Person風視点）",
                "ボールのすぐ後ろから前方を臨む臨場感ある視点。操作方法（WASD）はそのままで直感的に操縦できます。",
                "[5] FirstPersonFollow"
            );
            yield return SteerTo(new Vector3(0f, 0.5f, -4.5f), 2.8f, 2.2f, 0.35f);
            yield return BrakeToStop(0.6f);
            yield return SteerTo(new Vector3(0f, 0.5f, -6.2f), 2.8f, 2.2f, 0.35f);
            yield return BrakeToStop(0.7f);
            yield return new WaitForSeconds(1.8f);

            // =================================================================
            // Chapter 3: 障害物回避（低い屋根・遮蔽壁・洞窟トンネルを1つずつ）
            // =================================================================
            // 3-1: 低い屋根（CameraTestRoof）
            if (cameraRig != null)
            {
                cameraRig.deoccludeTopDown = true;
                cameraRig.obstacleAvoidance = CinemachineCameraRig.ObstacleAvoidanceMode.PullCameraForward;
                cameraRig.ApplyAllSettings();
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.TopDown);
            }
            SetBanner(
                "Chapter 3-1 / 障害物回避：低い屋根の下（CameraTestRoof）",
                "TopDown視点のまま屋根の下へ入ると、CinemachineDeoccluder が屋根に遮られないようカメラを自動手前寄せします。",
                "Deoccluder (deoccludeTopDown = ON)"
            );
            yield return new WaitForSeconds(2.5f);

            yield return SteerTo(new Vector3(-8.0f, 0.5f, -6.5f), 4.8f, 4.0f, 0.7f);
            yield return SteerTo(new Vector3(-8.0f, 0.5f, -1.5f), 3.4f, 4.0f, 0.6f);
            yield return BrakeToStop(0.8f);
            yield return new WaitForSeconds(3.2f);
            yield return SteerTo(new Vector3(-8.0f, 0.5f, -6.5f), 4.5f, 3.5f, 0.7f);
            yield return SteerTo(new Vector3(0.0f, 0.5f, -6.5f), 5.0f, 4.0f, 0.7f);
            yield return BrakeToStop(0.7f);
            yield return new WaitForSeconds(1.5f);

            // 3-2: 遮蔽壁（CameraObstacleWall）
            if (cameraRig != null)
            {
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.WideChase);
            }
            SetBanner(
                "Chapter 3-2 / 障害物回避：遮蔽壁の裏側（CameraObstacleWall）",
                "後方チェイス視点で壁の裏へ回り込むと、カメラが壁にめり込まず手前側へスライドしてプレイヤーを映し続けます。",
                "PullCameraForward (IgnoreTag = Player)"
            );
            yield return new WaitForSeconds(2.5f);

            yield return SteerTo(new Vector3(3.6f, 0.5f, -5.5f), 4.5f, 3.0f, 0.6f);
            yield return SteerTo(new Vector3(3.6f, 0.5f, -0.5f), 4.5f, 3.0f, 0.6f);
            yield return SteerTo(new Vector3(0.0f, 0.5f, -0.5f), 3.6f, 3.0f, 0.55f);
            yield return BrakeToStop(0.8f);
            yield return new WaitForSeconds(3.2f);
            yield return SteerTo(new Vector3(3.6f, 0.5f, -0.5f), 4.5f, 3.0f, 0.6f);
            yield return SteerTo(new Vector3(3.6f, 0.5f, -6.5f), 4.5f, 3.5f, 0.6f);
            yield return BrakeToStop(0.7f);
            yield return new WaitForSeconds(1.5f);

            // 3-3: 洞窟トンネル（CameraTestCave）
            if (cameraRig != null)
            {
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.TopDown);
            }
            SetBanner(
                "Chapter 3-3 / 障害物回避：洞窟トンネルの通過（CameraTestCave）",
                "正面入口から洞窟へ進入すると、天井と梁を回避してカメラがトンネル内部へ潜り込み、内部照明に照らされたボールを追跡します。",
                "CameraTestCave（入口→内部→出口）"
            );
            yield return new WaitForSeconds(2.5f);

            yield return SteerTo(new Vector3(8.0f, 0.5f, -6.5f), 4.0f, 4.0f, 0.55f);
            yield return BrakeToStop(0.6f);
            yield return SteerTo(new Vector3(8.0f, 0.5f, -0.5f), 3.0f, 4.5f, 0.55f);
            yield return BrakeToStop(0.8f);
            yield return new WaitForSeconds(2.8f);
            yield return SteerTo(new Vector3(8.0f, 0.5f, 5.5f), 3.4f, 4.5f, 0.6f);
            yield return BrakeToStop(0.7f);
            yield return new WaitForSeconds(1.8f);

            // =================================================================
            // Chapter 4: 振り子 ＆ 隠し階段（ジャンプ登坂）＆ MovingHead照明
            // =================================================================
            if (cameraRig != null)
            {
                cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.StandardFollow);
            }
            SetBanner(
                "Chapter 4-1 / 振り子ギミック（PendulumGimmick）",
                "KinematicSwing / PhysicsHingeJoint の切替に対応した振り子が通路を往復しています。タイミングを見て脇を通り抜けます。",
                "PendulumGimmick"
            );
            yield return SteerTo(new Vector3(3.8f, 0.5f, 5.5f), 4.5f, 4.0f, 0.65f);
            yield return BrakeToStop(0.8f);
            yield return new WaitForSeconds(3.0f);

            SetBanner(
                "Chapter 4-2 / 隠し階段の起動（HiddenStairs）",
                "トリガー範囲へ進入すると、各段が時間差で順番にせり出して上段ステージへのルートが開通します。",
                "HiddenStairs（OnPlayerCollision）"
            );
            yield return SteerTo(new Vector3(0.0f, 0.5f, 5.8f), 3.6f, 3.5f, 0.55f);
            yield return BrakeToStop(0.8f);
            yield return new WaitForSeconds(3.8f);

            SetBanner(
                "Chapter 4-3 / ジャンプで隠し階段を登る",
                "せり出した隠し階段を小刻みなジャンプで1段ずつ登り、上段ステージ（UpperPlatform）へ上がります。",
                "[Space] ジャンプ登坂"
            );
            yield return new WaitForSeconds(2.0f);
            yield return ClimbHiddenStairsRoutine();

            SetBanner(
                "Chapter 4-4 / MovingHead 照明グループ ＆ GodRay（深度ソフトフェード）",
                "上段ステージ奥の4灯が位相差をつけて首振り・虹色発光。URP Depth Texture によりビームの床切断面を滑らかにぼかしています。",
                "StageLightGroup / VolumetricGodRay"
            );
            yield return new WaitForSeconds(4.0f);
            yield return new WaitForSeconds(1.8f);

            // =================================================================
            // Chapter 5: レイマーチング無限空間背景（7・8・9・0キー）
            // =================================================================
            SetBanner(
                "Chapter 5-1 / レイマーチング無限空間背景（7番：キューブ格子）",
                "Skybox シェーダーで無限に続く 3D 格子＋回転コア＋ビームを描画しています（7・8・9・0キーでリアルタイム切替）。",
                "[7] InfiniteCubeLattice"
            );
            if (spaceCtrl != null) spaceCtrl.SetPattern(RaymarchingSpaceController.SpacePattern.InfiniteCubeLattice);
            yield return new WaitForSeconds(3.2f);

            SetBanner(
                "Chapter 5-2 / レイマーチング無限空間背景（8番：サイバートンネル）",
                "前方に流れ続ける光のリングとガイドレールで構成されたトンネル空間です。",
                "[8] CyberTunnelRings"
            );
            if (spaceCtrl != null) spaceCtrl.SetPattern(RaymarchingSpaceController.SpacePattern.CyberTunnelRings);
            yield return new WaitForSeconds(3.2f);

            SetBanner(
                "Chapter 5-3 / レイマーチング無限空間背景（9番：フラクタル空間）",
                "空間の折りたたみ（KIFS）による幾何学的な無限構造体空間です。",
                "[9] FractalFoldSpace"
            );
            if (spaceCtrl != null) spaceCtrl.SetPattern(RaymarchingSpaceController.SpacePattern.FractalFoldSpace);
            if (player != null) player.TryJump();
            yield return new WaitForSeconds(3.5f);

            SetBanner(
                "Chapter 5-4 / レイマーチング無限空間背景（0番：オーブグリッド）",
                "脈動する光の球体とクロスビームが無限に並ぶ宇宙空間パターンです。",
                "[0] InfiniteOrbGrid"
            );
            if (spaceCtrl != null) spaceCtrl.SetPattern(RaymarchingSpaceController.SpacePattern.InfiniteOrbGrid);
            yield return new WaitForSeconds(3.5f);

            SetBanner(
                "解説デモ終了 / GP12・GP13 発展機能まとめ",
                "各機能の詳細は docs/GP12_13_Manual.md および docs/CustomGame_Integration_Guide.md を参照してください。",
                "Thanks for watching!"
            );
            yield return new WaitForSeconds(2.5f);

            if (player != null) player.SetExternalMovement(0f, 0f);
            IsFinished = true;
        }

        private IEnumerator SteerTo(Vector3 targetPos, float maxSpeed, float maxDuration, float stopRadius)
        {
            if (player == null) yield break;

            float elapsed = 0f;
            while (elapsed < maxDuration)
            {
                if (player.transform.position.y < -1.5f)
                {
                    RecoverPlayer(new Vector3(targetPos.x, 0.6f, Mathf.Clamp(targetPos.z, -8f, 8f)));
                    yield break;
                }

                Vector3 toTarget = targetPos - player.transform.position;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;
                if (dist <= stopRadius) break;

                Vector3 curVel = playerRb != null ? playerRb.linearVelocity : Vector3.zero;
                curVel.y = 0f;
                if (playerRb != null && curVel.magnitude > maxSpeed + 0.4f)
                {
                    Vector3 clamped = curVel.normalized * (maxSpeed + 0.4f);
                    playerRb.linearVelocity = new Vector3(clamped.x, playerRb.linearVelocity.y, clamped.z);
                    curVel = clamped;
                }

                Vector3 desiredVel = toTarget.normalized * Mathf.Min(maxSpeed, dist * 1.6f);
                Vector3 accel = (desiredVel - curVel) * 2.4f;
                player.SetExternalMovement(Mathf.Clamp(accel.x, -1f, 1f), Mathf.Clamp(accel.z, -1f, 1f));

                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
            }
            player.SetExternalMovement(0f, 0f);
        }

        private IEnumerator BrakeToStop(float duration = 0.7f)
        {
            if (player == null || playerRb == null) yield break;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                Vector3 curVel = playerRb.linearVelocity;
                curVel.y = 0f;
                if (curVel.magnitude < 0.12f) break;

                Vector3 brake = -curVel * 2.4f;
                player.SetExternalMovement(Mathf.Clamp(brake.x, -1f, 1f), Mathf.Clamp(brake.z, -1f, 1f));
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
            }
            player.SetExternalMovement(0f, 0f);
            Vector3 endVel = playerRb.linearVelocity;
            endVel.y = 0f;
            if (endVel.magnitude < 0.35f)
            {
                playerRb.linearVelocity = new Vector3(0f, playerRb.linearVelocity.y, 0f);
            }
        }

        private IEnumerator ClimbHiddenStairsRoutine()
        {
            if (player == null) yield break;

            float savedJump = player.jumpPower;
            player.jumpPower = 5.0f;

            float elapsed = 0f;
            float lastJumpTime = -10f;

            while (elapsed < 14.0f)
            {
                Vector3 pos = player.transform.position;
                if (pos.y < -1.5f)
                {
                    RecoverPlayer(new Vector3(0f, 3.2f, 16.0f));
                    break;
                }

                if (pos.y >= 3.10f && pos.z >= 14.8f)
                {
                    break;
                }

                Vector3 curVel = playerRb != null ? playerRb.linearVelocity : Vector3.zero;
                Vector3 horizVel = new Vector3(curVel.x, 0f, curVel.z);
                if (playerRb != null && horizVel.magnitude > 3.2f)
                {
                    Vector3 clamped = horizVel.normalized * 3.2f;
                    playerRb.linearVelocity = new Vector3(clamped.x, curVel.y, clamped.z);
                    curVel = playerRb.linearVelocity;
                }
                float targetVelX = Mathf.Clamp(-pos.x * 3.0f, -2.0f, 2.0f);
                float targetVelZ = pos.z < 14.5f ? 2.6f : 2.0f;

                float cmdX = Mathf.Clamp((targetVelX - curVel.x) * 2.4f, -1f, 1f);
                float cmdZ = Mathf.Clamp((targetVelZ - curVel.z) * 2.4f, -1f, 1f);
                player.SetExternalMovement(cmdX, cmdZ);

                if (pos.z >= 6.4f && pos.z < 14.6f && Time.time - lastJumpTime >= 0.38f && player.CheckGrounded())
                {
                    player.TryJump();
                    lastJumpTime = Time.time;
                }

                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
            }

            Debug.Log($"[GP12_13DemoDirector] ClimbHiddenStairs ended at pos={player.transform.position:F2}, elapsed={elapsed:F1}s");
            player.jumpPower = savedJump;
            yield return SteerTo(new Vector3(0f, 3.3f, 16.5f), 2.5f, 3.0f, 0.7f);
            yield return BrakeToStop(0.8f);
        }

        private void RecoverPlayer(Vector3 safePos)
        {
            if (player == null) return;
            Debug.LogWarning($"[GP12_13DemoDirector] RecoverPlayer triggered -> {safePos:F2}");
            player.transform.position = safePos;
            if (playerRb != null)
            {
                playerRb.linearVelocity = Vector3.zero;
                playerRb.angularVelocity = Vector3.zero;
            }
            player.SetExternalMovement(0f, 0f);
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
                player.jumpPower = origJumpPower;
            }
            if (hiddenStairs != null)
            {
                hiddenStairs.autoResetDelay = origStairAutoResetDelay;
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
