// Shared lighting for the custom farm shaders: one sun, soft shadows, sky ambient, SSAO and fog.
#ifndef FARM_COMMON_INCLUDED
#define FARM_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float3 _LightDirection; // set by URP while it renders the shadow map

float Hash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float ValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = Hash21(i);
    float b = Hash21(i + float2(1, 0));
    float c = Hash21(i + float2(0, 1));
    float d = Hash21(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float Fbm(float2 p)
{
    float v = 0.0;
    float a = 0.5;
    for (int i = 0; i < 4; i++)
    {
        v += a * ValueNoise(p);
        p = p * 2.03 + 17.7;
        a *= 0.5;
    }
    return v;
}

// wrap: how far light bends round the surface (soft for leaves). translucency: glow when looking toward the sun.
half3 FarmLighting(half3 albedo, half smoothness, float3 positionWS, half3 normalWS, float4 positionCS, half wrap, half translucency)
{
    float4 shadowCoord = TransformWorldToShadowCoord(positionWS, false);
    Light sun = GetMainLight(shadowCoord, positionWS, half4(1, 1, 1, 1), true, false);
    half shadow = sun.shadowAttenuation;
    half3 viewDir = GetWorldSpaceNormalizeViewDir(positionWS);

    half ndl = dot(normalWS, sun.direction);
    half diffuse = saturate((ndl + wrap) / (1.0 + wrap));
    half back = pow(saturate(dot(viewDir, -sun.direction)), 3.0) * translucency;

    half occlusion = 1.0;
    #if defined(_SCREEN_SPACE_OCCLUSION)
        occlusion = SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(positionCS));
    #endif

    half3 halfDir = normalize(viewDir + sun.direction);
    half gloss = exp2(8.0 * smoothness + 2.0);
    half spec = pow(saturate(dot(normalWS, halfDir)), gloss) * smoothness * 1.2;

    half3 color = albedo * SampleSH(normalWS) * occlusion;
    color += albedo * sun.color * shadow * (diffuse + back * 1.6) * lerp(1.0, occlusion, 0.4);
    color += sun.color * shadow * spec * saturate(ndl * 4.0);
    return color;
}

float4 FarmShadowPosition(float3 positionWS, float3 normalWS)
{
    float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
    return ApplyShadowClamping(positionCS);
}

#endif
