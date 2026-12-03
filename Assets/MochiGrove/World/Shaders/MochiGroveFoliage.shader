// Foliage for alpha-cut leaves, grass and herbs (URP, forward).
// - Two-sided: back faces flip their normal, so the far side of a leaf is lit as a leaf, not as the near side.
// - Wrap diffuse: thin foliage never goes fully black on the shadow side.
// - Sun transmission: looking toward the sun through leaves gives the warm green glow of a backlit canopy.
// - Plain alpha clip (no alpha-to-coverage), so it is correct with or without MSAA.
Shader "MochiGrove/Foliage"
{
    Properties
    {
        _BaseMap("Albedo (RGB) Alpha (A)", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap("Normal map", 2D) = "bump" {}
        _BumpScale("Normal scale", Float) = 1
        _Cutoff("Alpha cutoff", Range(0, 1)) = 0.5
        _Wrap("Wrap lighting", Range(0, 1)) = 0.4
        _Translucency("Sun transmission", Range(0, 3)) = 1.1
        _TranslucencyColor("Transmission tint", Color) = (1, 0.95, 0.78, 1)
        _AmbientBoost("Ambient boost", Range(0.5, 2)) = 1.15
        [HideInInspector] _CrownNormals("Crown normals baked", Float) = 0
        _SnowAmount("Snow cover", Range(0, 1)) = 0
        _SnowColor("Snow colour", Color) = (0.93, 0.96, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _BumpScale;
            half _Cutoff;
            half _Wrap;
            half _Translucency;
            half4 _TranslucencyColor;
            half _AmbientBoost;
            half _CrownNormals;
            half _SnowAmount;
            half4 _SnowColor;
        CBUFFER_END

        half SampleAlpha(float2 uv)
        {
            return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/MochiGrove/Environment/Shaders/MochiSurfaceState.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 tangentWS : TEXCOORD3;
                half fog : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = normal.normalWS;
                output.tangentWS = float4(normal.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                clip(albedo.a - _Cutoff);

                half4 state = MochiSampleSurfaceState(GetAbsolutePositionWS(input.positionWS));
                float3 normalWS = normalize(input.normalWS);
                // Some vendor meshes ship without tangents: keep the vertex normal instead of producing NaNs.
                if (dot(input.tangentWS.xyz, input.tangentWS.xyz) > 1e-6)
                {
                    half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                    normalTS = MochiSurfaceNormalTS(normalTS, state);
                    float3 tangentWS = normalize(input.tangentWS.xyz);
                    float3 bitangentWS = input.tangentWS.w * cross(normalWS, tangentWS);
                    normalWS = normalize(mul(normalTS, float3x3(tangentWS, bitangentWS, normalWS)));
                }
                // Terrain-scale crown normals describe the outer canopy on both sides of a leaf card.
                if (!frontFace && _CrownNormals < 0.5h) normalWS = -normalWS;
                // Snow settles on upward-facing needles and leaves.
                half biomeSnow = _SnowAmount * smoothstep(0.1h, 0.55h, normalWS.y);
                half snow = MochiSnowCover(state, biomeSnow);
                albedo.rgb = MochiSurfaceAlbedo(albedo.rgb, _SnowColor.rgb, snow, state);

                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half attenuation = light.shadowAttenuation * light.distanceAttenuation;
                half ndl = dot(normalWS, light.direction);
                half diffuse = saturate((ndl + _Wrap) / (1.0h + _Wrap));

                float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half wet = max(state.r, state.a);
                half wetGlint = 0;
                UNITY_BRANCH
                if (wet > 0)
                {
                    half smoothness = MochiSurfaceSmoothness(0.3h, state);
                    half3 halfDirection = SafeNormalize(light.direction + viewWS);
                    wetGlint = wet * saturate(ndl) * 0.12h *
                        pow(saturate(dot(normalWS, halfDirection)), lerp(8.0h, 96.0h, smoothness));
                }
                half towardSun = saturate(dot(-viewWS, light.direction));
                half transmission = pow(towardSun, 3.0h) * saturate(0.6h - ndl) * _Translucency;

                half scatterShadow = _CrownNormals > 0.5h ? lerp(0.34h, 1.0h, light.shadowAttenuation) : light.shadowAttenuation;
                half3 direct = albedo.rgb * light.color *
                    (attenuation * diffuse + light.distanceAttenuation * scatterShadow * _TranslucencyColor.rgb * transmission);
                half3 sky = SampleSH(normalWS) * _AmbientBoost;
                if (_CrownNormals > 0.5h) sky = max(sky, half3(0.17h, 0.20h, 0.23h));
                half3 ambient = sky * albedo.rgb;
                half3 color = MixFog(direct + ambient + wetGlint * light.color * attenuation, input.fog);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirection = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirection = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                output.positionCS = positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                clip(SampleAlpha(input.uv) - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                clip(SampleAlpha(input.uv) - _Cutoff);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
