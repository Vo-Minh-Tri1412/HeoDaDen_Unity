Shader "VfxLab/Ingredient"
{
    Properties
    {
        _BaseMap("Asset texture", 2D) = "white" {}
        [HDR]_Tint("Tint", Color) = (1, 1, 1, 1)
        _Visibility("Visibility", Float) = 1
        _MaskChannel("Mask channel: 0 red, 1 alpha", Float) = 1
        _KeepColor("Texture color", Range(0, 1)) = 0
        _Erosion("Mask erosion", Range(0, 0.9)) = 0
        _MaskGain("Mask opacity gain", Float) = 1
        _Core("HDR mask core", Range(0, 2)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Visibility;
                float _MaskChannel;
                float _KeepColor;
                float _Erosion;
                float _MaskGain;
                float _Core;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half mask = lerp(tex.r, tex.a, _MaskChannel);
                half coverage = saturate((mask - _Erosion * (1 + (1 - i.color.a) * 0.45)) / (1 - _Erosion));
                half3 color = lerp(1, tex.rgb, _KeepColor) * _Tint.rgb * i.color.rgb;
                color *= 1 + _Core * smoothstep(0.44, 0.94, mask);
                return half4(color, saturate(coverage * _MaskGain) * _Tint.a * i.color.a * _Visibility);
            }
            ENDHLSL
        }
    }
}

