// A soft cloud card that always faces the camera. Texture: R = light from above, A = shape.
Shader "Prototype/Cloud"
{
    Properties
    {
        _BaseMap("Shape", 2D) = "white" {}
        _Opacity("Opacity", Range(0,1)) = 0.8
        _StormOnly("Only visible in storms", Range(0,1)) = 0
        _NearFade("Fade when closer than", Float) = 120
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "DawnSky.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float _Opacity, _StormOnly, _NearFade;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float fade : TEXCOORD2; };
            V vert(A i)
            {
                V o;
                float3 centre = TransformObjectToWorld(float3(0,0,0));
                float2 size = float2(length(GetObjectToWorldMatrix()._m00_m10_m20), length(GetObjectToWorldMatrix()._m01_m11_m21));
                float3 look = normalize(centre - _WorldSpaceCameraPos);
                float3 right = normalize(cross(float3(0,1,0), look)), up = cross(look, right);
                o.ws = centre + right * i.p.x * size.x + up * i.p.y * size.y;
                o.cs = TransformWorldToHClip(o.ws);
                o.uv = i.uv;
                float dist = distance(centre, _WorldSpaceCameraPos);
                o.fade = smoothstep(_NearFade * 0.25, _NearFade, dist) * lerp(1, _RC_Storm, _StormOnly);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                float3 view = normalize(i.ws - _WorldSpaceCameraPos);
                float toward = saturate(dot(view, RC_SUN) * 0.5 + 0.5);
                float3 lit = lerp(float3(0.95, 0.74, 0.66), float3(1.55, 1.02, 0.66), toward);
                float3 shade = float3(0.40, 0.40, 0.52);
                float3 c = lerp(shade, lit, t.r);
                c = lerp(c, float3(0.13, 0.14, 0.18) + t.r * 0.22, max(_StormOnly * 0.8, _RC_Haze * 0.7));
                c = ApplyHaze(c, i.ws);
                return half4(c, t.a * _Opacity * i.fade);
            }
            ENDHLSL
        }
    }
}
