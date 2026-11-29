using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Discrete compliant node-sphere contact at coupling-slice frequency.
    // Mass scaling bounds acceleration and keeps the explicit contact
    // frequency independent of the mass of refined skin nodes.
    // No friction, position projection, mesh CCD or calibrated material.
    public static class SpatialBodyTerrainContact
    {
        public const float Frequency=120f,DampingRatio=.8f,MaxAcceleration=600f;
        public readonly struct Result
        {
            public readonly Vector3 Impulse;
            public readonly int Hits;
            public readonly double Work;
            public readonly float MaxPenetration;
            public Result(Vector3 impulse,int hits,double work,float depth)
            {Impulse=impulse;Hits=hits;Work=work;MaxPenetration=depth;}
        }
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        public static Result Evaluate(Vector3 position,Vector3 velocity,float mass,float radius,
            RefinedSpatialRoad.Sample surface,float dt)
        {
            if(!Finite(position)||!Finite(velocity)||!Finite(mass)||mass<=0||!Finite(radius)||radius<0||
                !Finite(surface.Point)||!Finite(surface.Normal)||Math.Abs(surface.Normal.sqrMagnitude-1)>1e-4||
                !Finite(dt)||dt<=0||dt>1f/480)
                throw new ArgumentException("Invalid body terrain contact");
            float depth=radius-Vector3.Dot(position-surface.Point,surface.Normal);
            if(depth<=0)return default;
            float speed=Vector3.Dot(velocity,surface.Normal);
            float acceleration=Mathf.Clamp(Frequency*Frequency*depth-2*DampingRatio*Frequency*speed,0,MaxAcceleration);
            var impulse=surface.Normal*(mass*acceleration*dt);
            // Signed kinetic work, not a dissipation counter. Elastic recovery
            // may do positive work. Solver.ApplyImpulse audits actual work too.
            double work=Vector3.Dot(velocity,impulse)+.5*(double)impulse.sqrMagnitude/mass;
            if(!Finite(impulse)||double.IsNaN(work)||double.IsInfinity(work))
                throw new InvalidOperationException("Invalid terrain impulse");
            return new Result(impulse,acceleration>0?1:0,work,depth);
        }
        public static Result Apply(RefinedFrontChassis model,NodeBeamSolver solver,RefinedSpatialRoad road,float dt)
        {
            if(model==null||solver==null||road==null||!road.UseBodyTerrainContact||
                solver.NodeCount!=model.NodeCount||solver.PlaneCount!=0||solver.BoxCount!=0)
                throw new ArgumentException("Body terrain requires a matching road-only solver");
            Vector3 total=Vector3.zero;int hits=0;double work=0;float depth=0;
            for(int i=0;i<model.NodeCount;i++)
            {
                var node=model.Node(i);
                if(node.Fixed)continue;
                var position=solver.Position(i);var velocity=solver.Velocity(i);
                var primary=Evaluate(position,velocity,node.Mass,node.Radius,road.ContactAt(position),dt);
                if(primary.Hits>0)solver.ApplyImpulse(i,primary.Impulse);
                total+=primary.Impulse;hits+=primary.Hits;work+=primary.Work;
                depth=Mathf.Max(depth,primary.MaxPenetration);
                if(road.TryAdditionalCurbContact(position,out var curb))
                {
                    // Evaluate against velocity after primary contact so
                    // sequential work reflects the impulse actually applied.
                    var extra=Evaluate(position,solver.Velocity(i),node.Mass,node.Radius,curb,dt);
                    if(extra.Hits>0)solver.ApplyImpulse(i,extra.Impulse);
                    total+=extra.Impulse;hits+=extra.Hits;work+=extra.Work;
                    depth=Mathf.Max(depth,extra.MaxPenetration);
                }
            }
            return new Result(total,hits,work,depth);
        }
    }
}
