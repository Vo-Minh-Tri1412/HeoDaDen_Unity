Shader "MochiGrove/Corridor/Trail blend"
{
    Properties
    {
        _Surface("Surface", Float) = 0
        [HideInInspector] _Cull("Cull", Float) = 0
        [HideInInspector] _BaseColor("Base color", Color) = (1,1,1,1)
        [HideInInspector] _BaseMap("Base map", 2D) = "white" {}
        [HideInInspector] _Cutoff("Cutoff", Float) = .5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Geometry+2" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Surface;
            CBUFFER_END

            TEXTURE2D(_MochiSurfaceState);
            SAMPLER(sampler_MochiSurfaceState);
            float4 _MochiSurfaceStateRect;

            struct Attributes
            {
                float4 position : POSITION;
                half3 normal : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 color : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(output.position.z);
                return output;
            }

            float Hash(float2 p)
            {
                float3 f = frac(p.xyx * float3(.1031, .1030, .0973));
                f += dot(f, f.yzx + 33.33);
                return frac((f.x + f.y) * f.z);
            }

            float Wash(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                    lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 p = input.world;
                float distanceToCamera = distance(p, GetCameraPositionWS());
                float organic = Wash(p.xz * 2.15) * 0.24 + Wash(p.xz * 5.8) * 0.12;
                half alpha = saturate((input.color.a - organic) * 1.65) * (1 - smoothstep(200, 310, distanceToCamera));
                if (alpha <= 0.01h) return half4(0, 0, 0, 0);

                half3 n = normalize(half3(input.normal.x * .85h, abs(input.normal.y) + .22h, input.normal.z * .85h));
                float broad = Wash(p.xz * 1.36);
                float brush = Wash(p.xz * 4.72 + broad * .83);
                half3 base = SRGBToLinear(saturate(input.color.rgb * (.84 + .20 * broad + .10 * brush)));

                if (_MochiSurfaceStateRect.z > 0)
                {
                    float2 suv = (p.xz - _MochiSurfaceStateRect.xy) * _MochiSurfaceStateRect.zw;
                    if (suv.x >= 0 && suv.x <= 1 && suv.y >= 0 && suv.y <= 1)
                    {
                        half4 st = SAMPLE_TEXTURE2D(_MochiSurfaceState, sampler_MochiSurfaceState, suv);
                        base = lerp(base, half3(.76h, .87h, .96h), saturate(st.g * .78h));
                        base = lerp(base, half3(.20h, .16h, .12h), saturate(st.r * .55h));
                        base = lerp(base, half3(.11h, .10h, .09h), saturate(st.b * .82h));
                        base *= lerp(1.0h, 0.78h, saturate(st.a * .6h));
                    }
                }

                Light key = GetMainLight(TransformWorldToShadowCoord(p));
                half keyAmount = saturate(dot(n, key.direction) * .82h + .18h) * lerp(.30h, 1.04h, key.shadowAttenuation);
                half3 ambient = max(SampleSH(n) * 0.85h, half3(.22h, .28h, .34h));
                half3 lit = base * (ambient + keyAmount * key.color);
                lit = MixFog(lit, input.fogFactor);
                return half4(lit, alpha);
            }
            ENDHLSL
        }
    }
}
