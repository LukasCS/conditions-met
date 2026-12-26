// Additive light without shadows: vertex colour x _Color, a = strength.
// _Flow moves bright bands along uv.y (ribbons, flames, beams). _Outline 1 = only the outline shines: ghost hands, glass. _Outline -1 = bright in the middle, nothing at the edge: soft light.
Shader "CM/Glow"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (1, 1, 1, 1)
        _Flow ("Bands along uv.y", Range(0, 1)) = 0
        _FlowSpeed ("Speed of the bands", Float) = 1
        _Outline ("1 = outline only, -1 = soft ball of light", Range(-1, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        HLSLINCLUDE
        #include "CMCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Color; float _Flow; float _FlowSpeed; float _Outline;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex CMVertex
            #pragma fragment frag
            #pragma multi_compile_instancing
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half a = i.color.a * _Color.a;
                float along = i.uvFogShine.y * 3 - _Time.y * _FlowSpeed;
                half band = 0.25 + 1.5 * CMNoise(float3(i.uvFogShine.x * 3, along, 1.7)) * smoothstep(0, 0.15, i.uvFogShine.y) * smoothstep(1, 0.8, i.uvFogShine.y);
                a *= lerp(1, band, _Flow);
                half n = saturate(abs(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS))));
                a *= lerp(1, 0.10 + pow(1 - n, 2.2), saturate(_Outline)) * lerp(1, n * n * n, saturate(-_Outline));
                return half4(i.color.rgb * _Color.rgb * a, 1);
            }
            ENDHLSL
        }
    }
}
