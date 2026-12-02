Shader "MochiGrove/VFX/FrostProjectile"
{
    Properties
    {
        _Profile ("Profile (0 Crystal, 1 Ribbon, 2 Flake, 3 Release)", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination Blend", Float) = 0
        [Toggle] _ZWrite ("Depth Write", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Frost"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Profile;
                float _SrcBlend;
                float _DstBlend;
                float _ZWrite;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = input.color;
                if (_Profile < 0.5)
                    return color;

                if (_Profile < 1.5)
                {
                    float radius = abs(input.uv.y * 2.0 - 1.0);
                    float thread = 1.0 - smoothstep(0.08, 0.24, radius);
                    float veil = 1.0 - smoothstep(0.28, 0.96, radius);
                    color.a *= max(thread, veil * 0.57);
                    color.rgb = lerp(color.rgb, half3(0.73, 0.94, 1.0), thread);
                    return color;
                }

                float2 p = abs(input.uv * 2.0 - 1.0);
                if (_Profile < 2.5)
                {
                    float diamond = p.x * 1.9 + p.y;
                    color.a *= 1.0 - smoothstep(0.74, 0.93, diamond);
                    return color;
                }

                float edge = abs(p.x * 0.87 + p.y - 0.66);
                float halo = (1.0 - smoothstep(0.035, 0.16, edge)) * (1.0 - p.y) * 0.46;
                float gleam = 1.0 - smoothstep(0.78, 1.0, min(p.x * 7 + p.y, p.y * 4.5 + p.x));
                color.a *= max(halo, gleam);
                return color;
            }
            ENDHLSL
        }
    }
}
