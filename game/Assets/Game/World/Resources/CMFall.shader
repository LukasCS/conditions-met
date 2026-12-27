// What falls from the sky: rain, snow, ash; and what floats: fireflies, embers, pollen. One mesh of small patches in a box that goes with the eye.
// The box grows with the giant, so rain is fine for him and heavy for a man. Vertex: position 0..1 in the box, uv.xy = corner, z = random, w = 1 for a thing that floats (position in world metres).
Shader "CM/Fall"
{
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+20" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "CMWorld.hlsl"
            float4 _CMFallBox;          // xyz = middle of the box (the head), w = its width in metres
            float4 _CMFallMany;         // how many of them: x rain, y snow, z ash, w = storm that drives them
            float4 _CMMotes;            // rgb = colour, a = how many float
            float4 _CMMoteLook;         // x = size in metres, y = 1 they rise like embers, z = blink, w = own light 0..1

            struct Attributes { float4 positionOS : POSITION; float4 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float3 uvFog : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 seed = v.positionOS.xyz, p, along = float3(0, 1, 0); float rnd = v.uv.z, t = _Time.y; float2 half2size = 0; half4 colour = 0;
                float3 sh = SampleSH(float3(0, 1, 0)) + _MainLightColor.rgb * 0.35;
                if (v.uv.w > 0.5)
                {
                    float show = step(rnd, _CMMotes.a);
                    p = seed + float3(sin(t * 0.31 + rnd * 90), 0.35 * sin(t * 0.47 + rnd * 50), cos(t * 0.27 + rnd * 70)) * 1.6;
                    float rise = frac(t * 0.045 + rnd * 7) ; p.y += _CMMoteLook.y * rise * 13; p.xz += _CMWind.xz * _CMMoteLook.y * rise * 9;
                    half blink = lerp(1, smoothstep(0.1, 0.9, sin(t * (0.7 + rnd) + rnd * 60)), _CMMoteLook.z) * lerp(1, smoothstep(0, 0.1, rise) * (1 - rise), _CMMoteLook.y);
                    half2size = _CMMoteLook.x * (0.6 + 0.8 * frac(rnd * 13)) * show;
                    colour = half4(_CMMotes.rgb * lerp(sh, 1, _CMMoteLook.w), 0.0) * blink;
                }
                else
                {
                    float box = _CMFallBox.w; float3 corner = _CMFallBox.xyz - box * 0.5;
                    float rain = _CMFallMany.x, snow = _CMFallMany.y, ash = _CMFallMany.z, storm = _CMFallMany.w, scale = box / 16;
                    float all = max(rain, max(snow, ash)); float show = step(rnd, all);
                    bool drop = rain > max(snow, ash);
                    float3 wind = float3(_CMWind.x, 0, _CMWind.z);
                    float3 speed = drop ? float3(0, -9, 0) + wind * (1 + 6 * storm) : float3(0, -1.1 - rnd, 0) * (ash > snow ? 0.55 : 1) + wind * (0.5 + 7.5 * storm);
                    speed *= scale * (0.8 + 0.4 * frac(rnd * 17));
                    float3 way = seed * box + speed * t;
                    if (!drop) way += float3(sin(t * 0.9 + rnd * 60), 0, cos(t * 0.7 + rnd * 80)) * 0.35 * scale;
                    p = corner + frac((way - corner) / box) * box;
                    float far = distance(p, _WorldSpaceCameraPos) / scale;
                    half soft = smoothstep(0.7, 2.0, far) * smoothstep(8.0, 5.5, far);        // never right at the eye, no hard end of the box
                    along = drop ? normalize(speed) : along;
                    half2size = (drop ? float2(0.0045, 0.17) : ash > snow ? float2(0.017, 0.012) : float2(0.013, 0.013) * (0.7 + 0.8 * frac(rnd * 31))) * scale * show;
                    if (!drop && storm > 0.1) { along = normalize(speed); half2size.y *= 1 + 2.5 * storm; }
                    half3 c = drop ? half3(0.62, 0.72, 0.84) : ash > snow ? half3(0.42, 0.42, 0.46) : half3(0.96, 0.98, 1);
                    colour = half4(c * sh, 1) * soft * (drop ? 0.34 : 0.85) * (1 - CMCaveAt(p));
                    colour.rgb *= 1;
                }
                float3 toEye = normalize(_WorldSpaceCameraPos - p + 1e-4), right = normalize(cross(along, toEye) + 1e-5), up = v.uv.w < 0.5 && _CMFallMany.x > 0 ? along : cross(toEye, right);
                p += right * v.uv.x * half2size.x + up * v.uv.y * half2size.y;
                o.positionCS = TransformWorldToHClip(p); o.color = colour; o.uvFog = float3(v.uv.xy, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half r = dot(i.uvFog.xy, i.uvFog.xy), a = saturate(1 - r); a *= a;
                return i.color * a * ComputeFogIntensity(i.uvFog.z);
            }
            ENDHLSL
        }
    }
}
