// Rocks, walls of a pass, the bridge, crystals, glass and the city of glass.
// Vertex: colour = linear colour, a = shade (1 = open); uv.x = layer of the paint, y = 1 / metres of the tile, z = light that comes out of it 0..n, w = glass 0..1;
// uv1.xyz = foot of a splinter that the Fading pushes out of the ground, w = how deep it lies before (0 = an ordinary stone).
Shader "CM/Stone"
{
    Properties { _Frost ("Snow that always lies here", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "CMWorld.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Frost;
        CBUFFER_END
        float3 Rise(float3 p, float4 foot)
        {
            if (foot.w <= 0) return p;
            float up = _CMFading.z > 0.001 ? saturate((foot.z - _CMFading.x - 6) / max(10, _CMFading.y * 0.25)) * (1 - CMHealedAt(foot.xyz)) : 0;
            up = up * up * (3 - 2 * up);
            return lerp(float3(lerp(foot.xz, p.xz, 0.6), p.y - foot.w).xzy, p, up);
        }
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 foot : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float3 positionWS : TEXCOORD0; float4 normalFog : TEXCOORD1; float4 look : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = Rise(TransformObjectToWorld(v.positionOS.xyz), v.foot);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalFog = float4(TransformObjectToWorldNormal(v.normalOS), ComputeFogFactor(o.positionCS.z));
                o.color = v.color; o.look = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.positionWS, n = normalize(i.normalFog.xyz), bent;
                half4 t; half2 sg;
                CMTriplanar(p, ddx(p), ddy(p), n, floor(i.look.x + 0.5), i.look.y, lerp(0.9, 0.35, i.look.w), t, bent, sg);
                CMSurface s = (CMSurface)0;
                s.colour = i.color.rgb * t.rgb; s.shade = i.color.a * lerp(1, sg.x, 0.7); s.gloss = max(sg.y * 0.5, i.look.w * 0.85); s.normal = bent; s.thin = i.look.w * 0.25;
                half snow = CMSnowOn(p, bent, t.a, max(_Frost, _CMCover.x)) * (1 - i.look.w * 0.6) * saturate(1 - i.look.z);
                s.colour = lerp(s.colour, half3(0.49, 0.57, 0.69), snow); s.gloss = lerp(s.gloss, 0.25, snow);
                s.colour *= 1 - 0.35 * _CMCover.y * (1 - snow); s.gloss = max(s.gloss, _CMCover.y * 0.4);
                half fade = CMFadingAt(p) * (1 - i.look.w);
                s.colour = lerp(CMGrey(s.colour, fade), half3(0.42, 0.47, 0.54) * t.rgb, fade * 0.5); s.gloss = max(s.gloss, fade * 0.5);
                half3 lit = CMLight(s, p, i.positionCS);
                // light from inside: crystals and windows. Stronger at the edges, a slow breath
                half edge = pow(1 - saturate(dot(n, GetWorldSpaceNormalizeViewDir(p))), 2);
                lit += i.color.rgb * i.look.z * (0.45 + 0.8 * edge + 0.12 * sin(_Time.y * 0.9 + p.x + p.z)) * (0.55 + 0.45 * t.a);
                return half4(CMFog(lit + CMWaveEdge(p), p, i.normalFog.w), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0 ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 foot : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return CMShadowPosition(Rise(TransformObjectToWorld(v.positionOS.xyz), v.foot), TransformObjectToWorldNormal(v.normalOS)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
