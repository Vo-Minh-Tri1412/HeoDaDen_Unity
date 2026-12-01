Shader "MochiGrove/Corridor/Timberline floor"
{
    Properties
    {
        _Horizon("Distant slope",Float)=0
        _Turf("Short grass substrate",2D)="white"{}
        _TurfNormal("Short grass relief",2D)="bump"{}
        _Loam("Loam", 2D) = "white" {}
        _Moss("Forest floor", 2D) = "white" {}
        _Rock("Lichen and gravel",2D)="white"{}
        _MossNormal("Leaf litter normal",2D)="bump"{}
        _Snow("Snow", 2D) = "white" {}
        _LoamNormal("Loam normal", 2D) = "bump" {}
        _SnowNormal("Snow normal", 2D) = "bump" {}
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _BaseColor("Color",Color) = (1,1,1,1)
        [HideInInspector] _BaseMap("Map",2D) = "white" {}
        [HideInInspector] _Cutoff("Cutoff",Float) = .5
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Horizon;
            CBUFFER_END
            TEXTURE2D(_Turf);TEXTURE2D(_TurfNormal);TEXTURE2D(_Loam); SAMPLER(sampler_Loam); TEXTURE2D(_Moss); TEXTURE2D(_Snow);
            TEXTURE2D(_Rock); TEXTURE2D(_MossNormal); TEXTURE2D(_LoamNormal); TEXTURE2D(_SnowNormal);
            TEXTURE2D(_MochiSurfaceState); SAMPLER(sampler_MochiSurfaceState); float4 _MochiSurfaceStateRect;
            struct V {float4 pos:POSITION; half3 normal:NORMAL; half4 color:COLOR;};
            struct F {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; half4 color:TEXCOORD2; float fogFactor:TEXCOORD3;};
            F Vert(V v)
            {
                F o; o.world=TransformObjectToWorld(v.pos.xyz);o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);o.color=v.color;
                o.fogFactor=ComputeFogFactor(o.pos.z);return o;
            }
            half4 Frag(F s):SV_Target
            {
                if(_Horizon>.5 && s.color.a<.02h)discard;
                half melt = 0, frostAdd = 0, scorch = 0, wet = 0;
                if (_MochiSurfaceStateRect.z > 0)
                {
                    float2 suv = (s.world.xz - _MochiSurfaceStateRect.xy) * _MochiSurfaceStateRect.zw;
                    if (suv.x >= 0 && suv.x <= 1 && suv.y >= 0 && suv.y <= 1)
                    {
                        half4 st = SAMPLE_TEXTURE2D(_MochiSurfaceState, sampler_MochiSurfaceState, suv);
                        melt = st.r; frostAdd = st.g; scorch = st.b; wet = st.a;
                    }
                }

                float2 uv=s.world.xz*.46+float2(.12,.30)*s.world.y;
                float2 tiled=uv+float2(.22*sin(uv.y*.07),.18*sin(uv.x*.11));
                half3 loam=SAMPLE_TEXTURE2D(_Loam,sampler_Loam,tiled).rgb;
                half3 moss=SAMPLE_TEXTURE2D(_Moss,sampler_Loam,tiled*.8+3).rgb;
                half3 snow=SAMPLE_TEXTURE2D(_Snow,sampler_Loam,tiled*1.16).rgb;
                half frost=saturate(smoothstep(.46,.79,s.color.b) - melt * 1.15h + frostAdd * 0.82h);
                half green=smoothstep(-.035,.115,s.color.g-s.color.r);
                half3 textureColor=lerp(lerp(loam,moss,green),snow,frost);
                half turf=(_Horizon>.5?green*(1-frost):s.color.a)*(1-frost*0.85h);
                float2 turfUv=tiled*1.12+.10*float2(sin(uv.y),cos(uv.x));
                half3 shortGrass=SAMPLE_TEXTURE2D(_Turf,sampler_Loam,turfUv).rgb;
                textureColor=lerp(textureColor,shortGrass,turf);
                half grey=Luminance(textureColor);
                half grain=SAMPLE_TEXTURE2D(_Rock,sampler_Loam,tiled*1.65).g;
                half macro=SAMPLE_TEXTURE2D(_Rock,sampler_Loam,uv*.155+4).r;
                half rocky = 1 - saturate(green * 0.90h + turf * 0.95h + frost * 0.65h);
                half rockMod = rocky * (0.48h * (grain - 0.32h) + 0.36h * (macro - 0.30h));
                half detail=clamp(0.72h + 0.78h * (grey - 0.35h) + rockMod + (macro - 0.35h) * 0.14h, 0.58h, 1.32h);
                detail=lerp(detail,clamp(.86h+.42h*(grain-.33h)+.28h*(macro-.3h),.74h,1.16h),frost);
                half3 bump=lerp(UnpackNormal(SAMPLE_TEXTURE2D(_LoamNormal,sampler_Loam,tiled)),UnpackNormal(SAMPLE_TEXTURE2D(_SnowNormal,sampler_Loam,tiled*1.16)),frost);
                half3 needles=UnpackNormal(SAMPLE_TEXTURE2D(_MossNormal,sampler_Loam,tiled*.82));
                bump=lerp(bump,needles,green*(1-frost)*.76);
                bump=lerp(bump,UnpackNormal(SAMPLE_TEXTURE2D(_TurfNormal,sampler_Loam,turfUv)),turf*.55);
                half3 n=normalize(normalize(s.normal)+half3(bump.x,0,bump.y)*.44);
                Light sun=GetMainLight(TransformWorldToShadowCoord(s.world));
                half3 viewDir = normalize(GetCameraPositionWS() - s.world);
                half shadow = lerp(0.07h, 1.05h, sun.shadowAttenuation);
                half3 skyFill = max(SampleSH(n) * half3(0.84h, 0.93h, 1.05h), lerp(half3(.16h,.22h,.30h), half3(.30h,.42h,.54h), frost));
                half3 macroGrass = lerp(half3(.22h,.37h,.21h), half3(.39h,.47h,.22h), saturate(macro * 1.15h));
                half3 sod=lerp(s.color.rgb, macroGrass + .14h * saturate(shortGrass), turf * .66h);
                sod = lerp(sod, half3(.22h, .17h, .12h), saturate(melt * .72h));
                sod = lerp(sod, half3(.76h, .87h, .96h), saturate(frostAdd * .78h));
                sod = lerp(sod, half3(.12h, .10h, .09h), saturate(scorch * .85h));
                sod *= lerp(1.0h, 0.78h, saturate(wet * .65h));
                half3 color=SRGBToLinear(sod)*detail*(skyFill+sun.color*(saturate(dot(n,sun.direction)*.84+.16)*shadow));
                half camDist = (half)distance(GetCameraPositionWS(), s.world);
                half scatterAmt = (1.0h - exp(-camDist * 0.004h)) * pow(saturate(dot(-viewDir, sun.direction)), 3.0h);
                color += sun.color * (scatterAmt * 0.08h);
                color = MixFog(color, s.fogFactor);
                return half4(color,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}