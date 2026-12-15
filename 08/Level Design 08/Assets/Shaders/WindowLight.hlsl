#ifndef WINDOW_LIGHT_INCLUDED
#define WINDOW_LIGHT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

// Without a valid shadow map there is no way to distinguish the window from a wall.
half WindowVisibility(float3 positionWS)
{
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    float4 coord = TransformWorldToShadowCoord(positionWS);
    if (BEYOND_SHADOW_FAR(coord) || any(abs(coord.xy - 0.5) > 0.5))
        return 0;
    return SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, coord.xyz);
#else
    return 0;
#endif
}

// Henyey-Greenstein relative to isotropic scattering.
float ScatteringPhase(float cosTheta, float g)
{
    float d = max(1.0 + g * g - 2.0 * g * cosTheta, 0.01);
    return (1.0 - g * g) * rsqrt(d) / d;
}

float OpaqueEyeDepth(float4 positionCS)
{
    float2 uv = GetNormalizedScreenSpaceUV(positionCS);
    return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
}

#endif
