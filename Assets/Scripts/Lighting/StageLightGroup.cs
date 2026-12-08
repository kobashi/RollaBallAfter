using System.Collections.Generic;
using UnityEngine;

namespace RollaBallAfter.Lighting
{
    /// <summary>
    /// 複数の StageLightFixture をグループ化し、Inspector から一括で
    /// 点灯パターン・MovingHead・GodRay ON/OFF・位相差（Chase/Wave）を制御するコンポーネント。
    /// </summary>
    [ExecuteAlways]
    public class StageLightGroup : MonoBehaviour
    {
        [Header("Group Control")]
        public bool autoCollectChildFixtures = true;
        public List<StageLightFixture> fixtures = new List<StageLightFixture>();

        [Header("Master Switches")]
        public bool groupLightEnabled = true;
        public bool groupGodRayEnabled = true;
        [Range(0f, 3f)]
        public float groupGodRayIntensity = 0.8f;
        [Range(0.05f, 8f)]
        public float groupGodRaySoftDepthFade = 1.8f;
        [Range(0.5f, 8f)]
        public float groupGodRayEdgeSoftness = 3.2f;
        [Range(0.2f, 5f)]
        public float groupGodRayLengthFade = 2.0f;

        [Header("Pattern Overrides")]
        public bool overridePattern = true;
        public StageLightFixture.LightPattern groupPattern = StageLightFixture.LightPattern.RainbowHSV;
        [Min(0.05f)]
        public float groupPatternSpeed = 1.2f;
        [Range(0f, 180f)]
        public float patternPhaseStep = 45f;
        public bool overrideColor = false;
        public Color groupBaseColor = new Color(0.2f, 0.85f, 1.0f, 1.0f);
        [Range(0f, 1f)]
        public float hueStepPerFixture = 0.15f;

        [Header("MovingHead Overrides")]
        public bool overrideMovingHead = true;
        public StageLightFixture.MovingHeadMode groupMovingMode = StageLightFixture.MovingHeadMode.SweepPanTilt;
        [Min(0.05f)]
        public float groupMoveSpeed = 0.7f;
        [Range(0f, 180f)]
        public float panAmplitude = 45f;
        [Range(0f, 80f)]
        public float tiltAmplitude = 20f;
        public float tiltCenter = 35f;
        [Range(0f, 180f)]
        public float movePhaseStep = 45f;
        public Transform groupTrackTarget;

        private void OnEnable()
        {
            CollectIfNeeded();
            ApplyGroupSettings();
        }

        private void OnValidate()
        {
            CollectIfNeeded();
            ApplyGroupSettings();
        }

        private void Update()
        {
            if (autoCollectChildFixtures && fixtures.Count == 0)
            {
                CollectIfNeeded();
            }
            ApplyGroupSettings();
        }

        [ContextMenu("Collect Child Fixtures")]
        public void CollectIfNeeded()
        {
            if (!autoCollectChildFixtures) return;
            fixtures.Clear();
            GetComponentsInChildren(true, fixtures);
        }

        public void ApplyGroupSettings()
        {
            for (int i = 0; i < fixtures.Count; i++)
            {
                StageLightFixture f = fixtures[i];
                if (f == null) continue;

                f.lightEnabled = groupLightEnabled;
                f.godRayEnabled = groupGodRayEnabled;
                f.godRayIntensity = groupGodRayIntensity;
                f.godRaySoftDepthFade = groupGodRaySoftDepthFade;
                f.godRayEdgeSoftness = groupGodRayEdgeSoftness;
                f.godRayLengthFade = groupGodRayLengthFade;

                if (overridePattern)
                {
                    f.pattern = groupPattern;
                    f.patternSpeed = groupPatternSpeed;
                    f.patternPhaseOffset = i * patternPhaseStep;
                }

                if (overrideColor)
                {
                    Color.RGBToHSV(groupBaseColor, out float h, out float s, out float v);
                    h = Mathf.Repeat(h + i * hueStepPerFixture, 1f);
                    f.baseColor = Color.HSVToRGB(h, s, v);
                }

                if (overrideMovingHead)
                {
                    f.movingMode = groupMovingMode;
                    f.moveSpeed = groupMoveSpeed;
                    f.panAmplitude = panAmplitude;
                    f.tiltAmplitude = tiltAmplitude;
                    f.tiltCenter = tiltCenter;
                    f.movePhaseOffset = i * movePhaseStep;
                    if (groupTrackTarget != null)
                    {
                        f.trackTarget = groupTrackTarget;
                    }
                }
            }
        }
    }
}
