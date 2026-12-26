using System;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    public static class SpatialCrashReboundChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Crash rebound: "+message);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static RefinedSpatialDrivingSession Session(StaticBoxContact box,RefinedSpatialRoad road,bool yielding)=>
            new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:road,breakable:true,experimentalAbs:true,
                experimentalTcs:true,obstacles:box==null?null:new[]{box},yieldingStructure:yielding);
        // Rebound speed over impact speed of the whole car, .5 s after contact.
        private static float Crash(float speed,float? pole,bool yielding=true)
        {
            float z=Math.Max(60,.45f*speed*speed);
            var box=pole.HasValue?new StaticBoxContact(new Vector3(pole.Value-.2f,-.6f,z),new Vector3(pole.Value+.2f,3,z+.4f)):
                new StaticBoxContact(new Vector3(-3,0,z),new Vector3(3,2,z+1));
            var s=Session(box,null,yielding);s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;
            float Along()=>s.Rig.Momentum().z/s.Rig.TotalMass;
            float impact=0,rebound=0;bool touched=false;
            for(int t=0;t<4000&&!touched;t++)
            {
                impact=Along();var x=s.Step(new RefinedSpatialDrivingSession.Input(gas:s.ForwardSpeed<speed));
                touched=(x.ObstacleBodyImpulse+x.ObstacleHubImpulse).sqrMagnitude>0;
            }
            Require(touched&&impact>speed-.5f,"Obstacle reached at "+impact);
            for(int t=0;t<60;t++){s.Step(default);rebound=Math.Min(rebound,Along());}
            return -rebound/impact;
        }
        // Thrown at a pole faster than the car drives. The elastic structure
        // sheds faster parts and used to stop on the contact travel bound.
        private static long Extreme(float speed,float pole,bool yielding)
        {
            var s=Session(new StaticBoxContact(new Vector3(pole-.2f,-.6f,20),new Vector3(pole+.2f,3,20.4f)),null,yielding);var solver=s.Rig.Solver;
            for(int t=0;t<60;t++)s.Step(default);
            for(int i=0;i<solver.NodeCount;i++)solver.ApplyImpulse(i,Vector3.forward*speed*s.Rig.Model.Node(i).Mass);
            for(int i=0;i<4;i++)s.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,Vector3.forward*speed*RefinedSpatialSuspension.WheelMass);
            for(int t=0;t<150;t++)s.Step(default);
            Require(s.Rig.Momentum().z/s.Rig.TotalMass<.5f*speed,"Extreme crash is stopped");
            long splits=solver.TravelSplitSubsteps;s.Reset();
            Require(solver.TravelSplitSubsteps==0,"Reset clears the split");return splits;
        }
        // Launch, ramps, hard steering and braking must not bend the structure.
        private static string Drive()
        {
            var s=Session(null,new RefinedDrivingTrack(RefinedDrivingTrack.Mode.CrashArea).CreateRoad(),true);
            var solver=s.Rig.Solver;var rest=new float[solver.BeamCount];int watched=0;
            for(int i=0;i<rest.Length;i++)rest[i]=solver.RestLength(i);
            for(int t=0;t<1500;t++)s.Step(new RefinedSpatialDrivingSession.Input(gas:t<800,brake:t>=1100,steer:t>900&&t<1100?1:0));
            for(int i=0;i<rest.Length;i++)
            {
                if(s.Rig.Model.Beam(i).PlasticRate!=RefinedFrontChassis.StructurePlasticRate)continue;
                watched++;Require(!solver.IsBroken(i)&&solver.RestLength(i)==rest[i],"Driving bent beam "+i);
            }
            Require(watched>50,"Structure beams "+watched);
            for(int i=0;i<s.Rig.Model.BendCount;i++)Require(solver.FoldAngle(i)==0,"Driving folded joint "+i);
            return watched+" structure beams stay straight while driving";
        }
        private static string Collapsed()
        {
            Vector3 a=Vector3.zero,b=new Vector3(1,0,0),c=new Vector3(.4f,0,0),p=new Vector3(.7f,.3f,0);bool stopped=false;
            try{NodeFaceContact.ClosestGeometry(p,a,b,c);}catch(InvalidOperationException){stopped=true;}
            var flat=NodeFaceContact.ClosestGeometry(p,a,b,c,true);var point=NodeFaceContact.ClosestGeometry(p,a,a,a,true);
            Require(stopped&&Math.Abs(flat.Distance-.3f)<1e-6f&&(flat.Normal-Vector3.up).magnitude<1e-5f&&
                Math.Abs(flat.Weights.x+flat.Weights.y+flat.Weights.z-1)<1e-6f,"Flat triangle counts as its edges");
            Require(Math.Abs(point.Distance-p.magnitude)<1e-6f,"Point triangle");
            c=new Vector3(.4f,.8f,0);
            var x=NodeFaceContact.ClosestGeometry(p,a,b,c);var y=NodeFaceContact.ClosestGeometry(p,a,b,c,true);
            Require(x.Point.Equals(y.Point)&&x.Weights.Equals(y.Weights)&&x.Distance==y.Distance,"Ordinary triangles unchanged");
            var strict=new PlasticCrushElement(1e6,1e4,1e4,.1,1e5,.2);var open=new PlasticCrushElement(1e6,1e4,1e4,.1,1e5,.2);
            strict.SetCompression(.2);open.SetCompression(.2,true);Require(strict.Force==open.Force,"Same crush within the stroke");
            stopped=false;try{strict.SetCompression(.25);}catch(ArgumentOutOfRangeException){stopped=true;}
            double force=open.Force,work=open.AbsorbedWork;open.SetCompression(.25,true);
            Require(stopped&&open.Force>force&&open.AbsorbedWork>work,"Crush keeps hardening past the stroke");
            return "collapsed faces and long crush handled";
        }
        public static void Run()
        {
            // At 30 m/s and more a centered pole used to stop it on an overlong rail crush.
            // The poles at -.1 m used to stop the simulation on a crushed panel.
            var cases=new (float Speed,float? Pole)[]{(5,null),(8,null),(12,null),(16,null),(8,.05f),(12,.05f),(12,-.1f),(17,-.1f),(20,-.1f),(14,.5f),(30,.05f),(35,.05f)};
            var r=new float[cases.Length];float old=0;string drive=null;var split=new long[3];
            Parallel.For(0,cases.Length+5,i=>
            {
                if(i<cases.Length)r[i]=Crash(cases[i].Speed,cases[i].Pole);
                else if(i==cases.Length)old=Crash(12,.05f,false);
                else if(i==cases.Length+1)drive=Drive();
                else split[i-cases.Length-2]=i==cases.Length+2?Extreme(45,.2f,false):i==cases.Length+3?Extreme(45,.2f,true):Extreme(60,-.35f,true);
            });
            var text="";
            for(int i=0;i<r.Length;i++)
            {
                string name=(cases[i].Pole.HasValue?F($"pole {cases[i].Pole.Value} m"):"wall")+F($" {cases[i].Speed} m/s {r[i]:P0}");
                // Slow hits are the bounciest, as with real cars (.2 to .3 at 5 m/s). The stiffer front gives back a little more.
                Require(r[i]>=0&&r[i]<(cases[i].Speed>8?.27f:cases[i].Speed>5?.38f:.42f),name);text+=" | "+name;
            }
            Require(split[0]>0,"Substeps split at the travel bound");
            Require(old>r[5]*2,"Yielding structure absorbs the crash "+old);
            Debug.Log("VECTOR LAB CRASH REBOUND PASS | "+Collapsed()+" | "+drive+F($" | elastic structure {old:P0} | 45 and 60 m/s survive, split substeps {split[0]}/{split[1]}/{split[2]}")+text);
        }
    }
}
