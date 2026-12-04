using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 回転してボールを弾き飛ばすスイーパー（障害バー）。
    /// 回転速度に応じた風切り音と、衝突衝撃に応じたバンパー打撃音を鳴らす。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class SpinningSweeper : MonoBehaviour
    {
        [Header("Rotation Settings")]
        [Tooltip("回転速度（度/秒）")]
        public float angularSpeedDeg = 120f;

        [Tooltip("回転軸（ローカル空間）")]
        public Vector3 localAxis = Vector3.up;

        [Header("Knockback Settings")]
        [Tooltip("衝突時に追加で与える弾き飛ばし速度")]
        public float extraKnockback = 6f;

        private Rigidbody rb;
        private GimmickAudioController audioCtrl;
        private float lastHitTime = -10f;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            audioCtrl = GetComponent<GimmickAudioController>();
        }

        private void Update()
        {
            if (audioCtrl == null) return;

            float speedNorm = Mathf.Clamp01(Mathf.Abs(angularSpeedDeg) / 240f);
            audioCtrl.SetOperatingState(
                Mathf.Lerp(0.15f, 0.55f, speedNorm),
                Mathf.Lerp(0.65f, 1.6f, speedNorm),
                Mathf.Lerp(700f, 5500f, speedNorm),
                1.5f);
        }

        private void FixedUpdate()
        {
            Vector3 axis = localAxis.sqrMagnitude > 0.0001f ? localAxis.normalized : Vector3.up;
            Quaternion delta = Quaternion.AngleAxis(angularSpeedDeg * Time.fixedDeltaTime, transform.TransformDirection(axis));
            rb.MoveRotation(delta * rb.rotation);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.rigidbody == null) return;

            if (extraKnockback > 0f)
            {
                Vector3 away = (collision.rigidbody.position - transform.position);
                away.y = 0.25f;
                if (away.sqrMagnitude > 0.001f)
                {
                    collision.rigidbody.AddForce(away.normalized * extraKnockback, ForceMode.VelocityChange);
                }
            }

            if (audioCtrl != null && Time.time - lastHitTime > 0.08f)
            {
                lastHitTime = Time.time;
                float impact = collision.relativeVelocity.magnitude;
                float norm = Mathf.Clamp01(impact / 16f);
                audioCtrl.PlayPrimaryEvent(
                    Mathf.Lerp(0.45f, 0.95f, norm),
                    Mathf.Lerp(0.75f, 1.45f, norm),
                    Mathf.Lerp(2000f, 13000f, norm),
                    1.6f);
            }
        }
    }
}
