Shader "MochiGrove/Corridor/Alpine daylight"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct SkyVertex { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };

            SkyVertex Vertex(float4 position : POSITION)
            {
                SkyVertex result;
                result.position = TransformObjectToHClip(position.xyz);
                result.direction = position.xyz;
                return result;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031, .1030, .0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                    lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half4 Fragment(SkyVertex input) : SV_Target
            {
                float3 ray = normalize(input.direction);
                float3 sunDir = normalize(_MainLightPosition.xyz);
                float sunDot = saturate(dot(ray, sunDir));

                // Separate upper sky & lower earthy ground hemisphere so SampleSH shadows get warm/earthy bottom bounce instead of upside-down sky
                float3 horizonCol = float3(0.76, 0.82, 0.86);
                float3 zenithCol = float3(0.09, 0.30, 0.60);
                float3 midSkyCol = float3(0.32, 0.57, 0.80);
                float up = saturate(ray.y);
                float3 upperSky = lerp(horizonCol, midSkyCol, smoothstep(0.0, 0.24, up));
                upperSky = lerp(upperSky, zenithCol, smoothstep(0.18, 0.85, up));

                float3 groundNadir = float3(0.14, 0.17, 0.15);
                float3 sky = ray.y >= 0.0
                    ? upperSky
                    : lerp(horizonCol, groundNadir, smoothstep(0.0, 0.35, -ray.y));

                // Sun disc & golden Mie atmospheric glow aligned to main light
                float horizonGlow = (1.0 - smoothstep(0.0, 0.42, abs(ray.y))) * pow(sunDot, 2.2);
                sky += float3(1.0, 0.80, 0.52) * (horizonGlow * 0.28 + pow(sunDot, 10.0) * 0.32);
                float sunDisc = smoothstep(0.9982, 0.9996, sunDot);
                sky += float3(1.0, 0.95, 0.84) * (sunDisc * 2.2 * step(-0.02, ray.y));

                // Sunlit clouds with cool slate undersides & warm silver-gold rims
                if (ray.y > 0.005)
                {
                    float height = up;
                    float2 p = float2(dot(ray.xz, float2(5.25, 2.35)),
                        height * 8.0 + dot(ray.xz, float2(-.88, 2.21)));
                    p += float2(_Time.y * .006, 3.4);
                    float cloud = Noise(p) * .55 + Noise(p * 2.14 + 7.2) * .27 +
                        Noise(p * 4.39 - 8.1) * .12 + Noise(p * 8.93) * .06;
                    float layer = smoothstep(.018, .14, height) * (1 - smoothstep(.56, .83, height));
                    float cover = smoothstep(.43, .70, cloud) * layer;
                    float sunRim = saturate(pow(sunDot, 3.0) * 0.65 + smoothstep(.44, .81, cloud) * 0.55);
                    float3 cloudBase = lerp(float3(0.42, 0.54, 0.68), float3(0.98, 0.96, 0.90), sunRim);
                    cloudBase += float3(0.25, 0.18, 0.08) * pow(sunDot, 6.0) * (1.0 - smoothstep(.55, .85, cloud));
                    sky = lerp(sky, cloudBase, cover * .92);
                }

                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
