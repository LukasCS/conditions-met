// River and lake. uv.x = 0..1 across the river (foam at both banks), uv.y = metres along it. A lake uses uv.x = 0.5 inside, 0 at the shore.
Shader "CM/Water"
{
    Properties
    {
        _Color ("Colour", Color) = (0.2, 0.45, 0.6, 1)
        _FoamColor ("Foam", Color) = (0.85, 0.95, 1, 1)
        _FlowSpeed ("Flow, m/s", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "CMCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Color; float4 _FoamColor; float _FlowSpeed;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex CMVertex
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
                float3 p = i.positionWS;
                float2 uv = i.uvFogShine.xy;
                float t = _Time.y, along = uv.y - t * _FlowSpeed;
                float bank = 1 - abs(uv.x * 2 - 1);                                   // 0 at the banks, 1 in the middle
                // Long painted stripes that swim with the river, plus small ripples from the place in the world.
                float warp = CMNoise(float3(uv.x * 5, along * 0.22, t * 0.15));
                float lines = CMNoise(float3(uv.x * 16 + warp * 3, along * 0.32, t * 0.25));
                float ripple = CMNoise(float3(p.x * 0.9, t * 0.7, p.z * 0.9)) - CMNoise(float3(p.x * 0.9 + 0.35, t * 0.7, p.z * 0.9 + 0.35));
                float3 n = normalize(i.normalWS + float3(ripple * 0.35, 0, ripple * 0.35));
                float3 view = GetWorldSpaceNormalizeViewDir(p);
                half3 c = lerp(_Color.rgb * half3(1.15, 1.25, 1.1), _Color.rgb * 0.62, smoothstep(0.05, 0.8, bank));   // deep = darker
                c = lerp(c, _FoamColor.rgb, smoothstep(0.66, 0.74, lines) * 0.35);
                float edge = bank + (CMNoise(float3(uv.x * 9, along * 0.9, t * 0.4)) - 0.5) * 0.16;
                c = lerp(c, _FoamColor.rgb, smoothstep(0.13, 0.06, edge) * 0.85);
                half fade = CMFadingAt(p);
                c = CMGrey(c, fade);
                half3 lit = CMLightAll(c, n, p, i.positionCS, 0);
                half fres = 0.06 + 0.94 * pow(1 - saturate(dot(n, view)), 5);
                Light sun = GetMainLight();
                float3 r = reflect(-view, n);
                lit = lerp(lit, max(SampleSH(r), unity_FogColor.rgb * 0.85), fres * 0.7);
                half glint = pow(saturate(dot(r, sun.direction)), 240) + 0.25 * pow(saturate(dot(r, sun.direction)), 24);
                lit += sun.color * glint * (0.4 + 0.6 * step(0.55, CMNoise(float3(p.x * 3, t * 1.5, p.z * 3)))) * (1 - fade * 0.6);
                lit += CMWaveEdge(p);
                return half4(MixFog(lit, i.uvFogShine.z), 1);
            }
            ENDHLSL
        }
    }
}
