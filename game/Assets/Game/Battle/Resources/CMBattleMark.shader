// One shader for everything the battle draws on the ground, at the hand and in the air: rings, lines, footprints, sparks.
// The blend is premultiplied, so one draw call can hold covering marks and glowing ones (uv1.y = 1 means glowing).
Shader "CM/BattleMark"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        _Push ("Depth offset", Float) = -1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off ZTest [_ZTest]
            Offset [_Push], [_Push]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _ZTest; float _Push;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION; half4 color : COLOR;
                float4 shape : TEXCOORD0;      // u, v, shape number, value a
                float2 more : TEXCOORD1;       // value b, glow
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0;
                nointerpolation float4 shape : TEXCOORD1; float fog : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                half3 c = v.color.rgb;
                o.color = half4(c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878), v.color.a);
                o.uv = v.shape.xy;
                o.shape = float4(v.shape.zw, v.more);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // 1 inside, 0 outside, one pixel soft
            half Inside(float d) { return saturate(0.5 - d / max(fwidth(d), 1e-5)); }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.uv;
                int kind = (int)(i.shape.x + 0.5);
                float a = i.shape.y, b = i.shape.z;
                float r = length(uv);
                half cover = 1;
                if (kind == 1) { cover = saturate(1 - r); cover *= cover; }                         // soft spot
                else if (kind == 2)                                                                  // ring, filled clockwise from the top
                {
                    float mid = (1 + b) * 0.5, wide = (1 - b) * 0.5;
                    cover = Inside(abs(r - mid) - wide);
                    float turn = frac(atan2(uv.x, uv.y) / 6.2831853 + 1);
                    cover *= turn <= a ? 1 : 0.22;
                }
                else if (kind == 3)                                                                  // line on the ground with arrows that run
                {
                    float edge = abs(uv.x);
                    float run = frac((uv.y + edge * 0.9) * 0.45 - _Time.y * 1.4);
                    cover = Inside(edge - 0.94) * (edge > 0.74 ? 0.75 : 0.22 + 0.7 * smoothstep(0.45, 0.6, run) * smoothstep(1.0, 0.9, run));
                }
                else if (kind == 4)                                                                  // footprint
                {
                    float sole = length((uv - float2(0, 0.28)) / float2(0.62, 0.66)) - 1;
                    float heel = length((uv - float2(0, -0.66)) / float2(0.42, 0.3)) - 1;
                    cover = saturate(0.5 - min(sole, heel) * 4);
                }
                else if (kind == 5)                                                                  // wind on the ground: uv.x = angle, uv.y = way
                {
                    float lines = smoothstep(0.55, 1.0, sin(uv.x * 22 + sin(uv.y * 5) * 0.8) * 0.5 + 0.5);
                    float run = smoothstep(0.2, 0.9, frac(uv.y * 1.6 - _Time.y * 1.3 + floor(uv.x * 3.5) * 0.37));
                    float border = max(smoothstep(0.93, 0.99, abs(uv.x)), smoothstep(0.95, 0.99, uv.y));
                    cover = saturate(lines * run * 0.8 + border * 0.7 + 0.08) * smoothstep(0, 0.12, uv.y);
                }
                else if (kind == 6) { cover = saturate(1 - abs(uv.x)) * saturate(1 - uv.y * uv.y); }  // streak, thin at both ends
                else if (kind == 7)                                                                  // area of a power
                {
                    float edge = smoothstep(0.86, 0.93, r) * Inside(r - 0.98);
                    float wave = smoothstep(0.12, 0.0, abs(r - frac(_Time.y * a)));
                    cover = saturate(edge + (0.16 + 0.35 * wave * b) * step(r, 0.95));
                }
                half glow = i.shape.w;
                half alpha = i.color.a * cover;
                half3 c = lerp(MixFog(i.color.rgb, i.fog), i.color.rgb, glow);
                return half4(c * alpha, alpha * (1 - glow));
            }
            ENDHLSL
        }
    }
}
