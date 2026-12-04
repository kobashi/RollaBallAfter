using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 指定方向に往復運動する昇降床・ピストンギミック。
    /// 現在の移動速度に連動してサーボ駆動音のピッチと明るさが変化する。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class MovingPlatform : MonoBehaviour
    {
        [Header("Motion Settings")]
        [Tooltip("初期位置からの移動オフセット（ローカル空間）")]
        public Vector3 moveOffset = new Vector3(0f, 3f, 0f);

        [Tooltip("1往復にかかる時間（秒）")]
        public float cycleDuration = 4f;

        [Tooltip("位相オフセット（0〜1）")]
        [Range(0f, 1f)]
        public float phaseOffset = 0f;

        private Rigidbody rb;
        private Vector3 startWorldPos;
        private Vector3 worldOffset;
        private Vector3 prevPos;
        private GimmickAudioController audioCtrl;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            startWorldPos = transform.position;
            prevPos = startWorldPos;
            worldOffset = transform.TransformDirection(moveOffset);
            audioCtrl = GetComponent<GimmickAudioController>();
        }

        private void FixedUpdate()
        {
            if (cycleDuration <= 0.01f) return;

            float t = Mathf.Repeat((Time.fixedTime / cycleDuration) + phaseOffset, 1f);
            float wave = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2f);
            Vector3 targetPos = startWorldPos + worldOffset * wave;
            float speed = (targetPos - prevPos).magnitude / Time.fixedDeltaTime;
            prevPos = targetPos;
            rb.MovePosition(targetPos);

            if (audioCtrl != null)
            {
                float norm = Mathf.Clamp01(speed / 5f);
                audioCtrl.SetOperatingState(
                    Mathf.Lerp(0.06f, 0.42f, norm),
                    Mathf.Lerp(0.75f, 1.35f, norm),
                    Mathf.Lerp(600f, 3800f, norm),
                    1.3f);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.8f);
            Vector3 origin = Application.isPlaying ? startWorldPos : transform.position;
            Vector3 offset = Application.isPlaying ? worldOffset : transform.TransformDirection(moveOffset);
            Gizmos.DrawLine(origin, origin + offset);
            Gizmos.DrawWireCube(origin + offset, Vector3.one * 0.4f);
        }
    }
}
