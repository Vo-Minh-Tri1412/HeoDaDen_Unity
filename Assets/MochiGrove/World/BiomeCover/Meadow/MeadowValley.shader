Shader "MochiGrove/Willow Terraces/Valley surfaces"
{
    Properties
    {
        [Enum(Earth,0,Stone,1,Foliage,2,Wood,3,Water,4,Waterfall,5)] _Surface("Surface", Float) = 0
        [HideInInspector] _BaseColor("Base color", Color) = (1,1,1,1)
        [HideInInspector] _BaseMap("Base map", 2D) = "white" {}
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
        [HideInInspector] _Cull("Culling", Float) = 0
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
                half4 color : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.color = input.color;
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx*float3(.1031,.1030,.0973));
                q += dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }

            float Paint(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                    lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }

            half3 RiverLighting(float3 p, half3 baseColor, half3 eye, Light key)
            {
                float time=_Time.y;
                float phase=dot(p.xz,float2(.76,2.4)) - time*1.25 + 1.42*sin(p.x*.41+p.z*.36);
                float crossPhase=dot(p.xz,float2(-1.7,.81)) + time*.73 + 1.12*cos(p.x*.52-p.z*.21);
                float detailFade=1-saturate(fwidth(phase)*.82);
                float wave=.67*sin(phase)+.33*sin(crossPhase);
                half3 normal=normalize(half3(.075*cos(phase),1,.075*cos(crossPhase)));
                half fresnel=pow(1-max(.0h,dot(normal,eye)),3.4);
                half sun=pow(saturate(dot(normal,SafeNormalize(key.direction+eye))),98)*key.shadowAttenuation;
                float paint=Paint(p.xz*.73+float2(time*.21,-time*.11));
                half luminousStripe=smoothstep(.38,.87,wave)*detailFade*(.021+.038*paint);
                half3 reflectedSky=half3(.088,.25,.35)*(0.61+.39*paint);
                return lerp(baseColor*(.83+.21*paint),reflectedSky,fresnel*.58) +
                    half3(.34,.52,.46)*luminousStripe + key.color*sun*.48;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 p=input.world-float3(799,75,1625);
                half3 eye=normalize(GetCameraPositionWS()-input.world);
                half3 n=normalize(input.normal);
                Light key=GetMainLight(TransformWorldToShadowCoord(input.world));
                if(_Surface<.5 && input.color.a<.998h)
                    clip(input.color.a-frac(dot(floor(input.position.xy),float2(.7548777,.5698403))));
                half3 color;
                if (_Surface > 3.5 && _Surface < 4.5)
                {
                    color=RiverLighting(p,SRGBToLinear(input.color.rgb),eye,key);
                }
                else if (_Surface > 4.5)
                {
                    float streak=Paint(float2(p.x*4.9,p.y*.80+_Time.y*2.32));
                    half veil=smoothstep(.27,.77,streak);
                    color=SRGBToLinear(input.color.rgb)*(.66+.41*veil);
                }
                else
                {
                    bool leaf=_Surface>1.5 && _Surface<2.5;
                    if (leaf) n=normalize(half3(n.x*.78,abs(n.y)*.77+.24,n.z*.78));
                    if (_Surface<.5) n=normalize(half3(n.x,abs(n.y),n.z));
                    float2 uv=p.xz+p.y*float2(.51,.42);
                    float scrape=Paint(uv*1.41);
                    bool stone=_Surface>.5 && _Surface<1.5;
                    float brush=Paint(uv*float2(4.3,3.75)+scrape*.73);
                    float variation=.79+.23*scrape+.15*brush;
                    if(stone)
                    {
                        float fissures=Paint(float2(uv.x*1.84+p.y*.08,p.y*.69)+brush*.65);
                        variation*=.85+.17*smoothstep(.23,.79,fissures);
                    }
                    half3 albedo=SRGBToLinear(saturate(input.color.rgb*variation));
                    half ndl=saturate(dot(n,key.direction)*.87+.13);
                    half3 ambient=lerp(half3(.17,.26,.29),half3(.36,.47,.43),saturate(n.y+.23h));
                    color=albedo*(ambient+key.color*ndl*lerp(.095h,1.13h,key.shadowAttenuation));
                    if(leaf) color+=albedo*half3(.11,.18,.085)*saturate(.7+key.direction.y);
                }
                float dist=distance(input.world,GetCameraPositionWS());
                half haze=(1-exp2(-max(dist-13,0)*max(dist-13,0)*.000065))*.55h;
                color=lerp(color,half3(.21,.43,.53),haze*.30);
                return half4(color,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}