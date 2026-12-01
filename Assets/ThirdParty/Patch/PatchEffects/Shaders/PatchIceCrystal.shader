// Ported to Unity 6 URP from patch/elements SHARD_FRAG (MIT License): faceted glacial crystal with interior cracks & rime.
Shader "Custom/Patch/IceCrystal"
{
    Properties
    {
        _Color ("Deep Glacial Tint", Color) = (0.14, 0.62, 0.92, 1.0)
        _GlowColor ("Core & Frost Glow", Color) = (0.62, 0.96, 1.0, 1.0)
        _RimColor ("Rime Edge Color", Color) = (0.88, 0.96, 1.0, 1.0)
        _GlintPower ("Glint Intensity", Range(0.0, 4.0)) = 2.0
        _Intensity ("HDR Gain", Range(0.5, 4.0)) = 1.9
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
            Name "PatchIceCrystalPass"
            Cull Back
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _GlowColor;
                half4 _RimColor;
                float _GlintPower;
                float _Intensity;
                float _Fade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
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
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);
                if (dot(N, V) < 0.0) N = -N;

                float NoV = saturate(dot(N, V));
                float fresnel = 0.06 + 0.94 * pow(1.0 - NoV, 3.2);

                // Interior ice fractures & suspended air pockets along refracted ray
                float3 R = refract(-V, N, 1.0 / 1.31);
                float interior = 0.0;
                for (int i = 1; i <= 3; i++)
                {
                    float3 q = (IN.posOS + R * (float(i) * 0.14)) * 7.5;
                    float n = vnoise(q);
                    float bubble = vnoise(q * 3.1 + 1.37);
                    float crack = smoothstep(0.06, 0.0, abs(n - 0.52)) * 1.4;
                    float spot = smoothstep(0.84, 0.95, bubble) * 1.6;
                    interior += (crack + spot) * (1.0 - float(i) * 0.2);
                }

                float rimeNoise = vnoise(IN.posOS * 6.5);
                float frost = saturate(pow(1.0 - NoV, 2.0) * 0.72 + (1.0 - IN.vCol.r) * 0.55 * rimeNoise);
                float3 glintCell = floor(IN.posOS * 24.0 + floor(V * 4.0) * 7.0);
                float gh = hash31(glintCell);
                float tw = pow(0.5 + 0.5 * sin(_Time.y * 8.0 + gh * 40.0), 6.0);
                float glint = step(0.88, gh) * tw * _GlintPower;

                Light mainLight = GetMainLight();
                float3 H = normalize(mainLight.direction + V);
                float spec = pow(saturate(dot(N, H)), 84.0) * 2.4;
                float ndl = saturate(dot(N, mainLight.direction) * 0.55 + 0.45);

                half3 body = _Color.rgb * (0.48 + 0.72 * ndl) + _GlowColor.rgb * (interior * 0.42 + IN.vCol.r * 0.34);
                half3 skyRefl = SampleSH(reflect(-V, N)) * 0.85 + half3(0.45, 0.80, 1.0);
                half3 rgb = lerp(body, skyRefl + spec, fresnel);
                rgb = lerp(rgb, _RimColor.rgb * (0.78 + 0.42 * ndl), frost * 0.65);
                rgb += _GlowColor.rgb * (0.40 * pow(1.0 - NoV, 2.2) + glint) * _Intensity;

                float fade = saturate(_Fade);
                float alpha = saturate(lerp(0.84, 0.98, fresnel + frost * 0.35) * fade);
                rgb = MixFog(rgb, IN.fogFactor);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
