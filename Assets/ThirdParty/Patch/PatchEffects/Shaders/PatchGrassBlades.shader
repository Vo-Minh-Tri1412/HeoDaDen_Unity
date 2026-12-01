// Adapted to Unity 6 URP from patch/soil-and-grass (Soil Studio by mohamedachrefelouafi & Patch), MIT License.
Shader "Custom/Patch/GrassBlades"
{
    Properties
    {
        _ColorBase ("Root Color", Color) = (0.11, 0.18, 0.05, 1)
        _ColorTip ("Sunlit Tip Color", Color) = (0.48, 0.62, 0.26, 1)
        _PatchColor ("Dry/Olive Variation Color", Color) = (0.50, 0.54, 0.22, 1)
        _FrostColor ("Frost Tint", Color) = (0.64, 0.86, 0.98, 1)
        _CharColor ("Charred Soot Color", Color) = (0.12, 0.10, 0.09, 1)
        _ColorVarAmt ("Blade Variance", Range(0, 0.6)) = 0.28
        _PatchAmount ("Meadow Patch Blend", Range(0, 1)) = 0.36
        _BaseShade ("Base Occlusion", Range(0.1, 1)) = 0.34
        _Translucency ("Backlight Translucency", Range(0, 1.5)) = 0.55
        _Curl ("Resting Curl (rad)", Range(0, 2.0)) = 0.95
        _WindDir ("Wind Direction XZ", Vector) = (0.85, 0.52, 0, 0)
        _WindStrength ("Wind Strength", Range(0, 1.5)) = 0.34
        _WindSpeed ("Wind Speed", Range(0, 6)) = 1.9
        _WindScale ("Wind Scale", Range(0.05, 1)) = 0.22
        _CullDistance ("Fade Distance (m)", Range(10, 80)) = 52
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
            Name "PatchInstancedGrass"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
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

            struct GrassInstance
            {
                float3 pos;
                float yaw;
                float height;
                float width;
                float phase;
                float colorVar;
                float patchWeight;
            };

            StructuredBuffer<GrassInstance> _Instances;

            TEXTURE2D(_MochiSurfaceState);
            SAMPLER(sampler_MochiSurfaceState);
            float4 _MochiSurfaceStateRect;

            CBUFFER_START(UnityPerMaterial)
                half4 _ColorBase;
                half4 _ColorTip;
                half4 _PatchColor;
                half4 _FrostColor;
                half4 _CharColor;
                float _ColorVarAmt;
                float _PatchAmount;
                float _BaseShade;
                float _Translucency;
                float _Curl;
                float4 _WindDir;
                float _WindStrength;
                float _WindSpeed;
                float _WindScale;
                float _CullDistance;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                uint instanceID   : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldPos    : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float  t           : TEXCOORD2;
                float  colorVar    : TEXCOORD3;
                float  patchWeight : TEXCOORD4;
                float  fogFactor   : TEXCOORD5;
                float3 surfState   : TEXCOORD6; // x=frost, y=scorch, z=wet
            };

            half3 SampleSurfaceState(float2 worldXZ)
            {
                if (_MochiSurfaceStateRect.z <= 0.0) return half3(0, 0, 0);
                float2 uv = (worldXZ - _MochiSurfaceStateRect.xy) * _MochiSurfaceStateRect.zw;
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) return half3(0, 0, 0);
                half4 st = SAMPLE_TEXTURE2D_LOD(_MochiSurfaceState, sampler_MochiSurfaceState, uv, 0);
                return half3(st.g, st.b, st.a);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                GrassInstance inst = _Instances[IN.instanceID];

                float t = saturate(IN.positionOS.y);
                float side = IN.positionOS.x;
                float bladeNorm = IN.positionOS.z;

                float hasClumpData = step(0.001, dot(IN.normalOS.xy, IN.normalOS.xy));
                float2 relDir = hasClumpData > 0.5 ? normalize(IN.normalOS.xy) : float2(1.0, 0.0);
                float relHeightMul = hasClumpData > 0.5 ? max(0.3, IN.normalOS.z) : 1.0;

                float cyInst = cos(inst.yaw);
                float syInst = sin(inst.yaw);
                float2 rootOffWS = hasClumpData > 0.5
                    ? float2(IN.uv.x * cyInst + IN.uv.y * syInst, -IN.uv.x * syInst + IN.uv.y * cyInst)
                    : float2(0.0, 0.0);

                float3 bladePosWS = float3(inst.pos.x + rootOffWS.x, inst.pos.y, inst.pos.z + rootOffWS.y);
                float3 surf = SampleSurfaceState(bladePosWS.xz);
                float scorch = surf.y;
                float frost = surf.x;

                float dist = distance(_WorldSpaceCameraPos.xz, bladePosWS.xz);
                float distFade = 1.0 - smoothstep(_CullDistance * 0.62, _CullDistance, dist);
                float h = inst.height * relHeightMul * distFade * lerp(1.0, 0.24, scorch);
                float w = inst.width * (1.0 - t) * (0.72 + 0.28 * (1.0 - t)) * step(0.01, distFade);

                // Circular arc curl (from Patch/Soil Studio)
                float A = _Curl * (0.7 + 0.6 * inst.colorVar) * lerp(1.0, 0.45, frost);
                float yA, zA, Tc, Ts;
                if (abs(A) > 0.001)
                {
                    yA = h * sin(A * t) / A;
                    zA = h * (1.0 - cos(A * t)) / A;
                    Tc = cos(A * t);
                    Ts = sin(A * t);
                }
                else
                {
                    yA = h * t;
                    zA = 0.0;
                    Tc = 1.0;
                    Ts = 0.0;
                }

                float3 pLocal = float3(side * w, yA, zA);
                float3 nLocal = float3(0.0, -Ts, Tc);

                // Combine tuft yaw with per-blade fan direction
                float cy = cyInst * relDir.x - syInst * relDir.y;
                float sy = syInst * relDir.x + cyInst * relDir.y;
                float3 pR = float3(pLocal.x * cy + pLocal.z * sy, pLocal.y, -pLocal.x * sy + pLocal.z * cy);
                float3 nR = normalize(float3(nLocal.x * cy + nLocal.z * sy, nLocal.y, -nLocal.x * sy + nLocal.z * cy));

                // Travelling wind gusts + per-blade flutter (stiffens when frozen or charred)
                float2 wDir = normalize(_WindDir.xy + float2(1e-4, 0.0));
                float bladePhase = inst.phase + bladeNorm * 2.0943951;
                float gph = dot(bladePosWS.xz, wDir) * _WindScale + _Time.y * _WindSpeed + bladePhase * 0.35;
                float gust = sin(gph) * 0.6 + sin(gph * 0.5 + 1.7) * 0.4;
                float flutter = sin(_Time.y * 7.5 + bladePhase * 3.0) * 0.14;
                float windScale = max(0.0, 1.0 - frost * 0.78 - scorch * 0.7);
                float sway = (gust + flutter) * _WindStrength * windScale * h;
                float2 windOff = wDir * sway * (t * t);

                float3 worldPos = float3(bladePosWS.x + pR.x + windOff.x, bladePosWS.y + pR.y, bladePosWS.z + pR.z + windOff.y);
                OUT.worldPos = worldPos;
                OUT.normalWS = normalize(lerp(nR, float3(0, 1, 0), 0.35));
                OUT.positionHCS = TransformWorldToHClip(worldPos);
                OUT.t = t;
                OUT.colorVar = saturate(inst.colorVar + (bladeNorm - 0.5) * 0.14);
                OUT.patchWeight = inst.patchWeight;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                OUT.surfState = surf;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 baseCol = lerp(_ColorBase.rgb, _ColorTip.rgb, IN.t);
                baseCol *= lerp(1.0 - _ColorVarAmt, 1.0 + _ColorVarAmt * 0.75, IN.colorVar);
                baseCol = lerp(baseCol, _PatchColor.rgb * lerp(0.72, 1.0, IN.t), IN.patchWeight * _PatchAmount);
                baseCol *= lerp(_BaseShade, 1.0, smoothstep(0.0, 0.48, IN.t));

                // Surface reactivity from _MochiSurfaceState: Wet darkens, Frost freezes blades cyan-white, Scorch chars soot-black
                half frost = saturate(IN.surfState.x);
                half scorch = saturate(IN.surfState.y);
                half wet = saturate(IN.surfState.z);
                baseCol *= lerp(1.0, 0.72, wet);
                baseCol = lerp(baseCol, _FrostColor.rgb * lerp(0.7, 1.15, IN.t), frost * 0.85);
                baseCol = lerp(baseCol, _CharColor.rgb, scorch * 0.9);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.worldPos));
                float3 N = normalize(IN.normalWS);
                float3 L = normalize(mainLight.direction);
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);

                float ndl = saturate(dot(N, L) * 0.55 + 0.45);
                half shadow = lerp(0.08h, 1.0h, mainLight.shadowAttenuation);
                half3 sh = max(SampleSH(N) * half3(0.84h, 0.94h, 1.06h), half3(0.16h, 0.22h, 0.28h));
                half3 lit = baseCol * (sh + mainLight.color * (ndl * shadow * lerp(0.82h, 1.18h, IN.t)));

                // Solar translucency (backlit blades only when lit by sun)
                float back = pow(saturate(dot(-V, L)), 2.2);
                lit += baseCol * mainLight.color * back * _Translucency * IN.t * mainLight.shadowAttenuation * (1.0 - scorch);

                // Subtle golden atmospheric perspective toward the sun
                float camDist = distance(_WorldSpaceCameraPos, IN.worldPos);
                float scatterAmt = (1.0 - exp(-camDist * 0.0045)) * pow(saturate(dot(-V, L)), 3.0);
                lit += mainLight.color * scatterAmt * 0.08h;

                lit = MixFog(lit, IN.fogFactor);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }
    }
}
