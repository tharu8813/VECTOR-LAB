using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Cars of the traffic near the player are real: the same soft body with the same tyres,
    // engine and brakes, driven by pedals and wheel. Further away nobody can tell, and they
    // go back to the plain motion until the player comes near again.
    public sealed partial class CityLife
    {
        // How far away a car gets its body, and where it gives it up; parked ones only when the player is about to touch them.
        public const double BodyFrom=34,BodyUntil=58,BodyParked=9;
        // Ns that a driver takes for a knock and not for a touch.
        public const double Knock=380;
        private readonly List<TownRig> rigs=new List<TownRig>(),active=new List<TownRig>();
        private readonly TownRig.Crew crew=new TownRig.Crew();
        private int bodies,building;
        private readonly int[,] rigSlots=new int[16,8];
        // Off for checks that want the same result with one thread.
        public bool Threads=true;
        public int BodiesReady{get{int n=0;foreach(var r in rigs)if(r.Ready)n++;return n;}}
        public IReadOnlyList<TownRig> Bodies=>active;
        public string BodyTrouble{get;private set;}
        // How long the ticks so far waited for the bodies, ms.
        public double BodiesWaitedMs{get;private set;}
        // Builds that many bodies in the background; they turn up as they get ready.
        public void GiveBodies(RefinedSpatialRoad road,SpatialObstacleField field,int count,bool wait=false)
        {
            count=Math.Min(count,16);bodies=count;met=field;
            void Make(){var rig=new TownRig(road,field);lock(made)made.Add(rig);Interlocked.Decrement(ref building);}
            for(int i=0;i<count;i++){Interlocked.Increment(ref building);if(wait&&!Threads)Make();else ThreadPool.QueueUserWorkItem(_=>{try{Make();}catch(Exception e){BodyTrouble=e.ToString();Interlocked.Decrement(ref building);}});}
            while(wait&&Volatile.Read(ref building)>0)Thread.Sleep(5);TakeMade();
        }
        private readonly List<TownRig> made=new List<TownRig>();
        private void TakeMade(){lock(made){rigs.AddRange(made);made.Clear();}}
        // What a driver does after an accident.
        public enum Trouble { None, Stopping, Standing, Backing, Waiting }

        private bool Promote(Car car)
        {
            if(car.Rig!=null||car.Crumpled||car.Bus!=null||car.Unit!=null||car.On!=null)return car.Rig!=null;
            foreach(var rig in rigs)
            {
                if(!rig.Ready)continue;
                Pose(car,Alpha,out var p,out double heading,out var v);double speed=TrafficVector.Dot(v,TrafficVector.FromAngle(heading));
                rig.Put(car,p.X,SpatialCity.TrafficHeight(p.X,car.Ground,p.Z,out _,out _),p.Z,heading,car.Parked?0:speed);car.Rig=rig;car.Body.Bodied=true;active.Add(rig);if(car.Parked)rig.Off();return true;
            }
            return false;
        }
        // Gives its body back. What was bent stays bent.
        private void Retire(Car car)
        {
            var rig=car.Rig;if(rig==null)return;Sync(car);
            car.Crumpled|=rig.Bent||rig.Session.Rig.DetachedWheelCount>0;car.Body.SteerAngle=rig.Session.Steering*-Math.PI/180;car.Before=car.Body.Position;car.HeadingBefore=car.Body.Heading;
            if(car.Parked&&!car.Crumpled&&(car.Body.Position-car.Home).Length<.3){car.Body.Position=car.Before=car.Home;car.Body.Heading=car.HeadingBefore=car.HomeHeading;car.Velocity=default;car.Spin=0;}
            car.Nose=rig.Pushed[0];car.Tail=rig.Pushed[1];car.LastRig=rig.Now;car.Rig=null;car.Body.Bodied=false;active.Remove(rig);rig.Car=null;
            if(rig.Failure!=null){BodyTrouble=rig.Failure.ToString();if(!car.Loose&&car.Body.Driver!=null)LetGo(car);}
            if(Threads)ThreadPool.QueueUserWorkItem(_=>rig.Settle());else rig.Settle();
        }
        // The traffic reads where its car really is.
        private static void Sync(Car car)
        {
            var rig=car.Rig;var b=car.Body;b.Position=new TrafficVector(rig.Center.x,rig.Center.z);b.Heading=rig.Heading;b.YawRate=rig.YawRate;b.Acceleration=TrafficMath.Clamp(rig.Acceleration,-12,12);
            b.Backs=!car.Loose&&b.Control.Back&&rig.Speed<.05;b.Speed=car.Loose?new TrafficVector(rig.Velocity.x,rig.Velocity.z).Length:b.Backs?Math.Max(0,-rig.Speed):Math.Max(0,rig.Speed);b.SteerAngle=rig.Session.Steering*-Math.PI/180;
            car.Velocity=new TrafficVector(rig.Velocity.x,rig.Velocity.z);car.Spin=rig.YawRate;car.Ground=(SpatialCityParking.Inside(b.Position.X,b.Position.Z)||SpatialCityScenery.InUnderpass(b.Position.X,b.Position.Z))?SpatialCity.TrafficHeight(b.Position.X,rig.Center.y-.5,b.Position.Z,out _,out _):SpatialCityHill.Rise(b.Position.X,b.Position.Z);
        }
        private readonly List<(double Score,Car Car)> wish=new List<(double,Car)>();
        private double playerY;
        private void ChooseBodies()
        {
            TakeMade();if(bodies==0||!Now(6))return;wish.Clear();
            foreach(var car in Cars)
            {
                var to=car.Body.Position-Player.Position;double d=to.Length;bool has=car.Rig!=null;if(car.Bus!=null||car.Unit!=null||car.On!=null||car.Hidden)continue;
                if(has&&car.Rig.Failure!=null||car.Parked&&!has&&Math.Abs(car.Ground-(playerY>1.7?playerY:0))>1.7)continue;if(!has&&car.Crumpled)continue;
                double most=car.Parked?has?BodyParked+4:BodyParked:has?BodyUntil:BodyFrom;if(d>most)continue;
                double closing=d>.1?TrafficVector.Dot(Player.Velocity-(car.Loose?car.Velocity:car.Body.Velocity),to*(1/d)):0;
                wish.Add((d-closing*.9-(has?6:0)-(has&&car.Rig.Bent?14:0)-(has&&car.Trouble!=Trouble.None?8:0)+(car.Parked?2:0),car));
            }
            wish.Sort((a,b)=>a.Score.CompareTo(b.Score));
            for(int i=active.Count-1;i>=0;i--)
            {
                var car=active[i].Car;int at=wish.FindIndex(w=>w.Car==car);if(at<0||at>=bodies)Retire(car);
            }
            for(int i=0;i<wish.Count&&i<bodies;i++)if(wish[i].Car.Rig==null&&!Promote(wish[i].Car))break;
        }
        // Half length ahead and behind and half width to the left and right, as far as it is still there.
        private static void Outline(Car car,out double front,out double rear,out double left,out double right)
        {
            front=rear=car.Body.Length*.5;left=right=car.Body.Width*.5;var rig=car.Rig;if(rig==null)return;
            front=Math.Max(.7,front-rig.Pushed[0]);rear=Math.Max(.7,rear-rig.Pushed[1]);left=Math.Max(.3,left-rig.Pushed[2]);right=Math.Max(.3,right-rig.Pushed[3]);
        }
        // The nearest cars as moving boxes round that body.
        private void Surround(RefinedSpatialDrivingSession session,Func<Car,bool> takes,Action<int,int> put)
        {
            int slots=session.MovingSlots,used=0;var c=session.Center;if(takes==besidePlayer)playerY=c.y-.5;
            for(int pass=0;pass<2&&used<slots;pass++)
            {
                // Loose cars first: they are the ones being pushed.
                for(int k=0;k<Cars.Count&&used<slots;k++)
                {
                    var car=Cars[k];if(car.Loose!=(pass==0))continue;
                    double rx=car.Body.Position.X-c.x,rz=car.Body.Position.Z-c.z;if(rx*rx+rz*rz>90+car.Body.Length*2||!takes(car))continue;
                    double ground=SpatialCity.TrafficHeight(car.Body.Position.X,car.Ground,car.Body.Position.Z,out _,out _);if(ground>1&&Math.Abs(c.y-.5-ground)>1.7||c.y>2.5&&ground<1)continue;float up=(float)ground;
                    Pose(car,Alpha,out var p,out double heading,out var v);double dx=p.X-c.x,dz=p.Z-c.z;if(dx*dx+dz*dz>(car.Bus!=null?90:49))continue;
                    Outline(car,out double front,out double rear,out double left,out double right);double cosine=Math.Cos(heading),sine=Math.Sin(heading);
                    // The middle of what is left of it.
                    double ahead=(front-rear)*.5,over=(left-right)*.5;p=new TrafficVector(p.X+cosine*ahead-sine*over,p.Z+sine*ahead+cosine*over);
                    double l=(front+rear)*.5,w=(left+right)*.5,cos=Math.Abs(cosine),sin=Math.Abs(sine);
                    // One box while it stands square to the streets, else three short ones along its body.
                    bool square=Math.Min(cos,sin)<.12;int parts=square?1:3;if(used+parts>slots)continue;
                    for(int q=0;q<parts;q++)
                    {
                        double half=square?0:w*(cos+sin)*.86,at=parts==1?0:(q-1)*(l-w*.9),x=p.X+cosine*at,z=p.Z+sine*at;
                        double ex=square?(cos>sin?l:w):half,ez=square?(cos>sin?w:l):half;
                        var speed=new Vector3((float)(v.X-car.Spin*sine*at),0,(float)(v.Z+car.Spin*cosine*at));
                        if(speed.sqrMagnitude<1e-8f)speed=new Vector3(0,0,1e-4f);
                        put(used,k);session.PlaceMoving(used++,new StaticBoxContact(new Vector3((float)(x-ex),up+.18f,(float)(z-ez)),new Vector3((float)(x+ex),up+1.25f,(float)(z+ez))).Moving(speed));
                    }
                }
            }
            for(int s=used;s<slots;s++)session.PlaceMoving(s,null);
        }
        private TownRig around;private int aroundIndex;private Func<Car,bool> besideRig,besidePlayer;private Action<int,int> keepRig,keepPlayer;
        private void BeginBodies()
        {
            if(active.Count==0)return;
            besideRig??=car=>car!=around.Car&&(car.Rig==null||active.IndexOf(car.Rig)>aroundIndex);keepRig??=(slot,k)=>rigSlots[aroundIndex,slot]=k;
            for(int i=0;i<active.Count;i++)
            {
                around=active[i];aroundIndex=i;for(int s=0;s<8;s++)rigSlots[i,s]=-1;
                if(around.Failure!=null)continue;Surround(around.Session,besideRig,keepRig);Feet(around);
                // Somebody who moves is about to touch it.
                if(around.Asleep)for(int s=0;s<around.Session.MovingSlots;s++){int k=rigSlots[i,s];if(k>=0&&(Cars[k].Loose?Cars[k].Velocity.Length:Cars[k].Body.Speed)>.3){around.Wake();break;}}
            }
            if(Threads)crew.Begin(active);else foreach(var rig in active)rig.Step();
        }
        private bool Beside_(TrafficVehicle ghost)
        {
            foreach(var c in Cars){if(!c.Parked||c.Hidden)continue;var d=c.Body.Position-ghost.Position;if(d.SquareLength<64&&TrafficVehicle.Overlap(ghost,c.Body))return true;}return false;
        }
        // What the driver of that car does with pedals and wheel now.
        private void Feet(TownRig rig)
        {
            var car=rig.Car;
            if(car.Parked){rig.Drive(default,true);return;}
            if(!car.Loose){var u=car.Body.Control;if(!u.Back){if(rig.Speed<-.4)rig.Brake(.5f);else rig.Drive(u);return;}if(u.Throttle<=0||rig.Speed>.4)rig.Brake(.5f);else rig.Back((float)TrafficMath.Clamp(.12+u.Throttle*.6,.15,.4),rig.WheelFor(u.Steer));return;}
            switch(car.Trouble)
            {
                case Trouble.Backing:rig.Back(.35f,car.Away);return;
                case Trouble.Stopping:rig.Brake(car.Since<.35?.2f:.85f);return;
            }
            rig.Drive(default,true);
        }
        private void EndBodies(RefinedSpatialDrivingSession player)
        {
            if(active.Count==0)return;long from=System.Diagnostics.Stopwatch.GetTimestamp();if(Threads)crew.Finish();BodiesWaitedMs+=(System.Diagnostics.Stopwatch.GetTimestamp()-from)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            for(int i=active.Count-1;i>=0;i--)
            {
                var rig=active[i];if(rig.Failure!=null){Retire(rig.Car);continue;}
            }
            for(int i=0;i<active.Count;i++)
            {
                var rig=active[i];if(rig.Asleep)continue;
                for(int s=0;s<rig.Session.MovingSlots;s++)
                {
                    int k=rigSlots[i,s];if(k<0)continue;var push=rig.Session.MovingReceived(s);push.y=0;if(push.sqrMagnitude<.25f)continue;
                    push=Meet(rig.Session,Cars[k],push);rig.Follow();Shock(rig.Car,push.magnitude);
                }
                if(met!=null)for(int s=0;s<SpatialObstacleField.Slots;s++)
                {
                    int solid=rig.Session.SolidIn(s);if(solid<0||met.Removed(solid))continue;var push=rig.Session.SolidReceived(s);if(push.sqrMagnitude<1)continue;
                    Poles.Push(solid,push,1/120.0,met);push.y=0;Shock(rig.Car,push.magnitude);
                }
            }
        }
        // Steel gives way: whoever is struck leaves the other by no more than this, m/s.
        private const double Rebound=1;
        // What the body of one car gave to another in a tick, Ns for its frame. A light car is quicker than the heavy one that
        // pushes it before that one can feel it; what would throw it off too fast goes back to where it came from. Gives back what was passed on.
        private Vector3 Meet(RefinedSpatialDrivingSession by,Car car,Vector3 push)
        {
            double size=push.magnitude,mine=by.Car.MassRatio,theirs=Weight(car),gain=mine/(theirs*CarMass);var n=push/(float)size;Pose(car,Alpha,out _,out _,out var v);
            var solver=by.Rig.Solver;var pace=solver.Momentum()/by.Rig.SprungMass;double apart=v.X*n.x+v.Z*n.z-pace.x*n.x-pace.z*n.z,over=apart+size*gain-Math.Max(apart,Rebound);
            if(over>0)
            {
                double back=Math.Min(size,over/(gain+1/CarMass));size-=back;var model=by.Rig.Model;
                for(int i=0;i<model.NodeCount;i++)solver.ApplyImpulse(i,n*(float)(back*model.Node(i).Mass/by.Rig.SprungMass));
            }
            push=n*(float)size;Struck(car,Passed(push,mine,theirs),by.Center);return push;
        }
        // Another car pushed this one, Ns for the frame's mass, from over there.
        private void Struck(Car car,Vector3 push,Vector3 from)
        {
            if(!car.Loose)
            {
                // Resting bumpers do not end a drive.
                if(car.Rig==null){if(push.magnitude<25)return;LetGo(car);}
            }
            else if(car.Parked){if(push.magnitude<25&&car.Rig==null)return;if(push.magnitude>60)Wake(car);}
            if(car.Rig==null&&bodies>0)Promote(car);
            Pose(car,Alpha,out var p,out double heading,out _);
            // The nearest point of its outline to the other car takes the blow.
            var f=TrafficVector.FromAngle(heading);var to=new TrafficVector(from.x,from.z)-p;
            double ahead=TrafficMath.Clamp(TrafficVector.Dot(to,f),-car.Body.Length*.45,car.Body.Length*.45),left=TrafficMath.Clamp(TrafficVector.Dot(to,f.Left),-car.Body.Width*.5,car.Body.Width*.5);
            var j=new TrafficVector(push.x,push.z);var arm=f*ahead+f.Left*left;
            if(car.Rig!=null)
            {
                Outline(car,out double front,out double rear,out double l,out double r);ahead=TrafficMath.Clamp(ahead,-rear*.98,front*.98);left=TrafficMath.Clamp(left,-r*.98,l*.98);var at=p+f*ahead+f.Left*left;
                car.Rig.Push(new Vector3((float)at.X,car.Rig.Center.y+.02f,(float)at.Z),push);Shock(car,push.magnitude);return;
            }
            car.Velocity+=j*(1/CarMass);car.Spin+=TrafficVector.Cross(arm,j)/CarInertia;car.Spin=TrafficMath.Clamp(car.Spin,-6,6);car.Rest=0;
            Dent(car,new Vector3((float)-left,.6f,(float)ahead),new Vector3((float)-TrafficVector.Dot(j,f.Left),0,(float)TrafficVector.Dot(j,f)));
        }
        // Adds up over a blow; a driver who feels one stops.
        private void Shock(Car car,double impulse)
        {
            if(car.Parked)return;car.Blow+=impulse;if(car.Blow<Knock)return;
            if(!car.Loose){Knocks++;LetGo(car);}
            if(car.Trouble==Trouble.None||impulse>Knock*.5&&car.Trouble!=Trouble.Backing){car.Trouble=Trouble.Stopping;car.Since=0;car.Patience=3.5+car.Body.Id%7*.8;}
        }
        // One step of those who had an accident and still have their body.
        private void Troubles()
        {
            foreach(var car in Cars)
            {
                car.Blow=Math.Max(0,car.Blow-900*Dt);if(!car.Loose||car.Parked||car.Trouble==Trouble.None||car.On!=null)continue;
                car.Since+=Dt;var rig=car.Rig;
                switch(car.Trouble)
                {
                    case Trouble.Stopping:if(car.Body.Speed<.25&&car.Since>.8){car.Trouble=Trouble.Standing;car.Since=0;}break;
                    case Trouble.Standing:
                        if(car.Since<car.Patience||car.Owned||car.Out!=null)break;
                        if(rig==null||!rig.Drivable){rig?.Off();car.Trouble=Trouble.Waiting;break;}
                        if((Player.Position-car.Body.Position).Length>3+car.Body.Length*.5&&World.Resume(car.Body)){car.Loose=false;car.Trouble=Trouble.None;car.Rest=0;car.Spin=0;break;}
                        // Something is in the way or the road is behind: a little back, wheel over, and look again.
                        if(car.Tries++>4){car.Trouble=Trouble.Waiting;break;}
                        car.Away=car.Tries%2==0?.6f:-.6f;car.Trouble=Trouble.Backing;car.Since=0;break;
                    case Trouble.Backing:if(car.Since>1.6){car.Trouble=Trouble.Stopping;car.Since=0;car.Patience=1.2;}break;
                }
            }
        }
        // Mended, or towed away: as new.
        private void Mend(Car car){Retire(car);car.Crumpled=car.Shifted=false;car.Refused=0;car.Nose=car.Tail=0;car.Trouble=Trouble.None;car.Blow=car.Since=0;car.Tries=0;car.Dents.Clear();}
    }
}
