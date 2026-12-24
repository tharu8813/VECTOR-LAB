using System;
using System.Globalization;
using System.Threading.Tasks;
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
        private static RefinedSpatialDrivingSession Create(bool recenter=true,StaticBoxContact[] boxes=null)=>
            new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,
                experimentalAbs:true,experimentalTcs:true,obstacles:boxes){RecenterOrigin=recenter};
        // Full throttle with the wheel released. The car keeps its
        // line and the contact shortcuts work, also with a fixed origin where
        // coordinates are large.
        private static string Straight(bool recenter)
        {
            var s=Create(recenter);
            var gas=new RefinedSpatialDrivingSession.Input(gas:true);var solver=s.Rig.Solver;
            long queries=0;double residual=0;int ticks=0,far=0;float side=0,jump=0;var last=s.Center;
            while(s.Center.z<1060)
            {
                Require(ticks++<120*70,"Reach 1060 m");
                bool beyond=s.Center.z>1005;
                long count=solver.DiscreteFaceGeometryQueries;var before=s.Rig.Momentum();
                var x=s.Step(gas);
                residual=Math.Max(residual,(s.Rig.Momentum()-before-x.GroundImpulse-x.GravityImpulse-x.TireImpulse-x.BodyContactImpulse).magnitude);
                Require(s.Center.y>.2f&&s.Center.y<1,"Body height "+s.Center.y);
                side=Math.Max(side,Math.Abs(s.Center.x));jump=Math.Max(jump,(s.Center-last).magnitude);last=s.Center;
                if(beyond){far++;queries+=solver.DiscreteFaceGeometryQueries-count;}
            }
            // Parts that really are close still need the exact test (a few
            // thousand per tick); without the shortcuts it is 280,000.
            Require(far>200&&queries<20000L*far,"Exact face tests beyond 1 km: "+queries+" in "+far+" ticks");
            Require(residual<.2&&s.ForwardSpeed>17&&s.Rig.BrokenGuideCount==0,"Drives normally beyond 1 km "+residual);
            Require(jump<.2f,"World position stays continuous "+jump);
            Require(side<1,"Straight line with the wheel released "+side);
            if(recenter)
            {
                Require(solver.Origin.z>=896&&Math.Abs(solver.LocalPosition(14).z)<200,"Origin follows the car");
                s.Reset();
                Require(solver.Origin==Vector3.zero&&Math.Abs(s.Center.z)<1&&
                    s.Rig.HubPosition(RefinedSuspensionSupport.Corner.FrontLeft).z<3,"Reset returns to the start");
            }
            else Require(solver.Origin==Vector3.zero,"Fixed origin");
            return string.Format(CultureInfo.InvariantCulture,"{0} {1:F2} m aside, residual {2:F4} Ns",
                recenter?"re-centred":"fixed origin",side,residual);
        }
        // Without both cures, re-centring and the rounding carry, the car must
        // still leave its line; otherwise the runs above prove nothing.
        private static float Uncured()
        {
            var s=Create(false);s.Rig.Solver.CarryMotionRounding=false;int ticks=0;
            while(Math.Abs(s.Center.x)<=5)
            {
                Require(ticks++<120*70&&s.Center.z<1060,"The scenario still provokes the drift "+s.Center.x);
                s.Step(new RefinedSpatialDrivingSession.Input(gas:true));
            }
            return s.Center.z;
        }
        // The start area must not change at all.
        private static void PadParity()
        {
            var a=Create(true);var b=Create(false);
            for(int t=0;t<1200;t++)
            {
                var input=new RefinedSpatialDrivingSession.Input(gas:t%400<300,brake:t%400>=300,steer:t%200<100?.5f:-.5f);
                a.Step(input);b.Step(input);
                Require(a.Center.Equals(b.Center)&&a.Rig.Momentum().Equals(b.Rig.Momentum()),"Start area parity at tick "+t);
            }
            Require(a.Rig.Solver.Origin==Vector3.zero,"Start area keeps its origin");
        }
        // An obstacle far away must be hit where it stands.
        private static float FarWall()
        {
            var wall=new StaticBoxContact(new Vector3(-4,0,320),new Vector3(4,2,321));
            var s=Create(true,new[]{wall});float front=0;int ticks=0,hits=0;
            while(hits<60)
            {
                Require(ticks++<120*60,"Reach the far wall");
                s.Step(new RefinedSpatialDrivingSession.Input(gas:s.ForwardSpeed<8));
                for(int i=0;i<s.Rig.Model.NodeCount;i++)front=Math.Max(front,s.Rig.Solver.Position(i).z);
                if(s.Rig.Solver.BoxContactImpulseCount>0)hits++;
                else Require(front<320.01f,"The wall stops the car from its first contact");
            }
            Require(s.Rig.Solver.Origin.z>=256&&s.Rig.Solver.BoxGeometry(0).Min.Equals(wall.Min),"World obstacle geometry");
            Require(front>319.8f&&front<320.05f&&s.ForwardSpeed<4,"Far wall position "+front+" "+s.ForwardSpeed);
            return front;
        }
        public static void Run()
        {
            string on=null,off=null;float wall=0,uncured=0;
            Parallel.Invoke(Bounds,()=>on=Straight(true),()=>off=Straight(false),()=>uncured=Uncured(),PadParity,()=>wall=FarWall());
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "VECTOR LAB SPATIAL FAR DRIVE PASS | 1060 m | {0} | {1} | without either cure 5 m aside after {3:F0} m | wall at 320 m stops the front at {2:F3} m | start area identical",on,off,wall,uncured));
        }
    }
}
