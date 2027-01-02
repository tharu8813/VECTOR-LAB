using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // The radial metropolitan land around the fixed Seoul core:
    // - West / South-West (인만구): curved bay shoreline, Inman Waterfront Town, sweeping Inman Bridge expressway, and organic Inman International Airport island.
    // - North-East (햇살면): eastern mountain tunnel, Cheongryu River valley, Haetsal Reservoir, Sunny Village, Haetsal Hill Pass, and Seoyul Racing Circuit.
    // - South (청룡구): Cheongryong New Town (5-way rotary, urban arteries, elevated viaduct, multi-level interchange, southern bypass) and Proving Ground.
    // - South-East (솔밭면): Cheongryu high-level viaduct bridge, pine valley, Solbat Village, and scenic riverside outer ring.
    public static partial class OuterLand
    {
        public const double West = -6300, East = 5650, South = -3200, North = 2500;
        // The water, and how far outside of the ring the city itself still lays out its ground.
        public const double Sea = -3.2, Rim = 45;
        public const double Mouth = 11, Verge = 2.6;
        private const double Step = 4, Blend = 26, Cell = 32, Reach = 58, Fillet = 12;

        // Full Korean road classification hierarchy:
        // Highway (고속도로), Country (일반국도), MetroArtery (특별시도·광역시도), Provincial (지방도),
        // Bypass (우회도로), RingRoad (외곽순환도로), HillPass (언덕 고갯길), Viaduct (고가차도),
        // Village (마을길), Drive (진입로·램프).
        public enum Kind { Highway, Country, MetroArtery, Provincial, Bypass, RingRoad, HillPass, Viaduct, Village, Drive }

        public struct Point { public double X, Z, Dx, Dz, Y; }
        public sealed class Node
        {
            public int Id; public double X, Z, Y;
            // Leaves the ring here, at that side of the city (0=+x, 1=+z, 2=-x, 3=-z).
            public int Gate = -1;
            // Cars turn here round a circle.
            public double Loop, LoopX, LoopZ;
            // Multi-leg roundabout / rotary plaza (n-교차선 회전교차로).
            public bool Roundabout;
            public double RoundaboutR;
        }
        public sealed class Way
        {
            public int Id; public Node A, B; public Kind Kind; public string Name; public Point[] Points;
            public string RouteCode; // e.g. "100", "46", "3", "312" for Korean route shields
            public int Lanes; public double Lane, Shoulder, Limit;
            // On a bridge or elevated viaduct deck from here to there (m along way); terrain stays below the deck.
            public double BridgeFrom, BridgeTo;
            // Elevated viaduct / high-level bridge peak deck height above surface (0 for surface roads).
            public double DeckHeight;
            public bool Elevated => DeckHeight > 1.5;
            public double Half => Lanes * Lane + Shoulder;
            public double Length => (Points.Length - 1) * Pace;
            public double Pace;
            public bool OnBridge(double s) => s > BridgeFrom && s < BridgeTo;
        }
        // Paved ground beside the roads: car parks, runways, aprons, the asphalt of the proving ground.
        public sealed class Pad
        {
            public string Name; public double X0, X1, Z0, Z1, Round; public bool Walk;
            public bool Sloped;
        }
        private static Node[] nodes = Array.Empty<Node>();
        private static Way[] ways = Array.Empty<Way>();
        private static Pad[] pads = Array.Empty<Pad>();
        public static IReadOnlyList<Node> Nodes => nodes;
        public static IReadOnlyList<Way> Ways => ways;
        public static IReadOnlyList<Pad> Pads => pads;
        public static bool Here { get; private set; }
        public static double RingEast { get; private set; }
        public static double RingWest { get; private set; }
        public static double RingSouth { get; private set; }
        public static double GateZ { get; private set; }
        public static double SouthGateX { get; private set; }
        private static Dictionary<(int, int), List<(int Way, int At)>> near;

        // ---- where the places are ----

        // North-East Racing Circuit (햇살면), turned by half a circle so paddock enters from the south.
        public const double CircuitX = 4720, CircuitZ = 1260, CircuitHalfX = 745, CircuitSouth = 700, CircuitNorth = 700, CircuitFade = 110;
        public static void ToCircuit(double x, double z, out double lx, out double lz) { lx = CircuitX - x; lz = CircuitZ - z; }
        public static void FromCircuit(double lx, double lz, out double x, out double z) { x = CircuitX - lx; z = CircuitZ - lz; }

        // South Proving Ground (청룡구), south of Cheongryong New Town.
        public const double ProvingX = 1880, ProvingZ = -2150;
        public static bool OnCircuit(double x, double z) => Here && Math.Abs(x - CircuitX) < CircuitHalfX && z > CircuitZ - CircuitSouth && z < CircuitZ + CircuitNorth;
        public static bool OnProving(double x, double z) => Here && Math.Abs(x - ProvingX) < RefinedDrivingTrack.WideHalfWidth && z > ProvingZ + RefinedDrivingTrack.WideMinZ && z < ProvingZ + RefinedDrivingTrack.WideMaxZ;

        // Cheongryong New Town (청룡 신도시 — 남부 부도심) & Inman Waterfront Town (인만 해안타운).
        public const double NewTownX = 1880, NewTownZ = -960;
        public const double WaterfrontX = -960, WaterfrontZ = -180;
        public static bool InNewTown(double x, double z) => Here && x > 1100 && x < 2660 && z > -1460 && z < -620;
        public static bool InWaterfront(double x, double z) => Here && x > -1220 && x < -740 && z > -420 && z < 340;

        // South-West Inman Airport Island (인만구): shifted (+800, -1150) from the old horizontal layout.
        public const double AirportShiftX = 800, AirportShiftZ = -1150;
        public const double IslandX = -5250 + AirportShiftX, IslandZ = AirportShiftZ;
        public const double IslandHalfX = 1550, IslandHalfZ = 1680, IslandRound = 440;
        public const double RunwayX = -6150 + AirportShiftX, RunwayHalfLength = 1500, FarRunwayX = -6560 + AirportShiftX, TaxiX = -5990 + AirportShiftX;
        public const double TerminalX0 = -5420 + AirportShiftX, TerminalX1 = -5300 + AirportShiftX, TerminalHalf = 270;
        public static bool OnIsland(double x, double z) => Here && IslandEdge(x, z) < 0;

        // Villages, Reservoir & Haetsal Hill Pass.
        public const double SunnyX = 3620, SunnyZ = 1240;
        public const double PineX = 3660, PineZ = -1820;
        public const double PondX = 3620, PondZ = 460, PondR = 115, PondLevel = -1.1;
        public const double HillPassX = 4520, HillPassZ = -220, HillPassHigh = 24;

        internal static double Smooth(double t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }
        internal static void Forget() { Here = false; nodes = Array.Empty<Node>(); ways = Array.Empty<Way>(); pads = Array.Empty<Pad>(); near = null; }

        // The places where the boulevards meet the ring in the east, west, and south.
        internal static void Lay(double ringEast, double ringWest, double z0, double southGateX = 1880, double ringSouth = -480)
        {
            Forget();
            RingEast = ringEast; RingWest = ringWest; GateZ = z0;
            SouthGateX = southGateX; RingSouth = ringSouth;
            var n = new List<Node>(); var w = new List<Way>(); var p = new List<Pad>();
            Node At(double x, double z, int gate = -1, double loop = 0, double lx = 0, double lz = 0, bool roundabout = false, double rr = 0)
            {
                var a = new Node { Id = n.Count, X = x, Z = z, Gate = gate, Loop = loop, LoopX = lx, LoopZ = lz, Roundabout = roundabout, RoundaboutR = rr };
                n.Add(a); return a;
            }
            Way Road(string name, Kind kind, Node a, Node b, string routeCode, double deckHeight, params double[] bends)
            {
                var way = new Way { Id = w.Count, A = a, B = b, Kind = kind, Name = name, RouteCode = routeCode, DeckHeight = deckHeight };
                switch (kind)
                {
                    case Kind.Highway:     way.Lanes = 3; way.Lane = 3.5; way.Shoulder = 2.2; way.Limit = 27.8; break;
                    case Kind.RingRoad:    way.Lanes = 2; way.Lane = 3.5; way.Shoulder = 1.6; way.Limit = 25.0; break;
                    case Kind.Bypass:      way.Lanes = 2; way.Lane = 3.4; way.Shoulder = 1.4; way.Limit = 22.2; break;
                    case Kind.Viaduct:     way.Lanes = 2; way.Lane = 3.4; way.Shoulder = 1.2; way.Limit = 22.2; break;
                    case Kind.Country:     way.Lanes = 2; way.Lane = 3.4; way.Shoulder = 1.0; way.Limit = 19.4; break;
                    case Kind.MetroArtery: way.Lanes = 2; way.Lane = 3.3; way.Shoulder = 1.0; way.Limit = 16.7; break;
                    case Kind.Provincial:  way.Lanes = 1; way.Lane = 3.4; way.Shoulder = 0.8; way.Limit = 16.7; break;
                    case Kind.HillPass:    way.Lanes = 1; way.Lane = 3.3; way.Shoulder = 0.8; way.Limit = 13.9; break;
                    case Kind.Village:     way.Lanes = 1; way.Lane = 3.2; way.Shoulder = 0.5; way.Limit = 13.9; break;
                    default:               way.Lanes = 1; way.Lane = 3.3; way.Shoulder = 0.6; way.Limit = 11.1; break;
                }
                way.Points = Bent(a, b, bends, out way.Pace); w.Add(way);
                return way;
            }

            // ---- East & North-East (햇살면): 일반국도 46호선, 햇살마을, 햇살고개(언덕), 서킷 ----
            var east = At(RingEast, GateZ, 0);
            var j1 = At(3400, 110);
            var j2 = At(4180, 320);
            var j3 = At(4860, 320);
            Road("East", Kind.Country, east, j1, "46", 0);
            Road("East", Kind.Country, j1, j2, "46", 0, 3800, 110, 450);
            Road("East", Kind.Country, j2, j3, "46", 0);
            // Sunny Village loop in the northeastern valley.
            Road("Sunny", Kind.Village, j1, j2, "", 0, 3340, 480, 110, 3380, 1140, 100, 3680, 1280, 90, 3840, 880, 100, 3920, 520, 110);
            // Haetsal Hill Pass (언덕 고갯길 — 지방도 312호선): climbs over a +24m forested hill crest south of East road.
            Road("HillPass", Kind.HillPass, j2, j3, "312", 0, 4340, -140, 120, 4540, -240, 120, 4760, -120, 120);
            // Circuit paddock approach from the south.
            var paddock = At(CircuitX + 140, CircuitZ - 535, -1, 15, CircuitX + 140, CircuitZ - 502);
            Road("Circuit", Kind.Drive, j3, paddock, "", 0);

            // ---- South (청룡구 — 청룡 신도시): 특별시도, 5지 회전교차로, 우회도로, 2층 고가차도 & 다층 입체교차로 ----
            var south = At(SouthGateX, RingSouth, 3);
            var cHub = At(NewTownX, NewTownZ, -1, 0, 0, 0, roundabout: true, rr: 24); // 5지 회전교차로 (n-교차선)
            var cWest = At(1260, NewTownZ);
            var cEast = At(2520, NewTownZ);
            var s1 = At(NewTownX, -1320);
            var bSW = At(1260, -1320);
            var icOn = At(2860, -1320);
            var jctS = At(2520, -1640);
            var s4 = At(3660, -1320);
            var s3 = At(3960, -1320);

            // 5 legs meeting at Cheongryong 5-way Rotary Plaza (cHub):
            Road("South", Kind.MetroArtery, south, cHub, "S1", 0);
            Road("CheongryongWest", Kind.MetroArtery, cHub, cWest, "S2", 0);
            Road("CheongryongEast", Kind.MetroArtery, cHub, cEast, "S2", 0);
            Road("CheongryongSouth", Kind.MetroArtery, cHub, s1, "S1", 0);
            Road("CheongryongNE", Kind.Provincial, cHub, cEast, "301", 0, 2240, -680, 90, 2520, -720, 80);

            // Southern Bypass Road (남부우회도로) skirting Cheongryong New Town west & south.
            Road("SouthBypass", Kind.Bypass, cWest, bSW, "B1", 0);
            Road("SouthBypass", Kind.Bypass, bSW, s1, "B1", 0);

            // Proving ground entrance directly south of s1.
            var gate = At(ProvingX, ProvingZ + 642, -1, 15, ProvingX, ProvingZ + 608);
            Road("Proving", Kind.Drive, s1, gate, "", 0);

            // Multi-Level Interchange (청룡 다층 입체교차로):
            // Level 1 (surface): SouthEast National Route 3 runs east-west at z = -1320 underneath the viaduct.
            // Level 2 (elevated +10.5m): CheongryongViaduct (고가차도) soars north-south from cEast over SouthEast to jctS!
            // Interchange Ramp (IC 램프): sweeping curved ramp linking jctS to icOn on SouthEast.
            Road("SouthEast", Kind.Country, s1, icOn, "3", 0);
            Road("CheongryongViaduct", Kind.Viaduct, cEast, jctS, "V1", 10.5);
            Road("InterchangeRamp", Kind.Drive, jctS, icOn, "IC", 0, 2860, -1640, 110);

            // High-Level River Viaduct Bridge (청류 고가교량) carrying National Route 3 high (+13m) over the Cheongryu River valley!
            Road("SouthEast", Kind.Country, icOn, s4, "3", 13.0);
            Road("SouthEast", Kind.Country, s4, s3, "3", 0);

            // Outer Ring / Beltway (서율외곽순환도로) connecting South-East (s3) north to North-East (j2).
            Road("OuterRing", Kind.RingRoad, s3, j2, "100", 0, 4180, -820, 420);

            // Pine Village loop tucked into the southeastern pine valley (솔밭면).
            Road("Pine", Kind.Village, s4, s3, "", 0, 3540, -1540, 90, 3460, -1820, 90, 3720, -1940, 90, 3960, -1680, 90);

            // ---- West & South-West Bay (인만구): 해안 광역시도 + 인만대교 고속도로 + 인만국제공항 ----
            var shore = At(RingWest, GateZ, 2);
            var coastJct = At(-880, GateZ);
            var marina = At(-980, -340, -1, 15, -980, -374);
            double ax = AirportShiftX, az = AirportShiftZ;
            var land = At(-3920 + ax, az);
            var a1 = At(-4860 + ax, az);
            var a2 = At(-5262 + ax, 420 + az);
            var parking = At(-5040 + ax, 250 + az, -1, 15, -5040 + ax, 216 + az);
            var a3 = At(-5040 + ax, 420 + az);

            // West Gate expressway approach + Waterfront Boulevard (인만해안 광역시도) branching south.
            Road("WestApproach", Kind.Highway, shore, coastJct, "130", 0);
            Road("CoastBlvd", Kind.MetroArtery, coastJct, marina, "W1", 0, -980, -60, 110);
            // Sweeping curved sea bridge expressway (인만대교 고속도로) across Inman Bay to the airport island.
            Road("Bridge", Kind.Highway, coastJct, land, "130", 0, -1500, 110, 950, -2250, az, 950);
            Road("Airport", Kind.Country, land, a1, "130", 0);
            Road("Airport", Kind.Village, a1, a3, "", 0, -4860 + ax, 420 + az, 40);
            Road("Airport", Kind.Village, a3, a2, "", 0);
            Road("Terminal", Kind.Drive, a2, a1, "", 0, -5262 + ax, -420 + az, 60, -4860 + ax, -420 + az, 60);
            Road("Parking", Kind.Drive, a3, parking, "", 0);
            var field = At(-5262 + ax, 640 + az, -1, 15, -5262 + ax, 674 + az);
            Road("Airfield", Kind.Drive, a2, field, "", 0);

            nodes = n.ToArray(); ways = w.ToArray();
            void Paved(string name, double x0, double x1, double z0, double z1, double round = 6) => p.Add(new Pad { Name = name, X0 = x0, X1 = x1, Z0 = z0, Z1 = z1, Round = round });
            double cdx = CircuitX - 4650, cdz = CircuitZ - 1080;
            Paved("Paddock", 4690 + cdx, 4822 + cdx, 538 + cdz, 640 + cdz); p[p.Count - 1].Sloped = true;
            Paved("PitWay", 4694 + cdx, 4706 + cdx, 630 + cdz, 792 + cdz, 3); p[p.Count - 1].Sloped = true;
            Paved("Entry", 4655 + cdx, 4706 + cdx, 778 + cdz, 792 + cdz, 3); p[p.Count - 1].Sloped = true;
            Paved("Proving", ProvingX - RefinedDrivingTrack.WideHalfWidth, ProvingX + RefinedDrivingTrack.WideHalfWidth, ProvingZ + RefinedDrivingTrack.WideMinZ, ProvingZ + RefinedDrivingTrack.WideMaxZ, 12);
            Paved("Gate", ProvingX - 50, ProvingX + 50, ProvingZ + 540, ProvingZ + 644);
            // Cheongryong New Town central plaza apron around the 5-way rotary, and Inman Waterfront marina turnaround plaza.
            Paved("CheongryongPlaza", NewTownX - 38, NewTownX + 38, NewTownZ - 38, NewTownZ + 38, 36);
            Paved("MarinaPlaza", -1016, -944, -404, -326, 14);
            Paved("Runway", RunwayX - 30, RunwayX + 30, az - RunwayHalfLength - 60, az + RunwayHalfLength + 60, 4);
            Paved("FarRunway", FarRunwayX - 30, FarRunwayX + 30, az - RunwayHalfLength - 60, az + RunwayHalfLength + 60, 4);
            Paved("Taxiway", TaxiX - 11.5, TaxiX + 11.5, az - RunwayHalfLength - 30, az + RunwayHalfLength + 30, 4);
            foreach (double z in new[] { -1488.0, -760, 0, 760, 1488 }) Paved("Link", FarRunwayX + 20, TaxiX + 5, az + z - 12, az + z + 12, 4);
            Paved("Apron", TaxiX + 5, TerminalX0 - 1, az - 640, az + 760, 16);
            Paved("Apron", TerminalX0 - 10, -5242 + ax, az + 600, az + 760, 16);
            Paved("CarPark", -5236 + ax, -4884 + ax, az + 40, az + 392, 8);
            Paved("CarPark", -5236 + ax, -4884 + ax, az - 392, az - 40, 8);
            Paved("ParkWay", -5046 + ax, -5034 + ax, az - 420, az - 388, 2);
            Paved("Forecourt", TerminalX1 - 6, -5262 + ax - w.Find(r => r.Name == "Terminal").Half, az - 330, az + 330, 4); p[p.Count - 1].Walk = true;
            pads = p.ToArray(); Here = true;
            near = new Dictionary<(int, int), List<(int, int)>>();
            // Heights: every road follows the land, evenly, and all of them meet level at a crossing.
            foreach (var a in nodes) a.Y = a.Gate >= 0 ? 0 : Math.Max(.1, Ground(a.X, a.Z));
            foreach (var way in ways) Rises(way);
            foreach (var way in ways) for (int i = 0; i < way.Points.Length; i++)
            {
                var q = way.Points[i];
                for (int u = (int)Math.Floor((q.X - Reach) / Cell); u <= (int)Math.Floor((q.X + Reach) / Cell); u++)
                    for (int v = (int)Math.Floor((q.Z - Reach) / Cell); v <= (int)Math.Floor((q.Z + Reach) / Cell); v++)
                    {
                        if (!near.TryGetValue((u, v), out var l)) near.Add((u, v), l = new List<(int, int)>());
                        if (i % 3 == 0 || i == way.Points.Length - 1) l.Add((way.Id, i));
                    }
            }
        }

        // Straights between the corners, each rounded with its radius, as points at even steps.
        private static Point[] Bent(Node a, Node b, double[] bends, out double pace)
        {
            int n = bends.Length / 3 + 2; var c = new double[n, 3]; c[0, 0] = a.X; c[0, 1] = a.Z; c[n - 1, 0] = b.X; c[n - 1, 1] = b.Z;
            for (int i = 0; i < n - 2; i++) for (int k = 0; k < 3; k++) c[i + 1, k] = bends[i * 3 + k];
            var pieces = new List<(double X, double Z, double Dx, double Dz, double Length, double Bend)>(); double x = c[0, 0], z = c[0, 1], all = 0;
            for (int i = 1; i < n; i++)
            {
                double dx = c[i, 0] - c[i - 1, 0], dz = c[i, 1] - c[i - 1, 1], l = Math.Sqrt(dx * dx + dz * dz); dx /= l; dz /= l; double turn = 0, cut = 0;
                if (i < n - 1) { double ex = c[i + 1, 0] - c[i, 0], ez = c[i + 1, 1] - c[i, 1], m = Math.Sqrt(ex * ex + ez * ez); ex /= m; ez /= m; turn = Math.Atan2(dx * ez - dz * ex, dx * ex + dz * ez); cut = c[i, 2] * Math.Tan(Math.Abs(turn) * .5); }
                double run = (c[i, 0] - x) * dx + (c[i, 1] - z) * dz - cut;
                if (run < -1e-6) throw new InvalidOperationException(FormattableString.Invariant($"Bends of a road overlap at {c[i, 0]:F0} {c[i, 1]:F0}"));
                pieces.Add((x, z, dx, dz, run, 0)); all += run; x += dx * run; z += dz * run; if (i == n - 1 || Math.Abs(turn) < 1e-9) continue;
                double bend = Math.Sign(turn) / c[i, 2], arc = c[i, 2] * Math.Abs(turn); pieces.Add((x, z, dx, dz, arc, bend)); all += arc; double q = Math.Cos(turn), s = Math.Sin(turn); x = c[i, 0] + (dx * q - dz * s) * cut; z = c[i, 1] + (dx * s + dz * q) * cut;
            }
            int count = Math.Max(4, (int)Math.Round(all / Step)); pace = all / count; var points = new Point[count + 1]; int at = 0; double from = 0;
            for (int i = 0; i <= count; i++)
            {
                double s = Math.Min(all, i * pace); while (at + 1 < pieces.Count && s > from + pieces[at].Length) from += pieces[at++].Length; var p = pieces[at]; double t = s - from;
                if (p.Bend == 0) { points[i] = new Point { X = p.X + p.Dx * t, Z = p.Z + p.Dz * t, Dx = p.Dx, Dz = p.Dz }; continue; }
                double a_ = t * p.Bend, co = Math.Cos(a_), si = Math.Sin(a_), wx = p.Dx * co - p.Dz * si, wz = p.Dx * si + p.Dz * co, cx = p.X - p.Dz / p.Bend, cz = p.Z + p.Dx / p.Bend;
                points[i] = new Point { X = cx + wz / p.Bend, Z = cz - wx / p.Bend, Dx = wx, Dz = wz };
            }
            return points;
        }

        // The deck rises to the ships' passage between the two tall towers over Inman Bay.
        public const double SpanX = -1850, SpanHigh = 36, SpanHalf = 180;
        private static void Rises(Way way)
        {
            var p = way.Points; int n = p.Length; var y = new double[n]; double level = Math.Min(34, way.Length * .2); int hold = Math.Max(2, (int)(level / way.Pace));
            double steep = way.Kind == Kind.Highway || way.Kind == Kind.RingRoad ? .034 : way.Kind == Kind.Viaduct ? .058 : .055;
            way.BridgeFrom = way.BridgeTo = 0;
            if (way.Name == "Bridge")
            {
                for (int i = 0; i < n; i++) { double s = i * way.Pace; if (way.BridgeFrom == 0 && p[i].X < ShoreX(p[i].Z) + 40) way.BridgeFrom = s; if (IslandEdge(p[i].X, p[i].Z) > -65) way.BridgeTo = s; }
                double a = way.BridgeFrom, b = way.BridgeTo, m = (a + b) * .5;
                for (int i = 0; i < n; i++) if (p[i].X > SpanX) m = i * way.Pace;
                for (int i = 0; i < n; i++)
                {
                    double s = i * way.Pace, up = Smooth((s - a) / Math.Max(120, m - SpanHalf - a)), down = Smooth((b - s) / Math.Max(120, b - m - SpanHalf));
                    double high = s < m ? up : down;
                    y[i] = s < a ? Math.Max(0, Ground(p[i].X, p[i].Z) - .14) * Smooth((s - 60) / 80) : way.B.Y + (SpanHigh - way.B.Y) * high;
                    if (s < a) y[i] *= Smooth((a - s) / 120);
                }
            }
            else if (way.Elevated)
            {
                // Elevated viaduct (고가차도) or high-level river bridge (고가교량): rises smoothly on piers over lower roads/river.
                double a = Math.Min(65, way.Length * .12), b = way.Length - a;
                way.BridgeFrom = a; way.BridgeTo = b;
                double mid = way.Length * .5, flatHalf = Math.Min(85, way.Length * .16);
                for (int i = 0; i < n; i++)
                {
                    double s = i * way.Pace;
                    double up = Smooth((s - a) / Math.Max(140, mid - flatHalf - a));
                    double down = Smooth((b - s) / Math.Max(140, b - mid - flatHalf));
                    double baseY = way.A.Y + (way.B.Y - way.A.Y) * (s / way.Length);
                    y[i] = baseY + way.DeckHeight * (s < mid ? up : down);
                }
            }
            else if (way.Name == "East" && way.A.Gate >= 0)
            {
                // Keep the Eastern mountain tunnel road smooth along the valley floor while the 75m mountain rises above it.
                for (int i = 0; i < n; i++) y[i] = Low + .6 * Smooth((i * way.Pace - 120) / 200) * Smooth((way.Length - i * way.Pace - 80) / 180);
            }
            else for (int i = 0; i < n; i++) y[i] = Math.Max(Low, Ground(p[i].X, p[i].Z));

            if (way.Name != "Bridge" && !way.Elevated)
            {
                for (int i = 0; i < n; i++)
                {
                    double s = i * way.Pace, run = Math.Min(130, way.Length * .35);
                    y[i] = way.A.Y + (y[i] - way.A.Y) * Smooth((s - (way.A.Gate >= 0 ? Rim + 8 : 0) - level) / run);
                    y[i] = way.B.Y + (y[i] - way.B.Y) * Smooth((way.Length - s - level) / run);
                }
                double most = steep * way.Pace;
                for (int i = hold + 1; i < n - hold - 1; i++) y[i] = Math.Max(y[i - 1] - most, Math.Min(y[i - 1] + most, y[i]));
                for (int i = n - hold - 2; i > hold; i--) y[i] = Math.Max(y[i + 1] - most, Math.Min(y[i + 1] + most, y[i]));
            }
            for (int pass = 0; pass < 120; pass++) { var q = (double[])y.Clone(); double Q(int i) => i < 0 ? way.A.Y : i >= n ? way.B.Y : q[i]; for (int i = 0; i < n; i++) y[i] = (Q(i - 2) + 2 * Q(i - 1) + 2 * Q(i) + 2 * Q(i + 1) + Q(i + 2)) / 8; }
            for (int i = 0; i < n; i++) { double s = i * way.Pace; y[i] = way.A.Y + (y[i] - way.A.Y) * Smooth((way.A.Gate >= 0 ? s - Rim - 8 : s) / level); p[i].Y = way.B.Y + (y[i] - way.B.Y) * Smooth((way.Length - s) / level); }
        }

        // ---- the bare land ----

        // Organic West Coast & South-West Inman Bay shoreline.
        public static double ShoreX(double z) =>
            -1260
            + 220 * Smooth((-z - 350) / 1400)
            - 140 * Smooth((z - 450) / 1200)
            + 85 * Math.Sin(z / 490 + .7)
            + 42 * Math.Sin(z / 205 - .2)
            + 18 * Math.Sin(z / 92);

        public const double RiverHalfWidth = 34, RiverLevel = -1.1;
        // Cheongryu River flows from the northeastern mountains through Haetsal Reservoir (3620, 460) and curves south past Solbat-myeon.
        public static double RiverX(double z) =>
            3180
            + 75 * Math.Sin(z / 680 + .4)
            + 28 * Math.Sin(z / 210 - .3)
            + 440 * Math.Exp(-Math.Pow((z - PondZ) / 380, 2));

        public static double RiverDistance(double x, double z)
        {
            double slope = RiverX(z + .5) - RiverX(z - .5);
            return Math.Abs(x - RiverX(z)) / Math.Sqrt(1 + slope * slope);
        }

        // Organic Inman Airport Island signed distance (negative on land, positive in sea).
        public static double IslandEdge(double x, double z)
        {
            double dx = x - IslandX, dz = z - IslandZ;
            double ang = Math.Atan2(dz, dx);
            double wave = 70 * Math.Sin(3 * ang + .6) + 45 * Math.Cos(5 * ang - .4) + 25 * Math.Sin(7 * ang + 1.1);
            double hx = IslandHalfX + 90 + wave * .55, hz = IslandHalfZ + 60 + wave * .45;
            double qx = Math.Abs(dx) - hx + IslandRound, qz = Math.Abs(dz) - hz + IslandRound;
            double a = Math.Max(qx, 0), b = Math.Max(qz, 0);
            return Math.Sqrt(a * a + b * b) + Math.Min(0, Math.Max(qx, qz)) - IslandRound;
        }

        // How much of the mountains round the city stays there: lowered on the east countryside, west coast approach, and south new town.
        internal static double Wooded(double x, double z)
        {
            double w = 1;
            if (x > 2300) w = Math.Min(w, 1 - Smooth((x - 2300) / 350) * (1 - Smooth((Math.Abs(z) - 1650) / 500)));
            if (x < -760) w = Math.Min(w, Math.Max(Smooth((Math.Abs(z - 110) - 330) / 260) * Smooth((x - ShoreX(z) - 10) / 360), 0));
            if (z < -420) w = Math.Min(w, 1 - Smooth((-z - 420) / 340) * (1 - Smooth((Math.Abs(x - 1600) - 2400) / 500)));
            return w;
        }

        private static double Hollow(double d, double from, double to) => Smooth((d - from) / (to - from));

        // The land without roads, without anything built. Smoothly connects SeoulHill to the radial outer districts and west coast.
        public static double Ground(double x, double z)
        {
            double seamX = SpatialCity.EdgeMaxX + 590;
            double seamZ = RingSouth - 420;
            // Massive forested Eastern Mountain Range separating Seoul from Haetsal-myeon (pierced by the 440m East tunnel).
            double mtDx = Math.Abs(x - 2940);
            double mountain = 0;
            if (mtDx < 380 && z > -750)
            {
                double across = Smooth(1 - mtDx / 380.0);
                double ridge = .82 + .22 * Math.Sin(z * .0048 + .5) + .14 * Math.Cos(x * .015 - z * .009) + .08 * Math.Sin(z * .023 + x * .014);
                double flank = Smooth(Math.Min(1, (Math.Abs(z - 110) + 180) / 420.0));
                double southFade = Smooth((z + 750) / 520.0);
                mountain = (84 + 22 * flank) * across * across * ridge * Smooth((1850 - Math.Abs(z)) / 420) * southFade;
            }
            // Haetsal Hill Pass dome (+24m) in the eastern countryside for the scenic hill climb road.
            double hdx = (x - HillPassX) / 290.0, hdz = (z - HillPassZ) / 240.0;
            double hillPass = HillPassHigh * Math.Exp(-(hdx * hdx + hdz * hdz));

            double open = Math.Max(Smooth((x - seamX) / 320), Smooth((seamZ - z) / 340));
            double inlandY;
            if (open <= 0)
            {
                inlandY = SpatialCityScenery.Hill(x, z) + mountain;
            }
            else
            {
                double y = 5.5 * Math.Sin(x / 205 + .3) * Math.Cos(z / 240 + .4) + 3.2 * Math.Sin((x + z) / 150 + 1) + 2;
                // Flatten smoothly for Cheongryong New Town so urban blocks, plazas and streets sit on level urban ground.
                double ntx = Math.Max(0, Math.Abs(x - NewTownX) - 720), ntz = Math.Max(0, Math.Abs(z - (NewTownZ - 80)) - 420);
                double ntOff = Math.Sqrt(ntx * ntx + ntz * ntz);
                y *= Hollow(ntOff, 30, 240);

                double cx = Math.Max(0, Math.Abs(x - CircuitX) - CircuitHalfX), cz = z < CircuitZ ? Math.Max(0, CircuitZ - CircuitSouth - z) : Math.Max(0, z - CircuitZ - CircuitNorth), off = Math.Sqrt(cx * cx + cz * cz);
                y *= Hollow(off, 20, 260);
                if (off < CircuitFade) { ToCircuit(x, z, out double lx, out double lz); y += Circuit.Hills(lx, lz, out _, out _) * (1 - Smooth(off / CircuitFade)); }
                double px = Math.Max(0, Math.Abs(x - ProvingX) - RefinedDrivingTrack.WideHalfWidth), pz = Math.Max(0, Math.Max(ProvingZ + RefinedDrivingTrack.WideMinZ - z, z - ProvingZ - RefinedDrivingTrack.WideMaxZ));
                double pOff = Math.Sqrt(px * px + pz * pz);
                y *= Hollow(pOff, 14, 200);
                double d = Math.Sqrt((x - PondX) * (x - PondX) + (z - PondZ) * (z - PondZ));
                y = y * Hollow(d, PondR + 20, PondR + 170) - 3.6 * (1 - Smooth((d - PondR + 22) / 34));
                double river = 1 - Smooth((RiverDistance(x, z) - 18) / 64);
                y -= 5.2 * river;
                double far = Math.Max(Math.Max(Smooth((z - 1880) / 560), Smooth((-2620 - z) / 560)), Smooth((x - 5380) / 340));
                double wave = .72 + .2 * Math.Sin(x * .0083 + z * .0051 + 1) + .12 * Math.Sin(x * .021 - z * .0157) + .06 * Math.Sin(z * .043 + x * .031);
                if (z > 0) far *= Hollow(off, 20, 200);
                if (z < -1200) far *= Hollow(pOff, 20, 220);
                double outerY = Low + y * open * (1 - far) + 135 * far * wave + mountain + hillPass * open;
                inlandY = open >= 1 ? outerY : SpatialCityScenery.Hill(x, z) * (1 - open) + outerY * open + mountain * (1 - open);
            }
            double shore = x - ShoreX(z);
            if (shore >= 260) return inlandY;
            double shelf = Math.Max(-9, Low + .14 + Math.Min(0, shore) * .055);
            double coastY = shore > 0 ? shelf + (inlandY - shelf) * Smooth(shore / 260) : shelf;
            double isle = IslandEdge(x, z);
            double up = isle < -62 ? Low : isle < 0 ? -2.6 + (Low + 2.6) * Smooth(-isle / 62) : Math.Max(-9, -2.6 - isle * .06);
            return Math.Max(coastY, up);
        }
        private const double Low = .1;

        // ---- the roads ----

        public static bool Beyond(double x, double z) => Here && (x > RingEast + Rim || x < RingWest - Rim || z < RingSouth - Rim);
        public static bool AtGate(double x, double z) => Here && (
            Math.Abs(z - GateZ) < 50 && (x > RingEast - 2 && x < RingEast + Rim + 2 || x < RingWest + 2 && x > RingWest - Rim - 2)
            || Math.Abs(x - SouthGateX) < 50 && z < RingSouth + 2 && z > RingSouth - Rim - 2);
        public static bool NearRoad(double x, double z, double room) => Here && (x > RingEast + 2 || x < RingWest - 2 || z < RingSouth - 2) && Edge(x, z, out _, out _) < room;
        public static bool Open(double x, double z, double room = 0)
        {
            if (!Here || x < West + 20 || x > East - 20 || z < South + 20 || z > North - 20) return false;
            double pondX = x - PondX, pondZ = z - PondZ;
            if ((RiverDistance(x, z) < RiverHalfWidth || pondX * pondX + pondZ * pondZ < PondR * PondR) && Edge(x, z, out _, out _) > 0) return false;
            if (x > RingEast - 20 && x < 3050 && z > RingSouth - 20) return Math.Abs(z - GateZ) < 90;
            if (x < RingWest + 20 && x > ShoreX(z) + 50 && z > RingSouth - 20) return Math.Abs(z - GateZ) < 90 || InWaterfront(x, z);
            if (z < RingSouth + 20 && z > -760 && x > ShoreX(z) + 50 && x < 3050) return Math.Abs(x - SouthGateX) < 90 || InNewTown(x, z);
            if (x <= ShoreX(z) + 50) return Rise(x, z) > Sea - 1.1;
            return true;
        }
        private static bool Slot(Way w, int best, double x, double z, out double s, out double left, out double y, out double tx, out double tz, out double rise)
        {
            s = left = y = tx = tz = rise = 0; var p = w.Points; int lo = Math.Max(0, best - 3), hi = Math.Min(p.Length - 2, best + 2); double far = 1e18;
            for (int i = lo; i <= hi; i++)
            {
                var a = p[i]; var b = p[i + 1]; double f0 = (x - a.X) * a.Dx + (z - a.Z) * a.Dz, f1 = (x - b.X) * b.Dx + (z - b.Z) * b.Dz; if (f0 < 0 && i > 0 || f1 > 0 && i < p.Length - 2) continue;
                double k = f0 <= 0 ? 0 : f1 >= 0 ? 1 : f0 / (f0 - f1), qx = x - a.X - (b.X - a.X) * k, qz = z - a.Z - (b.Z - a.Z) * k, d = qx * qx + qz * qz; if (d >= far) continue;
                far = d; s = (i + k) * w.Pace; y = a.Y + (b.Y - a.Y) * k; rise = (b.Y - a.Y) / w.Pace; tx = a.Dx + (b.Dx - a.Dx) * k; tz = a.Dz + (b.Dz - a.Dz) * k; double l = Math.Sqrt(tx * tx + tz * tz); tx /= l; tz /= l; left = (tx * qz - tz * qx) < 0 ? -Math.Sqrt(d) : Math.Sqrt(d);
            }
            return far < 1e17;
        }
        // The nearest road: which, metres along it and to the left of its middle. False when none is within reach.
        public static bool Find(double x, double z, out Way way, out double s, out double left)
        {
            way = null; s = left = 0; if (!Here || !near.TryGetValue(((int)Math.Floor(x / Cell), (int)Math.Floor(z / Cell)), out var list)) return false; double least = double.PositiveInfinity;
            for (int k = 0; k < list.Count;)
            {
                int id = list[k].Way, best = -1; double far = Reach * Reach;
                for (; k < list.Count && list[k].Way == id; k++) { var q = ways[id].Points[list[k].At]; double d = (x - q.X) * (x - q.X) + (z - q.Z) * (z - q.Z); if (d < far) { far = d; best = list[k].At; } }
                if (best < 0 || !Slot(ways[id], best, x, z, out double s_, out double l_, out _, out _, out _, out _)) continue;
                double e = Math.Abs(l_) - ways[id].Half; if (e >= least) continue; least = e; way = ways[id]; s = s_; left = l_;
            }
            return way != null;
        }
        public static void At(Way w, double s, double left, out double x, out double z, out double y, out double tx, out double tz)
        {
            var p = w.Points; double k = Math.Max(0, Math.Min(p.Length - 1.0001, s / w.Pace)); int i = (int)k; k -= i; var a = p[i]; var b = p[i + 1];
            tx = a.Dx + (b.Dx - a.Dx) * k; tz = a.Dz + (b.Dz - a.Dz) * k; double l = Math.Sqrt(tx * tx + tz * tz); tx /= l; tz /= l;
            x = a.X + (b.X - a.X) * k - tz * left; z = a.Z + (b.Z - a.Z) * k + tx * left; y = a.Y + (b.Y - a.Y) * k;
        }
        private static void Join(ref double a, ref double ax, ref double az, double b, double bx, double bz, double r)
        {
            if (a < r && b < r && (a > 0 || b > 0 || a > -r && b > -r) && Math.Abs(ax * bx + az * bz) < .8) { double p = r - a, q = r - b, l = Math.Sqrt(p * p + q * q), at = r - l; if (at < Math.Min(a, b)) { ax = (p * ax + q * bx) / l; az = (p * az + q * bz) / l; a = at; return; } }
            if (b < a) { a = b; ax = bx; az = bz; }
        }
        private static double Of(Pad p, double x, double z, out double gx, out double gz)
        {
            double px = x - (p.X0 + p.X1) * .5, pz = z - (p.Z0 + p.Z1) * .5, r = p.Round, qx = Math.Abs(px) - (p.X1 - p.X0) * .5 + r, qz = Math.Abs(pz) - (p.Z1 - p.Z0) * .5 + r, sx = px < 0 ? -1 : 1, sz = pz < 0 ? -1 : 1;
            if (qx > 0 && qz > 0) { double l = Math.Sqrt(qx * qx + qz * qz); gx = sx * qx / l; gz = sz * qz / l; return l - r; }
            if (qx > qz) { gx = sx; gz = 0; return qx - r; }
            gx = 0; gz = sz; return qz - r;
        }
        public static double Edge(double x, double z, out double gx, out double gz) => Edge(x, z, false, out gx, out gz);
        public static double Kerb(double x, double z, out double gx, out double gz) => Edge(x, z, true, out gx, out gz);
        private static double Edge(double x, double z, bool cars, out double gx, out double gz)
        {
            double best = Reach; gx = 1; gz = 0; if (!Here) return best;
            if (near.TryGetValue(((int)Math.Floor(x / Cell), (int)Math.Floor(z / Cell)), out var list)) for (int k = 0; k < list.Count;)
            {
                int id = list[k].Way, at = -1; double far = Reach * Reach;
                for (; k < list.Count && list[k].Way == id; k++) { var q = ways[id].Points[list[k].At]; double d = (x - q.X) * (x - q.X) + (z - q.Z) * (z - q.Z); if (d < far) { far = d; at = list[k].At; } }
                if (at < 0 || !Slot(ways[id], at, x, z, out double s, out double left, out _, out double tx, out double tz, out _)) continue;
                var w = ways[id];
                double e = Math.Abs(left) - w.Half, side = left < 0 ? -1 : 1, nx = -tz * side, nz = tx * side;
                if (s <= 0 || s >= w.Length)
                {
                    var q = w.Points[s <= 0 ? 0 : w.Points.Length - 1];
                    double on = (x - q.X) * q.Dx + (z - q.Z) * q.Dz, off = (x - q.X) * -q.Dz + (z - q.Z) * q.Dx;
                    e = Math.Max(Math.Abs(off) - w.Half, Math.Abs(on));
                    if (Math.Abs(on) > Math.Abs(off) - w.Half) { nx = q.Dx * Math.Sign(on); nz = q.Dz * Math.Sign(on); }
                    else { nx = -q.Dz * Math.Sign(off); nz = q.Dx * Math.Sign(off); }
                }
                Join(ref best, ref gx, ref gz, e, nx, nz, Fillet);
            }
            foreach (var p in pads)
            {
                if (cars && p.Walk || x < p.X0 - Reach || x > p.X1 + Reach || z < p.Z0 - Reach || z > p.Z1 + Reach) continue;
                double e = Of(p, x, z, out double nx, out double nz); Join(ref best, ref gx, ref gz, e, nx, nz, 8);
            }
            return best;
        }
        // The ground as it is: surface roads pull terrain smoothly, while bridges & elevated viaducts stay suspended over natural ground.
        public static double Rise(double x, double z)
        {
            double y = Ground(x, z);
            if (x < RingEast + 110 && x > RingWest - 110 && z > RingSouth - 110) y = Math.Max(y, SpatialCityScenery.Base);
            double sum = 0, high = 0, least = 1e9;
            if (near.TryGetValue(((int)Math.Floor(x / Cell), (int)Math.Floor(z / Cell)), out var list)) for (int k = 0; k < list.Count;)
            {
                int id = list[k].Way, at = -1; double far = Reach * Reach;
                for (; k < list.Count && list[k].Way == id; k++) { var q = ways[id].Points[list[k].At]; double d = (x - q.X) * (x - q.X) + (z - q.Z) * (z - q.Z); if (d < far) { far = d; at = list[k].At; } }
                if (at < 0 || !Slot(ways[id], at, x, z, out double s, out double left, out double road, out _, out _, out _)) continue;
                var w = ways[id]; double e = Math.Max(0, Math.Sqrt(Math.Max(0, left * left)) - w.Half);
                // Bridges and elevated viaducts leave the ground below untouched without a slope kink at BridgeFrom/BridgeTo.
                if (w.Elevated || w.OnBridge(s) && e > .8) continue;
                if (e > 42) continue; double share = 1 / (e * e + .004) * Smooth((42 - e) / 22); sum += share; high += share * road; least = Math.Min(least, e);
            }
            if (sum > 0) y += (high / sum - y) * (1 - Smooth((least - Verge) / Blend));
            foreach (var p in pads)
            {
                if (x < p.X0 - Blend || x > p.X1 + Blend || z < p.Z0 - Blend || z > p.Z1 + Blend || p.Sloped) continue;
                double e = Of(p, x, z, out _, out _); y += (PadY - y) * (1 - Smooth((e - 1) / (Blend - 2)));
            }
            return y;
        }

        // ---- what carries the wheels ----

        private static SpatialTerrain ramps;
        private static SpatialTerrain Ramps => ramps ??= new RefinedDrivingTrack(RefinedDrivingTrack.Mode.CrashArea).Terrain;
        private static double Kerbed(double x, double z) => 1 - Smooth((Math.Max(Math.Max(x - RingEast, RingWest - x), RingSouth - z) - Rim) / 6);
        private static double Top(double x, double z)
        {
            double y = Rise(x, z), k = Kerbed(x, z); if (k <= 0) return y;
            double t = .5 + Edge(x, z, out _, out _) / SpatialCity.CurbWidth;
            return y + (SpatialCity.CurbHeight * Smooth(t) - y) * k;
        }
        public static double Height(double x, double z, out double dx, out double dz)
        {
            dx = dz = 0;
            if (Level(x, z, .5, out double y)) return y;
            if (OnProving(x, z)) { double h = Ramps.Height(x - ProvingX, z - ProvingZ, out dx, out dz); return PadY + h; }
            const double e = .05;
            if (Find(x, z, out var w, out double s, out double left) && Math.Abs(left) < w.Half - .1 && Kerbed(x, z) <= 0 && s > 40 && s < w.Length - 40)
            {
                At(w, s, 0, out _, out _, out y, out double tx, out double tz);
                At(w, s + 1, 0, out _, out _, out double y1, out _, out _);
                At(w, s - 1, 0, out _, out _, out double y0, out _, out _);
                double rise = (y1 - y0) * .5; dx = tx * rise; dz = tz * rise; return y;
            }
            y = Top(x, z); dx = (Top(x + e, z) - Top(x - e, z)) / (2 * e); dz = (Top(x, z + e) - Top(x, z - e)) / (2 * e);
            if (OnCircuit(x, z))
            {
                ToCircuit(x, z, out double lx, out double lz);
                double kerb = Circuit.Height(lx, lz, out double ax, out double az) - Circuit.Hills(lx, lz, out double bx, out double bz);
                if (kerb != 0) { y += kerb; dx -= ax - bx; dz -= az - bz; }
            }
            return y;
        }
        public const double PadY = Low;
        public static bool Level(double x, double z, double reach, out double y)
        {
            y = PadY;
            if (x < IslandX + IslandHalfX + 120 && IslandEdge(x, z) < -90 - reach)
                return x < -3990 + AirportShiftX - reach || Math.Abs(z - IslandZ) > 70 + reach;
            if (!OnProving(x - reach - 1, z - reach - 1) || !OnProving(x + reach + 1, z + reach + 1)) return false;
            double lx = x - ProvingX, lz = z - ProvingZ;
            return !(Math.Abs(lx) < 40 + reach && lz > 30 - reach && lz < 90 + reach);
        }
        public static float Grip(double x, double z)
        {
            if (Edge(x, z, out _, out _) < .15) return 1;
            if (OnCircuit(x, z)) { ToCircuit(x, z, out double lx, out double lz); return Circuit.Grip(lx, lz); }
            return SpatialTerrain.GrassGrip + .05f;
        }
    }
}
