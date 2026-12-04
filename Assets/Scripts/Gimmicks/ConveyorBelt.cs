using System.Collections.Generic;
using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 乗っているボールを指定方向へ運ぶコンベアベルト。
    /// 速度に応じた走行音と、ボールとの速度差（搬送摩擦負荷）に応じた搬送作用音を鳴らす。
    /// </summary>
    public class ConveyorBelt : MonoBehaviour
    {
        [Header("Conveyor Settings")]
        [Tooltip("ベルトの目標搬送速度")]
        public float beltSpeed = 6f;

        [Tooltip("目標速度へ近づける加速度")]
        public float acceleration = 25f;

        [Header("Visual Rollers")]
        public List<Transform> rollers = new List<Transform>();
        public float rollerRadius = 0.22f;
        [Tooltip("ローラー／ブレードの回転速度倍率（0.5で半減）")]
        public float rollerSpinMultiplier = 1f;

        [Header("Circulating Belt Slats")]
        public List<Transform> beltSlats = new List<Transform>();
        public float beltLength = 6.6f;
        public float beltCenterY = 0.22f;
        public float beltRadius = 0.16f;

        private float beltOffset = 0f;
        private GimmickAudioController audioCtrl;
        private float maxGripSlip;
        private float lastInteractTime;

        private void Awake()
        {
            audioCtrl = GetComponent<GimmickAudioController>();
        }

        private void Update()
        {
            if (rollers.Count > 0 && rollerRadius > 0.001f)
            {
                float degPerSec = (beltSpeed / (2f * Mathf.PI * rollerRadius)) * 360f * rollerSpinMultiplier;
                float deltaAngle = degPerSec * Time.deltaTime;
                foreach (Transform roller in rollers)
                {
                    if (roller != null)
                    {
                        roller.Rotate(Vector3.right, deltaAngle, Space.Self);
                    }
                }
            }

            UpdateBeltSlats();
            UpdateAudio();
        }

        private void UpdateAudio()
        {
            if (audioCtrl == null) return;

            float beltNorm = Mathf.Clamp01(Mathf.Abs(beltSpeed) / 10f);
            audioCtrl.SetOperatingState(
                Mathf.Lerp(0.1f, 0.42f, beltNorm),
                Mathf.Lerp(0.65f, 1.45f, beltNorm),
                Mathf.Lerp(800f, 4200f, beltNorm),
                1.3f);

            if (Time.time - lastInteractTime > 0.12f)
            {
                maxGripSlip = Mathf.MoveTowards(maxGripSlip, 0f, Time.deltaTime * 12f);
            }

            if (Time.time - lastInteractTime <= 0.12f)
            {
                float slipNorm = Mathf.Clamp01(maxGripSlip / 8f);
                audioCtrl.SetInteractionState(
                    Mathf.Lerp(0.18f, 0.6f, slipNorm),
                    Mathf.Lerp(0.75f, 1.4f, slipNorm),
                    Mathf.Lerp(900f, 5200f, slipNorm),
                    Mathf.Lerp(1.4f, 2.8f, slipNorm));
            }
            else
            {
                audioCtrl.SetInteractionState(0f, 0.8f, 900f, 1.2f);
            }
        }

        private void UpdateBeltSlats()
        {
            int count = beltSlats.Count;
            if (count == 0 || beltLength <= 0.01f || beltRadius <= 0.001f) return;

            float arcLen = Mathf.PI * beltRadius;
            float perimeter = 2f * beltLength + 2f * arcLen;
            beltOffset = Mathf.Repeat(beltOffset + beltSpeed * Time.deltaTime, perimeter);
            ApplySlatPose(beltOffset);
        }

        /// <summary>
        /// 指定した周回オフセット位置にスラット板を整列させる（エディタ撮影や初期化でも使用）。
        /// </summary>
        public void ApplySlatPose(float offset)
        {
            int count = beltSlats.Count;
            if (count == 0 || beltLength <= 0.01f || beltRadius <= 0.001f) return;

            float arcLen = Mathf.PI * beltRadius;
            float perimeter = 2f * beltLength + 2f * arcLen;
            float halfLen = beltLength * 0.5f;
            float step = perimeter / count;

            for (int i = 0; i < count; i++)
            {
                Transform slat = beltSlats[i];
                if (slat == null) continue;

                float u = Mathf.Repeat(offset + i * step, perimeter);
                float z, y, rotX;

                if (u < beltLength)
                {
                    z = -halfLen + u;
                    y = beltCenterY + beltRadius;
                    rotX = 0f;
                }
                else if (u < beltLength + arcLen)
                {
                    float a = (u - beltLength) / beltRadius;
                    z = halfLen + beltRadius * Mathf.Sin(a);
                    y = beltCenterY + beltRadius * Mathf.Cos(a);
                    rotX = a * Mathf.Rad2Deg;
                }
                else if (u < 2f * beltLength + arcLen)
                {
                    float d = u - (beltLength + arcLen);
                    z = halfLen - d;
                    y = beltCenterY - beltRadius;
                    rotX = 180f;
                }
                else
                {
                    float a = (u - (2f * beltLength + arcLen)) / beltRadius;
                    z = -halfLen - beltRadius * Mathf.Sin(a);
                    y = beltCenterY - beltRadius * Mathf.Cos(a);
                    rotX = 180f + a * Mathf.Rad2Deg;
                }

                slat.localPosition = new Vector3(0f, y, z);
                slat.localRotation = Quaternion.Euler(rotX, 0f, 0f);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            ApplyBeltForce(other.attachedRigidbody);
        }

        private void OnCollisionStay(Collision collision)
        {
            ApplyBeltForce(collision.rigidbody);
        }

        private void ApplyBeltForce(Rigidbody rb)
        {
            if (rb == null) return;

            Vector3 dir = transform.forward;
            float currentAlong = Vector3.Dot(rb.linearVelocity, dir);
            float diff = beltSpeed - currentAlong;

            if (Mathf.Abs(diff) > 0.05f)
            {
                float forceMag = Mathf.Clamp(diff * acceleration, -acceleration, acceleration);
                rb.AddForce(dir * forceMag, ForceMode.Acceleration);
            }

            float slipMag = Mathf.Abs(diff);
            if (Time.time - lastInteractTime > 0.04f || slipMag > maxGripSlip)
            {
                maxGripSlip = slipMag;
                lastInteractTime = Time.time;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
            Vector3 p = transform.position + Vector3.up * 0.4f;
            Gizmos.DrawLine(p, p + transform.forward * 2.2f);
        }
    }
}
