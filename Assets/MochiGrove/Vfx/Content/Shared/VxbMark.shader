Shader "VfxLab/VXB Mark"
{
    Properties
    {
        [HDR] _Tint("Tint", Color) = (.3,.5,.65,.9)
        _Noise("Grain", 2D) = "gray" {}
        _Mode("Profile", Float) = 0
        _Visibility("Visibility", Float) = 0
        _Age("Age", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+4" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Mode, _Visibility, _Age;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 normal : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                o.world = TransformObjectToWorld(input.positionOS);
                o.normal = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            float Oval(float2 p, float2 center, float2 axes, float grain)
            {
                return 1 - smoothstep(.78, 1.04, length((p - center) / axes) + grain);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float r = length(p);
                float grain = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, frac(i.uv * 7.4)).r;
                float drift = (_Mode < 1 || (_Mode >= 6 && _Mode < 9)) ? _Age * .18 : 0;
                float slow = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, frac(i.uv * 3.4 - drift)).r;
                float grit = (grain - .5) * .3;
                float a;
                half3 color = _Tint.rgb;
                if (_Mode < 1) // Unbroken but turbulent contact front.
                {
                    float ridge = .83 + .045 * sin(atan2(p.y, p.x) * 11 - _Age * 9);
                    a = (1 - smoothstep(.021, .12, abs(r + grit * .32 - ridge))) * (.38 + .62 * slow);
                    color *= .62 + grain * .86;
                }
                else if (_Mode < 2) // Lap of water, snowmelt or wet turf.
                {
                    float rim = r + (slow - .5) * .3;
                    a = (1 - smoothstep(.54, 1, rim)) * (.66 + grain * .34);
                    float3 halfVector = normalize(GetWorldSpaceNormalizeViewDir(i.world) + normalize(float3(-.5,.65,-.25)));
                    float specular = pow(saturate(dot(normalize(i.normal), halfVector)), 18);
                    color *= .62 + grain * .57;
                    color += specular * (.27 + grain * .21);
                }
                else if (_Mode < 3) // Cat pad and four toe beans.
                {
                    a = Oval(p, float2(0,-.30), float2(.50,.45), grit);
                    a = max(a, Oval(p, float2(-.57,.19), float2(.195,.23), grit));
                    a = max(a, Oval(p, float2(-.21,.55), float2(.195,.27), grit));
                    a = max(a, Oval(p, float2(.22,.59), float2(.195,.26), grit));
                    a = max(a, Oval(p, float2(.59,.32), float2(.20,.24), grit));
                }
                else if (_Mode < 4) // Boot heel, sole and transverse lugs.
                {
                    float tread = .50 + .50 * smoothstep(.16,.36,abs(frac((p.y + .10) * 5.3) - .5));
                    a = max(Oval(p,float2(.04,.37),float2(.59,.56),grit),
                        Oval(p,float2(-.09,-.61),float2(.46,.32),grit)) * tread;
                }
                else if (_Mode < 5) // Shoe of the hoof, with open heel and frog.
                {
                    float hoof = length((p - float2(0,.08)) / float2(.77,.84));
                    a = (1 - smoothstep(.08,.20,abs(hoof - .87 + grit)))
                        * smoothstep(-.70,-.50,p.y + abs(p.x) * .15);
                    a = max(a,.55 * Oval(p,float2(0,-.25),float2(.18,.42),grit));
                }
                else if (_Mode < 6) // Broad Titan pad and three long toes.
                {
                    a = Oval(p,float2(0,-.17),float2(.66,.72),grit);
                    a = max(a,Oval(p,float2(-.60,.45),float2(.25,.47),grit));
                    a = max(a,Oval(p,float2(0,.53),float2(.25,.48),grit));
                    a = max(a,Oval(p,float2(.61,.44),float2(.24,.48),grit));
                    a *= .66 + slow * .34;
                }
                else if (_Mode < 7) // Thin silhouette on dedicated owner geometry.
                {
                    float facing = abs(dot(normalize(i.normal), GetWorldSpaceNormalizeViewDir(i.world)));
                    a = pow(1 - facing, 3.2) * (.75 + .25 * slow);
                    color *= 1 + 1.1 * pow(a, 2);
                }
                else if (_Mode < 8) // Feathered wind and mana filaments.
                {
                    a = pow(1 - saturate(abs(p.y)), 2) * smoothstep(.23,.71,slow) * (1-pow(saturate(abs(p.x)),6));
                }
                else if (_Mode < 9) // Orange flame tongues use the same buoyant noise and warm base as V6.
                {
                    float2 flow = float2(i.uv.x * 28 + .05 * _Age, i.uv.y * .88 - _Age * 1.7);
                    float tongues = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, frac(flow)).r;
                    float density = .27 + .57 * tongues + .16 * grain - i.uv.y * 1.12;
                    float heat = smoothstep(.31,.72,density) * (1 - smoothstep(.13,.65,i.uv.y));
                    a = smoothstep(.13,.39,density) * smoothstep(0,.09,i.uv.y) * (.65 + .35 * grain);
                    color = lerp(_Tint.rgb * .67, float3(4.1,.93,.095), heat);
                }
                else // Rough snow, sand and mud around trace samples.
                {
                    a = (1 - smoothstep(.80, 1, max(abs(p.x), abs(p.y)) + grit * .28));
                    color *= .75 + grain * .30 + slow * .10;
                }
                if (_Mode >= 2 && _Mode < 6)
                {
                    color *= .59 + grain * .51 + .35 * smoothstep(.38,.68,slow);
                    float dry = smoothstep(.28,2.7,_Age);
                    half grey = dot(color, float3(.30,.59,.11));
                    color = lerp(color, grey.xxx, dry * .45);
                    a *= 1 - dry * .24;
                    a *= .76 + .24 * grain;
                }
                return half4(color, saturate(a * _Tint.a * _Visibility));
            }
            ENDHLSL
        }
    }
}
