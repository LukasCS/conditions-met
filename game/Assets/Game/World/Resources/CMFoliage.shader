// Woods and grass of the land. Made for many leaves with few triangles: the leaves are painted.
// Vertex: colour = linear colour, a = light from below to above (shade in the crown); uv.x = 1 / metres of the paint, y = shift, z = layer (below 0: no paint),
// w = metres that the wind moves this point; uv1.x = how much light comes through, y = 1 for snow that may lie on it, z = 0 or 1: blade of grass.
Shader "CM/Foliage"
{
    Properties { _Frost ("Snow that always lies here", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "CMWorld.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Frost;
        CBUFFER_END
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 uvLayerFog : TEXCOORD2; half3 more : TEXCOORD3; float3 still : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                o.still = p * v.uv.x + v.uv.y;          // the paint does not swim when the wind moves the leaves
                p += CMBend(p, v.uv.w);
                o.positionWS = p; o.positionCS = TransformWorldToHClip(p);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color; o.uvLayerFog = float4(v.uv.xyz, ComputeFogFactor(o.positionCS.z)); o.more = v.more.xyz;
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.positionWS, n = normalize(i.normalWS); float3 q3 = i.still, dq = ddx(q3), eq = ddy(q3), side3 = abs(n);
                // the paint comes from the side that the face looks to; among leaves nobody sees where two sides meet
                bool top = side3.y > max(side3.x, side3.z) * 1.15, east = side3.x > side3.z;
                float2 uv = top ? q3.xz : east ? q3.zy : q3.xy, dx = top ? dq.xz : east ? dq.zy : dq.xy, dy = top ? eq.xz : east ? eq.zy : eq.xy;
                CMSurface s = (CMSurface)0;
                half height = 0.5;
                s.colour = i.color.rgb; s.shade = i.color.a; s.gloss = 0; s.thin = i.more.x;
                [branch] if (i.uvLayerFog.z >= 0)
                {
                    float layer = floor(i.uvLayerFog.z + 0.5);
                    half4 t = CMTintG(uv, layer, dx, dy), q = CMShapeG(uv, layer, dx, dy);
                    height = t.a; s.colour *= t.rgb * 2; s.shade *= lerp(1, q.z, 0.7);
                    float3 side = normalize(cross(n, float3(0.02, 1, 0.01))), up = cross(side, n);
                    n = normalize(n + (side * (q.x * 2 - 1) + up * (q.y * 2 - 1)) * 0.75);
                }
                half4 soft = CMSoftOn(p, 83, 0);
                s.colour *= lerp(1, 0.80 + 0.40 * soft.y, i.more.z);        // the same patches as the ground below
                half snow = CMSnowOn(p, n, height * 0.6, max(_Frost, _CMCover.x) * i.more.y);
                s.colour = lerp(s.colour, half3(0.49, 0.57, 0.69), snow); s.thin *= 1 - snow;
                half ash = CMAshAt(p, soft.z, soft.y) * i.more.z;
                s.colour = lerp(s.colour, half3(0.10, 0.085, 0.10), ash);
                half fade = CMFadingAt(p);
                s.colour = lerp(CMGrey(s.colour, fade), half3(0.40, 0.45, 0.52) * (0.6 + 0.8 * height), fade * 0.55); s.gloss = max(s.gloss, fade * 0.5);
                s.normal = n;
                half3 lit = CMLight(s, p, i.positionCS) + CMWaveEdge(p);
                return half4(CMFog(lit, p, i.uvLayerFog.w), 1);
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = TransformObjectToWorld(v.positionOS.xyz); p += CMBend(p, v.uv.w);
                return CMShadowPosition(p, TransformObjectToWorldNormal(v.normalOS));
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
