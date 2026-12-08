using UnityEngine;

namespace RollaBallAfter.VFX
{
    /// <summary>
    /// 着地面に広がる衝撃波リップル VFX の単体再生コントローラ。
    /// </summary>
    public class LandingRippleEffect : MonoBehaviour
    {
        public MeshRenderer rippleQuadRenderer;
        public ParticleSystem radialSparks;

        private MaterialPropertyBlock propBlock;
        private float elapsed;
        private float totalDuration = 0.55f;
        private float targetMaxRadius = 3.0f;
        private float targetRingCount = 2.0f;
        private float targetIntensity = 2.0f;
        private Color targetColor = new Color(0.3f, 0.9f, 1.0f, 1.0f);
        private bool isPlaying;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int RingCountId = Shader.PropertyToID("_RingCount");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        public void Play(float maxRadius, float duration, float ringCount, Color color, float intensity, int burstSparkCount)
        {
            if (rippleQuadRenderer == null)
            {
                rippleQuadRenderer = GetComponentInChildren<MeshRenderer>();
            }
            if (radialSparks == null)
            {
                radialSparks = GetComponentInChildren<ParticleSystem>();
            }
            if (propBlock == null)
            {
                propBlock = new MaterialPropertyBlock();
            }

            targetMaxRadius = Mathf.Max(0.4f, maxRadius);
            totalDuration = Mathf.Max(0.15f, duration);
            targetRingCount = Mathf.Clamp(ringCount, 1f, 3f);
            targetColor = color;
            targetIntensity = intensity;
            elapsed = 0f;
            isPlaying = true;

            ApplyVisual(0f);

            if (radialSparks != null && burstSparkCount > 0)
            {
                var main = radialSparks.main;
                main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
                main.startSpeed = new ParticleSystem.MinMaxCurve(targetMaxRadius * 1.4f, targetMaxRadius * 2.4f);
                radialSparks.Emit(burstSparkCount);
            }

            float destroyDelay = totalDuration + (radialSparks != null ? 0.65f : 0.05f);
            Destroy(gameObject, destroyDelay);
        }

        private void Update()
        {
            if (!isPlaying) return;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / totalDuration);
            ApplyVisual(t);

            if (t >= 1f)
            {
                isPlaying = false;
                if (rippleQuadRenderer != null)
                {
                    rippleQuadRenderer.enabled = false;
                }
            }
        }

        private void ApplyVisual(float t)
        {
            float eased = 1f - Mathf.Pow(1f - t, 2f);

            if (rippleQuadRenderer != null)
            {
                float diameter = Mathf.Lerp(0.4f, targetMaxRadius * 2f, eased);
                rippleQuadRenderer.transform.localScale = new Vector3(diameter, diameter, 1f);

                rippleQuadRenderer.GetPropertyBlock(propBlock);
                propBlock.SetColor(ColorId, targetColor);
                propBlock.SetFloat(ProgressId, eased);
                propBlock.SetFloat(RingCountId, targetRingCount);
                propBlock.SetFloat(IntensityId, targetIntensity);
                rippleQuadRenderer.SetPropertyBlock(propBlock);
            }
        }
    }
}
