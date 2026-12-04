Shader "VfxLab/V6 Surface"
{
    Properties
    {
        _Noise ("Noise", 2D) = "gray" {}
        [HDR] _Tint ("Tint", Color) = (.14,.42,.62,.85)
        _Mode ("Jet / Wave / Puddle / Ripple / Ice / Haze / Matte", Float) = 0
        _Speed ("Flow speed", Float) = 1
        _Age ("Age", Float) = 0
        _Visibility ("Visibility", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-14" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Mode, _Speed, _Age, _Visibility;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 position = input.positionOS;
                if (_Mode < 1.5)
                {
                    float wobble = .38 + .62 * sin(input.uv.x * 37 - _Age * 13 + input.uv.y * 8);
                    position += input.normalOS * wobble * (_Mode < .5 ? .039 : .059);
                }
                output.positionWS = TransformObjectToWorld(position);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            float Noise(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_Noise, sampler_Noise, frac(uv)).r;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float age = _Age;
                float n = Noise(uv * float2(3.8, 2.3) - float2(age * .82 * _Speed, age * .12));
                float fine = Noise(uv * float2(13, 5) - float2(age * 1.31 * _Speed, -age * .11));
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                float2 distortion = float2(n - .5, fine - .5);
                half3 scene = SampleSceneColor(screen + distortion * .018);
                float radius = length((uv - .5) * 2);
                float fresnel = pow(1 - abs(dot(normalize(input.normalWS),
                    GetWorldSpaceNormalizeViewDir(input.positionWS))), 2.4);
                float alpha = 0;
                half3 color = _Tint.rgb;

                if (_Mode < 1.5)
                {
                    bool wave = _Mode > .5;
                    float head = saturate(age * _Speed);
                    float behindHead = head - uv.x;
                    float band = smoothstep(-.016, .06, behindHead);
                    if (wave)
                        band *= 1 - smoothstep(.14, .39, behindHead);
                    float turbulent = Noise(uv * float2(7.2, 4.1) - float2(age * 2.5, age * .22));
                    float thinRills = saturate(1 - 7 * abs(sin(uv.y * 23 + n * 2.4 + uv.x * 14 - age * 9)));
                    float foam = smoothstep(.52, .80, n * .45 + fine * .25 + turbulent * .24 + fresnel * .17 + thinRills * .15 +
                        .18 * (1 - smoothstep(0, .13, behindHead)));
                    color = lerp(scene * (.57 - .24 * fresnel) + _Tint.rgb * (.36 + .57 * fresnel), half3(.85, 1.12, 1.28), foam * .85);
                    alpha = band * (.54 + .46 * fresnel + .12 * foam);
                }
                else if (_Mode < 2.5)
                {
                    float border = 1 - smoothstep(.69, .99, radius + (n - .5) * .34);
                    float reflection = smoothstep(.51, .79, n * .67 + fine * .33) * fresnel;
                    half3 sky = half3(.55, .72, .83);
                    color = scene * .51 + _Tint.rgb * .18 + sky * (reflection * .42 + .045);
                    alpha = border;
                }
                else if (_Mode < 3.5)
                {
                    float rim = 1 - smoothstep(.035, .12, abs(radius - .83));
                    float echo = 1 - smoothstep(.022, .065, abs(radius - .64));
                    color = lerp(_Tint.rgb * .38, _Tint.rgb, n);
                    alpha = (rim + echo * .27) * (.55 + .45 * n);
                }
                else if (_Mode < 4.5)
                {
                    float cells = Noise(uv * 7.4);
                    float fracture = 1 - smoothstep(.02, .10, abs(cells - .51));
                    color = lerp(half3(.15, .39, .53), _Tint.rgb, fracture * .70 + fine * .30);
                    alpha = (1 - smoothstep(.66, 1.05, radius + .25 * (n - .45))) * (.55 + .45 * fine);
                }
                else if (_Mode < 5.5)
                {
                    half3 warped = SampleSceneColor(screen + distortion * .031 + float2(0, n * .009));
                    color = warped + _Tint.rgb * smoothstep(.65, .98, n) * .046;
                    alpha = (1 - smoothstep(.23, 1, radius)) * (.41 + .59 * n);
                }

                else
                {
                    alpha = 1 - smoothstep(.57, .97, radius);
                }

                return half4(color, saturate(alpha * _Visibility * _Tint.a));
            }
            ENDHLSL
        }
    }
}
