// Adapted to Unity 6 URP from patch/elements & patch/soil-and-grass (MIT License).
Shader "Custom/Patch/DynamicMatter"
{
    Properties
    {
        _Mode ("Mode (0=Soil, 1=Water)", Float) = 0
        _BaseColor ("Primary Color", Color) = (0.36, 0.25, 0.16, 1)
        _AccentColor ("Secondary Color", Color) = (0.24, 0.22, 0.17, 1)
        _FoamColor ("Water Highlight / Rim", Color) = (0.80, 0.94, 0.98, 1)
        _Scale ("World Noise Scale", Float) = 1.6
        _WaveSpeed ("Wave Speed", Float) = 1.8
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "PatchDynamicMatterPass"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Mode;
                half4 _BaseColor;
                half4 _AccentColor;
                half4 _FoamColor;
                float _Scale;
                float _WaveSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half3  normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posWS       : TEXCOORD0;
                half3  normalWS    : TEXCOORD1;
                float  fogFactor   : TEXCOORD2;
            };

            float hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float vnoise3(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = hash31(i + float3(0,0,0));
                float n100 = hash31(i + float3(1,0,0));
                float n010 = hash31(i + float3(0,1,0));
                float n110 = hash31(i + float3(1,1,0));
                float n001 = hash31(i + float3(0,0,1));
                float n101 = hash31(i + float3(1,0,1));
                float n011 = hash31(i + float3(0,1,1));
                float n111 = hash31(i + float3(1,1,1));
                return lerp(
                    lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y),
                    lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y),
                    f.z);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionHCS = TransformWorldToHClip(OUT.posWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 p = IN.posWS;
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(GetCameraPositionWS() - p);
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));

                if (_Mode > 0.5)
                {
                    float t = _Time.y * _WaveSpeed;
                    float w1 = vnoise3(float3(p.xz * _Scale, t * 0.45));
                    float w2 = vnoise3(float3(p.zx * _Scale * 1.6 + 5.2, -t * 0.55));
                    half3 waveN = normalize(half3(N.x + (w1 - 0.5) * 0.35, max(0.75h, N.y), N.z + (w2 - 0.5) * 0.35));

                    half fresnel = pow(1.0h - saturate(dot(V, waveN)), 3.0h);
                    half3 skyEnv = max(SampleSH(reflect(-V, waveN)), half3(0.28h, 0.44h, 0.56h));
                    half caustic = smoothstep(0.62, 0.86, 1.0 - abs(w1 - w2) * 3.0);

                    half3 waterCol = lerp(_BaseColor.rgb, _AccentColor.rgb, (half)w1);
                    waterCol = lerp(waterCol, skyEnv, fresnel * 0.62h);
                    waterCol += _FoamColor.rgb * (caustic * 0.24h + fresnel * 0.16h);

                    half ndl = saturate(dot(waveN, sun.direction) * 0.65h + 0.35h);
                    half3 halfVec = normalize(sun.direction + V);
                    half spec = pow(saturate(dot(waveN, halfVec)), 48.0h) * sun.shadowAttenuation;
                    half3 lit = waterCol * (SampleSH(waveN) * 0.65h + sun.color * ndl * lerp(0.35h, 1.0h, sun.shadowAttenuation)) + sun.color * spec * 0.45h;
                    lit = MixFog(lit, IN.fogFactor);
                    return half4(lit, 1.0h);
                }

                // Soil & rocky stratified mound
                float macro = vnoise3(p * (_Scale * 0.75));
                float grain = vnoise3(p * (_Scale * 2.6) + 9.4);
                float strata = sin(p.y * 10.0 + macro * 4.5) * 0.5 + 0.5;
                half3 bump = half3((grain - 0.5) * 0.38, 0.0, (macro - 0.5) * 0.38);
                half3 soilN = normalize(N + bump);

                half slope = 1.0h - saturate(soilN.y);
                half3 albedo = lerp(_BaseColor.rgb, _AccentColor.rgb, saturate((half)macro * 0.7h + slope * 0.45h));
                albedo *= lerp(0.76h, 1.16h, (half)(grain * 0.65 + strata * 0.35));

                half ndl = saturate(dot(soilN, sun.direction) * 0.82h + 0.18h);
                half3 lit = albedo * (SampleSH(soilN) * 0.90h + sun.color * ndl * lerp(0.30h, 1.02h, sun.shadowAttenuation));
                lit = MixFog(lit, IN.fogFactor);
                return half4(lit, 1.0h);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
