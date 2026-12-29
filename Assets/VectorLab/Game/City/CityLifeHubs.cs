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
            internal double HubMoved, HubClosest;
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
        private TrafficRandom hubRand;

        private void LayHubs(int seed, int people)
        {
            hubZones.Clear();
            if (people <= 0) return;
            hubRand = new TrafficRandom(seed + 2300);
            if (OuterLand.Here) LayAirportHub();
            if (SpatialCity.Seoul) LayGwanghwamunHub();
        }

        private void LayAirportHub()
        {
            var zone = new HubZone_
            {
                Id = 0,
                Center = new TrafficVector(-5340, 0),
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
                zone.Spots.Add(new HubSpot_ { Hub = 0, P = new TrafficVector(x, z), Facing = facing, Do = act, From = from, To = to, Inside = inside, Give = give });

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
                double padY = OuterLand.Rise(-5340, 0);
                return new Walkable(-5412, -88, -5274, 88, 0.85, (x, z) =>
                {
                    if (x < -5410 || x > -5276 || Math.Abs(z) > 86) return 0;
                    var p = new TrafficVector(x, z);
                    int n = solids.Select(x, z, .36f, near);
                    for (int i = 0; i < n; i++)
                    {
                        var b = solids.Box(near[i]);
                        if (b.Max.y > padY + .35 && b.Min.y < padY + 1.85 && FootWorld.Touch(b, p, .36, out _, out _)) return 0;
                    }
                    // Keep forecourt crosswalk / curb navigable with slight preference for concourse & sidewalk.
                    return x > -5291 && x < -5283 ? 2 : 1;
                });
            };
            SpawnHubCitizens(zone, 8200, true);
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
            if (!p.Within) LookRound(p);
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
            var aside = HubAside(p, wish);
            var grid = zone.Grid.Result;
            if (!grid.Free(p.Position + (wish + aside).Normalized * .35) && grid.Free(p.Position)) aside = default;
            Walkers(p, wish + aside);
            zone.PlaceHeight(p);
            Register(p, false);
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
                if (o == p || o.Doing == Doing.Aboard) continue;
                Past(o.Position, .92);
            }
            if (footOut && (footAt - p.Position).SquareLength < 2.25) Past(footAt, 1.05);
            double a = aside.Length;
            return a > .6 ? aside * (.6 / a) : aside;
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
            if (way == null || way.Count == 0) return;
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
