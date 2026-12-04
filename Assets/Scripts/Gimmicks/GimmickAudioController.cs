using UnityEngine;
using UnityEngine.Audio;

namespace MarbleGimmicks
{
    /// <summary>
    /// ギミックの作動音・作用音・イベント音を管理し、
    /// ピッチとAudioLowPassFilter（カットオフ／レゾナンス）で音色をリアルタイム変調する共通コントローラ。
    /// 3D音響はLinearロールオフ＋SpatialBlend 1.0を標準とし、maxDistance外で確実に無音になる。
    /// </summary>
    public class GimmickAudioController : MonoBehaviour
    {
        [Header("Audio Clips")]
        public AudioClip operatingClip;
        public AudioClip interactionClip;
        public AudioClip primaryEventClip;
        public AudioClip secondaryEventClip;

        [Header("Mixer & 3D Spatial Settings")]
        public AudioMixerGroup outputMixerGroup;
        [Range(0f, 1f)]
        public float spatialBlend = 1.0f;
        public AudioRolloffMode rolloffMode = AudioRolloffMode.Linear;
        public float minDistance = 12f;
        public float maxDistance = 28f;

        [Header("Smoothing")]
        public float smoothSpeed = 10f;

        private AudioSource operatingSource;
        private AudioLowPassFilter operatingFilter;

        private AudioSource interactionSource;
        private AudioLowPassFilter interactionFilter;

        private AudioSource eventSource;
        private AudioLowPassFilter eventFilter;

        private float targetOpVol, targetOpPitch = 1f, targetOpCutoff = 12000f, targetOpQ = 1f;
        private float targetIntVol, targetIntPitch = 1f, targetIntCutoff = 12000f, targetIntQ = 1.2f;
        private bool initialized;

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            CreateChannel("Audio_Operating", true, out operatingSource, out operatingFilter);
            CreateChannel("Audio_Interaction", true, out interactionSource, out interactionFilter);
            CreateChannel("Audio_Event", false, out eventSource, out eventFilter);

            SyncSpatialSettings();

            if (operatingClip != null)
            {
                operatingSource.clip = operatingClip;
                operatingSource.volume = 0f;
                operatingSource.Play();
            }

            if (interactionClip != null)
            {
                interactionSource.clip = interactionClip;
                interactionSource.volume = 0f;
                interactionSource.Play();
            }
        }

        private void CreateChannel(string childName, bool loop, out AudioSource source, out AudioLowPassFilter filter)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            if (existing == null)
            {
                go.transform.SetParent(transform, false);
            }

            source = go.GetComponent<AudioSource>();
            if (source == null) source = go.AddComponent<AudioSource>();
            source.loop = loop;
            source.playOnAwake = false;
            ApplySpatialToSource(source);

            filter = go.GetComponent<AudioLowPassFilter>();
            if (filter == null) filter = go.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 18000f;
            filter.lowpassResonanceQ = 1f;
        }

        private void ApplySpatialToSource(AudioSource source)
        {
            if (source == null) return;
            float safeMin = Mathf.Max(0.01f, minDistance);
            float safeMax = Mathf.Max(safeMin + 0.01f, maxDistance);
            source.spatialBlend = spatialBlend;
            source.rolloffMode = rolloffMode;
            source.minDistance = safeMin;
            source.maxDistance = safeMax;
            source.dopplerLevel = 0f;
            if (outputMixerGroup != null) source.outputAudioMixerGroup = outputMixerGroup;
        }

        private void SyncSpatialSettings()
        {
            ApplySpatialToSource(operatingSource);
            ApplySpatialToSource(interactionSource);
            ApplySpatialToSource(eventSource);
        }

        private void Update()
        {
            SyncSpatialSettings();

            float dt = Time.deltaTime * smoothSpeed;

            if (operatingSource != null)
            {
                operatingSource.volume = Mathf.Lerp(operatingSource.volume, targetOpVol, dt);
                operatingSource.pitch = Mathf.Lerp(operatingSource.pitch, targetOpPitch, dt);
                operatingFilter.cutoffFrequency = Mathf.Lerp(operatingFilter.cutoffFrequency, targetOpCutoff, dt);
                operatingFilter.lowpassResonanceQ = Mathf.Lerp(operatingFilter.lowpassResonanceQ, targetOpQ, dt);
            }

            if (interactionSource != null)
            {
                interactionSource.volume = Mathf.Lerp(interactionSource.volume, targetIntVol, dt);
                interactionSource.pitch = Mathf.Lerp(interactionSource.pitch, targetIntPitch, dt);
                interactionFilter.cutoffFrequency = Mathf.Lerp(interactionFilter.cutoffFrequency, targetIntCutoff, dt);
                interactionFilter.lowpassResonanceQ = Mathf.Lerp(interactionFilter.lowpassResonanceQ, targetIntQ, dt);
            }
        }

        public void SetOperatingState(float volume, float pitch, float cutoffHz, float resonanceQ = 1f)
        {
            EnsureInitialized();
            if (operatingClip != null && operatingSource.clip != operatingClip)
            {
                operatingSource.clip = operatingClip;
                operatingSource.Play();
            }
            targetOpVol = Mathf.Clamp01(volume);
            targetOpPitch = Mathf.Clamp(pitch, 0.25f, 3f);
            targetOpCutoff = Mathf.Clamp(cutoffHz, 120f, 22000f);
            targetOpQ = Mathf.Clamp(resonanceQ, 1f, 6f);
        }

        public void SetInteractionState(float volume, float pitch, float cutoffHz, float resonanceQ = 1.4f)
        {
            EnsureInitialized();
            if (interactionClip != null && interactionSource.clip != interactionClip)
            {
                interactionSource.clip = interactionClip;
                interactionSource.Play();
            }
            targetIntVol = Mathf.Clamp01(volume);
            targetIntPitch = Mathf.Clamp(pitch, 0.25f, 3f);
            targetIntCutoff = Mathf.Clamp(cutoffHz, 120f, 22000f);
            targetIntQ = Mathf.Clamp(resonanceQ, 1f, 6f);
        }

        public void PlayPrimaryEvent(float volume, float pitch, float cutoffHz = 18000f, float resonanceQ = 1f)
        {
            PlayEventClip(primaryEventClip, volume, pitch, cutoffHz, resonanceQ);
        }

        public void PlaySecondaryEvent(float volume, float pitch, float cutoffHz = 18000f, float resonanceQ = 1f)
        {
            PlayEventClip(secondaryEventClip, volume, pitch, cutoffHz, resonanceQ);
        }

        public void PlayEventClip(AudioClip clip, float volume, float pitch, float cutoffHz = 18000f, float resonanceQ = 1f)
        {
            if (clip == null) return;
            EnsureInitialized();
            ApplySpatialToSource(eventSource);

            eventSource.pitch = Mathf.Clamp(pitch, 0.25f, 3f);
            eventFilter.cutoffFrequency = Mathf.Clamp(cutoffHz, 150f, 22000f);
            eventFilter.lowpassResonanceQ = Mathf.Clamp(resonanceQ, 1f, 6f);
            eventSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }
    }
}
