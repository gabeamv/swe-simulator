// The dawn sky as a function of direction. The sky, the clouds and the distance haze on the
// landscape all use it, so far-away hills melt into exactly the colour behind them.
#ifndef DAWN_SKY_INCLUDED
#define DAWN_SKY_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// Keep in step with SceneBuilder.SunDirection.
#define RC_SUN normalize(float3(-0.62, 0.23, 0.78))

float _RC_Haze;     // 0 clear, 1 inside a storm cloud
float _RC_Storm;    // how visible the storm clouds are
float _RC_GroundY;  // world height of the valley floor

float3 HorizonColor(float3 d)
{
    float toward = saturate(dot(normalize(float3(d.x, 0, d.z) + 1e-5), normalize(float3(RC_SUN.x, 0, RC_SUN.z))) * 0.5 + 0.5);
    float3 c = lerp(float3(0.50, 0.47, 0.60), float3(1.05, 0.62, 0.36), toward * toward * toward);
    return lerp(c, float3(0.25, 0.265, 0.31), _RC_Haze * 0.9);
}

float3 SkyColor(float3 d)
{
    float up = saturate(d.y);
    float3 mid = float3(0.36, 0.45, 0.66), zenith = float3(0.10, 0.19, 0.42);
    float3 c = lerp(HorizonColor(d), mid, smoothstep(0.0, 0.30, up));
    c = lerp(c, zenith, smoothstep(0.18, 0.85, up));
    float s = saturate(dot(d, RC_SUN));
    float clear = 1 - _RC_Haze;
    c += float3(1.0, 0.55, 0.22) * (pow(s, 9) * 0.35 + pow(s, 90) * 0.8) * clear;
    return lerp(c, float3(0.24, 0.255, 0.30), _RC_Haze * 0.88);
}

// Blend a lit surface into the haze. World position in, colour out.
float3 ApplyHaze(float3 color, float3 positionWS)
{
    float3 v = positionWS - _WorldSpaceCameraPos;
    float dist = length(v);
    float height = max(0, positionWS.y - _RC_GroundY);
    float density = 0.00009 * (1 + 0.9 * exp(-height / 45.0)) + _RC_Haze * 0.0013;
    float fog = 1 - exp(-dist * density);
    return lerp(color, HorizonColor(v / max(dist, 1e-3)), fog);
}
#endif
