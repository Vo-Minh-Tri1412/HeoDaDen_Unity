// Glacial ice for large procedural ice formations (URP forward, opaque).
// - Colour runs from deep blue at the base to pale cyan higher up and at grazing angles (thick ice scatters blue).
// - Faceted variation per face, a sharp specular glint and a wrapped scatter term so shaded faces stay luminous.
// - Snow lies on upward-facing facets, broken up by noise.
Shader "MochiGrove/Ice"
{
    Properties
    {
        _DeepColor("Deep ice", Color) = (0.10, 0.36, 0.62, 1)
        _ShallowColor("Shallow ice", Color) = (0.62, 0.88, 0.97, 1)
        _ScatterColor("Scatter glow", Color) = (0.35, 0.72, 0.92, 1)
        _GradientHeight("Gradient height (m)", Float) = 14
        _Glint("Specular", Range(0, 2)) = 0.8
        _Gloss("Gloss", Range(8, 256)) = 90
        _SnowAmount("Snow cover", Range(0, 1)) = 0.6
        _SnowColor("Snow colour", Color) = (0.94, 0.97, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _DeepColor;
            half4 _ShallowColor;
            half4 _ScatterColor;
            float _GradientHeight;
            half _Glint;
            half _Gloss;
            half _SnowAmount;
            half4 _SnowColor;
        CBUFFER_END

        float Hash(float3 p)
        {
            p = frac(p * 0.3183099 + 0.1);
            p *= 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }

        float Noise(float3 x)
        {
            float3 i = floor(x), f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                half fog : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionOS = input.positionOS.xyz;
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 n = normalize(input.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half shadow = light.shadowAttenuation * light.distanceAttenuation;

                half height = saturate(input.positionOS.y / max(_GradientHeight, 0.01));
                half fresnel = pow(1.0h - saturate(dot(n, v)), 3.0h);
                half facet = Hash(floor(n * 7.0) + 13.0) * 0.18h - 0.09h;
                half veins = Noise(input.positionOS * float3(0.35, 1.6, 0.35)) * 0.25h;
                half3 ice = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(height * 0.75h + fresnel * 0.5h + facet + veins - 0.1h));

                half snowMask = smoothstep(0.45h, 0.8h, n.y) * smoothstep(0.35h, 0.65h, Noise(input.positionWS * 0.45) + n.y * 0.35h);
                half4 state = MochiSampleSurfaceState(GetAbsolutePositionWS(input.positionWS));
                half snow = MochiSnowCover(state, _SnowAmount * snowMask);
                half3 albedo = MochiSurfaceAlbedo(ice, _SnowColor.rgb, snow, state);
                // The procedural facet changes the glint normal, leaving geometric lighting intact when dry.
                float3 facetNormal = SafeNormalize(n + facet * float3(v.z, 0, -v.x));
                float3 glintNormal = MochiSurfaceNormal(lerp(n, facetNormal, max(state.g, max(state.r, state.a))), n, state);
                half smoothness = MochiSurfaceSmoothness(0.65h, state);

                half ndl = dot(n, light.direction);
                half diffuse = saturate((ndl + 0.35h) / 1.35h);
                half3 h = normalize(light.direction + v);
                half spec = pow(saturate(dot(glintNormal, h)), _Gloss * (smoothness / 0.65h)) * _Glint * (1.0h - snow);
                half3 scatter = _ScatterColor.rgb * (0.35h + 0.65h * pow(saturate(dot(-v, light.direction)), 4.0h)) * (1.0h - snow);

                half3 color = light.color * shadow * (albedo * diffuse + spec) +
                              SampleSH(n) * albedo * 1.2h + scatter * 0.45h;
                return half4(MixFog(color, input.fog), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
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
                return positionCS;
            }

            half4 Frag() : SV_Target { return 0; }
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half Frag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
    FallBack Off
}
