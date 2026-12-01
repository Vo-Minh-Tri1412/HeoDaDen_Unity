Shader "MochiGrove/Corridor/Ridgeline"
{
    Properties { _MainTex("Crown silhouette",2D)="white"{} }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout"}
        Cull Off ZWrite On
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct Input {float4 p:POSITION;float2 uv:TEXCOORD0;half4 c:COLOR;};
            struct Output {float4 p:SV_POSITION;float2 uv:TEXCOORD0;half4 c:COLOR;float d:TEXCOORD1;};
            Output Vert(Input v){Output o;float3 w=TransformObjectToWorld(v.p.xyz);o.p=TransformWorldToHClip(w);o.d=distance(w,GetCameraPositionWS());o.c=v.c;o.uv=v.uv;return o;}
            half4 Frag(Output i):SV_Target
            {
                half4 leaf=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                clip(leaf.a-.39);
                half3 tint=leaf.rgb*i.c.rgb*1.32;
                half haze=.64*(1-exp2(-i.d*.0029));
                return half4(lerp(tint,half3(.18,.32,.38),haze),1);
            }
            ENDHLSL
        }
    }
}