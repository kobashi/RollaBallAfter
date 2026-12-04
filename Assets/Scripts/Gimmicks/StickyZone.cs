using System.Collections.Generic;
using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 脱出可能な吸着・粘着ゾーン。
    /// 進入中の抵抗・速度に応じて粘着サウンドの音色がリアルタイムに変化する。
    /// </summary>
    public class StickyZone : MonoBehaviour
    {
        [Header("Sticky Zone Settings")]
        [Tooltip("ゾーン内で適用するLinear Damping（高いほど重くなる）")]
        public float stickyLinearDamping = 4.0f;

        [Tooltip("ゾーン内で適用するAngular Damping")]
        public float stickyAngularDamping = 3.0f;

        [Tooltip("ゾーン内での水平最高速度（0以下で無制限）")]
        public float maxSpeedInZone = 3.5f;

        [Tooltip("ゾーン中心へのわずかな引き戻し力（0で引き戻しなし・減速のみ）")]
        public float mildPullAcceleration = 1.5f;

        [Tooltip("対象をPlayerタグのみに限定するか")]
        public bool playerOnly = false;

        private struct OriginalDamping
        {
            public float linear;
            public float angular;
            public int refCount;
        }

        private static readonly Dictionary<Rigidbody, OriginalDamping> trackedBodies = new Dictionary<Rigidbody, OriginalDamping>();

        private GimmickAudioController audioCtrl;
        private float maxInteractSpeed;
        private float lastInteractTime;

        private void Awake()
        {
            audioCtrl = GetComponent<GimmickAudioController>();
        }

        private void Update()
        {
            if (audioCtrl == null) return;

            if (Time.time - lastInteractTime > 0.12f)
            {
                maxInteractSpeed = Mathf.MoveTowards(maxInteractSpeed, 0f, Time.deltaTime * 6f);
            }

            audioCtrl.SetOperatingState(0.18f, 0.85f, 550f, 1.3f);

            float norm = Mathf.Clamp01(maxInteractSpeed / Mathf.Max(1f, maxSpeedInZone));
            if (Time.time - lastInteractTime <= 0.12f)
            {
                audioCtrl.SetInteractionState(
                    Mathf.Lerp(0.22f, 0.65f, norm),
                    Mathf.Lerp(0.6f, 1.25f, norm),
                    Mathf.Lerp(350f, 2800f, norm),
                    Mathf.Lerp(1.8f, 3.6f, norm));
            }
            else
            {
                audioCtrl.SetInteractionState(0f, 0.7f, 350f, 1.2f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (playerOnly && !other.CompareTag("Player")) return;
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;

            if (trackedBodies.TryGetValue(rb, out var data))
            {
                data.refCount++;
                trackedBodies[rb] = data;
            }
            else
            {
                trackedBodies[rb] = new OriginalDamping
                {
                    linear = rb.linearDamping,
                    angular = rb.angularDamping,
                    refCount = 1
                };
                rb.linearDamping = stickyLinearDamping;
                rb.angularDamping = stickyAngularDamping;
            }

            if (audioCtrl != null)
            {
                float norm = Mathf.Clamp01(rb.linearVelocity.magnitude / 10f);
                // 進入時はこもった低い吸着音
                audioCtrl.PlayPrimaryEvent(0.45f, Mathf.Lerp(0.55f, 0.85f, norm), Mathf.Lerp(600f, 1600f, norm), 2.2f);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (playerOnly && !other.CompareTag("Player")) return;
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;

            if (mildPullAcceleration > 0f)
            {
                Vector3 toCenter = transform.position - rb.position;
                toCenter.y = 0f;
                if (toCenter.sqrMagnitude > 0.04f)
                {
                    rb.AddForce(toCenter.normalized * mildPullAcceleration, ForceMode.Acceleration);
                }
            }

            Vector3 vel = rb.linearVelocity;
            Vector3 horiz = new Vector3(vel.x, 0f, vel.z);
            float spd = horiz.magnitude;

            if (maxSpeedInZone > 0f && spd > maxSpeedInZone)
            {
                Vector3 clamped = (horiz / spd) * maxSpeedInZone;
                rb.linearVelocity = new Vector3(clamped.x, vel.y, clamped.z);
                spd = maxSpeedInZone;
            }

            if (Time.time - lastInteractTime > 0.05f || spd > maxInteractSpeed)
            {
                maxInteractSpeed = spd;
            }
            lastInteractTime = Time.time;
        }

        private void OnTriggerExit(Collider other)
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;

            if (trackedBodies.TryGetValue(rb, out var data))
            {
                data.refCount--;
                if (data.refCount <= 0)
                {
                    rb.linearDamping = data.linear;
                    rb.angularDamping = data.angular;
                    trackedBodies.Remove(rb);
                }
                else
                {
                    trackedBodies[rb] = data;
                }
            }

            if (audioCtrl != null)
            {
                float norm = Mathf.Clamp01(rb.linearVelocity.magnitude / 8f);
                audioCtrl.PlayPrimaryEvent(
                    Mathf.Lerp(0.45f, 0.85f, norm),
                    Mathf.Lerp(0.9f, 1.5f, norm),
                    Mathf.Lerp(2200f, 9000f, norm),
                    1.5f);
            }
        }
    }
}
