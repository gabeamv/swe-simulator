// The working field. Reads the live control map painted by FieldGrid and raises real furrows from it.
Shader "Farm/Field"
{
    Properties
    {
        _Wild ("Overgrown ground", Color) = (0.34, 0.34, 0.15, 1)
        _Soil ("Ploughed soil", Color) = (0.36, 0.245, 0.165, 1)
        _Seeded ("Seeded soil", Color) = (0.45, 0.33, 0.23, 1)
        _Stubble ("Harvested stubble", Color) = (0.52, 0.42, 0.24, 1)
        _Depth ("Furrow depth (m)", Float) = 0.30
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Back

        HLSLINCLUDE
        #include "FarmCommon.hlsl"
        // R = ploughed, G = soil height, B = stripe tone, A = 0 bare / 0.5 seeded / 1 harvested
        TEXTURE2D(_FieldMap); SAMPLER(sampler_FieldMap);
        float4 _FieldRect;      // min x, min z, size x, size z
        float4 _FieldMapTexel;  // 1/width, 1/height, width, height
        CBUFFER_START(UnityPerMaterial)
            half4 _Wild, _Soil, _Seeded, _Stubble;
            float _Depth;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float fog : TEXCOORD2; float2 uv : TEXCOORD3; };

        float EdgeFade(float2 uv)
        {
            float2 m = min(uv, 1.0 - uv) * _FieldRect.zw;
            return saturate(min(m.x, m.y) / 0.5);
        }

        Varyings Vert(Attributes input)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            o.uv = (o.positionWS.xz - _FieldRect.xy) / _FieldRect.zw;
            float4 map = SAMPLE_TEXTURE2D_LOD(_FieldMap, sampler_FieldMap, o.uv, 0);
            o.positionWS.y += (map.g - 0.5) * _Depth * EdgeFade(o.uv);
            o.normalWS = float3(0, 1, 0);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.fog = ComputeFogFactor(o.positionCS.z);
            return o;
        }

        half3 SurfaceNormal(Varyings input, bool front)
        {
            float2 t = _FieldMapTexel.xy;
            float2 metres = 2.0 * _FieldRect.zw * t;
            float l = SAMPLE_TEXTURE2D(_FieldMap, sampler_FieldMap, input.uv - float2(t.x, 0)).g;
            float r = SAMPLE_TEXTURE2D(_FieldMap, sampler_FieldMap, input.uv + float2(t.x, 0)).g;
            float d = SAMPLE_TEXTURE2D(_FieldMap, sampler_FieldMap, input.uv - float2(0, t.y)).g;
            float u = SAMPLE_TEXTURE2D(_FieldMap, sampler_FieldMap, input.uv + float2(0, t.y)).g;
            float3 n = float3((l - r) * _Depth / metres.x, 1.0, (d - u) * _Depth / metres.y);
            float2 p = input.positionWS.xz;
            n.xz += (float2(ValueNoise(p * 14.0), ValueNoise(p * 14.0 + 9.0)) - 0.5) * 0.7;
            return normalize(n);
        }

        half4 Shade(Varyings input, bool front)
        {
            float2 p = input.positionWS.xz;
            float4 map = SAMPLE_TEXTURE2D(_FieldMap, sampler_FieldMap, input.uv);
            float fine = Fbm(p * 2.3);
            float grain = ValueNoise(p * 23.0);

            half3 wild = _Wild.rgb * (0.55 + 0.8 * fine) * (0.85 + 0.3 * grain);
            half3 soil = lerp(_Soil.rgb, _Seeded.rgb, saturate(map.a * 2.0));
            soil *= 0.72 + 0.35 * fine + 0.22 * grain;
            soil *= 0.62 + 0.76 * map.g;                    // darker in the furrow bottoms
            half3 stubble = _Stubble.rgb * (0.6 + 0.5 * grain + 0.3 * fine);
            float harvested = saturate(map.a * 2.0 - 1.0);
            half3 worked = lerp(soil, stubble, harvested * (0.45 + 0.4 * step(0.5, grain)));
            worked *= lerp(0.70, 1.30, map.b);              // stripes: tone depends on driving direction
            half3 color = lerp(wild, worked, smoothstep(0.3, 0.7, map.r + (grain - 0.5) * 0.3));

            half3 n = SurfaceNormal(input, front);
            return half4(FarmLighting(color, 0.12 * map.r * (1.0 - harvested), input.positionWS, n, input.positionCS, 0.1, 0.0), 1);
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
