// Shared distance fade-in/out (visual + shadow) and camera-overlap silhouette filter for HDRP Lit-derived shaders.
// Reuses _InvPrimScale from UnityPerMaterial (default (1, 1, 0, 0), unused without _PIXEL_DISPLACEMENT)
// so every material stays 100% SRP Batcher compatible with zero extra keywords:
//   _InvPrimScale.x : Visual opacity fade 0..1 (1 = fully opaque)
//   _InvPrimScale.y : Shadow opacity fade 0..1 (1 = full shadow)
//   _InvPrimScale.z : Camera-overlap filter enable (0 = off, >0.5 = on for player/citizens)
//   _InvPrimScale.w : Reserved (extra filter/materialize boost)
#ifndef VECTORLAB_DISSOLVE_INCLUDED
#define VECTORLAB_DISSOLVE_INCLUDED

// Smooth 4x4 Bayer + Interleaved Gradient Noise blend: crisp without TAA and silky smooth with TAA/DLSS.
float VectorLabDitherThreshold(float2 posSS)
{
    static const float bayer[16] = {
         0.0/16.0,  8.0/16.0,  2.0/16.0, 10.0/16.0,
        12.0/16.0,  4.0/16.0, 14.0/16.0,  6.0/16.0,
         3.0/16.0, 11.0/16.0,  1.0/16.0,  9.0/16.0,
        15.0/16.0,  7.0/16.0, 13.0/16.0,  5.0/16.0
    };
    uint2 px = uint2(posSS) & 3u;
    float b = bayer[px.y * 4u + px.x];
    float ign = frac(52.9829189 * frac(dot(floor(posSS), float2(0.06711056, 0.00583715))));
    return saturate(lerp(b, ign, 0.45));
}

// Applies smooth dithered dissolve for both visual passes and ShadowCaster pass.
void VectorLabApplyFade(PositionInputs posInput, inout SurfaceData surfaceData, inout BuiltinData builtinData)
{
#if defined(SHADER_STAGE_RAY_TRACING) || (SHADERPASS == SHADERPASS_LIGHT_TRANSPORT)
    return;
#endif
#if SHADERPASS == SHADERPASS_SHADOWS
    float shadowFade = saturate(min(_InvPrimScale.x, _InvPrimScale.y));
    if (shadowFade < 0.999)
    {
        if (shadowFade <= 0.001) clip(-1.0);
        float thresh = VectorLabDitherThreshold(posInput.positionSS);
        clip(shadowFade - thresh - 0.0005);
    }
#else
    float visualFade = saturate(_InvPrimScale.x);
    if (visualFade < 0.999)
    {
        if (visualFade <= 0.001) clip(-1.0);
        float thresh = VectorLabDitherThreshold(posInput.positionSS);
        clip(visualFade - thresh - 0.0005);
        // Subtle soft atmospheric lift right as an object materializes from afar.
        float edge = (1.0 - visualFade) * visualFade * 4.0;
        builtinData.emissiveColor += surfaceData.baseColor * (edge * 0.08) * GetInverseCurrentExposureMultiplier();
    }
#endif
}

// Applies a sleek optical translucent Fresnel silhouette filter when a player or citizen overlaps the camera,
// preventing near-plane hollow clipping while keeping their presence readable.
void VectorLabApplyCamFilter(float3 V, PositionInputs posInput, inout SurfaceData surfaceData, inout BuiltinData builtinData)
{
#if defined(SHADER_STAGE_RAY_TRACING) || (SHADERPASS == SHADERPASS_SHADOWS) || (SHADERPASS == SHADERPASS_LIGHT_TRANSPORT)
    return;
#endif
    if (_InvPrimScale.z < 0.5) return;

    // In HDRP, posInput.positionWS is already camera-relative, so length() is exact metres from the camera.
    float camDist = length(posInput.positionWS);
    if (camDist >= 1.20) return;

    // Hard clip just before the near plane so hollow backfaces never clip into the lens.
    if (camDist < 0.24) clip(-1.0);

    // Smooth proximity ramp: 0 at 1.20m -> 1 at 0.28m.
    float prox = smoothstep(1.20, 0.28, camDist);

    // Screen-door dither: transitions to ~24% optical translucency, then cleanly dissolves to 0 near 0.24m.
    float nearClear = smoothstep(0.24, 0.42, camDist);
    float opacity = lerp(1.0, 0.24, prox) * nearClear;
    float thresh = VectorLabDitherThreshold(posInput.positionSS);
    clip(opacity - thresh - 0.0005);

#if (SHADERPASS == SHADERPASS_GBUFFER) || (SHADERPASS == SHADERPASS_FORWARD)
    // Distinctive frosted-optical Fresnel rim filter so the overlapping silhouette reads cleanly.
    float ndotv = saturate(dot(normalize(surfaceData.normalWS), V));
    float rim = pow(1.0 - ndotv, 2.2);
    float scan = 0.88 + 0.12 * sin(posInput.positionSS.y * 1.5707963);
    float3 filterTint = float3(0.68, 0.86, 1.0);
    float luma = dot(surfaceData.baseColor, float3(0.299, 0.587, 0.114));
    float3 frosted = lerp(surfaceData.baseColor, luma * filterTint, prox * 0.65);
    surfaceData.baseColor = frosted;
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, 0.65, prox * 0.5);
    float3 rimGlow = float3(0.42, 0.76, 1.0) * (0.14 + 0.88 * rim) * prox * scan;
    builtinData.emissiveColor += rimGlow * GetInverseCurrentExposureMultiplier();
#endif
}

#endif
