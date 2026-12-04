Shader "VfxLab/VXA Film"
{
    Properties
    {
        [HDR] _Tint("Tint", Color) = (.4,.8,1,1)
        _Noise("V6 noise", 2D) = "gray" {}
        _Mode("Shape", Float) = 0
        _Visibility("Visibility", Float) = 1
        _Age("Age", Float) = 0
        _Fracture("Fracture", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+2" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Mode, _Visibility, _Age, _Fracture;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 normal : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.world = TransformObjectToWorld(v.positionOS);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            float Grain(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_Noise, sampler_Noise, frac(uv)).r;
            }

            float Ring(float radius, float center, float width)
            {
                return 1 - smoothstep(width * .34, width, abs(radius - center));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float2 p = uv * 2 - 1;
                float radius = length(p);
                float n = Grain(uv * float2(4.8,3.2) - _Age * float2(.16,-.042));
                float fine = Grain(uv * 13 + n * .12);
                float border = 1 - smoothstep(.62, 1, radius + (n - .5) * .20);
                float angle = atan2(p.y,p.x);
                float alpha = 0;
                half3 color = _Tint.rgb;

                if (_Mode < 1) // ribbon
                {
                    float edge = abs(p.y);
                    float core = exp2(-8 * edge * edge);
                    float splits = abs(frac(uv.x * 14 + n * .35) - .5);
                    float fractured = smoothstep(.01 + .36 * _Fracture, .04 + .36 * _Fracture, splits);
                    float gaps = lerp(1, fractured, smoothstep(0, .10, _Fracture));
                    alpha = (1 - smoothstep(.30,1,edge)) * smoothstep(0,.045,uv.x)
                        * (1-smoothstep(.96,1,uv.x)) * gaps * (.67 + .33 * n);
                    color *= (.44 + core * .99) * (.62 + n * .62);
                }
                else if (_Mode < 2) // warmth: diffuse boundary with convective ripples
                {
                    float air = Ring(radius, .76 + .035 * sin(angle * 5 - _Age * 4), .14);
                    alpha = border * ((1 - radius) * .27 + air * (.30 + .53*n));
                    color *= .84 + .16 * sin(_Age * 8 + n * 6);
                }
                else if (_Mode < 3) // dark volumes share a noisy, tinted silhouette
                {
                    float sphereEdge = pow(1 - abs(dot(normalize(i.normal), GetWorldSpaceNormalizeViewDir(i.world))), 3);
                    color = lerp(_Tint.rgb * .045, _Tint.rgb * .46, sphereEdge * (.36 + n * .64));
                    alpha = (.61 + n * .28) * (.67 + .33 * sphereEdge);
                }
                else if (_Mode < 4) // lens glow (camera-facing)
                {
                    float center = exp2(-12 * radius * radius);
                    float flare = pow(saturate(1 - min(abs(p.x),abs(p.y)) * 18), 2);
                    alpha = border * (center + flare * .42 * (1 - radius) + (1 - radius) * .46);
                    color *= .64 + center * 2.18;
                }
                else if (_Mode < 5) // converging earth fractures
                {
                    float blade = abs(sin(angle * 5 + sin(angle * 9) + radius * 6 + fine * .24));
                    alpha = border * (1-smoothstep(.035,.16,blade)) * smoothstep(.10,.21,radius);
                    color *= .55 + fine * .51;
                }
                else if (_Mode < 6) // gust filaments on a twisted ribbon
                {
                    float band = 1 - smoothstep(.12,.95,abs(p.y));
                    float breath = smoothstep(.23,.83,n + .13 * sin(22*uv.x - _Age * 10));
                    alpha = band * (1 - pow(abs(p.x), 4)) * (.35 + .65 * breath);
                    color *= .58 + fine * .61;
                }
                else if (_Mode < 7) // readable target footprint and oriented dashes
                {
                    float ticks = smoothstep(.48,.8,abs(sin(angle * 10)));
                    alpha = .79*Ring(radius,.91,.04) + Ring(radius,.77,.035)*ticks*.60;
                    alpha += (1-smoothstep(.1,.23,radius)) * .37;
                }
                else if (_Mode < 8) // freeze facets on the water line
                {
                    float cells = abs(n - .5) + abs(Grain(uv * 7.1) - .5) * .35;
                    float fractures = 1 - smoothstep(.016,.071,cells);
                    color *= .48 + .48 * fine + .76 * fractures;
                    alpha = border * (.80 + fine * .20);
                }
                else if (_Mode < 9) // iris halo on a crisp warm-white solid core
                {
                    float facing = abs(dot(normalize(i.normal),GetWorldSpaceNormalizeViewDir(i.world)));
                    float edge = pow(1 - facing, 2);
                    color = lerp(_Tint.rgb * 2.7, _Tint.rgb * .95, edge) * (.90 + n * .20);
                    alpha = .98;
                }
                else if (_Mode < 10) // granular snow sheet with an expanding melt opening in the demo
                {
                    float opening = saturate(_Age) * .87;
                    float aperture = smoothstep(opening - .13, opening + .03, radius + (n - .5) * .22);
                    float grain = smoothstep(.38,.87,n * .57 + fine * .43);
                    color = _Tint.rgb * (.68 + .48 * grain);
                    alpha = border * aperture * (.75 + .25 * fine);
                }
                else // glazing and reflection on crystal faces
                {
                    float3 normal = normalize(i.normal);
                    float3 view = GetWorldSpaceNormalizeViewDir(i.world);
                    float grazing = pow(saturate(1 - abs(dot(view, normal))), 2.1);
                    float cut = saturate(dot(normal, normalize(float3(-.65,.55,-.43))) * .57 + .45);
                    float vein = 1 - smoothstep(.025,.115,abs(frac(uv.y * 6.8 + n * .40) - .5));
                    half3 face = _Tint.rgb * (.24 + cut * .66 + .17 * fine);
                    half3 rim = half3(.47,.84,1.11) * (grazing * .86 + cut * vein * .23);
                    color = face + rim;
                    alpha = .75 + grazing * .22;
                }
                return half4(color, saturate(alpha * _Tint.a * _Visibility));
            }
            ENDHLSL
        }
    }
}





