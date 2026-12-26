// Units: as CM/Painted, but the body parts move (CMUnitPose.hlsl).
Shader "CM/Unit"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Glow", Range(0, 1)) = 0
        _Grey ("Grey", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #define CM_UNIT
        #include "CMCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Tint; float _Glow; float _Grey;
        CBUFFER_END
        #include "CMUnitPose.hlsl"
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex CMUnitVertex
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return CMPaintedColour(i, _Tint.rgb, _Glow, _Grey);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0 ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            struct ShadowVaryings { float4 positionCS : SV_POSITION; };
            ShadowVaryings vert(Attributes v)
            {
                ShadowVaryings o = (ShadowVaryings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = v.positionOS.xyz, n = v.normalOS; float4 c = v.color; float flash;
                CMPose(p, n, c, flash, v.jointA, v.jointB, v.extra);
                p = TransformObjectToWorld(p); n = TransformObjectToWorldNormal(n);
                o.positionCS = CMShadowPosition(p, n);
                return o;
            }
            half4 frag(ShadowVaryings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
