// What makes a painted car of the Lit surface: metal flakes, the slight waves of lacquer, dust above the sills and
// drops of rain. Numbers of Lit that paint has no other use for carry its own, so that all cars still draw in one batch:
//   _Anisotropy            how much metal is in the paint, 0..1
//   _IridescenceMask       1: the picture is grey with old painted shadows and takes the colour; 0: it has its own colours
//   _IridescenceThickness  dust on the lower body, 0..1
float _VectorRain;

float3 PaintDice(float3 p)
{
    p = frac(p * float3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}
// Slopes of drops lying on a plane, and how much of it they cover.
float3 PaintDrops(float2 at)
{
    float2 cell = floor(at), in01 = at - cell; float3 dice = PaintDice(float3(cell, 7));
    float size = lerp(.10, .42, dice.z * dice.z); float2 off = in01 - lerp(size, 1 - size, dice.xy); float r = length(off) / size;
    return r < 1 ? float3(off / size * lerp(.35, .9, r * r), 1) : 0;
}
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
#ifdef SHADER_STAGE_RAY_TRACING
    LitSurface(input, V, posInput, surfaceData, builtinData, intersectionVertex, rayCone, alphaTestResult);
#else
    LitSurface(input, V, posInput, surfaceData, builtinData);
#endif
#if (SHADERPASS != SHADERPASS_SHADOWS) && (SHADERPASS != SHADERPASS_LIGHT_TRANSPORT)
    float3 at = TransformWorldToObject(posInput.positionWS), up = TransformObjectToWorldDir(float3(0, 1, 0));
    float3 N = surfaceData.normalWS; float facing = saturate(dot(N, V)), painted = 1;
    // Old pictures have shadows in them that made doors black: flatten them, but leave gaps, grilles and rubber dark.
    float3 tint = _BaseColor.rgb; float grey = dot(surfaceData.baseColor, 1) / max(dot(tint, 1), 1e-3);
    if (_IridescenceMask > .5)
    {
        painted = smoothstep(.022, .060, grey);
        // Only what is broad is flattened; lines, grilles and badges keep their contrast to what is around them.
        float2 uv = input.texCoord0.xy * _BaseColorMap_ST.xy + _BaseColorMap_ST.zw;
        float around = dot(SAMPLE_TEXTURE2D_LOD(_BaseColorMap, sampler_BaseColorMap, uv, 5).rgb, 1.0 / 3);
        float line01 = saturate(grey / max(around, .02));
        surfaceData.baseColor = lerp(surfaceData.baseColor, tint * lerp(.80, 1, saturate(sqrt(grey))) * lerp(.12, 1, smoothstep(.25, .95, line01)), painted);
        surfaceData.metallic *= painted; surfaceData.perceptualSmoothness = lerp(.38, surfaceData.perceptualSmoothness, painted);
    }
    // Flakes lie flat: bright from the front, deep towards the edge.
    float metal = _Anisotropy * painted;
    surfaceData.baseColor *= lerp(1, lerp(.62, 1.16, facing * facing), metal);
    float coat = painted;
#ifndef SHADER_STAGE_RAY_TRACING
    float pixel = length(fwidth(at)); // metres
    if (metal > .01)
    {
        // Grains of a millimetre up close, soft clouds of them from a few steps away.
        float near = saturate(1.6 - pixel / .0006), mid = saturate(1.6 - pixel / .0030);
        float3 a = PaintDice(floor(at / .0009)), b = PaintDice(floor(at / .0042) + 31);
        float spark = frac(a.x + dot(V, a.yzx * 2 - 1) * 2.7); spark = pow(spark, 14) * 2.6 - .14;
        surfaceData.baseColor *= 1 + metal * (near * spark + mid * .10 * (b.y - .5));
    }
    // Lacquer is never quite flat.
    float calm = saturate(1.5 - pixel / .0035) * painted;
    float3 wave = sin(at.yzx * 610 + at.zxy * 270) + sin(at.zxy * 430 - at.xyz * 350 + 1.7);
    float3 bend = TransformObjectToWorldDir(wave + 1e-4, false); N = normalize(N + (bend - N * dot(bend, N)) * .0016 * calm);
    // Dust thrown up by the wheels.
    float speck = PaintDice(floor(at / .011)).x * saturate(1.5 - pixel / .008), low = saturate(1 - (at.y - .10) / .62);
    float dust = _IridescenceThickness * low * low * (.8 + .4 * speck) * painted;
    surfaceData.baseColor = lerp(surfaceData.baseColor, float3(.235, .205, .170) * lerp(1, .5, _VectorRain), saturate(dust));
    surfaceData.metallic *= 1 - dust; surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, .25, dust); coat *= 1 - .8 * dust * (1 - .7 * _VectorRain);
    // Water stands in drops on polished lacquer.
    if (_VectorRain > .01)
    {
        float level = saturate(dot(N, up) * 1.6 - .3), clear = saturate(1.25 - pixel / .0062) * painted * level;
        float3 drop = PaintDrops(at.xz / .013) + PaintDrops(at.zx / .0071 + 5.3) * .8 * saturate(1.5 - pixel / .0026); clear *= smoothstep(.2, .9, _VectorRain);
        float3 lean = TransformObjectToWorldDir(float3(drop.x, 0, drop.y) + 1e-5, false); N = normalize(N + lean * .55 * clear);
        surfaceData.baseColor *= 1 - .18 * _VectorRain * painted * level;
    }
    surfaceData.normalWS = N;
#endif
    surfaceData.baseColor = saturate(surfaceData.baseColor);
#ifdef _MATERIAL_FEATURE_CLEAR_COAT
    surfaceData.coatMask *= coat;
#endif
#endif
}
