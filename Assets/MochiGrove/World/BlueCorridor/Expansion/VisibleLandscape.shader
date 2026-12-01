Shader "MochiGrove/Corridor/Visible landscape"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 position : POSITION;
                half3 normal : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float dither = frac(dot(floor(input.position.xy), float2(.7548777, .5698403)));
                clip(input.color.a - dither);
                Light sun = GetMainLight();
                half directional = saturate(dot(normalize(input.normal), sun.direction));
                half3 color = SRGBToLinear(input.color.rgb) * (.61 + sun.color * (.23 + .16 * directional));
                half haze = .68 * (1 - exp2(-distance(input.world, GetCameraPositionWS()) * .003));
                return half4(lerp(color, half3(.22, .34, .39), haze), 1);
            }
            ENDHLSL
        }
    }
}
