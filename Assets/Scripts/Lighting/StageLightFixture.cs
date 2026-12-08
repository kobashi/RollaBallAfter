using UnityEngine;

namespace RollaBallAfter.Lighting
{
    /// <summary>
    /// 簡易MovingHead照明装置（灯体）コントローラ。
    /// 点灯パターン・MovingHead（Pan/Tilt）制御・GodRay（ボリュームビーム）のON/OFFを
    /// Inspectorから制御でき、StageLightGroupによるグループ制御にも対応する。
    /// </summary>
    [ExecuteAlways]
    public class StageLightFixture : MonoBehaviour
    {
        public enum LightPattern
        {
            Steady,
            Blink,
            Pulse,
            Strobe,
            RainbowHSV
        }

        public enum MovingHeadMode
        {
            Manual,
            SweepPanTilt,
            FigureEight,
            TrackTarget
        }

        [Header("Light & Pattern")]
        public bool lightEnabled = true;
        public Color baseColor = new Color(0.2f, 0.85f, 1.0f, 1.0f);
        [Range(0f, 30f)]
        public float lightIntensity = 8.0f;
        [Range(10f, 120f)]
        public float spotAngle = 45f;
        [Range(1f, 60f)]
        public float range = 25f;

        public LightPattern pattern = LightPattern.Steady;
        [Min(0.05f)]
        public float patternSpeed = 1.5f;
        [Range(0f, 360f)]
        public float patternPhaseOffset = 0f;

        [Header("GodRay (Volumetric Beam)")]
        public bool godRayEnabled = true;
        [Range(0f, 3f)]
        public float godRayIntensity = 0.8f;
        [Range(1f, 30f)]
        public float godRayLength = 12f;
        [Range(0.2f, 10f)]
        public float godRayEndRadius = 3.2f;
        [Range(0.05f, 8f)]
        public float godRaySoftDepthFade = 1.8f;
        [Range(0.5f, 8f)]
        public float godRayEdgeSoftness = 3.2f;
        [Range(0.2f, 5f)]
        public float godRayLengthFade = 2.0f;

        [Header("MovingHead Control")]
        public MovingHeadMode movingMode = MovingHeadMode.SweepPanTilt;
        [Range(-180f, 180f)]
        public float manualPan = 0f;
        [Range(-90f, 90f)]
        public float manualTilt = 35f;

        [Range(0f, 180f)]
        public float panAmplitude = 45f;
        [Range(0f, 80f)]
        public float tiltAmplitude = 20f;
        public float tiltCenter = 35f;
        [Min(0.05f)]
        public float moveSpeed = 0.8f;
        [Range(0f, 360f)]
        public float movePhaseOffset = 0f;
        public Transform trackTarget;

        [Header("Fixture Hierarchy References")]
        public Transform yokePanTransform;
        public Transform headTiltTransform;
        public Light spotLight;
        public Renderer lensRenderer;
        public MeshRenderer godRayRenderer;

        private MaterialPropertyBlock propBlock;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int SoftDepthFadeId = Shader.PropertyToID("_SoftDepthFade");
        private static readonly int FresnelPowerId = Shader.PropertyToID("_FresnelPower");
        private static readonly int FadePowerId = Shader.PropertyToID("_FadePower");

        private void OnEnable()
        {
            EnsurePropBlock();
            UpdateFixture(0f);
        }

        private void OnValidate()
        {
            EnsurePropBlock();
            UpdateFixture(0f);
        }

        private void Update()
        {
            float t = Application.isPlaying ? Time.time : 0f;
            UpdateFixture(t);
        }

        private void EnsurePropBlock()
        {
            if (propBlock == null)
            {
                propBlock = new MaterialPropertyBlock();
            }
        }

        public void UpdateFixture(float time)
        {
            EnsurePropBlock();

            UpdateMovingHead(time);
            EvaluatePattern(time, out Color activeColor, out float intensityMul);

            float finalIntensity = lightEnabled ? lightIntensity * intensityMul : 0f;

            if (spotLight != null)
            {
                spotLight.enabled = lightEnabled && intensityMul > 0.001f;
                spotLight.color = activeColor;
                spotLight.intensity = finalIntensity;
                spotLight.spotAngle = spotAngle;
                spotLight.range = range;
            }

            if (lensRenderer != null)
            {
                lensRenderer.GetPropertyBlock(propBlock);
                Color emissive = lightEnabled ? activeColor * (intensityMul * 2.0f) : Color.black;
                propBlock.SetColor(BaseColorId, lightEnabled ? activeColor : Color.black);
                propBlock.SetColor(EmissionColorId, emissive);
                lensRenderer.SetPropertyBlock(propBlock);
            }

            if (godRayRenderer != null)
            {
                bool showRay = lightEnabled && godRayEnabled && intensityMul > 0.001f;
                godRayRenderer.enabled = showRay;
                if (showRay)
                {
                    godRayRenderer.transform.localScale = new Vector3(godRayEndRadius, godRayEndRadius, godRayLength);
                    godRayRenderer.GetPropertyBlock(propBlock);
                    propBlock.SetColor(ColorId, activeColor);
                    propBlock.SetFloat(IntensityId, godRayIntensity * intensityMul);
                    propBlock.SetFloat(SoftDepthFadeId, godRaySoftDepthFade);
                    propBlock.SetFloat(FresnelPowerId, godRayEdgeSoftness);
                    propBlock.SetFloat(FadePowerId, godRayLengthFade);
                    godRayRenderer.SetPropertyBlock(propBlock);
                }
            }
        }

        private void UpdateMovingHead(float time)
        {
            float pan = manualPan;
            float tilt = manualTilt;

            if (movingMode == MovingHeadMode.TrackTarget && trackTarget != null && yokePanTransform != null && headTiltTransform != null)
            {
                Vector3 toTarget = trackTarget.position - headTiltTransform.position;
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    Vector3 localDir = transform.InverseTransformDirection(toTarget.normalized);
                    pan = Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg;
                    float horiz = Mathf.Sqrt(localDir.x * localDir.x + localDir.z * localDir.z);
                    tilt = -Mathf.Atan2(localDir.y, horiz) * Mathf.Rad2Deg;
                }
            }
            else if (movingMode == MovingHeadMode.SweepPanTilt)
            {
                float rad = time * moveSpeed * Mathf.PI * 2f + movePhaseOffset * Mathf.Deg2Rad;
                pan = Mathf.Sin(rad) * panAmplitude;
                tilt = tiltCenter + Mathf.Cos(rad * 0.5f) * tiltAmplitude;
            }
            else if (movingMode == MovingHeadMode.FigureEight)
            {
                float rad = time * moveSpeed * Mathf.PI * 2f + movePhaseOffset * Mathf.Deg2Rad;
                pan = Mathf.Sin(rad) * panAmplitude;
                tilt = tiltCenter + Mathf.Sin(rad * 2f) * tiltAmplitude;
            }

            if (yokePanTransform != null)
            {
                yokePanTransform.localRotation = Quaternion.Euler(0f, pan, 0f);
            }
            if (headTiltTransform != null)
            {
                headTiltTransform.localRotation = Quaternion.Euler(tilt, 0f, 0f);
            }
        }

        private void EvaluatePattern(float time, out Color activeColor, out float intensityMul)
        {
            activeColor = baseColor;
            intensityMul = 1f;

            float phaseRad = patternPhaseOffset * Mathf.Deg2Rad;
            float t = time * patternSpeed;

            switch (pattern)
            {
                case LightPattern.Steady:
                    intensityMul = 1f;
                    break;

                case LightPattern.Blink:
                    intensityMul = Mathf.Sin(t * Mathf.PI * 2f + phaseRad) >= 0f ? 1f : 0f;
                    break;

                case LightPattern.Pulse:
                    intensityMul = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f + phaseRad);
                    break;

                case LightPattern.Strobe:
                    float cycle = Mathf.Repeat(t * 4f + patternPhaseOffset / 360f, 1f);
                    intensityMul = cycle < 0.2f ? 1.5f : 0f;
                    break;

                case LightPattern.RainbowHSV:
                    float hue = Mathf.Repeat(t * 0.25f + patternPhaseOffset / 360f, 1f);
                    activeColor = Color.HSVToRGB(hue, 0.85f, 1f);
                    intensityMul = 1f;
                    break;
            }
        }
    }
}
