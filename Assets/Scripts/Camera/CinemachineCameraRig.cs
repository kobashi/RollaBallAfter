using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RollaBallAfter.CameraSystem
{
    /// <summary>
    /// Cinemachine 3 を用いて「視点切り替え」「追随方式」「障害物回避（Deoccluder）」を
    /// Inspector から切り替えて学習・実験できるカメラリグ。
    /// デフォルトは2番（TopDown）。1〜5キーまたはCキーで視点切り替え可能。
    /// </summary>
    [DefaultExecutionOrder(-200)]
    [ExecuteAlways]
    public class CinemachineCameraRig : MonoBehaviour
    {
        public enum CameraViewMode
        {
            StandardFollow = 0,     // 1番: ステージ俯瞰フォロー
            TopDown = 1,            // 2番: トップダウン（デフォルト）
            SideView = 2,           // 3番: サイドビュー
            WideChase = 3,          // 4番: 広角チェイス（障害物回避確認用）
            FirstPersonFollow = 4   // 5番: FPS/Person風フォロー視点
        }

        public enum FollowStyle
        {
            Instant,
            SmoothDamped,
            LockYAxis,
            StepYAxis
        }

        public enum ObstacleAvoidanceMode
        {
            None,
            PullCameraForward,
            PreserveCameraHeight
        }

        [Header("Target & Brain")]
        public Transform playerTarget;
        public CinemachineBrain brain;
        public bool autoEnableTargetInterpolation = true;
        [Min(0f)]
        public float blendDuration = 0.75f;

        [Header("1. 視点切り替え (Viewpoint / Default = 2: TopDown)")]
        public CameraViewMode viewMode = CameraViewMode.TopDown;
        public bool enableKeyboardSwitch = true;

        [Header("Camera Offsets (Inspector調整用)")]
        public Vector3 standardFollowOffset = new Vector3(0f, 12f, -16f);
        public Vector3 topDownOffset = new Vector3(0f, 20f, -5f);
        public Vector3 sideViewOffset = new Vector3(22f, 9f, 0f);
        public Vector3 wideChaseOffset = new Vector3(0f, 6f, -13f);
        public Vector3 firstPersonFollowOffset = new Vector3(0f, 1.15f, -2.6f);
        public Vector3 firstPersonLookOffset = new Vector3(0f, 0.75f, 4.0f);

        [Header("2. 追随方法 (Follow Style)")]
        public FollowStyle followStyle = FollowStyle.SmoothDamped;
        public Vector3 smoothDamping = new Vector3(0.4f, 0.5f, 0.4f);
        [Min(0.5f)]
        public float stepHeightY = 3.0f;
        public bool smoothStepY = true;
        public float stepYSmoothSpeed = 6.0f;

        [Header("3. 障害物回避 (Obstacle Avoidance / Deoccluder)")]
        public ObstacleAvoidanceMode obstacleAvoidance = ObstacleAvoidanceMode.PullCameraForward;
        public bool deoccludeTopDown = true;
        public LayerMask obstacleLayers = ~0;
        public string ignoreTag = "Player";
        [Range(0.5f, 3.0f)]
        public float minimumDistanceFromTarget = 0.9f;
        [Range(0.1f, 1.5f)]
        public float cameraRadius = 0.35f;
        [Range(0f, 5f)]
        public float deoccluderDamping = 0.3f;
        [Range(0f, 1f)]
        public float deoccluderSmoothingTime = 0.1f;

        [Header("Virtual Cameras")]
        public CinemachineCamera standardFollowCam;
        public CinemachineCamera topDownCam;
        public CinemachineCamera sideViewCam;
        public CinemachineCamera closeChaseCam;
        public CinemachineCamera firstPersonFollowCam;

        [Header("Internal Proxy")]
        [SerializeField] private Transform followProxy;

        private float initialPlayerY;
        private float currentProxyY;
        private bool hasInitializedY;

        private void OnEnable()
        {
            ResolveReferences();
            ApplyAllSettings();
        }

        private void OnValidate()
        {
            ResolveReferences();
            ApplyAllSettings();
        }

        private void Start()
        {
            if (Application.isPlaying)
            {
                ResolveReferences();
                if (playerTarget != null)
                {
                    initialPlayerY = playerTarget.position.y;
                    currentProxyY = initialPlayerY;
                    hasInitializedY = true;
                }
                ApplyAllSettings();
            }
        }

        private void LateUpdate()
        {
            if (Application.isPlaying && enableKeyboardSwitch && Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame) SetViewMode(CameraViewMode.StandardFollow);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame) SetViewMode(CameraViewMode.TopDown);
                else if (Keyboard.current.digit3Key.wasPressedThisFrame) SetViewMode(CameraViewMode.SideView);
                else if (Keyboard.current.digit4Key.wasPressedThisFrame) SetViewMode(CameraViewMode.WideChase);
                else if (Keyboard.current.digit5Key.wasPressedThisFrame) SetViewMode(CameraViewMode.FirstPersonFollow);
                else if (Keyboard.current.cKey.wasPressedThisFrame) CycleViewMode();
            }

            UpdateFollowProxy();
        }

        public void SetViewMode(CameraViewMode mode)
        {
            viewMode = mode;
            ApplyViewpointPriorities();
        }

        public void CycleViewMode()
        {
            int next = ((int)viewMode + 1) % 5;
            SetViewMode((CameraViewMode)next);
        }

        private void ResolveReferences()
        {
            if (playerTarget == null)
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null)
                {
                    playerTarget = playerObj.transform;
                }
            }

            if (brain == null && Camera.main != null)
            {
                brain = Camera.main.GetComponent<CinemachineBrain>();
            }

            if (followProxy == null)
            {
                Transform existing = transform.Find("FollowTargetProxy");
                if (existing != null)
                {
                    followProxy = existing;
                }
                else
                {
                    GameObject proxyObj = new GameObject("FollowTargetProxy");
                    proxyObj.transform.SetParent(transform, false);
                    followProxy = proxyObj.transform;
                }
            }
        }

        private void UpdateFollowProxy()
        {
            if (playerTarget == null || followProxy == null) return;

            Vector3 pPos = playerTarget.position;
            if (!hasInitializedY)
            {
                initialPlayerY = pPos.y;
                currentProxyY = initialPlayerY;
                hasInitializedY = true;
            }

            float targetY = pPos.y;
            if (followStyle == FollowStyle.LockYAxis)
            {
                targetY = initialPlayerY;
            }
            else if (followStyle == FollowStyle.StepYAxis)
            {
                float deltaY = pPos.y - initialPlayerY;
                float stepIndex = Mathf.Sign(deltaY) * Mathf.Floor(Mathf.Abs(deltaY) / Mathf.Max(0.1f, stepHeightY));
                targetY = initialPlayerY + stepIndex * stepHeightY;
            }

            if (Application.isPlaying && followStyle == FollowStyle.StepYAxis && smoothStepY)
            {
                currentProxyY = Mathf.Lerp(currentProxyY, targetY, Time.deltaTime * stepYSmoothSpeed);
            }
            else
            {
                currentProxyY = targetY;
            }

            followProxy.position = new Vector3(pPos.x, currentProxyY, pPos.z);
        }

        public void ApplyAllSettings()
        {
            if (brain != null)
            {
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
                brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;
                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blendDuration);
            }

            if (autoEnableTargetInterpolation && playerTarget != null)
            {
                Rigidbody rb = playerTarget.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                }
            }

            UpdateFollowProxy();
            ApplyTargets();
            ApplyOffsets();
            ApplyViewpointPriorities();
            ApplyFollowSettings();
            ApplyDeoccluderSettings();
        }

        private void ApplyTargets()
        {
            Transform tracking = followProxy != null ? followProxy : playerTarget;
            Transform lookAt = followProxy != null ? followProxy : playerTarget;

            SetCamTargets(standardFollowCam, tracking, lookAt);
            SetCamTargets(topDownCam, tracking, lookAt);
            SetCamTargets(sideViewCam, tracking, lookAt);
            SetCamTargets(closeChaseCam, tracking, lookAt);
            SetCamTargets(firstPersonFollowCam, tracking, lookAt);
        }

        private static void SetCamTargets(CinemachineCamera cam, Transform follow, Transform lookAt)
        {
            if (cam == null) return;
            cam.Target.TrackingTarget = follow;
            cam.Target.LookAtTarget = lookAt;
        }

        private void ApplyOffsets()
        {
            SetFollowOffset(standardFollowCam, standardFollowOffset);
            SetFollowOffset(topDownCam, topDownOffset);
            SetFollowOffset(sideViewCam, sideViewOffset);
            SetFollowOffset(closeChaseCam, wideChaseOffset);
            SetFollowOffset(firstPersonFollowCam, firstPersonFollowOffset);

            if (firstPersonFollowCam != null)
            {
                CinemachineRotationComposer composer = firstPersonFollowCam.GetComponent<CinemachineRotationComposer>();
                if (composer != null)
                {
                    composer.TargetOffset = firstPersonLookOffset;
                }
            }
        }

        private static void SetFollowOffset(CinemachineCamera cam, Vector3 offset)
        {
            if (cam == null) return;
            CinemachineFollow follow = cam.GetComponent<CinemachineFollow>();
            if (follow != null)
            {
                follow.FollowOffset = offset;
            }
        }

        private void ApplyViewpointPriorities()
        {
            SetPriority(standardFollowCam, viewMode == CameraViewMode.StandardFollow ? 20 : 10);
            SetPriority(topDownCam, viewMode == CameraViewMode.TopDown ? 20 : 10);
            SetPriority(sideViewCam, viewMode == CameraViewMode.SideView ? 20 : 10);
            SetPriority(closeChaseCam, viewMode == CameraViewMode.WideChase ? 20 : 10);
            SetPriority(firstPersonFollowCam, viewMode == CameraViewMode.FirstPersonFollow ? 20 : 10);
        }

        private static void SetPriority(CinemachineCamera cam, int priority)
        {
            if (cam != null)
            {
                cam.Priority.Value = priority;
            }
        }

        private void ApplyFollowSettings()
        {
            Vector3 damping = followStyle == FollowStyle.Instant ? Vector3.zero : smoothDamping;
            ApplyDamping(standardFollowCam, damping);
            ApplyDamping(topDownCam, damping);
            ApplyDamping(sideViewCam, damping);
            ApplyDamping(closeChaseCam, damping);

            // FPSフォローは操作感を損なわないよう軽めのダンピングにする
            Vector3 fpsDamping = followStyle == FollowStyle.Instant ? Vector3.zero : damping * 0.35f;
            ApplyDamping(firstPersonFollowCam, fpsDamping);
        }

        private static void ApplyDamping(CinemachineCamera cam, Vector3 damping)
        {
            if (cam == null) return;
            CinemachineFollow follow = cam.GetComponent<CinemachineFollow>();
            if (follow != null)
            {
                follow.TrackerSettings.PositionDamping = damping;
            }
        }

        private void ApplyDeoccluderSettings()
        {
            ApplyDeoccluder(standardFollowCam);
            ApplyDeoccluder(topDownCam, deoccludeTopDown);
            ApplyDeoccluder(sideViewCam);
            ApplyDeoccluder(closeChaseCam);
            ApplyDeoccluder(firstPersonFollowCam);
        }

        private void ApplyDeoccluder(CinemachineCamera cam, bool allowAvoidance = true)
        {
            if (cam == null) return;
            CinemachineDeoccluder deoccluder = cam.GetComponent<CinemachineDeoccluder>();
            if (deoccluder == null) return;

            bool enabledAvoidance = allowAvoidance && obstacleAvoidance != ObstacleAvoidanceMode.None;
            deoccluder.enabled = enabledAvoidance;
            deoccluder.CollideAgainst = obstacleLayers;
            deoccluder.IgnoreTag = ignoreTag;
            deoccluder.MinimumDistanceFromTarget = minimumDistanceFromTarget;
            deoccluder.AvoidObstacles.Enabled = enabledAvoidance;
            deoccluder.AvoidObstacles.CameraRadius = cameraRadius;
            deoccluder.AvoidObstacles.SmoothingTime = deoccluderSmoothingTime;
            deoccluder.AvoidObstacles.Damping = deoccluderDamping;
            deoccluder.AvoidObstacles.DampingWhenOccluded = Mathf.Max(0.15f, deoccluderDamping);
            deoccluder.AvoidObstacles.Strategy = obstacleAvoidance == ObstacleAvoidanceMode.PreserveCameraHeight
                ? CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PreserveCameraHeight
                : CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
        }
    }
}
