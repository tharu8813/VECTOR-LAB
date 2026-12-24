using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // The town: its ground, its houses, its traffic and its people.
    public static class CityChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Town: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static RefinedSpatialDrivingSession Drive(CityLife life=null,bool houses=true)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad(),breakable:true,
                experimentalAbs:true,experimentalTcs:true,obstacleField:houses?SpatialCityScenery.CreateField():null,car:CarSpec.Gourami,movingSlots:life==null?0:6);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;return s;
        }
        public static void Map()
        {
            var terrain=SpatialTerrain.CreateCity();var random=new System.Random(4);double steep=0;int level=0;
            for(int i=0;i<40000;i++)
            {
                double x=SpatialCity.MinX-15+random.NextDouble()*(SpatialCity.MaxX-SpatialCity.MinX+30),z=SpatialCity.MinZ-15+random.NextDouble()*(SpatialCity.MaxZ-SpatialCity.MinZ+30);
                double y=terrain.Height(x,z,out double dx,out double dz);const double e=1e-5;
                double nx=(terrain.Height(x+e,z,out _,out _)-terrain.Height(x-e,z,out _,out _))/(2*e),nz=(terrain.Height(x,z+e,out _,out _)-terrain.Height(x,z-e,out _,out _))/(2*e);
                Require(y>=0&&y<=SpatialCity.CurbHeight&&Math.Abs(nx-dx)<.01&&Math.Abs(nz-dz)<.01,F($"Slope at {x} {z}: {dx} {dz} / {nx} {nz}"));
                steep=Math.Max(steep,Math.Sqrt(dx*dx+dz*dz));
                double reach=random.NextDouble()*3;if(!terrain.TryLocalPlane(x,z,reach,out double flat,out _,out _,out _))continue;
                level++;double a=random.NextDouble()*6.283;
                Require(terrain.Height(x+Math.Cos(a)*reach,z+Math.Sin(a)*reach,out _,out _)==flat,F($"Level within {reach} of {x} {z}"));
            }
            Require(steep<1&&steep>.4&&level>20000,"Kerbs are steep but can be climbed: "+steep+", level "+level);
            Require(terrain.Height(0,0,out _,out _)==0&&SpatialCity.Curb(0,0,out _,out _)>1.5,"The start is on the road");
            // Nothing solid on the road, and nobody can leave between the houses.
            foreach(var h in SpatialCityScenery.Buildings)
                if(h.Solid)foreach(double x in new[]{h.X0,h.X1})foreach(double z in new[]{h.Z0,h.Z1})Require(SpatialCity.Curb(x,z,out _,out _)<-4,"House clear of the road at "+x+" "+z);
            foreach(var t in SpatialCityScenery.Trees)Require(SpatialCity.Curb(t.Foot.x,t.Foot.z,out _,out _)<-.5,"Tree on the pavement at "+t.Foot);
            foreach(var l in SpatialCityScenery.Lanterns)Require(SpatialCity.Curb(l.Foot.x,l.Foot.z,out _,out _)<-.5&&SpatialCity.Curb(l.Head.x,l.Head.z,out _,out _)>.2,"Lamp reaches over the road at "+l.Foot);
            var field=SpatialCityScenery.CreateField();var ids=new int[SpatialObstacleField.Slots];
            for(int k=0;k<4000;k++)
            {
                double t=k/4000.0;bool side=k%2==0,low=k%4<2;double x=side?(low?SpatialCity.MinX-7:SpatialCity.MaxX+7):SpatialCity.MinX+t*(SpatialCity.MaxX-SpatialCity.MinX),z=side?SpatialCity.MinZ+t*(SpatialCity.MaxZ-SpatialCity.MinZ):low?SpatialCity.MinZ-7:SpatialCity.MaxZ+7;
                Require(field.Select(x,z,.9f,ids)>0,F($"The town is closed at {x} {z}"));
            }
            int shops=0,signs=0;foreach(var h in SpatialCityScenery.Buildings)if(h.Shops!=0)shops++;foreach(var h in SpatialCityScenery.Heads)signs+=h.Walkers?1:0;
            var pieces=SpatialCityScenery.CreateMeshes();int triangles=0;var parts=new HashSet<SpatialCityScenery.Part>();
            foreach(var p in pieces)
            {
                triangles+=p.Mesh.High.Length/3;parts.Add(p.Part);
                foreach(var v in p.Mesh.Vertices)Require(!float.IsNaN(v.x+v.y+v.z),"Shapes are finite");
                for(int k=0;k<p.Mesh.High.Length;k+=3)
                {
                    Vector3 a=p.Mesh.Vertices[p.Mesh.High[k]],b=p.Mesh.Vertices[p.Mesh.High[k+1]],c=p.Mesh.Vertices[p.Mesh.High[k+2]];
                    if(p.Part!=SpatialCityScenery.Part.Leaves)Require(Vector3.Dot(Vector3.Cross(b-a,c-a),p.Mesh.Normals[p.Mesh.High[k]])>=-1e-4f,"Faces point outward: "+p.Part+" at "+a);
                }
            }
            Require(parts.Count==Enum.GetValues(typeof(SpatialCityScenery.Part)).Length-0,"Every material is used: "+parts.Count);
            Require(signs==72&&shops>60,"Signals and shops: "+signs+" "+shops);
            for(int c=0;c<3;c++)Require(SpatialCityScenery.CreateLamps(2,2,true,false,c).High.Length==4*14*3,"Two lamps for each way on the avenue");
            Debug.Log(F($"VECTOR LAB TOWN MAP PASS | {SpatialCityScenery.Buildings.Count} houses, {shops} with shops, {SpatialCityScenery.Trees.Count} trees, {SpatialCityScenery.Lanterns.Count} lamps, {pieces.Count} meshes, {triangles} triangles, kerb slope {steep:F2}"));
        }
        // Light car bodies, people and the camera between houses.
        public static void Shapes()
        {
            var model=CarModel.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/Cars/Resources/Gourami.bytes"));var s=Drive(houses:false);
            var log=new System.Text.StringBuilder();var hubs=new Vector3[4];
            for(int i=0;i<4;i++)hubs[i]=s.Rig.HubPosition((RefinedSuspensionSupport.Corner)i);
            Require(Math.Abs(hubs[0].z-TownCar.FrontAxle)<.05f&&Math.Abs(hubs[2].z-TownCar.RearAxle)<.05f&&Math.Abs(hubs[1].x-TownCar.Track)<.05f,"Axles of the drivable car "+hubs[0]+hubs[1]+hubs[2]);
            var at=TownCar.HubsOf(TownCar.Track,TownCar.FrontAxle,TownCar.RearAxle,.35f);
            void Good(TownCar car,string name,int most)
            {
                int wrong=0,all=0;Vector3 lo=Vector3.one*9,hi=-lo;foreach(var v in car.Vertices)for(int k=0;k<3;k++){lo[k]=Math.Min(lo[k],v[k]);hi[k]=Math.Max(hi[k],v[k]);}
                foreach(var list in car.Indices)for(int k=0;k<list.Length;k+=3)
                {
                    Vector3 a=car.Vertices[list[k]],b=car.Vertices[list[k+1]],c=car.Vertices[list[k+2]];all++;
                    if(Vector3.Dot(Vector3.Cross(b-a,c-a),car.Normals[list[k]]+car.Normals[list[k+1]]+car.Normals[list[k+2]])<0)wrong++;
                }
                Require(all>200&&all<=most&&wrong<=all/5&&hi.z-lo.z>4&&hi.z-lo.z<5.4f&&lo.y>-.05f&&hi.x-lo.x<2.4f,F($"{name}: {all} triangles, {wrong} turned, {lo}..{hi}"));
                log.Append(F($" {name} {all} {lo.z:F2}..{hi.z:F2} x{hi.x:F2} y{hi.y:F2}"));
                // A knock on the nose pushes only the nose.
                var bent=(Vector3[])car.Vertices.Clone();TownCar.Dent(bent,new Vector3(0,.6f,hi.z),new Vector3(0,0,-9000));float most_=0,back=0;
                for(int i=0;i<bent.Length;i++){float d=(bent[i]-car.Vertices[i]).magnitude;most_=Math.Max(most_,d);if(car.Vertices[i].z<0)back=Math.Max(back,d);}
                Require(most_>.1f&&most_<.6f&&back==0,name+" dent "+most_+" "+back);
            }
            Good(TownCar.From(model,at,.35f,.02f,false),"near",120000);Good(TownCar.From(model,at,.35f,.11f,true),"middle",26000);Good(TownCar.From(model,at,.35f,.2f,true),"far",12500);
            Good(TownCar.Truck(true),"truck",3000);
            People(log);
            // Nothing between the car and a camera behind it on the street, a wall on the pavement.
            Require(SpatialCityScenery.Sight(new Vector3(0,1,0),new Vector3(0,3,-7))==1,"Free sight on the street");
            float part=SpatialCityScenery.Sight(new Vector3(4,1,-25),new Vector3(12,3,-25));Require(part<.4f&&part>0,"A house blocks the sight "+part);
            Debug.Log("VECTOR LAB TOWN SHAPES PASS | triangles"+log);
        }
        private static void People(System.Text.StringBuilder log)
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));var turns=new TownPeople.Turn[TownPeople.Bones];
            Require(all.People.Length==16,"Sixteen people");double lowest=9,highest=-9,slide=0;int fine=0,far=0;
            foreach(var p in all.People)
            {
                foreach(var shape in p.Shapes)
                {
                    float top=0,low=9;foreach(var v in shape.Vertices){top=Math.Max(top,v.y);low=Math.Min(low,v.y);}
                    int wrong=0,count=0;foreach(var list in shape.Triangles)for(int k=0;k<list.Length;k+=3)
                    {
                        Vector3 a=shape.Vertices[list[k]],b=shape.Vertices[list[k+1]],c=shape.Vertices[list[k+2]];count++;
                        if(Vector3.Dot(Vector3.Cross(b-a,c-a),shape.Normals[list[k]]+shape.Normals[list[k+1]]+shape.Normals[list[k+2]])<0)wrong++;
                    }
                    Require(top>1.6f&&top<1.95f&&low>-.02f&&low<.05f&&wrong<count/8,F($"{p.Name} stands from {low} to {top}, {wrong} of {count} turned"));
                    for(int i=0;i<shape.Vertices.Length;i++)Require(shape.Shares[i*4]+shape.Shares[i*4+1]+shape.Shares[i*4+2]+shape.Shares[i*4+3]==255,p.Name+" weights");
                    if(shape==p.Shapes[0])fine=Math.Max(fine,count);if(shape==p.Shapes[2])far=Math.Max(far,count);
                }
                Require(p.Joints[(int)TownPeople.Bone.LeftHand].x<-.15f&&p.Joints[(int)TownPeople.Bone.LeftToe].z>p.Joints[(int)TownPeople.Bone.LeftFoot].z+.05f,p.Name+" faces forward");
                Vector3 Toe(double stride,double speed,TownPeople.Bone bone){all.Pose(p,stride,speed,1,0,turns,out var pelvis);return TownPeople.Reach(p,turns,pelvis,bone,out _);}
                float toe=p.Joints[(int)TownPeople.Bone.LeftToe].y;
                foreach(double speed in new[]{0,1.2,1.6})for(int i=0;i<64;i++)
                {
                    var l=Toe(i/64.0,speed,TownPeople.Bone.LeftToe);var r=Toe(i/64.0,speed,TownPeople.Bone.RightToe);double foot=Math.Min(l.y,r.y)-toe;
                    lowest=Math.Min(lowest,foot);highest=Math.Max(highest,foot);if(speed==0)continue;
                    // The foot on the ground stays where it is while the body moves on.
                    var after=Toe((i+1)/64.0,speed,l.y<r.y?TownPeople.Bone.LeftToe:TownPeople.Bone.RightToe);double back=(l.y<r.y?l:r).z-after.z;
                    slide+=(back*64/TownPeople.Cycle(speed)-1)/(64*2*all.People.Length);
                }
                all.Pose(p,0,0,0,1,turns,out var hip);Require(TownPeople.Reach(p,turns,hip,TownPeople.Bone.Head,out _).y>1.3f,"Lying is only turned by the drawing");
            }
            log.Append(F($" | people {fine}, far {far} triangles, toes {lowest*100:F1}..{highest*100:F1} cm, foot slip {slide*100:F0} %"));
            Require(lowest>-.06&&highest<.07&&Math.Abs(slide)<.12,"Feet on the ground:"+log);
        }
        // Over the kerb and along the streets with the real car.
        public static void Kerb()
        {
            var s=Drive(houses:false);float lowest=9,highest=-9;int t=0;
            for(;t<120*20&&s.Center.x<9;t++)
            {
                s.Step(new RefinedSpatialDrivingSession.Input(gas:s.ForwardSpeed<6,steer:t>120&&t<230?1:0));
                lowest=Math.Min(lowest,s.Center.y);highest=Math.Max(highest,s.Center.y);
            }
            Require(s.Rig.DetachedWheelCount==0&&s.Rig.BrokenGuideCount==0,"The car survives a kerb at walking pace");
            Require(highest-lowest>.06&&highest-lowest<.4,F($"It climbs the kerb: {lowest} to {highest} at {s.Center}"));
            var again=Drive();for(int i=0;i<600;i++)again.Step(default);
            Require(again.Center.magnitude<1.5f&&Math.Abs(again.ForwardSpeed)<.02f,"Stands still at the start "+again.Center);
            Debug.Log(F($"VECTOR LAB TOWN KERB PASS | body {lowest:F2} to {highest:F2} m, ends at {s.Center}"));
        }
        private static bool RedBefore(CityLife life,int lane)
        {foreach(var x in life.World.Network.Intersections)if(x.Connectors.Contains(lane))return x.ColorAt(lane,life.World.Time-2.5)==SignalColor.Red;return false;}
        // Ten minutes without the player.
        public static void Traffic()
        {
            var life=new CityLife();double minutes=10;int crossings=0,onRed=0,waiting=0,wet=0;var before=new CityLife.Doing[life.People.Count];
            life.Player.Position=new TrafficVector(4000,4000);string where="";double far=0,walked=0;double worst=0;
            for(int i=0;i<minutes*60/CityLife.Dt;i++)
            {
                life.Step();
                for(int k=0;k<life.People.Count;k++)
                {
                    var p=life.People[k];if(p.Doing==CityLife.Doing.Cross&&before[k]!=CityLife.Doing.Cross)crossings++;if(p.Doing==CityLife.Doing.Wait)waiting++;
                    if(p.Doing==CityLife.Doing.Walk&&SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>.1){wet++;if(where=="")where=p.Position.X.ToString("F1")+" "+p.Position.Z.ToString("F1");}
                    before[k]=p.Doing;walked+=(p.Position-p.Before).Length;far=Math.Max(far,(p.Position-p.Before).Length/CityLife.Dt);
                }
                foreach(var car in life.Cars)
                {
                    if(car.Owned)continue;
                    var lane=life.World.Network.Lanes[car.Body.Lane];worst=Math.Max(worst,car.Body.StoppedTime);
                    bool red=lane.IsConnector&&life.World.Arbiter.Color(lane.Id)==SignalColor.Red&&RedBefore(life,lane.Id);
                    // Those who passed the line on yellow may still roll through.
                    if(red&&car.Body.LaneDistance<car.Body.Speed*CityLife.Dt)onRed++;
                }
            }
            string all=F($"{life.World.Collisions} touches ({life.World.FirstCollision}), {life.World.DeadlocksUnresolved} jams, mean {life.World.MeanSpeed*3.6:F0} km/h, longest stop {worst:F0} s, {crossings} crossings on foot, {onRed} on red, off the pavement {wet} {where}, walked {walked:F0} m, fastest {far:F1} m/s");
            Require(life.World.Collisions==0&&life.World.DeadlocksUnresolved==0,"Nobody touches: "+all);
            Require(onRed==0&&life.World.MeanSpeed>3&&worst<150,"Traffic flows and stops at red: "+all);
            Require(crossings>120&&wet==0&&waiting>0&&far<4&&life.Fallen==0,"People cross at the signals: "+all);
            Debug.Log("VECTOR LAB TOWN TRAFFIC PASS | "+all);
        }
        // Into the back of a car standing on the avenue, and at people in the way.
        // Where the car leaves its lane for the pole.
        private static Vector3 Gate(SpatialCityScenery.Stand s)
        =>new Vector3(s.Foot.x-Mathf.Sign(s.Foot.x)*3.5f,0,s.Foot.z-34);
        // Cars at the kerb: clear of traffic, asleep until somebody runs into them, and put back later.
        public static void Parking()
        {
            var life=new CityLife(0,0);var bays=SpatialCityScenery.CreateBays();var parked=life.Cars.FindAll(c=>c.Parked);int before=life.World.Vehicles.Count;
            Require(parked.Count==life.Cars.Count&&parked.Count>bays.Count*.45&&parked.Count<bays.Count*.7,"Bays are about half full: "+parked.Count+" of "+bays.Count);
            foreach(var c in parked)
            {
                foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
                {var at=c.Body.Position+c.Body.Forward*(a*c.Body.Length*.5)+c.Body.Forward.Left*(b*c.Body.Width*.5);double d=SpatialCity.Curb(at.X,at.Z,out _,out _);Require(d>.02&&d<2.4,F($"Parked between kerb and lane, {d:F2} m at {at.X:F1} {at.Z:F1}"));}
                foreach(var o in parked)Require(o==c||!TrafficVehicle.Overlap(o.Body,c.Body),"Parked cars do not touch");
            }
            // One brought in front of the player's car.
            var s=Drive(life);var target=parked[0];var home=target.Home;target.Body.Position=target.Before=new TrafficVector(0,38);target.Body.Heading=target.HeadingBefore=Math.PI*.5;
            for(int t=0;t<120*14&&!(target.Dents.Count>0&&s.ForwardSpeed<.1f&&target.Velocity.Length<.01);t++)
            {life.Before(s);s.Step(new RefinedSpatialDrivingSession.Input(gas:target.Dents.Count==0&&s.ForwardSpeed<11,brake:target.Dents.Count>0));life.After(s);}
            double moved=target.Body.Position.Z-38;string all=F($"{parked.Count} of {bays.Count} bays, pushed {moved:F1} m, {target.Dents.Count} dents");
            Require(!target.Parked&&moved>.8&&target.Dents.Count>0&&life.World.Vehicles.Count==before+1&&life.World.Vehicles.Contains(target.Body),"A parked car is pushed away: "+all);
            foreach(var c in parked)Require(c==target||c.Parked,"The others stay asleep");
            life.Player.Position=new TrafficVector(4000,4000);life.Player.Speed=0;for(int i=0;i<16/CityLife.Dt;i++)life.Step();
            Require(target.Parked&&(target.Body.Position-home).Length<.01&&target.Dents.Count==0,"It is back in its bay when the player has left");
            Debug.Log("VECTOR LAB TOWN PARKING PASS | "+all);
        }
        // Drives from the start to a pole and holds the speed until the blow.
        private static string Ram(int stand,double speed,out bool broken,out double before,out double after,out CityLife life,out float dent)
        {
            life=new CityLife(0,0,parked:false);var s=Drive(life);var pole=SpatialCityScenery.Stands[stand];before=after=0;
            // Only this pole and the houses: trees and other poles are out of the way.
            for(int i=0;i<s.ObstacleField.Count;i++)if(i!=pole.Solid&&s.ObstacleField.Box(i).Max.y<=3)s.ObstacleField.Remove(i);
            int since=0;
            for(int t=0;t<120*45&&since<120*16&&(since<120*4||!life.Poles.Fallen.TrueForAll(p=>p.Asleep));t++)
            {
                var c=s.Center;var to=pole.Foot-c;var gate=Gate(pole)-c;if(gate.z>1&&since==0)to=gate;to.y=0;var h=s.Heading;h.y=0;h=h.normalized;double v=s.ForwardSpeed,off=Math.Atan2(Vector3.Dot(to,Vector3.Cross(Vector3.up,h)),Vector3.Dot(to,h));
                double want=(pole.Foot-c).magnitude>16?Math.Max(8,speed):speed;bool struck=since>0||(pole.Foot-c).magnitude<4&&v<before-.25;if(!struck)before=(pole.Foot-c).magnitude<6?Math.Max(before,v):v;else since++;
                if(since==60)after=v;
                life.Before(s);s.Step(struck?new RefinedSpatialDrivingSession.Input(0f,0f,since>60?1f:0f,0f):new RefinedSpatialDrivingSession.Input(v<want?Mathf.Clamp01((float)(want-v)):0f,0f,v>want+.3?.4f:0f,Mathf.Clamp((float)off*2.2f,-1,1)));
                life.After(s);
            }
            broken=life.Poles.IsBroken(stand);dent=0;var node=s.Rig.Solver;var model=s.Rig.Model;
            for(int i=0;i<43;i++)for(int j=0;j<i;j++)dent=Math.Max(dent,Math.Abs((node.Position(i)-node.Position(j)).magnitude-(model.Node(i).Position-model.Node(j).Position).magnitude));
            string down="";foreach(var p in life.Poles.Fallen){float top=0,low=9;foreach(var q in p.Points){float y=p.At(q).y;top=Math.Max(top,y);low=Math.Min(low,y);}down+=F($" [{p.Number} mass {p.Mass:F0} foot went {(p.Foot-p.Stand.Foot).magnitude:F1} m, lies {low:F2}..{top:F2}, asleep {p.Asleep} ({p.Velocity.magnitude:F2} m/s, {p.Spin.magnitude:F2}/s) after {p.Age:F1} s]");}
            return F($"\n  limit {pole.Limit} at {before:F1} m/s -> {after:F1}, broken {broken}, dent {dent*100:F0} cm, left {(s.Center-pole.Foot).magnitude:F1} m{down}");
        }
        public static void Poles()
        {
            var stands=SpatialCityScenery.Stands;var pick=new[]{-1,-1,-1};double[] best={1e9,1e9,1e9};var kinds=new int[3];
            for(int k=0;k<stands.Count;k++)
            {
                var s=stands[k];int kind=s.Lantern>=0?1:s.Heads[0].Walkers?0:2;kinds[kind]++;
                if(s.Foot.z<80||Math.Abs(s.Foot.x)>14)continue;double d=s.Foot.z;if(d>=best[kind])continue;
                best[kind]=d;pick[kind]=k;
            }
            Require(kinds[0]>0&&kinds[1]==SpatialCityScenery.Lanterns.Count&&kinds[2]>0&&Array.IndexOf(pick,-1)<0,"Lamps and both kinds of signals can be reached: "+string.Join(" ",pick));
            var runs=new[]{(0,1.5),(0,7),(1,3),(1,11),(2,6),(2,15)};var text=new string[runs.Length];var broken=new bool[runs.Length];var before=new double[runs.Length];var after=new double[runs.Length];var lives=new CityLife[runs.Length];
            System.Threading.Tasks.Parallel.For(0,runs.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=4},n=>text[n]=Ram(pick[runs[n].Item1],runs[n].Item2,out broken[n],out before[n],out after[n],out lives[n],out _));
            string all=stands.Count+" poles"+string.Concat(text);
            for(int n=0;n<runs.Length;n++)
            {
                Require(Math.Abs(before[n]-runs[n].Item2)<1.5,"Speed at the blow, run "+n+": "+all);Require(broken[n]==(n%2==1),"Only a real blow breaks a pole, run "+n+": "+all);
                if(!broken[n]){Require(after[n]<before[n]*.75,"A pole that stands holds the car: "+all);continue;}
                Require(after[n]<before[n]-.3&&(n==5||after[n]>before[n]*.4),"Breaking it costs speed: "+all);
                foreach(var p in lives[n].Poles.Fallen)
                {
                    float low=9;for(int q=0;q<p.Points.Length;q++){var at=p.At(p.Points[q]);low=Math.Min(low,at.y-(float)SpatialCity.Height(at.x,at.z,out _,out _));}
                    bool onCar=TrafficVector.Dot(lives[n].Player.Position-new TrafficVector(p.Position.x,p.Position.z),lives[n].Player.Position-new TrafficVector(p.Position.x,p.Position.z))<49;
                    Require(low>0&&low<(onCar?1.5f:.4f)&&p.Asleep&&(p.Turned*Vector3.up).y<.75f&&(p.Foot-p.Stand.Foot).magnitude<30,"It ends lying on the ground: "+all);
                    Require(lives[n].Poles.IsBroken(p.Number),"It is marked broken");
                }
            }
            Debug.Log("VECTOR LAB TOWN POLES PASS | "+all);
        }
        public static void Crash()
        {
            var life=new CityLife(6,0,parked:false);var s=Drive(life);var target=life.Cars[0];
            // Everybody else far off, the target ahead in our lane.
            foreach(var car in life.Cars)
            {
                life.World.Release(car.Body);car.Loose=true;car.Velocity=default;car.Body.Speed=0;car.Body.Heading=car.HeadingBefore=Math.PI*.5;
                car.Body.Position=car.Before=car==target?new TrafficVector(0,38):new TrafficVector(-3.5,-60-9*life.Cars.IndexOf(car));
            }
            double most=0,hit=0;int t=0;
            for(;t<120*12;t++)
            {
                life.Before(s);float v=s.ForwardSpeed;s.Step(new RefinedSpatialDrivingSession.Input(gas:life.Knocks==0&&v<13,brake:life.Knocks>0));life.After(s);
                if(life.Knocks>0&&hit==0)hit=v;most=Math.Max(most,target.Velocity.Length);
                if(life.Knocks>0&&s.ForwardSpeed<.1f&&target.Velocity.Length<.1)break;
            }
            double moved=target.Body.Position.Z-38;var node=s.Rig.Solver;float dent=0;var model=s.Rig.Model;
            for(int i=0;i<43;i++)for(int j=0;j<i;j++)dent=Math.Max(dent,Math.Abs((node.Position(i)-node.Position(j)).magnitude-(model.Node(i).Position-model.Node(j).Position).magnitude));
            string all=F($"hit at {hit:F1} m/s, the other car reached {most:F1} m/s and went {moved:F1} m, own dent {dent*100:F0} cm, {target.Dents.Count} dents of {(target.Dents.Count>0?target.Dents[0].Push.magnitude:0):F0} Ns, gap {target.Body.Position.Z-s.Center.z:F1} m");
            Require(target.Dents.Count>0&&most>hit*.35&&most<hit*.95,"The struck car takes part of the speed: "+all);
            Require(moved>1&&dent>.03f&&target.Body.Position.Z-s.Center.z>3.4,"Both are pushed and dented: "+all);
            // People step out of the way of a car that comes at them, and get up again when it was too late.
            var town=new CityLife(0,40,parked:false);int down=0,up=0;double x=0;
            for(int i=0;i<60/CityLife.Dt;i++)
            {
                var p=town.People[i/400%40];town.Player.Heading=p.Heading;town.Player.Speed=i%800<400?6:14;x=(400-i%400)*CityLife.Dt*town.Player.Speed-3;
                town.Player.Position=i%400==0||x>0?new TrafficVector(0,0)+p.Position-town.Player.Forward*Math.Max(0,x):town.Player.Position;
                town.Step();foreach(var q in town.People){if(q.Doing==CityLife.Doing.Down)down++;if(q.Doing==CityLife.Doing.Rise)up++;}
            }
            Require(town.Fallen>0&&down>0&&up>0,"Somebody run down lies and gets up: "+town.Fallen+" "+down+" "+up);
            town.Player.Position=new TrafficVector(4000,4000);town.Player.Speed=0;for(int i=0;i<20/CityLife.Dt;i++)town.Step();
            foreach(var p in town.People)Require(p.Doing!=CityLife.Doing.Down&&p.Doing!=CityLife.Doing.Rise&&p.Lying==0,"Everybody walks again");
            Debug.Log("VECTOR LAB TOWN CRASH PASS | "+all+F($" | {town.Fallen} people fell and got up"));
        }
    }
}
