Shader "Custom/Dust Mote"
{
    Properties
    {
        [HDR] _Color ("Tint", Color) = (1, 1, 1, 1)
        _Brightness ("Brightness", Float) = 0.15
        _Anisotropy ("Forward Scattering", Range(0, 0.9)) = 0.28
        _CameraFade ("Camera Fade Distance", Float) = 0.8
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Name "Mote"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "WindowLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Brightness;
                float _Anisotropy;
                float _CameraFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 centered = input.uv * 2.0 - 1.0;
                float shape = saturate(1.0 - dot(centered, centered));
                shape *= shape;

                float3 toMote = input.positionWS - _WorldSpaceCameraPos;
                float distance = length(toMote);
                float3 view = toMote / max(distance, 1e-4);

                Light sun = GetMainLight();
                float phase = ScatteringPhase(dot(view, sun.direction), _Anisotropy);
                float eyeDepth = -TransformWorldToView(input.positionWS).z;
                float contact = saturate((OpaqueEyeDepth(input.positionCS) - eyeDepth) * 10.0);
                float fade = smoothstep(0.25, max(0.3, _CameraFade), distance) * contact;
                float energy = shape * fade * input.color.a * _Brightness * WindowVisibility(input.positionWS);
                half3 color = _Color.rgb * input.color.rgb * sun.color * min(phase, 3.0) * energy;
                return half4(color, 0);
            }
            ENDHLSL
        }
    }
}
