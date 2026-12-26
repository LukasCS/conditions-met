// A ball around the head. Closes the sight around a direction (S5, the fall of the Hall), or covers everything with one colour.
Shader "CM/StoryVeil"
{
    Properties
    {
        _Color ("Colour", Color) = (0, 0, 0, 1)
        _Direction ("Direction that stays open", Vector) = (0, 0, 1, 0)
        _Open ("Open angle in radians, 0 = closed", Float) = 0
        _Soft ("Soft edge in radians", Float) = 0.4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+900" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _Direction; float _Open, _Soft;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.dir = world - GetCameraPositionWS();      // from this eye, so the opening lies far away and both eyes see it at the same place
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float angle = acos(clamp(dot(normalize(i.dir), normalize(_Direction.xyz)), -1, 1));
                float closed = smoothstep(_Open - _Soft, _Open, angle);
                return half4(_Color.rgb, _Color.a * closed);
            }
            ENDHLSL
        }
    }
}
