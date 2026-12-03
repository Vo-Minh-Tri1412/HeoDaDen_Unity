Shader "MochiGrove/Review Valley Fog"
{
    Properties
    {
        [NoScaleOffset] _ValleyField("Valley height and enclosure", 2D) = "black" {}
        _MistColor("Mist colour", Color) = (0.74, 0.83, 0.91, 1)
        _AerialDensity("Distance haze", Range(0, 0.003)) = 0.00065
        _Density("Valley density", Range(0, 0.03)) = 0.014
        _MistHeight("Mist thickness (m)", Float) = 34
        [HideInInspector] _FieldRect("Field rect", Vector) = (0, 0, 1, 1)
        [HideInInspector] _HeightRange("Height range", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+30" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull Off
            ZTest Always
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_ValleyField);
            SAMPLER(sampler_ValleyField);
            CBUFFER_START(UnityPerMaterial)
                float4 _FieldRect;
                float4 _HeightRange;
                half4 _MistColor;
                half _AerialDensity;
                half _Density;
                half _MistHeight;
            CBUFFER_END

            float4 Vert(float3 position : POSITION) : SV_POSITION
            {
                return float4(position.xy * 2, 0, 1);
            }

            half4 Frag(float4 position : SV_POSITION) : SV_Target
            {
                if (unity_OrthoParams.w > 0.5) return 0;
                float2 uv = GetNormalizedScreenSpaceUV(position);
                float rawDepth = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    if (rawDepth <= 0.000001) return 0;
                #else
                    if (rawDepth >= 0.999999) return 0;
                    rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, rawDepth);
                #endif

                float3 end = ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP);
                float3 ray = end - _WorldSpaceCameraPos;
                float lengthToGround = length(ray);
                float distanceInMist = min(lengthToGround, 1250.0);
                float stepSize = distanceInMist / 16.0;
                float3 stepWS = ray * (stepSize / max(lengthToGround, 0.01));
                float3 sampleWS = _WorldSpaceCameraPos + stepWS * 0.5;
                float opticalDepth = 0;
                [loop]
                for (int i = 0; i < 16; i++, sampleWS += stepWS)
                {
                    float2 fieldUV = (sampleWS.xz - _FieldRect.xy) * _FieldRect.zw;
                    float2 edge = min(fieldUV, 1.0 - fieldUV);
                    float fade = smoothstep(0, 0.09, min(edge.x, edge.y));
                    float2 field = SAMPLE_TEXTURE2D_LOD(_ValleyField, sampler_ValleyField, fieldUV, 0).rg;
                    float floorY = _HeightRange.x + field.x * _HeightRange.y;
                    float aboveFloor = sampleWS.y - floorY;
                    float height = _MistHeight * (0.45 + field.y * 0.85);
                    float mist = smoothstep(-12, 2, aboveFloor) * (1 - smoothstep(0, height, aboveFloor));
                    opticalDepth += mist * field.y * fade * smoothstep(12, 85, stepSize * (i + 0.5));
                }
                float valleyOpacity = (1 - exp(-opticalDepth * stepSize * _Density)) * 0.73;
                half alpha = 1 - (1 - valleyOpacity) * exp(-lengthToGround * _AerialDensity);
                return half4(_MistColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
