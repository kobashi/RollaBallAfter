Shader "RollaBall/RaymarchingInfiniteSpace"
{
    Properties
    {
        _Pattern ("Space Pattern (0:Lattice 1:Tunnel 2:Fractal 3:OrbGrid)", Range(0, 3)) = 0
        _PrimaryColor ("Primary Color", Color) = (0.15, 0.75, 1.0, 1.0)
        _SecondaryColor ("Secondary Color", Color) = (0.95, 0.25, 0.75, 1.0)
        _BgColor ("Background Deep Color", Color) = (0.02, 0.03, 0.08, 1.0)
        _AnimSpeed ("Animation Speed", Range(0.0, 5.0)) = 1.0
        _TravelSpeed ("Travel Speed", Range(-10.0, 10.0)) = 2.0
        _HueShiftSpeed ("Hue Shift Speed", Range(0.0, 2.0)) = 0.15
        _Scale ("Space Scale", Range(0.2, 4.0)) = 1.0
        _FogDensity ("Depth Fog Density", Range(0.01, 0.3)) = 0.06
        _GlowIntensity ("Glow Intensity", Range(0.2, 4.0)) = 1.4
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "RaymarchingSkybox"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 viewDirOS   : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float _Pattern;
                half4 _PrimaryColor;
                half4 _SecondaryColor;
                half4 _BgColor;
                float _AnimSpeed;
                float _TravelSpeed;
                float _HueShiftSpeed;
                float _Scale;
                float _FogDensity;
                float _GlowIntensity;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.viewDirOS = IN.positionOS.xyz;
                return OUT;
            }

            float2x2 Rot2D(float a)
            {
                float s = sin(a);
                float c = cos(a);
                return float2x2(c, -s, s, c);
            }

            half3 HueShift(half3 col, float shift)
            {
                const half3 k = half3(0.57735, 0.57735, 0.57735);
                float cosAngle = cos(shift * 6.2831853);
                return col * cosAngle + cross(k, col) * sin(shift * 6.2831853) + k * dot(k, col) * (1.0 - cosAngle);
            }

            float sdBox(float3 p, float3 b)
            {
                float3 q = abs(p) - b;
                return length(max(q, 0.0)) + min(max(q.x, max(q.y, q.z)), 0.0);
            }

            float sdBoxFrame(float3 p, float3 b, float e)
            {
                p = abs(p) - b;
                float3 q = abs(p + e) - e;
                return min(min(
                    length(max(float3(p.x, q.y, q.z), 0.0)) + min(max(p.x, max(q.y, q.z)), 0.0),
                    length(max(float3(q.x, p.y, q.z), 0.0)) + min(max(q.x, max(p.y, q.z)), 0.0)),
                    length(max(float3(q.x, q.y, p.z), 0.0)) + min(max(q.x, max(q.y, p.z)), 0.0));
            }

            float sdTorus(float3 p, float2 t)
            {
                float2 q = float2(length(p.xy) - t.x, p.z);
                return length(q) - t.y;
            }

            float3 Repeat3D(float3 p, float period)
            {
                return p - period * round(p / period);
            }

            float MapScene(float3 p, float time, int patternIdx)
            {
                p *= _Scale;

                if (patternIdx == 0)
                {
                    // 0 (Key 7): Balanced Infinite Cube Lattice + Inner Cores + Grid Beams
                    float3 q = Repeat3D(p, 4.2);
                    float3 qFrame = q;
                    qFrame.xz = mul(Rot2D(time * 0.25), qFrame.xz);
                    qFrame.xy = mul(Rot2D(time * 0.17), qFrame.xy);
                    float frame = sdBoxFrame(qFrame, float3(1.0, 1.0, 1.0), 0.10);

                    float3 qCore = q;
                    qCore.yz = mul(Rot2D(-time * 0.45), qCore.yz);
                    qCore.xz = mul(Rot2D(time * 0.35), qCore.xz);
                    float core = sdBox(qCore, float3(0.30, 0.30, 0.30));

                    float beamX = length(q.yz) - 0.03;
                    float beamZ = length(q.xy) - 0.03;
                    return min(min(frame, core), min(beamX, beamZ)) / _Scale;
                }
                else if (patternIdx == 1)
                {
                    // 1 (Key 8): Medium-Dense Cyber Tunnel Rings
                    float3 q = p;
                    q.y -= 1.5;
                    q.xy = mul(Rot2D(q.z * 0.045 + time * 0.15), q.xy);
                    q.z = Repeat3D(q, 4.5).z;
                    float ring = sdTorus(q, float2(3.0, 0.10));
                    float3 q2 = q;
                    q2.xy = abs(q2.xy) - float2(2.25, 2.25);
                    float rails = sdBox(q2, float3(0.07, 0.07, 2.3));
                    return min(ring, rails) / _Scale;
                }
                else if (patternIdx == 2)
                {
                    // 2 (Key 9): Sparser Fractal Fold Space
                    float3 q = Repeat3D(p, 8.5);
                    float scale = 1.0;
                    for (int i = 0; i < 3; i++)
                    {
                        q = abs(q) - float3(1.25, 1.25, 1.25);
                        q.xz = mul(Rot2D(0.35 + time * 0.08), q.xz);
                        q.xy = mul(Rot2D(0.25), q.xy);
                        q *= 1.35;
                        scale *= 1.35;
                    }
                    return sdBox(q, float3(0.62, 0.62, 0.62)) / (scale * _Scale);
                }
                else
                {
                    // 3: Infinite Orb & Cross Grid
                    float3 q = Repeat3D(p, 3.6);
                    float orb = length(q) - (0.35 + 0.1 * sin(time * 2.0 + p.x + p.z));
                    float barX = length(q.yz) - 0.04;
                    float barZ = length(q.xy) - 0.04;
                    return min(orb, min(barX, barZ)) / _Scale;
                }
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 rd = normalize(IN.viewDirOS);
                float time = _Time.y * _AnimSpeed;
                int patternIdx = clamp((int)round(_Pattern), 0, 3);

                // Camera origin travels through infinite space
                float3 ro = float3(
                    sin(time * 0.2) * 0.8,
                    cos(time * 0.15) * 0.6 + 1.5,
                    _Time.y * _TravelSpeed
                );

                // Subtle slow rotation for non-tunnel patterns
                if (patternIdx != 1)
                {
                    rd.xz = mul(Rot2D(time * 0.03), rd.xz);
                }

                float t = 0.0;
                float minDist = 100.0;
                float accumGlow = 0.0;
                bool hit = false;

                const int MAX_STEPS = 44;
                const float MAX_DIST = 55.0;

                for (int i = 0; i < MAX_STEPS; i++)
                {
                    float3 p = ro + rd * t;
                    float d = MapScene(p, time, patternIdx);
                    minDist = min(minDist, d);
                    accumGlow += exp(-abs(d) * 5.5) * 0.05;

                    if (d < 0.015)
                    {
                        hit = true;
                        break;
                    }
                    t += max(d * 0.85, 0.04);
                    if (t > MAX_DIST) break;
                }

                half3 c1 = HueShift(_PrimaryColor.rgb, _Time.y * _HueShiftSpeed);
                half3 c2 = HueShift(_SecondaryColor.rgb, _Time.y * _HueShiftSpeed + 0.15);

                half3 col = _BgColor.rgb;
                float grad = saturate(rd.y * 0.5 + 0.5);
                half3 accent = lerp(c1, c2, grad);

                if (hit)
                {
                    float fog = exp(-t * _FogDensity);
                    col = lerp(_BgColor.rgb, accent * _GlowIntensity, fog);
                }

                col += accent * accumGlow * _GlowIntensity * exp(-t * _FogDensity * 0.5);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
