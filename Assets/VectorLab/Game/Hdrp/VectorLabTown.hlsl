// What makes a town of the Lit surface: rooms behind the windows, glass that mirrors the houses across the street, and what rain,
// dust and years leave on walls and grounds. All of it follows from the place in the world, so nothing repeats and nothing has to be stored.
// Numbers of Lit that a wall has no other use for carry its own, so that all of them still draw in one batch:
//   _IridescenceMask  0: a wall or something made of stone, .5: ground to walk and drive on, 1: a front with windows, four by four in its picture
//   _Anisotropy       how much the weather has done to it, 0..1
//   _Thickness        which front, in tenths: .1 offices, .2 brick, .3 tiles, .4 glass, .5 flats (the order of SpatialCityScenery.Style)
float _VectorRain;
// 1 on a clear day, less under clouds, 0 at night: how bright the houses across the street are.
float _VectorDay;
#include "Assets/VectorLab/Game/Hdrp/VectorLabDissolve.hlsl"

float TownDice(float2 p) { float3 q = frac(p.xyx * float3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float2 TownDice2(float2 p) { float3 q = frac(p.xyx * float3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
float TownNoise(float2 p)
{
    float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f);
    return lerp(lerp(TownDice(i), TownDice(i + float2(1, 0)), f.x), lerp(TownDice(i + float2(0, 1)), TownDice(i + 1), f.x), f.y);
}

// Average unresolved cells before applying nonlinear stain thresholds.
float TownFilteredNoise(float2 p, float footprint)
{
    return lerp(TownNoise(p), .5, smoothstep(.35, 1.0, footprint));
}

float TownCloud(float2 p, float footprint)
{
    return TownFilteredNoise(p, footprint) * .55
         + TownFilteredNoise(p * 2.17 + 7.3, footprint * 2.17) * .30
         + TownFilteredNoise(p * 4.61 + 3.1, footprint * 4.61) * .15;
}

// Dust, rain and years. at: metres in the world; n: the face itself, without its relief.
void TownWeather(float3 at, float3 n, float kind, float much, float pixel, inout SurfaceData s)
{
    float3 c = s.baseColor; float up = saturate(n.y);
    bool ground = kind >= .25 && kind < .75;
    if (ground || up > .7)
    {
        // Large, soft changes that no picture of a few metres can have; paler where dust lies.
        float wide = TownCloud(at.xz * .031 + 11.7, pixel * 0.031), mid = TownCloud(at.xz * .23, pixel * 0.23), dust = smoothstep(.52, .78, TownCloud(at.zx * .094 + 31.1, pixel * 0.094));
        c *= 1 + much * ((wide - .5) * .34 + (mid - .5) * .20);
        c = lerp(c, c * .80 + float3(.052, .047, .038), dust * .55 * much); s.perceptualSmoothness *= 1 - .22 * dust * much * (1 - _VectorRain);
        // Coarser aggregate and worn patches vary together in colour and roughness.
        // Preserve the wet mask and the normal map's existing joint relief.
        if (ground)
        {
            float grit = TownFilteredNoise(at.xz * 95, pixel * 95) - .5;
            float wear = (mid - .5) * .65 + (wide - .5) * .35;
            float dry = 1 - smoothstep(.52, .88, s.perceptualSmoothness);
            c *= 1 + much * (grit * .18 + wear * .12);
            c *= 1 + much * (wide - .5) * float3(.085, .012, -.082);
            s.perceptualSmoothness = saturate(s.perceptualSmoothness + dry * much * (.16 * wear - .09 * grit - .05 * dust));
        }
        // Ledges and sills catch soot.
        if (!ground) c *= 1 - .20 * much * TownCloud(at.xz * 1.9, pixel * 1.9);
    }
    else
    {
        float along = abs(n.x) > abs(n.z) ? at.z : at.x, plane = abs(n.x) > abs(n.z) ? at.x : at.z, high = at.y - .15;
        float wide = TownCloud(float2(along * .11 + plane * .7, high * .09), pixel * 0.11), mid = TownCloud(float2(along * .55, high * .42 + plane), pixel * 0.55);
        c *= 1 + much * ((wide - .5) * .24 + (mid - .5) * .13);
        // Water runs down in streaks, some short and some over floors, and takes soot along.
        float near = saturate(1.6 - pixel / .10), run = TownFilteredNoise(float2(along * 7.3 + plane * 3, high * .16), pixel * 7.3) * .6 + TownFilteredNoise(float2(along * 19, high * .33 + 5), pixel * 19) * .4;
        float streak = smoothstep(.58, .86, run) * smoothstep(.35, .75, TownNoise(float2(along * .43 + 9, high * .13 + plane))); c *= 1 - .26 * much * streak * lerp(.4, 1, near);
        // Splashes and exhaust on what stands on the pavement.
        float edge = .35 + 1.1 * TownFilteredNoise(float2(along * 1.7, plane), pixel * 1.7) + .5 * TownFilteredNoise(float2(along * 7.9, high * 3), pixel * 7.9), low = saturate(1 - high / edge); low *= step(-.4, high);
        c = lerp(c, dot(c, float3(.3, .59, .11)) * .50 + float3(.028, .024, .018), low * low * .62 * much); s.perceptualSmoothness *= 1 - .35 * low * much;
        // Porous masonry catches more dirt near the pavement and below rain streaks.
        float pores = TownFilteredNoise(float2(along, high) * 64, pixel * 64) - .5;
        c *= 1 + much * (pores * .12 + (wide - .5) * float3(.08, .02, -.07));
        s.perceptualSmoothness = saturate(s.perceptualSmoothness - much * (.08 * pores + .08 * streak + .04 * low));
        // The sun bleaches what is high up a little.
        c = lerp(c, dot(c, .3333) * float3(1.02, 1, .97), .10 * much * saturate(high / 30));
    }
    s.baseColor = saturate(c);
}

// The rectangle of a window in its field of 3.2 by 3.3 m, as tools/SurfaceMaps/surfaces.cjs paints it: left, right, lower and upper edge.
float4 TownOpening(float kind, out float bars)
{
    bars = kind < 1.5 ? 3 : kind < 2.5 ? 2 : kind < 3.5 ? 2 : kind < 4.5 ? 2 : 3;
    return kind < 1.5 ? float4(.16, 3.04, .95, 2.85) : kind < 2.5 ? float4(.75, 2.45, .9, 2.55) : kind < 3.5 ? float4(.5, 2.7, .85, 2.6) : kind < 4.5 ? float4(.05, 3.15, .06, 3.24) : float4(.22, 2.98, .42, 2.82);
}
// What one sees through a pane: a box of a room with its lamps, and things standing along its walls. x, y in metres in the room, way goes into it with z.
float3 TownRoom(float2 from, float3 way, float wide, float high, float deep, float2 dice, bool lit, out float far)
{
    float3 inv = 1 / (abs(way) + 1e-4) ; float tx = (way.x > 0 ? wide - from.x : from.x) * inv.x, ty = (way.y > 0 ? high - from.y : from.y) * inv.y, tz = deep * inv.z, t = min(tx, min(ty, tz));
    float3 hit = float3(from, 0) + way * t; far = hit.z;
    float3 paper = lerp(float3(.62, .60, .56), dice.x < .5 ? float3(.66, .58, .46) : float3(.50, .54, .56), dice.y), c;
    if (t == ty)
    {
        if (way.y > 0) { float2 grid = abs(frac(hit.xz / float2(1.6, 1.8)) - .5); c = .60; if (lit) c += 2.6 * step(grid.x, .30) * step(grid.y, .10); }
        else c = lerp(float3(.20, .17, .14), float3(.24, .24, .25), dice.x);
    }
    else
    {
        float along = t == tx ? hit.z : hit.x + 17; c = paper * (t == tx ? .84 : 1);
        // Shelves, desks and people-high things in front of the wall.
        float cell = floor(along / .9), tall = .55 + 1.5 * TownDice(float2(cell, dice.x * 91)); float there = step(hit.y, tall) * step(.32, TownDice(float2(cell, dice.y * 57)));
        c = lerp(c, float3(.10, .095, .09) + .22 * TownDice(float2(cell, 3)) * float3(1, .86, .74), there);
    }
    return c;
}
// Houses on the other side of the street as they stand in a pane. Gives back how much of the sky they hide.
float TownAcross(float3 at, float3 n, float3 side, float3 r, float seed, float pixel, out float3 colour)
{
    float out_ = max(dot(r, n), .02), wide = 24 + 14 * frac(seed * .37), t = min(wide / out_, 420), along = dot(at, side) + dot(r, side) * t, y = at.y + r.y * t, plot = along / 21 + seed * .173;
    float2 dice = TownDice2(float2(floor(plot), seed)); float gap = frac(plot), top = 9 + 44 * dice.x * dice.x + 7 * dice.y; float soft = max(.35, pixel * (1 + t / 20));
    float solid = saturate((top - y) / soft + .5) * saturate((420 - t) / 60 + .3) * saturate(min(gap, 1 - gap) * 21 / soft);
    float3 wall = lerp(float3(.40, .37, .32), dice.y < .4 ? float3(.24, .15, .115) : float3(.29, .31, .33), step(.45, dice.y)) * (.55 + .6 * dice.x);
    float fine = saturate(1.8 - soft / .9); float2 f = float2(frac(along / 3.2), frac(y / 3.3)); float hole = step(.2, f.x) * step(f.x, .82) * step(.28, f.y) * step(f.y, .84);
    wall *= lerp(.72, lerp(1, .32 + .5 * TownDice(floor(float2(along / 3.2, y / 3.3))), hole), fine);
    // Shops, awnings and cars at the bottom, and the road before them.
    float low = saturate(1 - (y - 3.6) / .6); wall = lerp(wall, .07 + .22 * TownDice(float2(floor(along / 3.7), 5)) * float3(1, .93, .84), low);
    colour = lerp(wall, .085, saturate(1 - y / .5)); return saturate(solid + saturate(1 - y / .5));
}
void TownFront(float2 uv, float3 at, float3 n, float3 V, float kind, float pixel, inout SurfaceData s, inout BuiltinData b)
{
    float2 field = uv * 4, cell = floor(field), f = field - cell; float X = f.x * 3.2, Y = f.y * 3.3, bars; float4 hole = TownOpening(kind, bars);
    float3 side = abs(n.x) > abs(n.z) ? float3(0, 0, 1) : float3(1, 0, 0); float plane = abs(n.x) > abs(n.z) ? at.x : at.z, seed = floor(plane * 2 + .37) + (abs(n.x) > abs(n.z) ? 500 : 0);
    float part = (hole.y - hole.x) / bars, k = clamp(floor((X - hole.x) / part), 0, bars - 1), fx = X - hole.x - k * part, edge = min(min(fx, part - fx), min(Y - hole.z, hole.w - Y)) - .045;
    float clear = saturate(edge / max(pixel, .004) + .5) * lerp(1, smoothstep(.70, .90, s.perceptualSmoothness), saturate(1.5 - pixel / .02));
    float night = _EmissiveColor.r; b.emissiveColor = 0; if (clear < .003) return;
    bool tower = kind > 3.5 && kind < 4.5, home = kind > 4.5 || kind > 1.5 && kind < 2.5; float2 pane = float2(cell.x * bars + k, cell.y), dice = TownDice2(pane + seed * 1.7), tilt = dice - .5;
    // No two panes hang quite alike, and each bends a little: that is what breaks up a mirrored house.
    float2 bow = float2(fx / part - .5, (Y - hole.z) / (hole.w - hole.z) - .5); float3 up = float3(0, 1, 0);
    float3 N = normalize(n + side * (tilt.x * .020 + bow.x * .012) + up * (tilt.y * .016 + bow.y * .010));
    // The room: some go over two fields.
    float span = home ? 1 : 2; float2 door = float2(floor(cell.x / span), cell.y); float2 who = TownDice2(door + seed * 3.1 + 40);
    float3 way = -V; float3 into = float3(dot(way, side), way.y, max(-dot(way, n), .05)); float far; bool lit = who.x < (home ? .46 : tower ? .40 : .43); float back;
    float3 room = TownRoom(float2((cell.x - door.x * span + f.x) * 3.2, Y), into, 3.2 * span, tower ? 3.25 : 2.95, lerp(3.4, 7.5, who.y), who, lit && night > .01, far);
    // Too small to see: the mean of it.
    room = lerp(room, .30, saturate(pixel / .22 - .4));
    // Blinds from the top, or curtains at both sides.
    float2 cloth = TownDice2(pane * 1.3 + seed + 11);
    // Offices let down their blinds together, a tenant at a time and about as far; a few do as they like.
    float2 firm = TownDice2(float2(floor((cell.x + 5 * TownDice(float2(cell.y, seed))) / 5), cell.y) + seed * 2.3); if (!home && cloth.y > .10) cloth = float2(saturate(firm.x * .75 + cloth.x * .06), firm.y);
    float drawn = home ? step(abs(frac(X / (hole.y - hole.x) + .5 - hole.x / (hole.y - hole.x)) - .5) , .06 + .40 * cloth.x * cloth.x) * step(cloth.y, .62) : step(hole.w - (hole.w - hole.z) * (.12 + .85 * cloth.x), Y) * step(cloth.y, tower ? .26 : .40);
    float fold = home ? .84 + .16 * sin(X * 46 + 3 * sin(X * 9)) : .82 + .18 * sin(Y * 105); fold = lerp(fold, .84, saturate(pixel / .02 - .3)); float cloth_ = tower ? .42 : home ? .80 : .62; float3 fabric = lerp(float3(.50, .47, .41), cloth.x < .5 ? float3(.44, .46, .47) : float3(.52, .43, .33), cloth.y) * fold;
    if (tower && Y < .95) { drawn = 0; room = 0; lit = false; }
    // Coated glass gives back a tenth to a third of the light, and is a little green or grey.
    float3 F0 = tower ? lerp(float3(.26, .29, .30), float3(.35, .355, .35), frac(seed * .71)) * (Y < .95 ? 1.25 : 1) : float3(.095, .102, .100);
    float3 r = reflect(-V, N), F = F0 + (1 - F0) * pow(1 - saturate(dot(N, V)), 5), across; float hides = TownAcross(at, n, side, r, seed, pixel, across);
    float3 glow = across * F * hides * .95 * _VectorDay;
    // Daylight reaches a few metres into a room.
    glow += room * (1 - F) * (1 - drawn) * _VectorDay * .085 * (exp(-far * .45) + .16);
    float3 lamp = who.y < .55 ? float3(1, .80, .56) : float3(.90, .96, 1); if (lit) glow += night * lamp * (.45 + .55 * who.y) * lerp(room * (.75 + .35 * exp(-far * .25)), fabric * .9, drawn) * .85;
    s.baseColor = lerp(s.baseColor, lerp(F0, fabric * .42, drawn * cloth_), clear); s.metallic = lerp(s.metallic, 1 - drawn * .86 * cloth_, clear); s.perceptualSmoothness = lerp(s.perceptualSmoothness, .955 - .06 * dice.x * dice.x, clear);
    s.normalWS = normalize(lerp(s.normalWS, N, clear)); s.specularOcclusion = lerp(s.specularOcclusion, 1 - hides, clear); s.ambientOcclusion = lerp(s.ambientOcclusion, 1, clear);
    b.emissiveColor = glow * clear * GetInverseCurrentExposureMultiplier();
}
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
#ifdef SHADER_STAGE_RAY_TRACING
    LitSurface(input, V, posInput, surfaceData, builtinData, intersectionVertex, rayCone, alphaTestResult);
    float pixel = .03;
#else
    LitSurface(input, V, posInput, surfaceData, builtinData);
#endif
#if (SHADERPASS != SHADERPASS_SHADOWS) && (SHADERPASS != SHADERPASS_LIGHT_TRANSPORT)
    float3 at = GetAbsolutePositionWS(posInput.positionWS), n = input.tangentToWorld[2]; n = normalize(n);
#ifndef SHADER_STAGE_RAY_TRACING
    float pixel = length(fwidth(posInput.positionWS)) * .7; // metres
#endif
    float smooth_ = surfaceData.perceptualSmoothness; 
    TownWeather(at, n, _IridescenceMask, _Anisotropy, pixel, surfaceData);
#ifndef SHADER_STAGE_RAY_TRACING
    // Broaden highlights only where normal-map variation is unresolved in a pixel.
    surfaceData.perceptualSmoothness = GeometricNormalFiltering(surfaceData.perceptualSmoothness, surfaceData.normalWS, .12, .16);
#endif
    if (_IridescenceMask > .75) { surfaceData.perceptualSmoothness = smooth_; TownFront(input.texCoord0.xy, at, n, V, floor(_Thickness * 10 + .5), pixel, surfaceData, builtinData); }
#endif
    VectorLabApplyFade(posInput, surfaceData, builtinData);
}
