using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    // One civilian driver. Reads the world, writes TrafficVehicle.Control and nothing
    // else of the car's motion.
    public sealed partial class TrafficDriver
    {
        private const double StopBeforeLine=1,SideMargin=.3,EmergencyNeed=4;
        private struct PathPoint{public TrafficVector P;public double S,Cap;}

        public readonly TrafficVehicle Car;
        public readonly DriverPersonality Personality;
        private readonly TrafficWorld world;
        private readonly TrafficRandom random;
        private readonly List<int> route=new List<int>(),scratch=new List<int>(),near=new List<int>();
        private int routeIndex;
        private readonly List<PathPoint> path=new List<PathPoint>();
        // Lane change: the path starts at the old lane and blends into the new one.
        private bool changing,passChanging;
        private int changeFromLane=-1,lastVoluntarySide;
        private double changeStart,changeLength,changeOffset,lastVoluntaryTime=-99;
        private int wantedSide;
        private double nextDetour,wantedSince,nextChangeTime,nextThought;
        private readonly double[] followDelay;
        private int followCursor;
        private double dangerTime,speedTarget,speedIntegral;
        private bool danger;
        private readonly DriverSight sight;
        public DriverSight Sight=>sight;
        internal TrafficVehicle Know(TrafficVehicle other)=>sight.Know(other);
        private TrafficVehicle urgent;
        private bool clearing; // turning left on yellow after waiting through green

        public int Destination{get;private set;}=-1;
        public IReadOnlyList<int> PlannedRoute=>route;
        public int PlannedIndex=>routeIndex;
        public int Arrivals{get;private set;}
        public int LaneChanges{get;private set;}
        public int EmergencyStops{get;private set;}
        public bool Changing=>changing||Passing&&passBase+Car.LaneDistance>passTo-3;
        public bool Emergency=>danger;
        // Set to keep a driver on its way instead of picking random destinations.
        public int FixedDestination=-1;
        // And from there to this one, for those who always go the same round.
        public int Onward=-1;
        // Goes where many want to go; an empty taxi looks for people everywhere.
        public bool Drawn=true;
        // The car drives by itself: awake at every light, and on the line in the middle of its lane.
        public bool Alert;
        // Player blinker request while autopilot is active (+1 left, -1 right, 0 none).
        public int ManualLaneChange;
        private double lastSteer;
        // Metres a second somebody set for it, 0: as fast as the road allows. Turns stay turns.
        public double Pace;
        private double Limit(RoadLane l)
        {
            double baseLimit=Pace>0&&!(l.IsConnector&&l.Turn!=TurnKind.Straight)?Pace:l.SpeedLimit*Personality.SpeedFactor;
            // Subtle multi-lane speed gradient: inner passing lanes flow slightly brisker, outer kerb lanes calmer.
            if(!l.IsConnector&&Pace<=0&&Onward<0)
            {
                if(l.Left<0&&l.Right>=0)baseLimit*=1.04;
                else if(l.Right<0&&l.Left>=0)baseLimit*=.96;
            }
            // Briefly pick up pace when honked at from behind.
            if(!l.IsConnector&&world.Time<honkBoostUntil)baseLimit*=1.14;
            return Math.Min(Ease,baseLimit);
        }
        // No faster than that because the place to stop at is near.
        public double Ease=double.PositiveInfinity;
        // How far it still is to that place on the lane it is told to go to; infinite when it has something else in mind just now.
        public double Far(int lane,double at)
        {
            double far=-Car.LaneDistance;for(int i=routeIndex;i<route.Count;i++){var l=world.Network.Lanes[route[i]];if(l.Id==lane&&far+at>=-5)return far+at;if(i+1<route.Count&&(route[i+1]==l.Left||route[i+1]==l.Right))continue;far+=l.Length;}return double.PositiveInfinity;
        }
        // Off the line of its lane for a reason.
        public bool OffRoad=>OffLane||Passing||turning||changing||legs.Count>0;
        private int signalled;private double signalledAt=-9;
        // Has to get over to another lane within that many metres; somebody long and heavy slows down for it.
        public bool ChangesWithin(double metres)=>NextChange(metres)!=0;
        private int NextChange(double metres)
        {
            double far=-Car.LaneDistance;for(int i=routeIndex;i+1<route.Count&&far<metres;i++)
            {var l=world.Network.Lanes[route[i]];if(!l.IsConnector&&route[i+1]==l.Left)return 1;if(!l.IsConnector&&route[i+1]==l.Right)return -1;far+=l.Length;}
            return 0;
        }
        // Upcoming left/U-turn (+1) or right turn (-1) within metres so both civilians and autopilot pre-position early.
        private int UpcomingTurnSide(double metres)
        {
            double far=-Car.LaneDistance;
            for(int i=routeIndex;i<route.Count&&far<metres;i++)
            {
                var l=world.Network.Lanes[route[i]];
                if(l.IsConnector)
                {
                    if(l.Turn==TurnKind.Left||l.Turn==TurnKind.UTurn)return 1;
                    if(l.Turn==TurnKind.Right)return -1;
                }
                far+=l.Length;
            }
            return 0;
        }
        // Over already here, when the next lane goes on the same way.
        private int EarlySide(RoadLane lane)
        {
            double look=Onward>=0?320:220;
            int side=NextChange(look);
            if(side==0)side=UpcomingTurnSide(Onward>=0?320:240);
            int to=side>0?lane.Left:side<0?lane.Right:-1;if(to<0||NextLane<0)return 0;var turn=world.Network.Lanes[NextLane].Turn;
            if(!KeepsRoute(world.Network.Lanes[to]))return 0;
            foreach(int next in world.Network.Lanes[to].Successors)if(world.Network.Lanes[next].Turn==turn)return side;return 0;
        }

        public TrafficDriver(TrafficWorld world,TrafficVehicle car,DriverPersonality personality,int seed)
        {
            this.world=world;Car=car;Personality=personality;random=new TrafficRandom(seed);mood=new TrafficRandom(unchecked(seed*31+7));sway=mood.Range(-1,1);
            followDelay=new double[Math.Max(1,(int)Math.Round(personality.Reaction/world.Dt))];
            for(int i=0;i<followDelay.Length;i++)followDelay[i]=personality.Acceleration;
            // Somebody who comes into view is noticed after .4 to .6 s; braking begins later still.
            sight=new DriverSight(world,car,.3+.6*personality.Reaction);
            nextThought=random.Next()*.2;speedTarget=car.Speed;
        }

        private RoadLane CurrentLane=>world.Network.Lanes[Car.Lane];
        private double Remaining=>CurrentLane.Length-Car.LaneDistance;
        // Somebody long or the soft-body autopilot takes a gentler lane change so it never overshoots into the kerb.
        private double ChangeDistance=>Math.Max(Alert?22:Onward>=0?20:16,(Alert?3.6:3.2)*Car.Speed);
        // Where the choice between stopping at the line and going has to be made.
        private double DecisionDistance=>Car.Speed*Car.Speed/(2*Personality.Braking*.6)+Car.Speed*.5+4;

        // ---- route ----

        public void Plan(bool mayChangeFirst)
        {
            if(Destination<0||Destination==Car.Lane)PickDestination();
            for(int attempt=0;attempt<20;attempt++)
            {
                if(FindWay(mayChangeFirst)){routeIndex=0;PublishNext();return;}
                // Not from here to where they were told to go: some other way first.
                PickDestination(true);
            }
            if(!mayChangeFirst&&FindWay(true)){routeIndex=0;PublishNext();return;}
            // Safe fallback instead of crashing the live simulation on an isolated or dead-end lane.
            route.Clear();route.Add(Car.Lane);
            var lane=CurrentLane;
            if(lane.Successors.Count>0){int next=lane.Successors[random.Index(lane.Successors.Count)];route.Add(next);Destination=next;}
            else Destination=Car.Lane;
            routeIndex=0;PublishNext();
        }
        // Who drives a bus rather goes on to the next street than round a tight corner to the right, however long the way back is in a wide town.
        private double Rights=>Onward>=0?900:LaneRouter.RightTurnCost;
        private double UTurns=>Onward>=0||Car.Length>7?900:LaneRouter.UTurnCost;
        private void PickDestination(bool any=false)
        {
            var lanes=world.Network.Lanes;
            if(!any&&FixedDestination>=0&&FixedDestination!=Car.Lane){Destination=FixedDestination;return;}
            if(!any&&Onward>=0&&Onward!=Car.Lane){Destination=Onward;return;}
            var draws=world.Draws;if(Drawn&&draws!=null&&draws.Length>0&&random.Next()<.3){int to=draws[random.Index(draws.Length)];if(to!=Car.Lane&&to!=CurrentLane.Left&&to!=CurrentLane.Right){Destination=to;return;}}
            do Destination=random.Index(lanes.Count);
            while(lanes[Destination].IsConnector||Destination==Car.Lane||Destination==CurrentLane.Left||Destination==CurrentLane.Right);
        }
        // After an accident: forgets what was going on and looks for the way again.
        internal void Restart()
        {
            Errand=null;Passing=passClaim=false;passTarget=null;legs.Clear();turning=false;jam=0;changing=passChanging=danger=clearing=false;changeFromLane=-1;wantedSide=ManualLaneChange=lastVoluntarySide=0;lastVoluntaryTime=-99;dangerTime=speedIntegral=lastSteer=0;speedTarget=Car.Speed;for(int i=0;i<followDelay.Length;i++)followDelay[i]=0;Plan(false);
        }
        private int NextLane=>routeIndex+1<route.Count?route[routeIndex+1]:-1;
        private bool NextIsNeighbour=>NextLane>=0&&(NextLane==CurrentLane.Left||NextLane==CurrentLane.Right);
        private void PublishNext()=>Car.NextConnector=!CurrentLane.IsConnector&&NextLane>=0&&!NextIsNeighbour?NextLane:-1;

        // Called by the world when the car's centre passes the end of its lane.
        internal int Advance()
        {
            if(NextLane<0||NextIsNeighbour)Plan(false);
            passBase+=CurrentLane.Length;routeIndex++;int lane=route[routeIndex];Car.Lane=lane;changing=passChanging=false;changeFromLane=-1;if(CurrentLane.IsConnector==false)atRed=false;
            if(lane==Destination){Arrivals++;Plan(true);}
            PublishNext();return lane;
        }

        // ---- one decision ----

        public void Step()
        {
            Car.Wait=WaitReason.None;Car.WaitFor=-1;
            world.Near(Car.Position,Horizon+15,near);if(Car.Stops&&(Errand==null||OffLane)&&legs.Count>0){legs.Clear();turning=false;}if(ErrandStep()||LegStep())return;EndPass();Anew();
            ThinkAboutLanes();
            BuildPath();if(world.Sight!=null)sight.Tidy();
            double people=MindCrosswalks();
            double stop=ManageClaim();
            // Emergency vehicle approaching from behind: pull right / yield smoothly.
            double yieldAccel=MindEmergency();
            double wish=Math.Min(yieldAccel,Math.Min(people,FollowPath(stop))),follow=FollowCars(stop,out double need);
            followDelay[followCursor]=follow;followCursor=(followCursor+1)%followDelay.Length;
            double acceleration=Math.Min(wish,followDelay[followCursor]);
            // Emergency braking has its own, shorter reaction time.
            dangerTime=need>EmergencyNeed?dangerTime+world.Dt:0;
            if(!danger&&dangerTime>=Personality.EmergencyReaction){
                danger=true;EmergencyStops++;if(urgent!=null&&(urgent.External&&!urgent.Waiting)&&Car.Speed>5)Horn(mood.Range(.4,1));
                if(urgent!=null&&urgent.External)
                {
                    double d=(urgent.Position-Car.Position).Length-Car.Length*.5;var s=sight.Of(world.Vehicles[urgent.Id]);
                    world.Record.Add(new StreetDecision{Time=world.Time,Driver=true,Who=Car.Id,Seen=urgent.Id,Crosswalk=minded?.Id??-1,Hidden=s!=null&&!s.Visible,Meeting=d/Math.Max(Car.Speed,.1),Distance=d,Choice=StreetChoice.Brake,At=Car.Position});
                }
            }
            else if(danger&&(need<1.5||Car.Speed<.05))danger=false;
            Car.Control=Pedals(danger?-20:Car.Halts||WishesRound?Math.Min(acceleration,Car.Speed>.6?-2.2:-.8):acceleration);
            if(Car.Stops)Car.Control=Pedals(-6.5);Car.Control.Steer=Steer();if(!Car.Stops)MindBlocker();MindWish();
        }

        private double Horizon=>Math.Max(40,Car.Speed*Car.Speed/(2*Personality.Braking*.6)+Car.Speed+25);

        // ---- lanes ----

        private void ThinkAboutLanes()
        {
            if(changing&&(Car.LaneDistance>=changeStart+changeLength||Car.Speed<.3&&Remaining<5)){changing=passChanging=false;changeFromLane=-1;signalled=Car.Indicator;signalledAt=world.Time;}
            if(Passing||WishesRound){wantedSide=0;return;}
            Car.Indicator=changing?Car.Indicator:wantedSide;
            RoadLane lane=CurrentLane;
            // Keep turn signals active while executing a turn or U-turn through the intersection.
            if(lane.IsConnector)
            {
                Car.Indicator=lane.Turn==TurnKind.Left||lane.Turn==TurnKind.UTurn?1:lane.Turn==TurnKind.Right?-1:0;
                wantedSide=ManualLaneChange=0;return;
            }
            if(!changing&&ManualLaneChange!=0&&!Keeps&&Errand==null)
            {
                int targetId=ManualLaneChange>0?lane.Left:lane.Right;
                if(targetId<0||Remaining<12){ManualLaneChange=0;}
                else
                {
                    Car.Indicator=ManualLaneChange;
                    if(wantedSide!=ManualLaneChange){wantedSide=ManualLaneChange;wantedSince=world.Time;}
                    if(world.Time-wantedSince>=.45&&IsSafe(world.Network.Lanes[targetId],true)){int s=ManualLaneChange;ManualLaneChange=0;BeginChange(world.Network.Lanes[targetId],s);}
                    return;
                }
            }
            if(!changing&&NextLane>=0&&!NextIsNeighbour&&wantedSide==0)
            {
                TurnKind turn=world.Network.Lanes[NextLane].Turn;
                if(Remaining<(turn==TurnKind.UTurn?55:45))
                    Car.Indicator=turn==TurnKind.Left||turn==TurnKind.UTurn?1:turn==TurnKind.Right?-1:0;
            }
            if(changing){wantedSide=0;return;}
            // At fifty that is longer than many a street: the one who drives the car of the player also goes over later, while they brake for the line.
            double latest=Onward>=0?ChangeDistance*.7+DecisionDistance*.45+3:ChangeDistance+DecisionDistance*(Alert?.4:1)+8;
            // The old way is at its end and they have been told to go somewhere else.
            if(NextLane<0)Plan(Remaining>=latest);bool must=NextIsNeighbour;
            // Too late for the planned lane: take whatever this lane offers and plan again.
            if(Keeps||Errand!=null){wantedSide=0;return;}
            if(must&&Remaining<latest){wantedSide=0;Plan(false);return;}
            if(world.Time<nextThought)return;
            nextThought=world.Time+.2;
            // Pre-position early for upcoming turns (1-2 blocks ahead), balance into empty straight lanes on approach, or overtake.
            int side=0;
            if(must)side=NextLane==lane.Left?1:-1;
            else if(Car.Claim<0&&Remaining>=latest)
            {
                if(Onward<0)side=QueueBalanceSide(lane);
                if(side==0&&(Onward>=0||Early||NextChange(220)!=0||UpcomingTurnSide(240)!=0))side=EarlySide(lane);
                if(side==0&&Onward<0)side=PreferredSide(lane);
            }
            
            if(side==0){wantedSide=0;return;}
            // A bus that goes over several lanes keeps its signal on from one to the next.
            if(side!=wantedSide){wantedSide=side;wantedSince=Onward>=0&&side==signalled&&world.Time-signalledAt<.5?world.Time-1:world.Time;return;}
            // Indicate before moving: hurried drivers and assertive merges move sooner, polite drivers wait longer.
            double signalWait=Personality.Politeness<.25?.45:must||Alert?.65:.8;
            if(world.Time-wantedSince<signalWait)return;
            RoadLane target=world.Network.Lanes[side>0?lane.Left:lane.Right];
            bool assertive=must||world.Time-wantedSince>1.5||Personality.Politeness<.26;
            if(!must&&!HasSwingOutClearance(lane))return;
            if(IsSafe(target,assertive))BeginChange(target,side,!must);
        }

        // Ensure enough bumper clearance to the leader in the current lane before starting a voluntary swing-out.
        private bool HasSwingOutClearance(RoadLane lane)
        {
            LaneAcceleration(lane,Car.LaneDistance,Car,out _,out var ahead,out double front);
            if(ahead==null)return true;
            double gap=front-(Car.Length+ahead.Length)*.5;
            double dv=Math.Max(0,Car.Speed-ahead.Speed);
            if(gap<Math.Max(3.8,dv*1.15+2.5))return false;
            return Follow(Car,gap,ahead.Speed)>-2.6;
        }

        private void BeginChange(RoadLane target,int side,bool voluntary=false)
        {
            int fromLane=Car.Lane;
            double s=target.Project(Car.Position,out double lateral);
            Car.Claim=-1;Car.Lane=target.Id;Car.LaneDistance=s;Car.LaneOffset=lateral;
            changing=true;passChanging=false;changeFromLane=fromLane;changeStart=s;changeLength=ChangeDistance;changeOffset=lateral;
            // Changing into an outer kerb lane or with a long vehicle uses a flatter ramp to prevent overshooting off the road.
            if((Car.Length>8&&side>0&&target.Left<0||side<0&&target.Right<0)&&target.Length-s>12)
                changeLength=Math.Max(changeLength,Math.Min(30,target.Length-s-4));
            Car.Indicator=side;wantedSide=0;nextChangeTime=world.Time+(voluntary?(Alert?5.0:6.0):(Alert?3.5:4.5));LaneChanges++;
            if(voluntary){lastVoluntarySide=side;lastVoluntaryTime=world.Time;}
            if(NextLane==target.Id){routeIndex++;if(target.Id==Destination){Arrivals++;Plan(true);}PublishNext();}
            else Plan(true);
        }

        // When approaching an intersection (within ~82m), notice queued cars ahead and move into an empty/shorter adjacent lane that supports the same maneuver (Straight, Left, or Right).
        private int QueueBalanceSide(RoadLane lane)
        {
            if(world.Time<nextChangeTime||NextLane<0)return 0;
            TurnKind wantTurn=world.Network.Lanes[NextLane].Turn;
            if(wantTurn==TurnKind.UTurn)return 0;
            // Only decide once reasonably close to the intersection so drivers react naturally rather than pre-sorting from far away.
            if(Remaining>82||Remaining<ChangeDistance+6)return 0;
            if(lane.Left<0&&lane.Right<0)return 0;
            int QueueCount(int laneId,double fromS,out double nearestGap)
            {
                int count=0;nearestGap=double.PositiveInfinity;
                foreach(int id in near)
                {
                    var o=world.Vehicles[id];
                    if(o==Car||o.Aside||o.Walker||o.Lane!=laneId)continue;
                    double gap=o.LaneDistance-fromS-(Car.Length+o.Length)*.5;
                    if(gap>0&&o.Speed<5.0){count++;if(gap<nearestGap)nearestGap=gap;}
                }
                return count;
            }
            int hereQ=QueueCount(lane.Id,Car.LaneDistance,out double frontGap);
            // Need at least one queued car ahead and enough nose clearance to steer out cleanly.
            if(hereQ<1||frontGap<2.2)return 0;
            int turnHint=wantTurn==TurnKind.Left?1:wantTurn==TurnKind.Right?-1:UpcomingTurnSide(260);
            int bestSide=0;double bestScore=0;
            for(int side=1;side>=-1;side-=2)
            {
                int id=side>0?lane.Left:lane.Right;if(id<0)continue;
                RoadLane target=world.Network.Lanes[id];
                bool matchesTurn=false;
                foreach(int next in target.Successors)if(world.Network.Lanes[next].Turn==wantTurn){matchesTurn=true;break;}
                if(!matchesTurn||!KeepsRoute(target))continue;
                double s=target.Project(Car.Position,out _);
                int thereQ=QueueCount(target.Id,s,out _);
                int diff=hereQ-thereQ;
                // Prefer empty lanes immediately (diff >= 1 when thereQ == 0) or notably shorter queues (diff >= 2).
                if(!(thereQ==0&&hereQ>=1)&&diff<2)continue;
                if(!IsSafe(target,false))continue;
                double score=diff*2.0+(thereQ==0?1.5:0)+(turnHint==side?1.2:turnHint==-side?-0.6:0);
                if(score>bestScore){bestScore=score;bestSide=side;}
            }
            return bestSide;
        }

        // MOBIL overtaking & lane-selection with keep-right habit, slow-vehicle lane separation, and 2-lane country overtaking. Returns 1 left, -1 right, 0 stay.
        private int PreferredSide(RoadLane lane)
        {
            if(world.Time<nextChangeTime||Car.Speed<2.5)return 0;
            if(lane.Left<0&&lane.Right<0){TryCountryOvertake(lane);return 0;}
            double here=LaneAcceleration(lane,Car.LaneDistance,Car,out var behindHere,out var aheadHere,out double aheadGap);
            double wanted=Limit(lane)*world.Caution;
            double frontGap=aheadHere!=null?aheadGap-(Car.Length+aheadHere.Length)*.5:double.PositiveInfinity;
            // Never start a voluntary overtake when already too close to the leader's rear bumper.
            if(aheadHere!=null&&(frontGap<Math.Max(3.8,Math.Max(0,Car.Speed-aheadHere.Speed)*1.15+2.5)||Follow(Car,frontGap,aheadHere.Speed)<=-2.6))return 0;
            // Held up by a noticeably slower vehicle ahead: proactively look to overtake (preferring left).
            bool heldUp=aheadHere!=null&&frontGap<48&&aheadHere.Speed<wanted*(Alert?.90:.84)&&here<Personality.Acceleration*.45;
            bool slowCruiser=Onward>=0||Car.Length>5.3||Personality.SpeedFactor<.94;
            int turnHint=UpcomingTurnSide(240);
            int best=0;double bestGain=0;
            for(int side=1;side>=-1;side-=2)
            {
                int id=side>0?lane.Left:lane.Right;if(id<0)continue;
                // Do not voluntarily drift away from an upcoming turn just to weave back later.
                if(!heldUp&&turnHint!=0&&side==-turnHint)continue;
                RoadLane target=world.Network.Lanes[id];
                if(!KeepsRoute(target))continue;
                double s=target.Project(Car.Position,out _),there=LaneAcceleration(target,s,Car,out var behindThere,out var aheadThere,out double aheadThereCenter);
                double aheadThereGap=aheadThere!=null?aheadThereCenter-(Car.Length+aheadThere.Length)*.5:double.PositiveInfinity;
                // When held up, do not jump into an adjacent lane that is also immediately blocked by a similar-speed car.
                if(heldUp&&aheadThere!=null&&aheadThereGap<20&&aheadThere.Speed<=aheadHere.Speed+1.5)continue;
                double others=0;
                double behindThereGap=double.PositiveInfinity;
                if(behindThere!=null)
                {
                    behindThereGap=s-behindThere.LaneDistance-(Car.Length+behindThere.Length)*.5;
                    others+=Math.Min(0,Follow(behindThere,behindThereGap,Car.Speed)-LaneAcceleration(target,behindThere.LaneDistance,behindThere,out _,out _,out _));
                }
                bool fastBehind=false;
                if(behindHere!=null)
                {
                    double gap=Car.LaneDistance-behindHere.LaneDistance-(Car.Length+behindHere.Length)*.5;
                    others+=Math.Max(0,LaneAcceleration(lane,Car.LaneDistance,behindHere,out _,out _,out _,Car)-Follow(behindHere,gap,Car.Speed));
                    fastBehind=side<0&&(behindHere.Speed>Car.Speed+1.5||behindHere.External&&behindHere.Speed>Car.Speed+.5)&&gap<34;
                }
                // Prevent ping-pong: do not immediately reverse a recent voluntary lane change unless held up or yielding to a faster car behind.
                if(!heldUp&&!fastBehind&&lastVoluntarySide!=0&&side==-lastVoluntarySide&&world.Time-lastVoluntaryTime<(Alert?6.5:7.5))continue;
                // When voluntarily returning right, ensure the right lane is clear ahead and we have cleanly cleared any car we passed.
                if(side<0&&!heldUp)
                {
                    if(aheadThere!=null&&(aheadThereGap<48||aheadThere.Speed<wanted*.92))continue;
                    if(behindThere!=null&&behindThereGap<Math.Max(8.0,Math.Max(0,behindThere.Speed-Car.Speed)*1.5+6.0))continue;
                }
                // Require a meaningful acceleration gain when overtaking so cars don't weave between equally busy lanes.
                if(heldUp&&there-here<.35)continue;
                // Lower threshold when overtaking a slow leader; slow/heavy vehicles prefer right lanes; yield fast lane to faster cars behind.
                double bias=heldUp?(side>0?.18:.28):fastBehind&&Personality.Politeness>=.22?-.42:slowCruiser?(side<0?-.24:.48):(side>0?.32:-.10);
                double gain=there-here+Personality.Politeness*others-bias;
                if(gain>bestGain&&IsSafe(target,heldUp&&Personality.Politeness<.28)){best=side;bestGain=gain;}
            }
            return best;
        }
        // On 2-lane undivided outer/country roads, overtake a slow moving vehicle across the centerline when oncoming traffic is clear.
        private void TryCountryOvertake(RoadLane lane)
        {
            if(Passing||changing||Errand!=null||Car.Length>6||Onward>=0||lane.IsConnector||lane.Length<140||Remaining<120||Car.Speed<4)return;
            // Only overtake on straight stretches (low curvature).
            int seg=lane.SegmentAt(Car.LaneDistance);if(lane.SegmentCurvature[seg]>.008)return;
            double wanted=Limit(lane)*world.Caution;
            TrafficVehicle slow=null;double gap=double.PositiveInfinity;
            foreach(int id in near)
            {
                var o=world.Vehicles[id];if(o==Car||o.Aside||o.Walker||o.Lane!=lane.Id)continue;
                double d=o.LaneDistance-Car.LaneDistance-(Car.Length+o.Length)*.5;
                if(d>0&&d<32&&d<gap){gap=d;slow=o;}
            }
            if(slow==null||slow.Speed<.8||slow.Speed>wanted*.76)return;
            // Require safe swing-out clearance and a real speed advantage so we don't rear-end or linger beside the leader.
            double dv=Math.Max(0,Car.Speed-slow.Speed);
            if(gap<Math.Max(6.0,dv*1.2+4.0))return;
            double overtakeSpeed=Math.Min(wanted*1.12,slow.Speed+6.5);
            if(overtakeSpeed-slow.Speed<3.5)return;
            // Check oncoming traffic for 180m ahead in the opposing lane (to our left).
            foreach(int id in near)
            {
                var o=world.Vehicles[id];if(o==Car||o==slow||o.Aside||o.Walker)continue;
                if(TrafficVector.Dot(o.Forward,Car.Forward)>-.5)continue;
                double ahead=TrafficVector.Dot(o.Position-Car.Position,Car.Forward);
                if(ahead>-10&&ahead<185)return;
            }
            if(!Room(lane,Car.LaneDistance-4,Car.LaneDistance+110,lane.Width,false))return;
            Passing=true;passClaim=false;passTarget=slow;passBase=-Car.LaneDistance;passOffset=lane.Width;
            passRamp=TrafficMath.Clamp(gap*.75,5.0,12.0);
            double estTime=(gap+slow.Length+Car.Length+8)/Math.Max(3.5,overtakeSpeed-slow.Speed);
            passTo=Math.Max(gap+slow.Length+Car.Length+12,overtakeSpeed*estTime);
            passOvertakeSpeed=overtakeSpeed;
            nextChangeTime=world.Time+10;Passes++;
        }

        // A voluntary change may not cost the turn that is coming up.
        private readonly List<int> other_=new List<int>();
        private bool KeepsRoute(RoadLane target)
        {
            if(NextLane<0||target.Id==NextLane)return true;
            // Who is expected somewhere does not take a lane from which the way there is a good deal longer.
            if(Car.Bound&&FixedDestination>=0&&FixedDestination==Destination&&Car.Lane!=Destination)
            {double now=world.Router.Find(Car.Lane,Destination,other_),then=world.Router.Find(target.Id,Destination,other_,false);if(then>now+10)return false;}
            TurnKind turn=world.Network.Lanes[NextLane].Turn;
            foreach(int next in target.Successors)if(world.Network.Lanes[next].Turn==turn)return true;
            return Remaining>2*ChangeDistance+DecisionDistance+8+3*Car.Speed;
        }

        // IDM acceleration car would have at distance s on a lane, ignoring one other car (uses spatial hash 'near').
        private double LaneAcceleration(RoadLane lane,double s,TrafficVehicle car,out TrafficVehicle behind,out TrafficVehicle ahead,out double front,TrafficVehicle ignore=null)
        {
            ahead=null;behind=null;front=double.PositiveInfinity;double back=double.NegativeInfinity;
            foreach(int id in near)
            {
                var other=world.Vehicles[id];
                if(other==car||other==Car||other==ignore||other.Lane<0||other.Aside)continue;
                double d;
                if(other.Lane==lane.Id)d=other.LaneDistance-s;
                else if(lane.Successors.Contains(other.Lane))d=lane.Length+other.LaneDistance-s;
                else continue;
                if(d>=0&&d<front){front=d;ahead=other;}
                else if(d<0&&d>back){back=d;behind=other;}
            }
            return ahead==null||front>120?Follow(car,double.PositiveInfinity,0):Follow(car,front-(car.Length+ahead.Length)*.5,ahead.Speed);
        }
        private double Follow(TrafficVehicle car,double gap,double leaderSpeed)
        {
            var who=car.Driver!=null?car.Driver.Personality:Personality;
            var l=car.Lane>=0?world.Network.Lanes[car.Lane]:CurrentLane;double limit=car==Car?Limit(l):l.SpeedLimit*who.SpeedFactor;
            return IntelligentDriver(who,car.Speed,limit*world.Caution,gap,leaderSpeed);
        }

        private bool IsSafe(RoadLane target,bool must)
        {
            double brake=must?3.2:2.1,minGap=must?1.4:2.0,rearTime=must?1.25:1.9,s=target.Project(Car.Position,out _);
            // Somebody long needs a little of the lane beyond as well: not while others go by there.
            int beyond=Car.Length>8&&Remaining>ChangeDistance+DecisionDistance+6?target.Left==Car.Lane?target.Right:target.Right==Car.Lane?target.Left:-1:-1;
            foreach(int id in near)
            {
                var other=world.Vehicles[id];if(other==Car)continue;
                if(beyond>=0&&!other.Walker&&!other.Aside&&TrafficVector.Dot(other.Forward,Car.Forward)>.7&&(other.Lane==beyond||other.Claim>=0&&world.Network.Lanes[beyond].Predecessors.Contains(other.Claim)))
                {double d_=TrafficVector.Dot(other.Position-Car.Position,Car.Forward),dv=other.Speed-Car.Speed,r=Car.Length*.5+other.Length*.5+1;double a=d_+dv*1.5,b=d_+dv*4;if(Math.Min(a,b)<r&&Math.Max(a,b)>-r)return false;}
                double at=target.Project(other.Position,out double lateral);
                TrafficVector direction=target.DirectionAt(at);
                other.HalfExtents(direction,out double along,out double across);
                // Also detect parked/stopped trailers or vehicles encroaching on the rightmost lane landing zone.
                bool inLane=Math.Abs(lateral)-across<Car.Width*.5+(other.Aside?.35:.4)&&at>-20&&at<target.Length+20||other.Lane==target.Id&&!other.Aside;
                // Cars about to enter the lane from a connector.
                int entering=other.Claim>=0?other.Claim:other.Lane;
                if(!inLane&&entering>=0&&target.Predecessors.Contains(entering))
                {
                    RoadLane c=world.Network.Lanes[entering];
                    at=other.Lane==entering?other.LaneDistance-c.Length:other.LaneDistance-world.Network.Lanes[other.Lane].Length-c.Length;
                    inLane=true;
                }
                if(!inLane)continue;
                double d=at-s,gap=Math.Abs(d)-along-Car.Length*.5;
                if(other.Aside&&d>=-2&&d<ChangeDistance+8)return false;
                double speed=TrafficVector.Dot(other.Velocity,direction);
                double needGap=other.External?Math.Max(minGap,2.0):minGap;
                if(gap<needGap)return false;
                if(d>0)
                {
                    if(Follow(Car,gap,speed)<-brake)return false;
                }
                else if(Follow(other,gap,Car.Speed)<-brake||gap<(speed-Car.Speed)*rearTime+needGap)return false;
            }
            return true;
        }

        // ---- path ----

        private void BuildPath()
        {
            path.Clear();measured=false;double horizon=Math.Max(Horizon,Car.Speed*Car.Speed/(2*Math.Max(1.8,Personality.Braking*.85))+35),offset=0,passed=0;int index=routeIndex;double from=Car.LaneDistance;
            for(int lane=Car.Lane;;)
            {
                RoadLane l=world.Network.Lanes[lane];bool blend=changing&&lane==Car.Lane,around=Passing&&passBase+passed<passTo+PassBack;
                for(int i=l.SegmentAt(from);i<l.Points.Length-1;i++)
                {
                    double k=Math.Max(l.SegmentCurvature[i],1e-6);
                    double lat=Personality.LateralAcceleration;
                    if(l.IsConnector)
                    {
                        if(l.Turn==TurnKind.UTurn)lat*=.68;
                        else if(l.Turn==TurnKind.Right)lat*=Alert?.92:.85;
                        else if(l.Turn==TurnKind.Left)lat*=Alert?1.15:.92;
                    }
                    else if(k>.004)lat*=Alert?.85:.90;
                    double curveCap=Math.Sqrt(lat*world.Caution/k);
                    if(l.IsConnector&&l.Turn==TurnKind.Left)curveCap=Math.Max(curveCap,Alert?4.8:4.2);
                    double cap=Math.Min(Limit(l)*world.Caution,curveCap);
                    if(l.IsConnector)
                    {
                        if(l.Turn==TurnKind.UTurn)cap=Math.Min(cap,4.0);
                        else if(l.Turn==TurnKind.Right)cap=Math.Min(cap,Alert?7.0:7.5);
                        else if(l.Turn==TurnKind.Left)cap=Math.Min(cap,Alert?9.5:10.2);
                    }
                    double a=Math.Max(from,l.Distances[i]),b=l.Distances[i+1];if(around&&passBase+passed+a<passTo+PassBack)cap=Math.Min(cap,passOvertakeSpeed>0?passOvertakeSpeed:PassSpeed);else if(blend&&passChanging)cap=Math.Min(cap,PassSpeed);passStart=passBase+passed;
                    AddPoint(l,i,a,offset+a-from,cap,blend);
                    if(around||!blend&&!l.IsConnector&&l.Length>50&&world.Sight!=null)for(double s=a+(around?1.3:8),step=around?1.3:8;s<b-.1&&s<a+horizon;s+=step)AddPoint(l,i,s,offset+s-from,cap,blend);
                    else if(blend)for(double s=a+2.5;s<b-.1&&s<changeStart+changeLength+2.5;s+=2.5)AddPoint(l,i,s,offset+s-from,cap,true);
                }
                offset+=l.Length-from;from=0;
                int next=index+1<route.Count?route[index+1]:-1;
                bool ends=next<0||next==l.Left||next==l.Right||offset>horizon;
                passed+=l.Length;passStart=passBase+passed-l.Length;if(ends){AddPoint(l,l.Points.Length-2,l.Length,offset,double.PositiveInfinity,blend);return;}
                index++;lane=next;
            }
        }
        private void AddPoint(RoadLane l,int guess,double s,double at,double cap,bool blend)
        {
            int piece=l.SegmentAt(s,guess);TrafficVector p=l.PointIn(piece,s);
            if(blend)
            {
                double t=TrafficMath.Clamp((s-changeStart)/changeLength,0,1);
                // Cubic S-curve has a gentler peak slope than quintic, preventing edge-lane overshoot into kerbs or parked cars.
                bool gentle=Car.Length>8||Alert||l.Right<0||l.Left<0;
                p+=l.DirectionIn(piece).Left*(changeOffset*(1-(gentle?t*t*(3-2*t):t*t*t*(10+t*(6*t-15)))));
            }
            double aside=Aside(l,s);if(aside!=0)p+=l.DirectionIn(piece).Left*aside;
            path.Add(new PathPoint{P=p,S=at,Cap=cap});
        }

        // The pieces of the path with their lengths and directions, and a box around them all. Whoever builds another path says so.
        private struct Piece{public TrafficVector From,Way;public double Length,S;}
        private Piece[] pieces=new Piece[32];
        private int pieceCount;private bool measured;
        private double pathX0,pathX1,pathZ0,pathZ1;
        private void MeasurePath()
        {
            measured=true;int n=path.Count-1;pieceCount=Math.Max(0,n);if(n<=0)return;if(pieces.Length<n)pieces=new Piece[Math.Max(n,pieces.Length*2)];
            var a=path[0].P;pathX0=pathX1=a.X;pathZ0=pathZ1=a.Z;
            for(int i=0;i<n;i++)
            {
                var b=path[i+1].P;TrafficVector d=b-a;double length=d.Length;if(length>=1e-6)d*=1/length;
                ref var q=ref pieces[i];q.From=a;q.Way=d;q.Length=length;q.S=path[i].S;a=b;
                if(b.X<pathX0)pathX0=b.X;else if(b.X>pathX1)pathX1=b.X;if(b.Z<pathZ0)pathZ0=b.Z;else if(b.Z>pathZ1)pathZ1=b.Z;
            }
        }
        // Nearest place on the path; false when the point is behind the start or too far to the side.
        private bool ProjectOnPath(TrafficVector p,out double s,out double lateral,out TrafficVector direction)
        {
            if(!measured)MeasurePath();
            double best=15*15;s=0;lateral=0;direction=default;bool found=false;
            // Nothing further away than that counts.
            if(p.X<pathX0-15.01||p.X>pathX1+15.01||p.Z<pathZ0-15.01||p.Z>pathZ1+15.01)return false;
            for(int i=0;i<pieceCount;i++)
            {
                ref var q=ref pieces[i];double length=q.Length;if(length<1e-6)continue;
                TrafficVector d=q.Way,r=p-q.From;double along=TrafficVector.Dot(r,d);
                if(along<0&&i==0){if((r).SquareLength<best){best=r.SquareLength;found=false;}continue;}
                double clamped=TrafficMath.Clamp(along,0,length),distance=(r-d*clamped).SquareLength;
                if(distance<best){best=distance;s=q.S+along;lateral=TrafficVector.Cross(d,r);direction=d;found=true;}
            }
            return found;
        }

        // ---- intersections ----

        // Returns the distance from the front bumper to where the car must stop, or infinity.
        private double ManageClaim()
        {
            RoadLane lane=CurrentLane;
            if(lane.IsConnector)
            {
                // Look past this junction to the next line.
                double ahead=Remaining;
                for(int i=routeIndex+1;i<route.Count&&ahead<Horizon;i++)
                {
                    RoadLane l=world.Network.Lanes[route[i]];
                    if(l.IsConnector&&world.Arbiter.NeedsClaim(l.Id))return ahead-Car.Length*.5-StopBeforeLine;
                    ahead+=l.Length;
                }
                return double.PositiveInfinity;
            }
            double stop=Remaining-Car.Length*.5-StopBeforeLine;
            int connector=Car.NextConnector;
            if(connector<0)return stop;
            // Creep up to the edge on a priority merge, keeping the bumper behind the line.
            var junctionLane=world.Network.Lanes[connector];
            if(junctionLane.Turn==TurnKind.Right&&world.Arbiter.Merges(junctionLane)&&
                world.Network.Intersections[junctionLane.Intersection].Control==IntersectionControl.Priority)
                stop+=StopBeforeLine-.45;
            if(!world.Arbiter.NeedsClaim(connector)&&(Car.Claim>=0||!world.Arbiter.Swings(Car,connector)))return double.PositiveInfinity;
            if(Car.Claim==connector)
            {
                // Personality-dependent dilemma zone: careful drivers brake earlier on yellow, hurried drivers commit cleanly.
                double yellowBrake=Car.Speed>14.5?6.6:TrafficMath.Clamp(4.2+1.8*Personality.Politeness,3.8,5.8);
                bool canStop=Car.Speed*Car.Speed/yellowBrake+Car.Speed*.15<stop;
                var color=world.Arbiter.Color(connector);
                // Who came to stand with the nose a little over the line, behind another, waits there for the next green.
                if(color==SignalColor.Red&&Car.Speed<.1&&stop>-2.2)canStop=true;
                if(passClaim)return double.PositiveInfinity;
                bool open=atRed||color==SignalColor.Green||color==SignalColor.Yellow&&clearing;
                if(!canStop)return double.PositiveInfinity;
                var held=world.Network.Lanes[connector];
                if(open&&IsFirst()&&!holdAtLine&&blocked<1&&
                    !world.Arbiter.Merges(held))return double.PositiveInfinity;
                Car.Claim=-1;atRed=false;
            }
            if(stop>DecisionDistance||Car.Claim>=0||changing||holdAtLine||blocked>=1||!IsFirst())return stop;
            if(!Car.Hurries&&!Alert&&Drowsy(connector)){Car.Wait=WaitReason.Signal;return stop;}
            RoadLane c=world.Network.Lanes[connector];double slowest=Limit(c)*world.Caution;
            foreach(double k in c.SegmentCurvature)slowest=Math.Min(slowest,Math.Sqrt(Personality.LateralAcceleration/Math.Max(k,1e-6)));
            // Long waits make drivers accept smaller gaps, never less than .6 s.
            double margin=Math.Max(.6,Personality.CrossingMargin-.04*Car.StoppedTime);
            var refusal=world.Arbiter.Evaluate(Car,connector,margin,Personality.Acceleration*.7,slowest,out int blocker);
            if(refusal==WaitReason.None){Car.Claim=connector;atRed=world.Arbiter.Color(connector)==SignalColor.Red;clearing=world.Arbiter.Color(connector)==SignalColor.Yellow;return double.PositiveInfinity;}
            Car.Wait=refusal;Car.WaitFor=blocker;
            // The road ahead stays full: go round it. Fixed-route buses wait longer before ever detouring off their line.
            // So do those for whom there was no gap in two greens.
            double exitWait=Onward>=0?50:(jam>4?6:20);
            if((refusal==WaitReason.ExitFull&&Car.StoppedTime>exitWait||jam>(Onward>=0?30:9)&&refusal==WaitReason.Occupied||(refusal==WaitReason.Occupied||refusal==WaitReason.Priority)&&Car.StoppedTime>75)&&world.Time>nextDetour){nextDetour=world.Time+10;TryOtherExit();}
            return stop;
        }
        // Everybody ahead in this lane already has the right to go (uses spatial hash 'near').
        private bool IsFirst()
        {
            foreach(int id in near)
            {
                var other=world.Vehicles[id];
                if(other!=Car&&other.Lane==Car.Lane&&!other.Aside&&other.LaneDistance>Car.LaneDistance&&other.Claim<0)return false;
            }
            return true;
        }

        // The exit is full: leave by another road.
        internal bool TryOtherExit()
        {
            if(CurrentLane.IsConnector||Car.NextConnector<0||Car.Claim>=0)return false;
            var options=CurrentLane.Successors;if(options.Count<2)return false;
            int at=options.IndexOf(Car.NextConnector),pick=options[(at+1)%options.Count];
            var pickTurn=world.Network.Lanes[pick].Turn;
            if(Onward>=0&&pickTurn==TurnKind.Right||(Onward>=0||Car.Length>7)&&pickTurn==TurnKind.UTurn)return false;
            int exit=world.Network.Lanes[pick].Successors[0];
            if(exit==Destination)PickDestination();
            if(exit==Destination||world.Router.Find(exit,Destination,scratch,true,true,Rights,UTurns)==double.PositiveInfinity)return false;
            route.Clear();route.Add(Car.Lane);route.Add(pick);route.AddRange(scratch);routeIndex=0;PublishNext();return true;
        }

        // ---- speed ----

        // Fastest acceleration that still meets speed target at distance d with comfortable braking.
        private double Approach(double d,double target)
        {
            double v=Car.Speed,b=Personality.Braking;
            if(v<=target)return double.PositiveInfinity;
            if(d<.3)return target<=0?-Math.Max(b,v*v/.6):-Math.Max(b,(v-target)*2.4);
            double need=(v*v-target*target)/(2*d),r=need/b;
            if(r<.45)return double.PositiveInfinity;
            return r<1?Personality.Acceleration+(r-.45)/.55*(-need-Personality.Acceleration):Math.Max(-Math.Max(b*2.4,5.5),-need-(r-1)*b*1.3);
        }

        private double FollowPath(double stop)
        {
            double v=Car.Speed,cap=path[0].Cap;
            double result=v<=cap?Personality.Acceleration*(1-Math.Pow(v/Math.Max(cap,.1),4)):-Math.Min(Math.Max(Personality.Braking*2.2,4.8),2.4*(v-cap));
            // Reach a lower speed before turn-in, allowing for brake response and the front overhang.
            double lead=Car.Length*.5+v*((Alert||Car.Bodied) ? .32 : .18);
            foreach(var p in path)if(p.S>0)
                result=Math.Min(result,Approach(p.Cap<cap?Math.Max(0,p.S-lead):p.S,p.Cap));
            if(stop<double.PositiveInfinity)
            {
                result=Math.Min(result,Approach(stop,0));
                if(stop<.4)result=Math.Min(result,-1);
            }
            return result;
        }

        public static double IntelligentDriver(DriverPersonality who,double v,double wanted,double gap,double leaderSpeed)
        {
            double free=1-Math.Pow(v/Math.Max(wanted,.1),4);
            if(double.IsPositiveInfinity(gap))return who.Acceleration*Math.Max(free,-2);
            if(gap<.1)return -8;
            double desired=who.StandstillGap+Math.Max(0,v*who.TimeGap+v*(v-leaderSpeed)/(2*Math.Sqrt(who.Acceleration*who.Braking)));
            return Math.Max(-8,who.Acceleration*(Math.Max(free,-2)-desired*desired/(gap*gap)));
        }

        // need is the braking that avoids the most urgent car, for the emergency decision.
        private double FollowCars(double stop,out double need)
        {
            double result=Personality.Acceleration;need=0;urgent=null;
            bool granted=Car.GrantUntil>world.Time;double margin=granted?.05:changing&&!passChanging?SideMargin+.4:Errand!=null&&Errand.Now==TrafficErrand.Phase.In&&Equals(Errand.Purpose,"Kerb")?SideMargin+.3:SideMargin,closest=double.PositiveInfinity;
            double wanted=Limit(CurrentLane)*world.Caution,line=stop+StopBeforeLine+Car.Length*.5;
            foreach(int id in near)
            {
                // Who waits at the kerb lets the cars by, unless they stand where this one is about to turn.
                var other=world.Vehicles[id];if(other==Car)continue;bool waits=other.Waiting;if(waits&&Errand!=null)continue;
                if(other.External&&(other=sight.Know(other))==null)continue;
                bool ahead=ProjectOnPath(other.Position,out double s,out double lateral,out TrafficVector direction);
                double gap=0,speed=0;bool relevant=false;
                if(ahead)
                {
                    other.HalfExtents(direction,out double along,out double across);
                    gap=s-along-Car.Length*.5;speed=TrafficVector.Dot(other.Velocity,direction);
                    // Nobody squeezes past somebody on foot while changing lanes: a good metre, or they wait.
                    // Somebody long who comes over from the side does not stop exactly at the line.
                    if(other.Length>8&&Math.Abs(lateral)>1.6&&other.Driver!=null&&other.Driver.changing&&TrafficVector.Cross(direction,other.Forward)*lateral<-.1)across+=.75;
                    bool overlaps=Math.Abs(lateral)-across<Car.Width*.5+(waits?.08:other.Walker&&other.Works?Math.Max(margin,.85):changing&&other.Walker&&!granted?Math.Max(margin,Rooted(other)?.7:1.15):margin);if(waits&&!overlaps)continue;
                    // A car that signals into my lane is my leader before it arrives.
                    bool merging=other.Driver!=null&&(other.Driver.Changing||other.Driver.Errand!=null&&other.Driver.Errand.Over&&other.Driver.Errand.Now==TrafficErrand.Phase.In)&&other.Lane==Car.Lane&&gap>-1;
                    // The one ahead in the lane this car is moving into is its leader from the start.
                    bool joining=changing&&other.Lane==Car.Lane&&!other.Aside&&gap>-1;
                    // While still physically straddling the lane we are leaving, keep guarding against clipping its leader's rear corner.
                    bool leaving=false;
                    if(changing&&!passChanging&&changeFromLane>=0&&other.Lane==changeFromLane&&!other.Aside&&Math.Abs(Car.LaneOffset)>1.25&&gap>-1&&gap<ChangeDistance*.6)
                    {
                        var rel=other.Position-Car.Position;
                        double fwd=TrafficVector.Dot(rel,Car.Forward),lat=Math.Abs(TrafficVector.Cross(Car.Forward,rel));
                        if(fwd>0&&lat<(Car.Width+other.Width)*.5+.35)leaving=true;
                    }
                    relevant=(overlaps||merging||joining||leaving)&&s-along<line;
                }
                if(waits&&!relevant)continue;
                // Stopped half way round another turn, its tail may still stand in this one.
                if(!relevant&&!granted&&!other.Walker&&!other.External&&other.Speed<2.5&&(other.Position-Car.Position).SquareLength<144&&Tail(other,line,out double near_)){gap=near_-Car.Length*.5;speed=0;relevant=true;}
                if(!relevant&&other.External&&WillCutIn(other,out s,out double extent,out speed)){gap=s-extent-Car.Length*.5;relevant=s>0;}
                if(!relevant)continue;
                speed=Math.Max(0,speed);
                if(!waits)gap-=other.Room;
                // More room behind somebody who has no reason to stand there.
                if((other.External||other.Works)&&!other.Walker&&speed<.3)gap-=other.Works?2.2:1.3;
                double a=IntelligentDriver(Personality,Car.Speed,wanted,gap,speed);
                result=Math.Min(result,a);double hard=NeededBraking(gap,speed,Math.Max(0,-other.Acceleration));if(hard>need){need=hard;urgent=other;}
                if(Car.Speed<.5&&gap<Personality.StandstillGap+3&&gap<closest&&gap<stop+Personality.StandstillGap)
                {closest=gap;Car.Wait=WaitReason.Leader;Car.WaitFor=other.Id;}
            }
            return Math.Min(result,LetsIn(wanted));
        }

        // ---- letting others in ----

        // Who has to get over to another lane soon, and to which side: they gladly change a street earlier than at the last moment.
        public bool Early;
        public int Begs=>wantedSide!=0&&!changing&&world.Time-wantedSince>.45?wantedSide:0;
        private int letIn=-1;private double letSince,letNext;
        // Somebody signals into this lane right ahead (citizen car or player blinker): slow down smoothly to open a merge gap.
        private double LetsIn(double wanted)
        {
            var lane=CurrentLane;if(lane.IsConnector||changing||Passing||Errand!=null||world.Time<letNext)return double.PositiveInfinity;TrafficVehicle who=null;double least=34,mine=Car.LaneDistance+Car.Length*.5;
            foreach(int id in near)
            {
                var o=world.Vehicles[id];if(o==Car||o.Walker||o.Aside)continue;
                int begs=o.Driver!=null?o.Driver.Begs:o.External?o.Indicator:0;
                if(begs==0)continue;
                double oAt;
                if(o.External)
                {
                    // Player driving manually with blinker on: check if they are in the adjacent lane signalling toward us.
                    if(TrafficVector.Dot(o.Forward,Car.Forward)<.6)continue;
                    oAt=lane.Project(o.Position,out double lat);
                    if(begs>0?lat>-1.2||lat<-5.5:lat<1.2||lat>5.5)continue;
                    if(Personality.Politeness<.14)continue;
                }
                else
                {
                    if(o.Lane<0||o.Lane!=(begs>0?lane.Right:lane.Left))continue;
                    if(o.Driver.Onward<0&&!Alert&&Personality.Politeness<.18)continue;
                    oAt=o.LaneDistance;
                }
                double gap=oAt-o.Length*.5-mine;if(gap<(o.Length>8||o.External?-.5:.5)||gap>=least)continue;least=gap;who=o;
            }
            if(who==null){letIn=-1;return double.PositiveInfinity;}
            double whoBack=(who.External?lane.Project(who.Position,out _):who.LaneDistance)-who.Length*.5;
            // The one behind the first gap does it, not the whole row.
            foreach(int id in near){var o=world.Vehicles[id];if(o!=Car&&o!=who&&o.Lane==Car.Lane&&!o.Aside&&o.LaneDistance>Car.LaneDistance&&o.LaneDistance<whoBack)return double.PositiveInfinity;}
            if(letIn!=who.Id){letIn=who.Id;letSince=world.Time;}
            double maxWait=who.External||who.Driver?.Onward>=0?10:6;
            if(world.Time-letSince>maxWait){letNext=world.Time+10;letIn=-1;return double.PositiveInfinity;}
            return Math.Max(-2.2,IntelligentDriver(Personality,Car.Speed,wanted,Math.Max(.5,least),who.Speed));
        }

        // The nearest corner of that car in the strip this one is about to drive through.
        private bool Tail(TrafficVehicle other,double line,out double nearest)
        {
            nearest=double.PositiveInfinity;var f=other.Forward*(other.Length*.5);var l=other.Forward.Left*(other.Width*.5);
            for(int i=0;i<4;i++)
            {
                var p=other.Position+f*(i<2?-1:1)+l*(i%2==0?-1:1);if(!ProjectOnPath(p,out double s,out double lateral,out _))continue;
                if(Math.Abs(lateral)<Car.Width*.5+.45&&s>Car.Length*.5-.2&&s<line&&s<nearest)nearest=s;
            }
            return nearest<double.PositiveInfinity;
        }

        private double NeededBraking(double gap,double speed,double leaderBraking)
        {
            double v=Car.Speed,room=Math.Max(.05,gap-.7),need=v>speed?(v-speed)*(v-speed)/(2*room):0;
            // Time to collision below .7 s is an emergency at any speed difference that matters.
            if(v-speed>1&&room/(v-speed)<.7)need=Math.Max(need,EmergencyNeed+1);
            if(leaderBraking>1)need=Math.Max(need,v*v/(2*(room+speed*speed/(2*leaderBraking))));
            return need;
        }

        // Follows the other car's present speed and turn rate for a while and checks
        // whether it would touch the strip this car is about to drive through.
        private bool WillCutIn(TrafficVehicle other,out double s,out double extent,out double speed)
        {
            s=0;extent=0;speed=0;
            if(!ProjectOnPath(other.Position,out double now,out _,out TrafficVector direction))return false;
            for(double t=.1;t<=2.5;t+=.1)
            {
                TrafficVector p=TrafficWorld.Predict(other,t);
                if(!ProjectOnPath(p,out double then,out double lateral,out TrafficVector d))return false;
                other.HalfExtents(d,out double along,out double across);
                if(Math.Abs(lateral)-across>=Car.Width*.5+.2)continue;
                double reach=then-Car.Speed*t;
                // Clear ahead of us, or we have passed before it arrives.
                if(reach-along-Car.Length*.5>Car.Speed*.4+2||reach<-along-Car.Length*.5)continue;
                s=now;extent=along;speed=TrafficVector.Dot(other.Velocity,direction);return true;
            }
            return false;
        }

        // PID on speed. The wanted speed is the wanted acceleration, integrated.
        private TrafficControl Pedals(double acceleration)
        {
            if(acceleration<-8)
            {speedTarget=Car.Speed;speedIntegral=0;return new TrafficControl(0,0,1);}
            if(Car.Speed<.05&&acceleration<=0)
            {speedTarget=0;speedIntegral=0;return new TrafficControl(0,0,.4);}
            speedTarget=TrafficMath.Clamp(speedTarget+acceleration*world.Dt,Math.Max(0,Car.Speed-.5),Car.Speed+.5);
            double error=speedTarget-Car.Speed;
            speedIntegral=TrafficMath.Clamp(speedIntegral+error*world.Dt,-.5,.5);
            double u=acceleration+2*error+.6*speedIntegral+.1*(acceleration-Car.Acceleration)+Car.Limits.Resistance(Car.Speed);
            return u>=0?new TrafficControl(0,Math.Min(1,u/Car.Limits.DriveLimit(Car.Speed)),0):new TrafficControl(0,0,Math.Min(1,-u/Car.Limits.Brake));
        }

        // ---- steering ----

        private double Steer()
        {
            TrafficVector rear=Car.Position-Car.Forward*(Car.Wheelbase*.5);
            bool uturn=CurrentLane.IsConnector&&CurrentLane.Turn==TurnKind.UTurn;
            bool curved=!CurrentLane.IsConnector&&CurrentLane.SegmentCurvature[CurrentLane.SegmentAt(Car.LaneDistance)]>.005;
            double look=OffLane||Passing||passChanging?TrafficMath.Clamp(2.1+.35*Car.Speed,2.9,9):
                uturn?TrafficMath.Clamp(2.3+.28*Car.Speed,3.0,6.5):
                CurrentLane.IsConnector?TrafficMath.Clamp(2.4+.32*Car.Speed,3.2,8.5):
                Alert&&changing?TrafficMath.Clamp(3.0+.42*Car.Speed,4.2,12):
                Alert&&curved?TrafficMath.Clamp(3.0+.42*Car.Speed,4.4,13):
                Alert?TrafficMath.Clamp(3.6+.62*Car.Speed,5.2,20):
                TrafficMath.Clamp(2.2+.45*Car.Speed,Math.Max(3.8,Car.Wheelbase*.85),14);
            bool tracking=!OffLane&&!Passing&&!CurrentLane.IsConnector&&!changing&&Car.Speed>8;
            double gain=TrafficMath.Clamp((Car.Speed-8)/4,0,1);
            if(tracking)
            {
                double preview=Alert||Car.Bodied ? .40 : .34;
                look+=gain*(Math.Min(look,3+preview*Car.Speed)-look);
            }
            bool dampYaw=tracking&&(Alert||Car.Bodied);
            TrafficVector target=path[path.Count-1].P;bool found=false;
            double referenceYaw=0;
            for(int i=0;i<path.Count-1&&!found;i++)
            {
                TrafficVector b=path[i+1].P;if((b-rear).Length<look)continue;
                // Where the segment leaves the circle of radius look around the rear axle.
                TrafficVector a=path[i].P,d=b-a,r=a-rear;
                double qa=d.SquareLength,qb=TrafficVector.Dot(r,d),qc=r.SquareLength-look*look,q=qb*qb-qa*qc;
                if(qa<1e-9)continue;
                if(dampYaw&&i>0&&path[i].S>1)
                {
                    // The heading change between segment midpoints is the turn we want to keep.
                    var first=path[1].P-path[0].P;
                    double span=(path[i].S+path[i+1].S-path[1].S)*.5;
                    if(span>1e-3)referenceYaw=Car.Speed*Math.Atan2(TrafficVector.Cross(first,d),TrafficVector.Dot(first,d))/span;
                }
                target=q>=0?a+d*TrafficMath.Clamp((-qb+Math.Sqrt(q))/qa,0,1):a;found=true;
            }
            if(!found)target+=(path[path.Count-1].P-path[Math.Max(0,path.Count-2)].P).Normalized*look;
            TrafficVector to=target-rear;double distance=Math.Max(1,to.Length);
            double sine=TrafficVector.Cross(Car.Forward,to)/distance;
            double steer=TrafficMath.Clamp(Math.Atan(2*Car.Wheelbase*sine/distance)/Car.MaxSteer,-1,1);
            if(dampYaw)
            {
                // Damp only excess rotation. Damping the full yaw pushes the car outside a bend.
                double correction=TrafficMath.Clamp((Car.YawRate-referenceYaw)*.16,-.12,.12);
                steer=TrafficMath.Clamp(steer-gain*correction-(Alert?(1-gain)*TrafficMath.Clamp(Car.YawRate*.24,-.35,.35):0),-1,1);
                steer=lastSteer+(steer-lastSteer)*(1-Math.Exp(-world.Dt*18));
            }
            else if(Alert&&!OffLane&&!Passing)
            {
                // Stronger yaw damping during and after lane changes prevents overshooting into the kerb on the soft-body car.
                double damp=uturn?0:changing?TrafficMath.Clamp(Car.YawRate*.32,-.45,.45):CurrentLane.IsConnector?TrafficMath.Clamp(Car.YawRate*.14,-.22,.22):TrafficMath.Clamp(Car.YawRate*.24,-.35,.35);
                steer=TrafficMath.Clamp(steer-damp,-1,1);
                double rate=uturn?18:14;
                lastSteer+=(steer-lastSteer)*(1-Math.Exp(-world.Dt*rate));
                return lastSteer;
            }
            lastSteer=steer;
            return steer;
        }
    }
}
