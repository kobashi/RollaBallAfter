Shader "RollaBall/VolumetricGodRay"
{
    Properties
    {
        [HDR] _Color ("Beam Color", Color) = (0.3, 0.85, 1.0, 1.0)
        _Intensity ("Intensity", Range(0.0, 5.0)) = 0.85
        _FresnelPower ("Edge Softness (Fresnel)", Range(0.5, 8.0)) = 3.2
        _FadePower ("Length Fade Power", Range(0.2, 5.0)) = 2.0
        _NearFade ("Near Lens Fade", Range(0.01, 0.5)) = 0.08
        _SoftDepthFade ("Floor / Geometry Soft Fade", Range(0.05, 8.0)) = 1.8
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
            Name "VolumetricGodRay"
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldPos    : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                float4 screenPos   : TEXCOORD3;
                float  eyeDepth    : TEXCOORD4;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _FresnelPower;
                half _FadePower;
                half _NearFade;
                half _SoftDepthFade;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionHCS = posInputs.positionCS;
                OUT.worldPos = posInputs.positionWS;
                OUT.worldNormal = normInputs.normalWS;
                OUT.uv = IN.uv;
                OUT.screenPos = ComputeScreenPos(posInputs.positionCS);
                OUT.eyeDepth = -posInputs.positionVS.z;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 viewDir = normalize(GetCameraPositionWS() - IN.worldPos);
                float3 normalWS = normalize(IN.worldNormal);

                float ndotv = abs(dot(normalWS, viewDir));
                float fresnel = pow(saturate(ndotv), _FresnelPower);

                // uv.y = 1 at apex (light source), 0 at far end of cone
                float lengthFade = pow(saturate(IN.uv.y), _FadePower);
                float nearFade = smoothstep(1.0, 1.0 - _NearFade, IN.uv.y);

                // Soft intersection fade against scene depth (eliminates harsh floor cut line)
                float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 0.0001);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float depthDiff = sceneEyeDepth - IN.eyeDepth;
                float softFade = saturate(depthDiff / max(_SoftDepthFade, 0.05));

                half alpha = saturate(fresnel * lengthFade * nearFade * softFade * _Intensity * _Color.a);
                return half4(_Color.rgb * _Intensity * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
