// Shared by all CM shaders. The property and global names are fixed in CM.Contracts.ShaderNames.
// Vertex colours are linear numbers. Alpha of the vertex colour: 1 = normal, 0 = shines by itself (Land: 0..1 = grass that bends).
// TEXCOORD3 (CM.Art models only; a mesh without it gets 0,0,0,1 from the graphics card, so exactly 1 in w means: no wind): x shine, y colour group of a unit, z brush strokes per metre, w metres of movement in wind.
#ifndef CM_COMMON
#define CM_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _CMGust, _CMWind, _CMFading, _CMColourWave, _CMAsh;
float3 _LightDirection, _LightPosition;      // set by URP while shadows are drawn

struct Attributes
{
    float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0;
#ifdef CM_UNIT
    float4 jointA : TEXCOORD1; float4 jointB : TEXCOORD2;
#endif
    float4 extra : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION; float4 color : COLOR; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1;
    float4 uvFogShine : TEXCOORD2; float4 brush : TEXCOORD3;     // brush: place in the model x strokes per metre; w = flash of a hit unit
    UNITY_VERTEX_OUTPUT_STEREO
};

// ---- small helpers ----

float CMHash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }

float CMNoise(float3 x)
{
    float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(CMHash(i), CMHash(i + float3(1, 0, 0)), f.x), lerp(CMHash(i + float3(0, 1, 0)), CMHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(CMHash(i + float3(0, 0, 1)), CMHash(i + float3(1, 0, 1)), f.x), lerp(CMHash(i + float3(0, 1, 1)), CMHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

// Two sizes of noise, turned against each other and bent, so that no squares can be seen.
float CMPatches(float2 p)
{
    float2 bend = float2(CMNoise(float3(p * 0.7, 2.3)), CMNoise(float3(p * 0.7 + 31, 5.1))) * 1.6;
    float2 q = mul(float2x2(0.80, -0.60, 0.60, 0.80), p) + bend, r = mul(float2x2(0.36, -0.93, 0.93, 0.36), p * 2.17) - bend;
    return CMNoise(float3(q, 0.5)) * 0.62 + CMNoise(float3(r, 7.5)) * 0.38;
}

// Colour goes away. The Fading leaves a cold grey, like glass.
half3 CMGrey(half3 c, float amount) { half g = dot(c, half3(0.3, 0.59, 0.11)); return lerp(c, g * half3(0.93, 1.0, 1.08) + 0.02, saturate(amount)); }

// 1 where the wave of colour has passed.
half CMHealedAt(float3 p) { return _CMColourWave.w > 0 ? smoothstep(_CMColourWave.w, _CMColourWave.w * 0.93, distance(p.xz, _CMColourWave.xz)) : 0; }

half CMFadingAt(float3 p)
{
    float north = saturate((p.z - _CMFading.x) / max(_CMFading.y, 0.01)) * _CMFading.z;
    return north * (1 - CMHealedAt(p));
}

// Burnt ground around the enemy camp. It lies over the green colour of the land, so that the wave can bring the green back.
half3 CMAshOver(half3 c, float3 p)
{
    if (_CMAsh.z <= 0 || _CMAsh.w <= 0) return c;
    float away = distance(p.xz, _CMAsh.xy);
    if (away > _CMAsh.z + 9) return c;
    float small = smoothstep(0.25, 0.75, CMPatches(p.xz * 0.18 + 7)), big = CMPatches(p.xz * 0.03 + 3);
    float ash = (1 - smoothstep(_CMAsh.z - 9, _CMAsh.z + 9, away)) * (0.55 + 0.4 * small) * _CMAsh.w * (1 - CMHealedAt(p));
    return lerp(c, lerp(half3(0.0704, 0.0578, 0.0844), half3(0.1500, 0.1274, 0.1620), small * 0.6 + big * 0.4), ash);
}

// Bright line where the wave of colour is just now.
half3 CMWaveEdge(float3 p)
{
    if (_CMColourWave.w <= 0 || _CMFading.z <= 0) return 0;
    float d = (distance(p.xz, _CMColourWave.xz) - _CMColourWave.w) / 4;
    return half3(1.0, 0.72, 0.30) * exp(-d * d) * 0.6;
}

// Grass, leaves, cloth: how a point moves in the wind and in a gust. metres = how far it may go.
float3 CMBend(float3 p, float metres)
{
    if (metres <= 0 || metres == 1) return 0;
    float2 dir = _CMWind.xz; float strength = _CMWind.w;
    float t = _Time.y;
    float wave = sin(t * 1.7 + p.x * 0.35 + p.z * 0.27) + 0.5 * sin(t * 3.9 + p.x * 1.3 - p.z * 1.1);
    float2 side = strength > 0 ? dir * (0.45 + 0.35 * wave) * strength : 0;
    side += float2(sin(t * 1.1 + p.z), cos(t * 0.9 + p.x)) * 0.06;
    if (_CMGust.w > 0)
    {
        float2 away = p.xz - _CMGust.xz; float far = length(away);
        side += (away / max(far, 0.01)) * 1.6 * smoothstep(_CMGust.w, _CMGust.w * 0.4, far) * (0.8 + 0.2 * sin(t * 23 + p.x * 3));
    }
    return float3(side.x, -0.25 * dot(side, side), side.y) * metres;
}

Varyings CMFinish(float3 p, float3 n, Attributes v)
{
    Varyings o = (Varyings)0;
    o.positionWS = p;
    o.positionCS = TransformWorldToHClip(p);
    o.normalWS = n;
    o.color = v.color;
    o.uvFogShine = float4(v.uv, ComputeFogFactor(o.positionCS.z), v.extra.x);
    o.brush = float4(v.positionOS.xyz * v.extra.z, 0);
    return o;
}

Varyings CMVertex(Attributes v)
{
    UNITY_SETUP_INSTANCE_ID(v);
    float3 p = TransformObjectToWorld(v.positionOS.xyz);
    p += CMBend(p, v.extra.w);
    Varyings o = CMFinish(p, TransformObjectToWorldNormal(v.normalOS), v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    return o;
}

float4 CMShadowPosition(float3 p, float3 n)
{
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 l = normalize(_LightPosition - p);
#else
    float3 l = _LightDirection;
#endif
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
}

// ---- light ----

// Painted light: a soft step into the half shade and a second one into full light.
half CMStep(half d) { return 0.42 * smoothstep(-0.15, 0.22, d) + 0.58 * smoothstep(0.22, 0.72, d); }

half3 CMLightAll(half3 c, float3 normal, float3 p, float4 positionCS, half shine)
{
    float len = length(normal);
    float3 n = normal / max(len, 1e-4);
    // On a cut edge the two normals pull against each other, so the mixed normal is short: that is where a painter puts the light edge.
    half edge = smoothstep(0.93, 0.76, len);
    float3 view = GetWorldSpaceNormalizeViewDir(p);

    InputData inputData = (InputData)0;
    inputData.positionWS = p; inputData.normalWS = n; inputData.viewDirectionWS = view;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);

    half3 ambient = SampleSH(n) * (0.92 + 0.08 * n.y);
    half fres = pow(1 - saturate(dot(n, view)), 3);

    Light sun = GetMainLight(TransformWorldToShadowCoord(p), p, half4(1, 1, 1, 1));
    half open = sun.shadowAttenuation * sun.distanceAttenuation;
    half d = dot(n, sun.direction);
    half3 light = sun.color * (CMStep(d) * open);
    half3 rim = sun.color * (fres * (0.25 + 0.75 * open) * saturate(d * 0.6 + 0.55) * 0.55) + ambient * fres * 0.45;
    half3 gloss = 0;
    half power = exp2(3 + shine * 6);
    if (shine > 0) gloss += sun.color * (pow(saturate(dot(n, normalize(sun.direction + view))), power) * open * shine * 1.3);

#if defined(_ADDITIONAL_LIGHTS)
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        Light l = GetAdditionalLight(lightIndex, p, half4(1, 1, 1, 1));
        // Close to a lamp the light grows slower than in nature, so that nothing burns out to white.
        float near = l.distanceAttenuation;
        half3 lc = l.color * (near / (1 + near * 0.28) * l.shadowAttenuation);
        half ld = dot(n, l.direction);
        light += lc * CMStep(ld);
        rim += lc * (fres * saturate(ld * 0.6 + 0.5) * 0.5);
        if (shine > 0) gloss += lc * (pow(saturate(dot(n, normalize(l.direction + view))), power) * shine);
    LIGHT_LOOP_END
#endif

    half3 lit = c * (ambient + light) * (1 + edge * 0.38);
    lit += (c * 0.6 + 0.08) * rim;
    if (shine > 0) lit += gloss * (0.35 + 0.65 * c) + SampleSH(reflect(-view, n)) * (shine * (0.10 + 0.55 * fres));
    return lit;
}

// Everything that is not land, water or sky.
half4 CMPaintedColour(Varyings i, half3 tint, half glow, half grey)
{
    half3 c = i.color.rgb * tint;
    float3 b = i.brush.xyz;
    // Broad brush strokes, longer upwards than sideways. The two sizes keep it from looking like a pattern.
    half stroke = CMNoise(b * float3(1, 0.4, 1)) * 0.65 + CMNoise(b * float3(3.1, 1.1, 3.1) + 7) * 0.35;
    c *= dot(abs(b), 1) > 0 ? 0.86 + 0.28 * stroke : 1;
    half fade = max(grey, CMFadingAt(i.positionWS));
    c = CMGrey(c, fade);
    half shines = saturate(1 - i.color.a) * (1 - fade * 0.7);
    half3 lit = CMLightAll(c, i.normalWS, i.positionWS, i.positionCS, i.uvFogShine.w + fade * 0.25);
    lit = lerp(lit, c * 1.25, shines);
    lit += glow * half3(1.0, 0.45, 0.11) * (0.10 + 0.35 * pow(1 - saturate(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS))), 2)) + glow * c * 0.6;
    lit = lerp(lit, half3(1, 0.55, 0.4), i.brush.w * 0.75);
    lit += CMWaveEdge(i.positionWS);
    return half4(MixFog(lit, i.uvFogShine.z), 1);
}
#endif
