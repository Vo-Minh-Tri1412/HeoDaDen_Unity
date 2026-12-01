// Ported to Unity 6 URP from patch/elements Light KERNEL_GLSL & BEAM_GLSL (MIT License): raymarched Judgment pillar.
Shader "Custom/Patch/LightJudgment"
{
    Properties
    {
        _GlowColor ("Outer God-Ray Color", Color) = (1.0, 0.78, 0.24, 1.0)
        _CoreColor ("Blazing Plasma Core", Color) = (1.0, 0.97, 0.82, 1.0)
        _Intensity ("HDR Radiance", Range(0.5, 6.0)) = 3.2
        _ScrollSpeed ("Stream Speed", Range(1.0, 12.0)) = 4.2
        _Fade ("Opacity Fade", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+18"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PatchLightJudgmentPass"
            Cull Front
            ZWrite Off
            Blend One One

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GlowColor;
                half4 _CoreColor;
                float _Intensity;
                float _ScrollSpeed;
                float _Fade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posOS       : TEXCOORD0;
                float  fogFactor   : TEXCOORD1;
            };

            float hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float vnoise(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(hash31(i), hash31(i + float3(1,0,0)), f.x),
                         lerp(hash31(i + float3(0,1,0)), hash31(i + float3(1,1,0)), f.x), f.y),
                    lerp(lerp(hash31(i + float3(0,0,1)), hash31(i + float3(1,0,1)), f.x),
                         lerp(hash31(i + float3(0,1,1)), hash31(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posOS = IN.positionOS.xyz;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 ro = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 rd = normalize(IN.posOS - ro);

                float A = dot(rd.xz, rd.xz), B = dot(ro.xz, rd.xz), C = dot(ro.xz, ro.xz) - 0.25;
                float t0 = 0.0, t1 = 8.0;
                if (A > 1e-6)
                {
                    float disc = B * B - A * C;
                    if (disc <= 0.0) discard;
                    disc = sqrt(disc);
                    t0 = max(t0, (-B - disc) / A);
                    t1 = min(t1, (-B + disc) / A);
                }
                else if (C > 0.0) discard;

                if (abs(rd.y) > 1e-5)
                {
                    float ya = (-1.0 - ro.y) / rd.y, yb = (1.0 - ro.y) / rd.y;
                    t0 = max(t0, min(ya, yb));
                    t1 = min(t1, max(ya, yb));
                }
                else if (ro.y < -1.0 || ro.y > 1.0) discard;
                if (t1 <= t0) discard;

                const int STEPS = 24;
                float dt = (t1 - t0) / STEPS;
                float jitter = frac(sin(dot(IN.positionHCS.xy, float2(12.9898, 78.233))) * 43758.5453);
                float t = _Time.y;
                float3 col = float3(0, 0, 0);

                for (int s = 0; s < STEPS; s++)
                {
                    float3 p = ro + rd * (t0 + (s + jitter) * dt);
                    float y = saturate((p.y + 1.0) * 0.5);
                    float r = length(p.xz);
                    if (r >= 0.49) continue;

                    // Normalized radius: inner core ~0.16, soft sheath/halo fading out cleanly to 0 before r=0.49
                    float rn = r / 0.30;
                    float twist = y * 4.5 - t * 1.4;
                    float ct = cos(twist), st = sin(twist);
                    float2 q = float2(p.x * ct - p.z * st, p.x * st + p.z * ct);

                    float nLanes = vnoise(float3(q * 8.0, y * 1.6 + t * _ScrollSpeed * 0.5));
                    float lane = 1.0 - abs(2.0 * nLanes - 1.0);
                    lane = lane * lane * lane;
                    float knot = vnoise(float3(q * 3.5, y * 3.2 + t * _ScrollSpeed * 1.1));
                    float lanes = 0.22 + 3.0 * lane * (0.4 + 1.5 * knot);

                    float rays = clamp(vnoise(float3(p.xz * 7.0 / max(0.35, 1.0 - y * 0.45), y * 0.6 + t * 0.3)) * 2.0 - 0.45, 0.0, 1.0);
                    rays = 0.28 + 1.55 * rays * rays;

                    float cylFade = 1.0 - smoothstep(0.34, 0.49, r);
                    float sheath = exp(-rn * rn * 1.8) * cylFade;
                    float hot = exp(-rn * rn * 12.0);
                    float vFade = smoothstep(0.0, 0.07, y) * (1.0 - smoothstep(0.70, 1.0, y));

                    // Ground contact flare
                    float flare = exp(-dot(float3(p.x, (p.y + 0.92), p.z), float3(p.x, (p.y + 0.92), p.z)) * 22.0) * 1.8;

                    float e = ((sheath * rays * 0.45 + sheath * lanes * 0.55 + hot * lanes * 1.15) * vFade + flare * cylFade) * dt;
                    half3 c = lerp(_GlowColor.rgb, _CoreColor.rgb, saturate(hot * 1.1 + flare * 0.5 + 0.15));
                    col += c * (e * _Intensity);
                }

                float fade = saturate(_Fade);
                float fogAmount = saturate(ComputeFogFactor(IN.positionHCS.z));
                col *= fade * fogAmount;
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
