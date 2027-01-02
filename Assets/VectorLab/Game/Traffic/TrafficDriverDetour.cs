using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    // Something stands in the way that will not go away: round it, a little back first when there is no room to swing out, or
    // turn in the street and look for another way. Each is tried out in the mind before the wheel is touched: the driver follows
    // the outline of the car along the way they mean to go and drops the idea when it would touch anything.
    public sealed partial class TrafficDriver
    {
        // One piece of a turn in the street: wheel over, then forwards or backwards that far.
        private struct Leg{public bool Back;public double Steer,Length;}
        private readonly List<Leg> legs=new List<Leg>();
        private bool turning,passClaim,atRed,tight;
        private double legDone,legWait,wheelWait,jam,nextTurn,passBase,passStart;
        private double PassBack=>Car.Length>7?16:10;
        private const double Forwards=1.9,Backwards=1.25,LongestTurner=6.4;
        public bool TurnsRound=>turning;
        // For those who look into it.
        public string State=>FormattableString.Invariant($"blocked {blocked:F0} jam {jam:F0} tight {tight} legs {legs.Count} turning {turning} passing {Passing} changing {changing} turned {Turned} backed {BackedOff} errand {Errand?.Now} speed {Car.Speed:F1} next {Car.NextConnector} claim {Car.Claim}");
        public bool Backing=>legs.Count>0&&legs[0].Back;
        // How often they turned back because the way was shut, and how often they reversed to get room.
        public int Turned{get;private set;}
        public int BackedOff{get;private set;}

        // ---- lanes found shut ----

        private readonly List<int> shut=new List<int>();private double shutUntil=-1;
        private bool FindWay(bool mayChangeFirst)
        {
            if(shut.Count>0&&world.Time>shutUntil)shut.Clear();world.Router.Shut=shut.Count>0?shut:null;
            if(Early)world.Router.Ahead=Math.Max(0,Remaining);double cost=world.Router.Find(Car.Lane,Destination,route,mayChangeFirst,true,Rights,UTurns);world.Router.Ahead=-1;world.Router.Shut=null;return cost<double.PositiveInfinity;
        }

        // ---- who holds them up ----

        // Somebody on foot who has been standing in the street for a while and does not mean to go on.
        private static bool Rooted(TrafficVehicle o)=>o.Walker&&o.Speed<.2&&o.StoppedTime>6;
        // Right in front of them: the one ahead, or somebody who stands on the crossing or behind it.
        private TrafficVehicle Holder()
        {
            if(Car.WaitFor<0||Car.WaitFor>=world.Vehicles.Count)return null;var o=world.Vehicles[Car.WaitFor];
            return Car.Wait==WaitReason.Leader||(Car.Wait==WaitReason.Occupied||Car.Wait==WaitReason.ExitFull)&&o.External&&(!o.Walker||Rooted(o))&&o.Speed<.3?o:null;
        }
        // At the head of the queue: somebody who stands there for no reason, or null.
        private TrafficVehicle Cause(TrafficVehicle o)
        {
            for(int n=0;o!=null&&n<14;n++)
            {
                if(o.Walker&&!Rooted(o)||o.Speed>.3)return null;if(o.External||o.Works)return o.Towed?null:o;if(o.Driver.OffLane||o.Driver.turning||o.WaitFor<0||o.Wait==WaitReason.Signal||o.Wait==WaitReason.Priority||o.Wait==WaitReason.None)return null;o=world.Vehicles[o.WaitFor];
            }
            return null;
        }

        // ---- in the mind ----

        private readonly TrafficVehicle ghost=new TrafficVehicle{External=true};
        // Would the car touch anything, standing there like that? Those who move are taken where they will be then.
        private bool Touches(TrafficVector at,double heading,double margin,double soon,TrafficVehicle not=null)
        {
            ghost.Position=at;ghost.Heading=heading;ghost.Length=Car.Length+margin*2;ghost.Width=Car.Width+margin*2;double reach=Car.Length*.5+9;
            foreach(int id in near)
            {
                var o=world.Vehicles[id];if(o==Car||o==not||o.Waiting||(o.Position-at).SquareLength>reach*reach)continue;if(TrafficVehicle.Overlap(ghost,o))return true;
                if(o.Speed>.4&&soon>0){var was=o.Position;o.Position=TrafficWorld.Predict(o,soon);bool then=TrafficVehicle.Overlap(ghost,o);o.Position=was;if(then)return true;}
            }
            if(world.Edge!=null){var f=TrafficVector.FromAngle(heading)*(Car.Length*.5);var l=f.Normalized.Left*(Car.Width*.5);if(world.Edge(at+f+l)<.1||world.Edge(at+f-l)<.1||world.Edge(at-f+l)<.1||world.Edge(at-f-l)<.1)return true;}
            return world.Standing!=null&&world.Standing(ghost);
        }
        internal static void Moves(ref TrafficVector at,ref double heading,double angle,double wheelbase,double step)
        {
            double curvature=Math.Tan(angle)/wheelbase,slip=Math.Atan(.5*wheelbase*curvature);at+=TrafficVector.FromAngle(heading+curvature*step*.5+slip)*step;heading+=curvature*step;
        }
        // How far it gets like that, up to so many metres.
        private double Reach(ref TrafficVector at,ref double heading,double steer,bool back,double most,double margin,Func<double,bool> enough)
        {
            const double step=.2;double done=0;while(done<most-1e-6)
            {
                double d=Math.Min(step,most-done);var p=at;double h=heading;Moves(ref p,ref h,steer*Car.MaxSteer*.96,Car.Wheelbase,back?-d:d);if(Touches(p,h,margin,0))break;at=p;heading=h;done+=d;if(enough!=null&&enough(heading))break;
            }
            return done;
        }
        private static double Off(double a,double b)=>Math.Abs(Math.IEEERemainder(a-b,2*Math.PI));

        // ---- round it ----

        // Where the path lies, that far along, and which way it goes there.
        private TrafficVector OnPath(double s,out TrafficVector way)
        {
            for(int i=0;i<pieceCount;i++){ref var q=ref pieces[i];if(q.Length<1e-6)continue;if(s<=q.S+q.Length||i==pieceCount-1){way=q.Way;return q.From+q.Way*(s-q.S);}}way=Car.Forward;return Car.Position+way*s;
        }
        private double PassAt(double s,double offset,double ramp,double to)=>offset*Math.Min(Smooth(s/ramp),1-Smooth((s-to)/PassBack));
        private void TryPass(TrafficVehicle other)
        {
            tight=false;var lane=CurrentLane;if(changing||Passing||Errand!=null||turning||legs.Count>0||path.Count<2)return;
            // A lane beside this one is the better way.
            if(!lane.IsConnector)foreach(int side in new[]{1,-1})
            {
                int id=side>0?lane.Left:lane.Right;if(id<0||Remaining<12)continue;
                var target=world.Network.Lanes[id];
                if(!Room(target,Car.LaneDistance-2,Car.LaneDistance+16,0,true))continue;
                double len=Math.Min(ChangeDistance,Math.Min(9,Remaining-2));
                if(!FitsChange(target,len)){tight=true;continue;}
                BeginChange(target,side);changeLength=len;passChanging=true;blocked=0;tight=false;Passes++;return;
            }
            // Never swerve across the centerline into oncoming traffic inside or right beside an intersection.
            if(lane.IsConnector||Remaining<28||Car.LaneDistance<22)return;
            if(!measured)MeasurePath();double half=Car.Width*.5,to=0,left=double.NegativeInfinity,right=double.PositiveInfinity,rear=double.PositiveInfinity;
            // All that stand there one behind the other.
            for(double reach=14+Car.Length*.5+other.Room;;)
            {
                bool more=false;
                foreach(int id in near)
                {
                    var o=world.Vehicles[id];if(o==Car||o.Walker&&!Rooted(o)||o.Aside||o.Speed>.3||!ProjectOnPath(o.Position,out double s,out double lateral,out var way)||s<=0||s>reach)continue;
                    o.HalfExtents(way,out double along,out double across);if(o.Walker)across+=.1;if(Math.Abs(lateral)-across>half+.3||s+along<=to)continue;
                    to=s+along;reach=to+13;rear=Math.Min(rear,s-along);left=Math.Max(left,lateral+across+half+.7);right=Math.Min(right,lateral-across-half-.6);more=true;
                }
                if(!more)break;
            }
            if(to<=0||path[path.Count-1].S<to+PassBack*.8)return;to+=Car.Length*.5+.6;if(other.Works&&rear-Car.Length*.5<2.3){tight=true;return;}
            // Before a crossing they go round it only when they may cross it as well.
            bool crosses=!lane.IsConnector&&to+PassBack*.7>Remaining-3;int connector=Car.NextConnector;if(crosses&&connector<0)return;
            foreach(double offset in Math.Abs(right)+1.2<Math.Abs(left)?new[]{right,left}:new[]{left,right})
            {
                bool over=offset>0;if(over?offset<.8||offset>(world.Edge==null?4.4:7.9):world.Edge==null||offset>-.4||offset<-5.5)continue;
                double ramp=TrafficMath.Clamp(rear-.6,3.2,Math.Max(7,Math.Abs(offset)*1.7));if(!Way(other,offset,to,(to+PassBack)/3.6+2.5))continue;
                if(!Fits(offset,ramp,to)){tight=true;continue;}
                if(crosses&&world.Arbiter.NeedsClaim(connector))
                {
                    if(holdAtLine||world.Arbiter.Evaluate(Car,connector,.8,Personality.Acceleration*.7,3.6,out _,other)!=WaitReason.None)continue;Car.Claim=connector;passClaim=true;
                }
                Passing=true;passBase=-Car.LaneDistance;passTo=to;passOffset=offset;passRamp=ramp;Passes++;Car.Indicator=over?1:-1;blocked=0;tight=false;return;
            }
        }
        private void CancelStuckChange()
        {
            if(changeFromLane>=0&&Math.Abs(Car.LaneOffset)>1.5)
            {
                var back=world.Network.Lanes[changeFromLane];
                Car.Lane=back.Id;Car.LaneDistance=back.Project(Car.Position,out double lat);Car.LaneOffset=lat;
            }
            changing=passChanging=false;changeFromLane=-1;Car.Indicator=0;Plan(false);
        }
        // Drives a lane change into target in the mind, the way Steer does.
        private bool FitsChange(RoadLane target,double len)
        {
            double s0=target.Project(Car.Position,out double off0);
            bool gentle=Car.Length>8||Alert||target.Right<0||target.Left<0;
            var at=Car.Position;double heading=Car.Heading,angle=Car.SteerAngle,s=s0,v=.8;const double dt=.12;
            double end=Math.Min(target.Length-1,s0+len+2);
            for(int k=0;k<180&&s<end;k++)
            {
                v=Math.Min(3.6,v+.14);var rear=at-TrafficVector.FromAngle(heading)*(Car.Wheelbase*.5);double look=TrafficMath.Clamp(2.1+.35*v,2.9,9);TrafficVector aim=default;
                for(double u=s;u<s+16;u+=.5)
                {
                    double cl=Math.Min(target.Length,u),t=TrafficMath.Clamp((cl-s0)/Math.Max(1,len),0,1);
                    double blend=off0*(1-(gentle?t*t*(3-2*t):t*t*t*(10+t*(6*t-15))));
                    aim=target.PointAt(cl)+target.DirectionAt(cl).Left*blend;if((aim-rear).Length>=look)break;
                }
                var gap=aim-rear;double l=Math.Max(1,gap.Length),wanted=TrafficMath.Clamp(Math.Atan(2*Car.Wheelbase*TrafficVector.Cross(TrafficVector.FromAngle(heading),gap)/(l*l)),-Car.MaxSteer,Car.MaxSteer);
                angle+=TrafficMath.Clamp(wanted-angle,-BicycleModel.SteerRate*dt,BicycleModel.SteerRate*dt);Moves(ref at,ref heading,angle,Car.Wheelbase,v*dt);if(Touches(at,heading,.12,0))return false;
                s=Math.Max(s,target.Project(at,out _));
            }
            return true;
        }
        // Drives it in the mind, the way Steer does.
        private bool Fits(double offset,double ramp,double to)
        {
            var at=Car.Position;double heading=Car.Heading,angle=Car.SteerAngle,s=0,v=.8;const double dt=.12;
            for(int k=0;k<220&&s<to+PassBack*.5;k++)
            {
                v=Math.Min(3.6,v+.14);var rear=at-TrafficVector.FromAngle(heading)*(Car.Wheelbase*.5);double look=TrafficMath.Clamp(2.1+.35*v,2.9,9);TrafficVector aim=default;
                for(double u=s;u<s+16;u+=.5){aim=OnPath(u,out var way);aim+=way.Left*PassAt(u,offset,ramp,to);if((aim-rear).Length>=look)break;}
                var gap=aim-rear;double l=Math.Max(1,gap.Length),wanted=TrafficMath.Clamp(Math.Atan(2*Car.Wheelbase*TrafficVector.Cross(TrafficVector.FromAngle(heading),gap)/(l*l)),-Car.MaxSteer,Car.MaxSteer);
                angle+=TrafficMath.Clamp(wanted-angle,-BicycleModel.SteerRate*dt,BicycleModel.SteerRate*dt);Moves(ref at,ref heading,angle,Car.Wheelbase,v*dt);if(Touches(at,heading,.12,0))return false;
                if(ProjectOnPath(at,out double now,out _,out _))s=Math.Max(s,now);else s+=v*dt;
            }
            return true;
        }
        private readonly List<int> wide=new List<int>();
        // Nobody beside it, nobody who comes up from behind, and enough time before anybody comes the other way.
        private bool Way(TrafficVehicle around,double offset,double to,double seconds)
        {
            var end=OnPath(to+PassBack,out var way);world.Near(end,150,wide);var lane=CurrentLane;
            foreach(int id in wide)
            {
                var o=world.Vehicles[id];if(o==Car||o==around||o.Aside)continue;
                if(!ProjectOnPath(o.Position,out double s,out double lateral,out var here)){s=lane.Project(o.Position,out lateral)-Car.LaneDistance;here=lane.DirectionAt(s+Car.LaneDistance);if(s>0&&s<path[path.Count-1].S)continue;}
                o.HalfExtents(here,out double along,out double across);bool strip=Math.Abs(lateral-offset)-across<Car.Width*.5+.4;
                if(strip&&s+along>1&&s-along<to+4&&s>-1)return false;
                if(o.Walker||o.Speed<.5&&o.External)continue;
                double facing=TrafficVector.Dot(o.Forward,way),far=(o.Position-end).Length;
                if(facing>.5&&s<1){if(strip&&o.Speed>.5&&(-Car.Length*.5-s-along)/o.Speed<3.4)return false;continue;}
                // On the other side, or able to turn into it.
                if(facing<-.5&&(!strip||TrafficVector.Dot(o.Position-end,way)<0)&&TrafficVector.Dot(o.Position-end,way)<4)continue;
                // Over the lane to the right nobody comes the other way.
                if(offset<0&&facing<-.5)continue;
                // Behind something that will not go away nobody waits for ever: those who are still far off have to slow down for them.
                if(blocked>14&&far>(facing<-.5?14+o.Speed*3.2:24))continue;
                double speed=Math.Max(o.Speed,o.External?o.Speed:7);if(TrafficVector.Dot(end-o.Position,o.Forward)>-6&&far<speed*seconds+8)return false;
            }
            return true;
        }

        // ---- back, and round ----

        // A little back, to have room to swing out.
        private bool BacksOff()=>BacksOff(3.4,.35);
        // Somebody has to work there and asks for the place: back, and those behind first.
        public void MakesRoom(int more=6)
        {
            if(Car.External||Car.Speed>.2||legs.Count>0||OffLane&&Errand!=null)return;if(BacksOff(4.5,.05)||more<=0||Car.Lane<0)return;
            foreach(var o in world.Vehicles)if(o!=Car&&o.Driver!=null&&!o.External&&o.Lane==Car.Lane&&o.LaneDistance<Car.LaneDistance&&Car.LaneDistance-o.LaneDistance<Car.Length+9){o.Driver.MakesRoom(more-1);return;}
        }
        private bool BacksOff(double most,double margin)
        {
            if(Car.Length>LongestTurner||Car.Room>0||world.Edge==null)return false;var at=Car.Position;double heading=Car.Heading,far=Reach(ref at,ref heading,0,true,most,margin,null);if(far<1.2)return false;
            legs.Clear();legs.Add(new Leg{Back=true,Length=far});legDone=legWait=wheelWait=0;turning=false;BackedOff++;return true;
        }
        // Turns in the street, in as many moves as it takes, when nobody is near who would have to brake for it.
        // Turns back because the way they want to go lies behind them, over the middle line if need be. False when there is no room for it or somebody is near.
        private double wishRound=-1;public bool WishesRound=>wishRound>world.Time;private bool asked;
        public bool TurnsBack()
        {
            if(turning||WishesRound||!Free||CurrentLane.IsConnector||Remaining<14)return false;asked=true;double on=Car.Speed*Car.Speed/4;bool can=on<Remaining-10&&MayTurn(1.4)&&PlanTurn(CurrentLane.PointAt(Car.LaneDistance+on)+CurrentLane.DirectionAt(Car.LaneDistance+on).Left*Car.LaneOffset,CurrentLane.DirectionAt(Car.LaneDistance+on).Angle);legs.Clear();
            if(!can){asked=false;return false;}wishRound=world.Time+9;return true;
        }
        // Slower, and round as soon as the way is clear.
        private void MindWish()
        {
            if(wishRound<0)return;Car.Indicator=1;if(!WishesRound||!Free){wishRound=-1;asked=false;return;}if(Car.Speed<.25&&TryTurn())wishRound=-1;
        }
        // Nobody comes from either side who would have to brake for it.
        private bool MayTurn(double care)
        {
            world.Near(Car.Position,95,wide);foreach(int id in wide)
            {
                var o=world.Vehicles[id];if(o==Car)continue;var to=Car.Position-o.Position;double far=to.Length;
                // Nor beside a bus, which may pull out or swing round the corner, or anybody who is just turning in here.
                if(o.Length>8&&far<48&&(o.Speed>.3||far<16)&&!(o.Lane==Car.Lane&&o.LaneDistance>Car.LaneDistance+18))return false;if(!o.Walker&&!o.Aside&&o.Speed>.5&&far<30&&o.Lane>=0&&world.Network.Lanes[o.Lane].IsConnector&&TrafficVector.Dot(o.Forward,to)>-2)return false;if(o.Aside)continue;if(o.Walker){if(far<9&&!o.Waiting)return false;continue;}if(o.Speed<1||TrafficVector.Dot(o.Forward,to)<far*.6)continue;if(far<(o.Speed*4.5+9)*care&&(o.Lane!=Car.Lane||o.LaneDistance>Car.LaneDistance||far<o.Speed*2.4+6))return false;
            }
            return true;
        }
        private bool TryTurn()
        {
            if(Car.Length>LongestTurner||Car.Room>0||Onward>=0||Car.Bound&&!asked||world.Edge==null||CurrentLane.IsConnector||CurrentLane.Loops||changing||Passing||Errand!=null||Car.Claim>=0)return false;
            if(asked&&!MayTurn(1.1))return false;world.Near(Car.Position,75,wide);foreach(int id in wide)
            {
                var o=world.Vehicles[id];if(asked||o==Car||o.Walker||o.Speed<1||o.Aside)continue;var to=Car.Position-o.Position;double far=to.Length;if(TrafficVector.Dot(o.Forward,to)<far*.6)continue;
                if(far<(jam>30?o.Speed*2.5+7:o.Speed*4.5+9))return false;
            }
            if(!PlanTurn())return false;turning=true;legWait=0;Car.Claim=-1;Car.Indicator=1;return true;
        }
        private double goal;private static readonly double[] Starts={0,1.5,3,4.5,-1};
        private bool PlanTurn()=>PlanTurn(Car.Position,Car.Heading);
        private bool PlanTurn(TrafficVector start,double facing)
        {
            if(!turning)goal=(CurrentLane.DirectionAt(Car.LaneDistance)*-1).Angle;
            foreach(double first in Starts)
            {
                // Negative: with the wheel over to the right and backwards at once.

                legs.Clear();legDone=wheelWait=0;var at=start;double heading=facing;if(first>0){double d=Reach(ref at,ref heading,0,true,first,.3,null);if(d<first-.3)break;legs.Add(new Leg{Back=true,Length=d});}
                bool Round(double h)=>Off(h,goal)<.1;bool back=first<0;int idle=0;
                for(int k=0;k<9;k++)
                {
                    double was=heading,far=Reach(ref at,ref heading,back?-1:1,back,14,back?.3:.25,Round);if(far>.25)legs.Add(new Leg{Back=back,Steer=back?-1:1,Length=far});
                    if(Round(heading)){if(Opposite(at,heading,out _,out _))return true;break;}
                    idle=Off(was,heading)<.06?idle+1:0;if(idle>1)break;back=!back;
                }
            }
            legs.Clear();return false;
        }
        // The lane that leads back, and room to drive into it.
        private bool Opposite(TrafficVector at,double heading,out RoadLane found,out double s)
        {
            found=null;s=0;double best=2.6;var way=TrafficVector.FromAngle(heading);
            foreach(var l in world.Network.Lanes){if(l.IsConnector||!l.Near(at,3))continue;double t=l.Project(at,out double lateral);if(t<0||l.Length-t<Car.Length||Math.Abs(lateral)>=best||TrafficVector.Dot(l.DirectionAt(t),way)<.85)continue;best=Math.Abs(lateral);found=l;s=t;}
            if(found==null)return false;var ahead=at;double h=heading;return Reach(ref ahead,ref h,0,false,3,.1,null)>1.5;
        }
        private void Settles()
        {
            turning=false;legs.Clear();Car.Indicator=0;Car.Aside=false;if(!Opposite(Car.Position,Car.Heading,out var l,out double s))return;
            bool wished=asked;asked=false;shut.Clear();for(int id=Car.Lane;id>=0;id=world.Network.Lanes[id].Left)shut.Add(id);for(int id=world.Network.Lanes[Car.Lane].Right;id>=0;id=world.Network.Lanes[id].Right)shut.Add(id);shutUntil=world.Time+150;
            // It was no shut street that turned them round.
            if(wished)shut.Clear();if(shut.Contains(Destination)&&FixedDestination!=Destination)Destination=-1;Car.Claim=Car.NextConnector=-1;Car.Lane=l.Id;Car.LaneDistance=l.Project(Car.Position,s,8,out double lateral);Car.LaneOffset=lateral;
            changing=true;changeStart=Car.LaneDistance;changeLength=Math.Max(6,Math.Abs(lateral)*4);changeOffset=lateral;blocked=jam=0;blocker=null;Turned++;Plan(false);
        }
        // True while they reverse or turn; nothing else counts then.
        private bool LegStep()
        {
            if(legs.Count==0&&!turning)return false;double dt=world.Dt;Car.Indicator=turning?1:0;
            if(legs.Count==0)
            {
                if(Off(Car.Heading,goal)<.45&&Opposite(Car.Position,Car.Heading,out _,out _)){Settles();return false;}
                legWait+=dt;Car.Control=Pedals(-1);Car.Control.Back=Car.Backs;Car.Control.Steer=0;if(Car.Speed>.05)return true;if(((long)(world.Time/dt)+Car.Id)%12==0)PlanTurn();
                // No way round after all: back into the lane, and wait.
                if(legs.Count==0&&legWait>9){turning=asked=false;Car.Aside=false;nextTurn=world.Time+8;}return true;
            }
            var g=legs[0];double left=g.Length-legDone,angle=g.Steer*Car.MaxSteer*.96;bool wheel=legDone<.05&&Car.Speed<.1&&Math.Abs(Car.SteerAngle-angle)>.07&&wheelWait<.9;if(wheel)wheelWait+=dt;
            // Looks where it goes: whoever comes into the way is waited for, and what stands there ends the move.
            var at=Car.Position;double heading=Car.Heading,look=Math.Min(left,.5+Car.Speed*.9);bool free=true;for(double d=.25;d<look+.2&&free;d+=.25){Moves(ref at,ref heading,wheel?angle:Car.SteerAngle,Car.Wheelbase,g.Back?-.25:.25);free=!Touches(at,heading,.1,.7);}
            double want=wheel||!free?0:Math.Min(g.Back?Backwards:Forwards,Math.Sqrt(1.6*Math.Max(0,left)));bool other=Car.Backs!=g.Back;if(left<.08)want=0;
            Car.Control=Pedals(other&&Car.Speed>.05?-2:TrafficMath.Clamp((want-Car.Speed)*2.4,-3.5,1.3));Car.Control.Back=g.Back;Car.Control.Steer=TrafficMath.Clamp(angle/Car.MaxSteer,-1,1);if(!other)legDone+=Car.Speed*dt;
            if(!free&&Car.Speed<.1)legWait+=dt;else if(free)legWait=Math.Max(0,legWait-dt*.2);
            if(left<.1&&Car.Speed<.1||!free&&Car.Speed<.1&&legWait>.9){legs.RemoveAt(0);legDone=wheelWait=0;if(!free){legs.Clear();legWait=0;}if(!turning&&legs.Count==0){Car.Control=Pedals(-1);if(blocker!=null)again=true;}}
            return true;
        }
        private bool again;
    }
}
