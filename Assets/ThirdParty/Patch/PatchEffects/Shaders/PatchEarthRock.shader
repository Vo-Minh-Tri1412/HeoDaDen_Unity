// Ported to Unity 6 URP from patch/elements Earth BOULDER_ALBEDO & BOULDER_EMIT (MIT License).
Shader "Custom/Patch/EarthRock"
{
    Properties
    {
        _RockColor ("Basalt Rock Albedo", Color) = (0.34, 0.29, 0.25, 1.0)
        _AshColor ("Highlight Crust Color", Color) = (0.52, 0.44, 0.36, 1.0)
        _MagmaColor ("Magma Seam Glow", Color) = (1.0, 0.36, 0.04, 1.0)
        _HotColor ("Molten Core Glow", Color) = (1.0, 0.85, 0.32, 1.0)
        _Heat ("Magma Seam Heat", Range(0.0, 3.0)) = 1.65
        _Fade ("Opacity Fade", Range(0.0, 1.0)) = 1.0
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
            Name "PatchEarthRockForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RockColor;
                half4 _AshColor;
                half4 _MagmaColor;
                half4 _HotColor;
                float _Heat;
                float _Fade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR; // r = fracture seam, g = cavity AO
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posOS       : TEXCOORD0;
                float3 worldPos    : TEXCOORD1;
                float3 normalWS    : TEXCOORD2;
                float4 vCol        : TEXCOORD3;
                float  fogFactor   : TEXCOORD4;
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
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionHCS = TransformWorldToHClip(OUT.worldPos);
                OUT.vCol = IN.color;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 o = IN.posOS;
                float nA = vnoise(o * 2.4);
                float nB = vnoise(o * 7.8 + 0.37);
                float strata = sin(o.y * 14.0 + nA * 3.0) * 0.5 + 0.5;
                float craze = smoothstep(0.035, 0.0, abs(nB - 0.5)) * smoothstep(0.35, 0.65, nA);
                float seam = saturate(IN.vCol.r * smoothstep(0.22, 0.72, nA + 0.25 * nB) + craze * 0.55);

                half3 crust = lerp(_RockColor.rgb, _AshColor.rgb, saturate(strata * 0.55 + nB * 0.45));
                crust *= lerp(0.45, 1.05, IN.vCol.g) * (1.0 - 0.75 * seam);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.worldPos));
                float3 N = normalize(IN.normalWS + float3(nB - 0.5, 0, nA - 0.5) * 0.25);
                float ndl = saturate(dot(N, mainLight.direction) * 0.65 + 0.35);
                half3 sh = max(SampleSH(N), half3(0.18, 0.19, 0.22));
                half3 lit = crust * (sh + mainLight.color * (ndl * lerp(0.12h, 1.0h, mainLight.shadowAttenuation)));

                float glow = seam * _Heat * saturate(_Fade);
                half3 magma = lerp(_MagmaColor.rgb, _HotColor.rgb, smoothstep(0.55, 0.95, seam)) * glow * (0.85 + 0.15 * sin(_Time.y * 6.5));
                lit = MixFog(lit + magma, IN.fogFactor);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }
    }
}
