using System;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Map ground: ramps, grip areas and driving over them.
    public static class SpatialTerrainChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Terrain: "+message);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static RefinedSpatialDrivingSession Create(SpatialTerrain terrain,bool advanced=false)
        {
            var road=terrain==null?null:new RefinedSpatialRoad(terrain);
            return advanced?SpatialBenchmarkPlan.CreateAdvancedSession(road:road):
                new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:road,breakable:true,
                    experimentalAbs:true,experimentalTcs:true);
        }
        private static void Geometry()
        {
            var area=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.CrashArea);var terrain=area.Terrain;
            Require(terrain.RampCount==3,"Crash area ramps");
            const double e=1e-5;
            for(int r=0;r<terrain.RampCount;r++)
            {
                var ramp=terrain.RampAt(r);double peak=0;
                Require(area.Contains(new Vector3((float)ramp.MinX,0,(float)ramp.MinZ))&&area.Contains(new Vector3((float)ramp.MaxX,0,(float)ramp.MaxZ)),"Ramp on the pad");
                foreach(var box in area.Obstacles)
                    Require(box.Max.x<ramp.MinX||box.Min.x>ramp.MaxX||box.Max.z<ramp.MinZ||box.Min.z>ramp.MaxZ,"Ramp clear of obstacles");
                for(double x=ramp.MinX-.5;x<=ramp.MaxX+.5;x+=.13)
                for(double z=ramp.MinZ-.5;z<=ramp.MaxZ+.5;z+=.17)
                {
                    double y=terrain.Height(x,z,out double dx,out double dz);peak=Math.Max(peak,y);
                    double nx=(terrain.Height(x+e,z,out _,out _)-terrain.Height(x-e,z,out _,out _))/(2*e);
                    double nz=(terrain.Height(x,z+e,out _,out _)-terrain.Height(x,z-e,out _,out _))/(2*e);
                    Require(y>=-1e-12&&y<=ramp.Height+1e-9&&Math.Abs(nx-dx)<2e-4&&Math.Abs(nz-dz)<2e-4,F($"Slope at {x},{z}: {dx}/{nx} {dz}/{nz}"));
                }
                Require(Math.Abs(peak-ramp.Height)<.01,"Ramp height "+peak);
            }
            // Contact is a surface point, no farther than the one straight below.
            var road=new RefinedSpatialRoad(terrain);
            for(int i=0;i<4000;i++)
            {
                var p=new Vector3(15+i%100*.2f,0,38+i/100*.9f);var below=road.At(p);
                p.y=below.Point.y+.33f;var c=road.ContactAt(p);
                Require((p-c.Point).magnitude<=.3301f&&Math.Abs(road.At(c.Point).Point.y-c.Point.y)<1e-4f,"Nearest point at "+p);
                // The same place seen from a moved origin.
                var origin=new Vector3(128,0,-256);var moved=road.ContactAt(p-origin,origin);
                Require((moved.Point+origin-c.Point).magnitude<1e-4f&&(moved.Normal-c.Normal).magnitude<1e-4f&&moved.Grip==c.Grip,"Moved origin at "+p);
            }
            var runway=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad();
            Require(runway.GripAt(new Vector3(0,0,1500))==1&&runway.GripAt(new Vector3(69,0,1500))==1&&runway.GripAt(new Vector3(45,0,1000))==1&&
                runway.GripAt(new Vector3(45,0,1500))==SpatialTerrain.GrassGrip&&runway.GripAt(new Vector3(-40,0,-20))==SpatialTerrain.GrassGrip&&runway.GripAt(new Vector3(-40,0,100))==1,"Runway grip areas");
        }
        private struct Ride{public float Peak,Air,Speed,Side,EndZ;public int AirTicks;public double Residual;}
        // Drive straight at a held speed over the ramp, then stop.
        private static Ride Over(RefinedSpatialDrivingSession s,float speed,float endZ,float limitSeconds,double rampStart)
        {
            var ride=new Ride();int t=0;bool past=false;
            while(!past||s.ForwardSpeed>.5f)
            {
                Require(t++<120*limitSeconds,"Ride finishes at "+s.Center+" "+s.ForwardSpeed);
                past|=s.Center.z>endZ;
                var before=s.Rig.Momentum();
                float error=(float)Math.Atan2(s.Heading.x,s.Heading.z)*57.3f+s.Center.x*2;
                var x=s.Step(new RefinedSpatialDrivingSession.Input(gas:!past&&s.ForwardSpeed<speed,brake:past,steer:Math.Max(-1,Math.Min(1,-error*.08f))));
                ride.Residual=Math.Max(ride.Residual,(s.Rig.Momentum()-before-x.GroundImpulse-x.GravityImpulse-x.TireImpulse-x.BodyContactImpulse-
                    s.LastAirImpulse).magnitude);
                if(s.Center.z>rampStart-3&&!past)ride.Speed=Math.Max(ride.Speed,s.ForwardSpeed);
                ride.Peak=Math.Max(ride.Peak,s.Center.y);ride.Side=Math.Max(ride.Side,Math.Abs(s.Center.x));
                if(x.MeanLoads.Front+x.MeanLoads.Rear<1)ride.AirTicks++;
            }
            ride.EndZ=s.Center.z;
            Require(s.Rig.Attitude().Up.y>.95f&&s.Center.y<.6f,"Back on its wheels");
            Require(s.Rig.DetachedWheelCount==0,"Wheels stay on");
            Require(ride.Residual<.3,"Momentum balance "+ride.Residual);
            return ride;
        }
        private static int Broken(RefinedSpatialDrivingSession s)
        {int n=0;for(int i=0;i<s.Rig.Solver.BeamCount;i++)if(s.Rig.Solver.IsBroken(i))n++;return n;}
        private static string Jump(bool advanced)
        {
            var s=Create(new SpatialTerrain(new[]{new SpatialTerrain.Ramp(0,2.5,40,1.2,10,2,2)}),advanced);
            var r=Over(s,12,75,40,40);
            Require(r.Peak>1.4f&&r.AirTicks>=12&&r.Side<1.5f,F($"Jump peak {r.Peak} air {r.AirTicks} side {r.Side}"));
            // It must still drive.
            var from=s.Center;for(int i=0;i<480;i++)s.Step(new RefinedSpatialDrivingSession.Input(gas:true));
            Require((s.Center-from).magnitude>10&&s.ForwardSpeed>6,"Drives on after the jump "+s.ForwardSpeed);
            return F($"{(advanced?"advanced":"default")} jump at {r.Speed:F1} m/s peak {r.Peak:F2} m, {r.AirTicks/120f:F2} s in the air, {Broken(s)} beams and {s.Rig.BrokenGuideCount} links broken");
        }
        private static string Bridge()
        {
            var s=Create(new SpatialTerrain(new[]{new SpatialTerrain.Ramp(0,2.5,20,1.2,12,10,12)}));
            var r=Over(s,5,62,40,20);
            Require(r.Peak>1.45f&&r.Peak<1.7f&&r.AirTicks==0&&r.Side<.5f&&s.Rig.BrokenGuideCount==0,F($"Bridge peak {r.Peak} air {r.AirTicks} side {r.Side}"));
            return F($"bridge peak {r.Peak:F2} m");
        }
        // Left wheels on the ramp: the body leans and comes back.
        private static string Tilt()
        {
            var s=Create(new SpatialTerrain(new[]{new SpatialTerrain.Ramp(-.72,.6,20,.8,8,4,8)}));
            float lean=0;int t=0;
            while(s.Center.z<48)
            {
                Require(t++<120*30,"Tilt ramp finishes "+s.Center);
                float error=(float)Math.Atan2(s.Heading.x,s.Heading.z)*57.3f+s.Center.x*4;
                s.Step(new RefinedSpatialDrivingSession.Input(gas:s.ForwardSpeed<5,steer:Math.Max(-1,Math.Min(1,-error*.1f))));
                lean=Math.Max(lean,(float)(Math.Acos(Math.Min(1,s.Rig.Attitude().Up.y))*180/Math.PI));
            }
            for(int i=0;i<240;i++)s.Step(new RefinedSpatialDrivingSession.Input(brake:true));
            Require(lean>12&&lean<40&&s.Rig.Attitude().Up.y>.99f&&s.Rig.DetachedWheelCount==0,"One-sided ramp lean "+lean);
            return F($"tilt {lean:F0} deg");
        }
        private static float Stop(SpatialTerrain terrain)
        {
            var s=Create(terrain);int t=0;while(s.ForwardSpeed<14){Require(t++<120*30,"Reach 14 m/s");s.Step(new RefinedSpatialDrivingSession.Input(gas:true));}
            var from=s.Center;while(s.ForwardSpeed>.5f){Require(t++<120*60,"Stop");s.Step(new RefinedSpatialDrivingSession.Input(brake:true));}
            return (s.Center-from).magnitude;
        }
        private static string Grass()
        {
            float pad=0,paved=0,grass=0;
            Parallel.Invoke(()=>pad=Stop(null),()=>paved=Stop(new SpatialTerrain()),()=>grass=Stop(new SpatialTerrain(paved:new[]{new SpatialTerrain.Area(9000,9001,0,1)})));
            Require(Math.Abs(paved/pad-1)<.03f,"Flat terrain matches the pad "+paved+" / "+pad);
            Require(grass/paved>1.4f&&grass/paved<2.6f,"Grass stops longer "+grass+" / "+paved);
            return F($"stop from 14 m/s {paved:F1} m asphalt, {grass:F1} m grass");
        }
        // A ramp beyond two origin steps behaves like terrain at the start.
        private static string Far()
        {
            var s=Create(new SpatialTerrain(new[]{new SpatialTerrain.Ramp(0,2.5,300,1.2,12,10,12)}));
            var r=Over(s,8,345,80,300);
            Require(s.Rig.Solver.Origin.z>=256&&r.Peak>1.4f&&r.Peak<1.8f&&r.Side<1,F($"Far ramp peak {r.Peak} side {r.Side} origin {s.Rig.Solver.Origin.z}"));
            return F($"same bridge at 300 m peak {r.Peak:F2} m");
        }
        public static void Run()
        {
            Geometry();var o=new string[6];
            Parallel.Invoke(()=>o[0]=Jump(false),()=>o[1]=Jump(true),()=>o[2]=Bridge(),()=>o[3]=Tilt(),()=>o[4]=Grass(),()=>o[5]=Far());
            Debug.Log("VECTOR LAB SPATIAL TERRAIN PASS | "+string.Join(" | ",o));
        }
    }
}
