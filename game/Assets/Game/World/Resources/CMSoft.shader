// Clouds, smoke, mist and beams of light: soft round patches that turn towards the eye. Everything moves in the vertex shader,
// so one mesh and one draw call are enough for all of them. No balls: the edge is torn by noise.
// Vertex: position = middle (clouds: in the cloud, smoke: the foot), normal = way out of the cloud, uv.xy = corner -1..1,
// uv.z = kind (0 cloud, 1 smoke, 2 mist, 3 beam), uv.w = random; uv1.x = number of the cloud or seconds of life, y = size, z = height that smoke rises, w = strength.
Shader "CM/Soft"
{
    Properties { _Tint ("Tint", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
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
            #include "CMWorld.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
            CBUFFER_END
            float4 _CMCloudAt[40];          // place and size
            float4 _CMCloudLook[40];        // x = how much of it is there
            float4 _CMCloudLight, _CMCloudShade;
            float4 _CMMist;                 // rgb = colour, a = how thick the mist on the ground is

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; float3 right : TEXCOORD1; float3 up : TEXCOORD2; float3 toEye : TEXCOORD3; float4 outFog : TEXCOORD4; float3 positionWS : TEXCOORD5; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float kind = v.uv.z, rnd = v.uv.w, size = v.more.y; half alpha = v.color.a * v.more.w; float3 at = v.positionOS.xyz; half3 colour = v.color.rgb;
                float spin = rnd * 6.283, flat = 1;
                if (kind < 0.5)
                {
                    int k = (int)(v.more.x + 0.5); float4 cloud = _CMCloudAt[k];
                    at = cloud.xyz + at * cloud.w; size *= cloud.w * (0.94 + 0.08 * sin(_Time.y * 0.11 + rnd * 20)); alpha *= _CMCloudLook[k].x; flat = 0.72; spin = (rnd - 0.5) * 1.2;
                }
                else if (kind < 1.5)
                {
                    float age = frac(_Time.y / v.more.x + rnd), t = pow(age, 0.85);
                    float3 path = float3(0, v.more.z * t, 0) + _CMWind.xyz * (v.more.z * 0.75 * age * age * (0.6 + 1.2 * _CMWind.w));
                    float sway = _Time.y * 0.35 + rnd * 40;
                    path.xz += float2(sin(sway + age * 5), cos(sway * 0.8 + age * 4)) * v.more.z * 0.07 * age;
                    at += path; size *= 0.28 + 1.5 * age; spin += age * 1.4;
                    if (_CMGust.w > 0) { float3 off = at - _CMGust.xyz; float far = length(off.xz); at += off / max(far, 0.5) * 7 * smoothstep(_CMGust.w + 6, _CMGust.w * 0.5, far); }
                    alpha *= smoothstep(0, 0.10, age) * pow(1 - age, 1.3);
                }
                else if (kind < 2.5)
                {
                    at.xz += _CMWind.xz * sin(_Time.y * 0.021 + rnd * 30) * 16; at.y += sin(_Time.y * 0.05 + rnd * 9) * 0.6;
                    alpha *= _CMMist.a; colour = _CMMist.rgb; flat = 0.26; spin = 0;
                    alpha *= smoothstep(size * 0.25, size * 1.1, distance(at, _WorldSpaceCameraPos));       // never a white wall in front of the eyes
                }
                float3 toEye = normalize(_WorldSpaceCameraPos - at + 1e-4), right, up;
                if (kind > 1.5 && kind < 2.5) alpha *= lerp(1, 0.18, saturate(toEye.y * 1.6));
                if (kind > 2.5)
                {
                    float3 along = _MainLightPosition.xyz; right = normalize(cross(along, toEye)); up = along * v.more.z;
                    o.positionWS = at + right * (v.uv.x * size) + up * v.uv.y; colour = _MainLightColor.rgb;
                    alpha *= smoothstep(0.15, 0.5, along.y) * (0.6 + 0.4 * sin(_Time.y * 0.3 + rnd * 20)) * CMClouds(at) * smoothstep(3, 14, distance(at, _WorldSpaceCameraPos));
                }
                else
                {
                    right = normalize(cross(float3(0, 1, 0), toEye) + float3(1e-4, 0, 0)); up = cross(toEye, right);
                    float2 q = v.uv.xy; float s = sin(spin), c = cos(spin);
                    float2 turned = kind < 1.5 && kind > 0.5 ? float2(q.x * c - q.y * s, q.x * s + q.y * c) : q;
                    o.positionWS = at + (right * turned.x + up * turned.y * flat) * size;
                    if (kind < 1.5 && kind > 0.5) { float3 r2 = right * c + up * s, u2 = up * c - right * s; right = r2; up = u2; }
                }
                if (alpha < 0.004) o.positionWS = at;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = half4(colour, alpha); o.uv = float4(v.uv.xy, kind, rnd); o.right = right; o.up = up; o.toEye = toEye;
                o.outFog = float4(v.normalOS, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 q = i.uv.xy; float r = length(q), kind = i.uv.z, rnd = i.uv.w; half3 c; half a;
                if (kind > 2.5)
                {
                    a = (1 - smoothstep(0, 1, abs(q.x))) * smoothstep(-1, -0.75, q.y) * smoothstep(1, 0.2, q.y);
                    return half4(i.color.rgb, a * i.color.a);
                }
                half4 n = CMSoft(q * 0.17 + rnd * float2(3.1, 5.7) + _Time.y * (kind < 0.5 ? 0.0012 : 0.006)), m = CMSoft(q * 0.42 + rnd * 7.3 - _Time.y * 0.004);
                half torn = (n.y - 0.5) * 1.15 + (m.z - 0.5) * 0.6;
                a = smoothstep(1.0, 0.25, r + torn * 0.85 + 0.12) * smoothstep(1.0, 0.82, r);
                float3 round = normalize(i.right * (q.x + (n.z - 0.5)) + i.up * (q.y + (n.y - 0.5)) + i.toEye * sqrt(saturate(1 - r * r)) + 1e-4);
                float3 sun = _MainLightPosition.xyz;
                if (kind < 0.5)
                {
                    float3 nn = normalize(i.outFog.xyz * 1.2 + round);
                    half light = smoothstep(-0.55, 0.9, dot(nn, sun)) * 0.62 + saturate(nn.y * 0.5 + 0.5) * 0.38;
                    half through = pow(saturate(dot(-i.toEye, sun)), 6) * (1 - a * 0.6);
                    c = lerp(_CMCloudShade.rgb, _CMCloudLight.rgb, light) + _CMCloudLight.rgb * through * 0.35;
                    c = lerp(unity_FogColor.rgb, c, 0.35 + 0.65 * ComputeFogIntensity(i.outFog.w));
                    return half4(c * i.color.rgb, saturate(a * i.color.a));
                }
                half light = 0.55 + 0.45 * smoothstep(-0.6, 0.8, dot(round, sun));
                c = i.color.rgb * (SampleSH(float3(0, 1, 0)) * 0.9 + _MainLightColor.rgb * light * 0.55 * (1 - CMCaveAt(i.positionWS)));
                if (kind > 1.5) { c = i.color.rgb; a *= smoothstep(-0.95, 0.05, q.y); }
                c = CMFog(c, i.positionWS, i.outFog.w);
                return half4(c, saturate(a * i.color.a));
            }
            ENDHLSL
        }
    }
}
