Shader "MochiGrove/Rime Pass/Snowfield"
{
    Properties
    {
        [Enum(Snow, 0, Rock, 1, Needles, 2, Wood, 3, Flowers, 4)] _Surface("Surface", Float) = 0
        [HideInInspector] _BaseColor("Base color", Color) = (1,1,1,1)
        [HideInInspector] _BaseMap("Base map", 2D) = "white" {}
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
        [HideInInspector] _Cull("Cull", Float) = 0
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Surface;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 tint : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.tint = input.color.rgb;
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Brush(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                            lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 p = input.world - float3(2096,779,4853);
                half3 n = normalize(input.normal);
                bool leaf = _Surface > 1.5 && _Surface < 2.5;
                bool snow = _Surface < .5;
                if (leaf || snow)
                    n = normalize(half3(n.x, abs(n.y)*.94h + (leaf ? .28h : .04h), n.z));
                float2 uv = p.xz + p.y * float2(.33,.41);
                if (_Surface > 2.5 && _Surface < 3.5)
                    uv = float2((p.x + p.z*.73)*6, p.y*.95);
                float wash = Brush(uv * 1.74);
                float detail = Brush(uv * float2(5.2,3.7) + .7*wash);
                float paint = .89 + .13*wash + .12*detail;
                if (_Surface > .5 && _Surface < 1.5)
                    paint *= .89 + .14 * smoothstep(.20,.76,Brush(float2(uv.x*1.32,p.y*2.6)+wash));
                if (snow)
                    paint = lerp(paint,1,.46);
                half3 albedo = SRGBToLinear(saturate(input.tint * paint));
                Light light = GetMainLight(TransformWorldToShadowCoord(input.world));
                half daylight = smoothstep(.34h,.88h,light.color.r);
                half shade = saturate(dot(n,light.direction)*.86h+.14h);
                half3 fill = lerp(half3(.078h,.122h,.245h),half3(.29h,.42h,.60h),daylight);
                half3 sun = light.color * shade * lerp(.08h,1.10h,light.shadowAttenuation);
                half3 color = albedo * (fill + sun);
                if (leaf)
                    color += albedo * half3(.14h,.23h,.34h) * (.32h+.68h*daylight);
                if (_Surface > 3.5)
                    color += albedo * lerp(2.65h,.075h,daylight) + half3(.005h,.045h,.11h)*(1-daylight);
                float distanceToEye = distance(input.world, GetCameraPositionWS());
                half haze = (1-exp2(-max(0,distanceToEye-4)*max(0,distanceToEye-4)*.00086))*.54h;
                half3 horizon = lerp(half3(.025h,.083h,.205h),half3(.31h,.55h,.76h),daylight);
                return half4(lerp(color,horizon,haze),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}