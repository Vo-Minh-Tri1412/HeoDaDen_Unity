// Adapted to Unity 6 URP: additive vertical plasma energy beam for elemental spell impacts.
Shader "Custom/Patch/EnergyBeam"
{
    Properties
    {
        _Color ("Outer Beam Color", Color) = (0.35, 0.85, 1.0, 1.0)
        _CoreColor ("Core Beam Color", Color) = (1.0, 0.96, 0.88, 1.0)
        _ScrollSpeed ("Scroll Speed", Range(0.5, 10.0)) = 4.5
        _Intensity ("HDR Intensity", Range(0.5, 6.0)) = 2.6
        _Fade ("Opacity Fade", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+15"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PatchEnergyBeamPass"
            Cull Off
            ZWrite Off
            Blend One One

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _CoreColor;
                float _ScrollSpeed;
                float _Intensity;
                float _Fade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 worldPos    : TEXCOORD1;
                float3 normalWS    : TEXCOORD2;
                float  localY      : TEXCOORD3;
                float  fogFactor   : TEXCOORD4;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.uv = IN.uv;
                OUT.localY = saturate((IN.positionOS.y + 1.0) * 0.5);
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionHCS = TransformWorldToHClip(OUT.worldPos);
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float y = IN.localY;
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);
                float facing = abs(dot(N, V));
                float coreMask = pow(saturate(facing), 2.2);
                float sheathMask = pow(saturate(facing), 0.75);

                float t = _Time.y * _ScrollSpeed;
                float angle = IN.uv.x * 6.2831853;
                float streakA = 0.5 + 0.5 * sin(angle * 6.0 + y * 5.0 - t * 1.4);
                float streakB = 0.5 + 0.5 * cos(angle * 4.0 - y * 9.0 + t * 2.1);
                float plasma = lerp(0.55, 1.25, streakA * 0.65 + streakB * 0.35);

                float vFade = smoothstep(0.0, 0.14, y) * pow(1.0 - smoothstep(0.25, 1.0, y), 1.35);
                float fade = saturate(_Fade);
                half3 rgb = lerp(_Color.rgb * sheathMask, _CoreColor.rgb, coreMask * 0.85) * plasma * vFade * _Intensity * fade;

                float fogAmount = saturate(ComputeFogFactor(IN.positionHCS.z));
                rgb *= fogAmount;
                return half4(rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
