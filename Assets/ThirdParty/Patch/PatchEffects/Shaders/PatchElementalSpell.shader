// Adapted to Unity 6 URP from patch/elements (Ultra Elements, MIT) and patch/abilities (MIT).
Shader "Custom/Patch/ElementalSpell"
{
    Properties
    {
        _CoreColor ("Core HDR Color", Color) = (0.65, 0.90, 1.0, 1.0)
        _RimColor ("Corona Rim Color", Color) = (0.18, 0.62, 1.0, 1.0)
        _ScrollSpeed ("Swirl Speed", Range(0.2, 6.0)) = 2.6
        _Turbulence ("Plasma Turbulence", Range(1.0, 10.0)) = 4.2
        _FresnelPower ("Fresnel Rim Power", Range(0.5, 5.0)) = 2.0
        _Intensity ("HDR Gain", Range(0.5, 4.5)) = 2.1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PatchElementalCore"
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _RimColor;
                float _ScrollSpeed;
                float _Turbulence;
                float _FresnelPower;
                float _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posOS       : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float3 posWS       : TEXCOORD2;
                float  fogFactor   : TEXCOORD3;
            };

            float hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float vnoise(float3 p)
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
                float t = _Time.y * _ScrollSpeed;
                float disp = (vnoise(IN.positionOS.xyz * _Turbulence + float3(0, -t, t * 0.4)) - 0.5) * 0.14;
                float3 displaced = IN.positionOS.xyz + IN.normalOS * disp;
                OUT.posOS = displaced;
                OUT.posWS = TransformObjectToWorld(displaced);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionHCS = TransformWorldToHClip(OUT.posWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - IN.posWS);
                float3 N = normalize(IN.normalWS);
                float ndv = saturate(abs(dot(N, V)));
                float rim = pow(1.0 - ndv, _FresnelPower);

                float t = _Time.y * _ScrollSpeed;
                float3 samplePos = IN.posOS * _Turbulence + float3(sin(t * 0.7), -t, cos(t * 0.5));
                float n1 = vnoise(samplePos);
                float n2 = vnoise(samplePos * 2.3 + n1 * 1.4 - t * 0.6);
                float streak = 1.0 - smoothstep(0.02, 0.34, abs(n1 - n2));

                float coreMask = smoothstep(0.15, 0.95, ndv * 0.75 + streak * 0.45);
                half3 rgb = lerp(_RimColor.rgb, _CoreColor.rgb, coreMask);
                rgb += _CoreColor.rgb * streak * 0.65;
                rgb *= _Intensity * (0.75 + 0.55 * rim + 0.35 * streak);

                float alpha = saturate(coreMask * 0.78 + rim * 0.55 + streak * 0.22);
                float fogAmount = saturate(ComputeFogFactor(IN.positionHCS.z));
                rgb = lerp(rgb, MixFog(float3(0, 0, 0), IN.fogFactor) * alpha, 1.0 - fogAmount);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
