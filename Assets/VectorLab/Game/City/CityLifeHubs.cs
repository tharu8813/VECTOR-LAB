using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Living citizens at Seoul's major hubs (Inman Airport & Gwanghwamun / Gyeongbokgung Palace).
    // Every citizen here is a real goal-driven Person agent who walks between check-in counters, gates,
    // cafes, benches, statues, courtyards, and curbsides, reacts to rain, cars, horns, and the player,
    // and never stands frozen as a static mannequin (Living Citizens Rule).
    public sealed partial class CityLife
    {
        internal sealed class HubSpot_
        {
            public int Hub;
            public TrafficVector P;
            public double Facing, From, To;
            public Act Do;
            public bool Inside;
            public Load Give;
            public Person By;
        }
        public sealed partial class Person
        {
            public bool Hub;
            internal int HubId;
            internal HubSpot_ HubSpot;
            internal double HubMoved, HubClosest, HubLane;
        }
        private sealed class HubZone_
        {
            public int Id;
            public TrafficVector Center;
            public double Wake, Sleep;
            public int Count;
            public bool Awake;
            public readonly List<Person> Citizens = new List<Person>();
            public readonly List<HubSpot_> Spots = new List<HubSpot_>();
            public Task<Walkable> Grid;
            public Func<Walkable> Survey;
            public Func<int> Wanted;
            public Action<Person> PlaceHeight;
        }
        private readonly List<HubZone_> hubZones = new List<HubZone_>();
        private readonly List<Person> overpassWalkers = new List<Person>();
        private TrafficRandom hubRand;

        private void LayHubs(int seed, int people)
        {
            hubZones.Clear();
            overpassWalkers.Clear();
            if (people <= 0) return;
            hubRand = new TrafficRandom(seed + 2300);
            if (OuterLand.Here)
            {
                LayAirportHub();
                LayRuralHub(3, OuterLand.SunnyX, OuterLand.SunnyZ, 9600);
                LayRuralHub(4, OuterLand.PineX, OuterLand.PineZ, 9700);
                LayNewTownHub();
                LayWaterfrontHub();
            }
            if (SpatialCity.Seoul)
            {
                LayGwanghwamunHub();
                LayTerminalHub();
                LayOverpassCitizens();
            }
        }

        private void LayAirportHub()
        {
            double ax = OuterLand.AirportShiftX, az = OuterLand.AirportShiftZ;
            var zone = new HubZone_
            {
                Id = 0,
                Center = new TrafficVector(-5340 + ax, az),
                Wake = 540,
                Sleep = 640,
                Count = 40,
                Wanted = () =>
                {
                    double h = Hour;
                    return h >= 6 && h < 23 ? 40 : 16;
                },
                PlaceHeight = p =>
                {
                    p.Depth = 0;
                    p.DepthBefore = 0;
                    p.Within = p.Position.X < OuterLand.TerminalX1 - 0.3;
                }
            };
            void Add(double x, double z, double facing, Act act, double from, double to, bool inside, Load give = Load.None) =>
                zone.Spots.Add(new HubSpot_ { Hub = 0, P = new TrafficVector(x + ax, z + az), Facing = facing, Do = act, From = from, To = to, Inside = inside, Give = give });

            // Forecourt curbside pickup/drop-off & waiting areas outside the 6 open sliding doors.
            for (int k = -3; k <= 3; k++)
            {
                double z = k * 24;
                Add(-5294.5, z, Math.PI, Act.View, 6, 18, false);
                Add(-5285.5, z + 8, 0, Act.View, 8, 22, false);
            }
            // Central information desk (east & west faces).
            foreach (double z in new[] { -4.0, 0, 4.0 })
            {
                Add(-5317.2, z, Math.PI, Act.Serve, 8, 20, true);
                Add(-5326.8, z, 0, Act.Serve, 8, 20, true);
            }
            // Four check-in islands (north and south faces of each counter).
            foreach (double cz in new[] { -62.0, -22, 22, 62 })
            {
                foreach (double cx in new[] { -5356.0, -5348, -5340 })
                {
                    Add(cx, cz - 5.2, Math.PI * .5, Act.Serve, 10, 26, true);
                    Add(cx, cz + 5.2, -Math.PI * .5, Act.Serve, 10, 26, true);
                }
            }
            // Security screening queues.
            foreach (double sz in new[] { -42.0, -26, -10, 10, 26, 42 })
                Add(-5383.5, sz, Math.PI, Act.Serve, 9, 20, true);
            // Terminal Cafe (south wing) & Duty-Free Shops (north wing).
            foreach (double cx in new[] { -5364.0, -5352, -5340, -5330 })
            {
                Add(cx, -77.5, -Math.PI * .5, Act.Serve, 10, 24, true, Load.Cup);
                Add(cx, 77.5, Math.PI * .5, Act.Browse, 10, 26, true, Load.Bag);
            }
            // Concourse lounge benches (east & west faces).
            foreach (double bz in new[] { -48.0, -44, -40, 40, 44, 48 })
            {
                Add(-5314.6, bz, 0, Act.Sit, 22, 65, true);
                Add(-5323.4, bz, Math.PI, Act.Sit, 22, 65, true);
            }
            // Panoramic apron windows overlooking parked airliners.
            for (double z = -66; z <= 66; z += 16.5)
                Add(-5398.5, z, Math.PI, Act.View, 12, 34, true);

            zone.Survey = () =>
            {
                var near = new int[64];
                double padY = OuterLand.Rise(-5340 + ax, az);
                return new Walkable(-5412 + ax, -88 + az, -5274 + ax, 88 + az, 0.85, (x, z) =>
                {
                    double lx = x - ax, lz = z - az;
                    if (lx < -5410 || lx > -5276 || Math.Abs(lz) > 86) return 0;
                    var p = new TrafficVector(x, z);
                    int n = solids.Select(x, z, .36f, near);
                    for (int i = 0; i < n; i++)
                    {
                        var b = solids.Box(near[i]);
                        if (b.Max.y > padY + .35 && b.Min.y < padY + 1.85 && FootWorld.Touch(b, p, .36, out _, out _)) return 0;
                    }
                    // Keep forecourt crosswalk / curb navigable with slight preference for concourse & sidewalk.
                    return lx > -5291 && lx < -5283 ? 2 : 1;
                });
            };
            SpawnHubCitizens(zone, 8200, true);
            hubZones.Add(zone);
        }

        // Active countryside villagers walking between village hall, pavilion, market, bus stop, and farmhouses (Living Citizens Rule).
        private void LayRuralHub(int id, double cx, double cz, int seed)
        {
            var zone = new HubZone_
            {
                Id = id,
                Center = new TrafficVector(cx, cz),
                Wake = 320,
                Sleep = 400,
                Count = 10,
                Wanted = () =>
                {
                    double h = Hour;
                    return h >= 7.0 && h < 20.5 ? 10 : 4;
                },
                PlaceHeight = p => { p.Depth = 0; p.DepthBefore = 0; p.Within = false; }
            };
            void Add(double x, double z, double facing, Act act, double from, double to, Load give = Load.None)
            {
                zone.Spots.Add(new HubSpot_ { Hub = id, P = new TrafficVector(x, z), Facing = facing, Do = act, From = from, To = to, Inside = false, Give = give });
            }
            // Gather real outdoor front-yard / village-square spots from the countryside buildings in this village.
            foreach (var b in SpatialCityScenery.OuterBuildings)
            {
                if (Math.Abs(b.At.x - cx) > 120 || Math.Abs(b.At.z - cz) > 120) continue;
                if (b.Kind != SpatialCityScenery.Rural.Hall && b.Kind != SpatialCityScenery.Rural.Pavilion &&
                    b.Kind != SpatialCityScenery.Rural.Market && b.Kind != SpatialCityScenery.Rural.BusStop &&
                    b.Kind != SpatialCityScenery.Rural.House && b.Kind != SpatialCityScenery.Rural.OldHouse) continue;
                var front = b.To(0, 0, b.Deep * .5f + 2.0f);
                var face = b.To(0, 0, 1) - b.At;
                double ang = Math.Atan2(face.z, face.x);
                var act = b.Kind == SpatialCityScenery.Rural.Pavilion || b.Kind == SpatialCityScenery.Rural.BusStop ? Act.Sit
                    : b.Kind == SpatialCityScenery.Rural.Market ? Act.Browse : Act.Chat;
                var give = b.Kind == SpatialCityScenery.Rural.Market ? Load.Bag : Load.None;
                Add(front.x, front.z, ang + Math.PI, act, 14, 42, give);
            }
            if (zone.Spots.Count < 4)
            {
                for (int k = 0; k < 8; k++)
                {
                    double a = k * Math.PI * .25;
                    Add(cx + Math.Cos(a) * 18, cz + Math.Sin(a) * 18, a + Math.PI, Act.Chat, 12, 32);
                }
            }
            double x0 = cx - 135, x1 = cx + 135, z0 = cz - 135, z1 = cz + 135;
            zone.Survey = () =>
            {
                var near = new int[32];
                return new Walkable(x0, z0, x1, z1, 1.4, (x, z) =>
                {
                    if (x < x0 + 2 || x > x1 - 2 || z < z0 + 2 || z > z1 - 2) return 0;
                    var p = new TrafficVector(x, z);
                    double gy = OuterLand.Rise(x, z);
                    int n = solids.Select(x, z, .45f, near);
                    for (int i = 0; i < n; i++)
                    {
                        var box = solids.Box(near[i]);
                        if (box.Max.y > gy + .4 && box.Min.y < gy + 1.9 && FootWorld.Touch(box, p, .42, out _, out _)) return 0;
                    }
                    // Prefer road shoulders / village lanes over deep fields.
                    double edge = OuterLand.Edge(x, z, out _, out _);
                    return edge < 0 ? 3 : edge < 4.5 ? 1 : 2;
                });
            };
            SpawnHubCitizens(zone, seed, false);
            hubZones.Add(zone);
        }

        // Active Cheongryong New Town citizens strolling boulevards, commercial plazas, cafes, benches, and the 5-way rotary (Living Citizens Rule).
        private void LayNewTownHub()
        {
            double cx = OuterLand.NewTownX, cz = OuterLand.NewTownZ;
            var zone = new HubZone_
            {
                Id = 5,
                Center = new TrafficVector(cx, cz),
                Wake = 420,
                Sleep = 520,
                Count = 22,
                Wanted = () =>
                {
                    double h = Hour;
                    return h >= 7.0 && h < 22.0 ? 22 : h >= 5.5 && h < 23.5 ? 12 : 6;
                },
                PlaceHeight = p => { p.Depth = 0; p.DepthBefore = 0; p.Within = false; }
            };
            void Add(double x, double z, double facing, Act act, double from, double to, Load give = Load.None)
            {
                if (OuterLand.Edge(x, z, out _, out _) < 0.6) return;
                zone.Spots.Add(new HubSpot_ { Hub = 5, P = new TrafficVector(x, z), Facing = facing, Do = act, From = from, To = to, Inside = false, Give = give });
            }

            // Rotary plaza promenade spots between the 5 converging avenues.
            foreach (double deg in new[] { 15.0, 68, 125, 152, 212, 240, 305, 332 })
            {
                double rad = deg * Math.PI / 180.0;
                double px = cx + Math.Cos(rad) * 42.5, pz = cz + Math.Sin(rad) * 42.5;
                var act = ((int)deg % 3 == 0) ? Act.Sit : ((int)deg % 2 == 0) ? Act.Chat : Act.View;
                Add(px, pz, rad + Math.PI, act, 14, 38);
            }
            // Commercial avenue sidewalks along North (South), South (CheongryongSouth), East & West boulevards.
            foreach (double d in new[] { 58.0, 96, 134 })
            {
                foreach (int s in new[] { -1, 1 })
                {
                    // North & South avenue sidewalks (storefronts, cafes, benches).
                    Add(cx + s * 11.5, cz + d, s > 0 ? 0 : Math.PI, d < 80 ? Act.Serve : Act.Browse, 10, 28, d < 80 ? Load.Cup : Load.Bag);
                    Add(cx + s * 11.5, cz - d, s > 0 ? 0 : Math.PI, d > 110 ? Act.Sit : Act.Chat, 14, 36);
                    // East & West avenue sidewalks.
                    Add(cx + d, cz + s * 11.5, s > 0 ? Math.PI * .5 : -Math.PI * .5, d < 80 ? Act.Browse : Act.Chat, 10, 30, d < 80 ? Load.Bag : Load.None);
                    Add(cx - d, cz + s * 11.5, s > 0 ? Math.PI * .5 : -Math.PI * .5, d > 110 ? Act.Sit : Act.Serve, 12, 34, d > 110 ? Load.None : Load.Cup);
                }
            }
            // Gather any outdoor building front spots placed inside Cheongryong New Town.
            foreach (var b in SpatialCityScenery.OuterBuildings)
            {
                if (Math.Abs(b.At.x - cx) > 155 || Math.Abs(b.At.z - cz) > 155) continue;
                var front = b.To(0, 0, b.Deep * .5f + 2.2f);
                var face = b.To(0, 0, 1) - b.At;
                Add(front.x, front.z, Math.Atan2(face.z, face.x) + Math.PI, Act.Browse, 10, 28, Load.Bag);
            }

            double x0 = cx - 165, x1 = cx + 165, z0 = cz - 165, z1 = cz + 165;
            zone.Survey = () =>
            {
                var near = new int[48];
                return new Walkable(x0, z0, x1, z1, 1.4, (x, z) =>
                {
                    if (x < x0 + 2 || x > x1 - 2 || z < z0 + 2 || z > z1 - 2) return 0;
                    var p = new TrafficVector(x, z);
                    double gy = OuterLand.Rise(x, z);
                    int n = solids.Select(x, z, .42f, near);
                    for (int i = 0; i < n; i++)
                    {
                        var box = solids.Box(near[i]);
                        if (box.Max.y > gy + .4 && box.Min.y < gy + 1.9 && FootWorld.Touch(box, p, .40, out _, out _)) return 0;
                    }
                    double edge = OuterLand.Edge(x, z, out _, out _);
                    return edge < 0.5 ? 5 : edge < 9.0 ? 1 : 2;
                });
            };
            SpawnHubCitizens(zone, 12400, false);
            hubZones.Add(zone);
        }

        // Active Inman Waterfront Town citizens strolling the bayfront promenade, cafes, and marina plaza (Living Citizens Rule).
        private void LayWaterfrontHub()
        {
            double cx = OuterLand.WaterfrontX, cz = OuterLand.WaterfrontZ;
            var zone = new HubZone_
            {
                Id = 6,
                Center = new TrafficVector(cx, cz),
                Wake = 380,
                Sleep = 480,
                Count = 14,
                Wanted = () =>
                {
                    double h = Hour;
                    return h >= 7.0 && h < 21.5 ? 14 : h >= 6.0 && h < 23.0 ? 8 : 4;
                },
                PlaceHeight = p => { p.Depth = 0; p.DepthBefore = 0; p.Within = false; }
            };
            void Add(double x, double z, double facing, Act act, double from, double to, Load give = Load.None)
            {
                if (OuterLand.Rise(x, z) < OuterLand.Sea + 1.5 || OuterLand.Edge(x, z, out _, out _) < 0.6) return;
                zone.Spots.Add(new HubSpot_ { Hub = 6, P = new TrafficVector(x, z), Facing = facing, Do = act, From = from, To = to, Inside = false, Give = give });
            }

            // Bayfront promenade (west side of CoastBlvd overlooking Inman Bay) & waterfront cafes (east side).
            foreach (double z in new[] { -95.0, -135, -175, -215, -255, -295 })
            {
                Add(-995.5, z, Math.PI, z < -200 ? Act.Sit : Act.View, 14, 38);
                Add(-1005.5, z + 10, Math.PI, Act.Chat, 12, 32);
                Add(-963.5, z, 0, z > -180 ? Act.Serve : Act.Browse, 10, 28, z > -180 ? Load.Cup : Load.Bag);
                Add(-952.5, z - 8, Math.PI, Act.Sit, 16, 42, Load.Cup);
            }
            // Southern marina turnaround terrace.
            Add(-996.0, -322.0, -Math.PI * .75, Act.View, 14, 36);
            Add(-962.0, -322.0, -Math.PI * .25, Act.Chat, 12, 30);

            double x0 = cx - 110, x1 = cx + 90, z0 = cz - 180, z1 = cz + 150;
            zone.Survey = () =>
            {
                var near = new int[48];
                return new Walkable(x0, z0, x1, z1, 1.35, (x, z) =>
                {
                    if (x < x0 + 2 || x > x1 - 2 || z < z0 + 2 || z > z1 - 2) return 0;
                    double gy = OuterLand.Rise(x, z);
                    if (gy < OuterLand.Sea + 1.2) return 0;
                    var p = new TrafficVector(x, z);
                    int n = solids.Select(x, z, .42f, near);
                    for (int i = 0; i < n; i++)
                    {
                        var box = solids.Box(near[i]);
                        if (box.Max.y > gy + .4 && box.Min.y < gy + 1.9 && FootWorld.Touch(box, p, .40, out _, out _)) return 0;
                    }
                    double edge = OuterLand.Edge(x, z, out _, out _);
                    return edge < 0.5 ? 5 : edge < 12.0 ? 1 : 2;
                });
            };
            SpawnHubCitizens(zone, 13200, false);
            hubZones.Add(zone);
        }

        private void LayGwanghwamunHub()
        {
            SpatialCity.Block palace = null, square = null;
            foreach (var b in SpatialCity.Blocks)
            {
                if (b.Use != SpatialCity.District.Landmark) continue;
                if (b.Z1 > 300) palace = b;
                else if (b.Z0 > -300 && b.Z1 < 300 && b.I0 != 24) square = b;
            }
            if (palace == null) return;
            double m = SpatialCity.RoadX[25];
            double z0 = palace.Z0 + palace.Walk, z1 = palace.Z1 - palace.Walk;
            double gate = z0 + 21, g0 = gate - 6.4, g1 = gate + 6.4, second = gate + 48, far = z1 - 72, hall = far - 34, front = z0 + 3.2;
            double minZ = square != null ? square.Z0 + square.Walk + 3 : z0 - 6;
            double maxZ = Math.Min(z1 - 6, hall - 6);

            var zone = new HubZone_
            {
                Id = 1,
                Center = new TrafficVector(m, z0 - 15),
                Wake = 460,
                Sleep = 560,
                Count = 36,
                Wanted = () =>
                {
                    double h = Hour;
                    return h >= 8.5 && h < 21.5 ? 36 : h >= 21.5 || h >= 6.5 ? 18 : 8;
                },
                PlaceHeight = p =>
                {
                    double here = SpatialCity.Height(p.Position.X, p.Position.Z, out _, out _);
                    double floor = SpatialCityScenery.VisitorFloor((float)p.Position.X, (float)(here + p.Depth + .35), (float)p.Position.Z);
                    p.Depth = double.IsNaN(floor) ? 0 : Math.Max(0, floor - here);
                    p.Within = false;
                }
            };
            void Add(double x, double z, double facing, Act act, double from, double to, Load give = Load.None) =>
                zone.Spots.Add(new HubSpot_ { Hub = 1, P = new TrafficVector(x, z), Facing = facing, Do = act, From = from, To = to, Inside = false, Give = give });

            // Gwanghwamun Gate front terrace, Haetae viewing, notice boards, and plaza benches.
            foreach (double dx in new[] { -26.0, -16, -8.5, 0, 8.5, 16, 26 })
                Add(m + dx, front + 3.5, Math.PI * .5, Act.View, 10, 28);
            foreach (int i in new[] { -1, 1 })
            {
                Add(m + i * 28, g0 - 3.2, Math.PI * .5, Act.View, 10, 24);
                Add(m + i * 34, g0 - 3.6, -Math.PI * .5, Act.Sit, 20, 60);
                Add(m + i * 20, g0 - 6.8, Math.Atan2(g0 - 3.4 - (g0 - 6.8), i * 1.5), Act.View, 9, 22);
            }
            Add(m - 41, g0 - 3.6, -Math.PI * .5, Act.Sit, 20, 60);
            // Palace ticket booth & outer courtyard (inside the 3 vaulted arches of Gwanghwamun).
            Add(m + 25.5, gate + 13.5, 0, Act.Serve, 8, 18);
            foreach (double dx in new[] { -20.0, -8.5, 0, 8.5, 20 })
                Add(m + dx, g1 + 14, Math.PI * .5, Act.View, 10, 26);
            // Inner courtyard & Throne Hall (Geunjeongjeon) viewing spots.
            foreach (double dx in new[] { -26.0, -12, 0, 12, 26 })
            {
                Add(m + dx, second + 16, Math.PI * .5, Act.View, 12, 32);
                Add(m + dx, hall - 22, Math.PI * .5, Act.View, 14, 36);
            }
            // Gwanghwamun Square (King Sejong & Admiral Yi statues and plaza promenade).
            if (square != null)
            {
                double sx0 = square.X0 + square.Walk, sz0 = square.Z0 + square.Walk, sz1 = square.Z1 - square.Walk;
                double mx = sx0 + 17, kz = sz1 - 45, az = sz0 + 24;
                foreach (double dx in new[] { -7.5, -2.5, 2.5, 7.5 })
                {
                    Add(mx + dx, kz - 11, Math.PI * .5, Act.View, 12, 32);
                    Add(mx + dx, az + 9, -Math.PI * .5, Act.View, 10, 28);
                    Add(mx + dx, (az + kz) * .5, Math.PI * .5, Act.Browse, 8, 20, Load.Cup);
                }
                Add(mx - 10, kz + 12, Math.PI * .5, Act.View, 10, 24);
                Add(mx + 10, kz + 12, Math.PI * .5, Act.View, 10, 24);
            }

            double minX = m - 56, maxX = m + 56;
            zone.Survey = () =>
            {
                var near = new int[64];
                double baseY = SpatialCityScenery.Base;
                return new Walkable(minX, minZ, maxX, maxZ, 1.0, (x, z) =>
                {
                    // Stay inside palace block, square block, or the crosswalk corridor connecting them.
                    bool inPalace = x > palace.X0 + palace.Walk + 1 && x < palace.X1 - palace.Walk - 1 && z > z0 + 1 && z < maxZ;
                    bool inSquare = square != null && x > square.X0 + square.Walk + 1 && x < square.X1 - square.Walk - 1 && z > square.Z0 + square.Walk + 1 && z < square.Z1 - square.Walk - 1;
                    bool inLink = square != null && z >= square.Z1 - square.Walk - 1 && z <= z0 + 1 && Math.Abs(x - m) < 11;
                    if (!inPalace && !inSquare && !inLink) return 0;
                    if (SpatialCityEntrances.Before((float)x, (float)z)) return 0;
                    var p = new TrafficVector(x, z);
                    int n = solids.Select(x, z, .38f, near);
                    for (int i = 0; i < n; i++)
                    {
                        var b = solids.Box(near[i]);
                        if (b.Max.y > baseY + .40 && b.Min.y < baseY + 1.85 && FootWorld.Touch(b, p, .38, out _, out _)) return 0;
                    }
                    return inLink ? 3 : 1;
                });
            };
            SpawnHubCitizens(zone, 9400, false);
            hubZones.Add(zone);
        }

        private void LayTerminalHub()
        {
            SpatialCity.Block station = null;
            foreach (var b in SpatialCity.Blocks)
                if (b.Use == SpatialCity.District.Landmark && b.Z0 < -300) { station = b; break; }
            if (station == null) return;
            double x0 = station.X0 + station.Walk, x1 = station.X1 - station.Walk;
            double z0 = station.Z0 + station.Walk, z1 = station.Z1 - station.Walk;
            double plaza = x1 - 46, o0 = z0 + 6, o1 = o0 + 66, mz = (o0 + o1) * .5, n0 = o1 + 9, n1 = z1 - 3, nz = (n0 + n1) * .5;

            var zone = new HubZone_
            {
                Id = 2,
                Center = new TrafficVector(plaza, (z0 + z1) * .5),
                Wake = 460,
                Sleep = 560,
                Count = 36,
                Wanted = () =>
                {
                    double h = Hour;
                    return h >= 6 && h < 23 ? 36 : 14;
                },
                PlaceHeight = p =>
                {
                    p.Depth = 0;
                    p.Within = p.Position.X < plaza - 1;
                }
            };
            void Add(double x, double z, double facing, Act act, double from, double to, bool inside, Load give = Load.None) =>
                zone.Spots.Add(new HubSpot_ { Hub = 2, P = new TrafficVector(x, z), Facing = facing, Do = act, From = from, To = to, Inside = inside, Give = give });

            // Station forecourt (curbside taxi/bus pickup, old station facade, and glass concourse entrances).
            for (double z = z0 + 12; z <= z1 - 12; z += 18)
            {
                Add(x1 - 7.5, z, Math.PI, Act.View, 6, 18, false);
                Add(plaza + 8.5, z, Math.PI, Act.View, 8, 22, false);
            }
            // Old Seoyul Station forecourt viewing & benches.
            foreach (double z in new[] { mz - 16, mz - 6, mz + 6, mz + 16 })
                Add(plaza + 5.5, z, Math.PI, Act.View, 10, 26, false);
            // New Glass Concourse interior (ticket counters, departure boards, waiting lounges, coffee kiosks).
            foreach (double dz in new[] { -26.0, -14, -4, 4, 14, 26 })
            {
                Add(plaza - 10, nz + dz, Math.PI, Act.Serve, 8, 22, true, Load.Cup);
                Add(plaza - 22, nz + dz, Math.PI, Act.View, 10, 26, true);
                Add(plaza - 28, nz + dz, 0, Act.Browse, 8, 20, true, Load.Bag);
            }

            double minX = plaza - 32, maxX = x1 - 3, minZ = z0 + 3, maxZ = z1 - 3;
            zone.Survey = () =>
            {
                var near = new int[64];
                double baseY = SpatialCityScenery.Base;
                return new Walkable(minX, minZ, maxX, maxZ, 1.0, (x, z) =>
                {
                    if (x < minX + .5 || x > maxX - .5 || z < minZ + .5 || z > maxZ - .5) return 0;
                    if (SpatialCityEntrances.Before((float)x, (float)z)) return 0;
                    var p = new TrafficVector(x, z);
                    int n = solids.Select(x, z, .38f, near);
                    for (int i = 0; i < n; i++)
                    {
                        var b = solids.Box(near[i]);
                        if (b.Max.y > baseY + .40 && b.Min.y < baseY + 1.85 && FootWorld.Touch(b, p, .38, out _, out _)) return 0;
                    }
                    return 1;
                });
            };
            SpawnHubCitizens(zone, 10600, true);
            hubZones.Add(zone);
        }

        // Active citizens physically climbing the 24-step sidewalk stairs and crossing the 4 Seoul pedestrian overpasses (보도육교)!
        private void LayOverpassCitizens()
        {
            int count = SpatialCityScenery.OverpassCount;
            for (int idx = 0; idx < count; idx++)
            {
                if (!SpatialCityScenery.OverpassInfo(idx, out double at, out double mid, out double half, out bool alongZ)) continue;
                for (int k = 0; k < 5; k++)
                {
                    double t = hubRand.Next();
                    var load = t < .25 ? Load.Pack : t < .45 ? Load.Cup : t < .62 ? Load.Bag : Load.None;
                    int dir = k % 2 == 0 ? 1 : -1;
                    double lane = (k - 2) * .3;
                    var start = OverpassPt(at, mid, half, alongZ, dir * (half + 1.47), 1.65 + 11.2 + 2.0 + lane);
                    var p = new Person
                    {
                        Side = hubRand.Next(),
                        Pace = hubRand.Range(0.95, 1.32),
                        Look = 11800 + idx * 97 + k * 19,
                        Stride = hubRand.Next(),
                        Margin = hubRand.Range(1.0, 1.8),
                        Hub = true,
                        HubId = 100 + idx,
                        HubLane = lane,
                        Load = load,
                        Doing = Doing.Walk,
                        Position = start,
                        Before = start,
                        Heading = hubRand.Range(0, Math.PI * 2),
                        HubMoved = World.Time,
                        HubClosest = 1e9
                    };
                    p.HeadingBefore = p.Heading;
                    BuildOverpassLeg(p, idx, dir);
                    People.Add(p);
                    overpassWalkers.Add(p);
                }
            }
        }

        private static TrafficVector OverpassPt(double at, double mid, double half, bool alongZ, double ac, double alOff) =>
            alongZ ? new TrafficVector(at + ac, mid + alOff) : new TrafficVector(mid + alOff, at + ac);

        private void BuildOverpassLeg(Person p, int idx, int fromSide)
        {
            if (!SpatialCityScenery.OverpassInfo(idx, out double at, out double mid, out double half, out bool alongZ)) return;
            // Right of travel reverses on the opposite flight and when the road axes swap.
            double right = alongZ ? .55 : -.55;
            double laneOff = fromSide * right + p.HubLane;
            double stairAc = half + 1.48 - fromSide * right, footAl = 1.65 + 11.2 + 1.6 + p.HubLane, topAl = 1.12 + p.HubLane;
            var pFootA = OverpassPt(at, mid, half, alongZ, fromSide * stairAc, footAl);
            var pTopA = OverpassPt(at, mid, half, alongZ, fromSide * stairAc, topAl);
            var pBridgeA = OverpassPt(at, mid, half, alongZ, fromSide * (half + .5), laneOff);
            var pMid = OverpassPt(at, mid, half, alongZ, hubRand.Range(-half * .4, half * .4), laneOff);
            var pBridgeB = OverpassPt(at, mid, half, alongZ, -fromSide * (half + .5), laneOff);
            var pTopB = OverpassPt(at, mid, half, alongZ, -fromSide * stairAc, topAl);
            var pFootB = OverpassPt(at, mid, half, alongZ, -fromSide * stairAc, footAl);
            var pStrollB = OverpassPt(at, mid, half, alongZ, -fromSide * stairAc, footAl + hubRand.Range(4, 11));
            p.Path.Clear();
            p.Path.Add(new Goal { P = pFootA });
            p.Path.Add(new Goal { P = pTopA });
            p.Path.Add(new Goal { P = pBridgeA });
            // Pause briefly mid-overpass to look out over the boulevard traffic below!
            if (hubRand.Next() < .55)
            {
                double viewAngle = alongZ ? (hubRand.Next() < .5 ? Math.PI * .5 : -Math.PI * .5) : (hubRand.Next() < .5 ? 0 : Math.PI);
                p.Path.Add(new Goal { P = pMid, Do = Act.View, Facing = viewAngle, Stay = hubRand.Range(4, 14) });
            }
            p.Path.Add(new Goal { P = pBridgeB });
            p.Path.Add(new Goal { P = pTopB });
            p.Path.Add(new Goal { P = pFootB });
            p.Path.Add(new Goal { P = pStrollB, Do = Act.View, Facing = hubRand.Range(0, Math.PI * 2), Stay = hubRand.Range(3, 10) });
            p.HubMoved = World.Time;
            p.HubClosest = 1e9;
        }

        private void StepOverpassWalker(Person p)
        {
            int idx = p.HubId - 100;
            if (!SpatialCityScenery.OverpassInfo(idx, out double at, out double mid, out double half, out bool alongZ)) return;
            if (p.Path.Count == 0)
            {
                double curAc = (alongZ ? p.Position.X : p.Position.Z) - at;
                BuildOverpassLeg(p, idx, curAc >= 0 ? 1 : -1);
            }
            var goal = p.Path[0];
            var to = goal.P - p.Position;
            double left = to.Length;
            if (left < p.HubClosest - .04) { p.HubClosest = left; p.HubMoved = World.Time; }
            bool last = goal.Do != Act.None;
            if (left < (last ? .22 : .38) || World.Time > p.HubMoved + 8 && left < 1.2)
            {
                p.Path.RemoveAt(0);
                p.HubClosest = 1e9;
                p.HubMoved = World.Time;
                if (last) Begin(p, goal);
                Register(p, false);
                return;
            }
            p.Doing = Doing.Walk;
            double pace = PaceOf(p);
            double rise = SpatialCityScenery.OverpassHeight(idx, p.Position.X, p.Position.Z);
            // Slightly slower, natural stair-climbing cadence on the 32-step flights.
            if (rise > .15 && rise < 5.05) pace *= .74;
            if (last) pace = Math.Min(pace, .35 + left * 1.5);
            var wish = to * (1 / Math.Max(left, 1e-6)) * pace;
            // Keep following the route out of view, but skip local avoidance far away.
            var aside = (You-p.Position).SquareLength>280*280 ? default : HubAside(p, wish);
            double aLen = aside.Length;
            if (aLen > .32) aside *= .32 / aLen;
            Walkers(p, wish + aside);
            p.Depth = SpatialCityScenery.OverpassHeight(idx, p.Position.X, p.Position.Z);
            p.Within = false;
            HubElbows(p);
            Register(p, false);
        }

        private void SpawnHubCitizens(HubZone_ zone, int lookBase, bool airport)
        {
            for (int i = 0; i < zone.Count; i++)
            {
                var load = Load.None;
                double t = hubRand.Next();
                if (airport) load = t < .48 ? Load.Pack : t < .76 ? Load.Bag : t < .88 ? Load.Box : t < .95 ? Load.Cup : Load.None;
                else load = t < .22 ? Load.Cup : t < .42 ? Load.Pack : t < .56 ? Load.Bag : Load.None;
                bool jog = !airport && load == Load.None && hubRand.Next() < .12 && !CityLooks.Suit(lookBase + i * 17);
                var p = new Person
                {
                    Side = hubRand.Next(),
                    Pace = hubRand.Range(0.95, airport ? 1.52 : 1.38),
                    Look = lookBase + i * 17,
                    Stride = hubRand.Next(),
                    Margin = hubRand.Range(1.1, 2.1),
                    Hub = true,
                    HubId = zone.Id,
                    Load = load,
                    Runner = jog
                };
                SleepHub(p);
                People.Add(p);
                zone.Citizens.Add(p);
            }
        }

        private void SleepHub(Person p)
        {
            if (p.Slot >= 0) Register(p, false);
            if (p.HubSpot != null && p.HubSpot.By == p) p.HubSpot.By = null;
            p.HubSpot = null;
            p.Path.Clear();
            p.Act = Act.None;
            p.Seat = p.SeatBefore = 0;
            p.Within = false;
            p.Depth = p.DepthBefore = 0;
            p.Doing = Doing.Aboard;
            p.Position = p.Before = Away(150 + p.HubId);
            p.Velocity = default;
        }

        private void PlaceHub(HubZone_ zone, Person p)
        {
            if (zone.Grid == null || !zone.Grid.IsCompleted || zone.Spots.Count == 0) return;
            var grid = zone.Grid.Result;
            HubSpot_ spot = null;
            for (int tries = 0; tries < 32 && spot == null; tries++)
            {
                var q = zone.Spots[hubRand.Index(zone.Spots.Count)];
                if (q.By != null) continue;
                if (wetness > .25 && !q.Inside && q.Do == Act.Sit) continue;
                if (!grid.Free(q.P)) continue;
                spot = q;
            }
            if (spot == null) return;
            p.HubSpot = spot;
            spot.By = p;
            p.Path.Clear();
            p.Doing = Doing.Walk;
            p.Position = p.Before = spot.P;
            p.Heading = p.HeadingBefore = spot.Facing;
            p.HubMoved = World.Time;
            p.HubClosest = 1e9;
            zone.PlaceHeight(p);
            p.DepthBefore = p.Depth;
            Begin(p, new Goal { P = spot.P, Do = spot.Do, Facing = spot.Facing, Stay = hubRand.Range(2, spot.To) });
        }

        private void StepHubs()
        {
            if (hubZones.Count == 0) return;
            foreach (var z in hubZones)
            {
                double far = (You - z.Center).Length;
                if (z.Grid == null && far < z.Sleep + 240) z.Grid = Task.Run(z.Survey);
                if (!z.Awake && far < z.Wake && z.Grid != null && z.Grid.IsCompleted)
                {
                    z.Awake = true;
                    int want = z.Wanted(), n = 0;
                    foreach (var p in z.Citizens) if (n++ < want) PlaceHub(z, p);
                }
                else if (z.Awake && far > z.Sleep)
                {
                    z.Awake = false;
                    foreach (var p in z.Citizens) SleepHub(p);
                }
                if (!z.Awake || !Now(48)) continue;
                int wantNow = z.Wanted(), active = 0;
                Person sleeper = null;
                foreach (var p in z.Citizens)
                {
                    if (p.Doing == Doing.Aboard) sleeper = p;
                    else active++;
                }
                if (active < wantNow && sleeper != null && far > 65) PlaceHub(z, sleeper);
                else if (active > wantNow)
                {
                    foreach (var p in z.Citizens)
                        if (p.Doing == Doing.Walk && (p.Position - You).Length > 75 && OutOfSight(p.Position, 0))
                        { SleepHub(p); break; }
                }
            }
        }

        private void StepHub(Person p)
        {
            if (p.HubId >= 100) { StepOverpassWalker(p); return; }
            HubZone_ zone = null;
            foreach (var z in hubZones) if (z.Id == p.HubId) { zone = z; break; }
            if (zone == null || !zone.Awake || zone.Grid == null || !zone.Grid.IsCompleted) { SleepHub(p); return; }

            if (p.Path.Count == 0)
            {
                PickHubNext(zone, p);
                if (p.Path.Count == 0) { Walkers(p, default); Register(p, false); return; }
            }
            var goal = p.Path[0];
            var to = goal.P - p.Position;
            double left = to.Length;
            if (left < p.HubClosest - .05) { p.HubClosest = left; p.HubMoved = World.Time; }

            bool last = goal.Do != Act.None;
            if (left < (last ? .18 : .45) || World.Time > p.HubMoved + 7 && left < 1.3)
            {
                p.Path.RemoveAt(0);
                p.HubClosest = 1e9;
                p.HubMoved = World.Time;
                if (last)
                {
                    if (p.HubSpot != null && p.HubSpot.Give != Load.None && hubRand.Next() < .45) p.Load = p.HubSpot.Give;
                    Begin(p, goal);
                }
                Register(p, false);
                return;
            }
            if (World.Time > p.HubMoved + 14)
            {
                p.HubMoved = World.Time;
                p.HubClosest = 1e9;
                if (p.HubSpot != null && p.HubSpot.By == p) p.HubSpot.By = null;
                p.HubSpot = null;
                p.Path.Clear();
                return;
            }

            p.Doing = Doing.Walk;
            // React to nearby vehicles and horns when outdoors (e.g. airport curbside or Gwanghwamun crosswalk).
            if (!p.Within)
            {
                LookRound(p);
                if (Threat(p, out var away))
                {
                    p.Doing = Doing.Dodge;
                    Around(Player, p, ref away);
                    Walkers(p, away);
                    Firm(p, default);
                    Beside(Player, p);
                    zone.PlaceHeight(p);
                    Register(p, true);
                    return;
                }
            }
            // Glance toward nearby walking player for natural life-like awareness.
            if (footOut && (footAt - p.Position).SquareLength < 25)
            {
                double gaze = Math.IEEERemainder((footAt - p.Position).Angle - p.Heading, 2 * Math.PI);
                if (Math.Abs(gaze) < 1.1) p.GazeWish = gaze * .55;
            }

            double pace = PaceOf(p);
            if (p.Runner && !p.Within && wetness < .4 && p.Load == Load.None && !last) pace = Math.Max(pace, 2.35 + p.Look % 5 * .08);
            if (last) pace = Math.Min(pace, .35 + left * 1.6);
            var wish = to * (1 / Math.Max(left, 1e-6)) * pace;
            if (!p.Within) Around(Player, p, ref wish);
            var aside = HubAside(p, wish);
            var grid = zone.Grid.Result;
            if (!grid.Free(p.Position + (wish + aside).Normalized * .35) && grid.Free(p.Position)) aside = default;
            Walkers(p, wish + aside);
            if (!p.Within) Beside(Player, p);
            zone.PlaceHeight(p);
            Register(p, !p.Within && InStreet(p));
        }

        private TrafficVector HubAside(Person p, TrafficVector wish)
        {
            var aside = default(TrafficVector);
            void Past(TrafficVector at, double room)
            {
                var gap = p.Position - at;
                double d = gap.Length;
                if (d > room || d < 1e-3) return;
                aside += gap * ((room - d) * 1.1 / d);
                if (TrafficVector.Dot(gap, wish) < 0) aside += wish.Normalized.Left * (-.6 * (room - d));
            }
            crowd.Query(p.Position, 1.15, close);
            foreach (int id in close)
            {
                var o = People[id];
                if (o == p || o.Doing == Doing.Aboard || Math.Abs(o.Depth - p.Depth) > .8) continue;
                Past(o.Position, .92);
            }
            if (footOut && (footAt - p.Position).SquareLength < 2.25) Past(footAt, 1.05);
            double a = aside.Length;
            return a > .6 ? aside * (.6 / a) : aside;
        }

        private void HubElbows(Person p)
        {
            crowd.Query(p.Position, .9, close);
            var push = default(TrafficVector);
            foreach (int id in close)
            {
                var other = People[id];
                if (other == p || other.Doing == Doing.Aboard || Math.Abs(other.Depth - p.Depth) > .8) continue;
                var gap = p.Position - other.Position;
                double d = gap.Length;
                if (d < .52 && d > 1e-4) push += gap * ((.52 - d) * .8 / d);
            }
            double length = push.Length;
            if (length > 2.5 * Dt) push *= 2.5 * Dt / length;
            p.Position += push;
            // Remove only the blocked part of this step, never accelerate from a push.
            if (length > 1e-6)
            {
                var normal = push.Normalized;
                double closing = -TrafficVector.Dot(p.Velocity, normal);
                if (closing > 0) p.Velocity += normal * Math.Min(closing, length / Dt);
            }
        }

        private void PickHubNext(HubZone_ zone, Person p)
        {
            p.HubMoved = World.Time;
            p.HubClosest = 1e9;
            if (p.HubSpot != null && p.HubSpot.By == p) p.HubSpot.By = null;
            p.HubSpot = null;

            var grid = zone.Grid.Result;
            HubSpot_ pick = null;
            for (int tries = 0; tries < 22 && pick == null; tries++)
            {
                var q = zone.Spots[hubRand.Index(zone.Spots.Count)];
                if (q.By != null) continue;
                if ((q.P - p.Position).Length < 4) continue;
                if (footOut && (q.P - footAt).Length < 1.5) continue;
                if (wetness > .2 && !q.Inside && (q.Do == Act.Sit || hubRand.Next() < .65)) continue;
                pick = q;
            }
            if (pick == null) return;
            var way = grid.Find(p.Position, pick.P);
            if (way == null || way.Count == 0)
            {
                if (!grid.Free(p.Position))
                {
                    p.HubSpot = pick;
                    pick.By = p;
                    p.Path.Add(new Goal { P = pick.P, Do = pick.Do, Facing = pick.Facing, Stay = hubRand.Range(pick.From, pick.To) });
                }
                return;
            }
            p.HubSpot = pick;
            pick.By = p;
            foreach (var q in way) p.Path.Add(new Goal { P = q });
            p.Path[p.Path.Count - 1] = new Goal
            {
                P = pick.P,
                Do = pick.Do,
                Facing = pick.Facing,
                Stay = hubRand.Range(pick.From, pick.To)
            };
        }
    }
}
