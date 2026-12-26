// Darkness and narrowing sight. Lies on a ball around the head, in front of everything, the same for both eyes.
// Render queue 4000 (Overlay). Text that must be seen in the dark needs a higher queue and ZTest Always.
Shader "Hidden/CM/Veil"
{
    Properties
    {
        _Dark ("Darkness", Range(0, 1)) = 0
        _Closed ("Closed sight", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Overlay" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Dark; float _Closed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 way : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                // From this eye, in the space of the head: so the opening lies far away and both eyes see it at the same place.
                o.way = mul((float3x3)UNITY_MATRIX_I_M, world - GetCameraPositionWS());
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float angle = degrees(acos(clamp(normalize(i.way).z, -1, 1)));
                float edge = lerp(76, -14, _Closed), soft = 14;
                float ring = _Closed > 0 ? smoothstep(edge - soft, edge + soft, angle) : 0;
                return half4(0, 0, 0, max(_Dark, ring));
            }
            ENDHLSL
        }
    }
}
