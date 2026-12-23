Shader "Prototype/Sky"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" }
        Pass
        {
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "DawnSky.hlsl"
            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.d = i.p.xyz; return o; }

            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + 1), f.x), f.y);
            }
            float fbm(float2 p) { float v = 0, a = 0.5; for (int k = 0; k < 5; k++) { v += a * noise(p); p = p * 2.03 + 17.1; a *= 0.5; } return v; }

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float3 c = SkyColor(d);
                float sun = dot(d, RC_SUN);
                float clear = 1 - _RC_Haze;
                c += float3(9, 6.2, 3.4) * smoothstep(0.99955, 0.99985, sun) * clear;
                // High, thin cloud streaks, warm where they face the sun.
                if (d.y > 0.01)
                {
                    float2 uv = d.xz / (d.y + 0.12);
                    float n = fbm(uv * float2(0.9, 2.6) + fbm(uv * 1.3) * 0.8);
                    float m = smoothstep(0.50, 0.78, n) * smoothstep(0.02, 0.16, d.y) * 0.75 * clear;
                    float3 lit = lerp(float3(0.62, 0.52, 0.62), float3(1.35, 0.82, 0.52), saturate(sun * 0.6 + 0.4));
                    c = lerp(c, lit, m);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
