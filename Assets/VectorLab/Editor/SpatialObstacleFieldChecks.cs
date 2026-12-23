using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    public static class SpatialObstacleFieldChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Obstacle field: "+message);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static double Distance(StaticBoxContact b,double x,double z)
        {
            double dx=Math.Max(0,Math.Max(b.Min.x-x,x-b.Max.x)),dz=Math.Max(0,Math.Max(b.Min.z-z,z-b.Max.z));
            return Math.Sqrt(dx*dx+dz*dz);
        }
        // Lookup against a plain scan, and the layout itself.
        private static string Layout()
        {
            var field=SpatialMeadowScenery.CreateField();var items=SpatialMeadowScenery.Items;
            int rocks=0,most=0;var ids=new int[SpatialObstacleField.Slots];var random=new System.Random(3);
            foreach(var item in items)
            {
                if(item.Rock)rocks++;
                Require(Math.Abs(item.X-SpatialMeadow.RoadX(item.Z,out _))>=SpatialMeadowScenery.RoadClearance-.01,"Road is clear");
                Require(item.X*item.X+item.Z*item.Z>=24.9f*24.9f,"Start is clear");
                // The solid box must reach the ground at every corner.
                foreach(float a in new[]{-1f,1f})foreach(float b in new[]{-1f,1f})
                    Require(SpatialMeadow.Height(item.X+a*item.Half,item.Z+b*item.Half,out _,out _)>item.Ground-.6f,"No gap under the base");
            }
            for(int t=0;t<20000;t++)
            {
                double x,z;
                if(t<items.Count){x=items[t].X+1;z=items[t].Z+1;}
                else {x=(random.NextDouble()*2-1)*SpatialMeadow.HalfSize;z=(random.NextDouble()*2-1)*SpatialMeadow.HalfSize;}
                var near=new List<double>();
                for(int i=0;i<field.Count;i++){double d=Distance(field.Box(i),x,z);if(d<=SpatialObstacleField.Reach)near.Add(d);}
                near.Sort();most=Math.Max(most,near.Count);
                int count=field.Select(x,z,SpatialObstacleField.Reach,ids);
                Require(count==Math.Min(near.Count,ids.Length),"Lookup count");
                for(int i=0;i<count;i++)Require(Distance(field.Box(ids[i]),x,z)==near[i],"Nearest first");
            }
            Require(most<=SpatialObstacleField.Slots,"Slots cover the densest spot "+most);
            // Fewer slots than boxes: the nearest ones win.
            var row=new StaticBoxContact[12];
            for(int i=0;i<row.Length;i++)row[i]=new StaticBoxContact(new Vector3(5-.4f*i,0,0),new Vector3(5.2f-.4f*i,1,1));
            Require(new SpatialObstacleField(row).Select(0,.5,6,ids)==ids.Length,"Full slots");
            for(int i=0;i<ids.Length;i++)for(int k=0;k<row.Length;k++)
                Require(Array.IndexOf(ids,k)>=0||Distance(row[k],0,.5)>=Distance(row[ids[i]],0,.5),"Nearest kept");
            int triangles=0;
            for(int z=-5;z<5;z++)for(int x=-5;x<5;x++)foreach(SpatialMeadowScenery.Part part in Enum.GetValues(typeof(SpatialMeadowScenery.Part)))
                triangles+=SpatialMeadowScenery.CreateTile(x,z,part).High.Length/3;
            Require(triangles>items.Count*8,"Drawn items");
            return F($"{items.Count-rocks} trees, {rocks} rocks, at most {most} near, {triangles} triangles");
        }
        private static RefinedSpatialDrivingSession Session(RefinedSpatialRoad road,StaticBoxContact[] fixedBoxes,SpatialObstacleField field)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:road,breakable:true,
                experimentalAbs:true,experimentalTcs:true,obstacles:fixedBoxes,obstacleField:field);
            return s;
        }
        // One pole among hundreds must hit exactly like a lone fixed pole, also after a reset.
        private static string Pole()
        {
            var pole=new StaticBoxContact(new Vector3(-.15f,-.6f,25),new Vector3(.15f,3,25.3f));
            var boxes=new List<StaticBoxContact>();
            for(int i=0;i<300;i++){float x=-60+i%20*6,z=60+i/20*6;boxes.Add(new StaticBoxContact(new Vector3(x,0,z),new Vector3(x+1,1,z+1)));}
            boxes.Insert(150,pole);
            var a=Session(null,new[]{pole},null);var b=Session(null,null,new SpatialObstacleField(boxes.ToArray()));
            float top=0;int near=0;
            for(int run=0;run<2;run++)
            {
                for(int t=0;t<600;t++)
                {
                    var input=new RefinedSpatialDrivingSession.Input(gas:true);
                    a.Step(input);b.Step(input);top=Math.Max(top,a.ForwardSpeed);near=Math.Max(near,b.NearObstacleCount);
                    for(int i=0;i<a.Rig.Solver.NodeCount;i++)
                        Require(a.Rig.Solver.Position(i).Equals(b.Rig.Solver.Position(i)),"Same as a fixed pole, run "+run+" tick "+t+" node "+i);
                }
                Require(near==1&&a.Center.z<25.3f&&top>5,"Pole stops the car at "+a.Center.z+" from "+top);
                a.Reset();b.Reset();Require(b.NearObstacleCount==0,"Reset clears the slots");
            }
            return F($"pole hit from {top:F1} m/s identical twice");
        }
        // Drive across the grass into a real tree.
        private static string Tree()
        {
            var target=default(SpatialMeadowScenery.Item);float best=float.PositiveInfinity;
            foreach(var item in SpatialMeadowScenery.Items)
            {
                if(item.Rock||item.Z<45||Math.Abs(item.X)>item.Z*.4f||item.Z>=best)continue;
                bool blocked=false;
                foreach(var other in SpatialMeadowScenery.Items)
                {
                    if(other.X==item.X&&other.Z==item.Z||other.Z<0||other.Z>item.Z+3)continue;
                    blocked|=Math.Abs(other.X-item.X*other.Z/item.Z)<5;
                }
                if(!blocked){best=item.Z;target=item;}
            }
            Require(!float.IsInfinity(best),"A tree to hit");
            var s=Session(new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Meadow).CreateRoad(),null,SpatialMeadowScenery.CreateField());
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;
            float speed=0,before=0,rebound=0;int hit=-1;double closest=double.PositiveInfinity;
            for(int t=0;t<120*30&&(hit<0||t<hit+240);t++)
            {
                double error=Math.Atan2(target.X-s.Center.x,target.Z-s.Center.z)-Math.Atan2(s.Heading.x,s.Heading.z);
                var x=s.Step(new RefinedSpatialDrivingSession.Input(gas:hit<0&&s.ForwardSpeed<12,steer:hit<0?(float)Math.Max(-1,Math.Min(1,4*error)):0));
                Require(x.MeanLoads.Front>=0,"Finite state");
                if(hit<0&&before-s.ForwardSpeed>.3f){hit=t;speed=before;}
                before=s.ForwardSpeed;rebound=Math.Min(rebound,s.ForwardSpeed);
                closest=Math.Min(closest,Math.Sqrt((s.Center.x-target.X)*(s.Center.x-target.X)+(s.Center.z-target.Z)*(s.Center.z-target.Z)));
            }
            // The whole trunk stays outside the cabin and the car ends up on the side it came from.
            double line=Math.Sqrt(target.X*target.X+target.Z*target.Z),passed=(s.Center.x*target.X+s.Center.z*target.Z)/line-line;
            // The body springs back too much (about .35 to .45 of the impact speed, also on a
            // fixed pole); .5 only keeps that from getting worse.
            Require(hit>0&&speed>8&&closest>.8&&passed<-.8&&-rebound<.5f*speed,F($"Tree stops the car: tick {hit}, from {speed}, rebound {rebound}, closest {closest} m, past it {passed} m"));
            return F($"tree at {target.X:F0},{target.Z:F0} hit from {speed:F1} m/s, closest {closest:F1} m, rebound {-rebound:F1} m/s");
        }
        public static void Run()
        {
            var o=new string[3];
            Parallel.Invoke(()=>o[0]=Layout(),()=>o[1]=Pole(),()=>o[2]=Tree());
            Debug.Log("VECTOR LAB OBSTACLE FIELD PASS | "+string.Join(" | ",o));
        }
    }
}
