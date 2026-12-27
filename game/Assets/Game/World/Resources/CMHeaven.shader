// The sky for all hours: colours, sun, high thin clouds, moon, stars and the northern lights. No LightMode tag: Unity draws it as a skybox.
Shader "CM/Heaven"
{
    Properties
    {
        _Top ("Top", Color) = (0.05, 0.2, 0.6, 1)
        _Middle ("Middle", Color) = (0.2, 0.5, 0.8, 1)
        _Horizon ("Horizon", Color) = (0.7, 0.8, 0.9, 1)
        _SunColour ("Sun", Color) = (1, 0.95, 0.8, 1)
        _SunWay ("Way to the sun, w = size", Vector) = (0, 1, 0, 1)
        _MoonWay ("Way to the moon", Vector) = (0, 1, 0, 0)
        _Night ("Night, aurora, high clouds, flash", Vector) = (0, 0, 0.5, 0)
        _Cloud ("Light on the high clouds", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "CMWorld.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Top, _Middle, _Horizon, _SunColour, _SunWay, _MoonWay, _Night, _Cloud;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 way : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.way = v.positionOS.xyz;
                return o;
            }

            float Star(float3 d, float cells, float amount)
            {
                float3 q = d * cells, c = floor(q); float r = frac(sin(dot(c, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                if (r > amount) return 0;
                float3 at = c + 0.5 + 0.3 * (frac(sin(dot(c, float3(39.3, 11.1, 83.2))) * float3(4375.8, 2341.3, 9123.1)) - 0.5);
                float far = length(q - at), wide = max(0.10, fwidth(q.x) + fwidth(q.y) + fwidth(q.z));      // never smaller than a picture point, so it does not flicker
                return smoothstep(wide, 0, far) * (0.35 + 0.65 * r / amount) * min(1, 0.10 / wide * 1.6);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.way); float y = d.y, up = saturate(y);
                half3 c = lerp(_Horizon.rgb, _Middle.rgb, smoothstep(0.0, 0.24, up)); c = lerp(c, _Top.rgb, smoothstep(0.12, 0.85, up));
                c = lerp(c, unity_FogColor.rgb, smoothstep(0.075, -0.01, y));
                float s = saturate(dot(d, _SunWay.xyz));
                half towards = pow(saturate(dot(d, _SunWay.xyz) * 0.5 + 0.5), 5);
                c += _CMHaze.rgb * (_CMHaze.a * towards * smoothstep(0.45, -0.02, y));
                half night = _Night.x;

                // high clouds, drawn out by the wind; they end before the horizon
                float2 q = d.xz / (y + 0.16); float2 wind = _CMWind.xz * _Time.y * 0.0016;
                half4 n1 = CMSoft(q * float2(0.045, 0.075) + wind), n2 = CMSoft(q * float2(0.11, 0.21) - wind * 0.6 + 0.3);
                half veil = smoothstep(0.52 - 0.22 * _Night.z, 0.80 - 0.18 * _Night.z, n1.x * 0.65 + n2.y * 0.35) * smoothstep(0.03, 0.22, y) * saturate(_Night.z * 1.4);
                c = lerp(c, _Cloud.rgb * (0.86 + 0.14 * n2.x) + _SunColour.rgb * pow(s, 24) * 0.35, veil * 0.72);

                // sun
                float size = 0.0009 * _SunWay.w;
                half disc = smoothstep(1 - size, 1 - size * 0.55, s) * step(-0.02, y);
                c += _SunColour.rgb * (disc * 3 * (1 - veil * 0.8) + pow(s, 900) * 0.8 + pow(s, 60) * 0.16);

                [branch] if (night > 0.01)
                {
                    half clear = night * (1 - veil) * smoothstep(0.02, 0.25, y);
                    float milky = CMSoft(d.xz * 0.21 + 0.1).x * smoothstep(0.45, 0.0, abs(dot(d, normalize(float3(0.5, 0.35, -0.8)))));
                    c += clear * (Star(d, 90, 0.035) * half3(1, 0.96, 0.88) + Star(d, 170, 0.03 + 0.05 * milky) * half3(0.75, 0.85, 1) * 0.7 + milky * half3(0.035, 0.045, 0.075));
                    float m = dot(d, _MoonWay.xyz);
                    half moon = smoothstep(0.99935, 0.99952, m);
                    float3 mr = normalize(cross(_MoonWay.xyz, float3(0, 1, 0))), mu = cross(mr, _MoonWay.xyz);
                    half spots = CMSoft(float2(dot(d, mr), dot(d, mu)) * 9 + 0.21).y;
                    c = lerp(c, half3(0.95, 0.95, 0.88) * (0.62 + 0.5 * spots), moon * night * (1 - veil * 0.6));
                    c += night * half3(0.45, 0.55, 0.78) * (pow(saturate(m), 700) * 0.32 + pow(saturate(m), 40) * 0.07);
                    [branch] if (_Night.y > 0.01)
                    {
                        // northern lights: slow curtains in the north
                        float a = atan2(d.x, d.z), t = _Time.y * 0.012; float bend = CMSoft(float2(a * 0.32 + t, 0.3)).x - 0.5;
                        half low = smoothstep(0.10 + 0.22 * bend, 0.22 + 0.22 * bend, y) * smoothstep(0.75, 0.22, y - 0.2 * bend);
                        half rays = 0.45 + 0.55 * CMSoft(float2(a * 1.6 - t * 1.5 + bend, y * 0.05)).z;
                        half part = smoothstep(0.35, 0.65, CMSoft(float2(a * 0.18 - t * 0.5, 0.8)).y) * smoothstep(-0.2, 0.5, d.z);
                        c += clear * _Night.y * low * rays * part * lerp(half3(0.10, 0.62, 0.38), half3(0.32, 0.22, 0.66), smoothstep(0.2, 0.55, y));
                    }
                }
                c += _Night.w * half3(0.36, 0.40, 0.52) * (0.5 + 0.5 * n1.x);
                c = CMGrey(c, 0.35 * _CMFading.z * smoothstep(0.35, 0.0, y) * smoothstep(0.1, 0.8, d.z));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
