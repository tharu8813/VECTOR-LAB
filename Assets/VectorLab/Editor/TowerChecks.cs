using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;
using VectorLab.Game.Traffic;

namespace VectorLab
{
    // The tower on the hill from the inside: one walks in, goes up with the lift, reaches everything there is and cannot fall out.
    public static class TowerChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Tower: "+what);}
        public static void Run(){SpatialCity.Use(SpatialCity.Plan.Seoul);try{Bounds();Ride();Reach();Carried();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}Require(!SpatialCityTower.Here,"Only on the hill");}
        private static FootWorld World(Func<double> level)
        {
            return new FootWorld((x,z)=>SpatialCity.Height(x,level(),z,out _,out _),SpatialCityScenery.CreateField(),null,new CityLife(0,0,parked:false));
        }
        // Whoever is drawn in the cabin stays on its floor, up and down, however uneven the frames come.
        private static void Carried()
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));var who=all.People[10];var pose=new FootPose(all,who);var local=new TownPeople.Turn[TownPeople.Bones];double worst=0,top=0;
            foreach(int seed in new[]{1,2})
            {
                var stance=new FootStance(pose);var lift=new TowerLift();var random=new System.Random(seed);double was=0;float dt=1/60f;void Frame(int n)
                {
                    for(int i=0;i<n;i++)
                    {
                        dt=.008f+.05f*(float)random.NextDouble();lift.Step(dt,false);double now=lift.Rise;stance.Carry((float)(now-was));was=now;pose.Pose(0,0,i*dt,0,local,out var pelvis);
                        stance.Stand(0,0,0,0,0,dt,(x,z)=>now,local,ref pelvis);if(i>30||now>1)worst=Math.Max(worst,Math.Abs(stance.Body-now));top=Math.Max(top,now);
                    }
                }
                Frame(60);lift.Press(1);Frame(1500);Require(lift.Here==1,"It has come up");lift.Press(0);Frame(1500);Require(lift.Here==0,"It has come down");
            }
            Require(top>50&&worst<.01,F($"The body leaves the floor of the cabin by {worst*100:F1} cm on the way to {top:F0} m"));Debug.Log(F($"VECTOR LAB LIFT CARRY PASS | {worst*1000:F1} mm off the floor at most over {top:F0} m"));
        }
        // On foot one may be there at all.
        private static void Bounds(){var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City);Require(track.Contains(SpatialCityTower.At(0,14))&&track.Contains(SpatialCityTower.At(0,-40)),"Within the map");}
        private static void Ride()
        {
            double y=SpatialCityTower.Top.y;var world=World(()=>y);var from=SpatialCityTower.At(0,-19);var me=new FootPlayer(new TrafficVector(from.x,from.z),Math.Atan2(SpatialCityTower.Into.z,SpatialCityTower.Into.x));var lift=SpatialCityTower.Lift;double jump=0;
            void Tick(float a,float b,bool still=false)
            {
                lift.Step(1/120.0,false);var goal=SpatialCityTower.At(a,b);var gap=new TrafficVector(goal.x,goal.z)-me.Position;me.Step(still?default:gap*(1/Math.Max(.6,gap.Length)),false,world);double now=world.Ground(me.Position.X,me.Position.Z);jump=Math.Max(jump,Math.Abs(now-y));y=now;
            }
            float Far(float a,float b){SpatialCityTower.Local(me.Position.X,me.Position.Z,out float x,out float z);return (float)Math.Sqrt((x-a)*(x-a)+(z-b)*(z-b));}
            void Go(float a,float b,double seconds,string what){int n=(int)(seconds*120);while(Far(a,b)>.25f&&n-->0)Tick(a,b);SpatialCityTower.Local(me.Position.X,me.Position.Z,out float x,out float z);Require(Far(a,b)<=.25f,what+F($": stands at {x:F2}, {z:F2}, height {y-SpatialCityTower.Top.y:F2}"));}
            Go(0,-3,20,"In through the door to the lift");Require(SpatialCityTower.Of(me.Position.X,y,me.Position.Z)==SpatialCityTower.Place.Lobby&&Math.Abs(y-SpatialCityTower.Top.y-SpatialCityTower.Low)<.01,"Stands in the hall");
            // The doors are shut before anybody calls it.
            for(int i=0;i<240;i++)Tick(0,0);Require(Far(0,0)>1.7f,"Shut doors hold");lift.Press(0);Go(0,.2f,8,"Into the cabin");lift.Press(1);int t=0;double most=0;while(!lift.Moves&&t++<1200)Tick(0,0,true);Require(lift.Moves&&lift.Door<=0,"Sets off with its doors shut");
            while(lift.Moves&&t++<120*60){Tick(0,t%600<300?-3:3);most=Math.Max(most,Math.Abs(lift.Speed));Require(Far(0,0)<1.75f&&Math.Abs(y-SpatialCityTower.Top.y-SpatialCityTower.Low-lift.Rise)<.06&&(!lift.Moves||lift.Door<=0),"Stays in the cabin and goes along");}
            Require(lift.Here==1&&most>4.5&&t<120*34,"Comes to the top in time: "+t/120);while(!lift.Passes)Tick(0,0,true);Go(0,-4,9,"Out on the deck");Require(Math.Abs(y-SpatialCityTower.Top.y-SpatialCityTower.High)<.01,"On the deck");
            // All round against the windows: nobody falls out.
            for(int k=0;k<48;k++){double a=k*Math.PI/24;float x=(float)Math.Sin(a)*14,z=-(float)Math.Cos(a)*14;for(int i=0;i<200;i++)Tick(x,z);Require(Far(0,0)<SpatialCityTower.Fence&&Math.Abs(y-SpatialCityTower.Top.y-SpatialCityTower.High)<.01,F($"Held by the rail at {k}: {Far(0,0):F2}"));}
            Require(jump<.09,F($"The floor never jumps: {jump:F3}"));
            var eye=SpatialCityTower.At(0,-9,SpatialCityTower.High+1.5f);Require(world.Sight(eye,SpatialCityTower.At(0,-14,SpatialCityTower.High+1.5f))<.8f&&world.Sight(eye,SpatialCityTower.At(0,-6,SpatialCityTower.High+1.5f))>=1,"The view stays inside");
            Debug.Log(F($"VECTOR LAB TOWER RIDE PASS | up in {t/120.0:F0} s at {most:F1} m/s, steps of {jump*100:F1} cm"));
        }
        // From the door of the lift one gets to every seat, telescope and counter.
        private static void Reach()
        {
            string all="";foreach(bool deck in new[]{false,true})
            {
                double y=SpatialCityTower.Top.y+(deck?SpatialCityTower.High:SpatialCityTower.Low);var world=World(()=>y);const float g=.2f;const int n=130;var open=new bool[n*n];var seen=new bool[n*n];
                for(int i=0;i<n;i++)for(int k=0;k<n;k++){float a=(i-n/2)*g,b=(k-n/2)*g;if(a*a+b*b>12*12)continue;var p=SpatialCityTower.At(a,b);open[i+k*n]=world.Free(new TrafficVector(p.x,p.z));}
                var queue=new Queue<int>();int start=n/2+(n/2-15)*n;Require(open[start],"Room before the lift, deck "+deck);seen[start]=true;queue.Enqueue(start);while(queue.Count>0){int c=queue.Dequeue(),i=c%n,k=c/n;foreach(var (u,v) in new[]{(1,0),(-1,0),(0,1),(0,-1)}){int q=i+u,w=k+v;if(q<0||w<0||q>=n||w>=n)continue;int e=q+w*n;if(!open[e]||seen[e])continue;seen[e]=true;queue.Enqueue(e);}}
                int things=0,scopes=0;foreach(var t in SpatialCityTower.Things)
                {
                    if(Math.Abs(t.At.y-y)>1||t.Taken||t.What!=ShopRooms.Use.Seat&&t.What!=ShopRooms.Use.Telescope&&t.What!=ShopRooms.Use.Staff)continue;SpatialCityTower.Local(t.At.x,t.At.z,out float a,out float b);float least=9;
                    for(int c=0;c<n*n;c++)if(seen[c]){float x=(c%n-n/2)*g-a,z=(c/n-n/2)*g-b;least=Math.Min(least,(float)Math.Sqrt(x*x+z*z));}
                    Require(least<(t.What==ShopRooms.Use.Staff?2.2f:.95f),F($"{t.What} {t.Arg} at {a:F1}, {b:F1} on the deck {deck} can be reached: {least:F2} m"));things++;if(t.What==ShopRooms.Use.Telescope)scopes++;
                }
                bool outside=false;for(int c=0;c<n*n;c++)if(seen[c]){float x=(c%n-n/2)*g,z=(c/n-n/2)*g;if(x*x+z*z>11.6f*11.6f)outside=true;}
                Require(outside!=deck&&things>8&&(!deck||scopes==ShopRooms.Telescopes),F($"Deck {deck}: {things} things, {scopes} telescopes, a way out {outside}"));all+=F($" {(deck?"deck":"hall")} {things} things;");
            }
            SpatialCityScenery.CreateMeshes();
            var life=new CityLife(0,16,seed:7);
            life.PopulateStaff();
            int towerStaff=0;
            foreach(var p in life.StaffAgents)
            {
                if(p.Staff!=null&&p.Staff.Role==CityLife.StaffRole.TowerStaff&&SpatialCityTower.Near((float)p.Position.X,(float)p.Position.Z))
                    towerStaff++;
            }
            Require(towerStaff>0,"Tower staff registered as persistent CityLife.Person agents: "+towerStaff);
            Debug.Log("VECTOR LAB TOWER PASS |"+all+" tower staff agents "+towerStaff);
        }
    }
}
