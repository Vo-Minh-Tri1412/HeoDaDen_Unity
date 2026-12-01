// Faithfully ported to Unity 6 URP from patch/fire (MIT License).
Shader "Custom/Patch/Fire3D"
{
    Properties
    {
        _Heat ("Flame Intensity", Range(0.4, 3.0)) = 1.45
        _Spread ("Tongue Spread", Range(0.3, 1.5)) = 1.0
        _Smoke ("Smoke Plume", Range(0.0, 1.5)) = 0.85
        _WindXZ ("Wind Bend XZ", Vector) = (0.18, 0.08, 0, 0)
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
            Name "PatchFire3DPass"
            Cull Front
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Heat;
                float _Spread;
                float _Smoke;
                float4 _WindXZ;
                float _Fade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posOS       : TEXCOORD0;
                float  fogFactor   : TEXCOORD1;
            };

            uint3 fPcg3d(uint3 v)
            {
                v = v * 1664525u + 1013904223u;
                v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
                v ^= v >> 16u;
                v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
                return v;
            }

            float3 fGrad(float x, float y, float z)
            {
                uint3 h = fPcg3d(uint3(asuint((int)floor(x)), asuint((int)floor(y)), asuint((int)floor(z))));
                return float3(h >> 16u) / 32767.5 - 1.0;
            }

            float fNoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = p - i;
                float3 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
                float x0 = i.x, y0 = i.y, z0 = i.z;
                float x1 = x0 + 1.0, y1 = y0 + 1.0, z1 = z0 + 1.0;
                float a = dot(fGrad(x0, y0, z0), f);
                float b = dot(fGrad(x1, y0, z0), f - float3(1, 0, 0));
                float c = dot(fGrad(x0, y1, z0), f - float3(0, 1, 0));
                float d = dot(fGrad(x1, y1, z0), f - float3(1, 1, 0));
                float e = dot(fGrad(x0, y0, z1), f - float3(0, 0, 1));
                float g = dot(fGrad(x1, y0, z1), f - float3(1, 0, 1));
                float h = dot(fGrad(x0, y1, z1), f - float3(0, 1, 1));
                float k = dot(fGrad(x1, y1, z1), f - float3(1, 1, 1));
                return lerp(lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y),
                            lerp(lerp(e, g, u.x), lerp(h, k, u.x), u.y), u.z);
            }

            float fSmax(float a, float b, float k)
            {
                float h = max(k - abs(a - b), 0.0) / k;
                return max(a, b) + h * h * k * 0.25;
            }

            half3 fireRamp(float T)
            {
                half3 c = lerp(half3(0.05, 0.002, 0.0), half3(0.42, 0.028, 0.002), smoothstep(0.0, 0.25, T));
                c = lerp(c, half3(1.1, 0.13, 0.008), smoothstep(0.25, 0.45, T));
                c = lerp(c, half3(1.6, 0.34, 0.018), smoothstep(0.45, 0.65, T));
                c = lerp(c, half3(2.25, 0.90, 0.07), smoothstep(0.65, 0.85, T));
                c = lerp(c, half3(5.0, 3.6, 1.6), smoothstep(0.85, 1.12, T));
                return c;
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

                // Ray vs Unity cylinder (r = 0.5 in XZ, y in [-1, 1])
                float A = dot(rd.xz, rd.xz);
                float B = dot(ro.xz, rd.xz);
                float C = dot(ro.xz, ro.xz) - 0.25;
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
                    float ya = (-1.0 - ro.y) / rd.y;
                    float yb = (1.0 - ro.y) / rd.y;
                    t0 = max(t0, min(ya, yb));
                    t1 = min(t1, max(ya, yb));
                }
                else if (ro.y < -1.0 || ro.y > 1.0) discard;

                if (t1 <= t0) discard;

                float t = _Time.y;
                float flicker = 1.0 + 0.07 * sin(t * 9.5) + 0.05 * sin(t * 21.0 + 1.4);
                float grow = 1.0 + (flicker - 1.0) * 0.55;
                float sp = _Spread;
                float wide = lerp(1.0, sp, 0.5);

                // Five animated flame tongues
                float4 tongues[5];
                tongues[0] = float4( 0.02 * sp,  0.01 * sp, 0.27 * wide, 1.55 * grow);
                tongues[1] = float4( 0.16 * sp,  0.07 * sp, 0.20 * wide, 1.25 * grow);
                tongues[2] = float4(-0.09 * sp,  0.17 * sp, 0.19 * wide, 1.15 * grow);
                tongues[3] = float4(-0.17 * sp, -0.06 * sp, 0.20 * wide, 1.35 * grow);
                tongues[4] = float4( 0.06 * sp, -0.17 * sp, 0.18 * wide, 1.08 * grow);

                float2 sway[5];
                sway[0] = float2(0.05 * cos(t * 2.1 + 0.3), 0.05 * sin(t * 2.6 + 1.0));
                sway[1] = float2(0.08 + 0.06 * cos(t * 3.1 + 2.2), 0.03 + 0.06 * sin(t * 2.0 + 0.5));
                sway[2] = float2(-0.05 + 0.07 * cos(t * 2.5 + 4.0), 0.08 + 0.06 * sin(t * 3.5 + 2.9));
                sway[3] = float2(-0.09 + 0.06 * cos(t * 2.0 + 5.6), -0.03 + 0.07 * sin(t * 2.9 + 4.1));
                sway[4] = float2(0.03 + 0.07 * cos(t * 4.0 + 1.4), -0.09 + 0.06 * sin(t * 2.5 + 5.5));

                float jitter = frac(sin(dot(IN.positionHCS.xy, float2(12.9898, 78.233))) * 43758.5453);
                const int STEPS = 28;
                float dt = (t1 - t0) / STEPS;
                float3 col = float3(0, 0, 0);
                float T = 1.0;

                for (int s = 0; s < STEPS; s++)
                {
                    if (T < 0.02) break;
                    float tau = t0 + (s + jitter) * dt;
                    float3 pOS = ro + rd * tau;

                    // Map Unity cylinder [-0.5..0.5, -1..1] -> flame space [r<=0.8, y=0..2.4]
                    float yNorm = saturate((pOS.y + 1.0) * 0.5);
                    float y = yNorm * 2.35;
                    float bend = y * (0.18 + 0.25 * y);
                    float3 p = float3(pOS.x * 1.48 - _WindXZ.x * bend, y, pOS.z * 1.48 - _WindXZ.y * bend);
                    float v = y - 0.14 * y * y;
                    float h = saturate(y * 0.52);

                    float wn = fNoise(float3(p.x * 1.7 + 0.3 * cos(t), v * 1.3 - t * 2.8, p.z * 1.7 + 0.3 * sin(t)));
                    float ang = wn * 6.283185 * 1.25;
                    float3 q = float3(p.x + cos(ang) * lerp(0.015, 0.20, h * h), y, p.z + sin(ang) * lerp(0.015, 0.20, h * h));

                    float bodyR = max(0.05, 0.34 - y * 0.24);
                    float sdf = bodyR - length(q.xz);
                    for (int k = 0; k < 5; k++)
                    {
                        float4 tg = tongues[k];
                        float u = max(y, 0.0) / tg.w;
                        float2 c = tg.xy * (1.0 - 0.58 * min(y, 1.0)) + sway[k] * y * min(y, 1.2);
                        float tr = u < 1.0 ? tg.z * (1.0 - u) * sqrt(max(1.0 - u, 0.0)) * (1.0 + 1.15 * u) : -(y - tg.w);
                        sdf = fSmax(sdf, tr - length(q.xz - c), 0.06);
                    }

                    float n2 = fNoise(float3(q.x * 2.9, v * 1.8 - t * 4.2, q.z * 2.9));
                    float n3 = fNoise(float3(q.x * 6.2, v * 3.8 - t * 9.0, q.z * 6.2));
                    float f = sdf + lerp(0.11, 0.24, h) * n2 + lerp(0.09, 0.13, h) * lerp(n3 * 1.2, 0.35 - abs(n3) * 2.0, smoothstep(0.12, 0.55, h)) - 0.04;
                    f -= 0.24 * (1.0 - smoothstep(0.0, 0.16, y + 0.10 * n2));
                    f *= (1.0 - smoothstep(1.35, 1.95, y));

                    // Radial boundary softening inside proxy cylinder
                    float rProxy = length(pOS.xz);
                    float cylFade = 1.0 - smoothstep(0.36, 0.50, rProxy);

                    if (f > 0.0 && cylFade > 0.01)
                    {
                        float streak = 1.0 - min(abs(fNoise(float3((q.x + n2 * 0.1) * 9.5, v * 1.8 - t * 6.5, (q.z - n2 * 0.1) * 9.5))) * 3.0, 1.0);
                        float dens = smoothstep(0.0, 0.025, f) * lerp(0.42, 1.0, streak) * cylFade * 6.2;
                        float cool = 1.0 - smoothstep(0.02, 1.65, y);
                        float temp = (0.22 + 0.36 * cool + 0.42 * streak) * lerp(0.45, 1.0, smoothstep(0.0, 0.04, f));
                        temp += 0.38 * exp(-dot(p.xz, p.xz) * 40.0 - y * y * 12.0);
                        temp *= clamp(0.75 + 0.35 * _Heat, 0.5, 1.35);

                        float stepAlpha = 1.0 - exp(-dens * dt * 1.65);
                        col += T * stepAlpha * fireRamp(temp) * _Heat;
                        T *= (1.0 - stepAlpha);
                    }
                    else if (_Smoke > 0.01 && y > 0.85 && cylFade > 0.01)
                    {
                        float smokeMask = smoothstep(0.85, 1.35, y) * (1.0 - smoothstep(1.85, 2.35, y)) * cylFade;
                        float ns = fNoise(float3(p.x * 2.5, y * 1.4 - t * 2.4, p.z * 2.5));
                        float sd = (0.24 - length(p.xz) + 0.22 * ns) * smokeMask * _Smoke;
                        if (sd > 0.0)
                        {
                            float sa = 1.0 - exp(-sd * dt * 5.2);
                            half3 smokeCol = lerp(half3(0.14, 0.10, 0.08), half3(0.04, 0.035, 0.032), smoothstep(1.0, 2.1, y));
                            col += T * sa * smokeCol;
                            T *= (1.0 - sa);
                        }
                    }
                }

                float fade = saturate(_Fade);
                float alpha = saturate((1.0 - T) * fade);
                if (alpha <= 0.002) discard;

                col *= fade;
                float fogAmount = saturate(ComputeFogFactor(IN.positionHCS.z));
                col *= fogAmount;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
