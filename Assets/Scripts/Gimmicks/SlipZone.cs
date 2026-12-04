using System.Collections.Generic;
using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 氷面などの低摩擦スリップゾーン。
    /// 氷上の滑走速度に応じて滑走摩擦音のピッチとフィルターカットオフをリアルタイム変調する。
    /// </summary>
    public class SlipZone : MonoBehaviour
    {
        [Header("Slip Settings")]
        [Tooltip("ゾーン内で適用するLinear Damping")]
        public float slipLinearDamping = 0.0f;

        [Tooltip("ゾーン内で適用するAngular Damping")]
        public float slipAngularDamping = 0.0f;

        [Tooltip("進行方向へ滑りを維持・伸ばす補助加速")]
        public float slideAssistAcceleration = 6.0f;

        [Tooltip("補助加速で維持する最高滑走速度")]
        public float maxSlideAssistSpeed = 12.0f;

        private struct OriginalDamping
        {
            public float linear;
            public float angular;
            public int refCount;
        }

        private static readonly Dictionary<Rigidbody, OriginalDamping> trackedBodies = new Dictionary<Rigidbody, OriginalDamping>();

        private GimmickAudioController audioCtrl;
        private float peakFrameSpeed;
        private float lastSlideTime;

        private void Awake()
        {
            audioCtrl = GetComponent<GimmickAudioController>();
        }

        private void Update()
        {
            if (audioCtrl == null) return;

            audioCtrl.SetOperatingState(0.14f, 1.0f, 6500f, 1.2f);

            if (Time.time - lastSlideTime > 0.1f)
            {
                peakFrameSpeed = Mathf.MoveTowards(peakFrameSpeed, 0f, Time.deltaTime * 12f);
            }

            float norm = Mathf.Clamp01(peakFrameSpeed / 12f);
            if (peakFrameSpeed > 0.15f)
            {
                audioCtrl.SetInteractionState(
                    Mathf.Lerp(0.08f, 0.72f, norm),
                    Mathf.Lerp(0.75f, 1.75f, norm),
                    Mathf.Lerp(800f, 11000f, norm),
                    Mathf.Lerp(1.4f, 3.0f, norm));
            }
            else
            {
                audioCtrl.SetInteractionState(0f, 0.8f, 800f, 1.2f);
            }
        }

        private void LateUpdate()
        {
            // Keep peakFrameSpeed across render frames between FixedUpdate steps
        }

        private void OnTriggerEnter(Collider other)
        {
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
                rb.linearDamping = slipLinearDamping;
                rb.angularDamping = slipAngularDamping;
            }
        }

        private void OnTriggerStay(Collider other)
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;

            Vector3 horizVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            float speed = horizVel.magnitude;

            if (slideAssistAcceleration > 0f && speed > 0.02f && (maxSlideAssistSpeed <= 0f || speed < maxSlideAssistSpeed))
            {
                rb.AddForce((horizVel / speed) * slideAssistAcceleration, ForceMode.Acceleration);
            }

            if (Time.time - lastSlideTime > 0.04f || speed > peakFrameSpeed)
            {
                peakFrameSpeed = speed;
                lastSlideTime = Time.time;
            }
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
        }
    }
}
