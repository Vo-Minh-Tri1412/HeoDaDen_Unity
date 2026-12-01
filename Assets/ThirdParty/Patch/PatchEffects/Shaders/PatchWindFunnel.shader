// Ported to Unity 6 URP from patch/elements Wind FUNNEL_GLSL (MIT License): swirling volumetric cyclone & debris base.
Shader "Custom/Patch/WindFunnel"
{
    Properties
    {
        _DustColor ("Cyclone Dust Tint", Color) = (0.64, 0.80, 0.72, 1.0)
        _EdgeGlow ("Shear Vapour Glow", Color) = (0.72, 0.98, 0.86, 1.0)
        _Density ("Dust Density", Range(0.5, 4.0)) = 2.1
        _SpinSpeed ("Spin Speed", Range(1.0, 12.0)) = 5.4
        _Fade ("Opacity Fade", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+16"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PatchWindFunnelPass"
            Cull Front
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DustColor;
                half4 _EdgeGlow;
                float _Density;
                float _SpinSpeed;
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

                const int STEPS = 26;
                float dt = (t1 - t0) / STEPS;
                float jitter = frac(sin(dot(IN.positionHCS.xy, float2(12.9898, 78.233))) * 43758.5453);
                float t = _Time.y;
                Light mainLight = GetMainLight();
                float3 L = normalize(TransformWorldToObjectDir(mainLight.direction));

                float3 col = float3(0, 0, 0);
                float T = 1.0;

                for (int s = 0; s < STEPS; s++)
                {
                    if (T < 0.03) break;
                    float3 p = ro + rd * (t0 + (s + jitter) * dt);
                    float hn = saturate((p.y + 1.0) * 0.5);

                    float2 sway = float2(sin(hn * 4.7 - t * 2.2), cos(hn * 3.9 - t * 1.8)) * (0.06 * hn);
                    float2 q = p.xz - sway;
                    float r = length(q);
                    float R = 0.08 + 0.30 * pow(hn, 1.55);
                    float ang = atan2(q.y, q.x) / 6.283185;
                    float spin = t * _SpinSpeed * 0.14 * (1.0 - 0.35 * hn);

                    float n1 = vnoise(float3((ang + spin) * 14.0 + hn * 5.0, hn * 6.5 - t * 2.6, r * 6.0));
                    float n2 = vnoise(float3(q * 7.5, hn * 4.0 - t * 1.8));
                    float rr = r + (n2 - 0.5) * 0.14;
                    float wallW = max(0.035, R * 0.28);
                    float wall = exp(-pow((rr - R * 0.85) / wallW, 2.0));
                    float sheets = smoothstep(0.28, 0.72, n1);

                    // Churning base debris cloud around foot
                    float cloudR = 0.42;
                    float baseCloud = smoothstep(cloudR, cloudR * 0.3, r) * (1.0 - smoothstep(0.06, 0.34, hn + (n2 - 0.5) * 0.12));
                    float topFade = smoothstep(0.0, 0.06, hn) * (1.0 - smoothstep(0.75, 1.0, hn));
                    float cylFade = 1.0 - smoothstep(0.38, 0.50, length(p.xz));

                    float dens = (wall * lerp(0.18, 1.35, sheets) * lerp(1.5, 0.5, hn) * topFade + baseCloud * 1.65) * cylFade * _Density;
                    if (dens > 0.02)
                    {
                        float sa = 1.0 - exp(-dens * dt * 2.4);
                        float sideLit = saturate(dot(normalize(float3(q.x, 0.25, q.y) + 1e-4), L) * 0.5 + 0.5);
                        half3 dustAlb = _DustColor.rgb * lerp(0.45, 1.15, sideLit) * lerp(0.65, 1.10, hn);
                        half3 rim = _EdgeGlow.rgb * (wall * sheets * 0.65);
                        col += T * sa * (dustAlb + rim);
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
