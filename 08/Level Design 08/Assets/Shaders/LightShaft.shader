Shader "Custom/Light Shaft"
{
    Properties
    {
        [HDR] _Color ("Tint", Color) = (1, 1, 1, 1)
        _Density ("Density", Range(0, 0.01)) = 0.002
        _Anisotropy ("Forward Scattering", Range(0, 0.9)) = 0.35
        _Extrude ("Extrude (Object Space)", Vector) = (0, -1, 1, 0)
        _EdgeSoftness ("Edge Softness", Range(0.001, 0.5)) = 0.12
        _StartFade ("Start Fade", Range(0.001, 1)) = 0.06
        _EndFade ("End Fade", Range(0.001, 1)) = 0.45
        _CameraFade ("Camera Fade Distance", Float) = 1.2
        [IntRange] _Steps ("Steps", Range(6, 16)) = 10
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Shaft"
            Tags { "LightMode" = "UniversalForward" }

            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off
            ZTest Always
            Cull Front

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "WindowLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Density;
                float _Anisotropy;
                float4 _Extrude;
                float _EdgeSoftness;
                float _StartFade;
                float _EndFade;
                float _CameraFade;
                float _Steps;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                return output;
            }

            // The shaft is the window rectangle (object XY, -0.5..0.5) pushed along _Extrude.
            // ToBox maps object space into a unit box: x, y across the window, z from window (0) to the end (1).
            float3 ToBox(float3 p)
            {
                float w = p.z / _Extrude.z;
                return float3(p.xy - w * _Extrude.xy, w);
            }

            float2 IntersectBox(float3 origin, float3 direction)
            {
                direction = lerp(-1.0, 1.0, step(0.0, direction)) * max(abs(direction), 1e-6);
                float3 inverse = 1.0 / direction;
                float3 t0 = (float3(-0.5, -0.5, 0.0) - origin) * inverse;
                float3 t1 = (float3(0.5, 0.5, 1.0) - origin) * inverse;
                float3 tMin = min(t0, t1);
                float3 tMax = max(t0, t1);
                return float2(max(max(tMin.x, tMin.y), tMin.z), min(min(tMax.x, tMax.y), tMax.z));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 origin = _WorldSpaceCameraPos;
                float3 rayWS = normalize(input.positionWS - origin);

                float3 originBox = ToBox(TransformWorldToObject(origin));
                float3 rayBox = ToBox(TransformWorldToObjectDir(rayWS, false));
                float2 hit = IntersectBox(originBox, rayBox);

                float sceneEye = OpaqueEyeDepth(input.positionCS);
                float3 forward = -UNITY_MATRIX_V[2].xyz;
                float sceneDistance = sceneEye / max(dot(rayWS, forward), 1e-4);

                float tNear = max(hit.x, 0.0);
                float tFar = min(hit.y, sceneDistance);
                if (tFar <= tNear)
                {
                    return 0;
                }

                #if defined(SHADER_API_GLES3)
                    const int steps = 8;
                #else
                    int steps = clamp((int)_Steps, 6, 16);
                #endif
                float stepLength = (tFar - tNear) / steps;
                float dither = frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715))));

                float density = 0.0;
                [loop]
                for (int i = 0; i < steps; i++)
                {
                    float t = tNear + (i + dither) * stepLength;
                    float3 positionWS = origin + rayWS * t;
                    float3 box = originBox + rayBox * t;

                    float edge = smoothstep(0.0, _EdgeSoftness, 0.5 - abs(box.x))
                               * smoothstep(0.0, _EdgeSoftness, 0.5 - abs(box.y));
                    float along = smoothstep(0.0, _StartFade, box.z) * (1.0 - smoothstep(1.0 - _EndFade, 1.0, box.z));
                    float near = saturate(t / _CameraFade);

                    density += edge * along * near * WindowVisibility(positionWS);
                }

                Light sun = GetMainLight();
                float opacity = 1.0 - exp(-density * stepLength * _Density);
                float phase = ScatteringPhase(dot(rayWS, sun.direction), _Anisotropy);
                return half4(_Color.rgb * sun.color * phase * opacity, opacity);
            }
            ENDHLSL
        }
    }
}
