using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // The racing circuit: its line, its ground, what stands beside it, the clock and a car on it.
    public static class CircuitChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Circuit: "+message);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        public static void Shape()
        {
            Circuit.At(0,0,out double x0,out double z0,out double wx,out double wz);
            Require(Math.Abs(x0)<1e-9&&Math.Abs(z0)<1e-9&&Math.Abs(wx)<1e-9&&wz>.999999,"Starts at the origin, straight ahead");
            // Closed and without a kink, and every point finds itself again.
            double px=x0,pz=z0,pwx=wx,pwz=wz,closest=double.MaxValue,turned=0;var spots=new List<(double S,double X,double Z)>();
            for(double s=.5;s<=Circuit.Length+.4;s+=.5)
            {
                Circuit.At(s,0,out double x,out double z,out wx,out wz);double step=Math.Sqrt((x-px)*(x-px)+(z-pz)*(z-pz));
                Require(step<.5001&&pwx*wx+pwz*wz>Math.Cos(.5/35),F($"No kink at {s}: step {step}"));turned+=Math.Atan2(pwz*wx-pwx*wz,pwx*wx+pwz*wz);px=x;pz=z;pwx=wx;pwz=wz;
                if((int)(s*2)%10==0)spots.Add((s,x,z));
                foreach(double side in new[]{-7.0,0,3,20})
                {
                    Circuit.At(s,side,out double qx,out double qz,out _,out _);Require(Circuit.Nearest(qx,qz,out var at)&&Math.Abs(at.Side-side)<1e-6,F($"Side {side} at {s}"));
                    double off=Math.Abs(at.Along-Circuit.Wrap(s));Require(Math.Min(off,Circuit.Length-off)<1e-5,F($"Along {s} is {at.Along}"));
                }
            }
            Require(Math.Abs(turned-2*Math.PI)<.05,"One turn to the right in all "+turned);
            Require(Circuit.Length>4000&&Circuit.Length<8000,"Length "+Circuit.Length);
            foreach(var a in spots)
            {
                Require(Math.Abs(a.X)<Circuit.BoundHalfWidth-60&&a.Z>Circuit.BoundMinZ+60&&a.Z<Circuit.BoundMaxZ-60,"Room around the course");
                foreach(var b in spots){double gap=Math.Abs(a.S-b.S);if(Math.Min(gap,Circuit.Length-gap)>250)closest=Math.Min(closest,Math.Sqrt((a.X-b.X)*(a.X-b.X)+(a.Z-b.Z)*(a.Z-b.Z)));}
            }
            Require(closest>50,"Two parts of the course come close "+closest);
            // The plain search over all of the line gives the same answer as the squares.
            var random=new System.Random(5);int far=0;
            for(int i=0;i<4000;i++)
            {
                double x=(random.NextDouble()*2-1)*Circuit.BoundHalfWidth,z=Circuit.BoundMinZ+random.NextDouble()*(Circuit.BoundMaxZ-Circuit.BoundMinZ),best=double.MaxValue;
                foreach(var p in spots)best=Math.Min(best,Math.Sqrt((x-p.X)*(x-p.X)+(z-p.Z)*(z-p.Z)));
                bool found=Circuit.Nearest(x,z,out var at);if(!found){far++;Require(best>Circuit.Reach-.1,"Missed the course at "+x+","+z);}else Require(Math.Abs(at.Side)<=best+1e-6&&Math.Sqrt(at.Side*at.Side+4*4)>=best-1e-6,"Nearest "+at.Side+" not "+best);
            }
            int bends=0;foreach(var p in Circuit.Pieces)if(p.Bend!=0)bends++;
            Debug.Log("VECTOR LAB CIRCUIT SHAPE PASS | "+F($"{Circuit.Length:F0} m, {bends} bends, {Circuit.Kerbs.Count} kerbs, {Circuit.Gravel.Count} gravel beds, parts at least {closest:F0} m apart"));
        }
        public static void Ground()
        {
            var terrain=SpatialTerrain.CreateCircuit();var random=new System.Random(9);const double e=1e-6;double low=0,high=0,steep=0,bump=0,worst=0;int planes=0,kerbs=0,near=0;
            for(int i=0;i<200000;i++)
            {
                double x,z;
                if(i%2==0){x=(random.NextDouble()*2-1)*Circuit.BoundHalfWidth;z=(random.NextDouble()*2-1)*Circuit.BoundMaxZ;}
                else Circuit.At(random.NextDouble()*Circuit.Length,(random.NextDouble()*2-1)*(i%4==1?9:25),out x,out z,out _,out _);
                double y=terrain.Height(x,z,out double dx,out double dz),hills=Circuit.Hills(x,z,out double hx,out double hz);low=Math.Min(low,y);high=Math.Max(high,y);steep=Math.Max(steep,Math.Sqrt(hx*hx+hz*hz));bump=Math.Max(bump,y-hills);if(y>hills+.03)kerbs++;
                double nx=(terrain.Height(x+e,z,out _,out _)-terrain.Height(x-e,z,out _,out _))/(2*e),nz=(terrain.Height(x,z+e,out _,out _)-terrain.Height(x,z-e,out _,out _))/(2*e);
                Require(Math.Abs(nx-dx)<1e-3&&Math.Abs(nz-dz)<1e-3,F($"Slope at {x},{z}: {dx}/{nx} {dz}/{nz}"));
                double a=random.NextDouble()*2*Math.PI,d=random.NextDouble()*3,ox=d*Math.Cos(a),oz=d*Math.Sin(a);near++;
                if(!terrain.TryLocalPlane(x,z,3,out double py,out double qx,out double qz,out double curve))continue;planes++;
                double gap=terrain.Height(x+ox,z+oz,out _,out _)-(py+qx*ox+qz*oz);if(d>.05)worst=Math.Max(worst,2*Math.Abs(gap)/(d*d));
                Require(gap<=.5*curve*d*d+1e-9,F($"Curvature bound at {x},{z}: {2*gap/(d*d)}"));
            }
            Require(high-low>12&&steep<.2,F($"Hills {low}..{high}, slope {steep}"));Require(kerbs>500&&bump<.06,"Kerbs "+kerbs+" "+bump);
            Require(terrain.Height(0,0,out _,out _)==0&&terrain.Height(20,200,out _,out _)==0,"Flat at the start and the pits");
            Require(terrain.Grip(0,0)==1&&terrain.Grip(20,100)==1&&terrain.Grip(-40,250)==Circuit.GrassGrip,"Road, pits and grass");
            foreach(var g in Circuit.Gravel){Circuit.At((g.From+g.To)*.5,g.Outside*16,out double x,out double z,out _,out _);Require(terrain.Grip(x,z)==Circuit.GravelGrip,"Gravel");}
            Debug.Log("VECTOR LAB CIRCUIT GROUND PASS | "+F($"hills {low:F1} to {high:F1} m, slope {steep:P0}, kerbs {bump*100:F1} cm, curvature {worst:F4}, {100.0*planes/near:F0}% of places on the quick way"));
        }
        public static void Scenery()
        {
            var field=CircuitScenery.CreateField();int most=0;var ids=new int[SpatialObstacleField.Slots];
            for(double s=0;s<Circuit.Length;s+=1)foreach(double side in new[]{-8.0,-4,0,4,8})
            {
                Circuit.At(s,side,out double x,out double z,out _,out _);most=Math.Max(most,field.Select(x,z,.9f,ids));
                Require(field.Select(x,z,.9f,ids)==0,F($"Something stands on the road at {s:F0} m, {side} m"));
            }
            Require(CircuitScenery.Stacks.Count>300,"Tyre walls "+CircuitScenery.Stacks.Count);
            int triangles=0,meshes=0,most_=0;double error=0;
            foreach(var p in CircuitScenery.CreateMeshes())
            {
                var m=p.Mesh;meshes++;triangles+=m.High.Length/3;most_=Math.Max(most_,m.Vertices.Length);Require(m.High.Length>0&&m.Normals.Length==m.Vertices.Length,"Mesh "+p.Part);
                for(int t=0;t<m.High.Length;t+=3)
                {
                    Vector3 a=m.Vertices[m.High[t]],b=m.Vertices[m.High[t+1]],c=m.Vertices[m.High[t+2]];if(!p.Flat)continue;
                    Require(Vector3.Cross(b-a,c-a).y>0,"Faces up "+p.Part);
                    var at=(a+b+c)/3;double over=at.y-Circuit.Hills(at.x,at.z,out _,out _);
                    if(p.Part==CircuitScenery.Part.Road)error=Math.Max(error,Math.Abs(over));
                    // The grass never shows through the road.
                    if(p.Part==CircuitScenery.Part.Grass&&Circuit.Nearest(at.x,at.z,out var on)&&Math.Abs(on.Side)<Circuit.HalfWidth)Require(over<-.05,F($"Grass through the road at {at}: {over}"));
                }
            }
            Require(error<.03,"Road drawn within "+error);
            var signs=CourseSigns.Racing();int boards=0,plates=0;
            foreach(var sign in signs.Signs)
            {
                if(sign.Kind==CourseSigns.Kind.Chevron)boards++;if(sign.Kind==CourseSigns.Kind.Distance)plates++;
                Require(!Circuit.Nearest(sign.At.x,sign.At.z,out var at)||Math.Abs(at.Side)>Circuit.HalfWidth+Circuit.KerbWidth,"Signs beside the road");
            }
            Require(boards>30&&plates>15,"Signs "+boards+" "+plates);
            Debug.Log("VECTOR LAB CIRCUIT SCENERY PASS | "+F($"{field.Count} solids, {CircuitScenery.Stacks.Count} tyre stacks, {meshes} meshes, {triangles} triangles, largest {most_} corners, {boards} chevrons, {plates} brake boards"));
        }
        public static void Clock()
        {
            const double dt=1/120.0;var clock=new LapTimer();
            // Along the course at a steady speed, with a side for each place.
            void Drive(double from,double to,double speed,Func<double,double> side=null)
            {double step=speed*dt*Math.Sign(to-from);for(double s=from;step>0?s<to:s>to;s+=step){Circuit.At(s,side==null?0:side(Circuit.Wrap(s)),out double x,out double z,out _,out _);clock.Sample(dt,x,z);}}
            double all=Circuit.Length,line=Circuit.LineAt;
            Drive(0,4,20);Require(!clock.Running,"Waits for the line");
            Drive(4,all+line+3,40);double time=all/40;
            Require(clock.Laps==1&&clock.LastValid&&clock.Record&&clock.ShowsLap&&Math.Abs(clock.Best-time)<.002,F($"A clean lap {clock.LastLap} not {time}"));
            Drive(all+line+3,2*all+line+3,50);Require(clock.Laps==2&&clock.Record&&Math.Abs(clock.Best-all/50)<.03&&clock.Delta<0,F($"A faster one {clock.Best} not {all/50}, lap {clock.Laps}, record {clock.Record}, {clock.Delta}"));
            double best=clock.Best;
            Drive(2*all+line+3,3*all+line+3,60,s=>s>1000&&s<1040?10:0);Require(clock.Laps==3&&!clock.LastValid&&!clock.Record&&clock.Best==best,"Off the track does not count");
            // Across the grass to a later part of the course.
            Drive(3*all+line+3,3*all+900,60);clock.Sample(dt,-800,800);Drive(3*all+1800,4*all+line+3,60);Require(clock.Laps==4&&!clock.LastValid&&clock.Best==best,"A short cut does not count");
            // Back and forth over the line is no lap.
            Drive(4*all+line+3,4*all-30,20);Require(clock.WrongWay&&!clock.Running,"The wrong way");Drive(4*all-30,4*all+60,20);Require(clock.Laps==4&&clock.Running&&!clock.WrongWay,"And on again");
            // Through the pit lane is allowed.
            clock.Restart();Require(clock.Best==best&&!clock.Running,"R keeps the best");Drive(0,all+line+3,60,s=>s>60&&s<200?20:0);Require(clock.Laps==1&&clock.LastValid,"Through the pits");
            var other=new LapTimer();Require(other.Decode(clock.Encode())&&other.Best==clock.Best&&!other.Decode("1;x;3")&&!other.Decode("3;2;1")&&other.Best==clock.Best,"Kept for the next time");
            Require(LapTimer.Text(83.4567)=="1:23.457"&&LapTimer.Text(59.9996)=="1:00.000","Times as text");
            Debug.Log("VECTOR LAB LAP TIMER PASS | laps, records, short cuts, wrong way, pits");
        }
        // A whole lap with the car of the game, on the road all the way.
        public static void Lap()
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,car:CarSpec.For("Gourami"),road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Circuit).CreateRoad(),breakable:true,
                experimentalAbs:true,experimentalTcs:true,obstacleField:CircuitScenery.CreateField());
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;s.Rig.SteadyBody=true;
            var clock=new LapTimer();int t=0;double off=0,top=0,slow=double.MaxValue;var watch=Stopwatch.StartNew();
            while(clock.Laps==0)
            {
                Require(t++<120*420,"Ends a lap, at "+s.Center);
                var c=s.Center;Require(Circuit.Nearest(c.x,c.z,out var at),"On the course");double v=Math.Max(0,s.ForwardSpeed);off=Math.Max(off,Math.Abs(at.Side));top=Math.Max(top,v);if(t>1200)slow=Math.Min(slow,v);
                Circuit.At(at.Along+6+v*.55,0,out double x,out double z,out _,out _);double error=Math.Atan2(x-c.x,z-c.z)-Math.Atan2(s.Heading.x,s.Heading.z);if(error>Math.PI)error-=2*Math.PI;if(error<-Math.PI)error+=2*Math.PI;
                // As fast as the bends ahead allow.
                double want=45;foreach(var p in Circuit.Pieces)
                {if(p.Bend==0)continue;double to=p.From-at.Along;if(to<-p.Length)to+=Circuit.Length;if(to>400||to<-p.Length)continue;double bend=Math.Sqrt(5/Math.Abs(p.Bend));want=Math.Min(want,Math.Sqrt(bend*bend+2*4*Math.Max(0,to-5)));}
                s.Step(new RefinedSpatialDrivingSession.Input((float)Math.Max(0,Math.Min(1,(want-v)*.8)),0f,(float)Math.Max(0,Math.Min(1,(v-want-.5)*.35)),(float)Math.Max(-1,Math.Min(1,4*error))));
                clock.Sample(1/120.0,s.Center.x,s.Center.z);
                double ground=Circuit.Hills(s.Center.x,s.Center.z,out _,out _);Require(s.Center.y-ground>.1&&s.Center.y-ground<1.4,F($"On the ground at {s.Center}, ground {ground}"));
            }
            double ms=watch.Elapsed.TotalMilliseconds/t;
            Require(clock.LastValid,"Within the track "+off);Require(s.Rig.DetachedWheelCount==0&&s.Rig.BrokenGuideCount==0,"Car intact");
            // On purpose over a kerb: it is felt, and it breaks nothing.
            Debug.Log("VECTOR LAB CIRCUIT LAP PASS | "+F($"{LapTimer.Text(clock.LastLap)}, top {top*3.6:F0} km/h, slowest {slow*3.6:F0} km/h, off the middle {off:F1} m, {ms:F2} ms a tick"));
        }
        // Along a kerb with two wheels, and off into the gravel and the tyres.
        public static void Edge()
        {
            RefinedSpatialDrivingSession Car(){var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,car:CarSpec.For("Gourami"),road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Circuit).CreateRoad(),breakable:true,experimentalAbs:true,experimentalTcs:true,obstacleField:CircuitScenery.CreateField());s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;s.Rig.SteadyBody=true;return s;}
            string kerb=null,crash=null;var first=default(Circuit.Piece);foreach(var p in Circuit.Pieces)if(p.Bend!=0){first=p;break;}
            Parallel.Invoke(()=>
            {
                var s=Car();double flat=0,most=0;int on=0;
                for(int t=0;t<120*60&&s.Center.z<first.From+4;t++)
                {
                    double x=6.3*Math.Max(0,Math.Min(1,(s.Center.z-first.From+230)/120)),error=Math.Atan2(x-s.Center.x,18)-Math.Atan2(s.Heading.x,s.Heading.z);s.Step(new RefinedSpatialDrivingSession.Input(s.ForwardSpeed<25?1f:0f,0f,0f,(float)Math.Max(-1,Math.Min(1,4*error))));
                    var hub=s.Rig.HubPosition(RefinedSuspensionSupport.Corner.FrontRight);double up=hub.y-Circuit.Hills(hub.x,hub.z,out _,out _);if(s.Center.z>first.From-6){on++;most=Math.Max(most,up);}else if(s.Center.z>first.From-60&&s.Center.z<first.From-20)flat=Math.Max(flat,up);
                }
                Require(on>30&&most>flat+.025&&most<flat+.2&&s.Rig.DetachedWheelCount==0&&s.Rig.BrokenGuideCount==0,F($"Kerb: {on} ticks, hub {most} from {flat}"));kerb=F($"kerb at {s.ForwardSpeed*3.6:F0} km/h lifts the hub {(most-flat)*100:F1} cm");
            },()=>
            {
                // Straight on at the first bend.
                var s=Car();double speed=0,far=0;
                for(int t=0;t<120*70;t++)
                {
                    double error=Math.Atan2(-s.Center.x,18)-Math.Atan2(s.Heading.x,s.Heading.z);bool past=s.Center.z>first.From+15;s.Step(new RefinedSpatialDrivingSession.Input(!past&&s.ForwardSpeed<28?1f:0f,0f,past?.6f:0f,past?0:(float)Math.Max(-1,Math.Min(1,4*error))));
                    if(!past)speed=s.ForwardSpeed;far=Math.Max(far,s.Center.z);if(past&&Math.Abs(s.ForwardSpeed)<.3)break;
                }
                Circuit.Nearest(s.Center.x,s.Center.z,out var at);Require(speed>20&&Math.Abs(at.Side)<Circuit.BarrierAt+.6&&Math.Abs(s.ForwardSpeed)<1,F($"The tyres hold the car: {at.Side} m out at {s.Center}, from {speed}"));crash=F($"straight on at {speed*3.6:F0} km/h ends {Math.Abs(at.Side):F1} m from the middle");
            });
            Debug.Log("VECTOR LAB CIRCUIT EDGE PASS | "+kerb+" | "+crash);
        }
    }
}
