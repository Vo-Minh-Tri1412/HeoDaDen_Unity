Shader "MochiGrove/Corridor/Painted surfaces"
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
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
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
                bool trail = _Surface < .5;
                float3 p = input.world;
                float distanceToCamera = distance(p, GetCameraPositionWS());
                if (_Surface > 7.5)
                {
                    half3 eye = normalize(GetCameraPositionWS() - p);
                    float angle = dot(p.xz, float2(2.6, 4.1)) - _Time.y * 1.7;
                    float cross = dot(p.xz, float2(-3.3, 1.7)) + _Time.y * .97;
                    half ripple = (.64 * sin(angle) + .36 * sin(cross)) * (1 - saturate(fwidth(angle) * .8));
                    half3 waterNormal = normalize(half3(.10 * cos(angle), 1, .09 * cos(cross)));
                    half fresnel = pow(1 - saturate(dot(eye, waterNormal)), 3.5);
                    half3 sea = lerp(SRGBToLinear(input.color.rgb), half3(.12h, .31h, .40h), fresnel * .64h);
                    sea += half3(.14h, .30h, .24h) * smoothstep(.36, .91, ripple) * .20h;
                    sea = MixFog(sea, input.fogFactor);
                    return half4(sea, 1);
                }
                half3 n = normalize(input.normal);
                bool foliage = (_Surface > 1.5 && _Surface < 2.5) || (_Surface > 3.5 && _Surface < 4.5);
                if (foliage || trail)
                    n = normalize(half3(n.x * .85h, abs(n.y) + .22h, n.z * .85h));
                float2 paintCoordinate = p.xz + p.y * float2(.32, .39);
                if (_Surface > 2.5 && _Surface < 3.5)
                    paintCoordinate = float2((p.x * .87 + p.z * .71) * 3.4, p.y * .55);
                float broad = Wash(paintCoordinate * 1.36);
                float brush = Wash(paintCoordinate * 4.72 + broad * .83);
                half3 vertRgb = input.color.rgb;
                if (foliage)
                {
                    half luma = Luminance(vertRgb);
                    vertRgb = lerp(half3(luma, luma, luma), vertRgb, 0.84h);
                    vertRgb *= lerp(half3(0.92h, 0.96h, 1.02h), half3(1.06h, 1.02h, 0.90h), (half)broad);
                }
                half3 base = SRGBToLinear(saturate(vertRgb * (.82 + .22 * broad + .11 * brush)));

                if (_MochiSurfaceStateRect.z > 0 && (_Surface < 0.5 || (_Surface > 3.5 && _Surface < 4.5)))
                {
                    float2 suv = (p.xz - _MochiSurfaceStateRect.xy) * _MochiSurfaceStateRect.zw;
                    if (suv.x >= 0 && suv.x <= 1 && suv.y >= 0 && suv.y <= 1)
                    {
                        half4 st = SAMPLE_TEXTURE2D(_MochiSurfaceState, sampler_MochiSurfaceState, suv);
                        base = lerp(base, half3(.76h, .87h, .96h), saturate(st.g * .75h));
                        base = lerp(base, half3(.20h, .16h, .12h), saturate(st.r * .55h));
                        base = lerp(base, half3(.11h, .10h, .09h), saturate(st.b * .82h));
                        base *= lerp(1.0h, 0.78h, saturate(st.a * .6h));
                    }
                }

                Light key = GetMainLight(TransformWorldToShadowCoord(p));
                half3 viewDir = normalize(GetCameraPositionWS() - p);
                half ndl = dot(n, key.direction);
                half wrap = foliage ? saturate((ndl + 0.35h) / 1.35h) : saturate(ndl * .86h + .14h);
                half shadow = lerp(0.06h, 1.0h, key.shadowAttenuation);
                half keyAmount = wrap * shadow * 1.08h;
                half3 skyFill = max(SampleSH(n) * half3(0.84h, 0.92h, 1.04h),
                    lerp(half3(.15h, .21h, .29h), half3(.30h, .40h, .50h), saturate(n.y * .5h + .5h)));
                half3 lit = base * (skyFill + keyAmount * key.color);
                if (foliage)
                {
                    half backLight = pow(saturate(dot(-viewDir, key.direction)), 2.2h);
                    lit += base * key.color * (backLight * 0.26h * key.shadowAttenuation + 0.04h * saturate(n.y + 0.3h));
                }
                half scatterAmt = (1.0h - exp(-(half)distanceToCamera * 0.004h)) * pow(saturate(dot(-viewDir, key.direction)), 3.0h);
                lit += key.color * (scatterAmt * 0.08h);
                lit = MixFog(lit, input.fogFactor);
                return half4(lit, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}