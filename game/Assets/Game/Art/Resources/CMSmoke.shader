// Smoke of the models prop.smoke: upright veils that turn to the eye round their long axis. Noise that climbs eats holes into them, so they wind,
// tear and come apart. No round puffs. uv.x = across, uv.y = height 0..1, shine (TEXCOORD3 x) = which veil.
Shader "CM/Smoke"
{
    Properties { _Tall ("Height in metres", Float) = 3.2 _Speed ("Speed", Float) = 0.30 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "CMCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Tall; float _Speed;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float t = v.uv.y, seed = v.extra.x * 9 + 1, wide = lerp(0.16, 0.95, pow(max(t, 1e-4), 0.75)), climb = t * 2.2 - _Time.y * _Speed;
                float3 foot = TransformObjectToWorld(float3(0, 0, 0)); float size = length(TransformObjectToWorldDir(float3(0, 1, 0), false)); foot.xz += frac(foot.zx * 0.37) * 0.001;
                float2 sway = (float2(CMNoise(float3(climb, seed, foot.x)), CMNoise(float3(climb, seed + 5, foot.z))) - 0.5) * 1.5 * t;
                float3 p = foot + float3(sway.x + _CMWind.x * _CMWind.w * t * t * 0.9, t * _Tall, sway.y + _CMWind.z * _CMWind.w * t * t * 0.9) * size;
                float3 side = cross(float3(0, 1, 0), GetCameraPositionWS() - p); side /= max(length(side), 1e-3);
                p += side * (v.uv.x * 2 - 1) * wide * size;
                Varyings o = CMFinish(p, float3(0, 1, 0), v); o.brush = float4(v.uv.x * 2 - 1, t, wide, seed);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float u = i.brush.x, t = i.brush.y, seed = i.brush.w, up = t * 3.4 - _Time.y * _Speed * 1.9;
                float2 bend = float2(CMNoise(float3(u * 1.3, up * 0.9, seed)), CMNoise(float3(u * 1.3 + 9, up * 0.9, seed + 3))) - 0.5;
                float n = CMNoise(float3(u * i.brush.z * 2.4 + bend.x * 2.2, up * 1.3 + bend.y * 1.6, seed)) * 0.65 + CMNoise(float3(u * i.brush.z * 5.6 + bend.y * 3, up * 2.9, seed + 7)) * 0.35;
                float body = 1 - u * u, a = smoothstep(0.30 + 0.24 * t, 0.86, n + 0.34 * body - 0.10) * body * smoothstep(0, 0.06, t) * (1 - t) * (1 - t * 0.4) * 0.80;
                Light sun = GetMainLight(); half3 light = SampleSH(half3(0, 1, 0)) + sun.color * (0.34 + 0.40 * n);
                half3 c = i.color.rgb * light; c = MixFog(c, i.uvFogShine.z);
                return half4(CMGrey(c, CMFadingAt(i.positionWS)), saturate(a));
            }
            ENDHLSL
        }
    }
}
