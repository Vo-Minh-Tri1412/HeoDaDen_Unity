// Adapted to Unity 6 URP from patch/elements & patch/abilities (MIT License).
Shader "Custom/Patch/ArcaneRing"
{
    Properties
    {
        _Color ("Ring HDR Color", Color) = (0.35, 0.85, 1.0, 1.0)
        _SecondaryColor ("Accent Color", Color) = (1.0, 0.92, 0.72, 1.0)
        _SpinSpeed ("Spin Speed", Range(-6.0, 6.0)) = 1.4
        _PulseSpeed ("Pulse Speed", Range(0.0, 8.0)) = 2.6
        _RingCount ("Ring Density", Range(1.0, 3.0)) = 2.0
        _RuneDensity ("Rune Segments", Range(4.0, 24.0)) = 12.0
        _Intensity ("HDR Gain", Range(0.5, 5.0)) = 2.2
        _Fade ("Opacity Fade", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+12"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PatchArcaneRingPass"
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _SecondaryColor;
                float _SpinSpeed;
                float _PulseSpeed;
                float _RingCount;
                float _RuneDensity;
                float _Intensity;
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
                float r = length(p);
                if (r > 1.0) discard;

                float theta = atan2(p.y, p.x);
                float t = _Time.y;
                float spinA = theta + t * _SpinSpeed;
                float spinB = theta - t * _SpinSpeed * 0.65;

                // Crisp outer double circle + inner harmonic ring
                float outerA = exp(-pow((r - 0.90) * 34.0, 2.0));
                float outerB = exp(-pow((r - 0.80) * 36.0, 2.0)) * step(1.4, _RingCount);
                float innerR = exp(-pow((r - 0.50) * 30.0, 2.0)) * step(2.0, _RingCount);

                // Sharp 6-point interlocking geometric hexagram star inside the arcane circle
                float a1 = abs(fmod(abs(spinB) + 0.5235988, 2.0943951) - 1.0471976);
                float hexR1 = 0.36 / max(0.32, cos(a1));
                float a2 = abs(fmod(abs(spinB + 1.0471976) + 0.5235988, 2.0943951) - 1.0471976);
                float hexR2 = 0.36 / max(0.32, cos(a2));
                float star1 = exp(-pow((r - hexR1) * 42.0, 2.0)) * step(r, 0.78);
                float star2 = exp(-pow((r - hexR2) * 42.0, 2.0)) * step(r, 0.78);
                float star = max(star1, star2);

                // Rotating procedural rune notches & radial ticks between concentric rings
                float segs = max(6.0, floor(_RuneDensity + 0.5));
                float runeBand = smoothstep(0.56, 0.63, r) * (1.0 - smoothstep(0.74, 0.80, r));
                float glyphWave = sin(spinA * segs) * cos(spinB * segs * 0.5 + sin(r * 22.0));
                float runes = runeBand * smoothstep(0.24, 0.64, abs(glyphWave)) * 1.05;

                float tickBand = smoothstep(0.42, 0.48, r) * (1.0 - smoothstep(0.54, 0.58, r)) * step(1.5, _RingCount);
                float ticks = tickBand * smoothstep(0.62, 0.94, abs(cos(spinB * segs))) * 0.85;

                // Subtle center flare & cardinal alignment ticks
                float coreFlare = exp(-r * r * 14.0) * 0.55;

                float breathe = 0.84 + 0.16 * sin(t * _PulseSpeed + r * 4.5);
                float edgeSoft = 1.0 - smoothstep(0.93, 1.0, r);
                float mask = saturate((outerA + outerB * 0.9 + innerR * 0.82 + star * 0.95 + runes + ticks + coreFlare) * edgeSoft);

                float fade = saturate(_Fade);
                float alpha = saturate(mask * 0.94 * fade);
                if (alpha <= 0.002) discard;

                half accentBlend = saturate(star * 0.8 + coreFlare + runes * 0.6 + outerB * 0.3);
                half3 rgb = lerp(_Color.rgb, _SecondaryColor.rgb, accentBlend);
                rgb *= _Intensity * breathe * mask * fade;

                float fogAmount = saturate(ComputeFogFactor(IN.positionHCS.z));
                rgb = lerp(rgb, MixFog(float3(0, 0, 0), IN.fogFactor) * alpha, 1.0 - fogAmount);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
