// What makes a painted car of the Lit surface: metal flakes, the slight waves of lacquer, dust above the sills and
// drops of rain. Numbers of Lit that paint has no other use for carry its own, so that all cars still draw in one batch:
//   _Anisotropy            how much metal is in the paint, 0..1
//   _IridescenceMask       1: the picture is grey with old painted shadows and takes the colour; 0: it has its own colours
//   _IridescenceThickness  dust on the lower body, 0..1
//   _Thickness             0: paint. Other parts of a car: .25 tyre (_BaseColorMap is the height of its side), .5 brake disc, .75 lens of a lamp
float _VectorRain;
#include "Assets/VectorLab/Game/Hdrp/VectorLabDissolve.hlsl"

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
// Which side of a groove so wide around zero one is on, -1..1, and how deep in it.
float2 PaintGroove(float off, float wide, float pixel)
{
    float edge = max(.0012, pixel), deep = 1 - smoothstep(wide * .5 - edge, wide * .5 + edge, abs(off));
    return float2(sign(off) * deep * (1 - deep) * 4, deep) * saturate(1.6 - pixel / wide);
}
// The axle of a wheel lies along x; its outer side looks towards -x.
void PaintTyre(float3 at, float pixel, inout SurfaceData s, inout float3 bend)
{
    float r = length(at.yz), turn = atan2(-at.z, at.y), film = saturate((_Smoothness - .20) / .42); float3 out_ = float3(0, at.yz / max(r, 1e-3)), along = float3(0, -out_.z, out_.y);
    float side = smoothstep(.112, .118, abs(at.x)), dust = PaintDice(floor(at / .004)).x * saturate(1.5 - pixel / .003);
    // Raised writing and ribs.
    float2 uv = float2(turn / PI, (r - .255) / .072), step_ = float2(1.0 / 2048, 1.0 / 256); float lod = max(0, log2(max(pixel, 1e-6) / .00025));
    float h = SAMPLE_TEXTURE2D_LOD(_BaseColorMap, sampler_BaseColorMap, uv, lod).r, u = SAMPLE_TEXTURE2D_LOD(_BaseColorMap, sampler_BaseColorMap, uv + float2(step_.x, 0), lod).r, v = SAMPLE_TEXTURE2D_LOD(_BaseColorMap, sampler_BaseColorMap, uv + float2(0, step_.y), lod).r;
    bend = (along * (u - h) - out_ * (v - h)) * 2.8 * side;
    float3 wall = float3(.046, .0445, .043) * (.35 + 1.55 * h) + .010 * dust;
    // Four grooves round it, and cuts across the shoulders and the ribs.
    float x = at.x, arc = turn * .335; float2 a = PaintGroove(abs(x) - .021, .0085, pixel), b = PaintGroove(abs(x) - .061, .0095, pixel);
    float2 c = PaintGroove((frac((arc + abs(x) * .55) / .0292) - .5) * .0292, .0042, pixel) * smoothstep(.068, .072, abs(x)), d = PaintGroove((frac((arc - x * .8) / .0292) - .5) * .0292, .0014, pixel) * step(.027, abs(x)) * step(abs(x), .055);
    float deep = max(max(a.y, b.y), max(c.y, d.y * .8));
    bend += (float3(1, 0, 0) * sign(x) * (a.x + b.x) + along * (c.x + d.x)) * -.55 * (1 - side);
    float3 worn = lerp(float3(.082, .077, .070), float3(.052, .050, .048), dust) * lerp(1, .10, deep);
    s.baseColor = lerp(worn, wall, side) * lerp(1, .55, film); s.metallic = 0; s.coatMask = 0;
    s.perceptualSmoothness = lerp(lerp(.16, .34 + .15 * (h - .4), side) * (1 - .6 * deep * (1 - side)), .68, film); s.ambientOcclusion *= 1 - .75 * deep * (1 - side);
}
void PaintDisc(float3 at, float pixel, inout SurfaceData s, inout float3 bend)
{
    float r = length(at.yz), turn = atan2(at.z, at.y); float3 out_ = float3(0, at.yz / max(r, 1e-3)); float fine = saturate(1.6 - pixel / .0008);
    // The pads leave rings on it; the hat in the middle rusts.
    float ring = PaintDice(float3(floor(r / .00045), 1, 5)).x, wide = PaintDice(float3(floor(r / .0036), 3, 9)).y, hat = 1 - smoothstep(.098, .104, r);
    bend = out_ * (ring - .5) * .16 * fine;
    s.baseColor = lerp(float3(.50, .495, .485) * (.82 + .22 * wide + .10 * ring * fine), float3(.105, .070, .050), hat); s.metallic = lerp(.95, .25, hat); s.perceptualSmoothness = lerp(.60 + .12 * wide, .28, hat); s.coatMask = 0;
    // Drilled for the heat, in slanting rows.
    float row = floor((r - .112) / .017), arc = PI / 12; float2 hole = float2((frac((turn + row * .085) / arc) - .5) * arc * r, frac((r - .112) / .017) * .017 - .0085);
    float in_ = (row >= 0 && row <= 3) ? 1 - smoothstep(.0030 - max(.0004, pixel), .0030 + max(.0004, pixel), length(hole)) : 0;
    s.baseColor *= 1 - .96 * in_; s.metallic *= 1 - in_; s.ambientOcclusion *= 1 - .8 * in_;
}
// Coloured plastic with prisms moulded into its back, a few millimetres down. Gives back how much of the light of the lamp comes through here.
float PaintLens(float3 at, float3 way, float pixel, inout SurfaceData s, inout float3 bend)
{
    float2 q = (at.xy - way.xy / max(abs(way.z), .35) * .006) / .0065, in01 = frac(q) - .5; float near = saturate(1.6 - pixel / .0028);
    float edge = max(abs(in01.x), abs(in01.y)), facet = abs(in01.x) > abs(in01.y) ? (in01.x > 0 ? .1 : .6) : (in01.y > 0 ? .35 : .85);
    float glint = frac(facet + dot(way, float3(1.9, 2.7, .8)) + PaintDice(float3(floor(q), 2)).x * .25), tip = 1 - 2 * edge;
    s.baseColor *= lerp(.85, lerp(.28, 1.45, glint * glint) * lerp(.65, 1.15, tip), near); s.coatMask = 1; s.perceptualSmoothness = .7; s.metallic = 0;
    // Small bright sources behind it.
    float2 lamp = (at.xy - way.xy / max(abs(way.z), .35) * .016) / .019; lamp = frac(lamp) - .5; float hot = exp(-dot(lamp, lamp) * 15);
    return lerp(1, (.42 + 1.75 * hot) * lerp(.75, 1.25, tip), saturate(1.6 - pixel / .008));
}
#ifndef SHADER_STAGE_RAY_TRACING
// Scratches side by side, each with its own length and depth. Gives back how much of the spot they take, 0..1.
float PaintLines(float along, float across, float wide, float long_, float much, float seed, float pixel)
{
    float row = floor(across / wide), start = PaintDice(float3(row, seed, 3)).x; float2 dice = PaintDice(float3(row, floor(along / long_ + start * 17), seed)).xy;
    float in01 = abs(frac(across / wide) - .5) * 2, end = abs(frac(along / long_ + start * 17) - .5) * 2;
    // Some thick, most thin, all running out to a point.
    float broad = lerp(.16, 1, dice.y * dice.y) * saturate((1 - end) * 2.6), soft = max(.12, pixel / wide);
    float line_ = step(dice.x, much) * saturate((broad - in01) / soft + .5) * step(.02, broad) * lerp(.55, 1, frac(dice.x * 37));
    return lerp(much * .26, line_, saturate(1.7 - pixel / wide));
}
// Cracked: the paint of a fold. Rubbed: how much was scraped off, along the direction way. Lacquer goes first, then colour, primer, and the metal shows.
void PaintWear(float3 at, float3 n, float cracked, float rubbed, float way, float pixel, inout SurfaceData s, inout float coat, inout float3 bend)
{
    float3 level = cross(float3(0, 1, 0), n); level = normalize(dot(level, level) < .01 ? float3(1, 0, 0) : level); float3 rise = cross(n, level);
    float turn = (way - .5) * PI; float3 dir = level * cos(turn) + rise * sin(turn), side = cross(n, dir); 
    // Laid out on the nearest flat side of the car and in one of eight directions: measured along the bent sheet itself, the lines would run round every curve like the rings in wood.
    float3 way3 = abs(n); float2 flat_ = way3.x > max(way3.y, way3.z) ? at.zy : way3.y > way3.z ? at.xz : at.xy, to = way3.x > max(way3.y, way3.z) ? dir.zy : way3.y > way3.z ? dir.xz : dir.xy;
    float slant = round(atan2(to.y, to.x) / PI * 8) / 8 * PI; float2 line2 = float2(cos(slant), sin(slant)); float u = dot(flat_, line2), v = dot(flat_, float2(-line2.y, line2.x)) + .0016 * sin(u * 5.3);
    float much = saturate(rubbed * 1.15);
    float fine = PaintLines(u, v, .0011, .16, much * .75, 1, pixel), mid = PaintLines(u, v, .0034, .27, much * .70, 2, pixel), broad = PaintLines(u, v, .0105, .55, much * much * .62, 5, pixel);
    // Chips of paint jump off along a sharp fold.
    float chip = PaintDice(floor(at / .0065) + 11).x * .6 + PaintDice(floor(at / .0021) + 3).y * .4; float flaked = smoothstep(.03, -.03, chip - saturate((cracked - .45) * .95)) * .9;
    float haze = max(much * .55, cracked * .25), primer = saturate(max(mid, flaked)), bare = saturate(max(broad, flaked * step(.72, cracked) * .8));
    s.baseColor = lerp(s.baseColor, .74, saturate(fine * .75)); s.metallic *= 1 - .85 * saturate(fine);
    s.baseColor = lerp(s.baseColor, float3(.115, .112, .108), primer); s.baseColor = lerp(s.baseColor, float3(.70, .69, .675), bare);
    s.metallic = lerp(lerp(s.metallic, 0, primer), .55, bare); s.perceptualSmoothness = lerp(lerp(s.perceptualSmoothness, s.perceptualSmoothness * .62, haze), .42, saturate(primer + bare + fine * .6));
    coat *= saturate(1 - haze - primer - bare - fine * .8); bend = side * (mid + broad * 1.4 - fine * .5) * .35 * (frac(v / .0034) - .5);
}
#endif
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
#ifdef SHADER_STAGE_RAY_TRACING
    LitSurface(input, V, posInput, surfaceData, builtinData, intersectionVertex, rayCone, alphaTestResult);
#else
    LitSurface(input, V, posInput, surfaceData, builtinData);
#endif
#if (SHADERPASS != SHADERPASS_SHADOWS) && (SHADERPASS != SHADERPASS_LIGHT_TRANSPORT)
    float3 at = TransformWorldToObject(posInput.positionWS), up = TransformObjectToWorldDir(float3(0, 1, 0));
    if (_Thickness > .1)
    {
#ifdef SHADER_STAGE_RAY_TRACING
        float part = .004;
#else
        float part = length(fwidth(at));
#endif
        float3 lean = 0;
        if (_Thickness < .4) PaintTyre(at, part, surfaceData, lean);
        else if (_Thickness < .6) PaintDisc(at, part, surfaceData, lean);
        else builtinData.emissiveColor *= PaintLens(at, -TransformWorldToObjectDir(V), part, surfaceData, lean);
        surfaceData.normalWS = normalize(surfaceData.normalWS + TransformObjectToWorldDir(lean + 1e-6, false)); surfaceData.baseColor = saturate(surfaceData.baseColor);
        VectorLabApplyFade(posInput, surfaceData, builtinData);
        return;
    }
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
    float2 wear = 1 - input.color.rg;
    if (wear.x + wear.y > .02)
    {
        float3 lean; PaintWear(at, normalize(TransformWorldToObjectDir(N)), wear.x, wear.y, input.color.b, pixel, surfaceData, coat, lean); N = normalize(N + TransformObjectToWorldDir(lean + 1e-6, false));
    }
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
    VectorLabApplyFade(posInput, surfaceData, builtinData);
}
