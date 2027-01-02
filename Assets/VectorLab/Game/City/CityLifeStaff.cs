using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Living Citizens Rule (AGENTS.md):
    // All shop clerks, restaurant staff, gas-station mechanics, drive-thru clerks, ticket clerks,
    // tower staff, facility guides, and palace guards are real, persistent CityLife.Person agents
    // with schedules, work goals, customer/player awareness, rest/meal breaks, shift transitions,
    // and vehicle hazard evasion — even outside rendering range (via low-frequency simulation).
    public sealed partial class CityLife
    {
        public enum StaffRole
        {
            None,
            ShopClerk,
            RestaurantStaff,
            Mechanic,
            DriveThruClerk,
            TicketClerk,
            TowerStaff,
            FacilityGuide,
            PalaceGuard,
            PalaceOfficer
        }

        public enum StaffState
        {
            OffDuty,
            CommutingIn,
            MovingToPost,
            Working,
            ServingCustomer,
            Resting,
            MealBreak,
            EvadingDanger,
            ShiftChange,
            CommutingOut
        }

        public sealed class StaffProfile
        {
            public int Id;
            public Person Partner;
            public bool ArrivedAtPost;
            public double HandoverAt = -1;
            internal double RetryAt;
            internal List<TrafficVector> IndoorWay;
            internal StaffProfile Relief() => (StaffProfile)MemberwiseClone();
            public StaffRole Role;
            public StaffState State;
            public TrafficVector Post;
            public double PostY;
            public double PostHeading;
            public bool Indoors;
            public bool Open24Hours;
            public TrafficVector Home;
            public double ShiftStart;
            public double ShiftEnd;
            public double BreakStart;
            public double BreakDuration;
            public double StateSince;
            public double NextActionAt;
            public double GreetUntil;
            public double RestHeading;
            public int WorkCycle;
            public bool Scripted;
            public Vector3 HandTarget;
            public float HandReach;
            public TownPeople.Kind PoseKind;
            public int GuestIndex = -1;
            public int VisitorIndex = -1;
            public double DangerUntil;
            public double LastSimTime;
            public string RouteDetail(Person worker)
            {
                if (worker.Path.Count==0) return "no active route";
                var goal=worker.Path[0];
                return $"remaining={worker.Path.Count} gate={goal.Gate} distance={(goal.P-worker.Position).Length:F2} action={worker.Doing}";
            }
        }

        public sealed partial class Person
        {
            public StaffProfile Staff;
        }

        private readonly List<Person> staffAgents = new List<Person>();
        private readonly Dictionary<int, Person> staffByGuest = new Dictionary<int, Person>();
        private readonly Dictionary<int, Person> staffByVisitor = new Dictionary<int, Person>();
        private bool staffPopulated;
        private TrafficRandom staffDice;
        private int staffFarCursor;
        private readonly List<int> nearbyRoster = new List<int>(256);

        public IReadOnlyList<Person> StaffAgents => staffAgents;

        public Person FindStaffByGuest(int guestIndex)
            => staffByGuest.TryGetValue(guestIndex, out var p) ? p : null;

        public Person FindStaffByVisitor(int visitorIndex)
            => staffByVisitor.TryGetValue(visitorIndex, out var p) ? p : null;

        public Person FindNearestStaff(Vector3 pos, float maxDist)
        {
            Person best = null;
            float bestSq = maxDist * maxDist;
            for (int i = 0; i < staffAgents.Count; i++)
            {
                var p = staffAgents[i];
                var s = p.Staff;
                if (s == null || s.State == StaffState.OffDuty) continue;
                float dy = (float)(p.High - pos.y);
                if (Math.Abs(dy) > 2.2f) continue;
                float dx = (float)(p.Position.X - pos.x);
                float dz = (float)(p.Position.Z - pos.z);
                float sq = dx * dx + dz * dz;
                if (sq < bestSq) { bestSq = sq; best = p; }
            }
            return best;
        }

        public void BeginStaffScript(Person p, Vector3 at, double heading, double stride, double speed, TownPeople.Kind kind, Vector3 hand, float reach)
        {
            if (!CanServe(p)) return;
            var s = p.Staff;
            if (Math.Abs(p.High-at.y)>1.5 || (p.Position-new TrafficVector(at.x,at.z)).Length > (s.Scripted ? 2 : .65)) return;
            s.Scripted = true;
            SetStaffState(p, StaffState.ServingCustomer);
            p.Position = new TrafficVector(at.x, at.z);
            p.High = at.y;
            p.Heading = heading;
            p.Stride = stride;
            p.Velocity = speed > .01 ? TrafficVector.FromAngle(heading) * speed : default;
            p.Doing = speed > .05 ? Doing.Walk : Doing.Wait;
            p.Act = Act.Serve;
            s.PoseKind = kind;
            s.HandTarget = hand;
            s.HandReach = reach;
        }

        public void EndStaffScript(Person p)
        {
            if (p?.Staff == null || !p.Staff.Scripted) return;
            var s = p.Staff;
            s.Scripted = false;
            s.HandReach = 0;
            s.HandTarget = default;
            p.Velocity = default;
            SetStaffState(p, StaffState.MovingToPost);
        }

        private void LayStaff(int seed)
        {
            staffDice = new TrafficRandom(seed + 4100);
        }

        // Idempotent: populates persistent CityLife.Person agents for every staff workstation and palace guard post.
        public void PopulateStaff()
        {
            if (staffPopulated) return;
            var guestList = SpatialCityScenery.Guests;
            var visitorList = SpatialCityScenery.Visitors;
            if (guestList.Count == 0 && visitorList.Count == 0) return;
            staffPopulated = true;
            staffDice ??= new TrafficRandom(4100);

            // Pre-index haunts into a 64m spatial hash so classifying 5,000+ staff is O(1) instead of O(N*M).
            var hauntGrid = BuildHauntGrid();

            int nextId = 1;
            // Parallel scenery generation may complete blocks in a different order on every load.
            // Only use the original index to address the visual station, never as a schedule seed.
            var stations = new List<int>(guestList.Count);
            for (int i=0;i<guestList.Count;i++) if (guestList[i].Staff) stations.Add(i);
            stations.Sort((a,b) =>
            {
                var x=guestList[a];
                var y=guestList[b];
                int c=x.Position.x.CompareTo(y.Position.x);
                if (c==0) c=x.Position.z.CompareTo(y.Position.z);
                if (c==0) c=x.Position.y.CompareTo(y.Position.y);
                if (c==0) c=x.Heading.CompareTo(y.Heading);
                return c!=0 ? c : x.Look.CompareTo(y.Look);
            });
            int shopNumber=0;
            for (int station=0;station<stations.Count;station++)
            {
                int i=stations[station];
                var g=guestList[i];
                var role = ClassifyStaffRole(g.Position, hauntGrid);
                bool open24 = role == StaffRole.DriveThruClerk || role == StaffRole.Mechanic || role == StaffRole.TicketClerk || (role == StaffRole.ShopClerk && (shopNumber++ % 4 == 0));
                double shiftStart, shiftEnd;
                if (open24)
                {
                    // 24-hour facilities stay staffed across day/night with shift handovers.
                    shiftStart = 0;
                    shiftEnd = 24;
                }
                else if (role == StaffRole.TowerStaff)
                {
                    shiftStart = 8.5;
                    shiftEnd = 23.0;
                }
                else if (role == StaffRole.RestaurantStaff)
                {
                    shiftStart = 7.5 + (station % 3) * 1.0;
                    shiftEnd = 22.0 + (station % 2) * 1.5;
                }
                else
                {
                    shiftStart = 8.0 + (station % 3) * .5;
                    shiftEnd = 21.0 + (station % 3) * .5;
                }
                double breakStart = 12.0 + (station % 7) * .35;
                var post = new TrafficVector(g.Position.x, g.Position.z);

                var profile = new StaffProfile
                {
                    Id = nextId++,
                    Role = role,
                    State = StaffState.Working,
                    Post = post,
                    PostY = g.Position.y,
                    PostHeading = g.Heading,
                    Indoors = true,
                    Open24Hours = open24,
                    ShiftStart = shiftStart,
                    ShiftEnd = shiftEnd,
                    BreakStart = breakStart,
                    BreakDuration = 0.25, // 15 in-game minutes
                    StateSince = World.Time,
                    NextActionAt = World.Time + 4 + staffDice.Next() * 10,
                    RestHeading = g.Heading,
                    PoseKind = g.Kind == TownPeople.Kind.Sit ? TownPeople.Kind.Waiting : g.Kind,
                    GuestIndex = i,
                    LastSimTime = World.Time
                };

                var p = new Person
                {
                    Position = post,
                    Before = post,
                    Heading = g.Heading,
                    HeadingBefore = g.Heading,
                    Pace = 1.15 + staffDice.Next() * .2,
                    Margin = 1.5,
                    Look = g.Look,
                    Stride = staffDice.Next(),
                    StrideBefore = 0,
                    Doing = Doing.Wait,
                    Act = Act.Serve,
                    Aim = Aim.Work,
                    Within = true,
                    High = g.Position.y,
                    Even = true,
                    Staff = profile
                };
                p.StrideBefore = p.Stride;
                AssignResidence(p, hauntGrid);
                SyncStaffInitialState(p);
                People.Add(p);
                staffAgents.Add(p);
                staffByGuest[i] = p;
                if (open24)
                {
                    profile.ShiftStart = 8;
                    profile.ShiftEnd = 20;
                    var night = profile.Relief();
                    night.Id = nextId++;
                    night.ShiftStart = 20;
                    night.ShiftEnd = 8;
                    night.BreakStart = 1 + (station % 7) * .25;
                    var relief = new Person { Staff = night, Pace = p.Pace, Margin = 1.5, Look = (p.Look + 491) % 997, Even = true, Aim = Aim.Work };
                    profile.Partner = relief;
                    night.Partner = p;
                    AssignResidence(relief, hauntGrid);
                    SyncStaffInitialState(p);
                    SyncStaffInitialState(relief);
                    People.Add(relief);
                    staffAgents.Add(relief);
                    if (Scheduled(night, Hour)) staffByGuest[i] = relief;
                }
            }

            // Ceremonial palace guards & officers -> real CityLife.Person agents with active watch, shift hours & car evasion.
            for (int i = 0; i < visitorList.Count; i++)
            {
                var v = visitorList[i];
                bool isGuard = v.Dress == SpatialCityScenery.Dress.Guard;
                bool isOfficer = v.Dress == SpatialCityScenery.Dress.Officer;
                if (!isGuard && !isOfficer) continue;

                var at = v.Way[0];
                var post = new TrafficVector(at.x, at.z);

                var profile = new StaffProfile
                {
                    Id = nextId++,
                    Role = isOfficer ? StaffRole.PalaceOfficer : StaffRole.PalaceGuard,
                    State = StaffState.Working,
                    Post = post,
                    PostY = at.y,
                    PostHeading = v.Heading,
                    Indoors = false,
                    Open24Hours = false,
                    ShiftStart = 7.5,
                    ShiftEnd = 19.0,
                    BreakStart = 12.5 + (i % 4) * .4,
                    BreakDuration = 0.15,
                    StateSince = World.Time,
                    NextActionAt = World.Time + 6 + staffDice.Next() * 8,
                    RestHeading = v.Heading,
                    PoseKind = TownPeople.Kind.Idle,
                    VisitorIndex = i,
                    LastSimTime = World.Time
                };

                var p = new Person
                {
                    Position = post,
                    Before = post,
                    Heading = v.Heading,
                    HeadingBefore = v.Heading,
                    Pace = 1.2,
                    Margin = 1.5,
                    Look = v.Look,
                    Stride = 0,
                    StrideBefore = 0,
                    Doing = Doing.Wait,
                    Act = Act.Serve,
                    Aim = Aim.Work,
                    Within = false,
                    High = at.y,
                    Even = true,
                    Staff = profile
                };
                AssignResidence(p, hauntGrid);
                SyncStaffInitialState(p);
                People.Add(p);
                staffAgents.Add(p);
                staffByVisitor[i] = p;
            }
        }

        private static long HauntCellKey(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;

        private Dictionary<long, List<Haunt>> BuildHauntGrid()
        {
            var grid = new Dictionary<long, List<Haunt>>(haunts.Count);
            const float inv = 1f / 64f;
            for (int i = 0; i < haunts.Count; i++)
            {
                var h = haunts[i];
                float x0, x1, z0, z1;
                if (h.Site != null) { x0 = h.Site.X0; x1 = h.Site.X1; z0 = h.Site.Z0; z1 = h.Site.Z1; }
                else { var b = h.Shop.House; x0 = b.X0; x1 = b.X1; z0 = b.Z0; z1 = b.Z1; }
                int cx0 = (int)Math.Floor(x0 * inv), cx1 = (int)Math.Floor(x1 * inv);
                int cz0 = (int)Math.Floor(z0 * inv), cz1 = (int)Math.Floor(z1 * inv);
                for (int cx = cx0; cx <= cx1; cx++)
                    for (int cz = cz0; cz <= cz1; cz++)
                    {
                        long key = HauntCellKey(cx, cz);
                        if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<Haunt>(4);
                        list.Add(h);
                    }
            }
            return grid;
        }

        private static Haunt LookupHaunt(Vector3 at, Dictionary<long, List<Haunt>> grid)
        {
            int cx = (int)Math.Floor(at.x / 64f), cz = (int)Math.Floor(at.z / 64f);
            if (!grid.TryGetValue(HauntCellKey(cx, cz), out var list)) return null;
            for (int i = 0; i < list.Count; i++)
            {
                var h = list[i];
                if (h.Site != null)
                {
                    if (at.x > h.Site.X0 && at.x < h.Site.X1 && at.z > h.Site.Z0 && at.z < h.Site.Z1) return h;
                }
                else
                {
                    var b = h.Shop.House;
                    if (at.x > b.X0 && at.x < b.X1 && at.z > b.Z0 && at.z < b.Z1 && (h.Shop.At - at).sqrMagnitude < 18 * 18)
                    {
                        var r = h.Shop.Room;
                        var d = at - r.Corner;
                        float a = Vector3.Dot(d, r.Turn(Vector3.right));
                        if (a > -.1f && a < r.Hi - r.Lo + .1f) return h;
                    }
                }
            }
            return null;
        }

        private StaffRole ClassifyStaffRole(Vector3 pos, Dictionary<long, List<Haunt>> hauntGrid)
        {
            // 1. Gas-station workshop mechanics
            for (int w = 0; w < SpatialCityStation.Sites.Length; w++)
                if ((SpatialCityStation.Workshop(w) - pos).sqrMagnitude < 36f)
                    return StaffRole.Mechanic;

            // 2. Drive-thru booth clerks
            foreach (var s in SpatialCityVenues.All)
            {
                if (!s.Lot) continue;
                foreach (bool pay in new[] { true, false })
                {
                    var d = s.Booth(pay) - pos;
                    d.y = 0;
                    if (d.sqrMagnitude < 1.2f) return StaffRole.DriveThruClerk;
                }
            }

            // 3. Tower lobby & observation deck staff
            if (SpatialCityHill.Here && SpatialCityTower.Near(pos.x, pos.z, -3))
                return StaffRole.TowerStaff;

            // 4. Underground metro / ticket stations
            if (pos.y < -1.5f)
                return StaffRole.TicketClerk;

            // 5. Haunt / venue / shop fit classification (O(1) spatial hash lookup)
            var haunt = LookupHaunt(pos, hauntGrid);
            if (haunt != null)
            {
                if (haunt.Aim == Aim.Meal || haunt.Aim == Aim.Coffee || haunt.Aim == Aim.Pub)
                    return StaffRole.RestaurantStaff;
                if (haunt.Aim == Aim.Metro)
                    return StaffRole.TicketClerk;
                if (haunt.Aim == Aim.Doctor || haunt.Aim == Aim.Bank)
                    return StaffRole.FacilityGuide;
                if (haunt.Shop?.Room != null)
                {
                    var fit = haunt.Shop.Room.Fit;
                    if (fit == ShopRooms.Fit.Desk || fit == ShopRooms.Fit.Lobby)
                        return StaffRole.FacilityGuide;
                }
            }
            return StaffRole.ShopClerk;
        }

        private static bool Scheduled(StaffProfile s, double h) =>
            After(h, s.ShiftStart) < After(s.ShiftEnd, s.ShiftStart);

        public bool CanServe(Person p)
        {
            var s = p?.Staff;
            if (s == null || s.GuestIndex < 0 || FindStaffByGuest(s.GuestIndex) != p) return false;
            if (s.Scripted) return true; // finish the existing transaction before handing over
            return Scheduled(s,Hour) && s.ArrivedAtPost &&
                (s.State == StaffState.Working || s.State == StaffState.ServingCustomer) &&
                After(Hour,s.BreakStart) >= s.BreakDuration && (p.Position-s.Post).Length < .65;
        }

        private void AssignResidence(Person p, Dictionary<long,List<Haunt>> grid)
        {
            var s = p.Staff;
            p.Side = .6 + .07 * (s.Id % 9);
            p.Work = LookupHaunt(new Vector3((float)s.Post.X,(float)s.PostY,(float)s.Post.Z),grid);
            if (p.Work == null || p.Work.Block < 0)
            {
                double best = double.MaxValue;
                foreach (var h in haunts)
                {
                    double d = (h.Door-s.Post).SquareLength;
                    if (h.Block < 0 || d >= best) continue;
                    best = d;
                    p.Work = h;
                }
            }
            double least = double.MaxValue;
            foreach (var h in homes)
            {
                double d = (h.Door-s.Post).SquareLength;
                if (d < 25*25) continue;
                double cost = Math.Abs(d - (6400 + (s.Id % 19)*900));
                if (cost >= least) continue;
                least = cost;
                p.Home = h;
            }
            s.Home = p.Home?.Door ?? s.Post;
        }

        // Explicit time skips can move unseen workers. Ordinary clock ticks always walk the route.
        private void ResetStaffClock()
        {
            foreach (var p in staffAgents)
            {
                var s = p.Staff;
                if (s.Scripted || s.Partner?.Staff.Scripted == true) continue;
                if (World.Time > 0 && ((p.Position-You).Length < 85 || (s.Post-You).Length < 85 ||
                    (s.Home-You).Length < 85 || (s.Partner != null && ((s.Partner.Position-You).Length < 85 ||
                    (s.Partner.Staff.Home-You).Length < 85)))) continue;
                SyncStaffInitialState(p);
            }
        }

        private void AddWorkApproach(Person p, bool arriving)
        {
            var s = p.Staff;
            var work = p.Work;
            if (!s.Indoors || (work.In-s.Post).Length > 50) return;
            if (s.IndoorWay == null)
            {
                var way = s.IndoorWay = new List<TrafficVector>();
                var house = HouseOf(work);
                if (house.Rooms.Count == 0 || Math.Abs(house.Rooms[0].Corner.y-s.PostY)>1.5) return;
                var from = new Vector3((float)work.In.X,(float)s.PostY,(float)work.In.Z);
                var to = new Vector3((float)s.Post.X,(float)s.PostY,(float)s.Post.Z);
                lock (work.Known)
                {
                    var path = house.Route(0,from,to);
                    if (path == null) return;
                    way.Add(work.In);
                    foreach (var pt in path) way.Add(Flat(pt));
                }
            }
            var route = s.IndoorWay;
            for (int i=0;i<route.Count;i++)
                p.Path.Add(new Goal { P=route[arriving ? i : route.Count-1-i], Inside=true });
        }

        private bool StartCommute(Person p, bool inbound)
        {
            var s = p.Staff;
            var from = inbound ? p.Home : p.Work;
            var to = inbound ? p.Work : p.Home;
            if (World.Time < s.RetryAt) return false;
            if (from == null || to == null) { s.RetryAt = World.Time + 30; return false; }
            p.Path.Clear();
            p.Block = from.Block;
            p.From = -1;
            p.Arrived = -1;
            p.On = null;
            var curb = Line(from.Block,from.Side,from.Door,p.Side);
            if (!inbound) AddWorkApproach(p,false);
            p.Path.Add(new Goal { P=from.Door });
            p.Path.Add(new Goal { P=curb });
            if (!Toward(p,p.Path,from.Block,from.Side,curb,WayTo(to)))
            {
                p.Path.Clear();
                p.PathFailures++;
                TotalPathFailures++;
                s.RetryAt = World.Time + 10;
                return false;
            }
            p.Path.Add(new Goal { P=to.Door });
            if (inbound)
            {
                AddWorkApproach(p,true);
                var target = s.Post;
                if (s.Partner != null) target += TrafficVector.FromAngle(s.PostHeading).Left * .8;
                p.Path.Add(new Goal { P=target });
            }
            s.ArrivedAtPost = false;
            p.Aim = inbound ? Aim.Work : Aim.Home;
            p.Within = false;
            p.Act = Act.None;
            p.Doing = Doing.Walk;
            s.PoseKind = TownPeople.Kind.Idle;
            SetStaffState(p,inbound ? StaffState.CommutingIn : StaffState.CommutingOut);
            return true;
        }

        private void WalkShift(Person p, double dt, bool near)
        {
            var s = p.Staff;
            var g = p.Path[0];
            bool inside = s.State == StaffState.CommutingIn ? p.Path.Count == 1 :
                (g.P-p.Work.Door).SquareLength < .001;
            inside |= g.Inside;
            p.Within = inside && s.Indoors;
            p.High = inside ? s.PostY : SpatialCity.Height(p.Position.X,p.Position.Z,out _,out _);
            // One signal decision consumes one gate. Rechecking after approval can strand
            // walkers at the kerb, since Decide resets the reaction timer on success.
            bool atGate = g.Gate && (g.P-p.Position).Length < .25;
            if (atGate && !Decide(p,g))
            {
                p.Velocity = default;
                p.Doing = Doing.Wait;
                Register(p,true,true);
                return;
            }
            if (!atGate && near && !inside && Threat(p,out var dodge))
            {
                p.Position += dodge * dt;
                p.Velocity = dodge;
                return;
            }
            bool reached = atGate || MoveStaffToward(p,g.P,dt,p.Pace);
            if (g.OnRoad) p.Doing = Doing.Cross;
            Register(p,g.OnRoad);
            if (!reached) return;
            p.Path.RemoveAt(0);
            if (!g.Gate) p.On = null;
            if (p.Path.Count != 0) return;
            Register(p,false);
            if (s.State == StaffState.CommutingOut)
            {
                p.Act = Act.Away;
                SetStaffState(p,StaffState.OffDuty);
                return;
            }
            p.Within = s.Indoors;
            p.High = s.PostY;
            s.ArrivedAtPost = true;
            SetStaffState(p,StaffState.MovingToPost);
        }

        private bool RunRoster(Person p, double dt, double h, bool near)
        {
            var s = p.Staff;
            bool due = Scheduled(s,h);
            if (s.State == StaffState.OffDuty)
            {
                double lead = Math.Min(2.5,.5 + (s.Home-s.Post).Length * pace / p.Pace + (s.Id%37)*.012);
                if (due || After(s.ShiftStart,h) < lead) StartCommute(p,true);
                return true;
            }
            if (p.Path.Count > 0)
            {
                WalkShift(p,dt,near);
                return true;
            }
            var other = s.Partner;
            if (other != null && FindStaffByGuest(s.GuestIndex) != p)
            {
                if (!due && After(s.ShiftStart,h)>3) StartCommute(p,false);
                return true;
            }
            if (due)
            {
                if (s.State != StaffState.MovingToPost || (p.Position-s.Post).Length < .08) return false;
                MoveStaffToward(p,s.Post,dt,p.Pace);
                return true;
            }
            if (other != null)
            {
                if (!other.Staff.ArrivedAtPost || (other.Position-s.Post).Length > 1.2) return false;
                if (s.HandoverAt < 0) s.HandoverAt = World.Time;
                SetStaffState(p,StaffState.ShiftChange);
                SetStaffState(other,StaffState.ShiftChange);
                s.PoseKind = other.Staff.PoseKind = TownPeople.Kind.Talk;
                TurnStaffToward(p,(other.Position-p.Position).Angle,dt,3);
                TurnStaffToward(other,(p.Position-other.Position).Angle,dt,3);
                if (World.Time-s.HandoverAt < 2) return true;
            }
            if (!StartCommute(p,false)) return true;
            s.HandoverAt = -1;
            if (other != null)
            {
                staffByGuest[s.GuestIndex] = other;
                SetStaffState(other,StaffState.MovingToPost);
            }
            return true;
        }

        private void SyncStaffInitialState(Person p)
        {
            var s = p.Staff;
            double h = Hour;
            bool onShift = Scheduled(s,h);
            s.ArrivedAtPost = onShift;
            s.HandoverAt = -1;
            s.RetryAt = 0;
            p.Path.Clear();
            p.Within = onShift && s.Indoors;
            p.High = onShift ? s.PostY : SpatialCity.Height(s.Home.X,s.Home.Z,out _,out _);
            p.Aim = onShift ? Aim.Work : Aim.Home;
            p.Velocity = default;
            p.On = null;
            p.Arrived = -1;
            Register(p,false);
            if (onShift && s.GuestIndex >= 0) staffByGuest[s.GuestIndex] = p;
            if (!onShift)
            {
                s.State = StaffState.OffDuty;
                p.Position = p.Before = s.Home;
                p.Act = Act.Away;
                p.Doing = Doing.Wait;
                s.PoseKind = TownPeople.Kind.Idle;
            }
            else
            {
                s.State = StaffState.Working;
                p.Position = p.Before = s.Post;
                p.Heading = p.HeadingBefore = s.PostHeading;
                p.Act = Act.Serve;
                p.Doing = Doing.Wait;
            }
        }

        private void SetStaffState(Person p, StaffState next)
        {
            var s = p.Staff;
            if (s.State == next) return;
            s.State = next;
            s.StateSince = World.Time;
        }

        // Updates nearby staff every tick (40 Hz) and distant staff at staggered low frequency
        // so identity, schedule, destination, and state persist everywhere in Seoul.
        private void StepStaff()
        {
            int count = staffAgents.Count;
            if (count == 0) return;

            var focus = footOut ? footAt : Player.Position;
            double now = World.Time;
            double h = Hour;
            const double NearSq = 85.0 * 85.0;

            // The crowd index contains persistent People indices, including staff.
            // Query into a private buffer because customer searches reuse close.
            crowd.Query(focus,85,nearbyRoster);
            foreach (int index in nearbyRoster)
            {
                var p = People[index];
                var s = p.Staff;
                if (s == null) continue;
                if (!s.Scripted)
                    UpdateStaffAgent(p,Math.Min(.2,Math.Max(Dt,now-s.LastSimTime)),now,h,true);
                s.LastSimTime = now;
            }

            // Staggered low-frequency update for distant staff (~1/32 per tick -> ~1.25 Hz)
            // so their schedule, commute, break, and shift states stay live across the entire city.
            int farBatch = Math.Max(1, (count + 31) / 32);
            for (int n = 0; n < farBatch; n++)
            {
                int idx = staffFarCursor;
                staffFarCursor = (staffFarCursor + 1) % count;
                var p = staffAgents[idx];
                var s = p.Staff;
                if (s.Scripted || s.LastSimTime == now) continue;
                double dx = p.Position.X - focus.X, dz = p.Position.Z - focus.Z;
                if (dx * dx + dz * dz <= NearSq) continue;
                double dt = Math.Min(2.0, Math.Max(Dt, now - s.LastSimTime));
                s.LastSimTime = now;
                UpdateStaffAgent(p, dt, now, h, false);
            }
        }

        private void UpdateStaffAgent(Person p, double dt, double now, double hour, bool near)
        {
            var s = p.Staff;
            bool isGuard = s.Role == StaffRole.PalaceGuard || s.Role == StaffRole.PalaceOfficer;
            bool isMechanic = s.Role == StaffRole.Mechanic;

            if (RunRoster(p, dt, hour, near)) return;
            // 1. Vehicle hazard evasion for outdoor guards, open-bay mechanics, and commuting staff.
            if (near && (isGuard || isMechanic || s.State == StaffState.CommutingIn || s.State == StaffState.CommutingOut))
            {
                if (CheckVehicleHazard(p, dt, now)) return;
            }

            // 2. Schedule evaluation (commute in, shift change, meal/rest break, commute out, off-duty).
            bool breakWindow = Scheduled(s,hour) && !isGuard && hour >= s.BreakStart && hour < s.BreakStart + s.BreakDuration;

            // Check player proximity (on foot or in car) so player interactions are always responsive.
            bool playerNear = false;
            double playerHeading = s.PostHeading;
            if (near)
            {
                double detectRange = s.Role == StaffRole.DriveThruClerk ? 7.0 : isGuard ? 6.0 : 4.2;
                var target = footOut ? footAt : Player.Position;
                double targetY = footOut ? FootHigh : SpatialCity.Height(target.X, target.Z, out _, out _);
                double dx = target.X - p.Position.X, dz = target.Z - p.Position.Z;
                if (Math.Abs(targetY - p.High) < 2.2 && dx * dx + dz * dz < detectRange * detectRange)
                {
                    playerNear = true;
                    playerHeading = Math.Atan2(dz, dx);
                }
            }

            // Detect nearby citizen customers (non-staff) when working.
            bool customerNear = false;
            double customerHeading = s.PostHeading;
            if (near && !playerNear && !breakWindow && !isGuard)
            {
                var at = p.Position;
                // Sample nearby citizens using the crowd spatial index.
                crowd.Query(at, 3.2, close);
                for (int k = 0; k < close.Count; k++)
                {
                    int pi = close[k];
                    if (pi < 0 || pi >= People.Count) continue;
                    var other = People[pi];
                    if (other == p || other.Staff != null || other.Act == Act.Away) continue;
                    if (Math.Abs(other.High - p.High) > 1.8 && Math.Abs((SpatialCity.Height(other.Position.X, other.Position.Z, out _, out _) + other.Depth) - p.High) > 1.8) continue;
                    var toC = other.Position - at;
                    if (toC.SquareLength > 0.04 && toC.SquareLength < 3.2 * 3.2)
                    {
                        customerNear = true;
                        customerHeading = Math.Atan2(toC.Z, toC.X);
                        break;
                    }
                }
            }

            if (!breakWindow && (p.Position-s.Post).Length < .65 && (playerNear || customerNear))
            {
                if (s.State != StaffState.ServingCustomer)
                {
                    SetStaffState(p, StaffState.ServingCustomer);
                    s.GreetUntil = now + 2.6;
                }
                p.Act = Act.Serve;
                p.Doing = Doing.Wait;
                p.Velocity = default;
                double desired = playerNear ? playerHeading : customerHeading;
                // Clamp turn for booth/counter staff so they don't spin backwards into a wall.
                if (s.Role == StaffRole.DriveThruClerk)
                    desired = s.PostHeading + TrafficMath.Clamp(Math.IEEERemainder(desired - s.PostHeading, 2 * Math.PI), -0.75, 0.75);
                TurnStaffToward(p, desired, dt, 3.6);
                p.GazeWish = TrafficMath.Clamp(Math.IEEERemainder(desired - p.Heading, 2 * Math.PI), -0.6, 0.6);
                s.PoseKind = isGuard ? TownPeople.Kind.Idle : (now < s.GreetUntil ? TownPeople.Kind.Talk : TownPeople.Kind.Waiting);
                return;
            }

            // Meal / rest break when no player/customer is waiting
            if (breakWindow)
            {
                var breakState = (s.Id % 2 == 0) ? StaffState.MealBreak : StaffState.Resting;
                SetStaffState(p, breakState);
                var breakSpot = s.Post + TrafficVector.FromAngle(s.PostHeading + Math.PI) * 0.35;
                if (!MoveStaffToward(p, breakSpot, dt, p.Pace * 0.7))
                {
                    p.Act = Act.Browse;
                    s.PoseKind = TownPeople.Kind.Idle;
                    return;
                }
                p.Act = Act.Browse;
                p.Doing = Doing.Wait;
                p.Velocity = default;
                TurnStaffToward(p, s.PostHeading + 0.4, dt, 2.2);
                s.PoseKind = breakState == StaffState.MealBreak ? TownPeople.Kind.Phone : TownPeople.Kind.Text;
                return;
            }

            // Return to exact post if displaced (e.g. after break or evasion)
            if ((p.Position - s.Post).SquareLength > 0.04)
            {
                SetStaffState(p, StaffState.MovingToPost);
                MoveStaffToward(p, s.Post, dt, p.Pace * 0.9);
                s.PoseKind = TownPeople.Kind.Idle;
                return;
            }

            // Active working state at workstation
            SetStaffState(p, StaffState.Working);
            p.Act = Act.Serve;
            p.Doing = Doing.Wait;
            p.Velocity = default;

            if (isGuard)
            {
                double scan = Math.Sin(now * 0.28 + p.Look * 1.7) * 0.35;
                TurnStaffToward(p, s.PostHeading + scan, dt, 2.2);
                p.GazeWish = Math.Sin(now * 0.5 + p.Look) * 0.25;
                s.PoseKind = TownPeople.Kind.Idle;
                return;
            }

            if (now >= s.NextActionAt)
            {
                s.NextActionAt = now + 7.0 + ((s.WorkCycle * 37 + p.Look) % 11);
                s.WorkCycle++;
                double jitter = (((s.WorkCycle * 53 + p.Look) % 100) / 100.0 - 0.5) * 0.65;
                s.RestHeading = s.PostHeading + jitter;
                int pick = (s.WorkCycle + p.Look) % 4;
                s.PoseKind = pick == 0 ? TownPeople.Kind.Waiting : pick == 1 ? TownPeople.Kind.Look : pick == 2 ? TownPeople.Kind.Text : TownPeople.Kind.Idle;
            }
            TurnStaffToward(p, s.RestHeading, dt, 2.8);
            p.GazeWish = 0;
        }

        private bool CheckVehicleHazard(Person p, double dt, double now)
        {
            var s = p.Staff;
            // Check player car first, then nearby moving traffic vehicles.
            if (EvadeVehicle(p, Player, dt, now)) return true;
            if (s.DangerUntil > now)
            {
                // Still recovering from recent dodge
                p.Doing = Doing.Wait;
                p.Velocity = default;
                return true;
            }
            return false;
        }

        private bool EvadeVehicle(Person p, TrafficVehicle car, double dt, double now)
        {
            if (car == null) return false;
            var s = p.Staff;
            double dx = p.Position.X - car.Position.X, dz = p.Position.Z - car.Position.Z;
            if (dx * dx + dz * dz > 36.0) return false;
            double cy = SpatialCity.Height(car.Position.X, car.Position.Z, out _, out _);
            if (Math.Abs(p.High - cy) > 2.2) return false;

            double fx = car.Forward.X, fz = car.Forward.Z;
            double ahead = dx * fx + dz * fz;
            double side = fx * dz - fz * dx;
            double dangerLen = car.Length * 0.5 + Math.Max(1.8, Math.Abs(car.Speed) * 0.9 + 1.4);
            double dangerWid = car.Width * 0.5 + 1.15;
            if (ahead > -car.Length * 0.5 - 0.8 && ahead < dangerLen && Math.Abs(side) < dangerWid)
            {
                SetStaffState(p, StaffState.EvadingDanger);
                s.DangerUntil = now + 1.2;
                double dir = side >= 0 ? 1.0 : -1.0;
                var escape = new TrafficVector(-fz * dir, fx * dir);
                double len = escape.Length;
                if (len > 1e-4) escape *= (1.0 / len);
                const double dodgeSpeed = 2.4;
                p.Position += escape * (dodgeSpeed * dt);
                p.Velocity = escape * dodgeSpeed;
                p.Heading = Math.Atan2(escape.Z, escape.X);
                p.Doing = Doing.Dodge;
                p.Stride += dodgeSpeed * dt / TownPeople.Cycle(dodgeSpeed);
                s.PoseKind = TownPeople.Kind.Idle;
                return true;
            }
            return false;
        }

        private static bool MoveStaffToward(Person p, TrafficVector target, double dt, double speed)
        {
            var diff = target - p.Position;
            double dist = diff.Length;
            if (dist < 0.08)
            {
                p.Position = target;
                p.Velocity = default;
                p.Doing = Doing.Wait;
                return true;
            }
            double stepDist = Math.Min(dist, speed * dt);
            var dir = diff * (1.0 / dist);
            p.Position += dir * stepDist;
            p.Velocity = dir * (stepDist / Math.Max(dt, 1e-4));
            double desired = Math.Atan2(dir.Z, dir.X);
            TurnStaffToward(p, desired, dt, 4.5);
            p.Doing = Doing.Walk;
            p.Stride += stepDist / TownPeople.Cycle(speed);
            return false;
        }

        private static void TurnStaffToward(Person p, double desired, double dt, double rate)
        {
            double diff = Math.IEEERemainder(desired - p.Heading, 2 * Math.PI);
            double maxTurn = rate * dt;
            p.Heading = Math.IEEERemainder(p.Heading + TrafficMath.Clamp(diff, -maxTurn, maxTurn), 2 * Math.PI);
        }
    }
}
