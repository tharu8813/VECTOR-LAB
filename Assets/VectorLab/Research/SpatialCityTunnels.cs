using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Korean mountain arched highway tunnels (일반 산악 터널) on outer highways
    // and twin-bore urban box underpass tunnels (도시 지하차도/지하터널) on major Seoul arteries.
    public static partial class SpatialCityScenery
    {
        private readonly struct OuterTunnelSpec
        {
            public readonly string WayName;
            public readonly OuterLand.Kind Kind;
            public readonly double From, To;
            public readonly int Seed;
            public OuterTunnelSpec(string wayName, OuterLand.Kind kind, double from, double to, int seed)
            { WayName = wayName; Kind = kind; From = from; To = to; Seed = seed; }
        }

        private static readonly OuterTunnelSpec[] outerTunnelSpecs =
        {
            // Long 440 m mountain tunnel piercing the massive Eastern Mountain Range between Seoul and the countryside villages.
            new OuterTunnelSpec("East", OuterLand.Kind.Country, 250, 690, 4101)
        };

        private static OuterLand.Way FindOuterTunnelWay(OuterTunnelSpec spec)
        {
            foreach (var w in OuterLand.Ways)
                if (w.Name == spec.WayName && w.Kind == spec.Kind && w.Length >= spec.To + 60) return w;
            return null;
        }

        // ---- Mountain arched tunnels (OuterLand) ----

        private static void OuterTunnelThings()
        {
            if (!OuterLand.Here) return;
            foreach (var spec in outerTunnelSpecs)
            {
                var w = FindOuterTunnelWay(spec);
                if (w == null) continue;
                var d = new Dice(spec.Seed);
                double wallIn = w.Half + 1.25, wallOut = w.Half + 3.0;
                // Side wall collision boxes strictly outside the road shoulder so traffic flows freely.
                for (double s = spec.From; s < spec.To; s += 10)
                {
                    double e = Math.Min(spec.To, s + 10);
                    foreach (int side in new[] { -1, 1 })
                    {
                        var a = OuterAt(w, s, side * ((wallIn + wallOut) * .5), 0);
                        var b = OuterAt(w, e, side * ((wallIn + wallOut) * .5), 0);
                        var way = b - a;
                        float len = way.magnitude;
                        if (len < .2f) continue;
                        outerSolids.Add(StaticBoxContact.Turned(
                            (a + b) * .5f + Vector3.up * 3.5f,
                            new Vector3(len * .5f + .1f, 4.2f, (float)((wallOut - wallIn) * .5)),
                            new Vector3(way.x, 0, way.z).normalized));
                    }
                }
                // Interior ceiling lanterns (feet placed outside the road verge, reaching inward into the arch).
                for (double s = spec.From + 18; s <= spec.To - 18; s += 32)
                {
                    OuterLand.At(w, s, wallIn + .4, out double x, out double z, out double y, out double dx, out double dz);
                    var inward = new Vector3((float)dz, 0, (float)-dx).normalized;
                    lanterns.Add(new Lantern(new Vector3((float)x, (float)y, (float)z), inward, 6.4f, (float)(w.Half * .65)));
                }
                // Dense mountain forest planted across the towering ridge over the 440 m tunnel.
                for (double s = spec.From + 10; s <= spec.To - 10; s += 14)
                {
                    foreach (double across in new[] { -48.0, -32.0, -18.0, -8.0, 2.0, 12.0, 24.0, 38.0, 52.0 })
                    {
                        double jx = d.Range(-4.5f, 4.5f), jz = d.Range(-4.5f, 4.5f);
                        double ac = across + jx;
                        OuterLand.At(w, s + jz, ac, out double x, out double z, out double y, out _, out _);
                        double tLen = Math.Sin(Math.PI * Math.Max(0, Math.Min(1, (s - spec.From) / (spec.To - spec.From))));
                        double shellH = Math.Abs(ac) < (w.Half + 2.5) ? 2.4 + 5.6 * Math.Sqrt(Math.Max(0, 1 - (ac / (w.Half + 2.6)) * (ac / (w.Half + 2.6)))) + 1.0 : 0;
                        double ridge = Math.Max(OuterLand.Ground(x, z) - y, 10 + 54 * tLen * tLen);
                        float mound = (float)Math.Max(shellH + 1.2, ridge);
                        if (mound < 6.0f) continue;
                        var foot = new Vector3((float)x, (float)y + mound - .5f, (float)z);
                        float high = d.Range(8.0f, 13.5f);
                        var kind = d.Next() < .55 ? TreeShape.Kind.Zelkova : TreeShape.Kind.Plane;
                        outerTrees.Add(new Planted(foot, d.Next() * 6.28f, high * d.Range(.86f, 1.15f), high, kind, d.Index(TreeShape.Shapes)));
                    }
                }
            }
        }

        private static void DrawOuterTunnels(OuterBuild on)
        {
            if (!OuterLand.Here) return;
            const int arcCuts = 12;
            const double step = 6.0;
            foreach (var spec in outerTunnelSpecs)
            {
                var w = FindOuterTunnelWay(spec);
                if (w == null) continue;
                float rIn = (float)w.Half + 1.15f;
                float rOut = rIn + 0.95f;
                float hWall = 2.4f;
                float hCrown = 7.6f;

                Vector3 RingPt(double s, double rad, float ang, float extraY)
                {
                    // ang in [0, PI]: 0 = right (+side), PI/2 = crown, PI = left (-side).
                    double across = rad * Math.Cos(ang);
                    double up = hWall + (hCrown - hWall) * Math.Sin(ang) + extraY;
                    OuterLand.At(w, s, across, out double x, out double z, out double y, out _, out _);
                    return new Vector3((float)x, (float)(y + up), (float)z);
                }

                Vector3 BasePt(double s, double across, double up)
                {
                    OuterLand.At(w, s, across, out double x, out double z, out double y, out _, out _);
                    return new Vector3((float)x, (float)(y + up), (float)z);
                }

                // Tunnel tube: lower tiled concrete walls, raised curbs, curved dark arch ceiling, and continuous ceiling strip lights.
                for (double s = spec.From; s < spec.To - .01; s += step)
                {
                    double e = Math.Min(spec.To, s + step);
                    OuterLand.At(w, (s + e) * .5, 0, out double mx, out double mz, out _, out double dx, out double dz);
                    var along = new Vector3((float)dx, 0, (float)dz).normalized;
                    var right = new Vector3(-along.z, 0, along.x);

                    // Raised side walkways & lower light concrete side walls (0 .. hWall).
                    foreach (int side in new[] { -1, 1 })
                    {
                        float c0 = side * ((float)w.Half + .25f), c1 = side * rIn, cOut = side * rOut;
                        var curb = on.On(Part.Curb, See.Middle, (float)mx, (float)mz);
                        curb.Quad(BasePt(s, c0, 0), BasePt(e, c0, 0), BasePt(e, c0, .42), BasePt(s, c0, .42), -right * side);
                        curb.Quad(BasePt(s, c0, .42), BasePt(e, c0, .42), BasePt(e, c1, .42), BasePt(s, c1, .42), Vector3.up);
                        var wall = on.On(Part.Wall, See.Wide, (float)mx, (float)mz);
                        wall.Quad(BasePt(s, c1, .42), BasePt(e, c1, .42), BasePt(e, c1, hWall), BasePt(s, c1, hWall), -right * side);
                        wall.Quad(BasePt(s, cOut, -1.2), BasePt(s, cOut, hWall), BasePt(e, cOut, hWall), BasePt(e, cOut, -1.2), right * side);
                    }

                    // Semicircular arch liner (inner dark concrete + outer shell).
                    var inner = on.On(Part.Dark, See.Wide, (float)mx, (float)mz);
                    var shell = on.On(Part.Curb, See.Wide, (float)mx, (float)mz);
                    for (int k = 0; k < arcCuts; k++)
                    {
                        float a0 = (float)(Math.PI * k / arcCuts), a1 = (float)(Math.PI * (k + 1) / arcCuts);
                        float am = (a0 + a1) * .5f;
                        var nOut = (right * (float)Math.Cos(am) + Vector3.up * (float)Math.Sin(am)).normalized;
                        inner.Quad(RingPt(s, rIn, a0, 0), RingPt(e, rIn, a0, 0), RingPt(e, rIn, a1, 0), RingPt(s, rIn, a1, 0), -nOut);
                        shell.Quad(RingPt(s, rOut, a0, .45f), RingPt(s, rOut, a1, .45f), RingPt(e, rOut, a1, .45f), RingPt(e, rOut, a0, .45f), nOut);
                    }

                    // Dual glowing white ceiling strip lights running cleanly down the arch.
                    var lamp = on.On(Part.Lamp, See.Wide, (float)mx, (float)mz);
                    foreach (float ang in new[] { 1.15f, (float)Math.PI - 1.15f })
                    {
                        float dAng = .045f;
                        lamp.Quad(RingPt(s, rIn - .06f, ang - dAng, 0), RingPt(e, rIn - .06f, ang - dAng, 0), RingPt(e, rIn - .06f, ang + dAng, 0), RingPt(s, rIn - .06f, ang + dAng, 0), Vector3.down);
                    }

                    // Massive forested mountain slope bridging seamlessly over the concrete arch into the surrounding 74m mountain range!
                    double t0 = Math.Sin(Math.PI * Math.Max(0, Math.Min(1, (s - spec.From) / (spec.To - spec.From))));
                    double t1 = Math.Sin(Math.PI * Math.Max(0, Math.Min(1, (e - spec.From) / (spec.To - spec.From))));
                    var hill = on.On(Part.Grass, See.Wide, (float)mx, (float)mz);
                    float[] xs = { -75, -52, -34, -20, -(rOut + .8f), -rOut * .65f, 0, rOut * .65f, rOut + .8f, 20, 34, 52, 75 };
                    Vector3 MountainPt(double atS, float x, double t)
                    {
                        OuterLand.At(w, atS, x, out double gx, out double gz, out double roadY, out _, out _);
                        double ax = Math.Abs(x);
                        double groundY = OuterLand.Ground(gx, gz);
                        double riseY = OuterLand.Rise(gx, gz);
                        // Blend from the real mountain terrain outside back across the arch crown (never dipping into the tunnel bore!).
                        double bridgeH = Math.Max(groundY, roadY + 12 + 54 * t * t);
                        double h = ax > 42 ? riseY : (ax > rOut + 1.5f ? riseY + (bridgeH - riseY) * OuterLand.Smooth(1 - (ax - rOut - 1.5) / 28.0) : bridgeH);
                        if (ax < rOut + .9f)
                        {
                            double u = Math.Min(1.0, ax / (rOut + .95));
                            double archTop = roadY + hWall + (hCrown - hWall) * Math.Sqrt(Math.Max(0, 1 - u * u)) + .85;
                            double portalCap = archTop + .55 + 48 * t * (1 - u * u * .35);
                            h = Math.Max(archTop + .45, Math.Min(h, portalCap));
                        }
                        return new Vector3((float)gx, (float)h - .15f, (float)gz);
                    }
                    for (int i = 0; i < xs.Length - 1; i++)
                    {
                        float x0 = xs[i], x1 = xs[i + 1];
                        var p00 = MountainPt(s, x0, t0);
                        var p01 = MountainPt(s, x1, t0);
                        var p10 = MountainPt(e, x0, t1);
                        var p11 = MountainPt(e, x1, t1);
                        var n = Vector3.Cross(p10 - p00, p01 - p00).normalized;
                        if (n.y < 0) n = -n;
                        hill.Quad(p00, p10, p11, p01, n);
                    }
                }

                // Concrete arched portals, blue Korean highway tunnel signs, and yellow/black chevron barriers at both ends.
                foreach (bool end in new[] { false, true })
                {
                    double ps = end ? spec.To : spec.From;
                    float dir = end ? 1f : -1f;
                    OuterLand.At(w, ps, 0, out double px, out double pz, out _, out double dx, out double dz);
                    var along = new Vector3((float)dx, 0, (float)dz).normalized;
                    var faceN = along * dir;
                    var portal = on.On(Part.White, See.Wide, (float)px, (float)pz);
                    // Arch collar face.
                    for (int k = 0; k < arcCuts; k++)
                    {
                        float a0 = (float)(Math.PI * k / arcCuts), a1 = (float)(Math.PI * (k + 1) / arcCuts);
                        var i0 = RingPt(ps, rIn, a0, 0); var i1 = RingPt(ps, rIn, a1, 0);
                        var o0 = RingPt(ps, rOut + .45f, a0, .65f); var o1 = RingPt(ps, rOut + .45f, a1, .65f);
                        if (dir > 0) portal.Quad(i0, o0, o1, i1, faceN);
                        else portal.Quad(i0, i1, o1, o0, faceN);
                    }
                    // Portal side jamb walls.
                    foreach (int side in new[] { -1, 1 })
                    {
                        var a0 = BasePt(ps, side * rIn, -.5); var a1 = BasePt(ps, side * (rOut + .45f), -.5);
                        var b0 = BasePt(ps, side * rIn, hWall); var b1 = BasePt(ps, side * (rOut + .45f), hWall);
                        if ((dir > 0) == (side > 0)) portal.Quad(a0, a1, b1, b0, faceN);
                        else portal.Quad(a0, b0, b1, a1, faceN);
                    }
                    // Blue Korean highway tunnel name sign mounted above the portal crown.
                    double signS = ps + dir * .35;
                    var signBack = on.On(Part.White, See.Wide, (float)px, (float)pz);
                    var signBlue = on.On(Part.Blue, See.Wide, (float)px, (float)pz);
                    float sw = 3.1f, sh0 = hCrown + .9f, sh1 = hCrown + 2.35f;
                    var s00 = BasePt(signS, -sw, sh0); var s01 = BasePt(signS, sw, sh0);
                    var s11 = BasePt(signS, sw, sh1); var s10 = BasePt(signS, -sw, sh1);
                    if (dir > 0) { signBlue.Quad(s00, s01, s11, s10, faceN); signBack.Quad(BasePt(signS - dir * .12, -sw - .12, sh0 - .12), BasePt(signS - dir * .12, -sw - .12, sh1 + .12), BasePt(signS - dir * .12, sw + .12, sh1 + .12), BasePt(signS - dir * .12, sw + .12, sh0 - .12), -faceN); }
                    else { signBlue.Quad(s00, s10, s11, s01, faceN); signBack.Quad(BasePt(signS - dir * .12, -sw - .12, sh0 - .12), BasePt(signS - dir * .12, sw + .12, sh0 - .12), BasePt(signS - dir * .12, sw + .12, sh1 + .12), BasePt(signS - dir * .12, -sw - .12, sh1 + .12), -faceN); }

                    // Yellow-and-black diagonal warning chevron barriers flanking both approach sides (16 m approach).
                    for (int seg = 0; seg < 8; seg++)
                    {
                        double b0 = ps + dir * (seg * 2.0), b1 = ps + dir * ((seg + 1) * 2.0);
                        Part stripe = seg % 2 == 0 ? Part.LineYellow : Part.Dark;
                        var m = on.On(stripe, See.Middle, (float)px, (float)pz);
                        foreach (int side in new[] { -1, 1 })
                        {
                            double w0 = side * (rIn + .15 + seg * .25), w1 = side * (rIn + .15 + (seg + 1) * .25);
                            m.Quad(BasePt(b0, w0, 0), BasePt(b1, w1, 0), BasePt(b1, w1, 1.35), BasePt(b0, w0, 1.35), new Vector3((float)-dz * side, 0, (float)dx * side));
                            m.Quad(BasePt(b0, w0, 1.35), BasePt(b1, w1, 1.35), BasePt(b1, w1 + side * .45, 1.35), BasePt(b0, w0 + side * .45, 1.35), Vector3.up);
                        }
                    }
                }
            }
        }

        // ---- Real sunken twin-bore urban underground tunnels (진짜 지하차도) ----

        private readonly struct CityTunnel
        {
            public readonly SpatialCity.Link Link;
            public readonly double RampFrom, BoreFrom, BoreTo, RampTo, Half, Depth;
            public CityTunnel(SpatialCity.Link link, double rampFrom, double boreFrom, double boreTo, double rampTo, double half, double depth)
            { Link = link; RampFrom = rampFrom; BoreFrom = boreFrom; BoreTo = boreTo; RampTo = rampTo; Half = half; Depth = depth; }
        }
        private static readonly List<CityTunnel> cityTunnels = new List<CityTunnel>();

        public static bool UnderpassHeight(double x, double yIn, double z, out double y, out double dx, out double dz)
        {
            y = dx = dz = 0;
            for (int i = 0; i < cityTunnels.Count; i++)
            {
                var ct = cityTunnels[i];
                var l = ct.Link;
                double ac = l.AlongZ ? x - l.At : z - l.At;
                if (Math.Abs(ac) > ct.Half + .15) continue;
                double s = l.AlongZ ? z : x;
                if (s < ct.RampFrom || s > ct.RampTo) continue;
                double slope = 0;
                if (s < ct.BoreFrom)
                {
                    double len = ct.BoreFrom - ct.RampFrom, u = (s - ct.RampFrom) / len;
                    y = -ct.Depth * u * u * (3 - 2 * u);
                    slope = -ct.Depth * 6 * u * (1 - u) / len;
                }
                else if (s <= ct.BoreTo)
                {
                    // Underground bore at -Depth when below the roof, or flush street-level park roof when above.
                    y = yIn < -1.0 ? -ct.Depth : Base + .07;
                }
                else
                {
                    double len = ct.RampTo - ct.BoreTo, u = (ct.RampTo - s) / len;
                    y = -ct.Depth * u * u * (3 - 2 * u);
                    slope = ct.Depth * 6 * u * (1 - u) / len;
                }
                dx = l.AlongZ ? 0 : slope;
                dz = l.AlongZ ? slope : 0;
                return true;
            }
            return false;
        }

        public static bool NearUnderpass(double x, double z, double reach)
        {
            for (int i = 0; i < cityTunnels.Count; i++)
            {
                var ct = cityTunnels[i];
                var l = ct.Link;
                double ac = l.AlongZ ? x - l.At : z - l.At;
                double s = l.AlongZ ? z : x;
                if (Math.Abs(ac) <= ct.Half + reach + 1 && s >= ct.RampFrom - reach && s <= ct.RampTo + reach) return true;
            }
            return false;
        }

        public static bool InUnderpass(double x, double z)
        {
            for (int i = 0; i < cityTunnels.Count; i++)
            {
                var ct = cityTunnels[i];
                var l = ct.Link;
                double ac = l.AlongZ ? x - l.At : z - l.At;
                double s = l.AlongZ ? z : x;
                if (Math.Abs(ac) <= ct.Half + .2 && s >= ct.RampFrom - .5 && s <= ct.RampTo + .5) return true;
            }
            return false;
        }

        internal static void AddUnderpassWells(List<(float X0, float X1, float Z0, float Z1)> list)
        {
            foreach (var ct in cityTunnels)
            {
                var l = ct.Link;
                float h = (float)ct.Half;
                if (l.AlongZ) list.Add(((float)l.At - h, (float)l.At + h, (float)ct.RampFrom, (float)ct.RampTo));
                else list.Add(((float)ct.RampFrom, (float)ct.RampTo, (float)l.At - h, (float)l.At + h));
            }
        }

        private static void CityTunnelThings()
        {
            cityTunnels.Clear();
            if (!SpatialCity.Seoul) return;
            SpatialCity.Link pickZ = null, pickX = null;
            double bestZ = 0, bestX = 0;
            foreach (var l in SpatialCity.Links)
            {
                if (l.Kind != SpatialCity.Road.Main && l.Kind != SpatialCity.Road.Boulevard) continue;
                double len = l.End - l.Begin;
                if (len < 96) continue;
                double mid = (l.Begin + l.End) * .5;
                double cx = l.AlongZ ? l.At : mid, cz = l.AlongZ ? mid : l.At;
                if (cx * cx + cz * cz < 180 * 180) continue;
                bool nearLandmark = false;
                foreach (var s in SpatialCitySights.All)
                    if (Math.Abs(cx - s.X) < 160 && Math.Abs(cz - s.Z) < 160) { nearLandmark = true; break; }
                if (nearLandmark) continue;
                if (l.AlongZ) { if (len > bestZ) { bestZ = len; pickZ = l; } }
                else { if (len > bestX) { bestX = len; pickX = l; } }
            }
            void Register(SpatialCity.Link l)
            {
                if (l == null) return;
                double margin = 10;
                double usable = Math.Min(152, l.End - l.Begin - margin * 2);
                double mid = (l.Begin + l.End) * .5;
                double r0 = mid - usable * .5, r1 = mid + usable * .5;
                double ramp = Math.Min(42, usable * .33);
                double b0 = r0 + ramp, b1 = r1 - ramp;
                double half = SpatialCity.Half(l.Kind);
                const double depth = 5.2;
                cityTunnels.Add(new CityTunnel(l, r0, b0, b1, r1, half, depth));
                // Sunken retaining parapet walls outside the road kerb so cars stay cleanly inside the underpass.
                foreach (int side in new[] { -1, 1 })
                {
                    float a0 = (float)(l.At + side * (half + .08)), a1 = (float)(l.At + side * (half + .65));
                    if (a0 > a1) (a0, a1) = (a1, a0);
                    poles.Add(l.AlongZ
                        ? new StaticBoxContact(new Vector3(a0, -(float)depth - .5f, (float)r0), new Vector3(a1, Base + .95f, (float)r1))
                        : new StaticBoxContact(new Vector3((float)r0, -(float)depth - .5f, a0), new Vector3((float)r1, Base + .95f, a1)));
                }
                // Remove any sidewalk trees that would clip into the sunken retaining parapet.
                trees.RemoveAll(t =>
                {
                    double ac = l.AlongZ ? Math.Abs(t.Foot.x - l.At) : Math.Abs(t.Foot.z - l.At);
                    double al = l.AlongZ ? t.Foot.z : t.Foot.x;
                    return ac < half + 3.2 && al > r0 - 4 && al < r1 + 4;
                });
                // Interior ceiling lights inside the sunken underground bores.
                for (double s = b0 + 8; s <= b1 - 8; s += 16)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        double footAc = side * (half + .55);
                        float x = (float)(l.AlongZ ? l.At + footAc : s), z = (float)(l.AlongZ ? s : l.At + footAc);
                        var inward = l.AlongZ ? new Vector3(-side, 0, 0) : new Vector3(0, 0, -side);
                        lanterns.Add(new Lantern(new Vector3(x, -(float)depth, z), inward, (float)depth - .6f, (float)(half * .5)));
                    }
                }
            }
            Register(pickZ);
            Register(pickX);
        }

        private static void DrawCityTunnels(Func<Part, float, float, MapBuilder> on)
        {
            foreach (var ct in cityTunnels)
            {
                var l = ct.Link;
                double half = ct.Half, wide = SpatialCity.Width(l.Kind);
                int lanes = SpatialCity.Lanes(l.Kind);
                float r0 = (float)ct.RampFrom, b0 = (float)ct.BoreFrom, b1 = (float)ct.BoreTo, r1 = (float)ct.RampTo;
                float floorY = -(float)ct.Depth;
                float ceilY = -0.35f;
                float mx = (float)(l.AlongZ ? l.At : (r0 + r1) * .5f), mz = (float)(l.AlongZ ? (r0 + r1) * .5f : l.At);

                float RoadY(double s)
                {
                    if (s <= ct.RampFrom || s >= ct.RampTo) return 0;
                    if (s < ct.BoreFrom) { double u = (s - ct.RampFrom) / (ct.BoreFrom - ct.RampFrom); return -(float)(ct.Depth * u * u * (3 - 2 * u)); }
                    if (s <= ct.BoreTo) return floorY;
                    { double u = (ct.RampTo - s) / (ct.RampTo - ct.BoreTo); return -(float)(ct.Depth * u * u * (3 - 2 * u)); }
                }

                Vector3 Pt(double ac, double al, float y) => l.AlongZ ? new Vector3((float)(l.At + ac), y, (float)al) : new Vector3((float)al, y, (float)(l.At + ac));
                void BoxT(Part part, double ac0, double ac1, float y0, float y1, double al0, double al1, bool cap = false)
                {
                    if (ac0 > ac1) (ac0, ac1) = (ac1, ac0);
                    if (al0 > al1) (al0, al1) = (al1, al0);
                    if (l.AlongZ) on(part, mx, mz).Box((float)(l.At + ac0), (float)(l.At + ac1), y0, y1, (float)al0, (float)al1, cap);
                    else on(part, mx, mz).Box((float)al0, (float)al1, y0, y1, (float)(l.At + ac0), (float)(l.At + ac1), cap);
                }

                // 1. Sunken sloped & flat underground asphalt road surface + sloped lane markings.
                const double step = 3.0;
                var road = on(Part.Road, mx, mz);
                var yLine = on(Part.LineYellow, mx, mz);
                var wLine = on(Part.LineWhite, mx, mz);
                for (double s = r0; s < r1 - .01; s += step)
                {
                    double e = Math.Min(r1, s + step);
                    float y0 = RoadY(s), y1 = RoadY(e);
                    var p00 = Pt(-half, s, y0); var p01 = Pt(half, s, y0);
                    var p10 = Pt(-half, e, y1); var p11 = Pt(half, e, y1);
                    var n = Vector3.Cross(p10 - p00, p01 - p00).normalized;
                    if (n.y < 0) n = -n;
                    road.Quad(p00, p10, p11, p01, n);

                    // Double yellow centerline right on the sunken asphalt.
                    foreach (double c in new[] { -.12, .12 })
                        yLine.Quad(Pt(c - .06, s, y0 + .022f), Pt(c - .06, e, y1 + .022f), Pt(c + .06, e, y1 + .022f), Pt(c + .06, s, y0 + .022f), n);
                    // White edge lines & dashed lane dividers.
                    bool dash = ((int)Math.Floor((s - r0) / 3.0)) % 2 == 0;
                    foreach (int side in new[] { -1, 1 })
                    {
                        double edge = side * (half - .32);
                        wLine.Quad(Pt(edge - .05, s, y0 + .022f), Pt(edge - .05, e, y1 + .022f), Pt(edge + .05, e, y1 + .022f), Pt(edge + .05, s, y0 + .022f), n);
                        if (!dash) continue;
                        for (int k = 1; k < lanes; k++)
                        {
                            double lc = side * wide * k;
                            wLine.Quad(Pt(lc - .06, s, y0 + .022f), Pt(lc - .06, e, y1 + .022f), Pt(lc + .06, e, y1 + .022f), Pt(lc + .06, s, y0 + .022f), n);
                        }
                    }

                    // Sunken white tiled retaining walls rising from sunken asphalt up to street parapet level!
                    foreach (int side in new[] { -1, 1 })
                    {
                        double wIn = side * (half + .02), wOut = side * (half + .58);
                        float topWall = Base + .82f;
                        var nIn = l.AlongZ ? new Vector3(-side, 0, 0) : new Vector3(0, 0, -side);
                        var wall = on(Part.White, mx, mz);
                        if ((side > 0) == l.AlongZ) wall.Quad(Pt(wIn, s, y0 - .2f), Pt(wIn, e, y1 - .2f), Pt(wIn, e, topWall), Pt(wIn, s, topWall), nIn);
                        else wall.Quad(Pt(wIn, s, y0 - .2f), Pt(wIn, s, topWall), Pt(wIn, e, topWall), Pt(wIn, e, y1 - .2f), nIn);
                        // Concrete parapet cap along street edge.
                        BoxT(Part.Curb, wIn, wOut, Base, topWall, s, e, true);
                    }
                }

                // 2. Twin-bore underground central divider wall & columns (strictly on the median at y = floorY .. ceilY).
                BoxT(Part.Curb, -.18, .18, floorY, floorY + .85f, b0 - 4, b1 + 4, true);
                for (double s = b0 + 1.5; s <= b1 - 1.5; s += 7.0)
                    BoxT(Part.White, -.18, .18, floorY + .85f, ceilY, s - .45, s + .45, true);
                BoxT(Part.Curb, -.20, .20, ceilY - .38f, ceilY, b0, b1, true);

                // 3. Flush ground-level underground tunnel roof deck (y = ceilY .. Base) + street-level planted park island!
                BoxT(Part.Dark, -(half + .05), half + .05, ceilY - .06f, ceilY + .06f, b0, b1, true);
                BoxT(Part.Curb, -(half + .58), half + .58, ceilY + .06f, Base + .06f, b0, b1, true);
                BoxT(Part.Grass, -(half - .4), half - .4, Base + .06f, Base + .08f, b0 + .8, b1 - .8, true);
                // Street-level green shrubs/planters on the flush park deck above the underground tunnel.
                for (double s = b0 + 4; s <= b1 - 4; s += 6.5)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        double ac = side * (half * .45);
                        float x = (float)(l.AlongZ ? l.At + ac : s), z = (float)(l.AlongZ ? s : l.At + ac);
                        on(Part.Leaves, x, z).Box(x - 1.35f, x + 1.35f, Base + .18f, Base + 1.45f, z - 1.35f, z + 1.35f, true);
                    }
                }

                // 4. Dual rows of glowing ceiling strip lights in both underground bores.
                foreach (int side in new[] { -1, 1 })
                {
                    double c = side * (half * .5);
                    BoxT(Part.Lamp, c - 1.2, c - .95, ceilY - .12f, ceilY - .05f, b0 + 1.2, b1 - 1.2, true);
                    BoxT(Part.Lamp, c + .95, c + 1.2, ceilY - .12f, ceilY - .05f, b0 + 1.2, b1 - 1.2, true);
                }

                // 5. Yellow/black portal hazard stripes across both underground entrance lintels (at street level!).
                foreach (float e in new[] { b0, b1 })
                {
                    int stripes = (int)(half * 2 / 1.4);
                    for (int k = 0; k < stripes; k++)
                    {
                        double a0 = -half + k * 1.4, a1 = Math.Min(half, a0 + 1.4);
                        Part stripe = k % 2 == 0 ? Part.LineYellow : Part.Dark;
                        BoxT(stripe, a0, a1, ceilY - .06f, Base + .32f, e - .14, e + .14, true);
                    }
                }
            }
        }

        // Camera viewpoints for inspecting the mountain arched tunnel and real sunken urban underpass tunnel.
        public static bool TunnelCamera(int which, out Vector3 eye, out Vector3 aim)
        {
            Lay();
            eye = aim = Vector3.zero;
            if (which == 0)
            {
                var w = FindOuterTunnelWay(outerTunnelSpecs[0]);
                if (w == null) return false;
                eye = OuterAt(w, outerTunnelSpecs[0].From - 58, 0, 3.2f);
                aim = OuterAt(w, outerTunnelSpecs[0].From + 35, 0, 9.5f);
                return true;
            }
            if (which == 3)
            {
                var w = FindOuterTunnelWay(outerTunnelSpecs[0]);
                if (w == null) return false;
                // Emerging from the east portal looking out toward the countryside villages!
                eye = OuterAt(w, outerTunnelSpecs[0].To - 22, 0, 2.4f);
                aim = OuterAt(w, outerTunnelSpecs[0].To + 120, 0, 4.5f);
                return true;
            }
            if (cityTunnels.Count == 0) return false;
            var ct = cityTunnels[0];
            var l = ct.Link;
            bool high = which == 1;
            double eAl = high ? ct.RampFrom - 12 : ct.RampFrom + 14;
            double eY = high ? 10.5 : -0.6;
            double aAl = ct.BoreFrom + 10;
            double aY = high ? -2.2 : -3.4;
            if (l.AlongZ)
            {
                eye = new Vector3((float)(l.At + (high ? 3.5 : 4.2)), (float)eY, (float)eAl);
                aim = new Vector3((float)l.At, (float)aY, (float)aAl);
            }
            else
            {
                eye = new Vector3((float)eAl, (float)eY, (float)(l.At - (high ? 3.5 : 4.2)));
                aim = new Vector3((float)aAl, (float)aY, (float)l.At);
            }
            return true;
        }
    }
}
