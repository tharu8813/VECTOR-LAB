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
            // Eastern countryside highway mountain tunnel (180 m) through the rolling green ridge.
            new OuterTunnelSpec("East", OuterLand.Kind.Country, 340, 520, 4101),
            // Western airport expressway hill tunnel (150 m) on the approach to Inman Airport.
            new OuterTunnelSpec("Airport", OuterLand.Kind.Country, 320, 470, 4102)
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
                // Forested mountain ridge trees planted strictly ABOVE the outer arch roof.
                for (double s = spec.From + 12; s <= spec.To - 12; s += 10)
                {
                    foreach (double across in new[] { -20.0, -11.0, 0, 11.0, 20.0 })
                    {
                        double jx = d.Range(-2.5f, 2.5f), jz = d.Range(-2.5f, 2.5f);
                        double ac = across + jx;
                        OuterLand.At(w, s + jz, ac, out double x, out double z, out double y, out _, out _);
                        double tLen = Math.Sin(Math.PI * Math.Max(0, Math.Min(1, (s - spec.From) / (spec.To - spec.From))));
                        double c = Math.Max(0, 1 - Math.Abs(ac) / 36.0);
                        double shellH = Math.Abs(ac) < (w.Half + 2.2) ? 2.4 + 5.6 * Math.Sqrt(Math.Max(0, 1 - (ac / (w.Half + 2.3)) * (ac / (w.Half + 2.3)))) + .8 : 0;
                        float mound = (float)Math.Max(shellH + 1.2 * tLen, tLen * 14.5 * c * c);
                        if (mound < 2.2f) continue;
                        var foot = new Vector3((float)x, (float)y + mound - .25f, (float)z);
                        float high = d.Range(6.5f, 10.5f);
                        var kind = d.Next() < .6 ? TreeShape.Kind.Zelkova : TreeShape.Kind.Plane;
                        outerTrees.Add(new Planted(foot, d.Next() * 6.28f, high * d.Range(.86f, 1.1f), high, kind, d.Index(TreeShape.Shapes)));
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

                    // Sculpted green mountain hillside mound strictly OVER the concrete arch (never dipping into the tunnel bore!).
                    double t0 = Math.Sin(Math.PI * Math.Max(0, Math.Min(1, (s - spec.From) / (spec.To - spec.From))));
                    double t1 = Math.Sin(Math.PI * Math.Max(0, Math.Min(1, (e - spec.From) / (spec.To - spec.From))));
                    var hill = on.On(Part.Grass, See.Wide, (float)mx, (float)mz);
                    float[] xs = { -38, -26, -17, -(rOut + .8f), -rOut * .7f, 0, rOut * .7f, rOut + .8f, 17, 26, 38 };
                    float MoundH(float x, double t)
                    {
                        double ax = Math.Abs(x);
                        double c = Math.Max(0, 1 - ax / 38.0);
                        double hillCurve = (1.5 + 13.5 * t) * c * c;
                        if (ax < rOut + .6f)
                        {
                            double u = Math.Min(1.0, ax / (rOut + .65));
                            double archTop = hWall + (hCrown - hWall) * Math.Sqrt(Math.Max(0, 1 - u * u)) + .75;
                            return (float)Math.Max(archTop + .45 + 6.5 * t * (1 - u * u * .5), hillCurve);
                        }
                        return (float)hillCurve;
                    }
                    for (int i = 0; i < xs.Length - 1; i++)
                    {
                        float x0 = xs[i], x1 = xs[i + 1];
                        var p00 = BasePt(s, x0, MoundH(x0, t0) - .2f);
                        var p01 = BasePt(s, x1, MoundH(x1, t0) - .2f);
                        var p10 = BasePt(e, x0, MoundH(x0, t1) - .2f);
                        var p11 = BasePt(e, x1, MoundH(x1, t1) - .2f);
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

        // ---- Urban twin-bore box underpass tunnels (Seoul Main avenues) ----

        private readonly struct CityTunnel
        {
            public readonly SpatialCity.Link Link;
            public readonly double From, To;
            public CityTunnel(SpatialCity.Link link, double from, double to) { Link = link; From = from; To = to; }
        }
        private static readonly List<CityTunnel> cityTunnels = new List<CityTunnel>();

        private static void CityTunnelThings()
        {
            cityTunnels.Clear();
            if (!SpatialCity.Seoul) return;
            SpatialCity.Link pickZ = null, pickX = null;
            double bestZ = 0, bestX = 0;
            foreach (var l in SpatialCity.Links)
            {
                if (l.Kind != SpatialCity.Road.Main) continue;
                double len = l.End - l.Begin;
                if (len < 78) continue;
                double mid = (l.Begin + l.End) * .5;
                double cx = l.AlongZ ? l.At : mid, cz = l.AlongZ ? mid : l.At;
                // Keep clear of spawn (0, 0) and landmark blocks.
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
                double mid = (l.Begin + l.End) * .5;
                double halfLen = Math.Min(32, (l.End - l.Begin) * .35);
                double t0 = mid - halfLen, t1 = mid + halfLen;
                cityTunnels.Add(new CityTunnel(l, t0, t1));
                double half = SpatialCity.Half(l.Kind);
                // Side retaining walls outside the road kerb so all traffic lanes remain 100% unobstructed.
                foreach (int side in new[] { -1, 1 })
                {
                    float a0 = (float)(l.At + side * (half + .35)), a1 = (float)(l.At + side * (half + 1.05));
                    if (a0 > a1) (a0, a1) = (a1, a0);
                    poles.Add(l.AlongZ
                        ? new StaticBoxContact(new Vector3(a0, -.5f, (float)t0), new Vector3(a1, Base + 6.5f, (float)t1))
                        : new StaticBoxContact(new Vector3((float)t0, -.5f, a0), new Vector3((float)t1, Base + 6.5f, a1)));
                }
                // Remove any sidewalk trees that would clip through the tunnel walls or roof.
                trees.RemoveAll(t =>
                {
                    double ac = l.AlongZ ? Math.Abs(t.Foot.x - l.At) : Math.Abs(t.Foot.z - l.At);
                    double al = l.AlongZ ? t.Foot.z : t.Foot.x;
                    return ac < half + 3.6 && al > t0 - 14 && al < t1 + 14;
                });
                // Interior ceiling lights for both bores (feet on the outer tunnel wall outside the kerb, reaching inward).
                for (double s = t0 + 10; s <= t1 - 10; s += 20)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        double footAc = side * (half + .75);
                        float x = (float)(l.AlongZ ? l.At + footAc : s), z = (float)(l.AlongZ ? s : l.At + footAc);
                        var inward = l.AlongZ ? new Vector3(-side, 0, 0) : new Vector3(0, 0, -side);
                        lanterns.Add(new Lantern(new Vector3(x, Base, z), inward, 5.3f, (float)(half * .55)));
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
                double half = SpatialCity.Half(l.Kind);
                float clearH = 5.6f, roofTop = 6.5f;
                float t0 = (float)ct.From, t1 = (float)ct.To;
                float mx = (float)(l.AlongZ ? l.At : (t0 + t1) * .5f), mz = (float)(l.AlongZ ? (t0 + t1) * .5f : l.At);

                void BoxT(Part part, double ac0, double ac1, float y0, float y1, double al0, double al1, bool cap = false)
                {
                    if (ac0 > ac1) (ac0, ac1) = (ac1, ac0);
                    if (al0 > al1) (al0, al1) = (al1, al0);
                    if (l.AlongZ) on(part, mx, mz).Box((float)(l.At + ac0), (float)(l.At + ac1), Base + y0, Base + y1, (float)al0, (float)al1, cap);
                    else on(part, mx, mz).Box((float)al0, (float)al1, Base + y0, Base + y1, (float)(l.At + ac0), (float)(l.At + ac1), cap);
                }

                // Outer tiled white walls & concrete exterior walls on both sides.
                foreach (int side in new[] { -1, 1 })
                {
                    BoxT(Part.White, side * (half + .28), side * (half + .42), 0, clearH, t0, t1, true);
                    BoxT(Part.Curb, side * (half + .42), side * (half + 1.05), -.2f, roofTop + .45f, t0, t1, true);
                    // Smooth sloped concrete approach wing walls tapering down over 12 m at both ends.
                    foreach (int end in new[] { -1, 1 })
                    {
                        float e0 = end < 0 ? t0 : t1, e1 = e0 + end * 12f;
                        float acIn = (float)(l.At + side * (half + .28)), acOut = (float)(l.At + side * (half + .95));
                        Vector3 Pt(float ac, float al, float y) => l.AlongZ ? new Vector3(ac, Base + y, al) : new Vector3(al, Base + y, ac);
                        var wall = on(Part.White, mx, mz);
                        var nIn = l.AlongZ ? new Vector3(-side, 0, 0) : new Vector3(0, 0, -side);
                        var nOut = -nIn;
                        // Inner sloped face, outer sloped face, and sloped top cap.
                        wall.Quad(Pt(acIn, e0, 0), Pt(acIn, e1, 0), Pt(acIn, e1, .75f), Pt(acIn, e0, clearH), nIn);
                        wall.Quad(Pt(acOut, e0, 0), Pt(acOut, e0, clearH), Pt(acOut, e1, .75f), Pt(acOut, e1, 0), nOut);
                        wall.Quad(Pt(acIn, e0, clearH), Pt(acIn, e1, .75f), Pt(acOut, e1, .75f), Pt(acOut, e0, clearH), Vector3.up);
                        var nEnd = l.AlongZ ? new Vector3(0, 0, end) : new Vector3(end, 0, 0);
                        wall.Quad(Pt(acIn, e1, 0), Pt(acOut, e1, 0), Pt(acOut, e1, .75f), Pt(acIn, e1, .75f), nEnd);
                    }
                }

                // Central concrete divider column wall along the double-yellow median (twin-bore look).
                BoxT(Part.Curb, -.18, .18, 0, .85f, t0, t1, true);
                for (double s = t0 + 1.5; s <= t1 - 1.5; s += 7.5)
                    BoxT(Part.White, -.18, .18, .85f, clearH, s - .45, s + .45, true);
                BoxT(Part.Curb, -.20, .20, clearH - .45f, clearH, t0, t1, true);

                // Dark ceiling slab, concrete roof deck, and planted green park garden on top of the tunnel!
                BoxT(Part.Dark, -(half + .4), half + .4, clearH, clearH + .16f, t0, t1, true);
                BoxT(Part.Curb, -(half + 1.05), half + 1.05, clearH + .16f, roofTop, t0, t1, true);
                BoxT(Part.Grass, -(half + .4), half + .4, roofTop, roofTop + .18f, t0 + .6, t1 - .6, true);
                // Green bushes/planters along the landscaped roof deck (like a real urban eco-overpass tunnel).
                for (double s = t0 + 4; s <= t1 - 4; s += 7.5)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        double ac = side * (half * .52);
                        float x = (float)(l.AlongZ ? l.At + ac : s), z = (float)(l.AlongZ ? s : l.At + ac);
                        on(Part.Leaves, x, z).Box(x - 1.3f, x + 1.3f, Base + roofTop + .15f, Base + roofTop + 1.55f, z - 1.3f, z + 1.3f, true);
                    }
                }

                // Dual rows of glowing ceiling strip lights in both bores.
                foreach (int side in new[] { -1, 1 })
                {
                    double c = side * (half * .5);
                    BoxT(Part.Lamp, c - 1.2, c - .95, clearH - .05f, clearH, t0 + 1.5, t1 - 1.5, true);
                    BoxT(Part.Lamp, c + .95, c + 1.2, clearH - .05f, clearH, t0 + 1.5, t1 - 1.5, true);
                }

                // Yellow/black portal hazard stripes across both entrance lintels.
                foreach (float e in new[] { t0, t1 })
                {
                    int stripes = (int)(half * 2 / 1.4);
                    for (int k = 0; k < stripes; k++)
                    {
                        double a0 = -half + k * 1.4, a1 = Math.Min(half, a0 + 1.4);
                        Part stripe = k % 2 == 0 ? Part.LineYellow : Part.Dark;
                        BoxT(stripe, a0, a1, clearH + .05f, clearH + .42f, e - .12, e + .12, true);
                    }
                }
            }
        }

        // Camera viewpoints for inspecting the mountain arched tunnel and urban twin-bore underpass tunnel.
        public static bool TunnelCamera(int which, out Vector3 eye, out Vector3 aim)
        {
            Lay();
            eye = aim = Vector3.zero;
            if (which == 0)
            {
                var w = FindOuterTunnelWay(outerTunnelSpecs[0]);
                if (w == null) return false;
                eye = OuterAt(w, outerTunnelSpecs[0].From - 36, 0, 2.8f);
                aim = OuterAt(w, outerTunnelSpecs[0].From + 18, 0, 3.6f);
                return true;
            }
            if (cityTunnels.Count == 0) return false;
            var ct = cityTunnels[0];
            var l = ct.Link;
            bool high = which == 1;
            double eDist = high ? 34 : 26;
            double eY = Base + (high ? 11.5 : 2.3);
            double aY = Base + (high ? 3.2 : 2.6);
            if (l.AlongZ)
            {
                eye = new Vector3((float)(l.At + (high ? 5 : 4.2)), (float)eY, (float)(ct.From - eDist));
                aim = new Vector3((float)l.At, (float)aY, (float)(ct.From + 12));
            }
            else
            {
                eye = new Vector3((float)(ct.From - eDist), (float)eY, (float)(l.At - (high ? 5 : 4.2)));
                aim = new Vector3((float)(ct.From + 12), (float)aY, (float)l.At);
            }
            return true;
        }
    }
}
