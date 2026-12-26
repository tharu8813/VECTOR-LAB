using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The game skips faces too far to touch and the projection part of the
    // energy ledger. Neither may move the car by a single bit.
    public static class SpatialCrashCostChecks
    {
        public static void Run()
        {
            foreach(var wall in new[]{new StaticBoxContact(new Vector3(-5,0,30),new Vector3(5,2,31)),
                new StaticBoxContact(new Vector3(-.2f,0,24),new Vector3(.2f,2,24.4f)),
                new StaticBoxContact(new Vector3(.3f,0,30),new Vector3(5,2,31))})
            {
                RefinedSpatialDrivingSession Make(bool fast)
                {
                    var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,
                        experimentalAbs:true,experimentalTcs:true,obstacles:new[]{wall});
                    Require(s.Rig.Solver.CullFaceContacts&&s.Rig.Solver.TrackProjectionEnergy,"Defaults");
                    s.Rig.Solver.CullFaceContacts=fast;s.Rig.Solver.TrackProjectionEnergy=!fast;return s;
                }
                var a=Make(true);var b=Make(false);long worstFast=0,worstFull=0;int hit=-1;
                for(int t=0;t<1400&&(hit<0||t<hit+480);t++)
                {
                    long fast=a.Rig.Solver.DiscreteFaceBoundsRejected,full=b.Rig.Solver.DiscreteFaceBoundsRejected;
                    // Full gas to the wall, then reverse out of it.
                    var input=new RefinedSpatialDrivingSession.Input(hit<0||t<hit+60?1f:0f,hit>=0&&t>=hit+90?1f:0f,0f,.05f*(t/60%3-1));
                    a.Step(input);b.Step(input);
                    if(hit<0&&a.Rig.Solver.BoxContactImpulseCount>0)hit=t;
                    worstFast=Math.Max(worstFast,a.Rig.Solver.DiscreteFaceBoundsRejected-fast);
                    worstFull=Math.Max(worstFull,b.Rig.Solver.DiscreteFaceBoundsRejected-full);
                    for(int i=0;i<a.Rig.Solver.NodeCount;i++)
                        Require(Same(a.Rig.Solver.Position(i),b.Rig.Solver.Position(i))&&Same(a.Rig.Solver.Velocity(i),b.Rig.Solver.Velocity(i)),
                            FormattableString.Invariant($"Node {i} at tick {t}, hit {hit}"));
                }
                Require(hit>0&&a.Rig.Solver.FaceContactImpulseCount>0&&
                    a.Rig.Solver.FaceContactImpulseCount==b.Rig.Solver.FaceContactImpulseCount,"Face contacts happened and agree");
                Require(worstFast*4<worstFull,FormattableString.Invariant($"Far faces tested {worstFast} against {worstFull}"));
                bool refused=false;try{a.Rig.Solver.EnergyBalanceResidual();}catch(InvalidOperationException){refused=true;}
                Require(refused,"No balance without the projection part");
                Debug.Log(FormattableString.Invariant($"VECTOR LAB CRASH COST PASS | same to the bit, hit at {hit}, far faces in the worst tick {worstFull} to {worstFast}, lists {a.Rig.Solver.NearFaceBuilds}"));
            }
        }
        private static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Crash cost check failed: "+what);}
    }
}
