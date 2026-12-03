#ifndef MOCHI_SURFACE_STATE_INCLUDED
#define MOCHI_SURFACE_STATE_INCLUDED

// SurfaceStateField owns these globals. Rect = (min X, min Z, inverse width, inverse height).
TEXTURE2D(_MochiSurfaceState);
SAMPLER(sampler_MochiSurfaceState);
float4 _MochiSurfaceStateRect;

half4 MochiSampleSurfaceState(float3 absolutePositionWS)
{
#if defined(SHADERGRAPH_PREVIEW)
    return 0;
#else
    float2 uv = (absolutePositionWS.xz - _MochiSurfaceStateRect.xy) * _MochiSurfaceStateRect.zw;
    UNITY_BRANCH
    if (all(_MochiSurfaceStateRect.zw > 0.0) && all(uv >= 0.0) && all(uv < 1.0))
    {
        // The field has no mips. Explicit gradients are unnecessary inside a varying branch.
        return SAMPLE_TEXTURE2D_LOD(_MochiSurfaceState, sampler_MochiSurfaceState, uv, 0);
    }
    return 0;
#endif
}

half MochiSnowCover(half4 state, half biomeSnow)
{
    return saturate(biomeSnow + state.g) * (1.0h - state.r);
}

half3 MochiSurfaceAlbedo(half3 albedo, half3 frostColor, half snow, half4 state)
{
    half3 color = lerp(albedo, frostColor, snow);
    color = lerp(color, color * half3(0.24h, 0.16h, 0.12h), state.b);
    return color * (1.0h - 0.26h * max(state.r, state.a));
}

// The caller supplies an unperturbed normal in the same space as the shaded normal.
float3 MochiSurfaceNormal(float3 normal, float3 baseNormal, half4 state)
{
    half flatten = max(max(state.r, state.a), state.g) * 0.45h;
    return flatten > 0 ? SafeNormalize(lerp(normal, baseNormal, flatten)) : normal;
}

half MochiSurfaceSmoothness(half smoothness, half4 state)
{
    smoothness = lerp(smoothness, 0.36h, state.g);
    smoothness = lerp(smoothness, 0.16h, state.b);
    return lerp(smoothness, max(smoothness, 0.85h), max(state.r, state.a));
}

float3 MochiSurfaceNormalTS(float3 normalTS, half4 state)
{
    return MochiSurfaceNormal(normalTS, float3(0, 0, 1), state);
}

// Fragment-stage Shader Graph entry. Use an Absolute World position and a tangent-space normal.
void MochiSurfaceState_float(float3 PositionWS, float3 Albedo, float3 NormalTS, float Smoothness,
    out float3 ReactiveAlbedo, out float3 ReactiveNormalTS, out float ReactiveSmoothness)
{
    half4 state = MochiSampleSurfaceState(PositionWS);
    ReactiveAlbedo = MochiSurfaceAlbedo(Albedo, half3(0.93h, 0.96h, 1.0h), MochiSnowCover(state, 0), state);
    ReactiveNormalTS = MochiSurfaceNormalTS(NormalTS, state);
    ReactiveSmoothness = MochiSurfaceSmoothness(Smoothness, state);
}
#endif
