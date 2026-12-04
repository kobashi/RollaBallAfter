using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 左右にスライド開閉するアニメーションドア。
    /// 開閉アニメーションに連動した駆動音・ラッチ音と、衝突速度に応じた打撃音を鳴らす。
    /// </summary>
    public class SlidingDoor : MonoBehaviour
    {
        public enum DoorMode
        {
            TimerCycle,
            TriggerProximity
        }

        [Header("Mode")]
        public DoorMode mode = DoorMode.TimerCycle;

        [Header("Door Panels")]
        public Transform leftDoor;
        public Transform rightDoor;

        [Tooltip("片側の開き幅（ローカルX方向）")]
        public float slideDistance = 1.6f;

        [Tooltip("開閉アニメーション速度")]
        public float moveSpeed = 4f;

        [Header("Timer Cycle Settings")]
        public float openDuration = 2.5f;
        public float closedDuration = 2.0f;
        public float phaseOffset = 0f;

        [Header("State")]
        public bool isOpen = false;

        private Vector3 leftClosedLocalPos;
        private Vector3 rightClosedLocalPos;
        private float openProgress = 0f;
        private int proximityCount = 0;
        private GimmickAudioController audioCtrl;
        private float lastBumpTime = -10f;

        private void Awake()
        {
            if (leftDoor != null) leftClosedLocalPos = leftDoor.localPosition;
            if (rightDoor != null) rightClosedLocalPos = rightDoor.localPosition;
            audioCtrl = GetComponent<GimmickAudioController>();
        }

        private void Update()
        {
            if (mode == DoorMode.TimerCycle)
            {
                float cycle = openDuration + closedDuration;
                if (cycle > 0.01f)
                {
                    float t = Mathf.Repeat(Time.time + phaseOffset, cycle);
                    isOpen = t < openDuration;
                }
            }
            else if (mode == DoorMode.TriggerProximity)
            {
                isOpen = proximityCount > 0;
            }

            float prevProgress = openProgress;
            float target = isOpen ? 1f : 0f;
            openProgress = Mathf.MoveTowards(openProgress, target, Time.deltaTime * moveSpeed);
            float eased = Mathf.SmoothStep(0f, 1f, openProgress);

            if (leftDoor != null)
            {
                leftDoor.localPosition = leftClosedLocalPos + Vector3.left * (slideDistance * eased);
            }
            if (rightDoor != null)
            {
                rightDoor.localPosition = rightClosedLocalPos + Vector3.right * (slideDistance * eased);
            }

            if (audioCtrl != null)
            {
                float motionSpeed = Time.deltaTime > 0.0001f ? Mathf.Abs(openProgress - prevProgress) / Time.deltaTime : 0f;
                bool isMoving = motionSpeed > 0.01f;
                if (isMoving)
                {
                    float pitch = Mathf.Lerp(0.85f, 1.25f, openProgress);
                    float cutoff = Mathf.Lerp(1200f, 4500f, openProgress);
                    audioCtrl.SetOperatingState(0.45f, pitch, cutoff, 1.3f);
                }
                else
                {
                    audioCtrl.SetOperatingState(0f, 0.9f, 1000f, 1f);
                }

                // 開ききり・閉まりきり時のラッチ音
                if ((prevProgress < 1f && openProgress >= 1f) || (prevProgress > 0f && openProgress <= 0f))
                {
                    float latchPitch = openProgress >= 1f ? 1.15f : 0.88f;
                    audioCtrl.PlayPrimaryEvent(0.6f, latchPitch, 6000f, 1.2f);
                }
            }
        }

        public void SetOpen(bool open)
        {
            isOpen = open;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (audioCtrl == null || collision.rigidbody == null) return;
            if (Time.time - lastBumpTime < 0.1f) return;

            lastBumpTime = Time.time;
            float impact = collision.relativeVelocity.magnitude;
            float norm = Mathf.Clamp01(impact / 14f);
            audioCtrl.PlaySecondaryEvent(
                Mathf.Lerp(0.25f, 0.9f, norm),
                Mathf.Lerp(0.75f, 1.35f, norm),
                Mathf.Lerp(1200f, 8000f, norm),
                1.4f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (mode == DoorMode.TriggerProximity && other.attachedRigidbody != null)
            {
                proximityCount++;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (mode == DoorMode.TriggerProximity && other.attachedRigidbody != null)
            {
                proximityCount = Mathf.Max(0, proximityCount - 1);
            }
        }
    }
}
