Shader "MochiGrove/Alder Run/Channel light"
{
    Properties
    {
        _Shallow("Shallow colour", Color) = (.12,.43,.46,1)
        _Deep("Deep colour", Color) = (.025,.19,.29,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half2 coverageFog : TEXCOORD1;
            };

            Varyings Vert(Attributes source)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(source.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.coverageFog = half2(source.color.a, ComputeFogFactor(output.positionCS.z));
                return output;
            }

            half4 Frag(Varyings surface) : SV_Target
            {
                float2 sampleXZ = surface.positionWS.xz - float2(2080, 4786);
                half depth = saturate(surface.coverageFog.x);
                float time = _Time.y;
                float phase = dot(sampleXZ, float2(2.1, 4.3)) + time * .74 +
                    1.4 * sin(dot(sampleXZ, float2(.9, 1.2)) + time * .48);
                float crossPhase = dot(sampleXZ, float2(-2.7, 1.8)) - time * .57;
                half wave = sin(phase) * (1 - saturate(fwidth(phase) * .7)) * .66h;
                wave += sin(crossPhase) * (1 - saturate(fwidth(crossPhase) * .7)) * .34h;
                half ripples = smoothstep(.37h, .91h, wave) * .088h;
                half edge = smoothstep(.05h, .10h, depth) * (1 - smoothstep(.15h, .26h, depth));
                half foam = edge * smoothstep(.64h, .93h, wave) * .17h;
                half3 down = normalize(GetCameraPositionWS() - surface.positionWS);
                half fresnel = pow(1 - max(.0h, down.y), 3);
                Light key = GetMainLight();
                half lighting = saturate(max(key.color.r, max(key.color.g, key.color.b)) * .78h);
                half3 normal = normalize(half3(.065h * cos(phase), 1, .045h * cos(crossPhase)));
                half3 halfAngle = SafeNormalize(key.direction + down);
                half gleam = pow(saturate(dot(normal, halfAngle)), 46) * (0.30h + wave * .20h);
                half3 color = lerp(_Shallow.rgb, _Deep.rgb, depth * .78h) * lerp(.53h, 1.03h, lighting);
                color += half3(.095h,.17h,.24h) * fresnel * lerp(.50h, 1, lighting);
                color += half3(.63h,.77h,.8h) * (ripples + foam) * lerp(.49h, 1, lighting);
                float2 patch = sampleXZ * .43 + float2(wave*.14,wave*.06);
                half skyGap = smoothstep(.34h,1.37h,sin(patch.x + sin(patch.y*1.7)) + sin(patch.y*.83-patch.x*.6));
                half canopy = smoothstep(-.83h,.74h,sin(patch.x*1.9+patch.y*.65)+cos(patch.y))*(1-skyGap);
                color *= 1-.28h*canopy*fresnel;
                color += half3(.12,.33,.28)*skyGap*fresnel*.46h*lighting;
                color += half3(.36,.52,.45)*smoothstep(.64h,.91h,wave)*skyGap*.16h;
                color += key.color * gleam * smoothstep(.08h, .28h, depth);
                return half4(MixFog(color, surface.coverageFog.y), smoothstep(0,.27h,depth)*.92h);
            }
            ENDHLSL
        }
    }
}
