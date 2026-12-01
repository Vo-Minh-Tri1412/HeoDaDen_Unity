Shader "MochiGrove/Corridor/Short grass"
{
    Properties { _MainTex("Short grass strips",2D)="white"{} }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout"}
        Cull Off ZWrite On
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            struct I {float4 p:POSITION;float2 uv:TEXCOORD0;half4 c:COLOR;};
            struct O {float4 p:SV_POSITION;float2 uv:TEXCOORD0;half3 c:TEXCOORD1;float3 w:TEXCOORD2;};
            O Vert(I v)
            {
                O o;o.w=TransformObjectToWorld(v.p.xyz);
                float distanceToEye=distance(GetCameraPositionWS(),o.w);
                float visibility=1-smoothstep(13.0,30.0,distanceToEye);
                o.w.y-=(1-visibility)*v.uv.y*.102;
                o.w.x+=v.uv.y*.009*visibility*sin(_Time.y*1.75+o.w.z*.72+o.w.x*.84);
                o.p=TransformWorldToHClip(o.w);o.uv=v.uv;o.c=v.c.rgb;return o;
            }
            half4 Frag(O s):SV_Target
            {
                half4 blades=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,s.uv);
                clip(blades.a-.42h);
                Light sun=GetMainLight(TransformWorldToShadowCoord(s.w));
                half3 fill=half3(.39,.47,.46);
                half3 lit=SRGBToLinear(s.c)*(.67+.50*blades.g)*
                    (fill+sun.color*(.31+.55*saturate(sun.direction.y))*lerp(.18,1,sun.shadowAttenuation));
                return half4(lit,1);
            }
            ENDHLSL
        }
    }
}