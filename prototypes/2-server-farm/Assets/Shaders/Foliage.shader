// Grass, weeds, wheat and trees. Vertex colour is the leaf colour, its alpha says how much the wind moves it.
Shader "Farm/Foliage"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Wind ("Wind strength (m)", Float) = 0.12
        _InField ("Ploughable (1 = vanishes where the field is ploughed)", Float) = 0
        _Bend ("Bends under the tractor (1 = yes)", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "FarmCommon.hlsl"
        TEXTURE2D(_FieldMap); SAMPLER(sampler_FieldMap);
        float4 _FieldRect;
        float4 _TractorPos;      // xyz position, w = 1 when valid
        float4 _TractorForward;
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            float _Wind, _InField, _Bend;
        CBUFFER_END

        // uv holds the root (x, z) of the plant so that a whole tuft reacts as one.
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 root : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float fog : TEXCOORD2; half4 color : COLOR; };

        Varyings Vert(Attributes input)
        {
            Varyings o;
            float3 p = TransformObjectToWorld(input.positionOS.xyz);
            float sway = input.color.a;
            float t = _Time.y;
            float gust = sin(t * 1.1 + p.x * 0.18 + p.z * 0.11) * 0.6 + sin(t * 2.7 + p.x * 0.9 + p.z * 0.7) * 0.4;
            p.xz += float2(1.0, 0.35) * (gust + 0.4) * _Wind * sway;

            if (_Bend > 0.5 && _TractorPos.w > 0.5)
            {
                // Position relative to the tractor: x across, y along.
                float2 d = input.root - _TractorPos.xz;
                float2 f = _TractorForward.xz;
                float along = dot(d, f);
                float across = dot(d, float2(f.y, -f.x));
                float press = (1.0 - smoothstep(1.0, 1.7, abs(across))) * smoothstep(-2.2, -1.2, along) * (1.0 - smoothstep(3.0, 4.2, along));
                p.y = lerp(p.y, 0.05, press * sway * 0.92);
                p.xz += f * press * sway * 0.35;
            }
            if (_InField > 0.5)
            {
                float2 uv = (input.root - _FieldRect.xy) / _FieldRect.zw;
                float cut = smoothstep(0.25, 0.75, SAMPLE_TEXTURE2D_LOD(_FieldMap, sampler_FieldMap, uv, 0).r);
                p.xz = lerp(p.xz, input.root, cut);
                p.y = lerp(p.y, -0.6, cut);
            }
            o.positionWS = p;
            o.normalWS = TransformObjectToWorldNormal(input.normalOS);
            o.positionCS = TransformWorldToHClip(p);
            o.fog = ComputeFogFactor(o.positionCS.z);
            o.color = input.color;
            return o;
        }

        half3 SurfaceNormal(Varyings input, bool front) { return normalize(input.normalWS); }

        half4 Shade(Varyings input, bool front)
        {
            half3 albedo = input.color.rgb * _Tint.rgb;
            return half4(FarmLighting(albedo, 0.0, input.positionWS, SurfaceNormal(input, front), input.positionCS, 0.45, 0.8), 1);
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
