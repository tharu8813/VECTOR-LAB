using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Korean pedestrian overpasses (보도육교) spanning wide Seoul boulevards and main avenues,
    // complete with curved steel arch ribs, glass/steel railings, sidewalk staircases, and deck lighting.
    public static partial class SpatialCityScenery
    {
        private readonly struct Overpass
        {
            public readonly SpatialCity.Link Link;
            public readonly double Mid, Half;
            public Overpass(SpatialCity.Link link, double mid, double half) { Link = link; Mid = mid; Half = half; }
        }
        private static readonly List<Overpass> overpasses = new List<Overpass>();
        private static readonly List<OverpassLift> overpassLifts = new List<OverpassLift>();

        // Realistic pedestrian overpass elevator modeled after Hansan Tower's TowerLift:
        // call button -> doors open -> walk inside -> select floor -> doors close -> smooth ride -> arrival bell -> doors open.
        public sealed class OverpassLift
        {
            public const double Height = 5.2, Most = 1.65, Push = 0.9, Stays = 6.5;
            public readonly int OverpassIndex, Side;
            public readonly bool AlongZ;
            public readonly double RoadAt, Mid, Half;
            public readonly double Ac0, Ac1, Al0, Al1;
            public readonly Vector3 Center;
            public double Rise { get; private set; }
            public double Speed { get; private set; }
            public double Door { get; private set; }
            public int Goal { get; private set; }
            private bool open;
            private double stays;
            private int next = -1;
            public int Here => Rise <= 0 ? 0 : Rise >= Height ? 1 : -1;
            public bool Moves => Here < 0;
            public bool Passes => Door > .6;
            public bool Came { get; private set; }
            public bool Left { get; private set; }

            public OverpassLift(int overpassIndex, SpatialCity.Link link, double mid, double half, int side)
            {
                OverpassIndex = overpassIndex; Side = side; AlongZ = link.AlongZ;
                RoadAt = link.At; Mid = mid; Half = half;
                double a0 = side * (half + .65), a1 = side * (half + 2.35);
                if (a0 > a1) (a0, a1) = (a1, a0);
                Ac0 = a0; Ac1 = a1;
                Al0 = mid - 3.95; Al1 = mid - 1.80;
                double ac = (Ac0 + Ac1) * .5, al = (Al0 + Al1) * .5;
                Center = AlongZ ? new Vector3((float)(RoadAt + ac), Base, (float)al) : new Vector3((float)al, Base, (float)(RoadAt + ac));
            }

            public void Press(int floor)
            {
                if (Moves) { next = floor; return; }
                if (floor == Here) { open = true; stays = Stays; Goal = floor; return; }
                Goal = floor; open = false;
            }

            public void Step(double dt, bool held)
            {
                Came = Left = false;
                if (dt <= 0) return;
                if (Here >= 0)
                {
                    if (held && Door > 0) open = true;
                    Door = Math.Max(0, Math.Min(1, Door + (open ? dt : -dt) / 1.15));
                    if (open && Door >= 1 && !held) { stays -= dt; if (stays <= 0 || Goal != Here) open = false; }
                    if (open || Door > 0 || Goal == Here) return;
                    Left = true;
                }
                double end = Goal == 1 ? Height : 0, gap = Math.Abs(end - Rise);
                double want = Math.Min(Most, Math.Sqrt(2 * Push * gap) + .02);
                int way = end > Rise ? 1 : -1;
                double v = Math.Min(want, Math.Abs(Speed) + Push * dt);
                Speed = v * way; Rise += Speed * dt;
                if (Math.Abs(end - Rise) > .0005 && (end - Rise) * way > 0) return;
                Rise = end; Speed = 0; Came = true; open = true; stays = Stays;
                if (next >= 0 && next != Goal) { Goal = next; stays = 2; }
                next = -1;
            }

            public void Set(double rise, double door)
            {
                Rise = Math.Max(0, Math.Min(Height, rise)); Door = Math.Max(0, Math.Min(1, door));
                Speed = 0; open = door > 0; stays = Stays; Goal = Rise > Height * .5 ? 1 : 0; next = -1;
            }

            public bool Local(double x, double z, out double ac, out double al)
            {
                ac = (AlongZ ? x : z) - RoadAt;
                al = AlongZ ? z : x;
                return ac >= Ac0 - 1.4 && ac <= Ac1 + 1.4 && al >= Al0 - 1.6 && al <= Al1 + 1.6;
            }

            public bool Inside(double x, double y, double z)
            {
                if (!Local(x, z, out double ac, out double al)) return false;
                return ac > Ac0 + .04 && ac < Ac1 - .04 && al > Al0 + .04 && al < Al1 - .04 && Math.Abs(y - (Base + Rise)) < 1.4;
            }

            public bool Doorway(double x, double y, double z, double heading, double speed)
            {
                if (Here < 0 || !Local(x, z, out double ac, out double al)) return false;
                double floorY = Base + (Here == 1 ? Height : 0);
                if (Math.Abs(y - floorY) > 1.2) return false;
                if (ac < Ac0 + .1 || ac > Ac1 - .1) return false;
                double doorAl = Here == 1 ? Al1 : Al0;
                double dist = al - doorAl;
                if (Math.Abs(dist) < .45) return true;
                if (speed > .3 && Math.Abs(dist) < 1.25)
                {
                    double dirAl = AlongZ ? Math.Sin(heading) : Math.Cos(heading);
                    if (dist * dirAl < -.25) return true;
                }
                return false;
            }

            public bool NearCallButton(double x, double y, double z, out int floor)
            {
                floor = -1;
                if (!Local(x, z, out double ac, out double al)) return false;
                if (ac < Ac0 - .35 || ac > Ac1 + .35) return false;
                if (Math.Abs(y - Base) < 1.0 && al <= Al0 + .1 && al >= Al0 - 1.45) { floor = 0; return true; }
                if (Math.Abs(y - (Base + Height)) < 1.0 && al >= Al1 - .1 && al <= Al1 + 1.45) { floor = 1; return true; }
                return false;
            }

            public StaticBoxContact Box(double ac0, double ac1, float y0, float y1, double al0, double al1)
            {
                if (ac0 > ac1) (ac0, ac1) = (ac1, ac0);
                if (al0 > al1) (al0, al1) = (al1, al0);
                return AlongZ
                    ? new StaticBoxContact(new Vector3((float)(RoadAt + ac0), y0, (float)al0), new Vector3((float)(RoadAt + ac1), y1, (float)al1))
                    : new StaticBoxContact(new Vector3((float)al0, y0, (float)(RoadAt + ac0)), new Vector3((float)al1, y1, (float)(RoadAt + ac1)));
            }
        }

        private static void OverpassThings()
        {
            overpasses.Clear();
            overpassLifts.Clear();
            if (!SpatialCity.Seoul) return;
            var picked = new List<(double X, double Z)>();
            foreach (var l in SpatialCity.Links)
            {
                if (overpasses.Count >= 4) break;
                if (l.Kind != SpatialCity.Road.Boulevard && l.Kind != SpatialCity.Road.Main && l.Kind != SpatialCity.Road.Avenue) continue;
                double len = l.End - l.Begin;
                if (len < 72) continue;
                double mid = (l.Begin + l.End) * .5;
                double cx = l.AlongZ ? l.At : mid, cz = l.AlongZ ? mid : l.At;
                if (InUnderpass(cx, cz) || NearUnderpass(cx, cz, 40)) continue;
                // Keep clear of spawn (0, 0) immediate front and landmark plazas.
                if (cx * cx + cz * cz < 90 * 90) continue;
                bool nearLandmark = false;
                foreach (var s in SpatialCitySights.All)
                    if (Math.Abs(cx - s.X) < 130 && Math.Abs(cz - s.Z) < 130) { nearLandmark = true; break; }
                if (nearLandmark) continue;
                bool tooClose = false;
                foreach (var p in picked)
                    if ((cx - p.X) * (cx - p.X) + (cz - p.Z) * (cz - p.Z) < 260 * 260) { tooClose = true; break; }
                if (tooClose) continue;
                // Ensure both sidewalks have room for the staircase footprint.
                double half = SpatialCity.Half(l.Kind);
                bool clear = true;
                foreach (int side in new[] { -1, 1 })
                {
                    double sx = l.AlongZ ? l.At + side * (half + 1.6) : mid;
                    double sz = l.AlongZ ? mid : l.At + side * (half + 1.6);
                    var blk = SpatialCity.BlockAt(sx, sz);
                    if (blk == null || blk.Walk < 2.8 || SpatialCityEntrances.Before((float)sx, (float)sz)) { clear = false; break; }
                }
                if (!clear) continue;
                int opIdx = overpasses.Count;
                overpasses.Add(new Overpass(l, mid, half));
                overpassLifts.Add(new OverpassLift(opIdx, l, mid, half, -1));
                overpassLifts.Add(new OverpassLift(opIdx, l, mid, half, 1));
                picked.Add((cx, cz));
            }
        }

        private static bool BridgeApproach(Vector3 foot)
        {
            foreach(var op in overpasses)
            {
                var l=op.Link;
                double a=Math.Abs((l.AlongZ?foot.x:foot.z)-l.At)-op.Half;
                double b=(l.AlongZ?foot.z:foot.x)-op.Mid;
                if(a>=-.5&&a<3.8&&b> -6&&b<15.5)return true;
            }
            return false;
        }

        private static void BridgeSolids()
        {
            foreach(var op in overpasses)
            {
                var l=op.Link;
                double mid=op.Mid,half=op.Half;
                // Helper to register overpass collision boxes in road-local (across, along, y) coordinates.
                void AddSolid(double ac0, double ac1, float y0, float y1, double al0, double al1)
                {
                    if (ac0 > ac1) (ac0, ac1) = (ac1, ac0);
                    if (al0 > al1) (al0, al1) = (al1, al0);
                    poles.Add(l.AlongZ
                        ? new StaticBoxContact(new Vector3((float)(l.At + ac0), y0, (float)al0), new Vector3((float)(l.At + ac1), y1, (float)al1))
                        : new StaticBoxContact(new Vector3((float)al0, y0, (float)(l.At + ac0)), new Vector3((float)al1, y1, (float)(l.At + ac1))));
                }
                // Sidewalk piers, glass elevator towers, and 32-step staircase solids (strictly on the pavement outside the road kerb).
                foreach (int side in new[] { -1, 1 })
                {
                    double colAc = side * (half + 1.45);
                    AddSolid(colAc - .42, colAc + .42, -.5f, Base + 4.78f, mid - 1.42, mid + 1.42);
                    // Glass elevator shaft walls with open doorways at ground (al = mid - 3.95) and bridge deck (al = mid - 1.80).
                    // Dynamic closed doors are provided by OverpassLiftSolids so players walk inside like Hansan Tower's lift.
                    double eAc0 = side * (half + .65), eAc1 = side * (half + 2.35);
                    if (eAc0 > eAc1) (eAc0, eAc1) = (eAc1, eAc0);
                    double eAl0 = mid - 3.95, eAl1 = mid - 1.80;
                    AddSolid(eAc0 - .05, eAc0 + .05, -.5f, Base + 7.95f, eAl0, eAl1);
                    AddSolid(eAc1 - .05, eAc1 + .05, -.5f, Base + 7.95f, eAl0, eAl1);
                    // Ground door header (above 2.22m) and upper back glass wall.
                    AddSolid(eAc0, eAc1, Base + 2.22f, Base + 7.95f, eAl0 - .05, eAl0 + .05);
                    // Lower back glass wall (below deck) and upper door header.
                    AddSolid(eAc0, eAc1, -.5f, Base + 5.15f, eAl1 - .05, eAl1 + .05);
                    AddSolid(eAc0, eAc1, Base + 7.42f, Base + 7.95f, eAl1 - .05, eAl1 + .05);
                    // Clear walkable centre. Side guards keep feet and vehicles off the edges.
                    foreach(double edge in new[]{half+.18,half+2.78})
                        AddSolid(side*edge-.045,side*edge+.045,Base,Base+6.35f,mid+1.65,mid+12.85);
                    AddSolid(side*(half+2.78),side*(half+2.88),Base+5,Base+6.35f,mid-1.65,mid+1.65);
                    AddSolid(-half-.18,half+.18,Base+5,Base+6.35f,mid+side*1.65-.05,mid+side*1.65+.05);
                    foreach(double edge in new[]{.18,2.35})
                        AddSolid(side*(half+edge),side*(half+edge+.47),Base+5,Base+6.35f,mid-1.7,mid-1.6);
                }
            }
        }

        private static void DrawOverpasses(Func<Part, float, float, MapBuilder> on)
        {
            const float deckY = Base + 5.2f;
            const float deckThick = 0.42f;
            const float halfW = 1.65f;
            const float railH = 1.15f;
            foreach (var op in overpasses)
            {
                var l = op.Link;
                double half = op.Half, mid = op.Mid;
                double span = half + 2.83;
                float mx = (float)(l.AlongZ ? l.At : mid), mz = (float)(l.AlongZ ? mid : l.At);

                Vector3 Pt(double ac, double al, float y) => l.AlongZ
                    ? new Vector3((float)(l.At + ac), y, (float)al)
                    : new Vector3((float)al, y, (float)(l.At + ac));
                void BoxO(Part part, double ac0, double ac1, float y0, float y1, double al0, double al1, bool cap = false)
                {
                    if (ac0 > ac1) (ac0, ac1) = (ac1, ac0);
                    if (al0 > al1) (al0, al1) = (al1, al0);
                    if (l.AlongZ) on(part, mx, mz).Box((float)(l.At + ac0), (float)(l.At + ac1), y0, y1, (float)al0, (float)al1, cap);
                    else on(part, mx, mz).Box((float)al0, (float)al1, y0, y1, (float)(l.At + ac0), (float)(l.At + ac1), cap);
                }

                // 1. Main bridge deck slab, steel underside girders, and non-slip walking surface.
                BoxO(Part.Metal, -span, span, deckY - deckThick, deckY - .06f, mid - halfW, mid + halfW, true);
                BoxO(Part.Pavement, -span, span, deckY - .06f, deckY, mid - halfW + .08, mid + halfW - .08, true);
                // Side fascia trim & warm LED under-handrail lighting strips.
                foreach (int e in new[] { -1, 1 })
                {
                    double edge = mid + e * halfW;
                    double end=half+.18;
                    BoxO(Part.White, -end, end, deckY - deckThick - .04f, deckY + .08f, edge - .09, edge + .09, true);
                    BoxO(Part.Metal, -end, end, deckY + railH - .07f, deckY + railH, edge - .05, edge + .05, true);
                    BoxO(Part.ShopGlass, -end, end, deckY + .08f, deckY + railH - .08f, edge - .02, edge + .02, false);
                    BoxO(Part.Lamp, -end, end, deckY + railH - .11f, deckY + railH - .07f, edge - .03, edge + .03, true);
                    for (double ac = -end; ac <= end; ac += 2.2)
                        BoxO(Part.Metal, ac - .04, ac + .04, deckY, deckY + railH, edge - .04, edge + .04, true);
                    double rim=e*(half+2.78);
                    BoxO(Part.ShopGlass,rim-.04,rim+.04,deckY,deckY+railH,mid-halfW,mid+halfW,false);
                    BoxO(Part.Metal,rim-.06,rim+.06,deckY+railH-.07f,deckY+railH,mid-halfW,mid+halfW,true);

                    // Graceful curved white steel arch rib rising above the bridge span (modern Seoul overpass look).
                    const int archCuts = 16;
                    float archRise = Math.Min(3.4f, (float)(span * .18));
                    for (int i = 0; i < archCuts; i++)
                    {
                        double t0 = -1 + 2.0 * i / archCuts, t1 = -1 + 2.0 * (i + 1) / archCuts;
                        double ac0 = t0 * end, ac1 = t1 * end;
                        float y0 = deckY + archRise * (float)(1 - t0 * t0);
                        float y1 = deckY + archRise * (float)(1 - t1 * t1);
                        on(Part.White, mx, mz).Rod(Pt(ac0, edge, y0), Pt(ac1, edge, y1), .16f, .16f, 8);
                        // Vertical hanger rods connecting arch rib to deck.
                        if (i > 1 && i < archCuts - 1 && i % 2 == 0)
                            on(Part.Metal, mx, mz).Rod(Pt(ac0, edge, deckY + railH), Pt(ac0, edge, y0), .045f, .045f, 6);
                    }
                }
                // Warm under-deck lighting strips & blue Korean highway/pedestrian fascia boards on both sides of the bridge.
                BoxO(Part.Lamp, -(half - 1), half - 1, deckY - deckThick - .04f, deckY - deckThick, mid - .15, mid + .15, true);
                foreach (int e in new[] { -1, 1 })
                {
                    double edge = mid + e * (halfW + .10);
                    // Blue Korean overpass sign plaque with crisp white lettering bars mounted cleanly at mid-span.
                    BoxO(Part.White, -2.6, 2.6, deckY - deckThick - .06f, deckY + .24f, edge - .03, edge + .03, true);
                    BoxO(Part.Blue, -2.45, 2.45, deckY - deckThick + .02f, deckY + .16f, edge - .05, edge + .05, true);
                    BoxO(Part.White, -1.65, -.55, deckY - deckThick + .16f, deckY - deckThick + .28f, edge - .065, edge + .065, true);
                    BoxO(Part.White, -.30, .75, deckY - deckThick + .16f, deckY - deckThick + .28f, edge - .065, edge + .065, true);
                    BoxO(Part.White, 1.0, 1.75, deckY - deckThick + .16f, deckY - deckThick + .28f, edge - .065, edge + .065, true);
                    BoxO(Part.White, -1.1, 1.1, deckY - deckThick + .06f, deckY - deckThick + .12f, edge - .065, edge + .065, true);
                    // Hanging bridge-railing flower/greenery planter boxes (서울시 육교 화분 걸이) along the span.
                    for (double ac = -half + 2.5; ac <= half - 2.5; ac += 5.5)
                    {
                        BoxO(Part.Wood, ac - .75, ac + .75, deckY + .55f, deckY + .86f, edge - .12, edge + .18, true);
                        BoxO(Part.Leaves, ac - .68, ac + .68, deckY + .84f, deckY + 1.12f, edge - .10, edge + .16, true);
                    }
                }
                // Sleek translucent rain canopy (Part.ShopGlass) supported by white steel ribs over the bridge deck.
                const float canopyY = deckY + 2.55f;
                BoxO(Part.ShopGlass, -(half + 1.2), half + 1.2, canopyY, canopyY + .05f, mid - halfW - .15, mid + halfW + .15, false);
                for (double ac = -half; ac <= half; ac += 4.2)
                {
                    BoxO(Part.White, ac - .05, ac + .05, canopyY - .06f, canopyY + .06f, mid - halfW - .15, mid + halfW + .15, true);
                    foreach (int e in new[] { -1, 1 })
                        on(Part.White, mx, mz).Rod(Pt(ac, mid + e * halfW, deckY + railH), Pt(ac, mid + e * halfW, canopyY), .055f, .055f, 6);
                }

                // 2. Sidewalk support columns, sleek glass elevator towers (승강기), & parallel 32-step staircases on both sides.
                const int steps = 32;
                const float stairLen = 11.2f;
                foreach (int side in new[] { -1, 1 })
                {
                    double colAc = side * (half + 1.45);
                    on(Part.White, mx, mz).Rod(Pt(colAc, mid - 1.1, Base - .2f), Pt(colAc, mid - 1.1, deckY - deckThick), .32f, .28f, 10);
                    on(Part.White, mx, mz).Rod(Pt(colAc, mid + 1.1, Base - .2f), Pt(colAc, mid + 1.1, deckY - deckThick), .32f, .28f, 10);

                    // Modern Seoul glass pedestrian elevator shaft (보도육교 엘리베이터) on the opposite side of the landing.
                    double elAl0 = mid - halfW - 2.3, elAl1 = mid - halfW - .15;
                    double elAc0 = side * (half + .65), elAc1 = side * (half + 2.35);
                    if (elAc0 > elAc1) (elAc0, elAc1) = (elAc1, elAc0);
                    BoxO(Part.Metal, elAc0, elAc1, Base, Base + .15f, elAl0, elAl1, true);
                    BoxO(Part.White, elAc0, elAc1, deckY + 2.4f, deckY + 2.75f, elAl0 - .08, elAl1 + .08, true);
                    BoxO(Part.Blue, elAc0 - .02, elAc1 + .02, deckY + 2.18f, deckY + 2.42f, elAl0 - .06, elAl1 + .06, true);
                    for(int band=1;band<=3;band++)
                    {
                        float y=Base+band*1.29f;
                        foreach(double wall in new[]{elAc0,elAc1})
                            BoxO(Part.Metal,wall-.05,wall+.05,y,y+.07f,elAl0,elAl1,true);
                        if(band>=2)BoxO(Part.Metal,elAc0,elAc1,y,y+.07f,elAl0-.04,elAl0+.04,true);
                    }
                    foreach(double edge in new[]{elAc0,elAc1})
                        BoxO(Part.ShopGlass,edge-.025,edge+.025,Base,deckY+2.18f,elAl0,elAl1,false);
                    BoxO(Part.ShopGlass,elAc0,elAc1,Base+2.3f,deckY+2.18f,elAl0,elAl0+.04,false);
                    BoxO(Part.ShopGlass,elAc0,elAc1,Base,deckY,elAl1-.04,elAl1,false);
                    foreach(bool upper in new[]{false,true})
                    {
                        double door=upper?elAl1:elAl0;
                        float floor=upper?deckY:Base;
                        foreach(double post in new[]{elAc0+.13,elAc1-.13})
                            BoxO(Part.Metal,post-.12,post+.12,floor,floor+2.22f,door-.06,door+.06,true);
                        BoxO(Part.Lamp,elAc0+.22,elAc1-.22,floor+2.13f,floor+2.21f,door-.08,door+.08,true);
                        double button=upper?.09:-.09;
                        BoxO(Part.Blue,elAc0+.04,elAc0+.22,floor+.88f,floor+1.3f,door,door+button,true);
                        BoxO(Part.Lamp,elAc0+.09,elAc0+.17,floor+1.06f,floor+1.14f,door+button,door+button*1.2,true);
                        double sill=upper?.34:-.52;
                        BoxO(Part.LineYellow,elAc0+.18,elAc1-.18,floor,floor+.018f,door,door+sill,true);
                    }
                    BoxO(Part.Lamp, elAc0 + .35, elAc1 - .35, deckY + 2.08f, deckY + 2.18f, elAl0 + .35, elAl1 - .35, true);
                    // 4 vertical white corner mullions of the glass elevator tower.
                    foreach (double ea in new[] { elAc0, elAc1 })
                        foreach (double eb in new[] { elAl0, elAl1 })
                            BoxO(Part.White, ea - .07, ea + .07, Base, deckY + 2.45f, eb - .07, eb + .07, true);

                    // Staircase runs parallel to the road along the sidewalk from landing (mid + halfW) down to street level.
                    double s0 = mid + halfW;
                    double stAc0 = side * (half + .18), stAc1 = side * (half + 2.78);
                    if (stAc0 > stAc1) (stAc0, stAc1) = (stAc1, stAc0);
                    float stepRun = stairLen / steps, stepRise = (deckY - Base) / steps;
                    for (int k = 0; k < steps; k++)
                    {
                        double al0 = s0 + k * stepRun, al1 = al0 + stepRun + .03;
                        float top = deckY - k * stepRise;
                        BoxO(Part.Curb, stAc0, stAc1, top - stepRise - .16f, top, al0, al1, true);
                        // Non-slip yellow stair nosing strip on first, middle, and last steps.
                        if (k == 0 || k == steps - 1 || k == steps / 2)
                            BoxO(Part.LineYellow, stAc0 + .05, stAc1 - .05, top, top + .018f, al1 - .08, al1, true);
                    }
                    // Yellow tactile braille paving block (점자블록) at the base of the stairs.
                    BoxO(Part.LineYellow, stAc0 + .08, stAc1 - .08, Base, Base + .022f, s0 + stairLen + .15, s0 + stairLen + .75, true);
                    // Sloped steel handrails along both sides of the staircase.
                    foreach (double hAc in new[] { stAc0 + .05, stAc1 - .05 })
                    {
                        on(Part.Metal, mx, mz).Rod(Pt(hAc, s0, deckY + railH), Pt(hAc, s0 + stairLen, Base + railH), .045f, .045f, 6);
                        on(Part.Metal, mx, mz).Rod(Pt(hAc, s0, deckY + railH * .5f), Pt(hAc, s0 + stairLen, Base + railH * .5f), .03f, .03f, 6);
                        for (int p = 0; p <= 4; p++)
                        {
                            float t = p / 4f;
                            float py = Mathf.Lerp(deckY, Base, t);
                            on(Part.Metal, mx, mz).Rod(Pt(hAc, s0 + stairLen * t, py), Pt(hAc, s0 + stairLen * t, py + railH), .035f, .035f, 6);
                        }
                    }
                    // Mid-stair support column.
                    on(Part.White, mx, mz).Rod(Pt((stAc0 + stAc1) * .5, s0 + stairLen * .5, Base - .2f), Pt((stAc0 + stAc1) * .5, s0 + stairLen * .5, (deckY + Base) * .5f - .15f), .22f, .20f, 8);
                }
            }
        }

        public readonly struct BridgeLift
        {
            public readonly bool Down,AlongZ;
            public readonly Vector3 Cabin,Exit;
            public BridgeLift(bool down,bool alongZ,Vector3 cabin,Vector3 exit)
            {Down=down;AlongZ=alongZ;Cabin=cabin;Exit=exit;}
            public const float Duration=7;
            public Vector3 Ride(Vector3 start,float time,out Vector3 platform)
            {
                float Ease(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
                platform=Cabin+Vector3.up*(Down?-5.2f:5.2f)*Ease((time-2)/3);
                return time<2?start+(Cabin-start)*Ease(time-.5f):platform+(Exit-platform)*Ease(time-5.5f);
            }
        }

        public static bool FindBridgeLift(double x,double y,double z,out BridgeLift lift)
        {
            lift=default;
            bool down=y>3;
            if(!SpatialCity.Seoul||Math.Abs(y-Base-(down?5.2:0))>.4)return false;
            foreach(var op in overpasses)
            {
                var l=op.Link;
                double a=(l.AlongZ?x:z)-l.At,b=(l.AlongZ?z:x)-op.Mid;
                if(Math.Abs(Math.Abs(a)-op.Half-1.5)>.8||Math.Abs(b-(down?-.85:-4.85))>.82)continue;
                double across=l.At+Math.Sign(a)*(op.Half+1.5);
                Vector3 At(double offset,float h)=>l.AlongZ?new Vector3((float)across,h,(float)(op.Mid+offset)):new Vector3((float)(op.Mid+offset),h,(float)across);
                lift=new BridgeLift(down,l.AlongZ,At(-2.875,Base+(down?5.2f:0)),At(down?-4.85:-.85,Base+(down?0:5.2f)));
                return true;
            }
            return false;
        }

        public static IReadOnlyList<OverpassLift> OverpassLifts { get { Lay(); return overpassLifts; } }

        // Dynamic elevator door barriers: closed on any floor where the cabin is not present with open doors.
        public static void OverpassLiftSolids(double x, double z, float reach, double y, List<StaticBoxContact> found)
        {
            if (!SpatialCity.Seoul || overpassLifts.Count == 0) return;
            foreach (var lift in overpassLifts)
            {
                if (!lift.Local(x, z, out _, out _)) continue;
                // Ground door (floor 0) at Al0.
                if (lift.Here != 0 || !lift.Passes)
                {
                    var d0 = lift.Box(lift.Ac0, lift.Ac1, Base - .2f, Base + 2.25f, lift.Al0 - .06, lift.Al0 + .06);
                    if (d0.Max.y > y + .35 && d0.Min.y < y + 1.85 && x > d0.Min.x - reach && x < d0.Max.x + reach && z > d0.Min.z - reach && z < d0.Max.z + reach) found.Add(d0);
                }
                // Deck door (floor 1) at Al1.
                if (lift.Here != 1 || !lift.Passes)
                {
                    var d1 = lift.Box(lift.Ac0, lift.Ac1, Base + 5.0f, Base + 7.45f, lift.Al1 - .06, lift.Al1 + .06);
                    if (d1.Max.y > y + .35 && d1.Min.y < y + 1.85 && x > d1.Min.x - reach && x < d1.Max.x + reach && z > d1.Min.z - reach && z < d1.Max.z + reach) found.Add(d1);
                }
            }
        }

        public static double BridgeFloor(double x,double y,double z)
        {
            if(!SpatialCity.Seoul)return double.NaN;
            // Inside an overpass elevator cabin: ride smoothly on the cabin floor.
            foreach(var lift in overpassLifts)
            {
                if(lift.Inside(x,y,z))return Base+lift.Rise;
            }
            for(int i=0;i<overpasses.Count;i++)
            {
                var op=overpasses[i];var l=op.Link;
                double a=Math.Abs((l.AlongZ?x:z)-l.At)-op.Half,b=(l.AlongZ?z:x)-op.Mid;
                if(a>2.83||b< -1.85||b>12.85||b>1.65&&a<.18)continue;
                double floor=Base+OverpassHeight(i,x,z);
                if(Math.Abs(y-floor)<.65)return floor;
            }
            return double.NaN;
        }

        public static int OverpassCount { get { Lay(); return overpasses.Count; } }

        public static bool OverpassInfo(int index, out double at, out double mid, out double half, out bool alongZ)
        {
            Lay();
            at = mid = half = 0; alongZ = false;
            if (index < 0 || index >= overpasses.Count) return false;
            var op = overpasses[index];
            at = op.Link.At; mid = op.Mid; half = op.Half; alongZ = op.Link.AlongZ;
            return true;
        }

        // Height above sidewalk (0..5.2 m) for active citizens climbing the 32-step overpass stairs and crossing the deck.
        public static double OverpassHeight(int index, double x, double z)
        {
            if (index < 0 || index >= overpasses.Count) return 0;
            var op = overpasses[index];
            var l = op.Link;
            double ac = Math.Abs((l.AlongZ ? x : z) - l.At);
            double al = (l.AlongZ ? z : x) - op.Mid;
            const double halfW = 1.65, stairLen = 11.2, deckRise = 5.2;
            // On the main bridge deck span across the road.
            if (ac < op.Half + .18 || al <= halfW) return deckRise;
            // Descending the parallel sidewalk staircase from al = halfW down to al = halfW + stairLen.
            double t = Math.Max(0, Math.Min(1, (al - halfW) / stairLen));
            return deckRise * (1 - t);
        }

        public static bool OverpassCamera(out Vector3 eye, out Vector3 aim)
        {
            Lay();
            eye = aim = Vector3.zero;
            if (overpasses.Count == 0) return false;
            var op = overpasses[0];
            var l = op.Link;
            if (l.AlongZ)
            {
                eye = new Vector3((float)(l.At + 4.5), Base + 3.2f, (float)(op.Mid - 34));
                aim = new Vector3((float)l.At, Base + 5.0f, (float)op.Mid);
            }
            else
            {
                eye = new Vector3((float)(op.Mid - 34), Base + 3.2f, (float)(l.At - 4.5));
                aim = new Vector3((float)op.Mid, Base + 5.0f, (float)l.At);
            }
            return true;
        }
    }
}
