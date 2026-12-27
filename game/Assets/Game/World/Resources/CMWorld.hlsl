// Shared by the shaders of the landscape (Game/World/Resources). It stands on its own feet: CMCommon.hlsl belongs to CM.Art and may
// change at any time. The names of the globals are fixed in CM.Contracts.ShaderNames, the light has the same steps as in CMCommon.
// Colours are linear numbers.
#ifndef CM_WORLD
#define CM_WORLD
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// ---- globals ----
float4 _CMGust, _CMWind, _CMFading, _CMColourWave, _CMAsh;
float4 _CMCover;            // x = snow that lies on everything 0..1, y = wet 0..1, z = how dark the shadows of the clouds are, w = 1 while glass is made of the fading land
float4 _CMHaze;             // rgb = light of the sun in the haze, a = strength
float4 _CMCave[4];          // xz and radius of a cave, w = strength. Dark inside
float4 _CMSunLight;         // rgb = colour of the light on far mountains when no light is there (night), a = night 0..1
float3 _LightDirection, _LightPosition;      // set by URP while shadows are drawn

TEXTURE2D_ARRAY(_CMGroundTint); SAMPLER(sampler_CMGroundTint);
TEXTURE2D_ARRAY(_CMGroundShape); SAMPLER(sampler_CMGroundShape);
#define CM_GRASS 0
#define CM_ROCK 2
#define CM_SNOW 5
#define CM_GLASS 9
#define CM_CROWN 11
#define CM_RIPPLES 12
#define CM_ICE 13
#define CM_NOISE 14
#define CM_BARK 15

float4 CMTint(float2 uv, float layer) { return SAMPLE_TEXTURE2D_ARRAY(_CMGroundTint, sampler_CMGroundTint, uv, layer); }
float4 CMShape(float2 uv, float layer) { return SAMPLE_TEXTURE2D_ARRAY(_CMGroundShape, sampler_CMGroundShape, uv, layer); }
float4 CMTintG(float2 uv, float layer, float2 dx, float2 dy) { return SAMPLE_TEXTURE2D_ARRAY_GRAD(_CMGroundTint, sampler_CMGroundTint, uv, layer, dx, dy); }
float4 CMShapeG(float2 uv, float layer, float2 dx, float2 dy) { return SAMPLE_TEXTURE2D_ARRAY_GRAD(_CMGroundShape, sampler_CMGroundShape, uv, layer, dx, dy); }
float4 CMSoft(float2 uv) { return SAMPLE_TEXTURE2D_ARRAY_LOD(_CMGroundTint, sampler_CMGroundTint, uv, CM_NOISE, 0); }      // four soft noises 0..1

// The same noise on the land, size = metres of the tile. Far away the smoothed picture is taken, so that nothing flickers.
float4 CMSoftOn(float3 p, float size, float2 shift)
{
    float metres = distance(p, _WorldSpaceCameraPos) * 0.0035;
    return SAMPLE_TEXTURE2D_ARRAY_LOD(_CMGroundTint, sampler_CMGroundTint, p.xz / size + shift, CM_NOISE, log2(max(1, metres * 512 / size)));
}

float CMHash1(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

// ---- the Fading, the wave of colour, the burnt camp: the same as in CMCommon.hlsl ----
half3 CMGrey(half3 c, float amount) { half g = dot(c, half3(0.3, 0.59, 0.11)); return lerp(c, g * half3(0.93, 1.0, 1.08) + 0.02, saturate(amount)); }
half CMHealedAt(float3 p) { return _CMColourWave.w > 0 ? smoothstep(_CMColourWave.w, _CMColourWave.w * 0.93, distance(p.xz, _CMColourWave.xz)) : 0; }
half CMFadingAt(float3 p) { return saturate((p.z - _CMFading.x) / max(_CMFading.y, 0.01)) * _CMFading.z * (1 - CMHealedAt(p)); }

half CMAshAt(float3 p, float small, float big)
{
    if (_CMAsh.z <= 0 || _CMAsh.w <= 0) return 0;
    float away = distance(p.xz, _CMAsh.xy) + (big - 0.5) * 14;
    return (1 - smoothstep(_CMAsh.z - 7, _CMAsh.z + 7, away)) * (0.62 + 0.38 * small) * _CMAsh.w * (1 - CMHealedAt(p));
}

half3 CMWaveEdge(float3 p)
{
    if (_CMColourWave.w <= 0 || _CMFading.z <= 0) return 0;
    float d = (distance(p.xz, _CMColourWave.xz) - _CMColourWave.w) / 4;
    return half3(1.0, 0.72, 0.30) * exp(-d * d) * 0.6;
}

// Grass and leaves in the wind and in a gust. metres = how far the point may go.
float3 CMBend(float3 p, float metres)
{
    if (metres <= 0) return 0;
    float2 dir = _CMWind.xz; float strength = _CMWind.w, t = _Time.y;
    float wave = sin(t * 1.7 + p.x * 0.35 + p.z * 0.27) + 0.5 * sin(t * 3.9 + p.x * 1.3 - p.z * 1.1);
    float roll = sin(dot(p.xz, dir) * 0.09 - t * 1.25 + 0.6 * sin(p.x * 0.05 + p.z * 0.03));        // bands of wind that run over the land
    float2 side = dir * (0.45 + 0.25 * wave + 0.35 * roll) * strength + float2(sin(t * 1.1 + p.z), cos(t * 0.9 + p.x)) * 0.06;
    if (_CMGust.w > 0)
    {
        float2 away = p.xz - _CMGust.xz; float far = length(away);
        side += (away / max(far, 0.01)) * 1.6 * smoothstep(_CMGust.w, _CMGust.w * 0.4, far) * (0.8 + 0.2 * sin(t * 23 + p.x * 3));
    }
    return float3(side.x, -0.25 * dot(side, side), side.y) * metres;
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
half CMStep(half d) { return 0.42 * smoothstep(-0.15, 0.22, d) + 0.58 * smoothstep(0.22, 0.72, d); }

// 1 = under a roof of rock.
half CMCaveAt(float3 p)
{
    half inside = 0;
    for (int i = 0; i < 4; i++) inside = max(inside, _CMCave[i].w * smoothstep(_CMCave[i].z + 3, _CMCave[i].z - 9, distance(p.xz, _CMCave[i].xy)));
    return inside;
}

// Soft shadows of clouds that sail over the land. 1 = free sun.
half CMClouds(float3 p)
{
    if (_CMCover.z <= 0) return 1;
    float4 n = CMSoftOn(p, 620, -_CMWind.xz * _Time.y * 3.2 / 620);
    return 1 - _CMCover.z * smoothstep(0.50, 0.64, n.x * 0.72 + n.y * 0.28);
}

struct CMSurface { half3 colour; float3 normal; half shade, gloss, thin; };      // thin = light comes through: leaves, grass

half3 CMLight(CMSurface s, float3 p, float4 positionCS)
{
    float3 n = s.normal, view = GetWorldSpaceNormalizeViewDir(p);
    InputData inputData = (InputData)0;
    inputData.positionWS = p; inputData.normalWS = n; inputData.viewDirectionWS = view;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);

    half cave = CMCaveAt(p), clouds = CMClouds(p);
    half3 ambient = SampleSH(n) * s.shade * (1 - cave * 0.55) * (1 - 0.18 * (1 - clouds));
    half fres = pow(1 - saturate(dot(n, view)), 4);

    Light sun = GetMainLight(TransformWorldToShadowCoord(p), p, half4(1, 1, 1, 1));
    half open = sun.shadowAttenuation * sun.distanceAttenuation * clouds * (1 - cave);
    half d = dot(n, sun.direction);
    half3 light = sun.color * (CMStep(d) * open * lerp(1, s.shade, 0.5));
    light += sun.color * (s.thin * open * (0.10 + 0.55 * pow(saturate(dot(-view, sun.direction)), 3)));
    half3 gloss = 0;
    half power = exp2(3 + s.gloss * 6);
    if (s.gloss > 0.06) gloss = sun.color * (pow(saturate(dot(n, normalize(sun.direction + view))), power) * open * s.gloss * 1.1);

#if defined(_ADDITIONAL_LIGHTS)
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        Light l = GetAdditionalLight(lightIndex, p, half4(1, 1, 1, 1));
        half3 lc = l.color * (l.distanceAttenuation / (1 + l.distanceAttenuation * 0.28));
        light += lc * CMStep(dot(n, l.direction));
        if (s.gloss > 0.06) gloss += lc * (pow(saturate(dot(n, normalize(l.direction + view))), power) * s.gloss);
    LIGHT_LOOP_END
#endif

    half3 lit = s.colour * (ambient + light);
    lit += (s.colour * 0.5 + 0.04) * (ambient * 0.5 + sun.color * open * saturate(d * 0.6 + 0.5) * 0.35) * fres;
    if (s.gloss > 0.06) lit += gloss * (0.35 + 0.65 * s.colour) + SampleSH(reflect(-view, n)) * (s.gloss * (0.05 + 0.6 * fres)) * (1 - cave * 0.7);
    return lit;
}

// Haze: brighter and warmer on the side of the sun.
half3 CMFog(half3 c, float3 p, half fogFactor)
{
    half3 way = -GetWorldSpaceNormalizeViewDir(p);
    half towards = pow(saturate(dot(way, _MainLightPosition.xyz) * 0.5 + 0.5), 5);
    half3 fog = unity_FogColor.rgb + _CMHaze.rgb * (_CMHaze.a * towards);
    return lerp(fog, c, ComputeFogIntensity(fogFactor));
}

// Colour and slope of a painted layer from three sides, for walls and stones. scale = 1 / metres of the tile.
void CMTriplanar(float3 p, float3 dpx, float3 dpy, float3 n, float layer, float scale, float bump, out half4 tint, out float3 normal, out half2 shadeGloss)
{
    float3 w = pow(abs(n), 5); w /= w.x + w.y + w.z;
    float2 ux = p.zy * scale, uy = p.xz * scale, uz = p.xy * scale;
    half4 t = 0, s = 0; float3 add = 0;
    dpx *= scale; dpy *= scale;
    float2 dxx = dpx.zy, dxy = dpy.zy, dyx = dpx.xz, dyy = dpy.xz, dzx = dpx.xy, dzy = dpy.xy;
    if (w.x > 0.02) { t += CMTintG(ux, layer, dxx, dxy) * w.x; half4 q = CMShapeG(ux, layer, dxx, dxy); s += q * w.x; float2 k = (q.xy * 2 - 1) * w.x; add += float3(0, k.y, k.x); }
    if (w.y > 0.02) { t += CMTintG(uy, layer, dyx, dyy) * w.y; half4 q = CMShapeG(uy, layer, dyx, dyy); s += q * w.y; float2 k = (q.xy * 2 - 1) * w.y; add += float3(k.x, 0, k.y); }
    if (w.z > 0.02) { t += CMTintG(uz, layer, dzx, dzy) * w.z; half4 q = CMShapeG(uz, layer, dzx, dzy); s += q * w.z; float2 k = (q.xy * 2 - 1) * w.z; add += float3(k.x, k.y, 0); }
    tint = half4(t.rgb * 2, t.a); normal = normalize(n + add * bump); shadeGloss = s.zw;
}

// Snow that lies on top of things: more where it is flat, and in the hollows of the paint first.
half CMSnowOn(float3 p, float3 n, half height, half amount)
{
    if (amount <= 0) return 0;
    float patches = CMSoftOn(p, 37, 0).y;
    return smoothstep(0.0, 0.16, amount * 1.25 - 1.0 * (1 - saturate(n.y * 1.35 - 0.25)) - 0.40 * patches * (1 - amount) - 0.12 * height - 0.12);
}
#endif
