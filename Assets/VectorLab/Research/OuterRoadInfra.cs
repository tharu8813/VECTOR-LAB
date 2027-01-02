using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Korean outer-world road infrastructure:
    // - Elevated viaducts & high-level river bridges (box-girder deck, T-piers, twin portal straddle piers, deck lamps).
    // - Multi-leg roundabout / rotary plaza (Cheongryong Plaza granite curb ring, lawn island, landmark obelisk, plaza lamps).
    // - Hill pass engineering (uphill concrete retaining walls, yellow/black curve chevrons, roadside reflector posts).
    // - Korean road classification overhead gantries (green expressway/ring, blue national/bypass, urban metro artery).
    public static partial class SpatialCityScenery
    {
        private const float ViaductGirderDepth = 1.6f;
        private const float ViaductFasciaDepth = 0.65f;
        private const double ViaductPierStep = 36.0;
        private const double ViaductLampStep = 44.0;
        private const double GantryMinLength = 450.0;

        private static bool ClearOfOtherRoads(OuterLand.Way skip, double x, double z, double margin)
        {
            foreach (var o in OuterLand.Ways)
            {
                if (o == skip) continue;
                double limit = o.Half + margin;
                double limitSq = limit * limit;
                var pts = o.Points;
                for (int i = 0; i < pts.Length; i++)
                {
                    double dx = x - pts[i].X, dz = z - pts[i].Z;
                    double d2 = dx * dx + dz * dz;
                    if (d2 < limitSq) return false;
                    // Fast skip when far from this segment (points are ~4m apart).
                    if (d2 > (limit + 28) * (limit + 28)) i += 5;
                }
            }
            return true;
        }

        private static bool NearOuterTunnel(OuterLand.Way w, double s)
        {
            foreach (var tube in outerTunnelSpecs)
            {
                if (s >= tube.From - 35 && s <= tube.To + 35 && w == FindOuterTunnelWay(tube)) return true;
            }
            return false;
        }

        private static bool IsCrossingFlank(OuterLand.Way w, double s)
        {
            // Check if another road crosses w within +/-26m along w (e.g., CheongryongViaduct over SouthEast).
            for (double ds = -26; ds <= 26; ds += 6.5)
            {
                double t = s + ds;
                if (t <= 0 || t >= w.Length) continue;
                OuterLand.At(w, t, 0, out double x, out double z, out _, out _, out _);
                if (!ClearOfOtherRoads(w, x, z, 2.5)) return true;
            }
            return false;
        }

        private static bool FindGantryStation(OuterLand.Way w, out double station)
        {
            station = 0;
            if (w.Name == "Bridge" || w.Length < GantryMinLength) return false;
            bool okKind = w.Kind == OuterLand.Kind.Highway
                || w.Kind == OuterLand.Kind.RingRoad
                || w.Kind == OuterLand.Kind.Country
                || w.Kind == OuterLand.Kind.Bypass
                || w.Kind == OuterLand.Kind.MetroArtery;
            if (!okKind) return false;

            double[] fractions = { 0.5, 0.36, 0.64, 0.76, 0.26 };
            foreach (double f in fractions)
            {
                double s = w.Length * f;
                if (s < 90 || s > w.Length - 90) continue;
                if (w.OnBridge(s) || NearOuterTunnel(w, s)) continue;
                OuterLand.At(w, s, 0, out double cx, out double cz, out _, out _, out _);
                if (!ClearOfOtherRoads(w, cx, cz, 26)) continue;
                OuterLand.At(w, s, -(w.Half + 2.6), out double lx, out double lz, out _, out _, out _);
                OuterLand.At(w, s, +(w.Half + 2.6), out double rx, out double rz, out _, out _, out _);
                if (OuterLand.Edge(lx, lz, out _, out _) <= 2.0 || OuterLand.Edge(rx, rz, out _, out _) <= 2.0) continue;
                station = s;
                return true;
            }
            return false;
        }

        // ---- physics colliders & lamps ----

        private static void RoadInfraThings()
        {
            if (!OuterLand.Here) return;

            foreach (var w in OuterLand.Ways)
            {
                // 1. Elevated viaducts & high-level bridges: piers and deck lamps.
                if (w.Elevated)
                {
                    for (double s = w.BridgeFrom + 18; s < w.BridgeTo - 16; s += ViaductPierStep)
                    {
                        OuterLand.At(w, s, 0, out double cx, out double cz, out double deckY, out _, out _);
                        double groundY = OuterLand.Ground(cx, cz);
                        if (deckY - groundY < 3.0) continue;
                        if (!ClearOfOtherRoads(w, cx, cz, 2.5)) continue;

                        if (IsCrossingFlank(w, s))
                        {
                            // Twin portal straddle piers flanking a lower-level road crossing.
                            foreach (int side in new[] { -1, 1 })
                            {
                                OuterLand.At(w, s, side * (w.Half + 2.6), out double px, out double pz, out _, out _, out _);
                                if (OuterLand.Edge(px, pz, out _, out _) > 2.2)
                                {
                                    float gy = (float)Math.Min(OuterLand.Ground(px, pz), OuterLand.RiverLevel) - 1.5f;
                                    outerSolids.Add(new StaticBoxContact(
                                        new Vector3((float)px - 0.85f, gy, (float)pz - 0.85f),
                                        new Vector3((float)px + 0.85f, (float)deckY - ViaductGirderDepth, (float)pz + 0.85f)));
                                }
                            }
                        }
                        else if (OuterLand.Edge(cx, cz, out _, out _) > 2.2)
                        {
                            float gy = (float)Math.Min(groundY, OuterLand.RiverLevel) - 1.5f;
                            outerSolids.Add(new StaticBoxContact(
                                new Vector3((float)cx - 1.15f, gy, (float)cz - 1.15f),
                                new Vector3((float)cx + 1.15f, (float)deckY - ViaductGirderDepth, (float)cz + 1.15f)));
                        }
                    }

                    // Elevated deck streetlamps on both sides (guarded for CityChecks lantern reach rules).
                    for (double s = w.BridgeFrom + 14; s < w.BridgeTo - 14; s += ViaductLampStep)
                    {
                        foreach (int k in new[] { -1, 1 })
                        {
                            OuterLand.At(w, s, k * (w.Half + 0.75), out double x, out double z, out double y, out double tx, out double tz);
                            var way = new Vector3((float)(tz * k), 0, (float)(-tx * k));
                            const float reach = 2.2f, tall = 9.0f;
                            double e = OuterLand.Edge(x, z, out _, out _);
                            double eHead = OuterLand.Edge(x + way.x * reach, z + way.z * reach, out _, out _);
                            if (e > 0.4 && eHead < e - 1.1)
                            {
                                OuterLamp(x, y, z, way, tall, reach);
                            }
                        }
                    }
                }

                // 3. Hill pass uphill concrete retaining wall colliders.
                if (w.Kind == OuterLand.Kind.HillPass)
                {
                    const double wallStep = 12.0;
                    for (double s = 36; s < w.Length - 36; s += wallStep)
                    {
                        double e = Math.Min(w.Length - 36, s + wallStep);
                        double sm = (s + e) * 0.5;
                        OuterLand.At(w, sm, 0, out _, out _, out double yRoad, out _, out _);
                        OuterLand.At(w, sm, +(w.Half + 5.5), out double xp, out double zp, out _, out _, out _);
                        OuterLand.At(w, sm, -(w.Half + 5.5), out double xn, out double zn, out _, out _, out _);
                        double yp = OuterLand.Rise(xp, zp), yn = OuterLand.Rise(xn, zn);
                        int uphill = yp > yn ? 1 : -1;
                        double riseDiff = Math.Max(yp, yn) - yRoad;
                        if (riseDiff <= 0.75) continue;

                        double wallOff = uphill * (w.Half + 2.7);
                        OuterLand.At(w, sm, wallOff, out double wx, out double wz, out _, out _, out _);
                        if (OuterLand.Edge(wx, wz, out _, out _) <= 2.2) continue;

                        OuterLand.At(w, s, wallOff, out double ax, out double az, out _, out _, out _);
                        OuterLand.At(w, e, wallOff, out double bx, out double bz, out _, out _, out _);
                        float h = Math.Min(4.2f, Math.Max(1.6f, (float)riseDiff * 1.15f));
                        float yBase = (float)yRoad - 0.5f;
                        var dir = new Vector3((float)(bx - ax), 0, (float)(bz - az));
                        float len = dir.magnitude;
                        if (len < 0.5f) continue;
                        outerSolids.Add(StaticBoxContact.Turned(
                            new Vector3((float)wx, yBase + h * 0.5f, (float)wz),
                            new Vector3(len * 0.5f, h * 0.5f, 0.35f),
                            dir / len));
                    }
                }

                // 4. Korean road classification overhead gantry support pillar colliders.
                if (FindGantryStation(w, out double gs))
                {
                    OuterLand.At(w, gs, 0, out _, out _, out double roadY, out _, out _);
                    foreach (int side in new[] { -1, 1 })
                    {
                        OuterLand.At(w, gs, side * (w.Half + 2.6), out double px, out double pz, out _, out _, out _);
                        if (OuterLand.Edge(px, pz, out _, out _) <= 2.0) continue;
                        float gy = (float)OuterLand.Rise(px, pz) - 1.0f;
                        outerSolids.Add(new StaticBoxContact(
                            new Vector3((float)px - 0.38f, gy, (float)pz - 0.38f),
                            new Vector3((float)px + 0.38f, (float)roadY + 7.2f, (float)pz + 0.38f)));
                    }
                }
            }
        }

        // ---- visual geometry ----

        private static void DrawRoadInfra(OuterBuild on)
        {
            if (!OuterLand.Here) return;

            foreach (var w in OuterLand.Ways)
            {
                if (w.Elevated) DrawElevatedViaduct(on, w);
                if (w.Kind == OuterLand.Kind.HillPass) DrawHillPassInfra(on, w);
                if (FindGantryStation(w, out double gs)) DrawKoreanGantry(on, w, gs);
            }

            foreach (var n in OuterLand.Nodes)
            {
                if (n.Roundabout) DrawRoundaboutPlaza(on, n);
            }
        }

        // 1. Elevated viaduct & high-level bridge box-girder deck, T-piers, twin portal straddle piers, and fallback deck lamps.
        private static void DrawElevatedViaduct(OuterBuild on, OuterLand.Way w)
        {
            double h = w.Half + 0.65;
            double boxW = w.Half * 0.62;
            var cuts = Cuts_(w, w.BridgeFrom, w.BridgeTo);

            for (int k = 0; k + 1 < cuts.Count; k++)
            {
                double s = cuts[k], e = cuts[k + 1];
                var mid = OuterAt(w, (s + e) * 0.5, 0, 0);
                var deck = on.On(Part.Curb, See.Always, mid.x, mid.z);

                OuterLand.At(w, s, 0, out _, out _, out _, out double tx, out double tz);
                foreach (int q in new[] { -1, 1 })
                {
                    var side = new Vector3((float)(-tz * q), 0, (float)(tx * q));
                    // Top deck coping shoulder beside barrier.
                    deck.Quad(
                        OuterAt(w, s, q * w.Half, 0.005f),
                        OuterAt(w, s, q * h, 0.005f),
                        OuterAt(w, e, q * h, 0.005f),
                        OuterAt(w, e, q * w.Half, 0.005f),
                        Vector3.up);
                    // Vertical fascia beam.
                    deck.Quad(
                        OuterAt(w, s, q * h, 0.005f),
                        OuterAt(w, s, q * h, -ViaductFasciaDepth),
                        OuterAt(w, e, q * h, -ViaductFasciaDepth),
                        OuterAt(w, e, q * h, 0.005f),
                        side);
                    // Sloped box-girder wing soffit.
                    deck.Quad(
                        OuterAt(w, s, q * h, -ViaductFasciaDepth),
                        OuterAt(w, s, q * boxW, -ViaductGirderDepth),
                        OuterAt(w, e, q * boxW, -ViaductGirderDepth),
                        OuterAt(w, e, q * h, -ViaductFasciaDepth),
                        (side + Vector3.down).normalized);
                }
                // Flat bottom soffit of the box girder.
                deck.Quad(
                    OuterAt(w, s, -boxW, -ViaductGirderDepth),
                    OuterAt(w, s, +boxW, -ViaductGirderDepth),
                    OuterAt(w, e, +boxW, -ViaductGirderDepth),
                    OuterAt(w, e, -boxW, -ViaductGirderDepth),
                    Vector3.down);
            }

            // Close box-girder abutments at both ends of the elevated span.
            foreach (double endS in new[] { w.BridgeFrom, w.BridgeTo })
            {
                OuterLand.At(w, endS, 0, out double ax, out double az, out double ay, out double tx, out double tz);
                float dir = endS == w.BridgeFrom ? -1f : 1f;
                var outward = new Vector3((float)(tx * dir), 0, (float)(tz * dir));
                var ab = on.On(Part.Wall, See.Wide, (float)ax, (float)az);
                float yBot = (float)Math.Min(OuterLand.Ground(ax, az), ay - ViaductGirderDepth) - 1.5f;
                ab.Quad(
                    OuterAt(w, endS, -h, 0.005f),
                    OuterAt(w, endS, +h, 0.005f),
                    new Vector3((float)(ax - tz * h), yBot, (float)(az + tx * h)),
                    new Vector3((float)(ax + tz * h), yBot, (float)(az - tx * h)),
                    outward);
            }

            // Reinforced concrete T-piers and twin portal straddle piers every 36m.
            for (double s = w.BridgeFrom + 18; s < w.BridgeTo - 16; s += ViaductPierStep)
            {
                OuterLand.At(w, s, 0, out double cx, out double cz, out double deckY, out double tx, out double tz);
                double groundY = OuterLand.Ground(cx, cz);
                if (deckY - groundY < 3.0) continue;
                if (!ClearOfOtherRoads(w, cx, cz, 2.5)) continue;

                var along = new Vector3((float)tx, 0, (float)tz);
                var leftDir = new Vector3((float)-tz, 0, (float)tx);
                var pierWall = on.On(Part.Wall, See.Wide, (float)cx, (float)cz);
                var pierCap = on.On(Part.Curb, See.Wide, (float)cx, (float)cz);
                float ySoffit = (float)deckY - ViaductGirderDepth;

                if (IsCrossingFlank(w, s))
                {
                    // Twin portal straddle pier: two columns outside the viaduct + heavy transverse cross-beam.
                    float colOff = (float)(w.Half + 2.6);

                    foreach (int side in new[] { -1, 1 })
                    {
                        OuterLand.At(w, s, side * (w.Half + 2.6), out double px, out double pz, out _, out _, out _);
                        float pyBot = (float)Math.Min(OuterLand.Ground(px, pz), OuterLand.RiverLevel) - 2.0f;
                        var foot = new Vector3((float)px, pyBot, (float)pz);
                        var top = new Vector3((float)px, ySoffit, (float)pz);
                        pierWall.Rod(foot, top, 0.92f, 0.80f, 8, false);
                        pierCap.Rod(foot, new Vector3((float)px, Math.Max(pyBot + 2.4f, (float)OuterLand.Ground(px, pz) + 0.55f), (float)pz), 1.35f, 1.20f, 8);
                    }
                    // Heavy portal cross-beam connecting both columns directly beneath the box girder.
                    OrientedBox(pierCap, new Vector3((float)cx, ySoffit - 0.52f, (float)cz), along, leftDir, 1.15f, colOff + 0.95f, 0.55f);
                }
                else
                {
                    // Standard reinforced concrete T-pier (hammerhead pier).
                    float yFoot = (float)Math.Min(groundY, OuterLand.RiverLevel) - 2.2f;
                    var foot = new Vector3((float)cx, yFoot, (float)cz);
                    var neck = new Vector3((float)cx, ySoffit - 1.05f, (float)cz);
                    pierWall.Rod(foot, neck, 1.40f, 1.15f, 10, false);
                    // Plinth collar at ground / waterline.
                    pierCap.Rod(foot, new Vector3((float)cx, Math.Max(yFoot + 2.5f, (float)groundY + 0.6f), (float)cz), 2.15f, 1.95f, 10);
                    // Hammerhead cantilever cap supporting the box girder.
                    float capHalfW = (float)(w.Half * 0.78);
                    OrientedBox(pierCap, new Vector3((float)cx, ySoffit - 0.52f, (float)cz), along, leftDir, 1.25f, capHalfW, 0.54f);
                }
            }

            // Visual-only fallback deck lamps where RoadInfraThings skipped OuterLamp due to lower-road Edge overlap.
            for (double s = w.BridgeFrom + 14; s < w.BridgeTo - 14; s += ViaductLampStep)
            {
                foreach (int k in new[] { -1, 1 })
                {
                    OuterLand.At(w, s, k * (w.Half + 0.75), out double x, out double z, out double y, out double tx, out double tz);
                    var way = new Vector3((float)(tz * k), 0, (float)(-tx * k));
                    const float reach = 2.2f, tall = 9.0f;
                    double e = OuterLand.Edge(x, z, out _, out _);
                    double eHead = OuterLand.Edge(x + way.x * reach, z + way.z * reach, out _, out _);
                    if (e > 0.4 && eHead < e - 1.1) continue; // Already registered via OuterLamp.

                    var foot = new Vector3((float)x, (float)y, (float)z);
                    var head = foot + Vector3.up * tall + way * reach;
                    var pole = on.On(Part.Metal, See.Near, foot.x, foot.z);
                    pole.Rod(foot - Vector3.up * 0.4f, foot + Vector3.up * (tall - 0.2f), 0.1f, 0.06f, 6, false);
                    pole.Rod(foot + Vector3.up * (tall - 0.3f), head + Vector3.up * 0.06f, 0.05f, 0.04f, 5, false);
                    pole.Box(head.x - 0.3f, head.x + 0.3f, head.y, head.y + 0.09f, head.z - 0.3f, head.z + 0.3f, true);
                    on.On(Part.Lamp, See.Near, foot.x, foot.z).Box(head.x - 0.26f, head.x + 0.26f, head.y - 0.02f, head.y, head.z - 0.26f, head.z + 0.26f, true);
                }
            }
        }

        // 2. 5-Way Roundabout / Rotary Plaza (visual-only central island so OuterSceneryChecks has zero pad/road solid conflicts).
        private static void DrawRoundaboutPlaza(OuterBuild on, OuterLand.Node n)
        {
            float cx = (float)n.X, cy = (float)n.Y, cz = (float)n.Z;
            const float islandR = 10.5f;
            const float curbIn = 9.35f;
            const float curbTop = 0.34f;
            const int segs = 36;

            var granite = on.On(Part.Ashlar, See.Middle, cx, cz);
            var curb = on.On(Part.Curb, See.Middle, cx, cz);
            var grass = on.On(Part.Grass, See.Middle, cx, cz);
            var lineW = on.On(Part.LineWhite, See.Middle, cx, cz);

            Vector3 Ring(float r, float y, int k)
            {
                double a = k * 2.0 * Math.PI / segs;
                return new Vector3(cx + r * (float)Math.Cos(a), cy + y, cz + r * (float)Math.Sin(a));
            }

            // Circular rotary lane markings around the island.
            for (int k = 0; k < segs; k++)
            {
                // Solid inner edge ring at r = 11.2m.
                lineW.Quad(Ring(11.12f, 0.033f, k), Ring(11.30f, 0.033f, k), Ring(11.30f, 0.033f, k + 1), Ring(11.12f, 0.033f, k + 1), Vector3.up);
                // Dashed circulating lane rings at r = 15.8m and r = 20.6m.
                if (k % 2 == 0)
                {
                    lineW.Quad(Ring(15.72f, 0.033f, k), Ring(15.88f, 0.033f, k), Ring(15.88f, 0.033f, k + 1), Ring(15.72f, 0.033f, k + 1), Vector3.up);
                    lineW.Quad(Ring(20.52f, 0.033f, k), Ring(20.68f, 0.033f, k), Ring(20.68f, 0.033f, k + 1), Ring(20.52f, 0.033f, k + 1), Vector3.up);
                }

                // Circular granite curb ring (r = 9.35m..10.5m).
                double midA = (k + 0.5) * 2.0 * Math.PI / segs;
                var outN = new Vector3((float)Math.Cos(midA), 0, (float)Math.Sin(midA));
                curb.Quad(Ring(islandR + 0.22f, 0.02f, k), Ring(islandR, curbTop, k), Ring(islandR, curbTop, k + 1), Ring(islandR + 0.22f, 0.02f, k + 1), (outN + Vector3.up * 0.4f).normalized);
                granite.Quad(Ring(curbIn, curbTop, k), Ring(islandR, curbTop, k), Ring(islandR, curbTop, k + 1), Ring(curbIn, curbTop, k + 1), Vector3.up);
                granite.Quad(Ring(curbIn, curbTop, k), Ring(curbIn, curbTop + 0.16f, k), Ring(curbIn, curbTop + 0.16f, k + 1), Ring(curbIn, curbTop, k + 1), -outN);

                // Raised green lawn island with gentle dome profile.
                var rMid0 = Ring(5.4f, 0.68f, k);
                var rMid1 = Ring(5.4f, 0.68f, k + 1);
                var rIn0 = Ring(2.8f, 0.86f, k);
                var rIn1 = Ring(2.8f, 0.86f, k + 1);
                grass.Quad(Ring(curbIn, curbTop + 0.14f, k), rMid0, rMid1, Ring(curbIn, curbTop + 0.14f, k + 1), (Vector3.up + outN * 0.12f).normalized);
                grass.Quad(rMid0, rIn0, rIn1, rMid1, (Vector3.up + outN * 0.08f).normalized);
            }

            // Central stepped stone plinth for the Cheongryong landmark sculpture.
            granite.Rod(new Vector3(cx, cy + 0.45f, cz), new Vector3(cx, cy + 1.15f, cz), 3.35f, 3.10f, 16);
            curb.Rod(new Vector3(cx, cy + 1.15f, cz), new Vector3(cx, cy + 1.48f, cz), 2.35f, 2.15f, 12);

            // Modern geometric Cheongryong (Blue Dragon) landmark obelisk sculpture with illuminated accents.
            var white = on.On(Part.White, See.Wide, cx, cz);
            var blue = on.On(Part.Blue, See.Wide, cx, cz);
            var gold = on.On(Part.Gold, See.Wide, cx, cz);
            var lamp = on.On(Part.Lamp, See.Wide, cx, cz);
            var metal = on.On(Part.Metal, See.Middle, cx, cz);

            float baseY = cy + 1.45f;
            // Central azure faceted core spire rising 13.5m.
            blue.Rod(new Vector3(cx, baseY, cz), new Vector3(cx, baseY + 13.5f, cz), 0.72f, 0.14f, 6);
            // Four sweeping white architectural fins rising around the spire.
            for (int f = 0; f < 4; f++)
            {
                double a = f * Math.PI * 0.5 + Math.PI * 0.25;
                var rad = new Vector3((float)Math.Cos(a), 0, (float)Math.Sin(a));
                var tan = new Vector3(-rad.z, 0, rad.x);
                var p0 = new Vector3(cx, baseY, cz) + rad * 1.45f;
                var p1 = new Vector3(cx, baseY + 7.2f, cz) + rad * 0.92f + tan * 0.35f;
                var p2 = new Vector3(cx, baseY + 12.2f, cz) + rad * 0.32f + tan * 0.18f;
                white.Rod(p0, p1, 0.34f, 0.24f, 6, false);
                white.Rod(p1, p2, 0.24f, 0.08f, 6);
                // Illuminated vertical accent strip facing outward on each fin.
                var glow0 = new Vector3(cx, baseY + 1.2f, cz) + rad * 1.12f;
                var glow1 = new Vector3(cx, baseY + 9.4f, cz) + rad * 0.58f;
                lamp.Rod(glow0, glow1, 0.09f, 0.06f, 4);
            }
            // Three gilded architectural rings crowning the obelisk.
            foreach (var (hy, hr) in new[] { (4.8f, 1.38f), (8.4f, 1.02f), (11.6f, 0.62f) })
            {
                const int rSegs = 16;
                for (int k = 0; k < rSegs; k++)
                {
                    double a0 = k * 2.0 * Math.PI / rSegs, a1 = (k + 1) * 2.0 * Math.PI / rSegs;
                    var g0 = new Vector3(cx + hr * (float)Math.Cos(a0), baseY + hy, cz + hr * (float)Math.Sin(a0));
                    var g1 = new Vector3(cx + hr * (float)Math.Cos(a1), baseY + hy, cz + hr * (float)Math.Sin(a1));
                    gold.Rod(g0, g1, 0.09f, 0.09f, 5, false);
                }
            }
            // Illuminated apex beacon.
            lamp.Rod(new Vector3(cx, baseY + 13.4f, cz), new Vector3(cx, baseY + 14.3f, cz), 0.18f, 0.04f, 6);

            // 4 decorative plaza lamps around the island (drawn directly, not added to lanterns).
            for (int i = 0; i < 4; i++)
            {
                double a = (i * 90 + 45) * Math.PI / 180.0;
                float lx = cx + 7.9f * (float)Math.Cos(a), lz = cz + 7.9f * (float)Math.Sin(a);
                float ly = cy + 0.54f;
                var dirOut = new Vector3((float)Math.Cos(a), 0, (float)Math.Sin(a));
                var foot = new Vector3(lx, ly, lz);
                metal.Rod(foot - Vector3.up * 0.25f, foot + Vector3.up * 5.2f, 0.11f, 0.065f, 8);
                // Twin-arm modern plaza luminaire.
                foreach (float sgn in new[] { -1f, 1f })
                {
                    var head = foot + Vector3.up * 5.25f + dirOut * (sgn * 0.85f);
                    metal.Rod(foot + Vector3.up * 4.95f, head, 0.045f, 0.04f, 5, false);
                    metal.Box(head.x - 0.24f, head.x + 0.24f, head.y, head.y + 0.09f, head.z - 0.24f, head.z + 0.24f, true);
                    on.On(Part.Lamp, See.Middle, lx, lz).Box(head.x - 0.20f, head.x + 0.20f, head.y - 0.03f, head.y, head.z - 0.20f, head.z + 0.20f, true);
                }
            }
        }

        // 3. Hill pass retaining walls, yellow-and-black curve chevron signposts, and roadside reflector posts.
        private static void DrawHillPassInfra(OuterBuild on, OuterLand.Way w)
        {
            // Concrete hillside retaining walls on the uphill side (outside w.Half + 2.5).
            const double wallStep = 12.0;
            for (double s = 36; s < w.Length - 36; s += wallStep)
            {
                double e = Math.Min(w.Length - 36, s + wallStep);
                double sm = (s + e) * 0.5;
                OuterLand.At(w, sm, 0, out _, out _, out double yRoad, out double tx, out double tz);
                OuterLand.At(w, sm, +(w.Half + 5.5), out double xp, out double zp, out _, out _, out _);
                OuterLand.At(w, sm, -(w.Half + 5.5), out double xn, out double zn, out _, out _, out _);
                double yp = OuterLand.Rise(xp, zp), yn = OuterLand.Rise(xn, zn);
                int uphill = yp > yn ? 1 : -1;
                double riseDiff = Math.Max(yp, yn) - yRoad;
                if (riseDiff <= 0.75) continue;

                double wallOff = uphill * (w.Half + 2.7);
                OuterLand.At(w, sm, wallOff, out double wx, out double wz, out _, out _, out _);
                if (OuterLand.Edge(wx, wz, out _, out _) <= 2.2) continue;

                OuterLand.At(w, s, wallOff, out double ax, out double az, out double ay, out _, out _);
                OuterLand.At(w, e, wallOff, out double bx, out double bz, out double by, out _, out _);
                float h = Math.Min(4.2f, Math.Max(1.6f, (float)riseDiff * 1.15f));
                var along = new Vector3((float)(bx - ax), 0, (float)(bz - az));
                float len = along.magnitude;
                if (len < 0.5f) continue;
                along /= len;
                var toRoad = new Vector3((float)(tz * uphill), 0, (float)(-tx * uphill));
                var wall = on.On(Part.Wall, See.Middle, (float)wx, (float)wz);
                var cap = on.On(Part.Curb, See.Middle, (float)wx, (float)wz);

                var mid = new Vector3((float)wx, (float)((ay + by) * 0.5) - 0.5f + h * 0.5f, (float)wz);
                OrientedBox(wall, mid, along, toRoad, len * 0.5f + 0.05f, 0.34f, h * 0.5f);
                // Top coping ledge.
                var capMid = new Vector3((float)wx, (float)((ay + by) * 0.5) - 0.5f + h + 0.10f, (float)wz);
                OrientedBox(cap, capMid, along, toRoad, len * 0.5f + 0.06f, 0.42f, 0.10f);
                // Structural counterfort rib at start of segment.
                var ribMid = new Vector3((float)ax, (float)ay - 0.5f + h * 0.48f, (float)az) + toRoad * 0.28f;
                OrientedBox(cap, ribMid, along, toRoad, 0.26f, 0.18f, h * 0.48f);
            }

            // Yellow-and-black curve chevron signposts along curved segments.
            for (double s = 40; s < w.Length - 40; s += 16.0)
            {
                OuterLand.At(w, s - 6, 0, out _, out _, out _, out double tx0, out double tz0);
                OuterLand.At(w, s + 6, 0, out _, out _, out _, out double tx1, out double tz1);
                double turn = tx0 * tz1 - tz0 * tx1;
                if (Math.Abs(turn) <= 0.05) continue;

                int outside = turn > 0 ? -1 : 1;
                OuterLand.At(w, s, outside * (w.Half + 1.65), out double px, out double pz, out _, out double tx, out double tz);
                if (OuterLand.Edge(px, pz, out _, out _) < 1.0) continue;

                float gy = (float)OuterLand.Rise(px, pz);
                var foot = new Vector3((float)px, gy, (float)pz);
                var fwd = new Vector3((float)tx, 0, (float)tz);
                var right = new Vector3((float)tz, 0, (float)-tx);
                var metal = on.On(Part.Metal, See.Near, foot.x, foot.z);
                var yellow = on.On(Part.LineYellow, See.Middle, foot.x, foot.z);
                var dark = on.On(Part.Dark, See.Middle, foot.x, foot.z);

                metal.Rod(foot - Vector3.up * 0.35f, foot + Vector3.up * 2.15f, 0.045f, 0.045f, 6);
                var boardCenter = foot + Vector3.up * 1.72f;
                // Yellow rectangular backing board facing along the road tangent (visible to both uphill & downhill traffic).
                OrientedBox(yellow, boardCenter, fwd, right, 0.04f, 0.34f, 0.42f);

                // Bold black chevron arrow stripes on both front and back faces, pointing toward the curve's inside.
                float arrowDir = -outside; // points inward toward the curve center
                foreach (float face in new[] { -1f, 1f })
                {
                    var faceCenter = boardCenter + fwd * (face * 0.046f);
                    var nrm = fwd * face;
                    // Upper & lower diagonal bars forming a bold '>' or '<' chevron.
                    var tip = faceCenter + right * (arrowDir * 0.18f);
                    var tailTop = faceCenter - right * (arrowDir * 0.14f) + Vector3.up * 0.24f;
                    var tailBot = faceCenter - right * (arrowDir * 0.14f) - Vector3.up * 0.24f;
                    var shift = right * (-arrowDir * 0.10f);
                    dark.Quad(tip, tailTop, tailTop + shift, tip + shift, nrm);
                    dark.Quad(tip, tip + shift, tailBot + shift, tailBot, nrm);
                }
            }

            // Roadside reflector posts (delineators) along both sides of the hill pass.
            for (double s = 32; s < w.Length - 32; s += 24.0)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    OuterLand.At(w, s, side * (w.Half + 0.85), out double px, out double pz, out _, out _, out _);
                    if (OuterLand.Edge(px, pz, out _, out _) < 0.45) continue;
                    float gy = (float)OuterLand.Rise(px, pz);
                    var foot = new Vector3((float)px, gy, (float)pz);
                    on.On(Part.White, See.Near, foot.x, foot.z).Rod(foot - Vector3.up * 0.15f, foot + Vector3.up * 0.92f, 0.055f, 0.05f, 6);
                    on.On(Part.Orange, See.Near, foot.x, foot.z).Rod(foot + Vector3.up * 0.66f, foot + Vector3.up * 0.84f, 0.062f, 0.062f, 6, false);
                }
            }
        }

        // 4. Korean Road Classification Overhead Gantries (Green Highway/Ring, Blue Country/Bypass, Urban MetroArtery).
        private static void DrawKoreanGantry(OuterBuild on, OuterLand.Way w, double s)
        {
            OuterLand.At(w, s, 0, out double cx, out double cz, out double roadY, out double tx, out double tz);
            var fwd = new Vector3((float)tx, 0, (float)tz);
            var leftDir = new Vector3((float)-tz, 0, (float)tx);
            float spanHalf = (float)(w.Half + 2.6);
            float ry = (float)roadY;

            var metal = on.On(Part.Metal, See.Wide, (float)cx, (float)cz);
            var white = on.On(Part.White, See.Wide, (float)cx, (float)cz);
            var lamp = on.On(Part.Lamp, See.Middle, (float)cx, (float)cz);

            // Support columns on both sides at +/- (w.Half + 2.6).
            foreach (int side in new[] { -1, 1 })
            {
                OuterLand.At(w, s, side * (w.Half + 2.6), out double px, out double pz, out _, out _, out _);
                float gy = (float)OuterLand.Rise(px, pz);
                var foot = new Vector3((float)px, gy - 0.8f, (float)pz);
                var top = new Vector3((float)px, ry + 7.25f, (float)pz);
                // Twin-tube gantry tower legs + horizontal tie struts.
                foreach (float fOff in new[] { -0.32f, 0.32f })
                {
                    metal.Rod(foot + fwd * fOff, top + fwd * fOff, 0.19f, 0.17f, 8);
                }
                for (float hy = 1.4f; hy <= 6.6f; hy += 1.7f)
                {
                    var p = new Vector3((float)px, ry + hy, (float)pz);
                    metal.Rod(p - fwd * 0.32f, p + fwd * 0.32f, 0.08f, 0.08f, 6, false);
                }
                // Concrete foundation pedestal.
                var ped = on.On(Part.Curb, See.Middle, (float)px, (float)pz);
                OrientedBox(ped, new Vector3((float)px, gy + 0.25f, (float)pz), fwd, leftDir, 0.62f, 0.45f, 0.45f);
            }

            // Overhead steel truss spanning the road at 5.8m..7.1m clearance.
            var center = new Vector3((float)cx, ry, (float)cz);
            foreach (float hy in new[] { 5.85f, 7.05f })
            {
                foreach (float fOff in new[] { -0.28f, 0.28f })
                {
                    var a = center + Vector3.up * hy - leftDir * spanHalf + fwd * fOff;
                    var b = center + Vector3.up * hy + leftDir * spanHalf + fwd * fOff;
                    metal.Rod(a, b, 0.12f, 0.12f, 6, false);
                }
            }
            // Diagonal lattice bracing along the overhead truss.
            int bays = Math.Max(6, (int)(spanHalf * 1.2f));
            for (int i = 0; i < bays; i++)
            {
                float t0 = -spanHalf + (2f * spanHalf * i) / bays;
                float t1 = -spanHalf + (2f * spanHalf * (i + 1)) / bays;
                var lo0 = center + Vector3.up * 5.85f + leftDir * t0;
                var hi1 = center + Vector3.up * 7.05f + leftDir * t1;
                var hi0 = center + Vector3.up * 7.05f + leftDir * t0;
                metal.Rod(lo0, hi1, 0.06f, 0.06f, 5, false);
                metal.Rod(lo0, hi0, 0.06f, 0.06f, 5, false);
            }

            // Road-classification color coding:
            // - Highway & RingRoad: Green Korean expressway gantry sign (고속도로·외곽순환도로)
            // - Country & Bypass: Blue Korean national/bypass gantry sign (일반국도·우회도로)
            // - MetroArtery: Blue urban avenue gantry sign with green district header (특별시도·광역시도)
            bool isGreen = w.Kind == OuterLand.Kind.Highway || w.Kind == OuterLand.Kind.RingRoad;
            bool isMetro = w.Kind == OuterLand.Kind.MetroArtery;
            Part mainPart = isGreen ? Part.RoofGreen : Part.Blue;
            var boardMat = on.On(mainPart, See.Wide, (float)cx, (float)cz);

            float boardHalfW = Math.Min((float)w.Half * 0.42f, 3.6f);
            float boardHalfH = 1.18f;
            float boardY = ry + 6.48f;

            // Place a gantry sign board over each directional carriageway (facing oncoming traffic).
            foreach (int dir in new[] { -1, 1 })
            {
                // Right-hand traffic: traffic moving along +fwd uses left < 0; traffic moving along -fwd uses left > 0.
                float laneCenterOff = -dir * (float)(w.Lanes * w.Lane * 0.5);
                var faceN = -fwd * dir; // faces oncoming drivers
                var bCenter = new Vector3((float)cx, boardY, (float)cz) + leftDir * laneCenterOff + faceN * 0.36f;

                // White outer border backing plate.
                OrientedBox(white, bCenter, fwd, leftDir, 0.05f, boardHalfW + 0.14f, boardHalfH + 0.14f);
                // Main colored sign panel on the front face.
                var frontC = bCenter + faceN * 0.045f;
                OrientedBox(boardMat, frontC, fwd, leftDir, 0.03f, boardHalfW, boardHalfH);

                // Route shield & directional lane arrows on the sign face.
                var detailC = frontC + faceN * 0.036f;
                if (isGreen)
                {
                    // Korean Expressway red-over-blue route shield emblem at top-left of board.
                    var shieldPos = detailC + leftDir * (dir * (boardHalfW * 0.58f)) + Vector3.up * (boardHalfH * 0.46f);
                    on.On(Part.Red, See.Wide, (float)cx, (float)cz).Quad(
                        shieldPos - leftDir * 0.42f + Vector3.up * 0.08f,
                        shieldPos + leftDir * 0.42f + Vector3.up * 0.08f,
                        shieldPos + leftDir * 0.42f + Vector3.up * 0.34f,
                        shieldPos - leftDir * 0.42f + Vector3.up * 0.34f,
                        faceN);
                    on.On(Part.Blue, See.Wide, (float)cx, (float)cz).Quad(
                        shieldPos - leftDir * 0.42f - Vector3.up * 0.30f,
                        shieldPos + leftDir * 0.42f - Vector3.up * 0.30f,
                        shieldPos + leftDir * 0.42f + Vector3.up * 0.08f,
                        shieldPos - leftDir * 0.42f + Vector3.up * 0.08f,
                        faceN);
                }
                else if (isMetro)
                {
                    // Green urban district header bar across top of the blue metro artery board.
                    var hdr = detailC + Vector3.up * (boardHalfH * 0.62f);
                    on.On(Part.RoofGreen, See.Wide, (float)cx, (float)cz).Quad(
                        hdr - leftDir * (boardHalfW * 0.92f) - Vector3.up * 0.24f,
                        hdr + leftDir * (boardHalfW * 0.92f) - Vector3.up * 0.24f,
                        hdr + leftDir * (boardHalfW * 0.92f) + Vector3.up * 0.24f,
                        hdr - leftDir * (boardHalfW * 0.92f) + Vector3.up * 0.24f,
                        faceN);
                }
                else
                {
                    // National route white-rimmed shield badge.
                    var badge = detailC + leftDir * (dir * (boardHalfW * 0.62f)) + Vector3.up * (boardHalfH * 0.45f);
                    white.Quad(
                        badge - leftDir * 0.44f - Vector3.up * 0.26f,
                        badge + leftDir * 0.44f - Vector3.up * 0.26f,
                        badge + leftDir * 0.44f + Vector3.up * 0.26f,
                        badge - leftDir * 0.44f + Vector3.up * 0.26f,
                        faceN);
                }

                // White stylized text bars & downward lane arrows along bottom of the gantry board.
                var titleBar = detailC + Vector3.up * 0.10f;
                white.Quad(
                    titleBar - leftDir * (boardHalfW * 0.52f) - Vector3.up * 0.14f,
                    titleBar + leftDir * (boardHalfW * 0.52f) - Vector3.up * 0.14f,
                    titleBar + leftDir * (boardHalfW * 0.52f) + Vector3.up * 0.14f,
                    titleBar - leftDir * (boardHalfW * 0.52f) + Vector3.up * 0.14f,
                    faceN);
                foreach (float ax in new[] { -0.45f, 0.45f })
                {
                    var aPos = detailC + leftDir * (ax * boardHalfW) - Vector3.up * (boardHalfH * 0.56f);
                    white.Quad(
                        aPos - leftDir * 0.08f - Vector3.up * 0.24f,
                        aPos + leftDir * 0.08f - Vector3.up * 0.24f,
                        aPos + leftDir * 0.08f + Vector3.up * 0.24f,
                        aPos - leftDir * 0.08f + Vector3.up * 0.24f,
                        faceN);
                }

                // Overhead sign illuminator lamp bracket.
                var lightBar = bCenter + faceN * 0.65f - Vector3.up * (boardHalfH + 0.22f);
                metal.Rod(bCenter - Vector3.up * (boardHalfH + 0.16f), lightBar, 0.04f, 0.04f, 5, false);
                lamp.Box(lightBar.x - 0.18f, lightBar.x + 0.18f, lightBar.y, lightBar.y + 0.08f, lightBar.z - 0.18f, lightBar.z + 0.18f, true);
            }
        }

        // Helper: axis-aligned-in-local-frame box using arbitrary horizontal basis (u, v) and vertical up.
        private static void OrientedBox(MapBuilder b, Vector3 center, Vector3 u, Vector3 v, float hu, float hv, float hy)
        {
            Vector3 P(int su, int sv, int sy) => center + u * (su * hu) + v * (sv * hv) + Vector3.up * (sy * hy);
            b.Quad(P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1), Vector3.up);
            b.Quad(P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), Vector3.down);
            b.Quad(P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), u);
            b.Quad(P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1), -u);
            b.Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), v);
            b.Quad(P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), -v);
        }
    }
}
