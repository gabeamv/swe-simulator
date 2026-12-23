// Golden-hour sky: vertical gradient, warm glow round the sun, thin drifting cloud.
Shader "Farm/EveningSky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.22, 0.40, 0.66, 1)
        _Mid ("Middle", Color) = (0.62, 0.68, 0.72, 1)
        _Horizon ("Horizon", Color) = (1.0, 0.76, 0.50, 1)
        _SunGlow ("Sun glow", Color) = (1.0, 0.62, 0.28, 1)
        _SunDir ("Direction to the sun", Vector) = (-0.8, 0.3, -0.3, 0)
        _Clouds ("Cloud amount", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "FarmCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Mid, _Horizon, _SunGlow;
                float4 _SunDir;
                float _Clouds;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.dir = positionOS.xyz;
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.dir);
                float3 s = normalize(_SunDir.xyz);
                float up = saturate(d.y);
                half3 c = lerp(_Horizon.rgb, _Mid.rgb, smoothstep(0.0, 0.22, up));
                c = lerp(c, _Zenith.rgb, smoothstep(0.12, 0.75, up));
                float toSun = saturate(dot(d, s));
                c += _SunGlow.rgb * (pow(toSun, 6.0) * 0.35 + pow(toSun, 60.0) * 0.6);

                float2 uv = d.xz / (d.y + 0.18) * float2(1.1, 2.2) + _Time.y * 0.004;
                float n = Fbm(uv) * 0.65 + Fbm(uv * 2.7 + 5.0) * 0.35;
                float cloud = smoothstep(0.50, 0.78, n) * smoothstep(0.02, 0.22, d.y) * _Clouds;
                half3 cloudColor = lerp(half3(0.78, 0.70, 0.72), half3(1.25, 0.95, 0.68), pow(toSun, 1.5) * 0.7 + 0.3);
                c = lerp(c, cloudColor, cloud);
                c += half3(1.0, 0.86, 0.62) * smoothstep(0.9992, 0.9997, dot(d, s)) * 9.0 * (1.0 - cloud * 0.7);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
