using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Cheongryong New Town (청룡 신도시) in Cheongryong-gu and Inman Waterfront Town (인만 해안타운) in Inman-gu.
    // All buildings, plazas, streetlamps and street trees are strictly validated against OuterLand.Edge,
    // OuterLand.Beyond, OuterLand.ShoreX, river, proving ground, circuit, and previous building footprints.
    public static partial class SpatialCityScenery
    {
        private enum NewTownKind { OfficeTower, Apartment, Commercial, BoutiqueHotel, WaterfrontCafe }

        private sealed class NewTownBuilding
        {
            public NewTownKind Kind;
            public float X0, X1, Z0, Z1, BaseY, Height;
            public int Seed, Accent, Face;
            public bool Waterfront;
        }

        private static readonly List<NewTownBuilding> newTownBuildings = new List<NewTownBuilding>();
        private static readonly List<(Vector3 At, bool AlongX)> newTownBenches = new List<(Vector3, bool)>();
        private static readonly List<(float X0, float X1, float Z0, float Z1, float Y)> newTownBoardwalks = new List<(float, float, float, float, float)>();

        private static bool NewTownNear(double x, double z, double pad)
        {
            for (int i = 0; i < newTownBuildings.Count; i++)
            {
                var b = newTownBuildings[i];
                if (x > b.X0 - pad && x < b.X1 + pad && z > b.Z0 - pad && z < b.Z1 + pad) return true;
            }
            return false;
        }

        private static bool TryPlaceNewTown(float mx, float mz, float wide, float deep, float height, NewTownKind kind, int seed, int accent, bool waterfront, int face)
        {
            if (!OuterLand.Beyond(mx, mz)) return false;
            if (OuterLand.OnProving(mx, mz) || OuterLand.OnCircuit(mx, mz)) return false;
            if (OuterLand.RiverDistance(mx, mz) < OuterLand.RiverHalfWidth + 16) return false;

            float x0 = mx - wide * .5f, x1 = mx + wide * .5f;
            float z0 = mz - deep * .5f, z1 = mz + deep * .5f;

            if (waterfront)
            {
                if (x0 <= OuterLand.ShoreX(mz) + 16 || x0 <= OuterLand.ShoreX(z0) + 16 || x0 <= OuterLand.ShoreX(z1) + 16)
                    return false;
            }

            // Validate all 4 corners, 4 edge midpoints, and center against roads/pads (Edge > 4.5m).
            double minY = double.PositiveInfinity, maxY = double.NegativeInfinity;
            float[] xs = { x0, mx, x1 };
            float[] zs = { z0, mz, z1 };
            for (int ix = 0; ix < 3; ix++)
                for (int iz = 0; iz < 3; iz++)
                {
                    double px = xs[ix], pz = zs[iz];
                    if (!OuterLand.Beyond(px, pz)) return false;
                    if (OuterLand.Edge(px, pz, out _, out _) <= 4.5) return false;
                    if (OuterLand.OnProving(px, pz) || OuterLand.OnCircuit(px, pz)) return false;
                    if (OuterLand.RiverDistance(px, pz) < OuterLand.RiverHalfWidth + 16) return false;
                    double ry = OuterLand.Rise(px, pz);
                    if (ry < OuterLand.Sea + 1.5) return false;
                    if (ry < minY) minY = ry;
                    if (ry > maxY) maxY = ry;
                }

            if (maxY - minY > 4.8) return false;

            // Ensure no overlap with any previously placed NewTownBuilding (4m separation) or rural building.
            const float gap = 4.0f;
            for (int i = 0; i < newTownBuildings.Count; i++)
            {
                var o = newTownBuildings[i];
                if (x0 < o.X1 + gap && x1 > o.X0 - gap && z0 < o.Z1 + gap && z1 > o.Z0 - gap) return false;
            }
            if (HomeNear(mx, mz, Math.Max(wide, deep) * .5 + 8)) return false;

            float baseY = (float)minY;
            newTownBuildings.Add(new NewTownBuilding
            {
                Kind = kind,
                X0 = x0,
                X1 = x1,
                Z0 = z0,
                Z1 = z1,
                BaseY = baseY,
                Height = height,
                Seed = seed,
                Accent = accent,
                Waterfront = waterfront,
                Face = face
            });
            outerSolids.Add(new StaticBoxContact(new Vector3(x0, baseY - 1.5f, z0), new Vector3(x1, baseY + height, z1)));
            return true;
        }

        private static void TryCourtyardPark(float cx, float cz, bool alongX, Dice d)
        {
            if (!OuterLand.Beyond(cx, cz) || OuterLand.Edge(cx, cz, out _, out _) <= 5.5 || NewTownNear(cx, cz, 4.0)) return;
            float y = (float)OuterLand.Rise(cx, cz);
            newTownBenches.Add((new Vector3(cx, y, cz), alongX));
            // Plant 2 flanking courtyard trees safely away from buildings and roads.
            foreach (int s in new[] { -1, 1 })
            {
                double tx = cx + (alongX ? s * 6.5 : 0), tz = cz + (alongX ? 0 : s * 6.5);
                if (OuterLand.Beyond(tx, tz) && OuterLand.Edge(tx, tz, out _, out _) > 5.0 && !NewTownNear(tx, tz, 3.5))
                    OuterTree(tx, tz, d.Range(5.8f, 8.6f), d.Next() < .45f ? TreeShape.Kind.Cherry : TreeShape.Kind.Zelkova, d);
            }
        }

        private static void NewTownThings()
        {
            newTownBuildings.Clear();
            newTownBenches.Clear();
            newTownBoardwalks.Clear();
            if (!OuterLand.Here) return;

            var d = new Dice(8421);
            int seed = 100;

            // =========================================================================
            // 1. CHEONGRYONG NEW TOWN (청룡 신도시 — 청룡구, around (1880, -960))
            // =========================================================================

            // ---- NW Quadrant (x: 1300..1835, z: -925..-655): Office skyline + 1단지 Apartments + Commercial ----
            // High-rise glass/granite office towers anchoring the NW rotary & South Avenue.
            var nwOffices = new (float x, float z, float w, float dp, float h, int acc)[]
            {
                (1826, -894, 28, 24, 46, 0),
                (1826, -824, 26, 24, 38, 1),
                (1826, -750, 26, 24, 32, 0),
                (1826, -680, 26, 22, 26, 1),
                (1760, -894, 26, 24, 40, 1),
                (1696, -894, 26, 22, 30, 0),
            };
            foreach (var o in nwOffices) TryPlaceNewTown(o.x, o.z, o.w, o.dp, o.h, NewTownKind.OfficeTower, seed++, o.acc, false, 0);

            // Commercial retail & cafe plazas lining CheongryongWest north side.
            float[] nwShopX = { 1626, 1560, 1494, 1426, 1358 };
            for (int i = 0; i < nwShopX.Length; i++)
                TryPlaceNewTown(nwShopX[i], -915, i % 2 == 0 ? 24 : 22, 16, d.Range(9.2f, 13.5f), NewTownKind.Commercial, seed++, i % 4, false, 3);

            // Cheongryong Complex 1 (청룡 1단지 아파트): 3 rows of modern Korean slab apartment towers.
            float[] nwAptZ = { -826, -756, -686 };
            float[] nwAptX = { 1665, 1582, 1500, 1418, 1340 };
            for (int r = 0; r < nwAptZ.Length; r++)
                for (int c = 0; c < nwAptX.Length; c++)
                {
                    if (r == 2 && c == 4) continue;
                    TryPlaceNewTown(nwAptX[c], nwAptZ[r], c == 4 ? 32 : 36, 14, d.Range(22f, 34f), NewTownKind.Apartment, seed++, (r + c) % 3, false, 3);
                }
            foreach (float pz in new[] { -791f, -721f })
                foreach (float px in new[] { 1624f, 1540f, 1458f, 1378f })
                    TryCourtyardPark(px, pz, true, d);

            // ---- NE Quadrant (x: 1925..2480, z: -925..-655): Financial Hub & Tech Towers (around CheongryongNE) ----
            var neOffices = new (float x, float z, float w, float dp, float h, int acc)[]
            {
                (1936, -894, 28, 24, 48, 0),
                (1936, -824, 26, 24, 42, 1),
                (1936, -750, 26, 24, 34, 0),
                (1936, -680, 26, 22, 28, 1),
                (2004, -894, 26, 24, 38, 0),
                (2070, -894, 24, 22, 32, 1),
                (2145, -906, 26, 22, 36, 0),
                (2225, -906, 26, 22, 30, 1),
                (2305, -906, 26, 22, 26, 0),
                (2385, -906, 26, 22, 34, 1),
                (2455, -906, 24, 22, 28, 0),
                // Inner NE pocket (TryPlaceNewTown automatically skips any site within 4.5m of CheongryongNE).
                (2020, -820, 26, 20, 32, 1),
                (2125, -836, 26, 20, 28, 0),
                (2210, -836, 26, 20, 24, 1),
                (2295, -836, 26, 20, 30, 0),
                (2380, -836, 26, 20, 26, 1),
                (2455, -836, 24, 20, 24, 0),
                (2260, -770, 26, 18, 24, 0),
                (2355, -770, 26, 18, 28, 1),
                (2445, -770, 24, 18, 22, 0),
                (2035, -676, 26, 20, 26, 0),
                (2110, -676, 26, 20, 24, 1),
            };
            foreach (var o in neOffices) TryPlaceNewTown(o.x, o.z, o.w, o.dp, o.h, NewTownKind.OfficeTower, seed++, o.acc, false, 1);

            // ---- SW Quadrant (x: 1300..1835, z: -1275..-1005): Office spine + Commercial Strip + 2단지 Apartments ----
            var swOffices = new (float x, float z, float w, float dp, float h, int acc)[]
            {
                (1826, -1028, 28, 24, 42, 0),
                (1826, -1096, 26, 22, 34, 1),
                (1826, -1166, 26, 22, 28, 0),
                (1826, -1244, 26, 22, 24, 1),
            };
            foreach (var o in swOffices) TryPlaceNewTown(o.x, o.z, o.w, o.dp, o.h, NewTownKind.OfficeTower, seed++, o.acc, false, 0);

            float[] swShopX = { 1756, 1686, 1616, 1546, 1476, 1406, 1336 };
            for (int i = 0; i < swShopX.Length; i++)
                TryPlaceNewTown(swShopX[i], -1008, i % 2 == 0 ? 24 : 22, 16, d.Range(8.8f, 13.8f), NewTownKind.Commercial, seed++, (i + 1) % 4, false, 2);

            // Cheongryong Complex 2 (청룡 2단지 아파트).
            float[] swAptZ = { -1094, -1170, -1254 };
            float[] swAptX = { 1714, 1630, 1546, 1462, 1378 };
            for (int r = 0; r < swAptZ.Length; r++)
                for (int c = 0; c < swAptX.Length; c++)
                    TryPlaceNewTown(swAptX[c], swAptZ[r], r == 2 ? 34 : 36, 14, d.Range(20f, 34f), NewTownKind.Apartment, seed++, (r * 2 + c) % 3, false, 2);

            foreach (float pz in new[] { -1132f, -1212f })
                foreach (float px in new[] { 1672f, 1588f, 1504f, 1420f })
                    TryCourtyardPark(px, pz, true, d);

            // ---- SE Quadrant (x: 1925..2470, z: -1275..-1005): Town Center Offices + Commercial + 3단지 Apartments ----
            var seOffices = new (float x, float z, float w, float dp, float h, int acc)[]
            {
                (1936, -1028, 28, 24, 44, 1),
                (1936, -1096, 26, 22, 36, 0),
                (1936, -1166, 26, 22, 30, 1),
                (1936, -1244, 26, 22, 26, 0),
            };
            foreach (var o in seOffices) TryPlaceNewTown(o.x, o.z, o.w, o.dp, o.h, NewTownKind.OfficeTower, seed++, o.acc, false, 1);

            float[] seShopX = { 2010, 2080, 2150, 2220, 2290, 2360, 2432 };
            for (int i = 0; i < seShopX.Length; i++)
                TryPlaceNewTown(seShopX[i], -1008, i % 2 == 0 ? 24 : 22, 16, d.Range(9.0f, 13.6f), NewTownKind.Commercial, seed++, i % 4, false, 2);

            // Cheongryong Complex 3 (청룡 3단지 아파트) + Route 3 facing commercial plazas.
            float[] seAptZ = { -1094, -1170 };
            float[] seAptX = { 2046, 2130, 2214, 2298, 2382 };
            for (int r = 0; r < seAptZ.Length; r++)
                for (int c = 0; c < seAptX.Length; c++)
                    TryPlaceNewTown(seAptX[c], seAptZ[r], 36, 14, d.Range(22f, 32f), NewTownKind.Apartment, seed++, (r + c + 1) % 3, false, 2);

            for (int c = 0; c < seAptX.Length; c++)
            {
                bool isShop = c % 2 == 0;
                TryPlaceNewTown(seAptX[c], -1254, isShop ? 28 : 34, isShop ? 16 : 14, isShop ? d.Range(9.5f, 12.8f) : d.Range(22f, 28f),
                    isShop ? NewTownKind.Commercial : NewTownKind.Apartment, seed++, c % 4, false, 3);
            }
            foreach (float pz in new[] { -1132f, -1212f })
                foreach (float px in new[] { 2088f, 2172f, 2256f, 2340f })
                    TryCourtyardPark(px, pz, true, d);

            // ---- Outer Fringe Framing (West of SouthBypass & East of CheongryongEast) ----
            foreach (float fz in new[] { -1042f, -1136f, -1230f })
                TryPlaceNewTown(1192, fz, 30, 14, d.Range(20f, 28f), NewTownKind.Apartment, seed++, 0, false, 0);
            foreach (float fz in new[] { -892f, -804f, -722f })
                TryPlaceNewTown(2592, fz, 26, 22, d.Range(24f, 34f), NewTownKind.OfficeTower, seed++, 1, false, 1);

            // =========================================================================
            // 2. INMAN WATERFRONT TOWN (인만 해안타운 — 인만구, x: -1160..-760, z: -380..40)
            // =========================================================================

            // Ocean-facing seaside boutique hotels (18m-26m tall, Face=1 -> ocean-facing -X).
            TryPlaceNewTown(-1055, -225, 26, 36, 25.5f, NewTownKind.BoutiqueHotel, seed++, 0, true, 1);
            TryPlaceNewTown(-1055, -120, 24, 30, 20.5f, NewTownKind.BoutiqueHotel, seed++, 1, true, 1);
            TryPlaceNewTown(-1050, -310, 22, 26, 18.5f, NewTownKind.BoutiqueHotel, seed++, 0, true, 1);
            TryPlaceNewTown(-835, -180, 24, 24, 19.5f, NewTownKind.BoutiqueHotel, seed++, 1, true, 1);

            // Waterfront cafes & seafood restaurants (6m-10m) along both sides of CoastBlvd.
            var wfCafes = new (float x, float z, float w, float dp, float h, int acc, int face)[]
            {
                (-1042, -48, 18, 14, 8.6f, 0, 1),
                (-1026,   8, 18, 14, 7.6f, 1, 1),
                (-1048, -172, 18, 15, 9.2f, 2, 1),
                (-1050, -268, 18, 14, 7.4f, 3, 1),
                (-1045, -352, 18, 14, 6.8f, 0, 1),
                (-920, -316, 20, 16, 9.4f, 1, 1),
                (-920, -256, 20, 16, 8.0f, 0, 1),
                (-920, -196, 22, 16, 9.6f, 2, 1),
                (-920, -136, 20, 16, 7.5f, 3, 1),
                (-904,  -66, 20, 16, 8.8f, 0, 1),
                (-862,   -4, 20, 16, 7.8f, 1, 1),
                (-840, -280, 20, 16, 8.4f, 2, 1),
            };
            foreach (var c in wfCafes)
                TryPlaceNewTown(c.x, c.z, c.w, c.dp, c.h, NewTownKind.WaterfrontCafe, seed++, c.acc, true, c.face);

            // Marina Boardwalk Plaza segments along the oceanfront west of the hotels & cafes.
            for (float z = -345; z <= -175; z += 24)
            {
                float bx0 = -1112, bx1 = -1090, bz0 = z, bz1 = z + 24;
                float mx = (bx0 + bx1) * .5f, mz = (bz0 + bz1) * .5f;
                if (bx0 <= OuterLand.ShoreX(mz) + 18) continue;
                if (!OuterLand.Beyond(mx, mz) || OuterLand.Edge(mx, mz, out _, out _) <= 5.0 || NewTownNear(mx, mz, 3.0)) continue;
                float y = (float)OuterLand.Rise(mx, mz);
                newTownBoardwalks.Add((bx0, bx1, bz0, bz1, y));
                newTownBenches.Add((new Vector3(mx - 4.5f, y + .22f, mz), false));
                // Coastal promenade lamp on the east edge of the boardwalk.
                if (OuterLand.Edge(bx1 - 1.2f, mz, out _, out _) > 4.5)
                    OuterLamp(bx1 - 1.2f, y + .22f, mz, Vector3.left, 5.4f, 1.1f);
            }

            // =========================================================================
            // 3. URBAN STREET TREES & AVENUE LAMPS (strictly outside w.Half + 4.0)
            // =========================================================================
            foreach (var w in OuterLand.Ways)
            {
                bool isNewTownWay = w.Name == "South" || w.Name == "CheongryongWest" || w.Name == "CheongryongEast" || w.Name == "CheongryongSouth" || w.Name == "CheongryongNE";
                bool isCoastBlvd = w.Name == "CoastBlvd";
                if (!isNewTownWay && !isCoastBlvd) continue;

                double treeStep = isCoastBlvd ? 22.0 : 24.0;
                double lampStep = isCoastBlvd ? 34.0 : 38.0;
                double startS = w.A.Gate >= 0 ? 64.0 : 38.0;
                double endS = w.Length - 38.0;

                // Street trees strictly outside w.Half + 4.0 (placed at w.Half + 4.6).
                for (double s = startS; s < endS; s += treeStep)
                    foreach (int side in new[] { -1, 1 })
                    {
                        OuterLand.At(w, s, side * (w.Half + 4.6), out double tx, out double tz, out _, out _, out _);
                        if (!OuterLand.Beyond(tx, tz)) continue;
                        if (isCoastBlvd && (tx <= OuterLand.ShoreX(tz) + 18 || tz < -380 || tz > 40)) continue;
                        if (OuterLand.Edge(tx, tz, out _, out _) <= 4.2) continue;
                        if (NewTownNear(tx, tz, 3.0) || HomeNear(tx, tz, 8)) continue;
                        var kind = isCoastBlvd
                            ? (d.Next() < .5f ? TreeShape.Kind.Cherry : TreeShape.Kind.Zelkova)
                            : (d.Next() < .35f ? TreeShape.Kind.Cherry : d.Next() < .7f ? TreeShape.Kind.Zelkova : TreeShape.Kind.Plane);
                        OuterTree(tx, tz, d.Range(6.2f, 9.0f), kind, d);
                    }

                // Urban avenue streetlamps strictly outside w.Half + 4.0 (placed at w.Half + 4.2).
                for (double s = startS + 10.0; s < endS; s += lampStep)
                    foreach (int side in new[] { -1, 1 })
                    {
                        OuterLand.At(w, s, side * (w.Half + 4.2), out double lx, out double lz, out _, out double dx, out double dz);
                        if (!OuterLand.Beyond(lx, lz)) continue;
                        if (isCoastBlvd && (lx <= OuterLand.ShoreX(lz) + 18 || lz < -380 || lz > 40)) continue;
                        if (OuterLand.Edge(lx, lz, out _, out _) <= 4.0) continue;
                        if (NewTownNear(lx, lz, 2.5) || HomeNear(lx, lz, 6)) continue;
                        var inward = new Vector3((float)(dz * side), 0, (float)(-dx * side));
                        OuterLamp(lx, OuterLand.Rise(lx, lz), lz, inward, isCoastBlvd ? 7.6f : 8.8f, isCoastBlvd ? 2.1f : 2.6f);
                    }
            }
        }

        private static Part NewTownAccent(int accent)
        {
            switch (accent & 3)
            {
                case 0: return Part.Blue;
                case 1: return Part.Orange;
                case 2: return Part.Awning;
                default: return Part.RoofGreen;
            }
        }

        private static void DrawNewTown(OuterBuild on)
        {
            if (!OuterLand.Here) return;

            for (int i = 0; i < newTownBuildings.Count; i++)
            {
                var b = newTownBuildings[i];
                switch (b.Kind)
                {
                    case NewTownKind.OfficeTower:    DrawOfficeTower(on, b);    break;
                    case NewTownKind.Apartment:      DrawApartmentTower(on, b); break;
                    case NewTownKind.Commercial:     DrawCommercialPlaza(on, b);break;
                    case NewTownKind.BoutiqueHotel:  DrawBoutiqueHotel(on, b);  break;
                    case NewTownKind.WaterfrontCafe: DrawWaterfrontCafe(on, b); break;
                }
            }

            // Marina boardwalk plaza decks, sea-side railings, and shade pergolas.
            for (int i = 0; i < newTownBoardwalks.Count; i++)
            {
                var p = newTownBoardwalks[i];
                float mx = (p.X0 + p.X1) * .5f, mz = (p.Z0 + p.Z1) * .5f, top = p.Y + .22f;
                on.On(Part.Wood, See.Middle, mx, mz).Box(p.X0, p.X1, p.Y - .4f, top, p.Z0, p.Z1, true);
                on.On(Part.Ashlar, See.Middle, mx, mz).Box(p.X0 - .4f, p.X0 + .4f, p.Y - .5f, top + .05f, p.Z0, p.Z1, true);
                // Sea-facing handrail & posts along X0.
                on.On(Part.Metal, See.Near, p.X0, mz).Rod(new Vector3(p.X0 + .25f, top + 1.0f, p.Z0), new Vector3(p.X0 + .25f, top + 1.0f, p.Z1), .045f, .045f, 5, false);
                for (float z = p.Z0; z <= p.Z1 + .1f; z += 4f)
                    on.On(Part.Metal, See.Near, p.X0, z).Rod(new Vector3(p.X0 + .25f, top, z), new Vector3(p.X0 + .25f, top + 1.02f, z), .055f, .055f, 5);
                // Shade pergola on alternate boardwalk bays.
                if (i % 2 == 0)
                {
                    foreach (float px in new[] { mx - 3.5f, mx + 3.5f })
                        foreach (float pz in new[] { mz - 4.5f, mz + 4.5f })
                            on.On(Part.Wood, See.Middle, px, pz).Rod(new Vector3(px, top, pz), new Vector3(px, top + 3.2f, pz), .14f, .14f, 6);
                    on.On(Part.White, See.Middle, mx, mz).Box(mx - 4.2f, mx + 4.2f, top + 3.15f, top + 3.42f, mz - 5.2f, mz + 5.2f, true);
                }
            }

            // Pocket park & boardwalk benches.
            for (int i = 0; i < newTownBenches.Count; i++)
            {
                var (at, alongX) = newTownBenches[i];
                float hw = alongX ? 1.15f : .42f, hd = alongX ? .42f : 1.15f;
                on.On(Part.Wood, See.Near, at.x, at.z).Box(at.x - hw, at.x + hw, at.y + .42f, at.y + .52f, at.z - hd, at.z + hd, true);
                foreach (float s in new[] { -.75f, .75f })
                {
                    float lx = at.x + (alongX ? s : 0), lz = at.z + (alongX ? 0 : s);
                    on.On(Part.Metal, See.Near, lx, lz).Box(lx - .08f, lx + .08f, at.y - .05f, at.y + .42f, lz - .08f, lz + .08f, true);
                }
            }
        }

        // ---- High-rise Glass/Granite Office Tower (22m-48m) ----
        private static void DrawOfficeTower(OuterBuild on, NewTownBuilding b)
        {
            float mx = (b.X0 + b.X1) * .5f, mz = (b.Z0 + b.Z1) * .5f, y0 = b.BaseY, top = y0 + b.Height;
            float podiumH = 6.4f;
            Part stone = (b.Seed % 2 == 0) ? Part.WallGranite : Part.Cladding;
            Part accent = (b.Accent % 2 == 0) ? Part.Blue : Part.Orange;

            // Ground plaza apron + 2-storey stone podium.
            on.On(Part.Plaza, See.Middle, mx, mz).Box(b.X0 - 2.2f, b.X1 + 2.2f, y0 - .35f, y0 + .08f, b.Z0 - 2.2f, b.Z1 + 2.2f, true);
            on.On(Part.Ashlar, See.Wide, mx, mz).Box(b.X0, b.X1, y0 - 1.4f, y0 + podiumH, b.Z0, b.Z1, true);
            on.On(Part.ShopGlass, See.Middle, mx, mz).Box(b.X0 - .08f, b.X1 + .08f, y0 + .4f, y0 + podiumH - 1.0f, b.Z0 + 2.2f, b.Z1 - 2.2f);
            on.On(Part.ShopGlass, See.Middle, mx, mz).Box(b.X0 + 2.2f, b.X1 - 2.2f, y0 + .4f, y0 + podiumH - 1.0f, b.Z0 - .08f, b.Z1 + .08f);

            // Entrance canopy & under-canopy light.
            float cx0 = b.Face == 0 ? b.X1 : b.Face == 1 ? b.X0 - 3.2f : mx - 5.0f;
            float cx1 = b.Face == 0 ? b.X1 + 3.2f : b.Face == 1 ? b.X0 : mx + 5.0f;
            float cz0 = b.Face == 2 ? b.Z1 : b.Face == 3 ? b.Z0 - 3.2f : mz - 5.0f;
            float cz1 = b.Face == 2 ? b.Z1 + 3.2f : b.Face == 3 ? b.Z0 : mz + 5.0f;
            on.On(Part.Cladding, See.Middle, mx, mz).Box(cx0, cx1, y0 + 3.8f, y0 + 4.35f, cz0, cz1, true);
            on.On(Part.Lamp, See.Near, mx, mz).Box(cx0 + .3f, cx1 - .3f, y0 + 3.72f, y0 + 3.82f, cz0 + .3f, cz1 - .3f, true);

            // Main tower shaft (inset slightly above podium).
            float tx0 = b.X0 + .8f, tx1 = b.X1 - .8f, tz0 = b.Z0 + .8f, tz1 = b.Z1 - .8f;
            on.On(stone, See.Always, mx, mz).Box(tx0, tx1, y0 + podiumH, top, tz0, tz1, true);

            // Curtain-wall LitGlass bands & floor spandrel strips.
            for (float fy = y0 + podiumH + 1.0f; fy < top - 2.4f; fy += 3.6f)
            {
                on.On(Part.LitGlass, See.Wide, mx, mz).Box(tx0 - .10f, tx1 + .10f, fy, fy + 2.35f, tz0 + 1.2f, tz1 - 1.2f);
                on.On(Part.LitGlass, See.Wide, mx, mz).Box(tx0 + 1.2f, tx1 - 1.2f, fy, fy + 2.35f, tz0 - .10f, tz1 + .10f);
                on.On(Part.White, See.Wide, mx, mz).Box(tx0 - .16f, tx1 + .16f, fy + 2.35f, fy + 2.75f, tz0 - .16f, tz1 + .16f, true);
            }

            // Parapet crown, mechanical penthouse, glowing rooftop sign & comms mast.
            on.On(Part.Cladding, See.Wide, mx, mz).Box(tx0 - .35f, tx1 + .35f, top, top + 1.2f, tz0 - .35f, tz1 + .35f, true);
            float pw = (tx1 - tx0) * .28f, pd = (tz1 - tz0) * .28f;
            on.On(Part.Cladding, See.Wide, mx, mz).Box(mx - pw, mx + pw, top + 1.2f, top + 5.2f, mz - pd, mz + pd, true);
            // Glowing rooftop sign facing main approach.
            on.On(accent, See.Always, mx, mz).Box(mx - pw * 1.15f, mx + pw * 1.15f, top + 2.2f, top + 4.4f, tz1 - .7f, tz1 + .1f, true);
            on.On(Part.Lamp, See.Always, mx, mz).Box(mx - pw * .95f, mx + pw * .95f, top + 2.55f, top + 4.05f, tz1 + .05f, tz1 + .22f, true);
            on.On(accent, See.Always, mx, mz).Box(mx - pw * 1.15f, mx + pw * 1.15f, top + 2.2f, top + 4.4f, tz0 - .1f, tz0 + .7f, true);
            on.On(Part.Lamp, See.Always, mx, mz).Box(mx - pw * .95f, mx + pw * .95f, top + 2.55f, top + 4.05f, tz0 - .22f, tz0 - .05f, true);
            on.On(Part.Metal, See.Wide, mx, mz).Rod(new Vector3(mx + pw * .5f, top + 5.2f, mz), new Vector3(mx + pw * .5f, top + 11.5f, mz), .12f, .04f, 6);
        }

        // ---- Modern Korean Apartment Complex Slab Tower (20m-34m) ----
        private static void DrawApartmentTower(OuterBuild on, NewTownBuilding b)
        {
            float mx = (b.X0 + b.X1) * .5f, mz = (b.Z0 + b.Z1) * .5f, y0 = b.BaseY, top = y0 + b.Height;
            Part wall = (b.Seed % 3 == 0) ? Part.WallPlaster : (b.Seed % 3 == 1) ? Part.WallStucco : Part.WallWhiteTile;
            Part stripe = (b.Accent % 3 == 0) ? Part.Blue : (b.Accent % 3 == 1) ? Part.Orange : Part.WallDarkBrick;

            // Ground stone plinth & residential tower body.
            on.On(Part.Plaza, See.Middle, mx, mz).Box(b.X0 - 1.5f, b.X1 + 1.5f, y0 - .3f, y0 + .06f, b.Z0 - 1.5f, b.Z1 + 1.5f, true);
            on.On(Part.Ashlar, See.Wide, mx, mz).Box(b.X0, b.X1, y0 - 1.4f, y0 + 3.4f, b.Z0, b.Z1, true);
            on.On(wall, See.Always, mx, mz).Box(b.X0, b.X1, y0 + 3.4f, top, b.Z0, b.Z1, true);

            // Ground-level entrance canopies (2 stair cores on wide slab apartments).
            float canopyZ0 = b.Face == 2 ? b.Z1 : b.Z0 - 2.6f;
            float canopyZ1 = b.Face == 2 ? b.Z1 + 2.6f : b.Z0;
            foreach (float ox in new[] { (b.X1 - b.X0) * -.22f, (b.X1 - b.X0) * .22f })
            {
                on.On(Part.White, See.Middle, mx + ox, mz).Box(mx + ox - 2.6f, mx + ox + 2.6f, y0 + 2.9f, y0 + 3.35f, canopyZ0, canopyZ1, true);
                on.On(Part.Lamp, See.Near, mx + ox, mz).Box(mx + ox - 1.8f, mx + ox + 1.8f, y0 + 2.82f, y0 + 2.92f, canopyZ0 + .3f, canopyZ1 - .3f, true);
                // Vertical core accent stripe up the facade.
                on.On(stripe, See.Wide, mx + ox, mz).Box(mx + ox - 1.1f, mx + ox + 1.1f, y0 + 3.4f, top + 1.6f, b.Z0 - .14f, b.Z1 + .14f, true);
            }

            // Floor-by-floor LitGlass residential windows & protruding balcony slab accents.
            for (float fy = y0 + 4.3f; fy < top - 1.8f; fy += 3.0f)
            {
                on.On(Part.LitGlass, See.Wide, mx, mz).Box(b.X0 + 1.8f, b.X1 - 1.8f, fy, fy + 1.8f, b.Z0 - .08f, b.Z1 + .08f);
                on.On(Part.White, See.Middle, mx, mz).Box(b.X0 + 1.4f, b.X1 - 1.4f, fy - .24f, fy, b.Z0 - .52f, b.Z1 + .52f, true);
            }

            // Roof parapet, accent band, and rooftop elevator/stairwell penthouse.
            on.On(stripe, See.Wide, mx, mz).Box(b.X0 - .2f, b.X1 + .2f, top - 1.1f, top + .1f, b.Z0 - .2f, b.Z1 + .2f, true);
            on.On(Part.Cladding, See.Wide, mx, mz).Box(b.X0 - .25f, b.X1 + .25f, top + .1f, top + .95f, b.Z0 - .25f, b.Z1 + .25f, true);
            on.On(wall, See.Wide, mx, mz).Box(mx - 4.5f, mx + 4.5f, top + .95f, top + 3.6f, mz - 3.0f, mz + 3.0f, true);
        }

        // ---- Commercial Retail & Cafe Plaza (8m-14m) ----
        private static void DrawCommercialPlaza(OuterBuild on, NewTownBuilding b)
        {
            float mx = (b.X0 + b.X1) * .5f, mz = (b.Z0 + b.Z1) * .5f, y0 = b.BaseY, top = y0 + b.Height;
            Part wall = (b.Seed % 3 == 0) ? Part.WallRedBrick : (b.Seed % 3 == 1) ? Part.WallStucco : Part.WallBrownTile;
            Part awning = NewTownAccent(b.Accent);

            // Sidewalk plaza & main building shell.
            on.On(Part.Plaza, See.Middle, mx, mz).Box(b.X0 - 2.0f, b.X1 + 2.0f, y0 - .3f, y0 + .06f, b.Z0 - 2.0f, b.Z1 + 2.0f, true);
            on.On(wall, See.Wide, mx, mz).Box(b.X0, b.X1, y0 - 1.2f, top, b.Z0, b.Z1, true);

            // Ground floor storefronts (ShopGlass) & colorful awnings.
            on.On(Part.ShopGlass, See.Middle, mx, mz).Box(b.X0 + 1.2f, b.X1 - 1.2f, y0 + .35f, y0 + 3.55f, b.Z0 - .08f, b.Z1 + .08f);
            on.On(Part.ShopGlass, See.Middle, mx, mz).Box(b.X0 - .08f, b.X1 + .08f, y0 + .35f, y0 + 3.55f, b.Z0 + 1.2f, b.Z1 - 1.2f);
            on.On(awning, See.Middle, mx, mz).Box(b.X0 - 1.15f, b.X1 + 1.15f, y0 + 3.65f, y0 + 4.15f, b.Z0 - 1.15f, b.Z1 + 1.15f, true);

            // Upper floor LitGlass cafe/retail windows.
            for (float fy = y0 + 5.0f; fy < top - 1.5f; fy += 3.3f)
            {
                on.On(Part.LitGlass, See.Middle, mx, mz).Box(b.X0 + 1.4f, b.X1 - 1.4f, fy, fy + 2.0f, b.Z0 - .08f, b.Z1 + .08f);
                on.On(Part.LitGlass, See.Middle, mx, mz).Box(b.X0 - .08f, b.X1 + .08f, fy, fy + 2.0f, b.Z0 + 1.4f, b.Z1 - 1.4f);
            }

            // Illuminated signboard frieze & roof parapet.
            on.On(Part.White, See.Wide, mx, mz).Box(b.X0 - .22f, b.X1 + .22f, top - .2f, top + 1.0f, b.Z0 - .22f, b.Z1 + .22f, true);
            on.On(Part.Lamp, See.Middle, mx, mz).Box(b.X0 + 2.0f, b.X1 - 2.0f, top + .05f, top + .82f, b.Z0 - .28f, b.Z1 + .28f, true);
        }

        // ---- Seaside Boutique Hotel (18m-26m, ocean-facing -X glass balconies) ----
        private static void DrawBoutiqueHotel(OuterBuild on, NewTownBuilding b)
        {
            float mx = (b.X0 + b.X1) * .5f, mz = (b.Z0 + b.Z1) * .5f, y0 = b.BaseY, top = y0 + b.Height;
            Part body = (b.Seed % 2 == 0) ? Part.White : Part.WallGranite;
            Part trim = (b.Accent % 2 == 0) ? Part.Blue : Part.Orange;

            // Coastal terrace podium & hotel lobby glazing.
            on.On(Part.Plaza, See.Middle, mx, mz).Box(b.X0 - 2.6f, b.X1 + 2.6f, y0 - .35f, y0 + .12f, b.Z0 - 2.6f, b.Z1 + 2.6f, true);
            on.On(Part.Ashlar, See.Wide, mx, mz).Box(b.X0, b.X1, y0 - 1.4f, y0 + 4.2f, b.Z0, b.Z1, true);
            on.On(Part.LitGlass, See.Wide, mx, mz).Box(b.X0 - .08f, b.X1 + .08f, y0 + .4f, y0 + 3.6f, b.Z0 + 2.0f, b.Z1 - 2.0f);

            // Entrance porte-cochere on the boulevard (+X) side.
            on.On(Part.White, See.Middle, b.X1 + 2, mz).Box(b.X1, b.X1 + 4.0f, y0 + 3.8f, y0 + 4.4f, mz - 5.5f, mz + 5.5f, true);
            on.On(Part.Lamp, See.Near, b.X1 + 2, mz).Box(b.X1 + .4f, b.X1 + 3.6f, y0 + 3.72f, y0 + 3.82f, mz - 4.5f, mz + 4.5f, true);

            // Main tower body.
            on.On(body, See.Always, mx, mz).Box(b.X0 + .5f, b.X1 - .5f, y0 + 4.2f, top, b.Z0 + .5f, b.Z1 - .5f, true);

            // Ocean-facing (-X) cantilevered glass balconies & wrap-around guestroom glazing.
            for (float fy = y0 + 5.0f; fy < top - 2.2f; fy += 3.3f)
            {
                on.On(Part.LitGlass, See.Wide, mx, mz).Box(b.X0 + .4f, b.X1 - .4f, fy, fy + 2.2f, b.Z0 + 1.4f, b.Z1 - 1.4f);
                on.On(Part.LitGlass, See.Wide, mx, mz).Box(b.X0 + 1.8f, b.X1 - 1.8f, fy, fy + 2.2f, b.Z0 + .4f, b.Z1 - .4f);
                // Projecting ocean-facing balcony slab on -X.
                on.On(Part.White, See.Wide, b.X0 - .8f, mz).Box(b.X0 - 1.65f, b.X0 + .5f, fy - .22f, fy + .06f, b.Z0 + 1.0f, b.Z1 - 1.0f, true);
                on.On(Part.LitGlass, See.Middle, b.X0 - 1.5f, mz).Box(b.X0 - 1.62f, b.X0 - 1.48f, fy + .06f, fy + 1.02f, b.Z0 + 1.1f, b.Z1 - 1.1f, true);
            }

            // Overhanging coastal roof cornice, trim band & glowing hotel sign.
            on.On(Part.White, See.Always, mx, mz).Box(b.X0 - 1.2f, b.X1 + 1.2f, top, top + 1.1f, b.Z0 - 1.2f, b.Z1 + 1.2f, true);
            on.On(trim, See.Always, mx, mz).Box(b.X0 - 1.28f, b.X1 + 1.28f, top + .25f, top + .85f, b.Z0 - 1.28f, b.Z1 + 1.28f, true);
            on.On(Part.Lamp, See.Always, mx, mz).Box(b.X0 - .4f, b.X0 + .2f, top + 1.1f, top + 2.6f, mz - 6.5f, mz + 6.5f, true);
            on.On(Part.Lamp, See.Always, mx, mz).Box(b.X1 - .2f, b.X1 + .4f, top + 1.1f, top + 2.6f, mz - 6.5f, mz + 6.5f, true);
        }

        // ---- Waterfront Cafe & Seafood Restaurant (6m-10m) ----
        private static void DrawWaterfrontCafe(OuterBuild on, NewTownBuilding b)
        {
            float mx = (b.X0 + b.X1) * .5f, mz = (b.Z0 + b.Z1) * .5f, y0 = b.BaseY, top = y0 + b.Height;
            Part wall = (b.Seed % 3 == 0) ? Part.WallPlaster : (b.Seed % 3 == 1) ? Part.WallWhiteTile : Part.Wood;
            Part awning = NewTownAccent(b.Accent);

            // Raised wooden coastal terrace deck.
            on.On(Part.Wood, See.Middle, mx, mz).Box(b.X0 - 2.4f, b.X1 + 1.6f, y0 - .4f, y0 + .16f, b.Z0 - 1.6f, b.Z1 + 1.6f, true);
            on.On(wall, See.Wide, mx, mz).Box(b.X0, b.X1, y0 - 1.2f, top, b.Z0, b.Z1, true);

            // Panoramic sea-view windows & colorful coastal awning.
            on.On(Part.ShopGlass, See.Middle, mx, mz).Box(b.X0 - .08f, b.X1 + .08f, y0 + .45f, y0 + 3.45f, b.Z0 + 1.2f, b.Z1 - 1.2f);
            on.On(Part.ShopGlass, See.Middle, mx, mz).Box(b.X0 + 1.2f, b.X1 - 1.2f, y0 + .45f, y0 + 3.45f, b.Z0 - .08f, b.Z1 + .08f);
            on.On(awning, See.Middle, mx, mz).Box(b.X0 - 1.6f, b.X1 + .9f, y0 + 3.55f, y0 + 4.05f, b.Z0 - .9f, b.Z1 + .9f, true);

            if (b.Height > 7.2f)
            {
                on.On(Part.LitGlass, See.Middle, mx, mz).Box(b.X0 - .08f, b.X1 + .08f, y0 + 4.6f, top - 1.0f, b.Z0 + 1.5f, b.Z1 - 1.5f);
            }

            // Coastal overhanging roof & glowing cafe sign.
            on.On(b.Accent % 2 == 0 ? Part.Blue : Part.Cladding, See.Wide, mx, mz).Box(b.X0 - .8f, b.X1 + .8f, top, top + .75f, b.Z0 - .8f, b.Z1 + .8f, true);
            on.On(Part.Lamp, See.Middle, mx, mz).Box(b.X0 - .9f, b.X0 - .75f, top + .05f, top + .70f, mz - 3.8f, mz + 3.8f, true);

            // Two seaside patio parasols on the ocean-facing deck.
            foreach (float oz in new[] { -3.2f, 3.2f })
            {
                float px = b.X0 - 1.35f, pz = mz + oz;
                on.On(Part.Metal, See.Near, px, pz).Rod(new Vector3(px, y0 + .16f, pz), new Vector3(px, y0 + 2.45f, pz), .035f, .035f, 5);
                on.On(awning, See.Near, px, pz).Rod(new Vector3(px, y0 + 2.15f, pz), new Vector3(px, y0 + 2.62f, pz), 1.25f, .08f, 8);
            }
        }
    }
}
