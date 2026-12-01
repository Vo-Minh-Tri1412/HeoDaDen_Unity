Shader "MochiGrove/VFX/MeadowFootContact"
{
    Properties
    {
        _Dust ("Dust", Color) = (0.64, 0.53, 0.31, 0.46)
        _Grass ("Grass", Color) = (0.48, 0.61, 0.29, 0.62)
        [PerRendererData] _Phase ("Phase", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "FootContact"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Dust;
                half4 _Grass;
                float _Phase;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float Lobe(float2 p, float2 center, float2 radii)
            {
                return 1.0 - smoothstep(0.43, 1.0, length((p - center) / radii));
            }

            float Blade(float2 p, float2 root, float2 tip)
            {
                float2 axis = tip - root;
                float t = saturate(dot(p - root, axis) / dot(axis, axis));
                return 1.0 - smoothstep(0.007, 0.016 + (1.0 - t) * 0.022, length(p - root - t * axis));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float t = saturate(_Phase);
                float spread = 0.43 + 0.48 * (1.0 - (1.0 - t) * (1.0 - t));
                p /= spread;

                float dust = max(Lobe(p, float2(0.04, -0.01), float2(0.75, 0.40)) * 0.71,
                    Lobe(p, float2(-0.39, 0.21), float2(0.41, 0.34)));
                dust = max(dust, Lobe(p, float2(0.43, -0.17), float2(0.47, 0.33)) * 0.73);
                dust *= lerp(0.56, 1.0, smoothstep(0.0, 0.13, t)) * (1.0 - smoothstep(0.16, 1.0, t)) * _Dust.a;

                float2 drift = float2(-0.13, 0.20) * t;
                float grass = Blade(p - drift, float2(-0.36, 0.15), float2(-0.62, 0.54));
                grass = max(grass, Blade(p + drift, float2(0.45, -0.20), float2(0.68, -0.52)) * 0.78);
                grass *= lerp(0.69, 1.0, smoothstep(0.0, 0.08, t)) * (1.0 - smoothstep(0.10, 0.51, t)) * _Grass.a;

                float alpha = grass + dust * (1.0 - grass);
                float3 rgb = (_Grass.rgb * grass + _Dust.rgb * dust * (1.0 - grass)) / max(alpha, 0.0001);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
