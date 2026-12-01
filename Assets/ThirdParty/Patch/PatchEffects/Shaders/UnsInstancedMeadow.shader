// Stylized GPU-instanced meadow grass & wildflowers for UltimateNatureStarter meshes in Unity 6 URP.
Shader "Custom/MochiGrove/UnsInstancedMeadow"
{
    Properties
    {
        _BaseMap ("Albedo Alpha", 2D) = "white" {}
        _BaseColor ("Root Tint", Color) = (0.28, 0.50, 0.16, 1)
        _TipColor ("Sunlit Tip Tint", Color) = (0.58, 0.80, 0.28, 1)
        _PatchColor ("Olive Meadow Variation", Color) = (0.48, 0.62, 0.20, 1)
        _FrostColor ("Frost Tint", Color) = (0.66, 0.88, 1.0, 1)
        _CharColor ("Charred Soot Color", Color) = (0.12, 0.10, 0.09, 1)
        _Cutoff ("Alpha Cutoff", Range(0.1, 0.9)) = 0.36
        _MeshMinY ("Mesh Local Min Y", Float) = 0.0
        _MeshHeight ("Mesh Local Height", Float) = 1.0
        _BaseScale ("Mesh Uniform Scale", Float) = 1.0
        _ColorVarAmt ("Blade Variance", Range(0, 0.5)) = 0.22
        _PatchAmount ("Meadow Patch Blend", Range(0, 1)) = 0.28
        _BaseShade ("Base Occlusion", Range(0.2, 1)) = 0.48
        _Translucency ("Backlight Translucency", Range(0, 1.5)) = 0.50
        _WindDir ("Wind Direction XZ", Vector) = (0.85, 0.52, 0, 0)
        _WindStrength ("Wind Strength", Range(0, 1.5)) = 0.28
        _WindSpeed ("Wind Speed", Range(0, 6)) = 1.8
        _WindScale ("Wind Scale", Range(0.05, 1)) = 0.20
        _CullDistance ("Fade Distance (m)", Range(10, 160)) = 110
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
        }

        Pass
        {
            Name "UnsInstancedMeadowForward"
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

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MochiSurfaceState);
            SAMPLER(sampler_MochiSurfaceState);
            float4 _MochiSurfaceStateRect;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _TipColor;
                half4 _PatchColor;
                half4 _FrostColor;
                half4 _CharColor;
                float _Cutoff;
                float _MeshMinY;
                float _MeshHeight;
                float _BaseScale;
                float _ColorVarAmt;
                float _PatchAmount;
                float _BaseShade;
                float _Translucency;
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
                float2 uv          : TEXCOORD0;
                float3 worldPos    : TEXCOORD1;
                float3 normalWS    : TEXCOORD2;
                float  t           : TEXCOORD3;
                float  colorVar    : TEXCOORD4;
                float  patchWeight : TEXCOORD5;
                float  fogFactor   : TEXCOORD6;
                float3 surfState   : TEXCOORD7; // x=frost, y=scorch, z=wet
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

                float3 surf = SampleSurfaceState(inst.pos.xz);
                float frost = surf.x;
                float scorch = surf.y;

                float dist = distance(_WorldSpaceCameraPos.xz, inst.pos.xz);
                float distFade = 1.0 - smoothstep(_CullDistance * 0.72, _CullDistance, dist);
                float visMask = step(0.008, distFade);

                float localY = IN.positionOS.y - _MeshMinY;
                float t = saturate(localY / max(0.05, _MeshHeight));

                float scaleH = inst.height * _BaseScale * distFade * lerp(1.0, 0.24, scorch) * visMask;
                float scaleXZ = inst.width * _BaseScale * distFade * visMask;

                float3 pLocal = float3(IN.positionOS.x * scaleXZ, localY * scaleH, IN.positionOS.z * scaleXZ);
                float cy = cos(inst.yaw);
                float sy = sin(inst.yaw);
                float3 pR = float3(pLocal.x * cy + pLocal.z * sy, pLocal.y, -pLocal.x * sy + pLocal.z * cy);
                float3 nR = normalize(float3(IN.normalOS.x * cy + IN.normalOS.z * sy, IN.normalOS.y, -IN.normalOS.x * sy + IN.normalOS.z * cy));

                // Smooth travelling wind gust + subtle flutter locked at root (t == 0) and stiffened when frozen or scorched.
                float2 wDir = normalize(_WindDir.xy + float2(1e-4, 0.0));
                float gph = dot(inst.pos.xz, wDir) * _WindScale + _Time.y * _WindSpeed + inst.phase * 0.45;
                float gust = sin(gph) * 0.62 + sin(gph * 0.5 + 1.6) * 0.38;
                float flutter = sin(_Time.y * 5.8 + inst.phase * 2.7 + IN.positionOS.x * 1.9) * 0.12;
                float windScale = max(0.0, 1.0 - frost * 0.80 - scorch * 0.72);
                float sway = (gust + flutter) * _WindStrength * windScale * scaleH;
                float2 windOff = wDir * sway * (t * t);

                float3 worldPos = float3(inst.pos.x + pR.x + windOff.x, inst.pos.y + pR.y, inst.pos.z + pR.z + windOff.y);
                OUT.worldPos = worldPos;
                OUT.normalWS = normalize(lerp(nR, float3(0, 1, 0), 0.65));
                OUT.positionHCS = TransformWorldToHClip(worldPos);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.t = t;
                OUT.colorVar = inst.colorVar;
                OUT.patchWeight = inst.patchWeight;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                OUT.surfState = surf;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half alpha = max(tex.a, tex.r);
                clip(alpha - _Cutoff);

                half3 gradTint = lerp(_BaseColor.rgb, _TipColor.rgb, IN.t);
                half3 baseCol = tex.rgb * gradTint;
                baseCol *= lerp(1.0 - _ColorVarAmt, 1.0 + _ColorVarAmt * 0.75, IN.colorVar);
                baseCol = lerp(baseCol, tex.rgb * _PatchColor.rgb, IN.patchWeight * _PatchAmount);
                baseCol *= lerp(_BaseShade, 1.0, smoothstep(0.0, 0.45, IN.t));
                float distXZ = distance(_WorldSpaceCameraPos.xz, IN.worldPos.xz);
                half farBlend = smoothstep(_CullDistance * 0.48, _CullDistance * 0.96, distXZ) * 0.62h;
                baseCol = lerp(baseCol, _BaseColor.rgb * 0.85h, farBlend);

                // Surface reactivity from _MochiSurfaceState: Wet darkens, Frost freezes cyan-white, Scorch chars soot-black
                half frost = saturate(IN.surfState.x);
                half scorch = saturate(IN.surfState.y);
                half wet = saturate(IN.surfState.z);
                baseCol *= lerp(1.0, 0.72, wet);
                baseCol = lerp(baseCol, _FrostColor.rgb * lerp(0.75, 1.12, IN.t), frost * 0.84);
                baseCol = lerp(baseCol, _CharColor.rgb, scorch * 0.90);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.worldPos));
                float3 N = normalize(IN.normalWS);
                float3 L = normalize(mainLight.direction);
                float3 V = normalize(_WorldSpaceCameraPos - IN.worldPos);

                float ndl = saturate(dot(N, L) * 0.50 + 0.50);
                half shadow = lerp(0.08h, 1.0h, mainLight.shadowAttenuation);
                half3 sh = max(SampleSH(N) * half3(0.84h, 0.94h, 1.06h), half3(0.16h, 0.22h, 0.28h));
                half3 lit = baseCol * (sh + mainLight.color * (ndl * shadow * lerp(0.84h, 1.14h, IN.t)));

                float back = pow(saturate(dot(-V, L)), 2.2);
                lit += baseCol * mainLight.color * back * _Translucency * IN.t * mainLight.shadowAttenuation * (1.0 - scorch);

                half burnEdge = smoothstep(0.04h, 0.30h, scorch) * (1.0h - smoothstep(0.58h, 0.92h, scorch));
                half flicker = 0.72h + 0.28h * sin(_Time.y * 14.0 + IN.worldPos.x * 3.1 + IN.worldPos.z * 2.7);
                lit += half3(2.8h, 0.95h, 0.14h) * (burnEdge * flicker * lerp(0.5h, 1.2h, IN.t));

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
