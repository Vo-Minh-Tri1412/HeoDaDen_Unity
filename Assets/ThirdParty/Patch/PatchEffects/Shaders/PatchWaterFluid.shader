// Ported to Unity 6 URP from patch/elements Water (MIT License): dynamic rippling water crest & foam.
Shader "Custom/Patch/WaterFluid"
{
    Properties
    {
        _DeepColor ("Deep Absorption Color", Color) = (0.04, 0.32, 0.62, 1.0)
        _ShallowColor ("In-Scatter Cyan", Color) = (0.14, 0.74, 0.94, 1.0)
        _FoamColor ("Aerated Foam Color", Color) = (0.90, 0.97, 1.0, 1.0)
        _WaveAmp ("Wobble Amplitude", Range(0.0, 0.2)) = 0.07
        _Intensity ("Specular & Glow", Range(0.5, 3.0)) = 1.65
        _Fade ("Opacity Fade", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+14"
        }

        Pass
        {
            Name "PatchWaterFluidPass"
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _FoamColor;
                float _WaveAmp;
                float _Intensity;
                float _Fade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posOS       : TEXCOORD0;
                float3 worldPos    : TEXCOORD1;
                float3 normalWS    : TEXCOORD2;
                float2 uv          : TEXCOORD3;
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
                float t = _Time.y;
                float wob = sin(IN.positionOS.x * 5.0 + t * 7.5) * cos(IN.positionOS.z * 5.0 - t * 6.0) * _WaveAmp;
                float3 p = IN.positionOS.xyz + IN.normalOS * wob;
                OUT.posOS = p;
                OUT.worldPos = TransformObjectToWorld(p);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionHCS = TransformWorldToHClip(OUT.worldPos);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);
                float t = _Time.y;
                float n1 = vnoise(IN.posOS * 4.5 + float3(0, -t * 2.2, 0));
                float n2 = vnoise(IN.posOS * 11.0 + float3(n1, -t * 4.1, 0));

                float3 N = normalize(IN.normalWS + float3(n2 - 0.5, 0.25, n1 - 0.5) * 0.45);
                if (dot(N, V) < 0.0) N = -N;
                float NoV = saturate(dot(N, V));
                float fresnel = 0.04 + 0.96 * pow(1.0 - NoV, 4.0);

                Light mainLight = GetMainLight();
                float3 H = normalize(mainLight.direction + V);
                float spec = pow(saturate(dot(N, H)), 110.0) * 3.0;

                float crestFoam = smoothstep(0.55, 0.94, IN.uv.y + (n1 - 0.4) * 0.45);
                half3 waterCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(0.35 + n1 * 0.55 + (1.0 - NoV) * 0.35));
                half3 skyCol = SampleSH(reflect(-V, N)) + half3(0.52, 0.80, 1.0);
                half3 rgb = lerp(waterCol, skyCol + spec * _Intensity, fresnel);
                rgb = lerp(rgb, _FoamColor.rgb * 1.15, crestFoam * 0.88);

                float fade = saturate(_Fade);
                float edgeSoft = saturate(lerp(0.65, 0.96, fresnel + crestFoam * 0.5));
                float alpha = saturate(edgeSoft * fade);
                rgb = MixFog(rgb * alpha * fade, IN.fogFactor);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
