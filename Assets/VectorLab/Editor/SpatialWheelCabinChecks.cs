using System;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // A crash may push the wheels back against the cabin, never into it.
    public static class SpatialWheelCabinChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Wheel cabin: "+message);}
        private static RefinedSpatialDrivingSession Create(StaticBoxContact[] boxes=null)=>
            new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,
                experimentalAbs:true,experimentalTcs:true,obstacles:boxes){Rig={HubsBend=true,SteadyBody=true}};
        // Deepest overlap of any wheel with the cabin now, in metres.
        private static float Overlap(RefinedSpatialDrivingSession s)
        {
            float deepest=0;
            for(int i=0;i<4;i++)deepest=Math.Max(deepest,-s.Rig.WheelCabinClearance((RefinedSuspensionSupport.Corner)i));
            return deepest;
        }
        private static string Crash(float speed,bool pole)
        {
            var box=pole?new StaticBoxContact(new Vector3(.45f,0,30),new Vector3(.89f,2,30.44f)):
                new StaticBoxContact(new Vector3(-5,0,38),new Vector3(5,2,39));
            var s=Create(new[]{box});int ticks=0;bool touched=false;
            while(!touched)
            {
                Require(ticks++<120*30,"Reach the obstacle");
                var x=s.Step(new RefinedSpatialDrivingSession.Input(gas:s.ForwardSpeed<speed));
                touched=(x.ObstacleBodyImpulse+x.ObstacleHubImpulse).sqrMagnitude>0;
            }
            float late=0;
            for(int t=0;t<240;t++)
            {
                s.Step(new RefinedSpatialDrivingSession.Input(reverse:t>=120));
                if(t>=60)late=Math.Max(late,Overlap(s));
            }
            string text=FormattableString.Invariant($"{(pole?"pole":"wall")} {speed} m/s: overlap {late*100:F1} cm, {s.Rig.WheelCabinHits} hits, {s.Rig.BrokenGuideCount} guides broken, {s.Rig.DetachedWheelCount} wheels off");
            Require(late<.05f,text);
            if(!pole&&speed<=11)Require(s.Rig.BrokenGuideCount==0,"Moderate crash keeps the wheels "+text);
            return text;
        }
        private static string Drive()
        {
            var s=Create();float least=float.PositiveInfinity;
            for(int t=0;t<1500;t++)
            {
                s.Step(new RefinedSpatialDrivingSession.Input(gas:t<600||t>=900,brake:t>=600&&t<900,steer:t%240<120?1:-1));
                for(int i=0;i<4;i++)least=Math.Min(least,s.Rig.WheelCabinClearance((RefinedSuspensionSupport.Corner)i));
            }
            Require(s.Rig.WheelCabinHits==0&&least>.05f,"Driving never touches the cabin "+least);
            return FormattableString.Invariant($"driving gap {least*100:F0} cm");
        }
        // One contact: equal and opposite, inelastic, and no way through.
        private static string Single()
        {
            var solver=Create().Rig.Solver;var hub=new Vector3(.8f,.6f,0);var velocity=new Vector3(-6,0,0);
            var before=solver.Momentum()+velocity*40;
            var r=SpatialWheelCabinContact.Resolve(solver,hub,velocity,40,Vector3.right,.33f,1/480f);
            Require(r.Clearance<0&&r.Impulse.x>0&&(solver.Momentum()+r.Velocity*40-before).magnitude<1e-3f,"Momentum "+(solver.Momentum()+r.Velocity*40-before));
            Require(r.Position.x>hub.x&&r.Position.x-hub.x<=SpatialWheelCabinContact.PushSpeed/480+1e-6f,"Gentle push");
            var again=SpatialWheelCabinContact.Resolve(solver,hub,r.Velocity,40,Vector3.right,.33f,1/480f);
            Require(again.Impulse.magnitude<1e-2f*r.Impulse.magnitude,"No bounce "+again.Impulse);
            var inside=SpatialWheelCabinContact.Resolve(solver,new Vector3(-.5f,.6f,.1f),Vector3.zero,40,Vector3.right,.33f,1/480f);
            Require(inside.Position.x<-.5f&&Math.Abs(inside.Position.y-.6f)<.01f,"A wheel inside leaves sideways");
            var free=SpatialWheelCabinContact.Resolve(solver,new Vector3(2,.6f,0),velocity,40,Vector3.right,.33f,1/480f);
            Require(free.Clearance>0&&free.Velocity==velocity&&free.Position.x==2,"A free wheel is untouched");
            return "one contact keeps momentum";
        }
        public static void Run()
        {
            var r=new string[7];
            Parallel.Invoke(()=>r[0]=Single(),()=>r[1]=Drive(),()=>r[2]=Crash(8,false),()=>r[3]=Crash(11,false),
                ()=>r[4]=Crash(13,false),()=>r[5]=Crash(16,false),()=>r[6]=Crash(12,true));
            Debug.Log("VECTOR LAB WHEEL CABIN PASS | "+string.Join(" | ",r));
        }
    }
}
