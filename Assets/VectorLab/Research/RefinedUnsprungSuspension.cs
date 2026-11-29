using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Opt-in vertical quarter-car coupling of four scalar unsprung masses
    // to the actual deformable chassis. The existing 1500 kg chassis is
    // treated as sprung mass by default; the mass-neutral factory redistributes
    // 160 kg to the wheels without changing the default crash model.
    public sealed class RefinedUnsprungSuspension
    {
        public const float WheelMass=40f,Radius=.33f,TireRate=200000f,TireDamping=1200f,MaxTireForce=20000f;
        public const int CouplingSlices=4;
        private const float G=RefinedSuspensionSupport.Gravity;
        private readonly RefinedSuspensionSupport layout;
        private readonly NodeBeamSolver solver;
        private readonly RefinedComponentGraph graph;
        public RefinedTireDrive Drive { get; }
        private readonly float[] restHub=new float[4],freeLength=new float[4],height=new float[4],velocity=new float[4];
        private readonly Sample[] samples=new Sample[4];
        private readonly float[] nextHeight=new float[4],nextVelocity=new float[4];
        private float guardDuration=-1;
        private int guardMinimum;
        // Material guard is computed from immutable mass/stiffness bounds.
        public long MaterialGuardEvaluations { get; private set; }
        private int CachedMaterialMinimum(float duration)
        {
            if(duration!=guardDuration)
            {
                guardMinimum=solver.MinimumMaterialSubsteps(duration);
                guardDuration=duration;MaterialGuardEvaluations++;
            }
            return guardMinimum;
        }
        public const float ReferenceVehicleMass=1500f;
        public const float MassNeutralBodyScale=(ReferenceVehicleMass-4*WheelMass)/ReferenceVehicleMass;
        public float SprungMass=>layout.TotalMass;
        public float TotalMass=>SprungMass+4*WheelMass;
        public static RefinedUnsprungSuspension CreateMassNeutral()=>new RefinedUnsprungSuspension(
            new RefinedFrontChassis(refineCabinSkin:true,bodyMassScale:MassNeutralBodyScale));
        public NodeBeamSolver Solver=>solver;
        public readonly struct Sample
        {
            public readonly float Height,Velocity,SpringCompression,TireCompression,SpringForce,TireForce;
            public readonly bool Attached;
            public Sample(float height,float velocity,float compression,float tireCompression,float spring,float tire,bool attached)
            {Height=height;Velocity=velocity;SpringCompression=compression;TireCompression=tireCompression;SpringForce=spring;TireForce=tire;Attached=attached;}
        }
        public readonly struct Tick
        {
            public readonly double GroundImpulse,SpringImpulse,GravityImpulse;
            public readonly Vector3 HorizontalImpulse;
            public readonly double DriveWork,TireLoss,BrakeLoss,MaxAngularResidual;
            public Tick(double ground,double spring,double gravity,Vector3 horizontal=default,double drive=0,double tire=0,double brake=0,double angular=0)
            {GroundImpulse=ground;SpringImpulse=spring;GravityImpulse=gravity;HorizontalImpulse=horizontal;DriveWork=drive;TireLoss=tire;BrakeLoss=brake;MaxAngularResidual=angular;}
        }
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        private static int Index(RefinedSuspensionSupport.Corner c){int i=(int)c;if(i<0||i>=4)throw new ArgumentOutOfRangeException(nameof(c));return i;}
        public RefinedUnsprungSuspension(RefinedFrontChassis model,StaticBoxContact[] drivingBoxes=null,bool drivingGround=false)
        {
            layout=new RefinedSuspensionSupport(model);
            if(drivingBoxes==null&&!drivingGround)solver=model.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse);
            else
            {
                solver=model.CreateSolver(optimized:true,cachePatchBounds:true,groupFaceTravel:true,drivingBoxes:drivingBoxes,drivingGround:drivingGround);
                solver.RejectSeparatedStaticBoxes=true;solver.RejectSeparatedStaticPlanes=true;solver.ReuseBendGeometry=true;
            }
            graph=new RefinedComponentGraph(model,solver);
            Drive=new RefinedTireDrive(model,layout,solver);
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                float load=layout.RestCompression(c)*RefinedSuspensionSupport.SpringRate;
                restHub[i]=Radius-(load+WheelMass*G)/TireRate;
                freeLength[i]=layout.RestMount(c).y-restHub[i]+layout.RestCompression(c);
            }
            Reset();
        }
        // Round the material guard up to a complete set of coupling slices.
        public int MinimumSubsteps(float dt)
        {
            if(!Finite(dt)||dt<=0||dt>1f/120)throw new ArgumentException("Invalid coupled duration");
            int minimum=CachedMaterialMinimum(dt/CouplingSlices);
            return minimum==0||minimum>1024/CouplingSlices?0:minimum*CouplingSlices;
        }
        public void Reset()
        {
            solver.Reset();graph.Refresh();Drive.Reset();
            for(int i=0;i<4;i++){height[i]=restHub[i];velocity[i]=0;}
        }
        public float HubHeight(RefinedSuspensionSupport.Corner c)=>height[Index(c)];
        public float HubVelocity(RefinedSuspensionSupport.Corner c)=>velocity[Index(c)];
        public float RestHubHeight(RefinedSuspensionSupport.Corner c)=>restHub[Index(c)];
        public double WheelMomentum()
        {double p=0;for(int i=0;i<4;i++)p+=WheelMass*(double)velocity[i];return p;}
        public Sample Evaluate(RefinedSuspensionSupport.Corner c,float groundHeight)
        {
            int i=Index(c);
            if(!Finite(groundHeight))throw new ArgumentException("Nonfinite road height");
            int a=layout.MountNode(c,0),b=layout.MountNode(c,1);
            float mount=(solver.Position(a).y+solver.Position(b).y)*.5f;
            float speed=(solver.Velocity(a).y+solver.Velocity(b).y)*.5f;
            if(!Finite(mount)||!Finite(speed)||!Finite(height[i])||!Finite(velocity[i]))throw new InvalidOperationException("Nonfinite suspension state");
            bool attached=graph.IsAttached(a)&&graph.IsAttached(b);
            float raw=freeLength[i]+height[i]-mount;
            float compression=Mathf.Clamp(raw,0,RefinedSuspensionSupport.MaxCompression);
            float spring=attached&&raw>0?Mathf.Clamp(RefinedSuspensionSupport.SpringRate*compression+
                RefinedSuspensionSupport.Damping*(velocity[i]-speed),0,RefinedSuspensionSupport.MaxForce):0;
            float penetration=Radius+groundHeight-height[i];
            float tire=penetration>0?Mathf.Clamp(TireRate*penetration-TireDamping*velocity[i],0,MaxTireForce):0;
            if(!Finite(raw)||!Finite(penetration)||!Finite(spring)||!Finite(tire))throw new InvalidOperationException("Nonfinite suspension force");
            return new Sample(height[i],velocity[i],compression,Mathf.Max(0,penetration),spring,tire,attached);
        }
        // Refresh connectivity before external inspection after a commanded cut.
        public void RefreshAttachment()=>graph.Refresh();
        // Four fixed coupling slices per outer tick. Spring impulses are
        // internal to chassis+wheels, equal and opposite; tire and gravity
        // are external. No horizontal wheel state or rolling contact.
        public Tick Step(float dt,int substeps,float[] groundHeights)=>Advance(dt,substeps,groundHeights,null);
        // Explicit opt-in. The old vertical-only Step neither applies
        // horizontal forces nor advances wheel spin.
        public Tick StepDriven(float dt,int substeps,float[] groundHeights,RefinedTireDrive.Command[] commands)
        {
            if(commands==null||commands.Length!=4)throw new ArgumentException("Expected four tire commands");
            for(int i=0;i<4;i++)commands[i].Validate();
            return Advance(dt,substeps,groundHeights,commands);
        }
        private Tick Advance(float dt,int substeps,float[] groundHeights,RefinedTireDrive.Command[] commands)
        {
            if(!Finite(dt)||dt<=0||dt>1f/120||substeps<4||substeps>1024||substeps%CouplingSlices!=0||
                groundHeights==null||groundHeights.Length!=4)throw new ArgumentException("Invalid coupled suspension tick");
            for(int i=0;i<4;i++)if(!Finite(groundHeights[i]))throw new ArgumentException("Nonfinite road height");
            float h=dt/CouplingSlices;int inner=substeps/CouplingSlices;
            int minimum=CachedMaterialMinimum(h);
            if(minimum==0||inner<minimum)throw new ArgumentException("Coupled material step guard");
            double ground=0,spring=0,gravity=0,drive=0,tire=0,brake=0,angular=0;
            Vector3 horizontal=Vector3.zero;
            for(int slice=0;slice<CouplingSlices;slice++)
            {
                graph.Refresh();
                for(int i=0;i<4;i++)
                {
                    samples[i]=Evaluate((RefinedSuspensionSupport.Corner)i,groundHeights[i]);
                    nextVelocity[i]=velocity[i]+(samples[i].TireForce-samples[i].SpringForce-WheelMass*G)*h/WheelMass;
                    nextHeight[i]=height[i]+nextVelocity[i]*h;
                    if(!Finite(nextVelocity[i])||!Finite(nextHeight[i]))throw new InvalidOperationException("Nonfinite wheel integration");
                }
                for(int i=0;i<4;i++)
                {
                    var c=(RefinedSuspensionSupport.Corner)i;
                    var impulse=Vector3.up*(samples[i].SpringForce*h*.5f);
                    solver.ApplyImpulse(layout.MountNode(c,0),impulse);
                    solver.ApplyImpulse(layout.MountNode(c,1),impulse);
                    height[i]=nextHeight[i];velocity[i]=nextVelocity[i];
                    ground+=samples[i].TireForce*(double)h;spring+=samples[i].SpringForce*(double)h;
                }
                if(commands!=null)
                    for(int i=0;i<4;i++)
                    {
                        var result=Drive.Apply((RefinedSuspensionSupport.Corner)i,samples[i],commands[i],h);
                        horizontal+=result.Impulse;drive+=result.DriveWork;tire+=result.ContactLoss;
                        brake+=result.BrakeLoss;angular=Math.Max(angular,Math.Abs(result.AngularResidual));
                    }
                solver.Step(h,inner,Vector3.down*G);
                gravity-=TotalMass*(double)G*h;
            }
            graph.Refresh();
            return new Tick(ground,spring,gravity,horizontal,drive,tire,brake,angular);
        }
    }
}
