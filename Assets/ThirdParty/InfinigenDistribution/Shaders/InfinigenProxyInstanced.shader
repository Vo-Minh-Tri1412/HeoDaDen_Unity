// Lightweight GPU-instanced URP shader for Infinigen micro ground-scatter geometric proxies (pebbles, leaves, twigs, needles).
Shader "Custom/Infinigen/ProxyInstanced"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.55, 0.55, 0.55, 1)
        _ColorVarAmt ("Color Variance", Range(0, 0.4)) = 0.18
        _Smoothness ("Smoothness", Range(0, 1)) = 0.15
        _CullDistance ("Fade Distance (m)", Range(10, 120)) = 52
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "InfinigenProxyForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct ProxyInstance
            {
                float3 pos;
                float yaw;
                float scaleXZ;
                float scaleY;
                float colorVar;
                float tiltX;
                float tiltZ;
            };

            StructuredBuffer<ProxyInstance> _Instances;

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _ColorVarAmt;
                float _Smoothness;
                float _CullDistance;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                uint instanceID   : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldPos    : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float  colorVar    : TEXCOORD2;
                float  fogFactor   : TEXCOORD3;
            };

            float3 ApplyYawAndTilt(float3 v, float yaw, float tiltX, float tiltZ)
            {
                float cy = cos(yaw);
                float sy = sin(yaw);
                float3 r = float3(v.x * cy + v.z * sy, v.y, -v.x * sy + v.z * cy);
                // Small slope alignment tilt along X/Z without full trig matrix overhead
                return float3(r.x + r.y * tiltX, r.y - r.x * tiltX - r.z * tiltZ, r.z + r.y * tiltZ);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                ProxyInstance inst = _Instances[IN.instanceID];

                float dist = distance(_WorldSpaceCameraPos.xz, inst.pos.xz);
                float fade = 1.0 - smoothstep(_CullDistance * 0.72, _CullDistance, dist);
                float vis = step(0.01, fade);

                float3 pScaled = float3(IN.positionOS.x * inst.scaleXZ * fade * vis,
                                        IN.positionOS.y * inst.scaleY * fade * vis,
                                        IN.positionOS.z * inst.scaleXZ * fade * vis);
                float3 pRot = ApplyYawAndTilt(pScaled, inst.yaw, inst.tiltX, inst.tiltZ);
                float3 nRot = normalize(ApplyYawAndTilt(IN.normalOS, inst.yaw, inst.tiltX, inst.tiltZ));

                OUT.worldPos = inst.pos + pRot;
                OUT.normalWS = nRot;
                OUT.positionHCS = TransformWorldToHClip(OUT.worldPos);
                OUT.colorVar = inst.colorVar;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 albedo = _BaseColor.rgb * lerp(1.0h - _ColorVarAmt, 1.0h + _ColorVarAmt, IN.colorVar);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.worldPos));
                float3 N = normalize(IN.normalWS);
                float3 L = normalize(mainLight.direction);
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);

                float ndl = saturate(dot(N, L) * 0.65 + 0.35);
                half shadow = lerp(0.22h, 1.0h, mainLight.shadowAttenuation);
                half3 sh = max(SampleSH(N), half3(0.18h, 0.20h, 0.22h));
                half3 H = normalize(L + V);
                float spec = pow(saturate(dot(N, H)), lerp(8.0, 48.0, _Smoothness)) * (_Smoothness * 0.35);

                half3 lit = albedo * (sh + mainLight.color * (ndl * shadow)) + mainLight.color * (spec * shadow);
                lit = MixFog(lit, IN.fogFactor);
                return half4(lit, 1.0h);
            }
            ENDHLSL
        }
    }
}
