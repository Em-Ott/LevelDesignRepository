Shader "Custom/Window Sky"
{
    Properties
    {
        [HDR] _Horizon ("Horizon", Color) = (1,1,1,1)
        [HDR] _Zenith ("Upper Sky", Color) = (0.4,0.65,1,1)
        [HDR] _Glow ("Sunlight", Color) = (1,0.85,0.65,1)
        _SunDirection ("Direction to Sun", Vector) = (0,0.3,1,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Horizon;
                half4 _Zenith;
                half4 _Glow;
                float4 _SunDirection;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 position : POSITION)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(position.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.direction = world - GetCameraPositionWS();
                return o;
            }

            float Hash(float2 p)
            {
                float3 a = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                a += dot(a, a.yzx + 33.33);
                return frac((a.x + a.y) * a.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = smoothstep(0.0, 1.0, frac(p));
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x),
                            lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 v = normalize(i.direction);
                float height = smoothstep(-0.08, 0.76, v.y);
                float2 p = v.xy * float2(4.0, 19.0);
                float cloud = Noise(p) * 0.65 + Noise(p * 2.7 + 3.1) * 0.35;
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, height);
                sky = lerp(sky, _Horizon.rgb, 0.32 * smoothstep(0.38, 0.8, cloud));
                float angle = saturate(1.0 - dot(v, _SunDirection.xyz));
                float halo = 0.32 * exp2(-angle * 22) + 0.8 * exp2(-angle * 300);
                float disc = 1.0 - smoothstep(0.000009, 0.000025, angle);
                sky += _Glow.rgb * (halo + disc * 3) * (1.15 - cloud * 0.42);
                return half4(sky * lerp(0.24, 1.0, smoothstep(-0.2, 0.02, v.y)), 1);
            }
            ENDHLSL
        }
    }
}
