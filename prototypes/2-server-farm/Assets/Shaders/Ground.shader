// Rolling ground: grass, dirt track (from a mask texture) and a patchwork of distant fields.
Shader "Farm/Ground"
{
    Properties
    {
        _TrackMask ("Track mask (R = dirt)", 2D) = "black" {}
        _MaskRect ("Mask area: min x, min z, size x, size z", Vector) = (-54, -72, 128, 128)
        _GrassA ("Grass light", Color) = (0.42, 0.44, 0.17, 1)
        _GrassB ("Grass dark", Color) = (0.29, 0.35, 0.12, 1)
        _Dirt ("Dirt", Color) = (0.58, 0.47, 0.34, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Back

        HLSLINCLUDE
        #include "FarmCommon.hlsl"
        TEXTURE2D(_TrackMask); SAMPLER(sampler_TrackMask);
        CBUFFER_START(UnityPerMaterial)
            float4 _TrackMask_ST;
            float4 _MaskRect;
            half4 _GrassA, _GrassB, _Dirt;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float fog : TEXCOORD2; };

        Varyings Vert(Attributes input)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            o.normalWS = TransformObjectToWorldNormal(input.normalOS);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.fog = ComputeFogFactor(o.positionCS.z);
            return o;
        }

        half3 SurfaceNormal(Varyings input, bool front) { return normalize(input.normalWS); }

        half4 Shade(Varyings input, bool front)
        {
            float2 p = input.positionWS.xz;
            float broad = Fbm(p * 0.045);
            float fine = Fbm(p * 1.7);
            float grain = ValueNoise(p * 19.0);
            half3 grass = lerp(_GrassB.rgb, _GrassA.rgb, saturate(broad * 0.9 + fine * 0.5 - 0.15));
            grass *= 0.86 + 0.28 * grain;

            // Far away the hills are a patchwork of other people's fields.
            float2 q = float2(p.x * 0.96 + p.y * 0.28, p.y * 0.96 - p.x * 0.28);
            float2 cell = floor(q / float2(74.0, 52.0));
            float2 local = frac(q / float2(74.0, 52.0));
            float h = Hash21(cell + 3.7);
            half3 patchColor = h < 0.3 ? half3(0.52, 0.42, 0.17) : h < 0.55 ? half3(0.24, 0.32, 0.10) : h < 0.78 ? half3(0.36, 0.38, 0.14) : half3(0.33, 0.24, 0.15);
            patchColor *= 0.9 + 0.2 * step(0.5, frac(q.y * 0.12)) * step(0.4, h) + 0.15 * (fine - 0.5);
            float2 e = min(local, 1.0 - local) * float2(74.0, 52.0);
            float hedge = 1.0 - smoothstep(1.2, 2.6, min(e.x, e.y) + fine);
            patchColor = lerp(patchColor, half3(0.10, 0.15, 0.05), hedge);
            float away = smoothstep(62.0, 80.0, length((p - float2(10, -8)) * float2(1.0, 1.15)));
            half3 color = lerp(grass, patchColor, away);

            // Dirt track with a ragged edge, wheel ruts read from the G channel.
            float2 uv = (p - _MaskRect.xy) / _MaskRect.zw;
            half4 mask = SAMPLE_TEXTURE2D(_TrackMask, sampler_TrackMask, uv + (fine - 0.5) * 0.006);
            float inside = step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
            float dirt = smoothstep(0.35, 0.65, mask.r + (fine - 0.5) * 0.5) * inside;
            half3 dirtColor = _Dirt.rgb * (0.72 + 0.4 * fine + 0.18 * grain) * (1.0 - 0.28 * mask.g);
            color = lerp(color, dirtColor, dirt);

            half3 n = SurfaceNormal(input, front);
            n = normalize(n + half3(ValueNoise(p * 6.0) - 0.5, 0, ValueNoise(p * 6.0 + 31.0) - 0.5) * 0.35);
            return half4(FarmLighting(color, 0.05, input.positionWS, n, input.positionCS, 0.15, 0.0), 1);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 c = Shade(input, front);
                c.rgb = MixFog(c.rgb, InitializeInputDataFog(float4(input.positionWS, 1.0), input.fog));
                return c;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            Varyings ShadowVert(Attributes input)
            {
                Varyings o = Vert(input);
                o.positionCS = FarmShadowPosition(o.positionWS, o.normalWS);
                return o;
            }
            half4 ShadowFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment DepthFrag

            half DepthFrag(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment DepthNormalsFrag

            half4 DepthNormalsFrag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                return half4(SurfaceNormal(input, front), 0);
            }
            ENDHLSL
        }
    }
}
