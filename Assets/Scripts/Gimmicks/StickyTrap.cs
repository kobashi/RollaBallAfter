using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 範囲内のボールを中心へ引き寄せ、動きを減衰させる吸着トラップ。
    /// 引き寄せの強さや脱出抵抗に応じて吸着音の音色を変化させる。
    /// </summary>
    public class StickyTrap : MonoBehaviour
    {
        [Header("Trap Settings")]
        [Tooltip("中心へ引き寄せる力（Playerの加速10より弱くすると自力脱出可能）")]
        public float pullAcceleration = 5.5f;

        [Tooltip("水平速度に対する減衰率（毎秒）")]
        public float dampingStrength = 2.5f;

        [Tooltip("中心付近で引き寄せを弱める半径")]
        public float deadZoneRadius = 0.25f;

        [Tooltip("対象をPlayerタグのみに限定するか")]
        public bool playerOnly = false;

        private GimmickAudioController audioCtrl;
        private float trapLoad;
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
                trapLoad = Mathf.MoveTowards(trapLoad, 0f, Time.deltaTime * 3f);
            }

            audioCtrl.SetOperatingState(0.22f, 0.95f, 650f, 1.4f);

            if (trapLoad > 0.01f)
            {
                audioCtrl.SetInteractionState(
                    Mathf.Lerp(0.15f, 0.65f, trapLoad),
                    Mathf.Lerp(0.65f, 1.35f, trapLoad),
                    Mathf.Lerp(400f, 3400f, trapLoad),
                    Mathf.Lerp(1.5f, 3.8f, trapLoad));
            }
            else
            {
                audioCtrl.SetInteractionState(0f, 0.8f, 400f, 1.2f);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (playerOnly && !other.CompareTag("Player")) return;
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;

            Vector3 toCenter = transform.position - rb.position;
            toCenter.y = 0f;
            float dist = toCenter.magnitude;

            if (dist > deadZoneRadius && dist > 0.001f)
            {
                Vector3 dir = toCenter / dist;
                rb.AddForce(dir * pullAcceleration, ForceMode.Acceleration);
            }

            Vector3 vel = rb.linearVelocity;
            Vector3 horiz = new Vector3(vel.x, 0f, vel.z);
            rb.AddForce(-horiz * dampingStrength, ForceMode.Acceleration);

            trapLoad = Mathf.Clamp01(0.25f + horiz.magnitude / 8f);
            lastInteractTime = Time.time;
        }

        private void OnTriggerExit(Collider other)
        {
            if (audioCtrl == null) return;
            if (playerOnly && !other.CompareTag("Player")) return;
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;

            float norm = Mathf.Clamp01(rb.linearVelocity.magnitude / 10f);
            audioCtrl.PlayPrimaryEvent(
                Mathf.Lerp(0.45f, 0.85f, norm),
                Mathf.Lerp(0.8f, 1.45f, norm),
                Mathf.Lerp(1800f, 9000f, norm),
                1.5f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.8f, 0.2f, 1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, deadZoneRadius);
        }
    }
}
