using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Discrete compliant node-sphere contact at coupling-slice frequency.
    // Mass scaling bounds acceleration and keeps the explicit contact
    // frequency independent of the mass of refined skin nodes.
    // Optional Coulomb sliding/stop impulse. No position projection,
    // mesh CCD, persistent static contact constraint or calibrated material.
    public static class SpatialBodyTerrainContact
    {
        public const float Frequency=120f,DampingRatio=.8f,MaxAcceleration=600f;
        public readonly struct Result
        {
            public readonly Vector3 Impulse;
            public readonly int Hits;
            public readonly double Work;
            public readonly float MaxPenetration;
            public readonly Vector3 FrictionImpulse;
            public readonly double NormalWork,FrictionLoss;
            public Result(Vector3 impulse,int hits,double work,float depth,
                Vector3 frictionImpulse=default,double frictionLoss=0)
            {Impulse=impulse;Hits=hits;Work=work;MaxPenetration=depth;
                FrictionImpulse=frictionImpulse;FrictionLoss=frictionLoss;NormalWork=work+frictionLoss;}
        }
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        public static Result Evaluate(Vector3 position,Vector3 velocity,float mass,float radius,
            RefinedSpatialRoad.Sample surface,float dt,float friction=0)
        {
            if(!Finite(position)||!Finite(velocity)||!Finite(mass)||mass<=0||!Finite(radius)||radius<0||
                !Finite(surface.Point)||!Finite(surface.Normal)||Math.Abs(surface.Normal.sqrMagnitude-1)>1e-4||
                !Finite(dt)||dt<=0||dt>1f/480||!Finite(friction)||friction<0||friction>1||
                !Finite(surface.Grip)||surface.Grip<0||surface.Grip>2)
                throw new ArgumentException("Invalid body terrain contact");
            float depth=radius-Vector3.Dot(position-surface.Point,surface.Normal);
            if(depth<=0)return default;
            float speed=Vector3.Dot(velocity,surface.Normal);
            // The spring ends at the cap as well, so that a body pressed in deep is damped on its way out and not thrown up.
            float acceleration=Mathf.Clamp(Mathf.Min(Frequency*Frequency*depth,MaxAcceleration)-2*DampingRatio*Frequency*speed,0,MaxAcceleration);
            var impulse=surface.Normal*(mass*acceleration*dt);
            // Signed kinetic work, not a dissipation counter. Elastic recovery
            // may do positive work. Solver.ApplyImpulse audits actual work too.
            double work=Vector3.Dot(velocity,impulse)+.5*(double)impulse.sqrMagnitude/mass;
            if(!Finite(impulse)||double.IsNaN(work)||double.IsInfinity(work))
                throw new InvalidOperationException("Invalid terrain impulse");
            // Tangent impulse uses the velocity after the normal response.
            // Cap at m*v so the impulse cannot reverse tangential motion.
            // No extra grip on the intentionally frictionless curb side/edge.
            if(friction==0||surface.Grip==0||acceleration==0)
                return new Result(impulse,acceleration>0?1:0,work,depth);
            var afterNormal=velocity+impulse/mass;
            var tangent=afterNormal-surface.Normal*Vector3.Dot(afterNormal,surface.Normal);
            float tangentSpeed=tangent.magnitude;
            if(tangentSpeed<=1e-6f)return new Result(impulse,1,work,depth);
            float limit=friction*surface.Grip*impulse.magnitude;
            float magnitude=Mathf.Min(limit,mass*tangentSpeed);
            var tangentImpulse=tangent*(-magnitude/tangentSpeed);
            double loss=-Vector3.Dot(afterNormal,tangentImpulse)-.5*(double)tangentImpulse.sqrMagnitude/mass;
            if(!Finite(tangentImpulse)||double.IsNaN(loss)||double.IsInfinity(loss)||loss< -1e-6)
                throw new InvalidOperationException("Body terrain friction audit failed");
            loss=Math.Max(0,loss);
            return new Result(impulse+tangentImpulse,1,work-loss,depth,tangentImpulse,loss);
        }
        // Integral of the capped elastic force only, in joules.
        // This is a diagnostic potential for the discrete normal model;
        // the combined spring/damper clamp is not a conservative force.
        public static double ElasticEnergy(float mass,float penetration)
        {
            if(!Finite(mass)||mass<=0||!Finite(penetration))
                throw new ArgumentException("Invalid terrain elastic energy");
            double x=Math.Max(0,penetration),k=(double)Frequency*Frequency;
            double capDepth=MaxAcceleration/k;
            return mass*(x<=capDepth?.5*k*x*x:
                .5*k*capDepth*capDepth+MaxAcceleration*(x-capDepth));
        }
        // Obstacle boxes are separate solids resolved inside the solver, so they
        // do not duplicate the road reaction. A solver plane would.
        public static double StoredEnergy(RefinedFrontChassis model,NodeBeamSolver solver,RefinedSpatialRoad road)
        {
            if(model==null||solver==null||road==null||!road.UseBodyTerrainContact||
                solver.NodeCount!=model.NodeCount||solver.PlaneCount!=0)
                throw new ArgumentException("Body terrain requires a matching road-only solver");
            double total=0;
            for(int i=0;i<model.NodeCount;i++)
            {
                var node=model.Node(i);if(node.Fixed)continue;
                var p=solver.LocalPosition(i);var primary=road.ContactAt(p,solver.Origin);
                total+=ElasticEnergy(node.Mass,node.Radius-Vector3.Dot(p-primary.Point,primary.Normal));
                if(road.TryAdditionalCurbContact(p,out var extra))
                    total+=ElasticEnergy(node.Mass,node.Radius-Vector3.Dot(p-extra.Point,extra.Normal));
            }
            if(double.IsNaN(total)||double.IsInfinity(total))
                throw new InvalidOperationException("Nonfinite terrain elastic energy");
            return total;
        }
        public static Result Apply(RefinedFrontChassis model,NodeBeamSolver solver,RefinedSpatialRoad road,float dt)
        {
            if(model==null||solver==null||road==null||!road.UseBodyTerrainContact||
                solver.NodeCount!=model.NodeCount||solver.PlaneCount!=0)
                throw new ArgumentException("Body terrain requires a matching road-only solver");
            Vector3 total=Vector3.zero,friction=Vector3.zero;
            int hits=0;double work=0,loss=0;float depth=0;
            // Most of the body is well above the ground. One tangent plane
            // under the car with a curvature margin rules those parts out.
            const double reach=4;
            var center=solver.LocalPosition(14);double groundY=0,slopeX=0,slopeZ=0,curvature=0;
            bool bounded=road.Terrain!=null&&road.Terrain.TryLocalPlane((double)center.x+solver.Origin.x,(double)center.z+solver.Origin.z,
                reach,out groundY,out slopeX,out slopeZ,out curvature);
            for(int i=0;i<model.NodeCount;i++)
            {
                var node=model.Node(i);
                if(node.Fixed)continue;
                var position=solver.LocalPosition(i);
                if(bounded)
                {
                    double ox=position.x-center.x,oz=position.z-center.z,away=Math.Sqrt(ox*ox+oz*oz)+node.Radius;
                    if(away<reach&&position.y-node.Radius*1.1-.005>groundY+slopeX*ox+slopeZ*oz+.5*curvature*away*away)continue;
                }
                var velocity=solver.Velocity(i);
                var primary=Evaluate(position,velocity,node.Mass,node.Radius,road.ContactAt(position,solver.Origin),dt,road.BodyTerrainFriction);
                if(primary.Hits>0)solver.ApplyImpulse(i,primary.Impulse);
                total+=primary.Impulse;hits+=primary.Hits;work+=primary.Work;
                friction+=primary.FrictionImpulse;loss+=primary.FrictionLoss;
                depth=Mathf.Max(depth,primary.MaxPenetration);
                if(road.TryAdditionalCurbContact(position,out var curb))
                {
                    // Evaluate against velocity after primary contact so
                    // sequential work reflects the impulse actually applied.
                    var extra=Evaluate(position,solver.Velocity(i),node.Mass,node.Radius,curb,dt,road.BodyTerrainFriction);
                    if(extra.Hits>0)solver.ApplyImpulse(i,extra.Impulse);
                    total+=extra.Impulse;hits+=extra.Hits;work+=extra.Work;
                    friction+=extra.FrictionImpulse;loss+=extra.FrictionLoss;
                    depth=Mathf.Max(depth,extra.MaxPenetration);
                }
            }
            return new Result(total,hits,work,depth,friction,loss);
        }
    }
}
