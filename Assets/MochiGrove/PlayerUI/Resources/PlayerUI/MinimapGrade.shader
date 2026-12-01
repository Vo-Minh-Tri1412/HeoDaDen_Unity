Shader "MochiGrove/UI/MinimapGrade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Map", 2D) = "white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"

            struct Attributes
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Interpolators
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            sampler2D _MainTex;

            Interpolators Vert(Attributes input)
            {
                Interpolators output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Interpolators input) : SV_Target
            {
                half4 sample = tex2D(_MainTex, input.uv);
                half3 terrain = sample.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    terrain = LinearToGammaSpace(terrain);
                #endif
                half luma = dot(terrain, half3(.2126, .7152, .0722));
                half3 graded = lerp(half3(.082, .067, .124), half3(.39, .337, .49), smoothstep(.11, .9, luma));
                half river = saturate((terrain.b - max(terrain.r, terrain.g)) * 1.8);
                graded = lerp(graded, half3(.30, .32, .49), river * .5);
                #ifndef UNITY_COLORSPACE_GAMMA
                    graded = GammaToLinearSpace(graded);
                #endif
                half4 result = half4(graded, sample.a) * input.color;
                #ifdef UNITY_UI_ALPHACLIP
                    clip(result.a - .001);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
