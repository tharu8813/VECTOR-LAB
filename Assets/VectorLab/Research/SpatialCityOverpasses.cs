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

        private static void OverpassThings()
        {
            overpasses.Clear();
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
                overpasses.Add(new Overpass(l, mid, half));
                picked.Add((cx, cz));
                // Remove sidewalk trees that would clip through the overpass deck or stairs.
                trees.RemoveAll(t =>
                {
                    double ac = l.AlongZ ? Math.Abs(t.Foot.x - l.At) : Math.Abs(t.Foot.z - l.At);
                    double al = l.AlongZ ? t.Foot.z : t.Foot.x;
                    return ac < half + 3.8 && Math.Abs(al - mid) < 15.5;
                });
                // Sidewalk pier & staircase support solids (strictly on the pavement outside the road kerb).
                foreach (int side in new[] { -1, 1 })
                {
                    double px = l.AlongZ ? l.At + side * (half + 1.45) : mid;
                    double pz = l.AlongZ ? mid : l.At + side * (half + 1.45);
                    poles.Add(new StaticBoxContact(
                        new Vector3((float)px - .42f, -.5f, (float)pz - .42f),
                        new Vector3((float)px + .42f, Base + 5.6f, (float)pz + .42f)));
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
                double span = half + 2.25;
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
                    BoxO(Part.White, -span, span, deckY - deckThick - .04f, deckY + .08f, edge - .09, edge + .09, true);
                    BoxO(Part.Metal, -span, span, deckY + railH - .07f, deckY + railH, edge - .05, edge + .05, true);
                    BoxO(Part.Metal, -span, span, deckY + railH * .5f - .03f, deckY + railH * .5f + .03f, edge - .03, edge + .03, true);
                    BoxO(Part.ShopGlass, -span + .4, span - .4, deckY + .08f, deckY + railH - .08f, edge - .02, edge + .02, false);
                    BoxO(Part.Lamp, -span + .8, span - .8, deckY + railH - .11f, deckY + railH - .07f, edge - .03, edge + .03, true);
                    // Vertical steel balusters every 2.2 m.
                    for (double ac = -span + .3; ac <= span - .2; ac += 2.2)
                        BoxO(Part.Metal, ac - .04, ac + .04, deckY, deckY + railH, edge - .04, edge + .04, true);

                    // Graceful curved white steel arch rib rising above the bridge span (modern Seoul overpass look).
                    const int archCuts = 16;
                    float archRise = Math.Min(3.4f, (float)(span * .18));
                    for (int i = 0; i < archCuts; i++)
                    {
                        double t0 = -1 + 2.0 * i / archCuts, t1 = -1 + 2.0 * (i + 1) / archCuts;
                        double ac0 = t0 * span, ac1 = t1 * span;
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

                // 2. Sidewalk support columns, sleek glass elevator towers (승강기), & parallel 24-step staircases on both sides.
                const int steps = 24;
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
                    BoxO(Part.ShopGlass, elAc0 + .08, elAc1 - .08, Base + .15f, deckY + 2.18f, elAl0 + .08, elAl1 - .08, false);
                    // Stainless-steel elevator door frames at street level and bridge deck level.
                    BoxO(Part.Metal, elAc0 + .28, elAc1 - .28, Base + .15f, Base + 2.35f, elAl0 - .04, elAl0 + .12, true);
                    BoxO(Part.Metal, elAc0 + .28, elAc1 - .28, deckY, deckY + 2.15f, elAl1 - .12, elAl1 + .04, true);
                    BoxO(Part.Lamp, elAc0 + .35, elAc1 - .35, deckY + 2.08f, deckY + 2.18f, elAl0 + .35, elAl1 - .35, true);
                    // 4 vertical white corner mullions of the glass elevator tower.
                    foreach (double ea in new[] { elAc0, elAc1 })
                        foreach (double eb in new[] { elAl0, elAl1 })
                            BoxO(Part.White, ea - .07, ea + .07, Base, deckY + 2.45f, eb - .07, eb + .07, true);

                    // Staircase runs parallel to the road along the sidewalk from landing (mid + halfW) down to street level.
                    double s0 = mid + halfW;
                    double stAc0 = side * (half + .72), stAc1 = side * (half + 2.22);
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

        // Height above sidewalk (0..5.2 m) for active citizens climbing the 24-step overpass stairs and crossing the deck.
        public static double OverpassHeight(int index, double x, double z)
        {
            if (index < 0 || index >= overpasses.Count) return 0;
            var op = overpasses[index];
            var l = op.Link;
            double ac = Math.Abs((l.AlongZ ? x : z) - l.At);
            double al = (l.AlongZ ? z : x) - op.Mid;
            const double halfW = 1.65, stairLen = 11.2, deckRise = 5.2;
            // On the main bridge deck span across the road.
            if (ac <= op.Half + .85 || al <= halfW) return deckRise;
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
