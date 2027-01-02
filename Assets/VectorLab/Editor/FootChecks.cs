using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // The player out of the car.
    public static class FootChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("On foot: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static readonly TrafficVector East=new TrafficVector(1,0),North=new TrafficVector(0,1);
        private static readonly FootWorld.Hull NoCar=new FootWorld.Hull{At=new TrafficVector(900,900),HalfLength=2.45,HalfWidth=.96,Own=true};
        private static FootWorld.Hull CarAt(double x,double z,double heading=Math.PI*.5,TrafficVector v=default)
        =>new FootWorld.Hull{At=new TrafficVector(x,z),Heading=heading,Velocity=v,HalfLength=2.45,HalfWidth=.96,Own=true};
        private static void Go(FootPlayer p,FootWorld w,FootWorld.Hull car,TrafficVector wish,bool run,double seconds)
        {for(int i=0;i<seconds*120;i++){w.Gather(p.Position,car);p.Step(wish,run,w);}}
        public static void CameraStability()
        {
            foreach(bool first in new[]{false,true})
            {
                float Sample(double speed)
                {
                    var camera=new FootCamera();
                    camera.Put(first);
                    camera.Step(1f/60,Vector3.zero,0,speed,null,(x,z)=>0,Vector3.up*1.6f);
                    return camera.Fov;
                }
                double threshold=first?3:2;
                Require(Math.Abs(Sample(threshold+.001)-Sample(threshold-.001))<.01f,"FOV continuity");
                Require(Sample(6)-Sample(0)==(first?5:4),"Full running FOV");
            }
            Debug.Log("Camera stability PASS");
        }
        // Speeds, starting, stopping, turning, and what walls and posts do.
        public static void Bridges()
        {
            var was=SpatialCity.Current;
            try
            {
                SpatialCity.Use(SpatialCity.Plan.Seoul);
                var field=SpatialCityScenery.CreateField();
                double y=SpatialCityScenery.Base;
                var w=new FootWorld((x,z)=>{double h=SpatialCityScenery.BridgeFloor(x,y,z);return double.IsNaN(h)?SpatialCityScenery.Base:h;},field);
                int n=SpatialCityScenery.OverpassCount;
                Require(n>0,"No bridges");
                for(int i=0;i<n;i++)
                {
                    SpatialCityScenery.OverpassInfo(i,out double at,out double mid,out double half,out bool along);
                    TrafficVector Point(double a,double b)=>along?new TrafficVector(at+a,mid+b):new TrafficVector(mid+b,at+a);
                    Require(double.IsNaN(SpatialCityScenery.BridgeFloor(Point(0,0).X,0,Point(0,0).Z)),"Road below bridge");
                    y=SpatialCityScenery.Base+5.2;
                    for(double a=-half-1.5;a<=half+1.5;a+=.1)
                        Require(w.Free(Point(a,.55))&&w.Free(Point(a,-.55)),"Blocked deck");
                    foreach(int side in new[]{-1,1})
                    {
                        foreach(double off in new[]{-.55,.55})
                        {
                            y=SpatialCityScenery.Base;
                            for(int step=0;step<=256;step++)
                            {
                                var p=Point(side*(half+1.48+off),12.84-step*.05);
                                y=w.Ground(p.X,p.Z);
                                if(!w.Free(p))foreach(var box in w.Solids(p,.27,y))Console.WriteLine($"box {box.Min.x},{box.Min.y},{box.Min.z}..{box.Max.x},{box.Max.y},{box.Max.z}");
                                Require(!double.IsNaN(y)&&w.Free(p),$"Blocked stair {i} {side} {off} step {step} at {p.X},{p.Z} y={y}");
                            }
                            Require(y>5,"Reach deck");
                            y=SpatialCityScenery.Base;
                            var walker=new FootPlayer(Point(side*(half+1.48+off),13.4),0);
                            var uphill=along?North*(-1):East*(-1);
                            for(int tick=0;tick<1800;tick++)
                            {
                                w.Gather(walker.Position,NoCar);walker.Step(uphill,false,w);
                                var here=walker.Position;
                                var floor=w.Ground(here.X,here.Z);
                                if(!double.IsNaN(floor))y=floor;
                                if(y>5.3)break;
                            }
                            Require(y>5.3,$"Player climb {i} {side} {off} y={y}");
                            for(int tick=0;tick<1250;tick++)
                            {
                                w.Gather(walker.Position,NoCar);walker.Step(uphill*(-1),false,w);
                                y=w.Ground(walker.Position.X,walker.Position.Z);
                            }
                            Require(y<.3&&(along?walker.Position.Z:walker.Position.X)>mid+12.85,"Player descent");
                        }
                        foreach(double b in new[]{-4.85,-.85})
                        {
                            var p=Point(side*(half+1.5),b);y=b< -2?SpatialCityScenery.Base:SpatialCityScenery.Base+5.2;
                            Require(SpatialCityScenery.FindBridgeLift(p.X,y,p.Z,out var lift),"Missing lift");
                            var start=new Vector3((float)p.X,(float)y,(float)p.Z);
                            var end=lift.Ride(start,SpatialCityScenery.BridgeLift.Duration,out _);
                            Require(SpatialCityScenery.FindBridgeLift(end.x,end.y,end.z,out var back)&&back.Down!=lift.Down,"Bad lift exit");
                            Require((back.Ride(end,SpatialCityScenery.BridgeLift.Duration,out _)-start).magnitude<.01,"Lift round trip");
                            if(!w.Free(p))foreach(var box in w.Solids(p,.27,y))Console.WriteLine($"lift {p.X},{p.Z} box {box.Min.x},{box.Min.y},{box.Min.z}..{box.Max.x},{box.Max.y},{box.Max.z}");
                            Require(w.Free(p),$"Blocked lift {i} side {side} level {b}");
                        }
                    }
                }
                Console.WriteLine($"Checked both sides of {n} bridges");
            }
            finally{SpatialCity.Use(was);}
        }

        public static void Walk()
        {
            CameraStability();
            var open=new FootWorld();var p=new FootPlayer(default,0);Go(p,open,NoCar,East,false,3);double walk=p.Velocity.Length;
            Require(Math.Abs(walk-FootPlayer.Walk)<.02&&Math.Abs(p.Speed-walk)<.02,"Walking speed "+walk);
            Go(p,open,NoCar,East*.5,false,2);Require(Math.Abs(p.Velocity.Length-FootPlayer.Walk*.5)<.02,"Half a stick is half as fast");
            p=new FootPlayer(default,0);double reach=0;for(int i=0;i<600;i++){Go(p,open,NoCar,East,true,1/120.0);if(reach==0&&p.Velocity.Length>FootPlayer.Run*.95)reach=i/120.0;}
            double run=p.Velocity.Length;Require(Math.Abs(run-FootPlayer.Run)<.03&&reach>.8&&reach<1.8,F($"Running {run}, after {reach} s"));
            var from=p.Position;Go(p,open,NoCar,default,false,2);double stop=(p.Position-from).Length;Require(p.Velocity.Length==0&&p.Speed<.01&&stop<3.6&&stop>1.5,"Stops within "+stop);
            // Back the way they came: turned, never sideways.
            double turn=0;for(int i=0;i<240;i++){Go(p,open,NoCar,East*-1,false,1/120.0);if(turn==0&&Math.Abs(Math.IEEERemainder(p.Heading-Math.PI,2*Math.PI))<.05)turn=i/120.0;if(p.Velocity.Length>.3&&TrafficVector.Dot(p.Velocity.Normalized,TrafficVector.FromAngle(p.Heading))<.9)Require(false,"Walks sideways");}
            Require(turn>.5&&turn<1.3,"Turns round in "+turn);
            // A wall: stopped in front, along it at an angle, never through, also when running.
            var boxes=new[]{new StaticBoxContact(new Vector3(5,0,-20),new Vector3(5.2f,3,20)),new StaticBoxContact(new Vector3(-.1f,0,3),new Vector3(.1f,6,3.2f)),new StaticBoxContact(new Vector3(-9,2.4f,-9),new Vector3(-6,3,9)),new StaticBoxContact(new Vector3(-20,0,-9),new Vector3(-15,.2f,9))};
            var w=new FootWorld(field:new SpatialObstacleField(boxes));p=new FootPlayer(default,0);Go(p,w,NoCar,East,true,4);
            Require(Math.Abs(p.Position.X-(5-FootPlayer.Radius))<.01&&p.Speed<.1,F($"Wall: stands at {p.Position.X}, legs {p.Speed}"));
            double z=p.Position.Z;Go(p,w,NoCar,(East+North).Normalized,true,2);Require(p.Position.X<5-FootPlayer.Radius+.01&&p.Position.Z-z>2,"Slides along the wall "+(p.Position.Z-z));
            p=new FootPlayer(new TrafficVector(.03,0),Math.PI*.5);Go(p,w,NoCar,North,false,8);Require(p.Position.Z>4&&Math.Abs(p.Position.X)>.05,F($"Round a post: {p.Position.X} {p.Position.Z}"));
            p=new FootPlayer(default,Math.PI);Go(p,w,NoCar,East*-1,true,8);Require(p.Position.X<-24,"Under a roof and over a step "+p.Position.X);
            // A rail that runs aslant blocks along itself, not in the whole square around it.
            var aslant=new FootWorld(boxes:new[]{StaticBoxContact.Turned(new Vector3(0,.5f,0),new Vector3(10,.5f,.1f),new Vector3(1,0,1))});
            Require(aslant.Free(new TrafficVector(3,-3))&&!aslant.Free(new TrafficVector(3,3))&&aslant.Sight(new Vector3(5,.6f,0),new Vector3(3,.6f,-3))==1&&aslant.Sight(new Vector3(3,.6f,-3),new Vector3(-3,.6f,3))<.5f,"Room and view beside a turned rail");
            // A post close to somebody may stand in the view, one right before the eye may not.
            var post=new FootWorld(boxes:new[]{new StaticBoxContact(new Vector3(-.1f,0,-.1f),new Vector3(.1f,4,.1f))});
            float beyond=post.Sight(new Vector3(0,1.5f,3),new Vector3(0,2,-.6f)),before=post.Sight(new Vector3(0,1.5f,.8f),new Vector3(0,2,-3));Require(beyond>.6f&&beyond<.85f&&before==1,F($"View past a post: {beyond} {before}"));
            var beside=new FootPlayer(new TrafficVector(3,-3),0);Go(beside,aslant,NoCar,(North+East*-1).Normalized,false,8);double gap=(beside.Position.X-beside.Position.Z)*Math.Sqrt(.5);
            Require(Math.Abs(gap-.1-FootPlayer.Radius)<.02,"Stands at the turned rail, "+gap);
            w.MinX=-10;Go(p,w,NoCar,East*-1,true,1);Require(p.Position.X==-10,"The map ends");
            Debug.Log(F($"VECTOR LAB FOOT WALK PASS | walk {walk:F2} m/s, run {run:F2} m/s after {reach:F2} s, stops in {stop:F2} m, turns round in {turn:F2} s"));
        }
        // Cars: solid, and dangerous when they move.
        public static void Body()
        {
            var w=new FootWorld();var car=CarAt(4,0);var p=new FootPlayer(default,0);Go(p,w,car,East,true,3);
            Require(Math.Abs(p.Position.X-(4-.96-FootPlayer.Radius))<.01&&p.Falls==0,"A standing car stops a runner at "+p.Position.X);
            // Turned cars too.
            p=new FootPlayer(default,0);car=CarAt(4,0,.6);Go(p,w,car,East,false,6);Require(!FootWorld.Touch(car,p.Position,FootPlayer.Radius-.02,out _,out _)&&p.Falls==0,"Never inside a turned car");
            var log=new System.Text.StringBuilder();
            foreach(double speed in new[]{.8,3,8,20})
            {
                p=new FootPlayer(default,0);var at=new TrafficVector(0,-8);double lying=0,up=-1,far=0;
                for(int i=0;i<120*20;i++)
                {
                    // Brakes after the blow.
                    double v=p.Falls>0?Math.Max(0,speed-7*Math.Max(0,i/120.0-(8-2.72)/speed)):i/120.0*speed>9?0:speed;at+=North*(v/120);
                    w.Gather(p.Position,CarAt(at.X,at.Z,v:North*v));p.Step(default,false,w);lying=Math.Max(lying,p.Lying);far=p.Position.Z;
                    if(p.Falls>0&&up<0&&p.State==FootPlayer.Doing.Upright)up=p.Since;
                }
                bool falls=speed>FootPlayer.KnockSpeed;Require(p.Falls==(falls?1:0)&&lying==(falls?1:0),F($"{speed} m/s: {p.Falls} falls, lying {lying}"));
                Require(p.State==FootPlayer.Doing.Upright&&p.Lying==0&&!FootWorld.Touch(w.Car,p.Position,.2,out _,out _),F($"{speed} m/s: stands again, beside the car"));log.Append(F($" {speed} m/s {far:F1} m"));
            }
            // How long it takes to be up again.
            p=new FootPlayer(default,0);p.Knock(East*3,4);double time=0;while(p.State!=FootPlayer.Doing.Upright){Go(p,w,NoCar,East,true,1/120.0);time+=1/120.0;Require(time<9,"Gets up");}
            Require(time>3&&time<5,"Up after "+time);
            // The side of a fast car sweeps them off, that of a slow one does not.
            foreach(double v in new[]{2.0,12})
            {p=new FootPlayer(new TrafficVector(1.2,0),0);w.Gather(p.Position,CarAt(0,0,v:North*v));p.Step(default,false,w);Require(p.Falls==(v>5?1:0),"Brushed at "+v);}
            Debug.Log(F($"VECTOR LAB FOOT BODY PASS | up again after {time:F1} s, thrown{log}"));
        }
        // Getting out and in.
        public static void Doors()
        {
            var w=new FootWorld();w.Gather(default,CarAt(0,0));Require(FootPlayer.TryLeave(w,out var p)&&p.Position.X<-1.2&&p.Position.X>-1.6&&w.Free(p.Position),"Out on the driver's side at "+(p?.Position.X));
            Require(p.CanEnter(w),"In again at once");Go(p,w,CarAt(0,0),East*-1,false,2);Require(!p.CanEnter(w),"Not from afar "+p.Position.X);
            p=new FootPlayer(new TrafficVector(1.5,0),0);Require(!p.CanEnter(w),"Not from the other side while the driver's door is free");
            w.Gather(default,CarAt(0,0,v:North*3));Require(!FootPlayer.TryLeave(w,out _),"Not while driving");
            p=new FootPlayer(new TrafficVector(-1.4,.2),0);Require(!p.CanEnter(w),"Not into a moving car");
            p.Knock(default,1);w.Gather(default,CarAt(0,0));Require(!p.CanEnter(w),"Not lying");
            // A wall on the left, then on both sides.
            StaticBoxContact Wall(float x)=>new StaticBoxContact(new Vector3(x-.1f,0,-9),new Vector3(x+.1f,3,9));
            w=new FootWorld(boxes:new[]{Wall(-1.2f)});w.Gather(default,CarAt(0,0));Require(FootPlayer.TryLeave(w,out p)&&p.Position.X>1.2&&p.CanEnter(w),"Out on the other side");
            w=new FootWorld(boxes:new[]{Wall(-1.2f),Wall(1.2f)});w.Gather(default,CarAt(0,0));Require(FootPlayer.TryLeave(w,out p)&&p.Position.Z<-2.4&&p.CanEnter(w),"Out behind and in again");
            w=new FootWorld(boxes:new[]{Wall(-1.2f),Wall(1.2f),new StaticBoxContact(new Vector3(-9,0,-3),new Vector3(9,3,-2.6f))});w.Gather(default,CarAt(0,0));Require(!FootPlayer.TryLeave(w,out _),"No room at all");
            // The camera: behind, before walls, and round again when left alone.
            var cam=new FootCamera();cam.Behind(0);w=new FootWorld();w.Gather(default,NoCar);cam.Step(.016f,Vector3.zero,0,0,(a,b)=>w.Sight(a,b),w.Ground);
            Require(cam.Eye.x<-2.5f&&cam.Eye.y>1.6f&&cam.Eye.y<2.8f,"Behind the walker "+cam.Eye);
            w=new FootWorld(boxes:new[]{new StaticBoxContact(new Vector3(-2,0,-9),new Vector3(-1.5f,5,9))});w.Gather(default,NoCar);cam.Step(.016f,Vector3.zero,0,0,(a,b)=>w.Sight(a,b),w.Ground);
            Require(cam.Eye.x>-1.5f,"In front of the wall "+cam.Eye);
            cam.Turn(90,0);for(int i=0;i<60;i++)cam.Step(.016f,Vector3.zero,0,1.4,(a,b)=>1,w.Ground);Require(Math.Abs(cam.Yaw-180)<1||Math.Abs(cam.Yaw+180)<1,"Stays where it was turned "+cam.Yaw);
            for(int i=0;i<500;i++)cam.Step(.016f,Vector3.zero,0,1.4,(a,b)=>1,w.Ground);Require(Math.Abs(cam.Yaw-90)<4,"Comes round behind "+cam.Yaw);
            cam.Turn(0,900);Require(cam.Pitch==FootCamera.Highest,"Not over the top");cam.Turn(0,-900);cam.Step(.016f,Vector3.zero,0,0,(a,b)=>1,w.Ground);Require(cam.Eye.y>=.2f,"Not under the ground");
            foreach(FootSound.Kind kind in Enum.GetValues(typeof(FootSound.Kind)))for(int v=0;v<FootSound.Steps;v++)
            {float most=0;foreach(float x in FootSound.Create(kind,v)){Require(!float.IsNaN(x),"Sound");most=Math.Max(most,Math.Abs(x));}Require(most>.05f&&most<1.2f,kind+" loudness "+most);}
            Debug.Log("VECTOR LAB FOOT DOORS PASS");
        }
        // Off the ground and down again, over low things but not over high ones; and the own eyes.
        public static void Jump()
        {
            var open=new FootWorld();var p=new FootPlayer(default,0);Go(p,open,NoCar,default,false,.5);Require(p.Jump()&&!p.Jump(),"One jump at a time");
            double top=0,air=0,dip=0;for(int i=0;i<240;i++){Go(p,open,NoCar,default,false,1/120.0);top=Math.Max(top,p.Lift);dip=Math.Max(dip,p.Dip);if(p.InAir)air+=1/120.0;Require(p.Lift>=0&&Math.Abs(p.Lift-p.LiftBefore)<.04,"No leaps in the height");}
            Require(top>.42&&top<.56&&air>.5&&air<.75&&p.Landings==1&&p.Lift==0&&p.Dip<.001&&dip>.05&&dip<.2&&p.Position.Length<1e-6,F($"Straight up: {top} m, {air} s, knees {dip}"));
            // Out of a run it carries on, and nobody turns round in the air.
            p=new FootPlayer(default,0);Go(p,open,NoCar,East,true,3);double x=p.Position.X;Require(p.Jump(),"Out of a run");while(!p.InAir)Go(p,open,NoCar,East,true,1/120.0);x=p.Position.X;while(p.InAir)Go(p,open,NoCar,East*-1,true,1/120.0);
            Require(p.Position.X-x>2&&p.Position.X-x<4.2&&p.Velocity.X>1.5,F($"Carries on: {p.Position.X-x} m, still {p.Velocity.X} m/s"));
            // A low wall is jumped, a high one not, and nobody ends up inside something.
            FootWorld Wall(float high,float deep=.2f)=>new FootWorld(boxes:new[]{new StaticBoxContact(new Vector3(6,0,-20),new Vector3(6+deep,high,20))});
            FootPlayer Over(FootWorld w){var q=new FootPlayer(default,0);while(q.Position.X<4.3)Go(q,w,NoCar,East,true,1/120.0);q.Jump();Go(q,w,NoCar,East,true,2);return q;}
            Require(Over(Wall(.6f)).Position.X>8,"Over a low wall");var held=Over(Wall(1.2f));Require(held.Position.X<=6-FootPlayer.Radius+.01,"Not over a high one: "+held.Position.X);var off=Over(Wall(.6f,3));Require(!off.InAir&&(off.Position.X<=6-FootPlayer.Radius+.01||off.Position.X>=9+FootPlayer.Radius-.01),"Not left inside: "+off.Position.X);
            // Onto a kerb: the height above the map does not jump.
            var kerb=new FootWorld((a,b)=>a>5?.15:0);p=new FootPlayer(default,0);while(p.Position.X<4)Go(p,kerb,NoCar,East,true,1/120.0);p.Jump();double was=0;bool flew=false;for(int i=0;i<200;i++){Go(p,kerb,NoCar,East,true,1/120.0);double now=p.Lift+(p.Position.X>5?.15:0);if(p.InAir&&flew)Require(Math.Abs(now-was)<.05,"Smooth over a kerb");flew=p.InAir;was=now;}Require(p.Landings==1,"Down on the kerb");
            // Knocked over in the air they still come down; hurt ones do not jump.
            p=new FootPlayer(default,0);p.Jump();Go(p,open,NoCar,default,false,.3);p.Knock(East*4,6);Go(p,open,NoCar,default,false,1);Require(p.Lift==0&&p.State==FootPlayer.Doing.Down&&!p.Jump(),"Falls");p=new FootPlayer(default,0){Lame=true};Require(!p.Jump(),"Lame");
            // Behind the own eyes: sideways and backwards without turning, slower than ahead; standing, the body comes after the eyes.
            double Pace(TrafficVector way,bool run){var q=new FootPlayer(default,0){Face=0};Go(q,open,NoCar,way,run,3);Require(Math.Abs(q.Heading)<.01&&TrafficVector.Dot(q.Velocity.Normalized,way)>.99,"Faces ahead");return q.Velocity.Length;}
            double ahead=Pace(East,false),side=Pace(North,false),back=Pace(East*-1,false);Require(Math.Abs(ahead-FootPlayer.Walk)<.02&&side<ahead*.8&&back<side&&back>1&&Pace(East,true)>5.7&&Pace(North,true)<2.4,F($"Ahead {ahead}, sideways {side}, back {back}"));
            p=new FootPlayer(default,0){Face=.6};Go(p,open,NoCar,default,false,2);Require(p.Heading==0,"A glance leaves the feet");p.Face=2;Go(p,open,NoCar,default,false,2);Require(Math.Abs(p.Heading-2)<.06&&p.Position.Length<1e-6,"Turns after the eyes "+p.Heading);
            var cam=new FootCamera();cam.Behind(0);cam.Next();cam.Next();Require(!cam.First,"Three distances first");cam.Next();Require(cam.First,"Then the eyes");
            cam.Turn(0,300);Require(cam.Pitch==FootCamera.Down,"Down to the feet");cam.Turn(0,-FootCamera.Down);cam.Step(.016f,Vector3.zero,0,0,null,open.Ground,new Vector3(.1f,1.6f,0));Require((cam.Eye-new Vector3(.1f,1.6f,0)).magnitude<1e-4f&&(cam.Look-cam.Eye-cam.Forward).magnitude<1e-4f,"In the head "+cam.Eye);
            cam.Next();cam.Step(.016f,Vector3.zero,0,0,null,open.Ground,new Vector3(.1f,1.6f,0));Require(!cam.First&&cam.Eye.x<-2,"Behind again "+cam.Eye);for(int i=0;i<12;i++)cam.Magnify(1);Require(cam.First,"With the wheel as well");cam.Magnify(-1);Require(!cam.First,"And out");
            Debug.Log("VECTOR LAB FOOT JUMP PASS");
        }
        // In the town: houses, parked cars, drivers who stop, and people who make way.
        public static void Town()
        {
            var terrain=SpatialTerrain.CreateCity();double Ground(double x,double z)=>terrain.Height(x,z,out _,out _);
            var life=new CityLife();var field=SpatialCityScenery.CreateField();var w=new FootWorld(Ground,field,null,life);
            life.Player.Position=new TrafficVector(4000,4000);var random=new System.Random(5);
            // Running about at random for ten minutes.
            var p=new FootPlayer(new TrafficVector(-9.5,-10),0);w.Gather(p.Position,NoCar);double walked=0;int falls=0,inside=0;var wish=East;
            for(int i=0;i<120*600;i++)
            {
                if(i%240==0)wish=TrafficVector.FromAngle(random.NextDouble()*6.283);
                w.Gather(p.Position,NoCar);p.Step(wish,i%960<480,w);walked+=(p.Position-p.Before).Length;if(i%3==0){life.OnFoot(p.Position,p.Velocity);life.Step();}
                if(p.State!=FootPlayer.Doing.Upright)continue;
                foreach(var b in w.Solids(p.Position,FootPlayer.Radius-.06,Ground(p.Position.X,p.Position.Z)))if(FootWorld.Touch(b,p.Position,FootPlayer.Radius-.06,out _,out _))inside++;
            }
            falls=p.Falls;Require(inside==0&&walked>400,F($"Never inside a wall: {inside}, {walked:F0} m, {falls} falls"));
            Require(Math.Abs(p.Position.X)<400&&Math.Abs(p.Position.Z)<400,"Stays in the town");
            Debug.Log(F($"VECTOR LAB FOOT TOWN PASS | {walked:F0} m at random with {falls} falls"));
        }
        // Drivers stop for the player on the road and go on afterwards; people walk round them.
        public static void Traffic()
        {
            var life=new CityLife();var w=new FootWorld(null,SpatialCityScenery.CreateField(),null,life);var random=new System.Random(5);
            life.Player.Position=new TrafficVector(4000,4000);for(int i=0;i<800;i++)life.Step();
            int stood=0,stopped=0,passed=0,went=0,hit=0;double closest=99;string where="";var used=new HashSet<CityLife.Car>();
            for(int tries=0;tries<1200&&stood<8;tries++)
            {
                life.Step();CityLife.Car chosen=null;TrafficVector at=default;
                foreach(var car in life.Cars)
                {
                    if(car.Loose||car.Parked||car.Body.Speed<8||used.Contains(car))continue;var lane=life.World.Network.Lanes[car.Body.Lane];// Somebody out of nowhere: far enough for the time a driver needs to notice them.
                    double s=car.Body.LaneDistance+Math.Max(36,car.Body.Speed*.9+car.Body.Speed*car.Body.Speed/14+5);
                    if(lane.IsConnector||s>lane.Length-14)continue;at=lane.PointAt(s);bool clear=true;foreach(var other in life.Cars)if(other!=car&&(other.Body.Position-at).Length<30&&!other.Parked)clear=false;
                    if(clear){chosen=car;break;}
                }
                if(chosen==null)continue;used.Add(chosen);stood++;var p=new FootPlayer(at,0);double slowest=99,fastest=0,aside=99;int first=chosen.Body.Lane;bool over=false;
                for(int i=0;i<120*9;i++)
                {
                    w.Gather(p.Position,NoCar);p.Step(default,false,w);if(i%3!=0)continue;life.OnFoot(p.Position,p.Velocity);life.Step();
                    slowest=Math.Min(slowest,chosen.Body.Speed);over|=chosen.Body.Lane!=first;
                    var off=p.Position-chosen.Body.Position;var ahead=TrafficVector.FromAngle(chosen.Body.Heading);if(Math.Abs(TrafficVector.Dot(off,ahead))<chosen.Body.Length*.5+1)aside=Math.Min(aside,Math.Abs(TrafficVector.Dot(off,ahead.Left)));closest=Math.Min(closest,(chosen.Body.Position-p.Position).Length-chosen.Body.Length*.5);
                }
                // On a road with two lanes each way they may also change over and pass well clear.
                if(slowest<.4)stopped++;else if(over&&aside>2.3&&aside<99)passed++;else where+=F($" {at.X:F0}/{at.Z:F0} {slowest:F1} m/s, {aside:F2} m beside");if(p.Falls>0)hit++;
                life.OffFoot();for(int i=0;i<40*12;i++){life.Step();fastest=Math.Max(fastest,chosen.Body.Speed);}if(fastest>3)went++;
            }
            Require(stood>=6&&stopped>=4&&stopped+passed==stood&&hit==0&&went>=stood-1&&closest>-.2,F($"Drivers stop: {stood} places, {stopped} stopped, {passed} passed in the other lane{where}, {hit} hit, {went} went on, closest {closest:F2}"));
            // People walk round somebody who stands on the pavement.
            int met=0;double near=9;string how="";
            for(int round=0;round<40&&met<6;round++)
            {
                CityLife.Person who=null;foreach(var q in life.People)if(q.Doing==CityLife.Doing.Walk&&q.Velocity.Length>1&&q.Path.Count>0&&(q.Path[0].P-q.Position).Length>12){who=q;if(random.Next(4)==0)break;}
                if(who==null){life.Step();continue;}
                var way=who.Velocity.Normalized;var stand=who.Position+way*5;if(!w.Free(stand))continue;met++;
                // Past the player at some time: where they went may lie round the corner, and some come back.
                double past=-9;for(int i=0;i<40*14;i++){life.OnFoot(stand,default);life.Step();past=Math.Max(past,TrafficVector.Dot(who.Position-stand,way));double d=(who.Position-stand).Length;if(d<near){near=d;how=F($" {who.Doing} seat {who.Seat:F1} at {who.Position.X:F1} {who.Position.Z:F1} pushed {who.Pushed:F1} path {who.Path.Count} pace {who.Pace:F1} v {who.Velocity.Length:F1} at {stand.X:F1} {stand.Z:F1}");}}
                Require(past>2||(who.Position-stand).Length>3,F($"Walks on past the player, {past:F1} m beyond and {(who.Position-stand).Length:F1} m from them"));
            }
            Require(met>=3&&near>.3,F($"Makes way: {met}, {near:F2} m{how}"));
            // Nothing vanishes in front of the walker, and the drive without anybody on foot is the old one.
            var a=new CityLife();var b2=new CityLife();for(int i=0;i<2000;i++){a.Step();b2.Step();b2.OffFoot();}
            for(int i=0;i<a.Cars.Count;i++)Require((a.Cars[i].Body.Position-b2.Cars[i].Body.Position).Length==0,"Same town");
            Debug.Log(F($"VECTOR LAB FOOT TRAFFIC PASS | drivers stopped at {stopped} of {stood} places and passed in the other lane at {passed}, closest {closest:F2} m, people pass at {near:F2} m"));
        }
        // Feet on flat ground, slopes and kerbs; the car held or rolling on a hill.
        public static void Hill()
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));var local=new TownPeople.Turn[TownPeople.Bones];var log=new System.Text.StringBuilder();
            foreach(var who in all.People)
            {
                var pose=new FootPose(all,who);float floor=who.Joints[(int)TownPeople.Bone.LeftToe].y;
                void Toes(double stride,double speed,out Vector3 l,out Vector3 r){pose.Pose(stride,speed,1,0,local,out var pelvis);pose.Feet(local,pelvis,out l,out r);}
                foreach(double speed in new[]{1.45,2.2,3,4})
                {
                    double low=9,slip=0,jump=0;int down=0,air=0;Toes(-1/128.0,speed,out var pl,out _);
                    for(int i=0;i<128;i++)
                    {
                        double c=FootPose.Cycle(speed);Toes(i/128.0,speed,out var l,out var r);low=Math.Min(low,Math.Min(l.y,r.y)-floor);jump=Math.Max(jump,(l-pl).magnitude*128/c);
                        if(l.y-floor<.02&&pl.y-floor<.02){down++;slip+=Math.Abs((pl.z-l.z)*128/c-1);}if(Math.Min(l.y,r.y)-floor>.03)air++;pl=l;
                    }
                    slip/=Math.Max(1,down);if(who==all.People[10])log.Append(F($" {speed} m/s: slip {slip*100:F0} %, lowest {low*100:F1} cm, ground {down/1.28:F0} %, air {air/1.28:F0} %, cycle {FootPose.Cycle(speed):F2} m;"));
                    Require(low>-.07&&jump<5,F($"{who.Name} at {speed}: lowest {low}, fastest foot {jump}"));if(speed==4)Require(slip<.15&&down>22&&air>15,F($"{who.Name} runs: slip {slip}, ground {down}, air {air}"));
                }
            }
            // Standing on a slope and at a kerb both feet reach the ground.
            var man=all.People[10];var stancePose=new FootPose(all,man);float sole=man.Joints[(int)TownPeople.Bone.LeftToe].y;double worst=0;
            foreach(double heading in new[]{0,.8,1.6,3.1,4.4})foreach(int kind in new[]{0,1})
            {
                double G(double x,double z)=>kind==0?x*.2:x>.06?0:.14;
                var stance=new FootStance(stancePose);stancePose.Pose(0,0,0,0,local,out var pelvis);stance.Stand(0,0,heading,0,0,.016f,G,local,ref pelvis);stancePose.Feet(local,pelvis,out var l,out var r);
                foreach(var foot in new[]{l,r})
                {double x=foot.x*Math.Sin(heading)+foot.z*Math.Cos(heading),z=-foot.x*Math.Cos(heading)+foot.z*Math.Sin(heading),gap=stance.Body+foot.y-sole-G(x,z);if(kind==0||Math.Abs(x-.06)>.15)worst=Math.Max(worst,Math.Abs(gap));}
            }
            Require(worst<.035,"Feet reach the ground, off by "+worst);
            Debug.Log(F($"VECTOR LAB FOOT HILL PASS |{log} feet off by {worst*100:F1} cm on slopes"));
        }
        // The car left on a slope.
        public static void Parking()
        {
            // Left on a slope: rolls without a brake, stays with P or the parking brake.
            var moved=new double[3];double hill=0;
            System.Threading.Tasks.Parallel.For(0,3,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=3},way=>
            {
                var terrain=SpatialTerrain.CreateMeadow();var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Meadow).CreateRoad(),experimentalAbs:true,experimentalTcs:true,experimentalHillHold:true,experimentalCamberTraction:true,experimentalLoadSensitivity:true,experimentalTireRelaxation:true,experimentalTireCondition:true,experimentalLowSpeedTraction:true,experimentalLowSpeedBrakeCoupling:true,experimentalMechanicalParking:true,car:CarSpec.Gourami);s.RoadHandling=true;
                double steep=0;int t=0;for(;t<120*60;t++)
                {
                    double y=terrain.Height(s.Center.x,s.Center.z,out double dx,out double dz);steep=Math.Abs(dx*s.Heading.x+dz*s.Heading.z);
                    if(t>240&&steep>.055)break;s.Step(new RefinedSpatialDrivingSession.Input(gas:s.ForwardSpeed<7));
                }
                for(int i=0;i<480;i++)s.Step(new RefinedSpatialDrivingSession.Input(brake:true));
                if(way==1)s.Powertrain.Select(RefinedDrivingPowertrain.GearLever.Park,s.ForwardSpeed);else s.Powertrain.Select(RefinedDrivingPowertrain.GearLever.Neutral,s.ForwardSpeed);
                var from=s.Center;for(int i=0;i<960;i++)s.Step(new RefinedSpatialDrivingSession.Input(parkingBrake:way==2));moved[way]=(s.Center-from).magnitude;if(way==0)hill=steep;
            });
            Require(moved[0]>1&&moved[1]<.15&&moved[2]<.15,F($"On a slope of {hill:P0}: neutral {moved[0]:F2} m, P {moved[1]:F3} m, parking brake {moved[2]:F3} m"));
            Debug.Log(F($"VECTOR LAB FOOT PARKING PASS | slope {hill:P0}, car rolls {moved[0]:F1} m in 8 s, held {moved[1]*100:F1} / {moved[2]*100:F1} cm"));
        }
    }
}
