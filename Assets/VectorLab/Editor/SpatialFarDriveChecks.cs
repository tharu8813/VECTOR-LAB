using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Maps reach further than 1 km from the origin. The contact shortcuts
    // must stay both active and safe there: skipping a face that touches is a
    // missed contact, falling back to exact geometry costs ten times the tick.
    internal static class SpatialFarDriveChecks
    {
        private static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        private static void Bounds()
        {
            var random=new System.Random(20261224);
            float R(double lo,double hi)=>(float)(lo+(hi-lo)*random.NextDouble());
            Vector3 Offset(double size)=>new Vector3(R(-size,size),R(-size,size),R(-size,size));
            float edge=NodeFaceContact.CoordinateLimit-2;
            int rejected=0,near=0;double closest=double.PositiveInfinity;
            for(int i=0;i<400000;i++)
            {
                var origin=new Vector3(R(-edge,edge),R(0,3),(i&1)==0?edge:-edge);
                Vector3 a=origin+Offset(.4),b=origin+Offset(.4),c=origin+Offset(.4);
                if(Vector3.Cross(b-a,c-a).magnitude<.01f)continue;
                float radius=R(.04,.16);
                // Straight out from the outermost corner, where a wrong
                // rejection would show first.
                float gap=radius+R(0,.006);int side=i%6;
                var axis=side<2?Vector3.right:side<4?Vector3.up:Vector3.forward;if(side%2==1)axis=-axis;
                float da=Vector3.Dot(a-origin,axis),db=Vector3.Dot(b-origin,axis),dc=Vector3.Dot(c-origin,axis);
                var p=(da>=db&&da>=dc?a:db>=dc?b:c)+axis*gap;
                if(!NodeFaceContact.RejectDiscreteBounds(p,a,b,c,radius))continue;
                rejected++;
                double margin=NodeFaceContact.ClosestGeometry(p,a,b,c).Distance-radius;
                Require(margin>0,"A touching face was skipped "+margin);
                if(margin<.003)near++;
                closest=Math.Min(closest,margin);
            }
            Require(rejected>100000&&near>1000,"Far bounds coverage "+rejected+" "+near);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "VECTOR LAB FAR BOUNDS PASS | {0} m | rejected {1} | near {2} | smallest clearance {3:F3} mm",
                NodeFaceContact.CoordinateLimit,rejected,near,closest*1000));
        }
        public static void Run()
        {
            Bounds();
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,
                experimentalAbs:true,experimentalTcs:true);
            var gas=new RefinedSpatialDrivingSession.Input(gas:true);var solver=s.Rig.Solver;
            long queries=0;double residual=0;int ticks=0,far=0;
            while(s.Center.z<1060)
            {
                Require(ticks++<120*70,"Reach 1060 m");
                bool beyond=s.Center.z>1005;
                long count=solver.DiscreteFaceGeometryQueries;var before=s.Rig.Momentum();
                var x=s.Step(gas);
                residual=Math.Max(residual,(s.Rig.Momentum()-before-x.GroundImpulse-x.GravityImpulse-x.TireImpulse-x.BodyContactImpulse).magnitude);
                Require(s.Center.y>.2f&&s.Center.y<1,"Body height "+s.Center.y);
                if(beyond){far++;queries+=solver.DiscreteFaceGeometryQueries-count;}
            }
            // Parts that really are close still need the exact test (a few
            // thousand per tick); without the shortcuts it is 280,000.
            Require(far>200&&queries<20000L*far,"Exact face tests beyond 1 km: "+queries+" in "+far+" ticks");
            Require(residual<.2&&s.ForwardSpeed>17&&s.Rig.BrokenGuideCount==0,"Drives normally beyond 1 km "+residual);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "VECTOR LAB SPATIAL FAR DRIVE PASS | {0:F0} m | exact face tests {1} in {2} far ticks | residual {3:F4} Ns",
                s.Center.z,queries,far,residual));
        }
    }
}
