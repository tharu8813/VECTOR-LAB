using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The player's own car drives by itself. While it does, a driver of the traffic decides for it: the same who keep to lanes and lights,
    // wait for people and go round what stands in the way, only wide awake and without a mind of its own where to go. It says what the pedals and the wheel are to do;
    // the car itself moves as it always does. To a place that was chosen it finds the way and stops there beside the kerb; without one it follows the road.
    public sealed partial class CityLife
    {
        public enum PilotWord { None, Drives, Joins, There, NoRoad, NoRoom, Askew, Crossing, Fast, LostRoad, Struck }
        // Whether the car drives itself now, and why it does not any longer.
        public bool PilotOn{get;private set;}
        public PilotWord PilotSays{get;private set;}
        // Stands where it was sent to.
        public bool PilotThere{get;private set;}
        // Metres a second the player wants; 0 goes as fast as the road allows.
        private double pilotPace;
        public double PilotPace{get=>pilotPace;set{pilotPace=value<=0?0:TrafficMath.Clamp(value,PilotLeast,PilotMost);if(PilotOn)Player.Driver.Pace=pilotPace;}}
        public const double PilotLeast=10/3.6,PilotMost=130/3.6,PilotStep=10/3.6;
        // What is allowed on the road it is on, m/s.
        public double PilotLimit=>PilotOn&&Player.Lane>=0?World.Network.Lanes[Player.Lane].SpeedLimit:0;
        public TrafficVector? PilotGoal{get;private set;}
        public int PilotGoalLane=>pilotLane;
        public double PilotGoalAt=>pilotAt;
        private int pilotLane=-1;private double pilotAt,pilotRest,pilotBefore;private bool pilotNear;
        // Somebody who has to do with kerbs and bays the way the taxis have; it is none of the cars of the town.
        private readonly Car pilotCar=new Car{Kind=Kind.Saloon};
        private readonly List<int> pilotWay=new List<int>();

        // From where it stands or drives. Beside the lane, as at a kerb, it first waits for a gap and pulls out.
        public bool PilotStarts(VehicleLimits limits,int seed=1)
        {
            if(PilotOn)return true;PilotThere=false;RoadLane best=null;double least=1e9,at=0,off=0;var p=Player.Position;bool askew=false,crossing=false;
            foreach(var l in World.Network.Lanes)
            {
                if(!l.Near(p,8))continue;double s=l.Project(p,out double lateral);if(s<=0||s>=l.Length||Math.Abs(lateral)>7.5)continue;double way=TrafficVector.Dot(l.DirectionAt(s),Player.Forward);
                if(l.IsConnector){crossing|=Math.Abs(lateral)<2;continue;}if(way<.8){askew|=Math.Abs(lateral)<3;continue;}
                // Beside a lane only on its right, where the kerb is.
                if(Math.Abs(lateral)>2&&(lateral>0||l.Right>=0))continue;if(Math.Abs(lateral)<least){least=Math.Abs(lateral);best=l;at=s;off=lateral;}
            }
            if(best==null)return Refuses(crossing?PilotWord.Crossing:askew?PilotWord.Askew:PilotWord.NoRoad);bool beside=least>1.3;List<TrafficVector> away=null;double to=0;
            if(beside&&(Player.Speed>2||reverseSpeed>.5))return Refuses(PilotWord.Fast);if(reverseSpeed>.5)return Refuses(PilotWord.Fast);if(beside&&best.Length-at<18)return Refuses(PilotWord.NoRoad);
            if(beside&&(away=PullsOut(best,at,off,out to))==null)return Refuses(PilotWord.NoRoom);
            Player.Limits=limits??VehicleLimits.Plain;Player.External=false;Player.Bodied=true;Player.Bound=true;Player.Lane=best.Id;Player.LaneDistance=at;Player.LaneOffset=off;Player.Claim=Player.NextConnector=Player.WaitFor=-1;Player.StoppedTime=0;Player.GrantUntil=-1;Player.Indicator=0;Player.Aside=false;Player.Backs=false;
            Player.Driver=new TrafficDriver(World,Player,new DriverPersonality{SpeedFactor=1,TimeGap=1.5,StandstillGap=2.4,Acceleration=2.1,Braking=2.2,LateralAcceleration=2.1,Reaction=.2,Politeness=.35,CrossingMargin=2.4},seed){Drawn=false,Alert=true,Pace=pilotPace};
            pilotCar.Body=Player;pilotCar.Rank=-1;PilotGoal=null;pilotLane=-1;pilotNear=false;pilotRest=0;pilotBefore=Player.Speed;pilotFeet.Begin(Player.Speed);PilotOn=true;PilotSays=beside?PilotWord.Joins:PilotWord.Drives;Ahead();Player.Driver.Plan(true);
            if(beside)
            {
                var here=Player.Position;double heading=Player.Heading;Player.Driver.Stands(new TrafficErrand{Lane=best.Id,LeaveAt=at-1,BackAt=to,Stay=1,Limit=3.2,In=new[]{here-Player.Forward*.5,here},Out=away.ToArray(),Purpose="Kerb",Asked=true});Player.Heading=heading;
            }
            return true;
        }
        // A way out past whatever is parked ahead: a gentle one, else a sharper one.
        private List<TrafficVector> PullsOut(RoadLane lane,double at,double off,out double to)
        {
            foreach(double length in new[]{12.0,14,10,8.5,7})
            {
                to=at+length;if(to>lane.Length-4)continue;var way=new List<TrafficVector>{Player.Position};way.AddRange(Over(lane,at+.8,to,off,0));bool free=true;
                for(int i=1;i+1<way.Count&&free;i++)
                {
                    var f=(way[i+1]-way[i-1]).Normalized;pilotPrint.Length=Player.Length+.1;pilotPrint.Width=Player.Width+.3;pilotPrint.Position=way[i];pilotPrint.Heading=f.Angle;
                    foreach(var o in Cars)if(!o.Hidden&&(o.Parked||o.Loose||o.Body.Aside)&&(o.Body.Position-way[i]).SquareLength<90&&TrafficVehicle.Overlap(pilotPrint,o.Body)){free=false;break;}
                }
                if(free)return way;
            }
            to=0;return null;
        }
        private readonly TrafficVehicle pilotPrint=new TrafficVehicle{External=true};
        public string PilotState=>FormattableString.Invariant($"to {pilotLane} at {pilotAt:F0} near {pilotNear}");
        private bool Refuses(PilotWord why){PilotSays=why;return false;}
        // The player drives again.
        public void PilotStops(PilotWord why=PilotWord.None)
        {
            if(!PilotOn)return;PilotOn=false;PilotSays=why;PilotGoal=null;pilotLane=-1;foreach(var s in spots)if(s.By==pilotCar)s.By=null;
            World.Release(Player);Player.Bodied=false;Player.Bound=false;Player.Halts=false;Player.Wait=WaitReason.None;Player.WaitFor=-1;Player.Control=default;Player.Driver=null;
        }
        // Where to; null: along the road. False when no road leads there.
        public bool PilotTo(TrafficVector? goal)
        {
            if(!PilotOn)return false;PilotGoal=null;pilotLane=-1;pilotNear=false;PilotThere=false;foreach(var s in spots)if(s.By==pilotCar)s.By=null;
            var d=Player.Driver;d.Ease=double.PositiveInfinity;d.GiveUp();if(d.Errand!=null&&d.Errand.Now!=TrafficErrand.Phase.Out&&PilotSays!=PilotWord.Joins)d.Errand.Until=World.Time+.5;if(!goal.HasValue){Ahead();return true;}
            // The outer lane of the road nearest to it, on the side where it is, as long as that is not much farther.
            double best=1e9;for(double reach=20;reach<420&&pilotLane<0;reach*=1.8)foreach(var l in World.Network.Lanes)
            {
                if(l.IsConnector||l.Right>=0||l.Length<40||!l.Near(goal.Value,reach))continue;double s=l.Project(goal.Value,out _),off=(l.PointAt(s)-goal.Value).Length;if(off>reach)continue;
                double drive=Player.Lane==l.Id&&s>Player.LaneDistance+15?0:Player.Lane<0?0:World.Router.Find(Player.Lane,l.Id,pilotWay,true);if(double.IsInfinity(drive))continue;double cost=off+drive*.25;if(cost<best){best=cost;pilotLane=l.Id;pilotAt=TrafficMath.Clamp(s,20,l.Length-30);}
            }
            if(pilotLane<0){Ahead();return false;}PilotGoal=goal;d.Head(pilotLane);return true;
        }
        // Without a place to go to: on along the road as straight as it leads.
        private void Ahead()=>AheadFrom(Player.Lane);
        private void AheadFrom(int startLane)
        {
            var d=Player.Driver;if(d==null||startLane<0)return;var lanes=World.Network.Lanes;int lane=startLane;double far=0;pilotNear=false;
            for(int i=0;i<60&&(far<900||lanes[lane].IsConnector||lane==startLane);i++)
            {
                var l=lanes[lane];int next=-1;double least=9;
                // Of this lane and those beside it, what leads on with the least turning.
                foreach(int from in new[]{lane,l.Left,l.Right})if(from>=0)foreach(int to in lanes[from].Successors)
                {if(lanes[to].Turn==TurnKind.UTurn)continue;double bend=l.IsConnector?0:Math.Abs(Math.IEEERemainder(lanes[to].EndDirection.Angle-l.EndDirection.Angle,2*Math.PI))+(from==lane?0:.2);if(bend<least){least=bend;next=to;}}
                if(next<0)break;far+=l.Length;lane=next;
            }
            if(lane!=Player.Lane&&!lanes[lane].IsConnector)d.Head(lane);
        }
        // Player toggled a turn signal while autopilot is active (+1 left, -1 right, 0 off).
        // Without a destination: steers the next intersection turn/U-turn or changes lane.
        // With a destination: performs an automatic lane change if the adjacent lane still keeps the route.
        public bool PilotIndicate(int side)
        {
            if(!PilotOn||Player.Driver==null||Player.Lane<0)return false;
            var d=Player.Driver;
            if(side==0){d.ManualLaneChange=0;return false;}
            var lanes=World.Network.Lanes;var cur=lanes[Player.Lane];
            if(cur.IsConnector)return false;
            int adj=side>0?cur.Left:cur.Right;
            if(PilotGoal.HasValue&&pilotLane>=0)
            {
                if(adj<0)return false;
                double now=World.Router.Find(Player.Lane,pilotLane,pilotWay,true);
                double then=World.Router.Find(adj,pilotLane,pilotWay,true);
                if(double.IsInfinity(then)||then>now+18)return false;
                d.ManualLaneChange=side;Player.Indicator=side;return true;
            }
            // No destination: check for a matching turn (Left/UTurn for +1, Right for -1) across this road's lanes.
            int chosenExit=-1;
            int scan=Player.Lane;
            for(int step=0;step<6&&scan>=0;step++)
            {
                var sl=lanes[scan];
                foreach(int c in sl.Successors)
                {
                    var t=lanes[c].Turn;
                    if((side>0&&t==TurnKind.Left||side<0&&t==TurnKind.Right)&&lanes[c].Successors.Count>0){chosenExit=lanes[c].Successors[0];break;}
                }
                if(chosenExit>=0)break;
                scan=side>0?sl.Left:sl.Right;
            }
            // If left blinker was used and no left turn exists, allow U-turn when permitted.
            if(chosenExit<0&&side>0)
            {
                scan=Player.Lane;
                for(int step=0;step<6&&scan>=0;step++)
                {
                    var sl=lanes[scan];
                    foreach(int c in sl.Successors)if(lanes[c].Turn==TurnKind.UTurn&&lanes[c].Successors.Count>0){chosenExit=lanes[c].Successors[0];break;}
                    if(chosenExit>=0)break;
                    scan=sl.Left;
                }
            }
            if(chosenExit>=0)
            {
                AheadFrom(chosenExit);
                if(adj>=0&&cur.Length-Player.LaneDistance>35)d.ManualLaneChange=side;
                Player.Indicator=side;return true;
            }
            if(adj>=0){d.ManualLaneChange=side;Player.Indicator=side;return true;}
            return false;
        }
        // After every step of the traffic.
        private void StepPilot()
        {
            if(!PilotOn)return;var d=Player.Driver;var e=d.Errand;if(PilotSays==PilotWord.Joins&&e==null)PilotSays=PilotWord.Drives;
            // Struck, or somewhere no lane is: the player has to see to it.
            double lost=pilotBefore-Player.Speed;pilotBefore=Player.Speed;if(lost>1.6){PilotStops(PilotWord.Struck);return;}
            if(!d.OffRoad&&Math.Abs(Player.LaneOffset)>4.5){PilotStops(PilotWord.LostRoad);return;}
            if(!PilotGoal.HasValue)
            {
                if(Now(20)&&d.Free&&(d.FixedDestination<0||d.FixedDestination==Player.Lane||World.Network.Lanes[Player.Lane].Successors.Exists(c=>World.Network.Lanes[c].Successors.Contains(d.FixedDestination))))Ahead();return;
            }
            if(pilotNear&&e!=null&&e.Now==TrafficErrand.Phase.Stay){pilotRest+=Dt;if(pilotRest>.4){PilotStops(PilotWord.There);PilotThere=true;}return;}pilotRest=0;
            // Slower as it comes near, and once more round when it could not stop there.
            double far=Player.Lane==pilotLane?pilotAt-Player.LaneDistance:d.Far(pilotLane,pilotAt);d.Ease=far>-40&&far<400?Math.Max(5.5,Math.Sqrt(5.5*5.5+2*1.5*Math.Max(0,far-24))):double.PositiveInfinity;
            if(Now(20)&&Player.Lane!=pilotLane&&d.Destination!=pilotLane&&d.Free)d.Head(pilotLane);
            if(pilotNear&&e==null)pilotNear=false;if(pilotNear||!Now(5)||Player.Lane!=pilotLane||!d.Free||e!=null)return;
            var lane=World.Network.Lanes[pilotLane];double v=Player.Speed,soonest=Player.LaneDistance+v*v/3+18;if(pilotAt<Player.LaneDistance-40)return;if(pilotAt-Player.LaneDistance>v*v/2+70)return;
            // A free place at the kerb near it, else in the lane itself.
            Halt pick=default;double near=38;foreach(var h in Halts(pilotCar,lane)){double s=lane.Project(h.Stop,out _),off=Math.Abs(s-pilotAt);if(off<near){near=off;pick=h;}}
            if(pick.Lane!=null&&Goes(pilotCar,pick)){pilotNear=true;return;}
            double at=Math.Max(soonest,pilotAt);if(at<lane.Length-14&&d.Send(InLane(lane,at)))pilotNear=true;
        }
        // Somebody else to another place, for checks.
        public void ClearsAway(Car car)=>FarPlace(car.Body,60);
        // The pedals and the wheel of the player's car, once a tick before it moves.
        private readonly DriverFeet pilotFeet=new DriverFeet();
        public (float Gas,float Reverse,float Brake,float Steer) PilotPedals(RefinedSpatialDrivingSession session)
        {
            double v=session.ForwardSpeed;pilotFeet.Feel(v,RefinedSpatialDrivingSession.Dt);var u=Player.Control;if(!PilotOn)return default;
            if(u.Back){float wheel=DriverFeet.WheelFor(u.Steer,session.Car);pilotFeet.Rest();return u.Throttle<=0||v>.4?(0,0,.5f,wheel):(0,(float)TrafficMath.Clamp(.12+u.Throttle*.6,.15,.4),0,wheel);}
            if(v<-.4){pilotFeet.Rest();return (0,0,.5f,0);}var f=pilotFeet.Press(u,v,Player.Limits,session.Car,RefinedSpatialDrivingSession.Dt);return (f.Gas,0,f.Brake,f.Steer);
        }
    }
}
