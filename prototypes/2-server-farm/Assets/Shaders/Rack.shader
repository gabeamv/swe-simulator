// The crop. Units rise one by one as _Grow goes 0 to 1, LEDs blink per unit; red when bugs are on them.
Shader "Farm/Rack"
{
    Properties
    {
        _LedPower ("LED brightness", Float) = 3.0
        _FullHeight ("Full height (m)", Float) = 1.25
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Back

        HLSLINCLUDE
        #include "FarmCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _LedPower, _FullHeight;
        CBUFFER_END
        UNITY_INSTANCING_BUFFER_START(RackProps)
            UNITY_DEFINE_INSTANCED_PROP(float4, _RackState) // x grow, y ripe, z sick, w random seed
        UNITY_INSTANCING_BUFFER_END(RackProps)

        // color.a < 0.5 marks an LED. uv.x: 0 normal, 1 = rides on top of the stack. uv.y = random per LED.
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float fog : TEXCOORD2; half4 color : COLOR; float2 uv : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };

        Varyings Vert(Attributes input)
        {
            Varyings o;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, o);
            float grow = UNITY_ACCESS_INSTANCED_PROP(RackProps, _RackState).x;
            float top = grow * _FullHeight;
            float3 p = input.positionOS.xyz;
            p.y = input.uv.x > 0.5 ? p.y - _FullHeight + top : min(p.y, top);
            o.positionWS = TransformObjectToWorld(p);
            o.normalWS = TransformObjectToWorldNormal(input.normalOS);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.fog = ComputeFogFactor(o.positionCS.z);
            o.color = input.color;
            o.uv = input.uv;
            return o;
        }

        half3 SurfaceNormal(Varyings input, bool front) { return normalize(input.normalWS); }

        half4 Shade(Varyings input, bool front)
        {
            UNITY_SETUP_INSTANCE_ID(input);
            float4 state = UNITY_ACCESS_INSTANCED_PROP(RackProps, _RackState);
            half3 albedo = input.color.rgb * lerp(1.0, 0.55, state.z);
            half3 c = FarmLighting(albedo, 0.45, input.positionWS, SurfaceNormal(input, front), input.positionCS, 0.1, 0.0);
            if (input.color.a < 0.5)
            {
                float r = frac(input.uv.y * 7.31 + state.w);
                float busy = step(0.45, frac(_Time.y * (0.6 + 2.2 * r) + r * 9.0));
                half3 growing = half3(1.0, 0.5, 0.08) * (0.15 + 0.85 * busy);
                half3 ripe = lerp(half3(0.1, 1.0, 0.35), half3(0.15, 0.75, 1.0), step(0.72, r)) * (0.45 + 0.55 * busy);
                half3 sick = half3(1.0, 0.04, 0.02) * step(0.5, frac(_Time.y * 1.6 + state.w));
                c = lerp(lerp(growing, ripe, state.y), sick, state.z) * _LedPower;
            }
            return half4(c, 1);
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
            #pragma multi_compile_instancing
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
            #pragma multi_compile_instancing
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
            #pragma multi_compile_instancing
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
            #pragma multi_compile_instancing
            half4 DepthNormalsFrag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                return half4(SurfaceNormal(input, front), 0);
            }
            ENDHLSL
        }
    }
}
