// Water of the land: river, lake, fords and ice. The depth stands in the vertices, so no depth texture is needed.
// Vertex: uv.x = metres across, y = metres along the river; uv1.x = depth in metres, y = speed of the water, z = rough water (fords) 0..1.
Shader "CM/River"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.03, 0.12, 0.17, 1)
        _Shallow ("Shallow", Color) = (0.20, 0.42, 0.40, 1)
        _Foam ("Foam", Color) = (0.85, 0.93, 0.96, 1)
        _Ice ("Ice on the banks", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-60" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "CMWorld.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Shallow, _Foam; float _Ice;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 more : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float4 uvFog : TEXCOORD1; float3 more : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uvFog = float4(v.uv, ComputeFogFactor(o.positionCS.z), 0); o.more = v.more.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.positionWS, view = GetWorldSpaceNormalizeViewDir(p);
                float depth = i.more.x, speed = i.more.y, rough = i.more.z, t = _Time.y;
                float2 uv = i.uvFog.xy;
                half4 a = CMShape(uv / 5.3 + float2(0.02 * t, -t * speed * 0.19), CM_RIPPLES), b = CMShape(uv.yx / 8.1 + float2(-t * speed * 0.11, 0.03 * t) + 0.4, CM_RIPPLES), c = CMShape(p.xz / 26 + _CMWind.xz * t * 0.02, CM_RIPPLES);
                float2 slope = ((a.xy + b.xy) - 1) * (0.30 + 0.35 * rough) + (c.xy * 2 - 1) * 0.12;
                float3 n = normalize(float3(slope.x, 1, slope.y));
                float eye = distance(p, _WorldSpaceCameraPos);
                n = normalize(lerp(n, float3(0, 1, 0), saturate(eye / 900)));

                half4 soft = CMSoftOn(p, 47, 0);
                half deep = 1 - exp(-max(depth, 0) * 1.5);
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, saturate(deep * (0.85 + 0.3 * soft.y)));

                Light sun = GetMainLight(TransformWorldToShadowCoord(p), p, half4(1, 1, 1, 1));
                half cave = CMCaveAt(p), open = sun.shadowAttenuation * sun.distanceAttenuation * CMClouds(p) * (1 - cave);
                half fres = 0.03 + 0.97 * pow(1 - saturate(dot(n, view)), 5);
                float3 mirror = reflect(-view, n); mirror.y = abs(mirror.y);
                half3 sky = lerp(SampleSH(float3(0, 1, 0)) * 1.15, unity_FogColor.rgb, saturate(1 - mirror.y * 1.6));
                half3 lit = body * (SampleSH(float3(0, 1, 0)) + sun.color * open * (0.55 + 0.45 * saturate(dot(n, sun.direction))));
                lit = lerp(lit, sky, fres * 0.85);
                half glint = pow(saturate(dot(n, normalize(sun.direction + view))), 260);
                lit += sun.color * glint * open * 1.6 * saturate(1.2 - eye / 700);

                // foam: at the shore, behind stones of a ford, and thin lines on fast water
                half4 f = CMSoft(uv / float2(9, 17) + float2(0, -t * speed * 0.055)), g = CMSoftOn(p, 11, 0.3); float2 pdx = ddx(p.xz) / 6.5, pdy = ddy(p.xz) / 6.5; f = lerp(f, 0.5, saturate(eye / 500));
                half lace = f.z * 0.55 + g.z * 0.45;
                half shore = smoothstep(0.34, 0.02, depth + (lace - 0.5) * 0.35);
                half white = max(shore * smoothstep(0.36, 0.56, lace + 0.10 * sin(t * 0.8 + p.x * 0.4 + p.z * 0.3)) * 0.85, rough * smoothstep(0.55, 0.68, lace) * 0.8);
                half3 foam = _Foam.rgb * (SampleSH(float3(0, 1, 0)) + sun.color * open * 0.8);
                lit = lerp(lit, foam, white);
                half alpha = saturate(max(max(0.30 + 0.70 * smoothstep(0.0, 1.0, depth), fres), white));
                alpha *= smoothstep(-0.06, 0.04, depth);

                [branch] if (_Ice > 0)
                {
                    half cover = smoothstep(0.02, 0.10, _Ice * 1.35 - depth * 0.75 + (soft.y - 0.5) * 1.3 + (g.y - 0.5) * 0.4) * (1 - 0.65 * rough);
                    half4 it = CMTintG(p.xz / 6.5, CM_ICE, pdx, pdy), is = CMShapeG(p.xz / 6.5, CM_ICE, pdx, pdy);
                    float3 inorm = normalize(float3(is.x * 2 - 1, 2.4, is.y * 2 - 1));
                    half drift = smoothstep(0.50, 0.68, CMSoftOn(p, 23, 0).y * 0.7 + it.a * 0.3);
                    half3 ice = lerp(half3(0.36, 0.55, 0.66) * it.rgb * 2 * 0.75, half3(0.84, 0.89, 0.97), drift);
                    half3 il = ice * (SampleSH(inorm) + sun.color * open * CMStep(dot(inorm, sun.direction))) + sun.color * open * pow(saturate(dot(inorm, normalize(sun.direction + view))), 90) * 0.8 * (1 - drift);
                    il = lerp(il, sky, fres * 0.4);
                    lit = lerp(lit, il, cover); alpha = lerp(alpha, 0.97, cover);
                }
                half fade = CMFadingAt(p);
                lit = CMGrey(lit, fade * 0.9);
                return half4(CMFog(lit + CMWaveEdge(p), p, i.uvFog.z), alpha);
            }
            ENDHLSL
        }
    }
}
