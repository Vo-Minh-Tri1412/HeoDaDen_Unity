// Faithfully ported to Unity 6 URP from patch/elements FIREBALL_GLSL (MIT License).
Shader "Custom/Patch/Fireball3D"
{
    Properties
    {
        _Tint ("Core Tint", Color) = (1.0, 0.92, 0.72, 1.0)
        _Intensity ("HDR Intensity", Range(0.5, 4.0)) = 2.1
        _Soot ("Soot Fringe", Range(0.0, 2.0)) = 0.85
        _Fade ("Opacity Fade", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+20"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PatchFireball3DPass"
            Cull Front
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Intensity;
                float _Soot;
                float _Fade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posOS       : TEXCOORD0;
            };

            float hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float vnoise(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(hash31(i), hash31(i + float3(1,0,0)), f.x),
                         lerp(hash31(i + float3(0,1,0)), hash31(i + float3(1,1,0)), f.x), f.y),
                    lerp(lerp(hash31(i + float3(0,0,1)), hash31(i + float3(1,0,1)), f.x),
                         lerp(hash31(i + float3(0,1,1)), hash31(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            half3 blackbodyRamp(float heat)
            {
                half3 c = lerp(half3(0.12, 0.01, 0.0), half3(1.2, 0.22, 0.02), smoothstep(0.05, 0.40, heat));
                c = lerp(c, half3(2.4, 0.95, 0.14), smoothstep(0.40, 0.72, heat));
                c = lerp(c, half3(4.2, 3.3, 1.9), smoothstep(0.72, 1.05, heat));
                return c;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posOS = IN.positionOS.xyz;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 ro = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 rd = normalize(IN.posOS - ro);

                // Sphere r = 0.5 in object space
                float b = dot(ro, rd);
                float c = dot(ro, ro) - 0.25;
                float disc = b * b - c;
                if (disc <= 0.0) discard;
                float sq = sqrt(disc);
                float t0 = max(0.0, -b - sq);
                float t1 = -b + sq;
                if (t1 <= t0) discard;

                const int STEPS = 20;
                float dt = (t1 - t0) / STEPS;
                float jitter = frac(sin(dot(IN.positionHCS.xy, float2(12.9898, 78.233))) * 43758.5453);
                float t = _Time.y;
                float3 col = float3(0, 0, 0);
                float T = 1.0;

                for (int s = 0; s < STEPS; s++)
                {
                    if (T < 0.03) break;
                    float3 p = ro + rd * (t0 + (s + jitter) * dt);
                    // Projectile faces +Z; tail streams along -Z
                    float u = clamp((-p.z + 0.12) / 0.62, 0.0, 1.25);
                    float R = 0.26 * sqrt(max(1.0 - 0.85 * saturate(u), 0.0));
                    float d0 = R - length(float3(p.x, p.y, max(p.z, 0.0)));
                    float amp = 0.10 + 0.16 * saturate(u);

                    float3 np = float3(p.x, p.y, p.z - t * 2.8) * 5.2;
                    float n1 = vnoise(np);
                    float n2 = vnoise(np * 2.1 + float3(0.4, 0.2, -t * 1.6));
                    float d = d0 + (n1 - 0.5) * 2.0 * amp + (n2 - 0.5) * 0.65 * amp;
                    float envFade = 1.0 - smoothstep(0.38, 0.50, length(p));
                    float body = smoothstep(-0.02, 0.12, d) * (1.0 - smoothstep(0.8, 1.22, u)) * envFade;

                    float cell = 1.0 - abs(2.0 * n2 - 1.0);
                    float heat = saturate(d * 4.5 * (1.0 - 0.5 * saturate(u)) + 0.35 * cell);
                    float soot = smoothstep(-0.08, 0.04, d) * (1.0 - smoothstep(0.1, 0.45, heat)) * n1 * envFade * _Soot;

                    float dens = (body * 14.0 + soot * 9.0);
                    if (dens > 0.01)
                    {
                        float sa = 1.0 - exp(-dens * dt);
                        half3 emit = blackbodyRamp(heat) * _Tint.rgb * _Intensity * (body * 1.25);
                        half3 alb = half3(0.02, 0.018, 0.016) * (soot * 0.6);
                        col += T * sa * (emit + alb);
                        T *= (1.0 - sa);
                    }
                }

                float fade = saturate(_Fade);
                float alpha = saturate((1.0 - T) * fade);
                if (alpha <= 0.002) discard;
                return half4(col * fade, alpha);
            }
            ENDHLSL
        }
    }
}
