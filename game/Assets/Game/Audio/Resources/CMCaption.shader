// Captions: drawn after everything else and through everything, also over the darkness of S6.
// _Panel = 0: letters from the TextMeshPro distance field, with a dark edge. _Panel = 1: the soft dark plate behind them.
Shader "CM/Caption"
{
    Properties
    {
        _MainTex ("Font atlas", 2D) = "white" {}
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _EdgeColor ("Edge of the letters", Color) = (0.03, 0.02, 0.07, 1)
        _Edge ("Edge width", Range(0, 0.4)) = 0.2
        _Panel ("Plate", Float) = 0
        _HalfSize ("Half size of the plate in metres", Vector) = (0.5, 0.1, 0, 0)
        _Fade ("Fade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _EdgeColor;
                float4 _HalfSize;
                float _Edge;
                float _Panel;
                float _Fade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half alpha : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.alpha = v.color.a;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_Panel > 0.5)
                {
                    float round = min(0.05, _HalfSize.y);
                    float2 q = abs(i.uv) * _HalfSize.xy - (_HalfSize.xy - round);
                    float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - round;
                    return half4(_Color.rgb, _Color.a * saturate(-d / 0.02) * _Fade);
                }
                float distance = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                float soft = max(fwidth(distance) * 0.7, 0.002);
                float face = smoothstep(0.5 - soft, 0.5 + soft, distance);
                float shape = smoothstep(0.5 - _Edge - soft, 0.5 - _Edge + soft, distance);
                half3 colour = lerp(_EdgeColor.rgb, _Color.rgb, face);
                return half4(colour, shape * i.alpha * _Fade);
            }
            ENDHLSL
        }
    }
}
