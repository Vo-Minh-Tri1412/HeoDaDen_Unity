// Ported to Unity 6 URP from patch/elements Void Singularity (MIT License): Gargantua event horizon, photon ring & Kepler disk.
Shader "Custom/Patch/VoidSingularity"
{
    Properties
    {
        _DiskOuterColor ("Outer Accretion Color", Color) = (0.48, 0.16, 0.92, 1.0)
        _DiskInnerColor ("Photon Ring & Core Color", Color) = (0.94, 0.84, 1.0, 1.0)
        _ShadowRadius ("Horizon Radius", Range(0.08, 0.25)) = 0.145
        _Intensity ("HDR Brightness", Range(0.5, 5.0)) = 2.6
        _Fade ("Opacity Fade", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+19"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PatchVoidSingularityPass"
            Cull Front
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DiskOuterColor;
                half4 _DiskInnerColor;
                float _ShadowRadius;
                float _Intensity;
                float _Fade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posOS       : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posOS = IN.positionOS.xyz;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 ro = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 rd = normalize(IN.posOS - ro);

                float b = dot(ro, rd);
                float c = dot(ro, ro) - 0.25;
                float disc = b * b - c;
                if (disc <= 0.0) discard;

                // Closest impact parameter bRay from black hole center (0,0,0)
                float tClosest = max(0.0, -b);
                float3 pClosest = ro + rd * tClosest;
                float bRay = length(pClosest);
                float rs = _ShadowRadius;
                float t = _Time.y;

                // Dark event horizon shadow core (blocks background sharply at rs)
                float shadowMask = 1.0 - smoothstep(rs * 0.94, rs * 1.05, bRay);

                // Razor-bright photon ring hugging the event horizon + outer lensing halo
                float photonRing = exp(-pow((bRay - rs * 1.06) / (rs * 0.14), 2.0)) * 2.4;
                float einsteinHalo = exp(-pow(max(bRay - rs, 0.0) / 0.14, 2.0)) * 0.55;

                // Tilted Kepler accretion disk slicing through center + grav-lensed over/under arch
                float3 diskN = normalize(float3(0.18, 0.92, -0.34));
                float denom = dot(rd, diskN);
                float diskEnergy = 0.0;
                float diskRadial = 0.0;
                if (abs(denom) > 1e-4)
                {
                    float tDisk = -dot(ro, diskN) / denom;
                    if (tDisk > 0.0)
                    {
                        float3 hit = ro + rd * tDisk;
                        float rHit = length(hit);
                        float ang = atan2(hit.z, hit.x);
                        float spin = ang + t * (1.8 / max(0.12, rHit));
                        float bands = 0.55 + 0.45 * sin(rHit * 58.0 + sin(spin * 2.0) * 1.6) * (0.65 + 0.35 * cos(spin * 3.0 - rHit * 24.0));
                        float inMask = smoothstep(rs * 1.08, rs * 1.28, rHit);
                        float outMask = 1.0 - smoothstep(0.28, 0.48, rHit);
                        float doppler = 1.0 + 0.45 * hit.x / max(0.08, rHit);
                        diskEnergy = inMask * outMask * bands * doppler * 1.35;
                        diskRadial = saturate(1.0 - (rHit - rs * 1.1) / 0.32);
                    }
                }

                // Lensed back-side arch wrapping near photon sphere
                float archMask = smoothstep(rs * 0.98, rs * 1.15, bRay) * (1.0 - smoothstep(rs * 1.2, rs * 2.1, bRay));
                float archSwirl = 0.65 + 0.35 * sin(atan2(pClosest.y, pClosest.x) * 4.0 - t * 3.5);
                float archEnergy = archMask * archSwirl * 0.85;

                float totalLight = (photonRing + einsteinHalo + diskEnergy + archEnergy) * _Intensity;
                half3 lightCol = lerp(_DiskOuterColor.rgb, _DiskInnerColor.rgb, saturate(photonRing * 0.55 + diskRadial * 0.7));
                half3 rgb = lightCol * totalLight * (1.0 - shadowMask * 0.85) + _DiskInnerColor.rgb * (photonRing * 0.8);

                float fade = saturate(_Fade);
                float boundFade = 1.0 - smoothstep(0.42, 0.50, bRay);
                float alpha = saturate(max(shadowMask, totalLight * 0.52) * boundFade * fade);
                if (alpha <= 0.002) discard;

                return half4(rgb * boundFade * fade, alpha);
            }
            ENDHLSL
        }
    }
}
