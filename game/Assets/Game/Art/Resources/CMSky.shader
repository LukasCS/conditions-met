// Sky for RenderSettings.skybox. _Clouds: painted high clouds. _Stars: for the night and the dark scenes.
Shader "CM/Sky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.2, 0.42, 0.75, 1)
        _HorizonColor ("Horizon", Color) = (0.85, 0.8, 0.7, 1)
        _GroundColor ("Below the horizon", Color) = (0.45, 0.5, 0.45, 1)
        _SunColor ("Sun", Color) = (1, 0.85, 0.6, 1)
        _SunDirection ("Towards the sun", Vector) = (0.4, 0.3, 0.6, 0)
        _Clouds ("High clouds", Range(0, 1)) = 0.45
        _Stars ("Stars", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Background" "Queue" = "Background" "PreviewType" = "Skybox" }
        HLSLINCLUDE
        #include "CMCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _TopColor, _HorizonColor, _GroundColor, _SunColor, _SunDirection; float _Clouds, _Stars;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            // No LightMode tag here: with one, URP does not draw this as the sky.
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct SkyVaryings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            SkyVaryings vert(Attributes v)
            {
                SkyVaryings o = (SkyVaryings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }
            half4 frag(SkyVaryings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir), s = normalize(_SunDirection.xyz);
                float up = saturate(d.y), near = saturate(dot(d, s));
                half3 c = lerp(_HorizonColor.rgb, _TopColor.rgb, pow(up, 0.55));
                // The horizon is warm on the side of the sun.
                float flat = dot(normalize(d.xz + 1e-4), normalize(s.xz + 1e-4)) * 0.5 + 0.5;
                c = lerp(c, _SunColor.rgb, pow(flat, 3) * exp(-up * 7) * 0.45);
                if (_Clouds > 0 && d.y > 0.02)
                {
                    float2 q = d.xz / (d.y + 0.12);
                    float t = _Time.y * 0.004;
                    float m = CMNoise(float3(q * float2(0.9, 1.7) + t, 1)) * 0.6 + CMNoise(float3(q * float2(2.3, 4.6) + t * 2, 5)) * 0.3 + CMNoise(float3(q * float2(6, 11), 9)) * 0.1;
                    float body = smoothstep(0.50, 0.68, m) * smoothstep(0.02, 0.18, d.y);
                    half3 lit = lerp(c * 1.15 + 0.12, _SunColor.rgb, 0.25 + 0.55 * near * near);
                    c = lerp(c, lit, body * _Clouds * 0.8);
                }
                if (_Stars > 0)
                {
                    float3 g = d * 90, cell = floor(g);
                    float h = CMHash(cell);
                    float star = step(0.965, h) * smoothstep(0.45, 0.05, length(frac(g) - 0.5));
                    c += star * _Stars * (0.5 + 0.5 * sin(_Time.y * (1 + h * 40) + h * 900)) * half3(0.85, 0.92, 1);
                }
                c = lerp(c, _GroundColor.rgb, smoothstep(0.0, -0.06, d.y));
                c += _SunColor.rgb * (smoothstep(0.9993, 0.9996, dot(d, s)) + 0.35 * pow(near, 220) + 0.16 * pow(near, 14)) * smoothstep(-0.05, 0.01, d.y);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
