Shader "MochiGrove/Environment Look/Preview Ground"
{
    Properties
    {
        _BaseMap("Primary color", 2D) = "white" {}
        _BaseNormal("Primary normal", 2D) = "bump" {}
        _AccentMap("Secondary color", 2D) = "white" {}
        _AccentNormal("Secondary normal", 2D) = "bump" {}
        _StoneMap("Rock color", 2D) = "white" {}
        _StoneNormal("Rock normal", 2D) = "bump" {}
        _BaseColor("Primary tint", Color) = (1,1,1,1)
        _AccentColor("Secondary tint", Color) = (1,1,1,1)
        _StoneColor("Rock tint", Color) = (1,1,1,1)
        _Repeat("Meters per repeat (primary, secondary, rock)", Vector) = (1.8,5.9,8.1,0)
        _Normals("Normal strength (primary, secondary, rock)", Vector) = (.22,.28,.38,0)
        _Smoothness("Smoothness (primary, secondary, rock, polished)", Vector) = (.27,.08,.2,.62)
        _Variation("Variation (meters, tile contrast, normal fade near, far)", Vector) = (8,.1,12,36)
        _Blend("Secondary blend (start, end, slope start, slope end)", Vector) = (.46,.72,30,48)
        _Paving("Paving instead of slope blend", Range(0,1)) = 0
        _Secondary("Enable secondary color", Range(0,1)) = 1
        _Path("Path (world center X, half width, edge width, strength)", Vector) = (0,1.3,.65,0)
        _Polish("Polish lanes (left X, right X, width, strength)", Vector) = (-2,2.6,1,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "PreviewGround"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BaseNormal); SAMPLER(sampler_BaseNormal);
            TEXTURE2D(_AccentMap); SAMPLER(sampler_AccentMap);
            TEXTURE2D(_AccentNormal); SAMPLER(sampler_AccentNormal);
            TEXTURE2D(_StoneMap); SAMPLER(sampler_StoneMap);
            TEXTURE2D(_StoneNormal); SAMPLER(sampler_StoneNormal);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _AccentColor, _StoneColor;
                float4 _Repeat, _Normals, _Smoothness, _Variation, _Blend, _Path, _Polish;
                half _Paving, _Secondary;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
            };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            float Hash(float2 cell)
            {
                float3 p = frac(cell.xyx * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }
            float Field(float2 coordinate)
            {
                float2 cell = floor(coordinate);
                float2 t = frac(coordinate);
                t = t * t * (3 - 2 * t);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), t.x), t.y);
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                float2 world = input.positionWS.xz;
                float2 uv = world / max(_Repeat.x, .01);
                float macro = Field(world / max(_Variation.x, .1)) * .7 + Field(world / (max(_Variation.x, .1) * .39)) * .3;
                half3 vertexNormal = normalize(input.normalWS);
                float slope = degrees(acos(saturate(vertexNormal.y)));
                float surfaceNoise = Field(world * .51 + 4.3) * .66 + Field(world * 1.17 + 2.5) * .34;
                half rock = (1 - _Paving) * smoothstep(_Blend.z, max(_Blend.z + .1, _Blend.w),
                    slope + (surfaceNoise - .5) * 23);
                half second = _Secondary * (1 - _Paving) * smoothstep(_Blend.x, max(_Blend.x + .01, _Blend.y), macro);
                float pathDistance = abs(world.x - _Path.x - (Field(float2(world.y / 9, 6)) - .5) * 3);
                second = max(second, _Path.w * (1 - smoothstep(_Path.y, _Path.y + max(_Path.z, .01), pathDistance)));
                float laneDistance = min(abs(world.x - _Polish.x), abs(world.x - _Polish.y));
                float lanes = 1 - smoothstep(_Polish.z * .38, max(_Polish.z, .05), laneDistance +
                    (surfaceNoise - .5) * .35);
                float footprint = smoothstep(-1, 2, world.y) * (1 - smoothstep(8, 16, world.y));
                half smoothPatch = _Paving * max(smoothstep(.62, .80, macro) * .7, lanes * footprint * _Polish.w);
                float tile = Hash(floor(uv * 2)) - .5;
                float distanceToEye = distance(_WorldSpaceCameraPos, input.positionWS);
                float normalFade = 1 - smoothstep(_Variation.z, max(_Variation.z + .1, _Variation.w), distanceToEye);
                float tileFade = 1 - smoothstep(.025, .35, max(fwidth(uv.x), fwidth(uv.y)));
                half3 baseRgb = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
                half3 otherRgb = SAMPLE_TEXTURE2D(_AccentMap, sampler_AccentMap, world / max(_Repeat.y, .01)).rgb * _AccentColor.rgb;
                half3 stoneRgb = SAMPLE_TEXTURE2D(_StoneMap, sampler_StoneMap, world / max(_Repeat.z, .01)).rgb * _StoneColor.rgb;
                half3 normal = UnpackNormalScale(SAMPLE_TEXTURE2D(_BaseNormal, sampler_BaseNormal, uv),
                    _Normals.x * normalFade * lerp(1, .52, smoothPatch));
                half3 normalOther = UnpackNormalScale(SAMPLE_TEXTURE2D(_AccentNormal, sampler_AccentNormal, world / max(_Repeat.y, .01)), _Normals.y * normalFade);
                half3 normalStone = UnpackNormalScale(SAMPLE_TEXTURE2D(_StoneNormal, sampler_StoneNormal, world / max(_Repeat.z, .01)), _Normals.z * normalFade);
                half3 tangent = normalize(half3(1,0,0) - vertexNormal * vertexNormal.x + half3(0,0,.0001));
                half3 bitangent = normalize(cross(tangent, vertexNormal));
                InputData data = (InputData)0;
                data.positionWS = input.positionWS;
                data.positionCS = input.positionCS;
                data.normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(normalize(lerp(lerp(normal, normalOther, second),
                    normalStone, rock)), half3x3(tangent, bitangent, vertexNormal)));
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    data.shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
                #else
                    data.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                data.bakedGI = max(SampleSH(data.normalWS), half3(.07,.085,.13));
                data.shadowMask = 1;
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.vertexLighting = VertexLighting(input.positionWS, data.normalWS);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(lerp(baseRgb, otherRgb, second), stoneRgb, rock) *
                    (1 + _Variation.y * ((macro - .5) + _Paving * tile * tileFade)) * lerp(1, .74, smoothPatch);
                surface.smoothness = lerp(lerp(lerp(_Smoothness.x, _Smoothness.y, second), _Smoothness.z, rock),
                    _Smoothness.w, smoothPatch);
                surface.normalTS = half3(0,0,1);
                surface.occlusion = 1;
                surface.alpha = 1;
                half4 rgb = UniversalFragmentPBR(data, surface);
                return half4(MixFog(rgb.rgb, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack Off
}
