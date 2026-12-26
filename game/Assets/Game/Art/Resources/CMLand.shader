// The ground: vertex colour rgb (linear), a = 0..1 grass that bends (blades and tufts; the ground itself uses 0).
Shader "CM/Land"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Glow", Range(0, 1)) = 0
        _Grey ("Grey", Range(0, 1)) = 0
        _Strokes ("Brush strokes", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "CMCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Tint; float _Glow; float _Grey; float _Strokes;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                p += CMBend(p, v.color.a * 0.5);
                Varyings o = CMFinish(p, TransformObjectToWorldNormal(v.normalOS), v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.positionWS;
                half3 c = CMAshOver(i.color.rgb * _Tint.rgb, p);
                // Painted patches: 9 m, 2 m and, only close by, 0.5 m. They change light and warmth, not the colour of the place.
                float far = distance(p, _WorldSpaceCameraPos);
                float a = CMPatches(p.xz * 0.10), b = CMPatches(p.xz * 0.45 + 13), s = CMPatches(p.xz * float2(2.1, 1.2) + 29);
                float near = saturate(1.6 - far / 90);
                float v = (a - 0.5) * 0.5 + (smoothstep(0.32, 0.68, b) - 0.5) * 0.24 + (smoothstep(0.36, 0.64, s) - 0.5) * 0.15 * near;
                c *= 1 + v * _Strokes;
                c = lerp(c, c * half3(1.16, 1.02, 0.74), saturate(a * 1.6 - 0.75) * _Strokes);
                half fade = max(_Grey, CMFadingAt(p));
                c = CMGrey(c, fade);
                half3 lit = CMLightAll(c, normalize(i.normalWS), p, i.positionCS, fade * 0.35);
                lit += _Glow * half3(1.0, 0.45, 0.11) * 0.35;
                lit += CMWaveEdge(p);
                // Shadows of clouds and haze come from the light and the fog.
                return half4(MixFog(lit, i.uvFogShine.z), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0 ZWrite On Cull Off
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
                float3 p = TransformObjectToWorld(v.positionOS.xyz); p += CMBend(p, v.color.a * 0.5);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = CMShadowPosition(p, n);
                return o;
            }
            half4 frag(ShadowVaryings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
