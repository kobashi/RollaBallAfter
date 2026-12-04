using UnityEngine;

namespace MarbleGimmicks
{
    /// <summary>
    /// 比較用ダイナミックキューブ等にアタッチし、衝突時の相対速度と反発に応じて音色を変化させて鳴らす。
    /// </summary>
    public class DynamicImpactAudio : MonoBehaviour
    {
        public AudioClip impactClip;
        [Range(0f, 1f)]
        public float spatialBlend = 1.0f;
        public AudioRolloffMode rolloffMode = AudioRolloffMode.Linear;
        public float minDistance = 12f;
        public float maxDistance = 28f;

        private AudioSource source;
        private AudioLowPassFilter filter;
        private float lastPlayTime = -10f;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            SyncSpatial();

            filter = gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 12000f;
        }

        private void SyncSpatial()
        {
            if (source == null) return;
            float safeMin = Mathf.Max(0.01f, minDistance);
            float safeMax = Mathf.Max(safeMin + 0.01f, maxDistance);
            source.spatialBlend = spatialBlend;
            source.rolloffMode = rolloffMode;
            source.minDistance = safeMin;
            source.maxDistance = safeMax;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (impactClip == null || collision.rigidbody == null) return;
            if (Time.time - lastPlayTime < 0.08f) return;

            float impact = collision.relativeVelocity.magnitude;
            if (impact < 0.6f) return;

            lastPlayTime = Time.time;
            SyncSpatial();
            float norm = Mathf.Clamp01(impact / 14f);
            source.pitch = Mathf.Lerp(0.75f, 1.45f, norm);
            filter.cutoffFrequency = Mathf.Lerp(900f, 11000f, norm);
            source.PlayOneShot(impactClip, Mathf.Lerp(0.15f, 0.85f, norm));
        }
    }
}
