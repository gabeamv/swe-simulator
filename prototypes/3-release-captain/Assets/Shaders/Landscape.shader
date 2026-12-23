// Ground, trees, houses and runway. Simple sunlight plus haze that matches the sky.
// Vertex colour = base colour. uv2.x: 0 use the field texture, 1 use the vertex colour. uv2.y: 1 = water.
Shader "Prototype/Landscape"
{
    Properties
    {
        _BaseMap("Fields", 2D) = "white" {}
        _DetailMap("Fine detail", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "DawnSky.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; float4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 uv : TEXCOORD2; float4 c : COLOR; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n); o.uv = float4(i.uv, i.uv2); o.c = i.c; return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 fields = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy).rgb;
                float d1 = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, i.uv.xy * 420).r;
                float d2 = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, i.uv.xy * 57).r;
                float3 albedo = lerp(fields, i.c.rgb, i.uv.z);
                albedo *= lerp(1, 0.55 + 0.9 * d1 * (0.6 + 0.8 * d2), i.c.a);

                float sun = saturate(dot(n, RC_SUN));
                float wrap = saturate(dot(n, RC_SUN) * 0.6 + 0.4);
                float clear = 1 - _RC_Haze * 0.85;
                float3 light = float3(1.75, 1.08, 0.62) * (sun * 1.15 + wrap * 0.22) * clear
                             + lerp(float3(0.20, 0.17, 0.17), float3(0.40, 0.46, 0.66), n.y * 0.5 + 0.5);
                float3 c = albedo * light;

                float3 view = normalize(i.ws - _WorldSpaceCameraPos);
                float3 ripple = normalize(float3((d1 - 0.5) * 0.10, 1, (d2 - 0.5) * 0.10));
                float3 r = reflect(view, ripple); r.y = abs(r.y);
                float fresnel = 0.12 + 0.88 * pow(1 - saturate(-view.y), 4);
                float3 water = lerp(float3(0.03, 0.06, 0.08), SkyColor(r), fresnel)
                             + float3(3, 1.8, 0.9) * pow(saturate(dot(r, RC_SUN)), 220) * clear;
                c = lerp(c, water, i.uv.w);
                return half4(ApplyHaze(c, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
