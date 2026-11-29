using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Experimental free 3D hub masses and central spring/damper struts.
    // No guide links, tire traction, wheel spin or live driving integration yet.
    public sealed class RefinedSpatialSuspension
    {
        public const float WheelMass=RefinedUnsprungSuspension.WheelMass;
        private const int Slices=RefinedUnsprungSuspension.CouplingSlices;
        private const float G=RefinedSuspensionSupport.Gravity;
        private readonly RefinedSuspensionSupport layout;
        private readonly RefinedComponentGraph graph;
        private readonly Vector3[] restHub=new Vector3[4],hub=new Vector3[4],velocity=new Vector3[4];
        private readonly float[] freeLength=new float[4];
        private readonly Sample[] samples=new Sample[4];
        public NodeBeamSolver Solver { get; }
        public float TotalMass=>layout.TotalMass+4*WheelMass;
        public readonly struct Sample
        {
            public readonly Vector3 Mount,Hub,Axis,ForceOnBody;
            public readonly float Compression,GroundForce;
            public readonly bool Attached;
            public Sample(Vector3 mount,Vector3 hub,Vector3 axis,Vector3 force,float compression,float ground,bool attached)
            {Mount=mount;Hub=hub;Axis=axis;ForceOnBody=force;Compression=compression;GroundForce=ground;Attached=attached;}
        }
        public readonly struct Tick
        {
            public readonly Vector3 SpringImpulse,GroundImpulse,GravityImpulse;
            public Tick(Vector3 spring,Vector3 ground,Vector3 gravity)
            {SpringImpulse=spring;GroundImpulse=ground;GravityImpulse=gravity;}
        }
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        private static int Index(RefinedSuspensionSupport.Corner c)
        {int i=(int)c;if(i<0||i>=4)throw new ArgumentOutOfRangeException(nameof(c));return i;}
        public RefinedSpatialSuspension()
        {
            var model=new RefinedFrontChassis(refineCabinSkin:true,bodyMassScale:RefinedUnsprungSuspension.MassNeutralBodyScale);
            layout=new RefinedSuspensionSupport(model);
            Solver=model.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse);
            graph=new RefinedComponentGraph(model,Solver);
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                var mount=layout.RestMount(c);
                float preload=layout.RestCompression(c);
                float load=preload*RefinedSuspensionSupport.SpringRate;
                restHub[i]=new Vector3(mount.x,RefinedUnsprungSuspension.Radius-(load+WheelMass*G)/RefinedUnsprungSuspension.TireRate,mount.z);
                float length=mount.y-restHub[i].y;
                if(length<=.001f)throw new InvalidOperationException("Invalid spatial strut rest geometry");
                freeLength[i]=length+preload;
            }
            Reset();
        }
        public void Reset()
        {
            Solver.Reset();graph.Refresh();
            Array.Copy(restHub,hub,4);Array.Clear(velocity,0,4);
        }
        public Vector3 HubPosition(RefinedSuspensionSupport.Corner c)=>hub[Index(c)];
        public Vector3 HubVelocity(RefinedSuspensionSupport.Corner c)=>velocity[Index(c)];
        public Vector3 Momentum()
        {
            var p=Solver.Momentum();
            for(int i=0;i<4;i++)p+=velocity[i]*WheelMass;
            return p;
        }
        public void ApplyHubImpulse(RefinedSuspensionSupport.Corner c,Vector3 impulse)
        {
            int i=Index(c);
            if(!Finite(impulse))throw new ArgumentException("Invalid hub impulse");
            velocity[i]+=impulse/WheelMass;
        }
        public Sample Evaluate(RefinedSuspensionSupport.Corner c,float groundHeight)
        {
            int i=Index(c);
            if(!Finite(groundHeight))throw new ArgumentException("Invalid ground height");
            int a=layout.MountNode(c,0),b=layout.MountNode(c,1);
            var mount=(Solver.Position(a)+Solver.Position(b))*.5f;
            var mountVelocity=(Solver.Velocity(a)+Solver.Velocity(b))*.5f;
            var delta=mount-hub[i];float length=delta.magnitude;
            if(!Finite(length)||!Finite(mountVelocity)||!Finite(velocity[i])||length<1e-5f)
                throw new InvalidOperationException("Invalid spatial strut geometry");
            var axis=delta/length;
            bool attached=graph.IsAttached(a)&&graph.IsAttached(b);
            float raw=freeLength[i]-length,compression=Mathf.Clamp(raw,0,RefinedSuspensionSupport.MaxCompression);
            float compressionRate=Vector3.Dot(velocity[i]-mountVelocity,axis);
            float force=attached&&raw>0?Mathf.Clamp(RefinedSuspensionSupport.SpringRate*compression+
                RefinedSuspensionSupport.Damping*compressionRate,0,RefinedSuspensionSupport.MaxForce):0;
            float penetration=RefinedUnsprungSuspension.Radius+groundHeight-hub[i].y;
            float ground=penetration>0?Mathf.Clamp(RefinedUnsprungSuspension.TireRate*penetration-
                RefinedUnsprungSuspension.TireDamping*velocity[i].y,0,RefinedUnsprungSuspension.MaxTireForce):0;
            if(!Finite(force)||!Finite(ground))throw new InvalidOperationException("Invalid spatial force");
            return new Sample(mount,hub[i],axis,axis*force,compression,ground,attached);
        }
        public Tick Step(float dt,int substeps,float[] groundHeights)
        {
            if(!Finite(dt)||dt<=0||dt>1f/120||substeps<4||substeps>1024||substeps%Slices!=0||
                groundHeights==null||groundHeights.Length!=4)throw new ArgumentException("Invalid spatial tick");
            for(int i=0;i<4;i++)if(!Finite(groundHeights[i]))throw new ArgumentException("Invalid ground height");
            float h=dt/Slices;int inner=substeps/Slices;
            int minimum=Solver.MinimumMaterialSubsteps(h);
            if(minimum==0||inner<minimum)throw new ArgumentException("Spatial material step guard");
            Vector3 spring=Vector3.zero,ground=Vector3.zero,gravity=Vector3.zero;
            for(int slice=0;slice<Slices;slice++)
            {
                graph.Refresh();
                for(int i=0;i<4;i++)samples[i]=Evaluate((RefinedSuspensionSupport.Corner)i,groundHeights[i]);
                for(int i=0;i<4;i++)
                {
                    var c=(RefinedSuspensionSupport.Corner)i;
                    var j=samples[i].ForceOnBody*h;
                    var road=Vector3.up*(samples[i].GroundForce*h);
                    Solver.ApplyImpulse(layout.MountNode(c,0),j*.5f);
                    Solver.ApplyImpulse(layout.MountNode(c,1),j*.5f);
                    // Equal and opposite central strut impulses, plus external gravity and normal support.
                    velocity[i]+=(road-j+Vector3.down*(WheelMass*G*h))/WheelMass;
                    hub[i]+=velocity[i]*h;
                    if(!Finite(hub[i])||!Finite(velocity[i]))throw new InvalidOperationException("Nonfinite hub state");
                    spring+=j;ground+=road;
                }
                Solver.Step(h,inner,Vector3.down*G);
                gravity+=Vector3.down*(TotalMass*G*h);
            }
            graph.Refresh();
            return new Tick(spring,ground,gravity);
        }
    }
}
