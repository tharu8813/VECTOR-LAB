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

        private static Vector3 MountainPt(OuterLand.Way w,OuterTunnelSpec spec,double atS,float x)
        {
            float rOut=(float)w.Half+2.10f;
            const float hWall=2.4f,hCrown=7.6f;
            double t=Math.Sin(Math.PI*(atS-spec.From)/(spec.To-spec.From));
            OuterLand.At(w, atS, x, out double gx, out double gz, out double roadY, out _, out _);
            double ax = Math.Abs(x);
            double groundY = OuterLand.Ground(gx, gz);
            double riseY = OuterLand.Rise(gx, gz);
            // Blend from the real mountain terrain outside back across the arch crown (never dipping into the tunnel bore, and zero sticking-out wing ears at the portals!).
            double bridgeH = Math.Max(groundY, roadY + 11 + 54 * t * t);
            double cover=OuterLand.Smooth(t/.35);
            double edgeBlend=OuterLand.Smooth((56-ax)/22)*cover;
            double h=riseY+(bridgeH-riseY)*edgeBlend;
            if (ax < rOut + .9f)
            {
                double u = Math.Min(1.0, ax / (rOut + .95));
                double archTop = roadY + hWall + (hCrown - hWall) * Math.Sqrt(Math.Max(0, 1 - u * u)) + .85;
                double crest=archTop+.45;
                h=crest+Math.Max(0,bridgeH-crest)*cover;
            }
            return new Vector3((float)gx, (float)h - .12f, (float)gz);
        }

        private const double MountainStep=6;
        private static float[] MountainCuts(float r)=>new[]{-75f,-52,-34,-26,-20,-(r+.8f),-r*.65f,0,r*.65f,r+.8f,20,26,34,52,75};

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
                // Interior cool-white ceiling lanterns (feet placed outside the road verge, reaching inward into the arch).
                for (double s = spec.From + 12; s <= spec.To - 12; s += 18)
                {
                    OuterLand.At(w, s, wallIn + .4, out double x, out double z, out double y, out double dx, out double dz);
                    var inward = new Vector3((float)dz, 0, (float)-dx).normalized;
                    lanterns.Add(new Lantern(new Vector3((float)x, (float)y, (float)z), inward, 6.4f, (float)(w.Half * .65)));
                }
                // MapBuilder splits each quad along p00-p11. Sample those exact
                // triangles for the arch; outside it the adaptive land mesh takes over.
                var cuts=MountainCuts((float)w.Half+2.10f);
                for(double s=spec.From+6;s<spec.To-6;s+=15)
                {
                    for(double across=-156;across<=156;across+=13)
                    {
                        double at=s+d.Range(-5,5),ac=across+d.Range(-5,5);
                        if(Math.Abs(ac)<w.Half+6&&(at<spec.From+16||at>spec.To-16))continue;
                        OuterLand.At(w,at,ac,out double x,out double z,out double road,out _,out _);
                        var foot=new Vector3((float)x,(float)OuterLand.Rise(x,z),(float)z);
                        if(Math.Abs(ac)<75)
                        {
                            int i=1;while(cuts[i]<ac)i++;
                            double a=spec.From+Math.Floor((at-spec.From)/MountainStep)*MountainStep;
                            double b=Math.Min(spec.To,a+MountainStep);
                            float u=(float)((at-a)/(b-a)),v=(float)((ac-cuts[i-1])/(cuts[i]-cuts[i-1]));
                            var p00=MountainPt(w,spec,a,cuts[i-1]);var p11=MountainPt(w,spec,b,cuts[i]);
                            var third=u>v?MountainPt(w,spec,b,cuts[i-1]):MountainPt(w,spec,a,cuts[i]);
                            var surface=p00*(1-Math.Max(u,v))+p11*Math.Min(u,v)+third*Math.Abs(u-v);
                            if(Math.Abs(ac)<w.Half+2.9||surface.y>foot.y)foot=surface;
                        }
                        if(foot.y-road<5)continue;
                        foot.y-=.55f;
                        // Use the same distance-dependent meshes as the woodland.
                        trees.Add(new Tree(foot,d.Range(6.5f,TallestTree)/TreeGrowth));
                    }
                }
            }
        }

        private static void DrawOuterTunnels(OuterBuild on)
        {
            if (!OuterLand.Here) return;
            const int arcCuts = 12;
            const double step = MountainStep;
            foreach (var spec in outerTunnelSpecs)
            {
                var w = FindOuterTunnelWay(spec);
                if (w == null) continue;
                float rIn = (float)w.Half + 1.15f;
                float rOut = rIn + 0.95f;
                var xs=MountainCuts((float)w.Half+2.10f);
                Vector3 RidgeNormal(double s,float across)
                {
                    var along=MountainPt(w,spec,Math.Min(spec.To,s+2),across)-MountainPt(w,spec,Math.Max(spec.From,s-2),across);
                    var side=MountainPt(w,spec,s,across+1)-MountainPt(w,spec,s,across-1);
                    var n=Vector3.Cross(along,side).normalized;
                    return n.y<0?-n:n;
                }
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

                    // Raised side walkways, delineator reflectors, & lower tiled concrete side walls with expansion joints.
                    bool joint = ((int)Math.Round((s - spec.From) / step)) % 2 == 0;
                    // Matte dry tunnel road overlay (never gets rain puddles or blinding sun glare) + crisp lane markings.
                    float roadW = (float)w.Half + .26f;
                    on.On(Part.Dark, See.Wide, (float)mx, (float)mz).Quad(BasePt(s, -roadW, .022), BasePt(e, -roadW, .022), BasePt(e, roadW, .022), BasePt(s, roadW, .022), Vector3.up);
                    var yc = on.On(Part.LineYellow, See.Middle, (float)mx, (float)mz);
                    float spacing=w.Lanes>1?.36f:.1f,paint=w.Lanes>1?.07f:.05f;
                    foreach (float o in new[] { -spacing, spacing })
                        yc.Quad(BasePt(s, o - paint, .034), BasePt(e, o - paint, .034), BasePt(e, o + paint, .034), BasePt(s, o + paint, .034), Vector3.up);
                    var wc = on.On(Part.LineWhite, See.Middle, (float)mx, (float)mz);
                    foreach (int side in new[] { -1, 1 })
                    {
                        float edgeX = side * ((float)w.Half - .12f);
                        wc.Quad(BasePt(s, edgeX - .06f, .034), BasePt(e, edgeX - .06f, .034), BasePt(e, edgeX + .06f, .034), BasePt(s, edgeX + .06f, .034), Vector3.up);
                        if (joint && w.Lanes > 1)
                        {
                            float divX = side * (float)w.Lane;
                            wc.Quad(BasePt(s + 1.0, divX - .05f, .034), BasePt(Math.Min(e, s + 4.2), divX - .05f, .034), BasePt(Math.Min(e, s + 4.2), divX + .05f, .034), BasePt(s + 1.0, divX + .05f, .034), Vector3.up);
                        }
                    }
                    foreach (int side in new[] { -1, 1 })
                    {
                        float c0 = side * ((float)w.Half + .25f), c1 = side * rIn, cOut = side * rOut;
                        var curb = on.On(Part.Curb, See.Middle, (float)mx, (float)mz);
                        curb.Quad(BasePt(s, c0, 0), BasePt(e, c0, 0), BasePt(e, c0, .42), BasePt(s, c0, .42), -right * side);
                        curb.Quad(BasePt(s, c0, .42), BasePt(e, c0, .42), BasePt(e, c1, .42), BasePt(s, c1, .42), Vector3.up);
                        // Bright lower ceramic tile wall + dark trim wainscot rail at 2.4m.
                        var wall = on.On(Part.White, See.Wide, (float)mx, (float)mz);
                        wall.Quad(BasePt(s, c1, .42), BasePt(e, c1, .42), BasePt(e, c1, hWall), BasePt(s, c1, hWall), -right * side);
                        var trim = on.On(Part.Dark, See.Middle, (float)mx, (float)mz);
                        trim.Quad(BasePt(s, c1 - side * .03f, hWall - .12), BasePt(e, c1 - side * .03f, hWall - .12), BasePt(e, c1 - side * .03f, hWall + .06), BasePt(s, c1 - side * .03f, hWall + .06), -right * side);
                        // Yellow safety delineator strip along curb edge every 12m.
                        if (joint)
                        {
                            var refl = on.On(Part.LineYellow, See.Middle, (float)mx, (float)mz);
                            refl.Quad(BasePt(s + 2.4, c0 - side * .02f, .22), BasePt(s + 3.2, c0 - side * .02f, .22), BasePt(s + 3.2, c0 - side * .02f, .36), BasePt(s + 2.4, c0 - side * .02f, .36), -right * side);
                        }
                        on.On(Part.Wall, See.Wide, (float)mx, (float)mz).Quad(BasePt(s, cOut, -1.2), BasePt(s, cOut, hWall), BasePt(e, cOut, hWall), BasePt(e, cOut, -1.2), right * side);
                    }

                    // Jet ventilation fans (제트팬) mounted in pairs under the arch ceiling every 54m.
                    int segIdx = (int)Math.Round((s - spec.From) / step);
                    if (segIdx > 3 && segIdx % 9 == 0 && e < spec.To - 18)
                    {
                        foreach (int side in new[] { -1, 1 })
                        {
                            var f0 = BasePt(s + 1.0, side * 2.8, hCrown - 1.25);
                            var f1 = BasePt(s + 4.4, side * 2.8, hCrown - 1.25);
                            on.On(Part.Metal, See.Middle, (float)mx, (float)mz).Rod(f0, f1, .52f, .52f, 10);
                            on.On(Part.Dark, See.Middle, (float)mx, (float)mz).Rod(BasePt(s + .92, side * 2.8, hCrown - 1.25), BasePt(s + 1.05, side * 2.8, hCrown - 1.25), .44f, .44f, 10);
                            // Suspension brackets to ceiling.
                            foreach (double fs in new[] { s + 1.8, s + 3.6 })
                                on.On(Part.Metal, See.Middle, (float)mx, (float)mz).Rod(BasePt(fs, side * 2.8, hCrown - .75), BasePt(fs, side * 2.8, hCrown - .05), .07f, .07f, 6);
                        }
                    }

                    // Emergency SOS telephone & fire hydrant cabinets (비상전화/소화전) every 48m along the right wall.
                    if (segIdx > 2 && segIdx % 8 == 0 && e < spec.To - 14)
                    {
                        foreach (int side in new[] { -1, 1 })
                        {
                            double cw = side * (rIn - .06);
                            var red = on.On(Part.Red, See.Middle, (float)mx, (float)mz);
                            red.Quad(BasePt(s + 1.5, cw, .65), BasePt(s + 2.8, cw, .65), BasePt(s + 2.8, cw, 2.05), BasePt(s + 1.5, cw, 2.05), -right * side);
                            var glow = on.On(Part.Lamp, See.Middle, (float)mx, (float)mz);
                            glow.Quad(BasePt(s + 1.7, cw - side * .02, 2.10), BasePt(s + 2.6, cw - side * .02, 2.10), BasePt(s + 2.6, cw - side * .02, 2.32), BasePt(s + 1.7, cw - side * .02, 2.32), -right * side);
                        }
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

                    var hill = on.On(Part.Forest, See.Wide, (float)mx, (float)mz);
                    for (int i = 0; i < xs.Length - 1; i++)
                    {
                        float x0 = xs[i], x1 = xs[i + 1];
                        var p00 = MountainPt(w,spec,s,x0);
                        var p01 = MountainPt(w,spec,s,x1);
                        var p10 = MountainPt(w,spec,e,x0);
                        var p11 = MountainPt(w,spec,e,x1);
                        hill.Smooth(p00,p10,p11,p01,RidgeNormal(s,x0),RidgeNormal(e,x0),RidgeNormal(e,x1),RidgeNormal(s,x1));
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
                    // Stone masonry wing walls (Part.Ashlar) with concrete coping anchoring the arch portal cleanly into the mountainside.
                    var stone = on.On(Part.Ashlar, See.Wide, (float)px, (float)pz);
                    var cope = on.On(Part.Curb, See.Middle, (float)px, (float)pz);
                    foreach (int side in new[] { -1, 1 })
                    {
                        double aIn = side * (rOut + .25), aOut = side * (rOut + 8.5);
                        var p0 = BasePt(ps, aIn, -.6); var p1 = BasePt(ps + dir * 2.8, aOut, -.6);
                        var p2 = BasePt(ps + dir * 2.8, aOut, 2.6); var p3 = BasePt(ps, aIn, 6.0);
                        if ((dir > 0) == (side > 0)) stone.Quad(p0, p1, p2, p3, faceN);
                        else stone.Quad(p0, p3, p2, p1, faceN);
                        // Top coping cap on the stone wing wall.
                        cope.Quad(p3, p2, BasePt(ps + dir * 2.4, aOut, 2.6), BasePt(ps - dir * .5, aIn, 6.0), Vector3.up);
                    }
                    // Overhead lane-control signal heads (LCS) mounted at the portal arch lintel.
                    foreach (int side in new[] { -1, 1 })
                    {
                        double lx = side * (w.Lane * .5);
                        var box = on.On(Part.SignalBox, See.Middle, (float)px, (float)pz);
                        var b00 = BasePt(ps + dir * .18, lx - .42, hCrown - .95); var b01 = BasePt(ps + dir * .18, lx + .42, hCrown - .95);
                        var b11 = BasePt(ps + dir * .18, lx + .42, hCrown - .22); var b10 = BasePt(ps + dir * .18, lx - .42, hCrown - .22);
                        if (dir > 0) box.Quad(b00, b01, b11, b10, faceN); else box.Quad(b00, b10, b11, b01, faceN);
                        var sig = on.On(Part.Lamp, See.Middle, (float)px, (float)pz);
                        var l00 = BasePt(ps + dir * .22, lx - .22, hCrown - .78); var l01 = BasePt(ps + dir * .22, lx + .22, hCrown - .78);
                        var l11 = BasePt(ps + dir * .22, lx + .22, hCrown - .38); var l10 = BasePt(ps + dir * .22, lx - .22, hCrown - .38);
                        if (dir > 0) sig.Quad(l00, l01, l11, l10, faceN); else sig.Quad(l00, l10, l11, l01, faceN);
                    }
                    // Pre-tunnel approach gantry 28 m before each portal: Korean blue tunnel notice board, amber caution beacons & speed/headlight signs.
                    double gs = ps + dir * 28.0;
                    if (gs > 12 && gs < w.Length - 12)
                    {
                        OuterLand.At(w, gs, 0, out double gx, out double gz, out _, out _, out _);
                        double postOff = w.Half + 2.2;
                        var metal = on.On(Part.Metal, See.Middle, (float)gx, (float)gz);
                        foreach (int side in new[] { -1, 1 })
                        {
                            metal.Rod(BasePt(gs, side * postOff, -.4), BasePt(gs, side * postOff, 6.8), .22f, .18f, 8);
                            // Roadside speed limit & headlight-on circular/rectangular warning sign on each approach shoulder.
                            var post = BasePt(gs + dir * 10, side * (w.Half + 1.5), 0);
                            metal.Rod(post - Vector3.up * .3f, post + Vector3.up * 3.1f, .06f, .06f, 6);
                            var redRing = on.On(Part.Red, See.Middle, (float)gx, (float)gz);
                            var r0 = BasePt(gs + dir * 10.05, side * (w.Half + 1.5) - .38, 2.35);
                            var r1 = BasePt(gs + dir * 10.05, side * (w.Half + 1.5) + .38, 2.35);
                            var r2 = BasePt(gs + dir * 10.05, side * (w.Half + 1.5) + .38, 3.10);
                            var r3 = BasePt(gs + dir * 10.05, side * (w.Half + 1.5) - .38, 3.10);
                            if (dir > 0) redRing.Quad(r0, r1, r2, r3, faceN); else redRing.Quad(r0, r3, r2, r1, faceN);
                        }
                        metal.Rod(BasePt(gs, -postOff, 6.4), BasePt(gs, postOff, 6.4), .16f, .16f, 8);
                        // Blue highway sign board + amber caution beacon lamps on gantry.
                        var gb = on.On(Part.Blue, See.Wide, (float)gx, (float)gz);
                        var gw = on.On(Part.White, See.Wide, (float)gx, (float)gz);
                        var ga = on.On(Part.LineYellow, See.Middle, (float)gx, (float)gz);
                        var f0 = BasePt(gs + dir * .22, -3.4, 5.45); var f1 = BasePt(gs + dir * .22, 3.4, 5.45);
                        var f2 = BasePt(gs + dir * .22, 3.4, 7.15); var f3 = BasePt(gs + dir * .22, -3.4, 7.15);
                        if (dir > 0) gb.Quad(f0, f1, f2, f3, faceN); else gb.Quad(f0, f3, f2, f1, faceN);
                        var m0 = BasePt(gs + dir * .26, -2.6, 6.25); var m1 = BasePt(gs + dir * .26, 2.6, 6.25);
                        var m2 = BasePt(gs + dir * .26, 2.6, 6.52); var m3 = BasePt(gs + dir * .26, -2.6, 6.52);
                        if (dir > 0) gw.Quad(m0, m1, m2, m3, faceN); else gw.Quad(m0, m3, m2, m1, faceN);
                        foreach (int side in new[] { -1, 1 })
                        {
                            var c0 = BasePt(gs + dir * .24, side * 4.2 - .25, 6.15); var c1 = BasePt(gs + dir * .24, side * 4.2 + .25, 6.15);
                            var c2 = BasePt(gs + dir * .24, side * 4.2 + .25, 6.65); var c3 = BasePt(gs + dir * .24, side * 4.2 - .25, 6.65);
                            if (dir > 0) ga.Quad(c0, c1, c2, c3, faceN); else ga.Quad(c0, c3, c2, c1, faceN);
                        }
                    }
                    // Blue Korean highway tunnel name sign with white border, stylized white Korean-sign text bars, and twin steel struts.
                    double signS = ps + dir * .35;
                    var signBack = on.On(Part.White, See.Wide, (float)px, (float)pz);
                    var signBlue = on.On(Part.Blue, See.Wide, (float)px, (float)pz);
                    float sw = 3.2f, sh0 = hCrown + 1.0f, sh1 = hCrown + 2.45f;
                    var s00 = BasePt(signS, -sw, sh0); var s01 = BasePt(signS, sw, sh0);
                    var s11 = BasePt(signS, sw, sh1); var s10 = BasePt(signS, -sw, sh1);
                    if (dir > 0) { signBlue.Quad(s00, s01, s11, s10, faceN); signBack.Quad(BasePt(signS - dir * .08, -sw - .16, sh0 - .16), BasePt(signS - dir * .08, sw + .16, sh0 - .16), BasePt(signS - dir * .08, sw + .16, sh1 + .16), BasePt(signS - dir * .08, -sw - .16, sh1 + .16), faceN); }
                    else { signBlue.Quad(s00, s10, s11, s01, faceN); signBack.Quad(BasePt(signS - dir * .08, -sw - .16, sh0 - .16), BasePt(signS - dir * .08, -sw - .16, sh1 + .16), BasePt(signS - dir * .08, sw + .16, sh1 + .16), BasePt(signS - dir * .08, sw + .16, sh0 - .16), faceN); }
                    // Crisp white lettering bars on the blue tunnel sign face.
                    double txtS = signS + dir * .03;
                    void SignBar(double a0, double a1, float y0, float y1)
                    {
                        var q0 = BasePt(txtS, a0, y0); var q1 = BasePt(txtS, a1, y0); var q2 = BasePt(txtS, a1, y1); var q3 = BasePt(txtS, a0, y1);
                        if (dir > 0) signBack.Quad(q0, q1, q2, q3, faceN); else signBack.Quad(q0, q3, q2, q1, faceN);
                    }
                    SignBar(-2.2, -1.2, sh0 + .72f, sh0 + .96f); SignBar(-.9, .1, sh0 + .72f, sh0 + .96f);
                    SignBar(.4, 1.4, sh0 + .72f, sh0 + .96f); SignBar(1.6, 2.3, sh0 + .72f, sh0 + .96f);
                    SignBar(-1.6, 1.6, sh0 + .30f, sh0 + .46f);
                    foreach (float sx in new[] { -1.8f, 1.8f })
                        on.On(Part.Metal, See.Middle, (float)px, (float)pz).Rod(BasePt(signS - dir * .12, sx, hCrown + .1f), BasePt(signS - dir * .12, sx, sh0), .09f, .09f, 6);

                    // Prominent vertical yellow/black chevron portal marker posts right beside the road edge (strictly clear of lanes).
                    foreach (int side in new[] { -1, 1 })
                    {
                        double mx0 = side * (w.Half + .45), mx1 = side * (w.Half + .95);
                        if (mx0 > mx1) (mx0, mx1) = (mx1, mx0);
                        for (int b = 0; b < 5; b++)
                        {
                            var col = on.On(b % 2 == 0 ? Part.LineYellow : Part.Dark, See.Middle, (float)px, (float)pz);
                            float y0 = .25f + b * .36f, y1 = y0 + .36f;
                            var q0 = BasePt(ps + dir * .45, mx0, y0); var q1 = BasePt(ps + dir * .45, mx1, y0);
                            var q2 = BasePt(ps + dir * .45, mx1, y1); var q3 = BasePt(ps + dir * .45, mx0, y1);
                            if (dir > 0) col.Quad(q0, q1, q2, q3, faceN); else col.Quad(q0, q3, q2, q1, faceN);
                        }
                    }

                    // Bold yellow-and-black diagonal warning chevron barriers & portal edge markers flanking both approach sides.
                    for (int seg = 0; seg < 8; seg++)
                    {
                        double b0 = ps + dir * (seg * 2.0), b1 = ps + dir * ((seg + 1) * 2.0);
                        Part stripe = seg % 2 == 0 ? Part.LineYellow : Part.Dark;
                        var m = on.On(stripe, See.Middle, (float)px, (float)pz);
                        foreach (int side in new[] { -1, 1 })
                        {
                            double w0 = side * (rIn - .05 + seg * .22), w1 = side * (rIn - .05 + (seg + 1) * .22);
                            m.Quad(BasePt(b0, w0, 0), BasePt(b1, w1, 0), BasePt(b1, w1, 1.55), BasePt(b0, w0, 1.55), new Vector3((float)-dz * side, 0, (float)dx * side));
                            m.Quad(BasePt(b0, w0, 1.55), BasePt(b1, w1, 1.55), BasePt(b1, w1 + side * .45, 1.55), BasePt(b0, w0 + side * .45, 1.55), Vector3.up);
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
                    y = yIn < -1.0 ? -ct.Depth : Base + .10;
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

        public static bool UnderpassSpan(bool alongZ, double middle, double across, out double r0, out double r1)
        {
            r0 = r1 = 0;
            for (int i = 0; i < cityTunnels.Count; i++)
            {
                var ct = cityTunnels[i];
                var l = ct.Link;
                if (l.AlongZ != alongZ) continue;
                if (Math.Abs((middle + across) - l.At) <= ct.Half + .2)
                {
                    r0 = ct.RampFrom - .5;
                    r1 = ct.RampTo + .5;
                    return true;
                }
            }
            return false;
        }

        // True when a vehicle is inside either the 440m Eastern mountain tunnel or a sunken urban underpass bore (auto-headlights!).
        // Signed distance to the nearer portal, in metres. The lateral offset
        // is positive towards the listener's right, even on the return trip.
        internal static double TunnelSound(Vector3 ear,Vector3 right,out double width,out double offset)
        {
            width=offset=0;
            foreach(var ct in cityTunnels)
            {
                var l=ct.Link;
                double side=l.AlongZ?ear.x-l.At:ear.z-l.At;
                double s=l.AlongZ?ear.z:ear.x;
                double depth=Math.Min(s-ct.BoreFrom,ct.BoreTo-s);
                if(depth<=-12||Math.Abs(side)>ct.Half+.5||ear.y>=-.25)continue;
                width=ct.Half;offset=side*(l.AlongZ?right.x:right.z);
                return OuterLand.Smooth((depth+12)/24);
            }
            if(OuterLand.Here&&OuterLand.Find(ear.x,ear.z,out var way,out double at,out double across))
            foreach(var spec in outerTunnelSpecs)
            {
                if(way!=FindOuterTunnelWay(spec)||Math.Abs(across)>way.Half+2)continue;
                double depth=Math.Min(at-spec.From,spec.To-at);
                if(depth<=-15)continue;
                OuterLand.At(way,at,0,out _,out _,out double floor,out double tx,out double tz);
                if(ear.y>floor+8.2)continue;
                width=way.Half+1.15;offset=across*(tx*right.z-tz*right.x);
                return OuterLand.Smooth((depth+15)/35);
            }
            return 0;
        }

        public static bool InTunnel(double x, double z) => InTunnel(x, double.NegativeInfinity, z);

        public static bool InTunnel(double x, double y, double z)
        {
            for (int i = 0; i < cityTunnels.Count; i++)
            {
                var ct = cityTunnels[i];
                var l = ct.Link;
                double ac = l.AlongZ ? x - l.At : z - l.At;
                double s = l.AlongZ ? z : x;
                if (Math.Abs(ac) <= ct.Half + .5 && s >= ct.BoreFrom - 8 && s <= ct.BoreTo + 8 && y < -0.25) return true;
            }
            if (OuterLand.Here && x > 2600 && x < 3300 && Math.Abs(z - OuterLand.GateZ) < 160 && OuterLand.Find(x, z, out var w, out double os, out double left))
            {
                foreach (var spec in outerTunnelSpecs)
                    if (w.Name == spec.WayName && w.Kind == spec.Kind && os >= spec.From - 12 && os <= spec.To + 12 && Math.Abs(left) <= w.Half + 2)
                    {
                        if (!double.IsNegativeInfinity(y))
                        {
                            OuterLand.At(w, os, 0, out _, out _, out double floor, out _, out _);
                            if (y > floor + 8.2) continue;
                        }
                        return true;
                    }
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
                void AddTunnelSolid(double ac0, double ac1, float y0, float y1, double al0, double al1)
                {
                    if (ac0 > ac1) (ac0, ac1) = (ac1, ac0);
                    if (al0 > al1) (al0, al1) = (al1, al0);
                    poles.Add(l.AlongZ
                        ? new StaticBoxContact(new Vector3((float)(l.At + ac0), y0, (float)al0), new Vector3((float)(l.At + ac1), y1, (float)al1))
                        : new StaticBoxContact(new Vector3((float)al0, y0, (float)(l.At + ac0)), new Vector3((float)al1, y1, (float)(l.At + ac1))));
                }
                // Sunken retaining parapet walls outside the road kerb so cars stay cleanly inside the underpass.
                foreach (int side in new[] { -1, 1 })
                {
                    double a=side*(half+.08), b=side*(half+.65);
                    AddTunnelSolid(a,b,-(float)depth-.5f,Base,r0,r1);
                    AddTunnelSolid(a,b,Base,Base+1.4f,r0,b0);
                    AddTunnelSolid(a,b,Base,Base+1.4f,b1,r1);
                }
                foreach(double end in new[]{b0+.65,b1-.65})
                    AddTunnelSolid(-half-.5,half+.5,Base,Base+1.25f,end-.16,end+.16);
                // Central concrete median & pillars inside the twin-bore underpass so vehicles cannot pass through them.
                AddTunnelSolid(-.20, .20, -(float)depth - .5f, Base, b0 - 4, b1 + 4);
                // Approach height-limit gantry support posts aligned with visual gantry at r0 - 3.8 / r1 + 3.8.
                foreach (double endAl in new[] { r0 - 3.8, r1 + 3.8 })
                    foreach (int side in new[] { -1, 1 })
                        AddTunnelSolid(side * (half + .24), side * (half + .56), -.5f, Base + 5.2f, endAl - .20, endAl + .20);
                // Remove any sidewalk trees that would clip into the sunken retaining parapet.
                trees.RemoveAll(t =>
                {
                    double ac = l.AlongZ ? Math.Abs(t.Foot.x - l.At) : Math.Abs(t.Foot.z - l.At);
                    double al = l.AlongZ ? t.Foot.z : t.Foot.x;
                    return ac < half + 3.2 && al > r0 - 4 && al < r1 + 4;
                });
                TunnelParkBays(half,b0,b1,(side,ac,s,index)=>
                {
                    AddTunnelSolid(ac-1.3,ac+1.3,Base+.08f,Base+.55f,s-1.35,s+1.35);
                    AddTunnelSolid(side*2.05,side*2.65,Base+.08f,Base+.92f,s-1,s+1);
                    var root=l.AlongZ?new Vector3((float)(l.At+ac),Base+.51f,(float)s)
                        :new Vector3((float)s,Base+.51f,(float)(l.At+ac));
                    PlantAt(root,4.6f+(index%3)*.65f);
                });
                // Interior ceiling lights inside the sunken underground bores and approach ramps.
                for (double s = r0 + 10; s <= r1 - 10; s += 16)
                {
                    double floorH = Math.Min(0, -(s < b0 ? depth * (s - r0) / Math.Max(1, b0 - r0) : s > b1 ? depth * (r1 - s) / Math.Max(1, r1 - b1) : depth));
                    foreach (int side in new[] { -1, 1 })
                    {
                        double footAc = side * (half + .55);
                        float x = (float)(l.AlongZ ? l.At + footAc : s), z = (float)(l.AlongZ ? s : l.At + footAc);
                        var inward = l.AlongZ ? new Vector3(-side, 0, 0) : new Vector3(0, 0, -side);
                        lanterns.Add(new Lantern(new Vector3(x, (float)floorH, z), inward, (float)depth - .6f, (float)(half * .5)));
                    }
                }
            }
            Register(pickZ);
            Register(pickX);
        }

        // Leave the middle clear for a continuous path between both sidewalks.
        private static void TunnelParkBays(double half,double start,double end,Action<int,double,double,int> place)
        {
            double mid=(start+end)*.5;
            for(int i=0;mid+5+i*8.5<end-3;i++)
                foreach(int direction in new[]{-1,1})foreach(int side in new[]{-1,1})
                    place(side,side*(half*.61),mid+direction*(5+i*8.5),i+(side>0?1:0));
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
                // Covered bore uses matte dry Part.Dark so rain puddles and sun glare never appear inside the tunnel!
                const double step = 3.0;
                var road = on(Part.Road, mx, mz);
                var dryRoad = on(Part.Dark, mx, mz);
                var yLine = on(Part.LineYellow, mx, mz);
                var wLine = on(Part.LineWhite, mx, mz);
                for (double s = r0,e; s < r1 - .01; s = e)
                {
                    e = Math.Min(s<b0?b0:s<b1?b1:r1, s + step);
                    float y0 = RoadY(s), y1 = RoadY(e);
                    var p00 = Pt(-half, s, y0); var p01 = Pt(half, s, y0);
                    var p10 = Pt(-half, e, y1); var p11 = Pt(half, e, y1);
                    var n = Vector3.Cross(p10 - p00, p01 - p00).normalized;
                    if (n.y < 0) n = -n;
                    bool inBore = (s + e) * .5 >= b0 && (s + e) * .5 <= b1;
                    (inBore ? dryRoad : road).Quad(p00, p10, p11, p01, n);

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

                    // Sunken white tiled retaining walls rising from sunken asphalt up to street parapet level + steel/glass safety railing!
                    foreach (int side in new[] { -1, 1 })
                    {
                        double wIn = side * (half + .02), wOut = side * (half + .58);
                        bool deck=s>=b0&&s<b1;
                        float topWall = deck?Base:Base + .82f;
                        var nIn = l.AlongZ ? new Vector3(-side, 0, 0) : new Vector3(0, 0, -side);
                        var wall = on(Part.White, mx, mz);
                        if ((side > 0) == l.AlongZ) wall.Quad(Pt(wIn, s, y0 - .2f), Pt(wIn, e, y1 - .2f), Pt(wIn, e, topWall), Pt(wIn, s, topWall), nIn);
                        else wall.Quad(Pt(wIn, s, y0 - .2f), Pt(wIn, s, topWall), Pt(wIn, e, topWall), Pt(wIn, e, y1 - .2f), nIn);
                        // Reflective yellow lower safety strip along the sunken wall.
                        var strip = on(Part.LineYellow, mx, mz);
                        if ((side > 0) == l.AlongZ) strip.Quad(Pt(wIn - side * .015, s, y0 + .32f), Pt(wIn - side * .015, e, y1 + .32f), Pt(wIn - side * .015, e, y1 + .46f), Pt(wIn - side * .015, s, y0 + .46f), nIn);
                        else strip.Quad(Pt(wIn - side * .015, s, y0 + .32f), Pt(wIn - side * .015, s, y0 + .46f), Pt(wIn - side * .015, e, y1 + .46f), Pt(wIn - side * .015, e, y1 + .32f), nIn);
                        // Concrete parapet cap along street edge + sleek steel/glass pedestrian safety rail on top of the parapet.
                        if(deck)continue;
                        BoxT(Part.Curb, wIn, wOut, Base, topWall, s, e, true);
                        double railAc = side * (half + .30);
                        BoxT(Part.Metal, railAc - .04, railAc + .04, topWall + .52f, topWall + .58f, s, e, true);
                        BoxT(Part.ShopGlass, railAc - .015, railAc + .015, topWall, topWall + .52f, s + .08, e - .08, false);
                        BoxT(Part.Metal, railAc - .04, railAc + .04, topWall, topWall + .56f, s, s + .08, true);
                    }
                }

                // Stormwater drainage trench grates across the bottom of both ramps (at BoreFrom and BoreTo).
                foreach (float drainS in new[] { b0 - .8f, b1 + .8f })
                {
                    BoxT(Part.Dark, -half + .1, half - .1, floorY, floorY + .035f, drainS - .28, drainS + .28, true);
                    for (double ac = -half + .5; ac < half - .4; ac += .9)
                        BoxT(Part.Metal, ac - .05, ac + .05, floorY + .03f, floorY + .042f, drainS - .26, drainS + .26, true);
                }

                // Emergency red fire-hydrant / SOS cabinets inside the sunken underpass bore.
                for (double fs = b0 + 10; fs <= b1 - 10; fs += 22)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        BoxT(Part.Red, side * (half - .04), side * (half + .02), floorY + .6f, floorY + 1.95f, fs - .55, fs + .55, true);
                        BoxT(Part.Lamp, side * (half - .05), side * (half + .01), floorY + 2.0f, floorY + 2.22f, fs - .42, fs + .42, true);
                    }
                }

                // 2. Twin-bore underground central divider wall & columns (strictly on the median at y = floorY .. ceilY).
                BoxT(Part.Curb, -.18, .18, floorY, floorY + .85f, b0 - 4, b1 + 4, true);
                for (double s = b0 + 1.5; s <= b1 - 1.5; s += 7.0)
                    BoxT(Part.White, -.18, .18, floorY + .85f, ceilY, s - .45, s + .45, true);
                BoxT(Part.Curb, -.20, .20, ceilY - .38f, ceilY, b0, b1, true);

                // 3. Flush ground-level underground tunnel roof deck (y = ceilY .. Base) + urban pocket park with walkway, benches & planters!
                BoxT(Part.Dark, -(half + .05), half + .05, ceilY - .06f, ceilY + .06f, b0, b1, true);
                BoxT(Part.Curb, -(half + .58), half + .58, ceilY + .06f, Base + .06f, b0, b1, true);
                BoxT(Part.Grass, -(half - .4), half - .4, Base + .06f, Base + .08f, b0 + .8, b1 - .8, true);
                // Cross-axis plaza and a tree-lined walk. Keep both street entrances level.
                double mid=(b0+b1)*.5;
                BoxT(Part.Plaza,-1.75,1.75,Base+.08f,Base+.10f,b0+.8,b1-.8,true);
                foreach(int side in new[]{-1,1})
                {
                    BoxT(Part.Plaza,side*1.75,side*(half+.6),Base+.06f,Base+.10f,mid-2,mid+2,true);
                    BoxT(Part.Ashlar,side*1.75,side*1.91,Base+.08f,Base+.105f,b0+1,b1-1,true);
                    BoxT(Part.Wood,side*1.91,side*3.05,Base+.08f,Base+.095f,b0+1,mid-2,true);
                    BoxT(Part.Wood,side*1.91,side*3.05,Base+.08f,Base+.095f,mid+2,b1-1,true);
                }
                foreach(double end in new[]{b0+.65,b1-.65})
                {
                    BoxT(Part.Ashlar,-half-.5,half+.5,Base+.06f,Base+.48f,end-.16,end+.16,true);
                    BoxT(Part.ShopGlass,-half-.5,half+.5,Base+.48f,Base+1.2f,end-.025,end+.025,true);
                    BoxT(Part.Metal,-half-.5,half+.5,Base+1.2f,Base+1.25f,end-.06,end+.06,true);
                    for(double a=-half;a<=half;a+=1.8)
                        BoxT(Part.Metal,a-.035,a+.035,Base+.48f,Base+1.2f,end-.05,end+.05,true);
                }
                TunnelParkBays(half,ct.BoreFrom,ct.BoreTo,(side,ac,s,index)=>
                {
                    BoxT(Part.Ashlar,ac-1.3,ac+1.3,Base+.08f,Base+.55f,s-1.35,s+1.35,true);
                    BoxT(Part.Soil,ac-1.16,ac+1.16,Base+.54f,Base+.56f,s-1.21,s+1.21,true);
                    foreach(int corner in new[]{-1,1})
                    {
                        double shrub=ac+corner*.76;
                        BoxT(Part.Leaves,shrub-.34,shrub+.34,Base+.55f,Base+.89f,s-.92,s+.92,true);
                    }
                    double seat=side*2.35;
                    for(int j=-2;j<=2;j++)
                        BoxT(Part.Wood,seat+j*.115-.05,seat+j*.115+.05,Base+.48f,Base+.55f,s-1,s+1,true);
                    for(int j=0;j<3;j++)
                        BoxT(Part.Wood,seat+side*.23,seat+side*.29,Base+.6f+j*.115f,Base+.69f+j*.115f,s-1,s+1,true);
                    foreach(double leg in new[]{s-.78,s+.78})
                    {
                        BoxT(Part.Metal,seat-.24,seat+.24,Base+.09f,Base+.48f,leg-.045,leg+.045,true);
                        BoxT(Part.Metal,seat+side*.21,seat+side*.26,Base+.48f,Base+.9f,leg-.04,leg+.04,true);
                    }
                    BoxT(Part.Lamp,seat-side*.21,seat-side*.24,Base+.41f,Base+.48f,s-.73,s+.73,true);
                });
                // 4. Dual rows of glowing ceiling strip lights in both underground bores.
                foreach (int side in new[] { -1, 1 })
                {
                    double c = side * (half * .5);
                    BoxT(Part.Lamp, c - 1.2, c - .95, ceilY - .12f, ceilY - .05f, b0 + 1.2, b1 - 1.2, true);
                    BoxT(Part.Lamp, c + .95, c + 1.2, ceilY - .12f, ceilY - .05f, b0 + 1.2, b1 - 1.2, true);
                }

                // 5. Flush yellow/black portal hazard stripes + height-limit warning plate + sloped parapet end-tapers at ramp entries!
                foreach (float e in new[] { b0, b1 })
                {
                    int stripes = Math.Max(4, (int)Math.Round(half * 2 / 1.4));
                    double sw_ = half * 2 / stripes;
                    for (int k = 0; k < stripes; k++)
                    {
                        double a0 = -half + k * sw_, a1 = a0 + sw_;
                        Part stripe = k % 2 == 0 ? Part.LineYellow : Part.Dark;
                        BoxT(stripe, a0, a1, ceilY - .06f, Base + .32f, e - .14, e + .14, true);
                    }
                    // Red circular height-limit warning plate mounted in the center of the portal lintel.
                    BoxT(Part.White, -.55, .55, ceilY - .02f, Base + .28f, e - .18, e + .18, true);
                    BoxT(Part.Red, -.40, .40, ceilY + .04f, Base + .22f, e - .20, e + .20, true);
                }
                // Sloped concrete parapet nose & reflective yellow end-marker at all 4 ramp entrances.
                foreach (int end in new[] { -1, 1 })
                {
                    float rs = end < 0 ? r0 : r1;
                    foreach (int side in new[] { -1, 1 })
                    {
                        double wIn = side * (half + .02), wOut = side * (half + .58);
                        BoxT(Part.Curb, wIn, wOut, Base, Base + .42f, rs, rs + end * 1.4, true);
                        BoxT(Part.LineYellow, side * (half + .12), side * (half + .48), Base + .42f, Base + .88f, rs + end * .2, rs + end * .48, true);
                    }
                    // Korean yellow-and-black striped height-limit (4.5 m) gantry bar before each urban underpass ramp.
                    double gs = rs + end * 3.8;
                    foreach (int side in new[] { -1, 1 })
                        BoxT(Part.Metal, side * (half + .26), side * (half + .52), Base, Base + 5.15f, gs - .14, gs + .14, true);
                    BoxT(Part.Dark, -(half + .48), half + .48, Base + 4.78f, Base + 5.16f, gs - .12, gs + .12, true);
                    for (int k = 0; k < 8; k++)
                    {
                        double x0 = -half + k * (half * 2.0 / 8.0), x1 = x0 + half / 8.0;
                        BoxT(Part.LineYellow, x0, x1, Base + 4.76f, Base + 5.18f, gs - .15, gs + .15, true);
                    }
                    BoxT(Part.Blue, -2.4, 2.4, Base + 5.20f, Base + 6.05f, gs - .12, gs + .12, true);
                    BoxT(Part.White, -1.7, 1.7, Base + 5.55f, Base + 5.75f, gs - .15, gs + .15, true);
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
