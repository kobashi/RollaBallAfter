Shader "RollaBall/LandingRippleVFX"
{
    Properties
    {
        [HDR] _Color ("Ripple Color", Color) = (0.3, 0.9, 1.0, 1.0)
        _Progress ("Progress", Range(0.0, 1.0)) = 0.0
        _RingCount ("Ring Count", Range(1.0, 3.0)) = 2.0
        _RingWidth ("Ring Width", Range(0.02, 0.25)) = 0.08
        _Intensity ("Intensity", Range(0.2, 5.0)) = 2.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "LandingRippleVFX"
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Progress;
                float _RingCount;
                float _RingWidth;
                half _Intensity;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float r = length(IN.uv * 2.0 - 1.0);
                float outerFade = smoothstep(1.0, 0.82, r);
                float timeFade = pow(saturate(1.0 - _Progress), 1.35);

                float ringAccum = 0.0;
                int count = clamp((int)round(_RingCount), 1, 3);
                for (int i = 0; i < 3; i++)
                {
                    if (i >= count) break;
                    float ringPos = _Progress - (float)i * 0.18;
                    if (ringPos > 0.0 && ringPos < 1.0)
                    {
                        float dist = r - ringPos;
                        float wave = exp(-pow(dist / max(_RingWidth, 0.01), 2.0) * 2.5);
                        // Crisp leading edge + softer trailing inner glow
                        float trail = (dist < 0.0) ? exp(dist / max(_RingWidth * 2.2, 0.02)) * 0.45 : 0.0;
                        float ringStrength = 1.0 - (float)i * 0.22;
                        ringAccum += (wave + trail) * ringStrength;
                    }
                }

                float centerFlash = exp(-r * 6.5) * saturate(1.0 - _Progress * 3.5) * 0.6;
                half alpha = saturate((ringAccum + centerFlash) * outerFade * timeFade * _Color.a);
                half3 rgb = (_Color.rgb + centerFlash * 0.4h) * _Intensity * alpha;
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
