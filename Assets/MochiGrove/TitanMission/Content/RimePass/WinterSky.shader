Shader "MochiGrove/Rime Pass/Winter sky"
{
    Properties
    {
        _Night("Night", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Night;
            CBUFFER_END

            struct Varyings { float4 position:SV_POSITION; float3 direction:TEXCOORD0; };
            Varyings Vertex(float4 vertex : POSITION)
            {
                Varyings output;
                output.position = TransformObjectToHClip(vertex.xyz);
                output.direction = vertex.xyz;
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }

            float Noise(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                    lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }

            float Clouds(float2 p)
            {
                return Noise(p)*.55 + Noise(p*2.07+5.7)*.26 + Noise(p*4.31-2.8)*.125 + Noise(p*7.6)*.065;
            }

            float Stars(float2 uv, float scale, float chance)
            {
                float2 cell = floor(uv*scale);
                float2 delta = frac(uv*scale) - (.18+.64*float2(Hash(cell+31),Hash(cell-18)));
                float seed = Hash(cell);
                float radius = lerp(.075,.19,frac(seed*67));
                float antialias = clamp(length(fwidth(uv*scale)),.016,.20);
                return step(chance,seed)*(1-smoothstep(radius,radius+antialias,length(delta)));
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.direction);
                float rise = max(0,ray.y);
                float2 angular = float2(atan2(ray.x,ray.z),asin(ray.y));
                float3 moonDirection = normalize(float3(-.34,.657,.90));
                float moonDot = dot(moonDirection,ray);
                float moonDist = length(ray-moonDirection);
                float3 day = lerp(float3(.57,.73,.86),float3(.079,.36,.66),saturate(rise*2.3));
                float3 night = lerp(float3(.028,.084,.207),float3(.008,.018,.060),saturate(rise*1.78));
                night += float3(.025,.094,.232)*pow(saturate(moonDot),9);
                float2 veilUV = angular*float2(7,9);
                float bandOffset = (angular.x*.59+angular.y-.40+Noise(veilUV*.76)*.18)*4.0;
                float band = exp(-bandOffset*bandOffset);
                float billow = Clouds(veilUV*1.36);
                float veil = smoothstep(.37,.76,billow)*band*smoothstep(.06,.20,rise);
                night += float3(.018,.103,.254)*veil;
                night += float3(.063,.365,.57)*veil*veil*.47;
                float starMask = smoothstep(.018,.155,rise);
                float star = Stars(angular+13,84,.939)*.30 + Stars(angular-7.2,161,.961)*.095 +
                    Stars(angular+3.9,33,.987)*.59;
                night += float3(.58,.79,1)*star*starMask;
                float2 cloudUV = float2(angular.x*3.3, angular.y*6.7) + float2(6.2,.08);
                cloudUV.x += _Time.y*.005;
                float field = Clouds(cloudUV);
                float2 bank = (angular-float2(-.26,.33))*float2(1.8,4.3);
                float lowCloud = max(.85*exp(-dot(bank,bank)), .74*exp(-dot(bank-float2(.48,-.52),bank-float2(.48,-.52))*1.38));
                float daylightField = field + .37*lowCloud - .12;
                float cloudWindow = smoothstep(.023,.13,rise)*(1-smoothstep(.34,.60,rise));
                float cloud = smoothstep(.42,.60,field)*cloudWindow;
                float rim = smoothstep(.45,.52,field)*(1-smoothstep(.52,.63,field))*cloudWindow;
                float litCloud = smoothstep(.38,.72,daylightField)*cloudWindow;
                float cloudFace = smoothstep(.36,.78,field+.12*rise);
                day = lerp(day,lerp(float3(.52,.68,.85),float3(.88,.96,1),cloudFace),litCloud*.93);
                night = lerp(night,float3(.021,.065,.147),cloud*.78) + float3(.09,.26,.46)*rim*.62;
                float moon = 1-smoothstep(.034,.036,moonDist);
                float craters = Clouds((ray.xy-moonDirection.xy)*200+17);
                float moonDetail = smoothstep(.29,.63,craters);
                night += float3(.21,.57,.92)*exp(-moonDist*16)*.32;
                night = lerp(night,lerp(float3(.30,.60,.86),float3(.75,.92,1.12),moonDetail)*1.37,moon);
                return half4(lerp(day,night,_Night),1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}