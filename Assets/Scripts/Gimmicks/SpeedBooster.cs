using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 接触しているRigidbodyを指定方向へ加速させる加速装置。
    /// ボールの加速量・現在速度に応じて作動音と突入音の音色を変化させる。
    /// </summary>
    public class SpeedBooster : MonoBehaviour
    {
        [Header("Boost Settings")]
        [Tooltip("持続的に加える加速力（ForceMode.Acceleration）")]
        public float boostAcceleration = 35f;

        [Tooltip("突入時に一度だけ与える瞬間的な速度加算（0で無効）")]
        public float entryImpulse = 6f;

        [Tooltip("加速方向の最大速度キャップ（0以下で無制限）")]
        public float maxBoostSpeed = 24f;

        [Tooltip("対象をPlayerタグのみに限定するか")]
        public bool playerOnly = false;

        private GimmickAudioController audioCtrl;
        private float activeBoostEnergy;
        private float lastFrameTime;

        private void Awake()
        {
            audioCtrl = GetComponent<GimmickAudioController>();
        }

        private void Update()
        {
            if (audioCtrl == null) return;

            if (Time.time - lastFrameTime > 0.12f)
            {
                activeBoostEnergy = Mathf.MoveTowards(activeBoostEnergy, 0f, Time.deltaTime * 3f);
            }

            float vol = Mathf.Lerp(0.18f, 0.65f, activeBoostEnergy);
            float pitch = Mathf.Lerp(0.9f, 1.65f, activeBoostEnergy);
            float cutoff = Mathf.Lerp(950f, 9500f, activeBoostEnergy);
            audioCtrl.SetOperatingState(vol, pitch, cutoff, 1.5f);
        }

        private void OnTriggerEnter(Collider other)
        {
            Rigidbody rb = GetTargetRigidbody(other);
            if (rb == null) return;

            if (entryImpulse > 0f)
            {
                Vector3 dir = transform.forward;
                float currentAlong = Vector3.Dot(rb.linearVelocity, dir);
                if (maxBoostSpeed <= 0f || currentAlong < maxBoostSpeed)
                {
                    rb.AddForce(dir * entryImpulse, ForceMode.VelocityChange);
                }
            }

            if (audioCtrl != null)
            {
                float speed = rb.linearVelocity.magnitude;
                float norm = Mathf.Clamp01(speed / 18f);
                audioCtrl.PlayPrimaryEvent(
                    Mathf.Lerp(0.55f, 0.95f, norm),
                    Mathf.Lerp(0.85f, 1.6f, norm),
                    Mathf.Lerp(2200f, 14000f, norm),
                    1.8f);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            Rigidbody rb = GetTargetRigidbody(other);
            if (rb == null) return;

            Vector3 dir = transform.forward;
            float currentAlong = Vector3.Dot(rb.linearVelocity, dir);
            if (maxBoostSpeed <= 0f || currentAlong < maxBoostSpeed)
            {
                rb.AddForce(dir * boostAcceleration, ForceMode.Acceleration);
            }

            activeBoostEnergy = Mathf.Clamp01(rb.linearVelocity.magnitude / 20f);
            lastFrameTime = Time.time;
        }

        private Rigidbody GetTargetRigidbody(Collider other)
        {
            if (playerOnly && !other.CompareTag("Player")) return null;
            return other.attachedRigidbody;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0f, 1f, 0.6f, 0.9f);
            Vector3 start = transform.position + Vector3.up * 0.3f;
            Vector3 end = start + transform.forward * 2.5f;
            Gizmos.DrawLine(start, end);
            Gizmos.DrawSphere(end, 0.15f);
        }
    }
}
