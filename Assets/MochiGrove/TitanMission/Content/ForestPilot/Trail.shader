Shader "MochiGrove/ForestPilot/Trail"
{
    Properties
    {
        _BaseMap("Soil", 2D) = "white" {}
        _Tint("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back
            Offset -1,-1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half2 fade : TEXCOORD3;
            };

            Varyings Vert(Attributes p)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(p.positionOS.xyz);
                // Terrain uses coarser visual geometry from a high camera. Keep the surface band
                // above that approximation while preserving exact ground clearance at walking height.
                float cameraHeight = max(0, GetCameraPositionWS().y - o.positionWS.y);
                float3 rasterPosition = o.positionWS + float3(0, .95 * smoothstep(15.0, 170.0, cameraHeight), 0);
                o.positionCS = TransformWorldToHClip(rasterPosition);
                o.normalWS = TransformObjectToWorldNormal(p.normalOS);
                o.uv = p.uv;
                o.fade = half2(p.color.a, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _Tint.rgb;
                half3 lit = baseColor * (max(SampleSH(n), .20h) + sun.color * saturate(dot(sun.direction, n)) * sun.shadowAttenuation * .68h);
                return half4(MixFog(lit, i.fade.y), i.fade.x * _Tint.a);
            }
            ENDHLSL
        }
    }
}
