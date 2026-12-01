// Adapted to Unity 6 URP from patch/abilities (CinderFieldMaterial, MIT (c) 2026 mohamedachrefelouafi & Patch).
Shader "Custom/Patch/GroundDecal"
{
    Properties
    {
        _GlowColor ("Energy / Crack HDR Color", Color) = (1.0, 0.42, 0.08, 1.0)
        _CharColor ("Scorch / Stain Color", Color) = (0.04, 0.03, 0.03, 1.0)
        _CharOpacity ("Stain Opacity", Range(0, 1)) = 0.75
        _CrackIntensity ("Crack Glow Intensity", Range(0, 4)) = 2.2
        _CrackWidth ("Crack Width", Range(0.02, 0.35)) = 0.10
        _RingIntensity ("Outer Ring Glow", Range(0, 4)) = 1.6
        _PulseSpeed ("Pulse Speed", Range(0, 8)) = 2.4
        _Fade ("Opacity Fade", Range(0, 1)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+5"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PatchGroundFieldDecal"
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GlowColor;
                half4 _CharColor;
                float _CharOpacity;
                float _CrackIntensity;
                float _CrackWidth;
                float _RingIntensity;
                float _PulseSpeed;
                float _Fade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float  fogFactor   : TEXCOORD1;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y) * 2.0 - 1.0;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.uv = IN.uv;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = (IN.uv - 0.5) * 2.0;
                float d = length(p);
                if (d > 1.0) discard;

                float2 dir = d > 1e-4 ? p / d : float2(1, 0);
                float lobe = vnoise2(dir * 2.5) * 0.6 + vnoise2(dir * 5.2 + 7.3) * 0.4;
                float edge = 0.86 + lobe * 0.12;
                float inside = 1.0 - smoothstep(edge - 0.14, edge, d);
                if (inside <= 0.002) discard;

                float u = saturate(d / max(edge, 1e-3));
                float core = pow(1.0 - u, 1.35);

                // Warped zero-crossing fissure network (ported from CinderFieldMaterial.js)
                float2 warp = float2(vnoise2(p * 3.1 + _Time.y * 0.18), vnoise2(p * 3.1 - _Time.y * 0.14 + 4.1)) * 0.35;
                float field = vnoise2((p + warp) * 5.2);
                float crack = 1.0 - smoothstep(0.0, _CrackWidth, abs(field));
                crack *= core;

                // Glowing perimeter ring
                float rim = exp(-pow((u - 0.84) * 10.0, 2.0)) * _RingIntensity * inside;
                float breathe = 0.85 + 0.15 * sin(_Time.y * _PulseSpeed);

                half charA = inside * pow(1.0 - u, 0.75) * _CharOpacity;
                half glowA = saturate((crack * _CrackIntensity + rim) * breathe);
                half fade = saturate(_Fade);
                half alpha = max(charA, glowA) * fade;
                if (alpha <= 0.002h) discard;

                half3 col = lerp(_CharColor.rgb, _GlowColor.rgb * (crack * _CrackIntensity + rim) * breathe, saturate(glowA));
                col = MixFog(col, IN.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
