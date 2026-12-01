Shader "MochiGrove/Alder Run/Painted woodland"
{
    Properties
    {
        [Enum(Ground,0,Bark,1,Foliage,2,Stone,3,LeafSpray,4)] _Surface("Surface", Float) = 0
        [HideInInspector] _Cull("Culling", Float) = 0
        [HideInInspector] _BaseColor("Base color", Color) = (1,1,1,1)
        [HideInInspector] _BaseMap("Base map", 2D) = "white" {}
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Surface;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct In { float4 p:POSITION; float3 n:NORMAL; half4 c:COLOR; float2 uv:TEXCOORD0; };
            struct Out { float4 p:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half3 c:TEXCOORD2; float3 local:TEXCOORD3; float2 uv:TEXCOORD4; };
            Out Vert(In v)
            {
                Out o;
                o.world=TransformObjectToWorld(v.p.xyz);
                o.p=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(v.n);
                o.c=v.c.rgb;
                o.local=v.p.xyz; o.uv=v.uv;
                return o;
            }
            float hash(float2 p) { float3 q=frac(p.xyx*float3(.1031,.1030,.0973)); q+=dot(q,q.yzx+33.33); return frac((q.x+q.y)*q.z); }
            float noise(float2 p)
            {
                float2 i=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            half4 Frag(Out s, FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                float3 p=s.local;
                half3 n=normalize(s.n);
                bool leaf=(_Surface>1.5 && _Surface<2.5) || _Surface>3.5;
                if(_Surface>3.5) clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,s.uv).a-.42);
                if(leaf) n=normalize(half3(n.x*.65,abs(n.y)*.65+.30,n.z*.65));
                float2 uv=p.xz+float2(.23,.44)*p.y;
                if(_Surface>.5 && _Surface<1.5)
                    uv=float2((p.x*.86+p.z*.75)*4+.36*sin(p.y*1.2+p.z),p.y*.5);
                float broad=noise(uv*1.4);
                float brush=noise(uv*5.8+broad*.8);
                float grain=frac(broad*1.43+brush*.38);
                float paint=.81+.21*broad+.11*smoothstep(.33,.65,brush)+.053*grain;
                if (_Surface>.5 && _Surface<1.5)
                {
                    float cut=noise(float2(uv.x*3.7+noise(uv*.65)*1.3,uv.y*1.2));
                    paint*=.90+.16*cut-.19*(1-smoothstep(.11,.24,cut));
                }
                if(_Surface>2.5 && _Surface<3.5)
                {
                    float seam=noise(float2(uv.x*.8,p.y*8.5)+broad*1.4);
                    paint*=.91+.14*seam+.06*smoothstep(.62,.75,grain);
                }
                half3 albedo=SRGBToLinear(saturate(s.c*paint));
                Light key=GetMainLight(TransformWorldToShadowCoord(s.world));
                half day=saturate(max(key.color.r,max(key.color.g,key.color.b)));
                half ndl=saturate(dot(n,key.direction)*.85+.15);
                half shadow=key.shadowAttenuation;
                half3 sky=max(SampleSH(n),half3(.05,.075,.105));
                half3 ambient=lerp(half3(.18,.32,.42)*day,sky,.44);
                half3 lit=albedo*(ambient+key.color*ndl*lerp(.10,1.13,shadow));
                if(leaf) lit+=albedo*half3(.13,.19,.07)*day*saturate(key.direction.y+.3)*(.3+.7*shadow);
                float dist=distance(s.world,GetCameraPositionWS());
                float mist=(1-exp2(-dist*dist*.00073))*.52*day;
                lit=lerp(lit,half3(.14,.34,.37)*day,mist);
                return half4(MixFog(lit,ComputeFogFactor(TransformWorldToHClip(s.world).z)),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}