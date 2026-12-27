// The ground of every land. Five painted layers of the climate are mixed by their heights, so that a path has a sharp, natural edge.
// Vertex: colour = light and warmth of the place (x 4), a not used; uv = weight of layer 1 (path), 2 (rock), 3 (floor of the woods), 4 (shore).
// What is left of 1 is layer 0, the cover of the land. Snow on heights, wet ground, caves, the Fading and the burnt camp are added here.
Shader "CM/Terrain"
{
    Properties
    {
        _Colour0 ("Cover, a = gloss", Color) = (0.2, 0.4, 0.1, 0)
        _Colour1 ("Path", Color) = (0.4, 0.3, 0.2, 0)
        _Colour2 ("Rock", Color) = (0.3, 0.3, 0.3, 0)
        _Colour3 ("Floor of the woods", Color) = (0.2, 0.3, 0.1, 0)
        _Colour4 ("Shore", Color) = (0.6, 0.5, 0.3, 0)
        _Info0 ("Layer, 1 / tile, slope", Vector) = (0, 0.15, 1, 0)
        _Info1 ("Layer, 1 / tile, slope", Vector) = (1, 0.15, 1, 0)
        _Info2 ("Layer, 1 / tile, slope", Vector) = (2, 0.1, 1, 0)
        _Info3 ("Layer, 1 / tile, slope", Vector) = (3, 0.15, 1, 0)
        _Info4 ("Layer, 1 / tile, slope", Vector) = (4, 0.15, 1, 0)
        _SnowColour ("Snow", Color) = (0.9, 0.93, 1, 0)
        _SnowRule ("Snow: begins at, all at, smallest slope", Vector) = (250, 340, 0.62, 0)
        _Water ("Height of the water, 1 = there is water", Vector) = (-0.5, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        HLSLINCLUDE
        #include "CMWorld.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Colour0, _Colour1, _Colour2, _Colour3, _Colour4, _Info0, _Info1, _Info2, _Info3, _Info4, _SnowColour, _SnowRule, _Water;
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float4 weights : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 tint : TEXCOORD2; half4 weights : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.tint = half4(v.color.rgb * 4, ComputeFogFactor(o.positionCS.z)); o.weights = v.weights;
                return o;
            }

            struct Layer { half3 colour; half height, shade, gloss; float3 slope; };

            // One layer: near paint, and the same paint six times as large, so that the eye finds no repetition.
            Layer Take(float3 p, float3 n, float3 dpx, float3 dpy, half4 colour, float4 info, half close)
            {
                Layer l; half4 t, s; float2 uv = p.xz * info.y, dx = dpx.xz, dy = dpy.xz;
                if (info.w > 0.5 && n.y < 0.86)       // rock on a slope: from the sides
                {
                    float3 bent; half2 sg;
                    CMTriplanar(p, dpx, dpy, n, info.x, info.y, info.z, t, bent, sg);
                    l.slope = bent - n; l.shade = sg.x; l.gloss = sg.y; t.rgb *= 0.5;
                }
                else
                {
                    t = CMTintG(uv, info.x, dx * info.y, dy * info.y); s = CMShapeG(uv, info.x, dx * info.y, dy * info.y);
                    [branch] if (close > 0.01)         // for somebody of human size
                    {
                        float2 small = uv * 3.6 + 0.37; half4 t2 = CMTintG(small, info.x, dx * info.y * 3.6, dy * info.y * 3.6), s2 = CMShapeG(small, info.x, dx * info.y * 3.6, dy * info.y * 3.6);
                        t = lerp(t, half4(t2.rgb * lerp(1, t.rgb * 2, 0.35), t2.a), close); s = lerp(s, s2, close);
                    }
                    float2 k = (s.xy * 2 - 1) * info.z; l.slope = float3(k.x, 0, k.y); l.shade = s.z; l.gloss = s.w;
                }
                float2 far = float2(uv.x * 0.80 - uv.y * 0.60, uv.x * 0.60 + uv.y * 0.80) * 0.17;
                half4 f = CMTintG(far, info.x, dx * info.y * 0.17, dy * info.y * 0.17);
                l.colour = colour.rgb * (t.rgb * 2) * lerp(1, f.rgb * 2, 0.55); l.height = t.a; l.gloss *= colour.a;
                return l;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.positionWS, n = normalize(i.normalWS);
                float3 dpx = ddx(p), dpy = ddy(p); float2 dx = dpx.xz, dy = dpy.xz;
                half w[5]; w[1] = i.weights.x; w[2] = i.weights.y; w[3] = i.weights.z; w[4] = i.weights.w; w[0] = saturate(1 - w[1] - w[2] - w[3] - w[4]);
                half4 colours[5] = { _Colour0, _Colour1, _Colour2, _Colour3, _Colour4 };
                float4 infos[5] = { _Info0, _Info1, _Info2, _Info3, _Info4 };

                float eye = distance(p, _WorldSpaceCameraPos); half close = smoothstep(15, 6, eye);
                Layer l[5]; half high = 0; half a[5];
                [unroll] for (int k = 0; k < 5; k++)
                {
                    l[k] = (Layer)0; a[k] = 0;
                    [branch] if (w[k] > 0.01) { l[k] = Take(p, n, dpx, dpy, colours[k], infos[k], close); a[k] = w[k] + l[k].height * 0.55 * saturate(w[k] * 6); high = max(high, a[k]); }
                }
                CMSurface s = (CMSurface)0; half sum = 0, height = 0; float3 slope = 0; half thin = 0;
                [unroll] for (int j = 0; j < 5; j++)
                {
                    half b = max(0, a[j] - high + 0.16) * step(0.01, w[j]);
                    s.colour += l[j].colour * b; s.shade += l[j].shade * b; s.gloss += l[j].gloss * b; slope += l[j].slope * b; height += l[j].height * b; sum += b;
                }
                half inv = 1 / max(sum, 1e-4);
                s.colour *= inv; s.shade *= inv; s.gloss *= inv; slope *= inv; height *= inv;

                half4 soft = CMSoftOn(p, 83, 0), wide = CMSoftOn(p, 340, 0.37);
                s.colour *= i.tint.rgb * (0.80 + 0.40 * soft.y) * lerp(half3(0.95, 1.0, 1.05), half3(1.08, 1.01, 0.88), wide.x);
                float3 bent = normalize(n + slope);

                // the burnt ground of the enemy camp lies over the grass
                half ash = CMAshAt(p, soft.z, soft.y);
                s.colour = lerp(s.colour, lerp(half3(0.050, 0.042, 0.056), half3(0.155, 0.128, 0.150), saturate(height * 0.8 + soft.z * 0.35)), ash);

                // snow: on heights by the rule of the climate, everywhere by the weather
                half line01 = smoothstep(_SnowRule.x, _SnowRule.y, p.y + (soft.x - 0.5) * (_SnowRule.y - _SnowRule.x) * 1.1) * smoothstep(_SnowRule.z - 0.14, _SnowRule.z + 0.06, bent.y + (height - 0.5) * 0.10);
                half snow = max(line01, CMSnowOn(p, bent, height, _CMCover.x) * (1 - ash * 0.5)) * (1 - 0.8 * smoothstep(0.35, 0.9, w[1] - height * 0.3 + 0.15)) * (1 - 0.35 * w[3]);
                [branch] if (snow > 0.01)
                {
                    float2 uv = p.xz * 0.11; half4 t = CMTintG(uv, CM_SNOW, dx * 0.11, dy * 0.11), q = CMShapeG(uv, CM_SNOW, dx * 0.11, dy * 0.11);
                    s.colour = lerp(s.colour, _SnowColour.rgb * t.rgb * 2 * lerp(1, i.tint.rgb, 0.5), snow); s.gloss = lerp(s.gloss, 0.30, snow); s.shade = lerp(s.shade, q.z, snow);
                    bent = normalize(lerp(bent, normalize(n + float3(q.x * 2 - 1, 0, q.y * 2 - 1) * 0.8), snow * 0.8));
                }

                // wet: near the water, and in the rain
                half wet = _Water.y * smoothstep(0.55, 0.05, p.y - _Water.x) * smoothstep(-400, -350, -eye);
                half rain = _CMCover.y * (1 - snow);
                half puddle = rain * smoothstep(0.62, 0.72, soft.z * 0.5 + soft.y * 0.5 - height * 0.18 + 0.12) * smoothstep(0.97, 0.995, n.y);
                wet = max(wet, rain * 0.7);
                s.colour *= 1 - 0.38 * wet; s.gloss = max(s.gloss, max(wet * 0.35, puddle * 0.9));
                bent = normalize(lerp(bent, n, puddle * 0.9));

                // the Fading turns the land to grey glass
                half fade = CMFadingAt(p);
                [branch] if (fade > 0.004)
                {
                    float2 uv = p.xz * 0.075; half4 t = CMTintG(uv, CM_GLASS, dx * 0.075, dy * 0.075), q = CMShapeG(uv, CM_GLASS, dx * 0.075, dy * 0.075);
                    half all = smoothstep(0.0, 0.30, fade * 1.25 - 0.30 * (1 - t.a));
                    half3 glass = half3(0.42, 0.47, 0.54) * t.rgb * 2 * (0.75 + 0.5 * dot(s.colour, half3(0.5, 1, 0.3)));
                    s.colour = lerp(CMGrey(s.colour, fade), glass, all * 0.85); s.gloss = lerp(s.gloss, 0.62, all);
                    bent = normalize(lerp(bent, normalize(n + float3(q.x * 2 - 1, 0, q.y * 2 - 1) * 0.9), all * 0.8));
                }

                s.normal = bent;
                half3 lit = CMLight(s, p, i.positionCS);
                // snow crystals glitter close by
                lit += snow * _MainLightColor.rgb * 0.35 * step(0.9965, frac(sin(dot(floor(p.xz * 9), float2(12.9898, 78.233)) + floor(dot(GetWorldSpaceNormalizeViewDir(p), 1) * 40)) * 43758.5453)) * saturate(1.4 - eye / 60);
                lit += CMWaveEdge(p);
                return half4(CMFog(lit, p, i.tint.a), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0 ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return CMShadowPosition(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
