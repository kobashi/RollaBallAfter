using UnityEngine;
using UnityEngine.InputSystem;

namespace RollaBallAfter.Lighting
{
    /// <summary>
    /// GLSL/HLSL レイマーチング無限空間背景（Skybox）を Inspector から
    /// パターン切り替え・アニメーション速度・色変化・フォグ密度を調整できるコントローラ。
    /// </summary>
    [ExecuteAlways]
    public class RaymarchingSpaceController : MonoBehaviour
    {
        public enum SpacePattern
        {
            InfiniteCubeLattice = 0,
            CyberTunnelRings = 1,
            FractalFoldSpace = 2,
            InfiniteOrbGrid = 3
        }

        [Header("Target Skybox Material")]
        public Material targetMaterial;
        public bool applyToRenderSettingsSkybox = true;

        [Header("Pattern & Animation")]
        public SpacePattern pattern = SpacePattern.InfiniteCubeLattice;
        public bool enableKeyboardSwitch = true;
        [Range(0f, 5f)]
        public float animationSpeed = 1.0f;
        [Range(-10f, 10f)]
        public float travelSpeed = 2.0f;
        [Range(0f, 2f)]
        public float hueShiftSpeed = 0.15f;

        [Header("Visual Tuning")]
        public Color primaryColor = new Color(0.15f, 0.75f, 1.0f, 1.0f);
        public Color secondaryColor = new Color(0.95f, 0.25f, 0.75f, 1.0f);
        public Color backgroundColor = new Color(0.02f, 0.03f, 0.08f, 1.0f);
        [Range(0.2f, 4f)]
        public float spaceScale = 1.0f;
        [Range(0.01f, 0.3f)]
        public float fogDensity = 0.06f;
        [Range(0.2f, 4f)]
        public float glowIntensity = 1.4f;

        private static readonly int PatternId = Shader.PropertyToID("_Pattern");
        private static readonly int PrimaryColorId = Shader.PropertyToID("_PrimaryColor");
        private static readonly int SecondaryColorId = Shader.PropertyToID("_SecondaryColor");
        private static readonly int BgColorId = Shader.PropertyToID("_BgColor");
        private static readonly int AnimSpeedId = Shader.PropertyToID("_AnimSpeed");
        private static readonly int TravelSpeedId = Shader.PropertyToID("_TravelSpeed");
        private static readonly int HueShiftSpeedId = Shader.PropertyToID("_HueShiftSpeed");
        private static readonly int ScaleId = Shader.PropertyToID("_Scale");
        private static readonly int FogDensityId = Shader.PropertyToID("_FogDensity");
        private static readonly int GlowIntensityId = Shader.PropertyToID("_GlowIntensity");

        private void OnEnable()
        {
            ApplySettings();
        }

        private void OnValidate()
        {
            ApplySettings();
        }

        private void Update()
        {
            if (Application.isPlaying && enableKeyboardSwitch && Keyboard.current != null)
            {
                if (Keyboard.current.digit7Key.wasPressedThisFrame) SetPattern(SpacePattern.InfiniteCubeLattice);
                else if (Keyboard.current.digit8Key.wasPressedThisFrame) SetPattern(SpacePattern.CyberTunnelRings);
                else if (Keyboard.current.digit9Key.wasPressedThisFrame) SetPattern(SpacePattern.FractalFoldSpace);
                else if (Keyboard.current.digit0Key.wasPressedThisFrame) SetPattern(SpacePattern.InfiniteOrbGrid);
            }
        }

        public void SetPattern(SpacePattern newPattern)
        {
            pattern = newPattern;
            ApplySettings();
        }

        public void ApplySettings()
        {
            Material mat = targetMaterial != null ? targetMaterial : RenderSettings.skybox;
            if (mat == null) return;

            if (applyToRenderSettingsSkybox && targetMaterial != null)
            {
                RenderSettings.skybox = targetMaterial;
            }

            if (mat.HasProperty(PatternId)) mat.SetFloat(PatternId, (float)pattern);
            if (mat.HasProperty(PrimaryColorId)) mat.SetColor(PrimaryColorId, primaryColor);
            if (mat.HasProperty(SecondaryColorId)) mat.SetColor(SecondaryColorId, secondaryColor);
            if (mat.HasProperty(BgColorId)) mat.SetColor(BgColorId, backgroundColor);
            if (mat.HasProperty(AnimSpeedId)) mat.SetFloat(AnimSpeedId, animationSpeed);
            if (mat.HasProperty(TravelSpeedId)) mat.SetFloat(TravelSpeedId, travelSpeed);
            if (mat.HasProperty(HueShiftSpeedId)) mat.SetFloat(HueShiftSpeedId, hueShiftSpeed);
            if (mat.HasProperty(ScaleId)) mat.SetFloat(ScaleId, spaceScale);
            if (mat.HasProperty(FogDensityId)) mat.SetFloat(FogDensityId, fogDensity);
            if (mat.HasProperty(GlowIntensityId)) mat.SetFloat(GlowIntensityId, glowIntensity);
        }
    }
}
