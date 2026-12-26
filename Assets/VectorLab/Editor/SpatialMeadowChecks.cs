using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    public static class SpatialMeadowChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Meadow: "+message);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static string Geometry()
        {
            var random=new System.Random(7);double steep=0,low=0,high=0,worst=0;const double e=1e-5;
            var terrain=SpatialTerrain.CreateMeadow();
            for(int i=0;i<200000;i++)
            {
                double x=(random.NextDouble()*2-1)*SpatialMeadow.HalfSize,z=(random.NextDouble()*2-1)*SpatialMeadow.HalfSize;
                if(i%2==0){x*=.16;z*=.16;}
                if(i%5==0)x=SpatialMeadow.RoadX(z,out _)+(random.NextDouble()*2-1)*12;
                double y=SpatialMeadow.Height(x,z,out double dx,out double dz);
                low=Math.Min(low,y);high=Math.Max(high,y);steep=Math.Max(steep,Math.Sqrt(dx*dx+dz*dz));
                double nx=(SpatialMeadow.Height(x+e,z,out _,out _)-SpatialMeadow.Height(x-e,z,out _,out _))/(2*e);
                double nz=(SpatialMeadow.Height(x,z+e,out _,out _)-SpatialMeadow.Height(x,z-e,out _,out _))/(2*e);
                Require(Math.Abs(nx-dx)<1e-4&&Math.Abs(nz-dz)<1e-4,F($"Slope at {x},{z}: {dx}/{nx} {dz}/{nz}"));
                // The bound that lets body parts skip the ground test.
                double a=random.NextDouble()*2*Math.PI,d=random.NextDouble()*4,ox=d*Math.Cos(a),oz=d*Math.Sin(a);
                Require(terrain.TryLocalPlane(x,z,4,out double py,out double px,out double pz,out double curvature),"Local plane");
                double gap=SpatialMeadow.Height(x+ox,z+oz,out _,out _)-(py+px*ox+pz*oz);
                if(d>.05)worst=Math.Max(worst,2*Math.Abs(gap)/(d*d));
                Require(gap<=.5*curvature*d*d+1e-9,F($"Curvature bound at {x},{z}: {2*gap/(d*d)}"));
            }
            Require(steep<SpatialMeadow.MaxSlope&&high-low>6,F($"Hills {low}..{high} slope {steep}"));
            Require(SpatialMeadow.Height(5,8,out _,out _)==0&&SpatialMeadow.Grip(0,10)==SpatialMeadow.RoadGrip&&SpatialMeadow.Grip(20,10)==SpatialMeadow.GrassGrip,"Start area");
            // Drawn ground against the driven ground, between mesh points too.
            float error=0;var tile=SpatialDrivingRoadPreset.CreateMeadowTile(1,2);
            for(int t=0;t<tile.High.Length;t+=3)
            {
                var m=(tile.Vertices[tile.High[t]]+tile.Vertices[tile.High[t+1]]+tile.Vertices[tile.High[t+2]])/3;
                error=Math.Max(error,Math.Abs(m.y-(float)SpatialMeadow.Height(m.x,m.z,out _,out _)));
            }
            Require(error<.04f,"Drawn ground error "+error);
            var right=SpatialDrivingRoadPreset.CreateMeadowTile(2,2);
            for(int i=0;i<=50;i++)Require(tile.Vertices[i*51+50].Equals(right.Vertices[i*51]),"Tiles meet");
            return F($"hills {low:F1} to {high:F1} m, slope {steep:P0}, curvature {worst:F3}, drawn within {error*100:F1} cm");
        }
        private static string Drive(bool advanced,bool grass,float speed,float endZ)
        {
            var road=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Meadow).CreateRoad();
            var s=advanced?SpatialBenchmarkPlan.CreateAdvancedSession(road:road):
                new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:road,breakable:true,experimentalAbs:true,experimentalTcs:true);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;
            int t=0,air=0;double residual=0,off=0,high=0;float top=0;var clock=Stopwatch.StartNew();
            while(s.Center.z<endZ)
            {
                Require(t++<120*90,"Reaches "+endZ+", at "+s.Center);
                float target=grass?25:(float)SpatialMeadow.RoadX(s.Center.z+8,out _);
                double error=Math.Atan2(target-s.Center.x,grass?40:8)-Math.Atan2(s.Heading.x,s.Heading.z);
                var before=s.Rig.Momentum();
                var x=s.Step(new RefinedSpatialDrivingSession.Input(gas:s.ForwardSpeed<speed,steer:(float)Math.Max(-1,Math.Min(1,6*error))));
                residual=Math.Max(residual,(s.Rig.Momentum()-before-x.GroundImpulse-x.GravityImpulse-x.TireImpulse-x.BodyContactImpulse-s.LastAirImpulse).magnitude);
                double ground=SpatialMeadow.Height(s.Center.x,s.Center.z,out _,out _);high=Math.Max(high,Math.Abs(ground));
                Require(s.Center.y-ground>.1&&s.Center.y-ground<1.2,F($"Car stays on the ground at {s.Center} {ground}"));
                if(x.MeanLoads.Front+x.MeanLoads.Rear<1)air++;
                top=Math.Max(top,s.ForwardSpeed);off=Math.Max(off,Math.Abs(s.Center.x-SpatialMeadow.RoadX(s.Center.z,out _)));
            }
            double ms=clock.Elapsed.TotalMilliseconds/t;
            Require(residual<.3,"Momentum balance "+residual);
            Require(s.Rig.DetachedWheelCount==0&&s.Rig.BrokenGuideCount==0&&s.Rig.Attitude().Up.y>.9f,"Car intact");
            Require(grass||off<SpatialMeadow.RoadHalfWidth,"Stays on the dirt road "+off);
            Require(s.Rig.Solver.Origin.z>=128,"Origin follows on hills");
            // Stop and hold on the slope.
            for(int i=0;i<720;i++)s.Step(new RefinedSpatialDrivingSession.Input(brake:true));
            Require(Math.Abs(s.ForwardSpeed)<.3f,"Holds on the hill "+s.ForwardSpeed);
            return F($"{(advanced?"advanced":"default")} {(grass?"grass":"road")} top {top*3.6:F0} km/h, off road centre {off:F1} m, height {high:F1} m, air {air} ticks, {ms:F1} ms");
        }
        public static void Run()
        {
            var o=new string[4];
            Parallel.Invoke(()=>o[0]=Geometry(),()=>o[1]=Drive(false,false,15,400),()=>o[2]=Drive(true,false,15,400),()=>o[3]=Drive(false,true,20,400));
            Debug.Log("VECTOR LAB SPATIAL MEADOW PASS | "+string.Join(" | ",o));
        }
    }
}
