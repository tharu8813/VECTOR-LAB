using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    // A short trip off the lane and back: into a space at the kerb or to a pump. The car leaves
    // its lane at LeaveAt, stands at the end of In and is back on the lane at BackAt.
    public sealed class TrafficErrand
    {
        // Whether the driver has thought about getting out.
        public bool Asked;
        // On the way in it still comes over from the lane beside: those behind treat it like one who changes lanes.
        internal bool Over;
        public int Lane;
        public double LeaveAt,BackAt,Stay,Limit=4;
        public TrafficVector[] In,Out;
        // What it is for, for whoever planned it.
        public object Purpose;
        public enum Phase { Ahead, In, Stay, Out }
        public Phase Now{get;internal set;}
        internal double At,Until;
    }

    // What makes drivers look like people: they start late when the light changes, sound the horn,
    // drive around whoever blocks the lane, keep their own line, and stop somewhere on their way.
    // All times are guesses.
    public sealed partial class TrafficDriver
    {
        // Choices that have nothing to do with the way they take have dice of their own.
        private readonly TrafficRandom mood;
        private double wakeAt=-1,blocked,nextHorn,sway,honkBoostUntil=-1,honkReactNext=-1;
        private int horns;
        private TrafficVehicle blocker;
        // Around something: how far it goes on and how far to the left, in metres from where they started.
        private double passTo,passOffset,nextPass,passOvertakeSpeed;
        private double passRamp,nextBack,yieldOffset;
        private TrafficVehicle passTarget;
        private const double PassSpeed=4.6;
        public bool Passing{get;private set;}
        public bool YieldingEmergency{get;private set;}
        public int Passes{get;private set;}
        public TrafficErrand Errand{get;private set;}
        private bool OffLane=>Errand!=null&&Errand.Now!=TrafficErrand.Phase.Ahead;

        // ---- at the light ----

        // Standing first at a light that has just changed: it takes a moment, now and then a long one.
        private bool Drowsy(int connector)
        {
            var color=world.Arbiter.Color(connector);if(world.Network.Intersections[world.Network.Lanes[connector].Intersection].Control!=IntersectionControl.Signal)return false;
            if(color!=SignalColor.Green||Car.StoppedTime<1){if(color==SignalColor.Red)wakeAt=-1;else if(Car.Speed>.5)wakeAt=0;return false;}
            if(wakeAt<0)wakeAt=world.Time+(mood.Next()<.07?mood.Range(3,6.5):mood.Range(.35,1.15)+Personality.Reaction*.8);
            return world.Time<wakeAt;
        }
        public bool Dreaming=>wakeAt>world.Time+.2&&Car.Speed<.1;
        // Somebody sounds the horn behind them: wake up at green lights, move right / speed up if holding traffic,
        // cut short kerb waits, or honk back if impatient/stopped at red.
        public void Hear()
        {
            if(wakeAt>world.Time+.35)wakeAt=world.Time+.35;
            if(world.Time<honkReactNext||Car.Hurries)return;
            honkReactNext=world.Time+2.5;
            // Stopped at a red light: nothing to do, grumpy drivers honk back.
            if(Car.Wait==WaitReason.Signal)
            {
                if(Personality.Politeness<.32)Horn(mood.Range(.22,.42));
                return;
            }
            // Idling on an errand: finish up sooner.
            if(Errand!=null&&Errand.Now==TrafficErrand.Phase.Stay)
            {
                Errand.Until=Math.Min(Errand.Until,world.Time+1.2);
                return;
            }
            // A released collision body can still be a blocker. LocateExternal
            // leaves Lane at -1 until it rejoins the road. Keep the wake-up and
            // stop reactions above, but never steer an off-road car into a lane.
            if((uint)Car.Lane>=(uint)world.Network.Lanes.Count)return;
            // Moving on a street: polite drivers move right to yield or speed up; grumpy drivers honk back and speed up.
            if(!CurrentLane.IsConnector&&!changing&&!Passing)
            {
                honkBoostUntil=world.Time+6.0;
                if(Personality.Politeness>=.22&&CurrentLane.Right>=0&&Remaining>24&&KeepsRoute(world.Network.Lanes[CurrentLane.Right]))
                {
                    ManualLaneChange=-1;
                }
                else if(Personality.Politeness<.22)
                {
                    Horn(mood.Range(.25,.5));
                }
            }
        }

        // ---- the horn ----

        internal void Horn(double seconds){if(world.Time<nextHorn)return;Car.HornUntil=world.Time+seconds;Car.Horns++;horns++;nextHorn=world.Time+mood.Range(4,10)+horns*3;}

        // Why does the one in front not move? True when there is no reason for it.
        private bool Idle(TrafficVehicle other)
        {
            if(other.Speed>.3)return false;
            // A bus at its stop has every reason.
            if(other.Driver!=null&&!other.External)return other.Driver.Dreaming||other.Driver.OffLane&&other.Driver.Onward<0;
            // It may wait at a red light, or somebody before it does.
            for(int i=routeIndex;i<route.Count&&i<routeIndex+3;i++)
            {
                var l=world.Network.Lanes[route[i]];if(!l.IsConnector)continue;
                if(world.Network.Intersections[l.Intersection].Control==IntersectionControl.Signal&&world.Arbiter.Color(l.Id)!=SignalColor.Green&&(other.Position-l.Start).Length<30+other.Length)return false;
                break;
            }
            foreach(int id in near)
            {
                // Another one right in front of it that has its reasons.
                var third=world.Vehicles[id];if(third==other||third==Car||third.External||third.Aside||third.Lane!=Car.Lane)continue;
                double gap=TrafficVector.Dot(third.Position-other.Position,other.Forward);if(gap>0&&gap<12&&Math.Abs(TrafficVector.Cross(other.Forward,third.Position-other.Position))<2)return false;
            }
            return true;
        }
        private void MindBlocker()
        {
            var other=Holder();if(Car.Speed>2)jam=0;
            // Stuck while lane-changing: finish if aligned, tighten into a passing merge if the target lane is clear,
            // or cancel back to the previous lane so backing off / turning around can run.
            if(changing&&Car.StoppedTime>2&&Cause(other)!=null)
            {
                if(Math.Abs(Car.LaneOffset)<=.65){changing=passChanging=false;changeFromLane=-1;}
                else if(!passChanging&&Remaining>=12&&Room(CurrentLane,Car.LaneDistance-2,Car.LaneDistance+16,0,true))
                {
                    double len=Math.Min(ChangeDistance,Math.Min(9,Remaining-2));
                    if(FitsChange(CurrentLane,len))
                    {
                        changeStart=Car.LaneDistance;changeOffset=Car.LaneOffset;changeLength=len;passChanging=true;blocked=0;tight=false;
                    }
                    else if(Car.StoppedTime>3.5)
                    {
                        CancelStuckChange();
                    }
                    else jam+=world.Dt;
                }
                else if(Car.StoppedTime>3.5)
                {
                    CancelStuckChange();
                }
                else jam+=world.Dt;
            }
            else if(Car.Speed<.6&&Cause(other)!=null)jam+=world.Dt;
            // A red light does not make them forget who stands there.
            if(other!=null&&other==blocker&&other.External&&Car.Speed<.6&&!Idle(other))return;
            // The way is shut and stays shut: those at the end of the queue have the room to turn.
            if(jam>9+Car.Id%7*.9&&world.Time>nextTurn){nextTurn=world.Time+1.3;if((jam>16||other==null||!other.External)&&TryTurn())return;if(jam>22&&world.Time>nextBack&&BackedOff<6&&!Passing&&!changing&&legs.Count==0){nextBack=world.Time+7;if(BacksOff())return;}}
            if(other==null||Car.Speed>.6||!Idle(other)){if(Car.Speed>2){horns=0;blocker=null;}if(Car.Wait!=WaitReason.Signal)blocked=Math.Max(0,blocked-world.Dt*2);return;}
            if(other!=blocker){blocker=other;blocked=0;horns=0;}
            blocked+=world.Dt;double patience=(other.Driver!=null&&!other.External?1.2:2.2)+4*Personality.Politeness+Car.Id%7*.25;
            if(other.Works||Car.Hurries)patience=Math.Min(patience,1);if(!other.Works&&blocked>patience&&horns<4&&world.Time>=nextHorn){Horn(mood.Range(.18,.35)+(horns>1?mood.Range(.3,.9):0));other.Driver?.Hear();}
            if(blocked>patience+1.5&&(other.External&&!other.Towed||other.Works)&&(!other.Walker||Rooted(other))&&world.Time>nextPass){nextPass=world.Time+.7;again=false;TryPass(other);if(tight&&!Passing&&!changing&&blocked>patience+4&&world.Time>nextBack){nextBack=world.Time+9;BacksOff();}}
            if(again){again=false;nextPass=world.Time+.7;TryPass(other);}
        }

        // ---- around it ----

        // Nobody on that stretch of a lane, nor about to be there.
        private bool Room(RoadLane lane,double from,double to,double lateralTo,bool behind)
        {
            foreach(int id in near)
            {
                var o=world.Vehicles[id];if(o==Car)continue;double s=lane.Project(o.Position,out double lateral);var way=lane.DirectionAt(s);
                o.HalfExtents(way,out double along,out double across);if(Math.Abs(lateral-lateralTo)-across>Car.Width*.5+.4)continue;
                if(s+along>from-Car.Length*.5-1&&s-along<to)return false;
                double speed=TrafficVector.Dot(o.Velocity,way);if(behind&&s<from&&speed>.5&&(from-Car.Length*.5-s-along)/speed<3.2)return false;
            }
            return true;
        }
        private static double Smooth(double t){t=TrafficMath.Clamp(t,0,1);return t*t*(3-2*t);}
        // Pull right and slow down when an emergency vehicle (siren/hurrying) approaches from behind.
        private double MindEmergency()
        {
            YieldingEmergency=false;
            if(Car.Hurries||CurrentLane.IsConnector||Passing||Errand!=null||Car.Length>8)
            {yieldOffset+=(0-yieldOffset)*(1-Math.Exp(-world.Dt*4));return double.PositiveInfinity;}
            bool threat=false;
            foreach(int id in near)
            {
                var o=world.Vehicles[id];if(o==Car||!o.Hurries||o.Aside||o.Speed<1.5)continue;
                if(TrafficVector.Dot(o.Forward,Car.Forward)<.55)continue;
                double along=TrafficVector.Dot(o.Position-Car.Position,Car.Forward);
                if(along>-58&&along<8&&(o.Position-Car.Position).SquareLength<58*58){threat=true;break;}
            }
            double targetOff=threat?-.75:0;
            yieldOffset+=(targetOff-yieldOffset)*(1-Math.Exp(-world.Dt*(threat?3.5:2.2)));
            if(!threat)return double.PositiveInfinity;
            YieldingEmergency=true;
            Car.Indicator=-1;
            if(!changing&&CurrentLane.Right>=0&&Remaining>20&&IsSafe(world.Network.Lanes[CurrentLane.Right],true))
                BeginChange(world.Network.Lanes[CurrentLane.Right],-1);
            return Car.Speed>3.5?-1.8:Car.Speed>1.0?-.6:0;
        }
        // How far from the middle of the lane they mean to drive.
        private double Aside(RoadLane l,double s)
        {
            double aside=0;
            if(Passing)aside=PassAt(passStart+s,passOffset,passRamp,passTo);
            if(!l.IsConnector&&Math.Abs(yieldOffset)>.01)aside+=yieldOffset;
            // Everybody has a line of their own, and nobody holds it exactly.
            if(!l.IsConnector&&l.Length>50&&world.Sight!=null)
            {
                double fade=Math.Min(1,Math.Min(s-8,l.Length-s-14)/14);if(fade>0&&!Alert)aside+=fade*(sway*.14+.07*Math.Sin(s*.045+Car.Id*1.7));
            }
            return aside;
        }
        private void EndPass()
        {
            if(!Passing)return;
            double at=passBase+Car.LaneDistance;
            if(passTarget!=null)
            {
                if(passTarget.Aside||passTarget.Lane<0)
                {
                    passTarget=null;
                }
                else
                {
                    var fwd=CurrentLane.DirectionAt(Car.LaneDistance);
                    double relAhead=TrafficVector.Dot(Car.Position-passTarget.Position,fwd);
                    double clearNeed=(Car.Length+passTarget.Length)*.5+4.5;
                    if(relAhead<clearNeed)
                    {
                        bool dangerAhead=Remaining<28;
                        if(!dangerAhead)foreach(int id in near)
                        {
                            var o=world.Vehicles[id];if(o==Car||o==passTarget||o.Aside||o.Walker)continue;
                            if(TrafficVector.Dot(o.Forward,fwd)>-.5)continue;
                            double ahead=TrafficVector.Dot(o.Position-Car.Position,fwd);
                            if(ahead>0&&ahead<55){dangerAhead=true;break;}
                        }
                        if(dangerAhead&&relAhead<-(Car.Length+passTarget.Length)*.35)
                        {
                            // Abort before pulling alongside: slow and tuck back behind the leader.
                            passTo=Math.Min(passTo,at);
                            passOvertakeSpeed=Math.Max(2,passTarget.Speed-2.0);
                            passTarget=null;
                        }
                        else if(!dangerAhead)
                        {
                            // Keep staying in the passing lane until cleanly ahead of the moving vehicle.
                            passTo=Math.Max(passTo,at+4.5);
                        }
                    }
                    else
                    {
                        // Cleanly ahead: start returning to the original lane now.
                        passTo=Math.Min(passTo,at+1.0);
                        passTarget=null;
                    }
                }
            }
            if(at>passTo+PassBack){Passing=passClaim=false;passTarget=null;passOvertakeSpeed=0;Car.Indicator=0;}
            else Car.Indicator=at>passTo-2==passOffset>0?-1:1;
        }

        // ---- a stop on the way ----

        public bool Free=>Errand==null&&legs.Count==0&&!turning&&!changing&&!Passing&&wantedSide==0&&(CurrentLane.Loops||(Car.Claim<0||Onward>=0&&CurrentLane.Predecessors.Contains(Car.Claim))&&(!NextIsNeighbour||Keeps)&&!CurrentLane.IsConnector);
        // On the lane they were told to go to they stay beside the kerb, for whoever waits there, as long as there is room to stop.
        private bool Keeps=>FixedDestination>=0&&FixedDestination==Car.Lane&&!CurrentLane.IsConnector&&Remaining>ChangeDistance+DecisionDistance+8;
        // From now on to that lane, whatever they had in mind; -1: wherever they like.
        public void Head(int lane)
        {
            FixedDestination=lane;anew=false;if(lane<0||lane==Car.Lane)return;Destination=lane;anew=true;Anew();
        }
        // Does the way to where they are expected lead over to another lane soon? Whoever is fast needs more road for that than a block is
        // long, and would drive straight on for ever along a wide street.
        public bool GetsOver(double within)
        {
            if(FixedDestination<0||Car.Lane<0||Car.Lane==FixedDestination)return false;if(Early)world.Router.Ahead=Math.Max(0,Remaining);double cost=world.Router.Find(Car.Lane,FixedDestination,other_,true);world.Router.Ahead=-1;if(double.IsInfinity(cost))return false;double far=-Car.LaneDistance;
            for(int i=1;i<other_.Count&&far<within;i++){var l=world.Network.Lanes[other_[i-1]];if(l.Left==other_[i]||l.Right==other_[i])return true;far+=l.Length;}return false;
        }
        // Too close to a crossing they first take it as they meant to, and look for the way after it.
        private bool anew;
        private void Anew()
        {
            if(!anew||Errand!=null||Passing||turning||OffLane||changing||CurrentLane.IsConnector||Car.Claim>=0)return;
            // A bus at least does not turn off by a way that was meant for something else.
            if(Remaining<ChangeDistance+DecisionDistance+8&&(!Car.Bound||Car.LaneDistance>24||CurrentLane.Length<30)){if(Onward>=0&&!NextIsNeighbour&&Remaining>DecisionDistance&&NextLane>=0&&(Car.Bound||world.Network.Lanes[NextLane].Turn==TurnKind.Right)){anew=false;Plan(false);}return;}anew=false;if(Car.Lane!=Destination)Plan(true);
        }
        // Has been standing at the end of that way for a while.
        public void Stands(TrafficErrand errand)
        {
            errand.Now=TrafficErrand.Phase.Stay;errand.Until=world.Time+errand.Stay;Errand=errand;var at=errand.In[errand.In.Length-1];Car.Position=at;Car.Heading=(at-errand.In[errand.In.Length-2]).Angle;Car.Speed=Car.Acceleration=Car.YawRate=Car.SteerAngle=0;
            Car.Lane=errand.Lane;Car.Claim=Car.NextConnector=-1;Car.LaneDistance=world.Network.Lanes[errand.Lane].Project(at,out double lateral);Car.LaneOffset=lateral;Car.Aside=true;route.Clear();route.Add(errand.Lane);routeIndex=0;
        }
        // Up to the next place in a row of those who wait.
        public void MovesUp(TrafficVector[] line){Errand.In=line;Errand.At=0;Errand.Now=TrafficErrand.Phase.In;}
        public bool Send(TrafficErrand errand)
        {
            if(!Free||errand.Lane!=Car.Lane||errand.LeaveAt<Car.LaneDistance+Car.Speed*Car.Speed/(errand.Asked?5:3.4)+(!errand.Asked?7:Car.Speed<3.2?.6:5))return false;
            errand.Now=TrafficErrand.Phase.Ahead;Errand=errand;return true;
        }
        // In the middle of the change to the lane at the kerb: on to the stop from where they are, without straightening up first.
        public bool Joins(TrafficErrand errand)
        {
            if(Errand!=null||!changing||turning||Passing||legs.Count>0||errand.Lane!=Car.Lane||CurrentLane.IsConnector)return false;
            // The tail comes over last: nobody may be beside it.
            foreach(int id in near){var o=world.Vehicles[id];if(o!=Car&&!o.Walker&&o.Lane==Car.Lane&&o.LaneDistance<Car.LaneDistance&&o.LaneDistance+o.Length*.5>Car.LaneDistance-Car.Length*.5-3-o.Speed)return false;}
            changing=passChanging=false;changeFromLane=-1;wantedSide=0;Car.Claim=-1;errand.Now=TrafficErrand.Phase.In;errand.At=0;errand.Over=true;Errand=errand;return true;
        }
        // From a stop in the lane itself they simply drive on, or round what stands before them. False when they have to pull out first.
        public bool SetsOff()
        {
            if(Errand==null||Errand.Now!=TrafficErrand.Phase.Stay||Math.Abs(Car.LaneOffset)>.7||TrafficVector.Dot(Car.Forward,CurrentLane.DirectionAt(Car.LaneDistance))<.97)return false;
            Errand=null;Car.Aside=false;Car.Claim=Car.NextConnector=-1;blocked=0;Plan(true);return true;
        }
        // Changes their mind while still on the lane.
        public void GiveUp(){if(Errand!=null&&!OffLane)Errand=null;}
        private static double Length(TrafficVector[] p){double l=0;for(int i=0;i+1<p.Length;i++)l+=(p[i+1]-p[i]).Length;return l;}
        private void Follow(TrafficVector[] line,double from,double limit,ref double offset)
        {
            double s=0;for(int i=0;i+1<line.Length;i++)
            {
                double l=(line[i+1]-line[i]).Length;if(s+l>from){double a=Math.Max(0,from-s);path.Add(new PathPoint{P=TrafficVector.Lerp(line[i],line[i+1],l>1e-6?a/l:0),S=offset,Cap=limit});offset+=l-a;}
                s+=l;
            }
        }
        // The way while there is an errand. Gives back how far the middle of the car is from where it has to stop.
        private double ErrandPath()
        {
            var e=Errand;path.Clear();measured=false;double offset=0;
            if(e.Now==TrafficErrand.Phase.Ahead||e.Now==TrafficErrand.Phase.In)
            {
                if(e.Now==TrafficErrand.Phase.Ahead)
                {
                    var l=CurrentLane;for(double s=Car.LaneDistance;s<e.LeaveAt;s+=4)
                    {path.Add(new PathPoint{P=l.PointAt(s),S=offset,Cap=Limit(l)*world.Caution});offset+=Math.Min(4,e.LeaveAt-s);}
                    offset=Math.Max(0,e.LeaveAt-Car.LaneDistance);
                }
                Follow(e.In,e.Now==TrafficErrand.Phase.In?e.At:0,e.Limit,ref offset);
                path.Add(new PathPoint{P=e.In[e.In.Length-1],S=offset,Cap=double.PositiveInfinity});return offset;
            }
            Follow(e.Out,e.Now==TrafficErrand.Phase.Out?e.At:0,e.Limit+1,ref offset);
            var lane=world.Network.Lanes[e.Lane];for(double s=e.BackAt;s<lane.Length&&offset<Horizon;s+=4){path.Add(new PathPoint{P=lane.PointAt(s),S=offset,Cap=Limit(lane)});offset+=4;}
            path.Add(new PathPoint{P=lane.End,S=offset,Cap=double.PositiveInfinity});return double.PositiveInfinity;
        }
        // Time to pull out into the traffic again?
        private bool Gap()
        {
            var e=Errand;var lane=world.Network.Lanes[e.Lane];
            foreach(int id in near)
            {
                var o=world.Vehicles[id];if(o==Car||o.Aside)continue;double s=lane.Project(o.Position,out double lateral);var way=lane.DirectionAt(s);o.HalfExtents(way,out double along,out double across);
                if(Math.Abs(lateral)-across>1.6||s<=0||s>=lane.Length)continue;double speed=TrafficVector.Dot(o.Velocity,way),start=e.BackAt-14;
                if(s+along>start&&s-along<e.BackAt+5)return false;
                if(s<start&&speed>.4&&(start-s-along)/speed<4.5||s<start&&speed<=.4&&start-s-along<2)return false;
            }
            return true;
        }
        private bool ErrandStep()
        {
            var e=Errand;if(e==null)return false;
            if(e.Now==TrafficErrand.Phase.Ahead)
            {
                if(Car.Lane!=e.Lane){Errand=null;return false;}
                if(Car.LaneDistance>e.LeaveAt){e.Now=TrafficErrand.Phase.In;e.At=0;}
                Car.Indicator=e.LeaveAt-Car.LaneDistance<34?-1:0;
            }
            if(e.Now==TrafficErrand.Phase.Stay)
            {
                Car.StoppedTime=0;Car.Indicator=e.Until-world.Time<2.5?1:0;Car.Control=new TrafficControl(0,0,.5);
                // Who stopped in the lane itself holds up those behind: they wait for it, not the other way round.
                if(world.Time<e.Until||Car.Stops||Car.Aside&&!Gap())return true;
                e.Now=TrafficErrand.Phase.Out;e.At=0;
            }
            double stop=ErrandPath();
            // From deep inside a yard: once more at the street, before the nose is in the way.
            if(e.Now==TrafficErrand.Phase.Out&&Length(e.Out)>20){double hold=Length(e.Out)-10-e.At;if(hold>-.4&&hold<9&&!Gap())stop=Math.Max(0,hold);}
            // Who stops in the lane itself heeds the queue in front of their nose as well, not only as far as their middle goes.
            double wish=FollowPath(stop),follow=FollowCars(stop-StopBeforeLine-Car.Length*(e.Now==TrafficErrand.Phase.In&&Equals(e.Purpose,"Stop")?0:.5),out double need);
            if(e.Now==TrafficErrand.Phase.In&&stop<.5&&Car.Speed<.25){e.Now=TrafficErrand.Phase.Stay;e.Until=world.Time+e.Stay;}
            // Whoever waits before the last metres stays there.
            if(e.Now==TrafficErrand.Phase.Out)Car.Indicator=1;
            if(Car.Wait==WaitReason.Leader&&OffLane&&Car.Aside)Car.StoppedTime=Math.Min(Car.StoppedTime,20);
            danger=need>EmergencyNeed;Car.Control=Pedals(danger?-20:Car.Stops?-6.5:Math.Min(wish,follow));Car.Control.Steer=Steer();if(!Car.Stops)MindBlocker();return true;
        }
        // Would somebody who goes on like that be touched by this car on its way, within so many seconds?
        internal bool Meets(TrafficVector at,TrafficVector velocity,double room,double seconds)
        {
            if(!measured)MeasurePath();double pace=Math.Max(Car.Speed,1.2);
            for(double t=0;t<=seconds;t+=.2)
            {
                double s=pace*t;var middle=Car.Position;var way=Car.Forward;
                for(int i=0;i<pieceCount;i++){ref var q=ref pieces[i];if(q.Length<1e-6||t<=0)continue;double along=TrafficMath.Clamp(s-q.S,0,q.Length);middle=q.From+q.Way*along;way=q.Way;if(s<=q.S+q.Length)break;}
                var r=at+velocity*t-middle;if(Math.Abs(TrafficVector.Dot(r,way))<Car.Length*.5+room&&Math.Abs(TrafficVector.Cross(way,r))<Car.Width*.5+room)return true;
            }
            return false;
        }
        // Do they stand where it is about to drive, and which way is out of there?
        internal bool InWay(TrafficVector at,double room,out TrafficVector away)
        {
            away=default;if(!ProjectOnPath(at,out double s,out double lateral,out var way)||s>Car.Length*.5+9||Math.Abs(lateral)>=Car.Width*.5+room)return false;
            away=way.Left*(lateral>=0?1:-1);return true;
        }
        // Called by the world after the car has moved; true while the lane does not count.
        internal bool TrackErrand()
        {
            if(turning||legs.Count>0){var l=CurrentLane;Car.LaneDistance=l.Project(Car.Position,out double off);Car.LaneOffset=off;Car.Aside=Math.Abs(off)>1.9||TrafficVector.Dot(l.DirectionAt(Car.LaneDistance),Car.Forward)<.75;return true;}
            var e=Errand;if(e==null||e.Now==TrafficErrand.Phase.Ahead){Car.Aside=false;return false;}
            var lane=world.Network.Lanes[e.Lane];Car.LaneDistance=lane.Project(Car.Position,out double lateral);Car.LaneOffset=lateral;Car.Aside=Math.Abs(lateral)>1.9;
            if(e.Now==TrafficErrand.Phase.Stay)return true;
            var line=e.Now==TrafficErrand.Phase.In?e.In:e.Out;double at=0,best=double.PositiveInfinity,where=e.At;
            for(int i=0;i+1<line.Length;i++)
            {
                var d=line[i+1]-line[i];double l=d.Length;if(l<1e-9)continue;double t=TrafficMath.Clamp(TrafficVector.Dot(Car.Position-line[i],d)/(l*l),0,1),s=at+t*l;at+=l;
                if(s<e.At-1||s>e.At+4)continue;double off=(Car.Position-line[i]-d*t).SquareLength;if(off<best){best=off;where=s;}
            }
            e.At=Math.Max(e.At,where);
            if(e.Now==TrafficErrand.Phase.Out&&(e.At>Length(e.Out)-.6||TrafficVector.Dot(Car.Position-lane.PointAt(e.BackAt),lane.DirectionAt(e.BackAt))>0&&Math.Abs(lateral)<.6))
            {
                Errand=null;Car.Aside=false;Car.Lane=e.Lane;Car.Indicator=0;Plan(true);return false;
            }
            return true;
        }
    }
}
