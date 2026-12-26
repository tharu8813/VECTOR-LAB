using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    public static class SpatialRunwaySceneryChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Runway scenery: "+message);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        public static void Run()
        {
            var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway);int solid=0;
            foreach(var p in SpatialRunwayScenery.Pieces)
            {
                Require(p.Max.x>p.Min.x&&p.Max.y>p.Min.y&&p.Max.z>p.Min.z&&p.Min.x>-track.BoundHalfWidth&&p.Max.x<track.BoundHalfWidth&&
                    p.Min.z>track.BoundMinZ&&p.Max.z<track.BoundMaxZ,"Inside the map "+p.Min);
                if(!p.Solid)continue;
                solid++;
                foreach(var strip in track.Strips)
                {
                    if(strip.Grass)continue;
                    Vector3 lo=strip.Center-strip.Size*.5f,hi=strip.Center+strip.Size*.5f;
                    Require(p.Min.x>=hi.x||p.Max.x<=lo.x||p.Min.z>=hi.z||p.Max.z<=lo.z,"Pavement is clear at "+p.Min);
                }
            }
            foreach(SpatialRunwayScenery.Part part in Enum.GetValues(typeof(SpatialRunwayScenery.Part)))
            {
                var mesh=SpatialRunwayScenery.CreateMesh(part);Require(mesh.High.Length>0,"Drawn "+part);
                for(int t=0;t<mesh.High.Length;t+=3)
                {
                    Vector3 a=mesh.Vertices[mesh.High[t]],b=mesh.Vertices[mesh.High[t+1]],c=mesh.Vertices[mesh.High[t+2]];
                    Require(Vector3.Dot(Vector3.Cross(b-a,c-a).normalized,mesh.Normals[mesh.High[t]])>.99f,"Faces point outward");
                }
                Require(mesh.Normals[0].y>.99f,"Tops point up");
            }
            Require(SpatialRunwayScenery.FloodLights.Length==9,"Flood lights");
            foreach(var lamp in SpatialRunwayScenery.FloodLights)
            {
                foreach(var p in SpatialRunwayScenery.Pieces)
                    Require(!p.Solid||lamp.Position.x<=p.Min.x||lamp.Position.x>=p.Max.x||lamp.Position.y<=p.Min.y||lamp.Position.y>=p.Max.y||lamp.Position.z<=p.Min.z||lamp.Position.z>=p.Max.z,"Lamp outside the walls");
                Require(lamp.Direction.y<0&&lamp.Direction.x*lamp.Position.x<0,"Lamp shines at the pavement");
            }
            // Never brake: past 160 km/h into the barrier at the far end.
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:track.CreateRoad(),breakable:true,experimentalAbs:true,
                experimentalTcs:true,obstacleField:SpatialRunwayScenery.CreateField());
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;float top=0;int ticks=0;
            while(s.Center.z<SpatialRunwayScenery.EndBarrierZ-8)
            {
                Require(ticks++<120*110,"Reach the barrier, at "+s.Center);
                float error=(float)(Math.Atan2(-s.Center.x,30)-Math.Atan2(s.Heading.x,s.Heading.z));
                s.Step(new RefinedSpatialDrivingSession.Input(gas:true,steer:Mathf.Clamp(2*error,-1,1)));top=Math.Max(top,s.ForwardSpeed);
            }
            Require(top>45&&s.NearObstacleCount<=1&&s.Rig.DetachedWheelCount==0,"Arrives intact at "+top);
            float far=0;
            for(int i=0;i<240;i++){s.Step(default);far=Math.Max(far,s.Center.z);}
            Require(far<SpatialRunwayScenery.EndBarrierZ&&Math.Abs(s.ForwardSpeed)<.3f*top,"Barrier stops the car at "+far+" speed "+s.ForwardSpeed);
            int broken=0;for(int i=0;i<s.Rig.Solver.BeamCount;i++)if(s.Rig.Solver.IsBroken(i))broken++;
            Debug.Log("VECTOR LAB RUNWAY SCENERY PASS | "+F($"{solid} solid parts clear of the pavement | barrier hit at {top*3.6:F0} km/h, center stops at {SpatialRunwayScenery.EndBarrierZ-far:F1} m before it, broken beams {broken}, split substeps {s.Rig.Solver.TravelSplitSubsteps}"));
        }
    }
}
