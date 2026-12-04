using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 接触したボールを上方向へ大きく弾き飛ばすトランポリン。
    /// 跳躍時の速度変化量・衝撃に応じてバウンス音のピッチとフィルターを開放する。
    /// </summary>
    public class Trampoline : MonoBehaviour
    {
        [Header("Bounce Settings")]
        [Tooltip("上方向へ与える最低跳躍速度")]
        public float bounceSpeed = 12f;

        [Tooltip("連続反応を防ぐクールダウン時間（秒）")]
        public float cooldown = 0.15f;

        [Header("Visual Animation")]
        [Tooltip("バウンド時に沈み込むパッドのTransform（未設定時は自身を使用）")]
        public Transform padVisual;
        public float compressAmount = 0.2f;
        public float recoverSpeed = 8f;

        private float lastBounceTime = -10f;
        private Vector3 initialPadLocalPos;
        private float currentCompress;
        private GimmickAudioController audioCtrl;

        private void Awake()
        {
            if (padVisual == null) padVisual = transform;
            initialPadLocalPos = padVisual.localPosition;
            audioCtrl = GetComponent<GimmickAudioController>();
        }

        private void Update()
        {
            if (currentCompress > 0.001f)
            {
                currentCompress = Mathf.Lerp(currentCompress, 0f, Time.deltaTime * recoverSpeed);
                padVisual.localPosition = initialPadLocalPos - Vector3.up * currentCompress;
            }
            else if (currentCompress != 0f)
            {
                currentCompress = 0f;
                padVisual.localPosition = initialPadLocalPos;
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            TryBounce(collision.rigidbody);
        }

        private void OnTriggerEnter(Collider other)
        {
            TryBounce(other.attachedRigidbody);
        }

        private void TryBounce(Rigidbody rb)
        {
            if (rb == null) return;
            if (Time.time - lastBounceTime < cooldown) return;

            lastBounceTime = Time.time;

            Vector3 up = transform.up;
            Vector3 vel = rb.linearVelocity;
            float alongUp = Vector3.Dot(vel, up);
            float deltaV = Mathf.Max(0f, bounceSpeed - alongUp);
            if (alongUp < bounceSpeed)
            {
                rb.linearVelocity = vel + up * deltaV;
            }

            currentCompress = compressAmount;

            if (audioCtrl != null)
            {
                float impactNorm = Mathf.Clamp01((deltaV + Mathf.Abs(alongUp)) / 20f);
                audioCtrl.PlayPrimaryEvent(
                    Mathf.Lerp(0.55f, 0.95f, impactNorm),
                    Mathf.Lerp(0.85f, 1.45f, impactNorm),
                    Mathf.Lerp(2500f, 15000f, impactNorm),
                    1.6f);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.7f, 0f, 0.9f);
            Gizmos.DrawLine(transform.position, transform.position + transform.up * 3f);
        }
    }
}
