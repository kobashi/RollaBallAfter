using System.Collections.Generic;
using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 接地したボールをオブジェクト階層で固定するのではなく、
    /// 引力・回転抑制・低摩擦・相対速度ダンピングによって物理的に吸着連動させる移動プラットフォーム。
    /// プラットフォーム速度に連動した駆動音と、吸着中の磁気負荷・ロック音で音色を変化させる。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class StickyMovingPlatform : MonoBehaviour
    {
        [Header("Motion Settings")]
        [Tooltip("初期位置からの移動オフセット（ローカル空間）")]
        public Vector3 moveOffset = new Vector3(4.5f, 0f, 0f);

        [Tooltip("往復移動にかかる時間（秒）")]
        public float cycleDuration = 4f;

        [Tooltip("スロープ側（初期位置）での停車待機時間（秒）")]
        public float startDwellDuration = 1.2f;

        [Tooltip("スロープ近接時の減速カーブ指数（1より大きいほど初期位置付近で非常にゆっくり動く）")]
        [Range(1f, 4f)]
        public float startSlowPower = 2.0f;

        [Range(0f, 1f)]
        public float phaseOffset = 0f;

        [Header("Physical Adhesion Settings")]
        [Tooltip("プラットフォーム面へ引き付ける追加引力（m/s^2）")]
        public float adhesionGravity = 10f;

        [Tooltip("接地中のボールに適用するAngular Damping（転がり抑制）")]
        public float gripAngularDamping = 12f;

        [Tooltip("追加の角速度ブレーキ係数（毎秒）")]
        public float angularBrakeRate = 8f;

        [Tooltip("プラットフォーム速度との相対水平速度を抑える追従ダンピング（入力すれば降りられる）")]
        public float relativeFollowDamping = 6f;

        private struct SavedBodyState
        {
            public float angularDamping;
            public int refCount;
        }

        private Rigidbody rb;
        private Vector3 startWorldPos;
        private Vector3 worldOffset;
        private Vector3 previousPos;
        private readonly Dictionary<Rigidbody, SavedBodyState> riders = new Dictionary<Rigidbody, SavedBodyState>();
        private GimmickAudioController audioCtrl;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            startWorldPos = transform.position;
            previousPos = startWorldPos;
            worldOffset = transform.TransformDirection(moveOffset);
            audioCtrl = GetComponent<GimmickAudioController>();
        }

        private void FixedUpdate()
        {
            Vector3 targetPos = startWorldPos;
            float moveDur = Mathf.Max(0.01f, cycleDuration);
            float dwellDur = Mathf.Max(0f, startDwellDuration);
            float totalDur = moveDur + dwellDur;

            if (totalDur > 0.01f)
            {
                float elapsed = Mathf.Repeat(Time.fixedTime + phaseOffset * totalDur, totalDur);
                if (elapsed <= dwellDur)
                {
                    targetPos = startWorldPos;
                }
                else
                {
                    float u = (elapsed - dwellDur) / moveDur;
                    float baseWave = 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI * 2f);
                    float wave = Mathf.Pow(Mathf.Clamp01(baseWave), startSlowPower);
                    targetPos = startWorldPos + worldOffset * wave;
                }
            }

            Vector3 platformVelocity = (targetPos - previousPos) / Time.fixedDeltaTime;
            previousPos = targetPos;
            rb.MovePosition(targetPos);

            float maxRelSpeed = ApplyPhysicalAdhesion(platformVelocity);

            if (audioCtrl != null)
            {
                float platNorm = Mathf.Clamp01(platformVelocity.magnitude / 6f);
                audioCtrl.SetOperatingState(
                    Mathf.Lerp(0.05f, 0.44f, platNorm),
                    Mathf.Lerp(0.7f, 1.4f, platNorm),
                    Mathf.Lerp(500f, 4000f, platNorm),
                    1.3f);

                if (riders.Count > 0)
                {
                    float holdLoad = Mathf.Clamp01(0.25f + maxRelSpeed / 6f);
                    audioCtrl.SetInteractionState(
                        Mathf.Lerp(0.2f, 0.6f, holdLoad),
                        Mathf.Lerp(0.85f, 1.4f, holdLoad),
                        Mathf.Lerp(700f, 3800f, holdLoad),
                        Mathf.Lerp(1.6f, 3.8f, holdLoad));
                }
                else
                {
                    audioCtrl.SetInteractionState(0f, 0.85f, 700f, 1.4f);
                }
            }
        }

        private float ApplyPhysicalAdhesion(Vector3 platformVelocity)
        {
            if (riders.Count == 0) return 0f;

            float maxRelSpeed = 0f;
            List<Rigidbody> deadBodies = null;
            foreach (var kvp in riders)
            {
                Rigidbody rider = kvp.Key;
                if (rider == null)
                {
                    deadBodies ??= new List<Rigidbody>();
                    deadBodies.Add(rider);
                    continue;
                }

                // 1. プラットフォームへの引力（急降下時にも浮かずに接地を維持）
                rider.AddForce(-transform.up * adhesionGravity, ForceMode.Acceleration);

                // 2. ボールの回転を物理的に抑える
                if (angularBrakeRate > 0f)
                {
                    float decay = Mathf.Clamp01(1f - angularBrakeRate * Time.fixedDeltaTime);
                    rider.angularVelocity *= decay;
                }

                // 3. プラットフォームとの相対水平速度を減衰させて動きに連動（入力時は自力で降りられる）
                Vector3 relVel = rider.linearVelocity - platformVelocity;
                Vector3 horizRel = new Vector3(relVel.x, 0f, relVel.z);
                float relMag = horizRel.magnitude;
                if (relMag > maxRelSpeed) maxRelSpeed = relMag;

                rider.AddForce(-horizRel * relativeFollowDamping, ForceMode.Acceleration);

                // 下降時は垂直方向もわずかに追従補助
                if (platformVelocity.y < 0f && relVel.y > 0f)
                {
                    rider.AddForce(Vector3.down * (relVel.y * relativeFollowDamping), ForceMode.Acceleration);
                }
            }

            if (deadBodies != null)
            {
                foreach (var dead in deadBodies)
                {
                    riders.Remove(dead);
                }
            }
            return maxRelSpeed;
        }

        private void OnTriggerEnter(Collider other)
        {
            Rigidbody rider = other.attachedRigidbody;
            if (rider == null || rider.isKinematic || rider == rb) return;

            bool firstJoin = false;
            if (riders.TryGetValue(rider, out var state))
            {
                state.refCount++;
                riders[rider] = state;
            }
            else
            {
                riders[rider] = new SavedBodyState
                {
                    angularDamping = rider.angularDamping,
                    refCount = 1
                };
                rider.angularDamping = gripAngularDamping;
                firstJoin = true;
            }

            if (firstJoin && audioCtrl != null)
            {
                float norm = Mathf.Clamp01(rider.linearVelocity.magnitude / 10f);
                audioCtrl.PlayPrimaryEvent(
                    Mathf.Lerp(0.45f, 0.8f, norm),
                    Mathf.Lerp(0.9f, 1.3f, norm),
                    Mathf.Lerp(3000f, 10000f, norm),
                    1.6f);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            Rigidbody rider = other.attachedRigidbody;
            if (rider == null) return;

            bool leftPlatform = false;
            if (riders.TryGetValue(rider, out var state))
            {
                state.refCount--;
                if (state.refCount <= 0)
                {
                    rider.angularDamping = state.angularDamping;
                    riders.Remove(rider);
                    leftPlatform = true;
                }
                else
                {
                    riders[rider] = state;
                }
            }

            if (leftPlatform && audioCtrl != null)
            {
                float norm = Mathf.Clamp01(rider.linearVelocity.magnitude / 10f);
                audioCtrl.PlaySecondaryEvent(
                    Mathf.Lerp(0.35f, 0.7f, norm),
                    Mathf.Lerp(0.85f, 1.25f, norm),
                    Mathf.Lerp(2200f, 7500f, norm),
                    1.3f);
            }
        }

        private void OnDisable()
        {
            foreach (var kvp in riders)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.angularDamping = kvp.Value.angularDamping;
                }
            }
            riders.Clear();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.6f, 0.3f, 1f, 0.85f);
            Vector3 origin = Application.isPlaying ? startWorldPos : transform.position;
            Vector3 offset = Application.isPlaying ? worldOffset : transform.TransformDirection(moveOffset);
            Gizmos.DrawLine(origin, origin + offset);
            Gizmos.DrawWireCube(origin + offset, Vector3.one * 0.4f);
        }
    }
}
