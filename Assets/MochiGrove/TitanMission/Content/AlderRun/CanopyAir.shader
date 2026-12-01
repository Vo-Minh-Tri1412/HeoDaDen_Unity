Shader "MochiGrove/Alder Run/Canopy air"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+8" "RenderType"="Transparent" }
        Pass
        {
            Cull Front ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct Varyings { float4 p:SV_POSITION; float3 w:TEXCOORD0; };
            Varyings Vert(float3 p:POSITION)
            {
                Varyings o; o.w=TransformObjectToWorld(p); o.p=TransformWorldToHClip(o.w);return o;
            }
            half4 Frag(Varyings s):SV_Target
            {
                float3 eye=GetCameraPositionWS(), ray=normalize(s.w-eye);
                float2 uv=GetNormalizedScreenSpaceUV(s.p);
                float depth=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
                #endif
                float3 hit=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
                float3 o=TransformWorldToObject(eye), d=mul((float3x3)unity_WorldToObject,ray);
                float3 inv=rcp(lerp(d,0.000001,step(abs(d),0.000001)));
                float3 a=(-.5-o)*inv, b=(.5-o)*inv;
                float3 lo=min(a,b),hi=max(a,b);
                float start=max(0,max(lo.x,max(lo.y,lo.z)));
                float end=min(distance(eye,hit),min(hi.x,min(hi.y,hi.z)));
                float stride=max(0,end-start)/4;
                Light sun=GetMainLight();
                float shaft=0, optical=0;
                [unroll] for(int k=0;k<4;k++)
                {
                    float t=start+(k+.5)*stride;
                    float3 q=o+d*t;
                    float3 edge=smoothstep(0,.155,.5-abs(q));
                    float falloff=edge.x*edge.y*edge.z;
                    float2 sunPlane=q.xz-q.y*float2(.49,-.31);
                    float dapple=sin(sunPlane.x*39+sin(sunPlane.y*12)*2)+sin(sunPlane.y*32+sunPlane.x*8);
                    float beam=smoothstep(.48,1.72,dapple)*falloff;
                    optical+=stride*(.027*falloff+.011*beam);
                    shaft+=stride*beam;
                }
                float day=saturate(max(sun.color.r,max(sun.color.g,sun.color.b)));
                half3 hue=lerp(half3(.105,.31,.35),half3(.48,.48,.29),saturate(shaft*.078));
                return half4(hue*lerp(.14,1,day),saturate((1-exp(-optical))*.79));
            }
            ENDHLSL
        }
    }
}