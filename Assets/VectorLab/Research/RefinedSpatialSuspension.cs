using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Experimental 3D hub masses, central struts and opt-in compliant guide links.
    // Opt-in local tangent-plane tire traction and scalar axle spin; no rigid joints or live driving integration.
    public sealed class RefinedSpatialSuspension
    {
        public const float WheelMass=RefinedUnsprungSuspension.WheelMass;
        private const int Slices=RefinedUnsprungSuspension.CouplingSlices;
        private const float G=RefinedSuspensionSupport.Gravity;
        private readonly RefinedSuspensionSupport layout;
        internal void EaseSprings(CarSpec to,float share)=>layout.Ease(to,share);
        private readonly RefinedComponentGraph graph;
        private readonly SpatialPowertrainStructure powertrainStructure;
        public SpatialPowertrainStructure.Status? StructuralPowertrain=>powertrainStructure?.Read();
        private readonly Vector3[] restHub=new Vector3[4],hub=new Vector3[4],velocity=new Vector3[4];
        private readonly float[] freeLength=new float[4];
        private readonly Sample[] samples=new Sample[4];
        private readonly double[] spin=new double[4];
        private readonly SpatialTireRelaxation[] tireRelaxation=new SpatialTireRelaxation[4];
        private readonly SpatialSlidingGrip[] slidingGrip=new SpatialSlidingGrip[4];
        private readonly double[] gripFactor=new double[4];
        // Last completed traction slice, before the subsequent axle coupling.
        // Sampled values are not tick averages or post-coupling wheel RPM.
        public readonly struct TireSliceDiagnostic
        {
            public readonly bool Sampled,FrameValid,Attached;
            public readonly double Dt,Load,Surface,Grip,Radius,Forward,Lateral,DrivenSpin,FinalSpin,LongitudinalImpulse,LateralImpulse,ParkingLoss;
            public double LongitudinalSlipSpeed=>Radius*DrivenSpin-Forward;
            public TireSliceDiagnostic(bool valid,bool attached,double dt,double load,double surface,double grip,double radius,
                double forward,double lateral,double drivenSpin,double finalSpin,double jx,double jy,double parkingLoss)
            {Sampled=true;FrameValid=valid;Attached=attached;Dt=dt;Load=load;Surface=surface;Grip=grip;Radius=radius;Forward=forward;
                Lateral=lateral;DrivenSpin=drivenSpin;FinalSpin=finalSpin;LongitudinalImpulse=jx;LateralImpulse=jy;ParkingLoss=parkingLoss;}
        }
        private readonly TireSliceDiagnostic[] tireDiagnostics=new TireSliceDiagnostic[4];
        public TireSliceDiagnostic LastTireSlice(RefinedSuspensionSupport.Corner c)=>tireDiagnostics[Index(c)];
        // Optional diagnostic ledger, independent of the mechanical solver.
        // Fixed tick-start reference (cabin midpoint, NOT mass center) and
        // horizontal body heading. Moments are hub-applied traction only.
        public bool CaptureTireYawLedger { get; set; }
        private Vector3 tireYawOrigin;
        public Vector3 LastTireYawOrigin=>tireYawOrigin+Solver.Origin;
        public Vector3 LastTireYawHeading { get; private set; }
        public readonly struct TireYawLedger
        {
            public readonly int Slices;
            public readonly Vector3 LongitudinalImpulse,LateralImpulse;
            public readonly double LongitudinalYaw,LateralYaw,LoadImpulse;
            public Vector3 Impulse=>LongitudinalImpulse+LateralImpulse;
            public double Yaw=>LongitudinalYaw+LateralYaw;
            public TireYawLedger(int slices,Vector3 longitudinal,Vector3 lateral,double longitudinalYaw,double lateralYaw,double loadImpulse)
            {Slices=slices;LongitudinalImpulse=longitudinal;LateralImpulse=lateral;
                LongitudinalYaw=longitudinalYaw;LateralYaw=lateralYaw;LoadImpulse=loadImpulse;}
            public TireYawLedger Add(Vector3 origin,Vector3 hub,Vector3 longitudinal,Vector3 lateral,double loadImpulse)
            {
                var arm=hub-origin;
                return new TireYawLedger(Slices+1,LongitudinalImpulse+longitudinal,LateralImpulse+lateral,
                    LongitudinalYaw+Vector3.Cross(arm,longitudinal).y,LateralYaw+Vector3.Cross(arm,lateral).y,LoadImpulse+loadImpulse);
            }
        }
        private readonly TireYawLedger[] tireYaw=new TireYawLedger[4];
        public TireYawLedger LastTireYaw(RefinedSuspensionSupport.Corner c)=>tireYaw[Index(c)];
        // Requested central strut and guide impulses at the same weighted
        // anchors used for distribution to mobile chassis nodes. Their
        // opposite hub reactions are kept separate. All yaw terms use the
        // same fixed tick-start cabin reference as the traction ledger.
        public readonly struct TransferLedger
        {
            public readonly Vector3 StrutBody,GuideBody,Hub;
            public readonly double StrutYaw,GuideYaw,HubYaw;
            public Vector3 Body=>StrutBody+GuideBody;
            public double BodyYaw=>StrutYaw+GuideYaw;
            public TransferLedger(Vector3 strut,Vector3 guide,Vector3 hub,double strutYaw,double guideYaw,double hubYaw)
            {StrutBody=strut;GuideBody=guide;Hub=hub;StrutYaw=strutYaw;GuideYaw=guideYaw;HubYaw=hubYaw;}
            public TransferLedger Add(Vector3 origin,Vector3 anchor,Vector3 hub,Vector3 bodyImpulse,bool guide)
            {
                double bodyYaw=Vector3.Cross(anchor-origin,bodyImpulse).y;
                double hubYaw=Vector3.Cross(hub-origin,-bodyImpulse).y;
                return new TransferLedger(StrutBody+(guide?Vector3.zero:bodyImpulse),GuideBody+(guide?bodyImpulse:Vector3.zero),
                    Hub-bodyImpulse,StrutYaw+(guide?0:bodyYaw),GuideYaw+(guide?bodyYaw:0),HubYaw+hubYaw);
            }
        }
        private readonly TransferLedger[] transferYaw=new TransferLedger[4];
        public TransferLedger LastTransferYaw(RefinedSuspensionSupport.Corner c)=>transferYaw[Index(c)];
        // Orbital momentum about the supplied fixed reference, not rigid
        // body inertia times cabin yaw rate. Wheels are point hub masses.
        public double BodyOrbitalYaw(Vector3 origin)=>LocalBodyYaw(origin-Solver.Origin);
        private double LocalBodyYaw(Vector3 origin)
        {
            double total=0;
            for(int i=0;i<Model.NodeCount;i++)
            {
                var n=Model.Node(i);
                if(!n.Fixed)total+=Vector3.Cross(Solver.LocalPosition(i)-origin,Solver.Velocity(i)*n.Mass).y;
            }
            return total;
        }
        public double HubOrbitalYaw(Vector3 origin)=>LocalHubYaw(origin-Solver.Origin);
        private double LocalHubYaw(Vector3 origin)
        {
            double total=0;
            for(int i=0;i<4;i++)total+=Vector3.Cross(hub[i]-origin,velocity[i]*WheelMass).y;
            return total;
        }
        // A flat-road, no-body-contact orbital yaw audit. Do not report
        // closure for an unsupported contact path, even if its net impulse
        // happens to cancel. This is yaw about a fixed reference, not spin
        // of the scalar wheel axles or a complete 3D angular-momentum audit.
        public readonly struct OrbitalYawAudit
        {
            public readonly bool Captured,Eligible;
            public readonly double BodyDelta,HubDelta,Traction,BodyReaction,HubReaction;
            public double TotalDelta=>BodyDelta+HubDelta;
            public double Residual=>TotalDelta-Traction;
            public double BodyResidual=>BodyDelta-BodyReaction;
            public double HubResidual=>HubDelta-HubReaction-Traction;
            public double ReactionResidual=>BodyReaction+HubReaction;
            public OrbitalYawAudit(bool eligible,double body,double hub,double traction,double bodyReaction,double hubReaction)
            {Captured=true;Eligible=eligible;BodyDelta=body;HubDelta=hub;Traction=traction;BodyReaction=bodyReaction;HubReaction=hubReaction;}
        }
        public OrbitalYawAudit LastOrbitalYawAudit { get; private set; }
        private void ClearTireYaw()
        {Array.Clear(tireYaw,0,4);Array.Clear(transferYaw,0,4);tireYawOrigin=LastTireYawHeading=Vector3.zero;LastOrbitalYawAudit=default;}
        public bool ExperimentalSlidingGrip { get; }
        public bool ExperimentalSlidingGripAssist { get; }
        public double LastAssistMinimumGripFactor { get; private set; }=1;
        public double LastTcsMinimumGripFactor { get; private set; }=1;
        public double LastDifferentialAbsoluteImpulse { get; private set; }
        public double LastDifferentialImpulseBudget { get; private set; }
        public bool ExperimentalLsdCondition { get; }
        private readonly SpatialLsdCondition.State initialLsdCondition;
        public SpatialLsdCondition.State LsdCondition { get; private set; }
        public SpatialLsdCondition.Result LastLsdCondition { get; private set; }
        public double LastLsdAppliedFactor { get; private set; }=1;
        public double SlidingGripState(RefinedSuspensionSupport.Corner c)=>slidingGrip[Index(c)].Sliding;
        public double SlidingGripFactor(RefinedSuspensionSupport.Corner c)=>ExperimentalSlidingGrip?gripFactor[Index(c)]:1;
        private void ResetSlidingGrip(int i){slidingGrip[i].Reset();gripFactor[i]=1;}
        private readonly SpatialTireCondition.State[] tireCondition=new SpatialTireCondition.State[4];
        private readonly SpatialTireCondition.Result[] lastTireCondition=new SpatialTireCondition.Result[4];
        private readonly double[] tireConditionLoss=new double[4];
        private readonly SpatialBrakeThermal.State initialBrakeState;
        private readonly SpatialBrakeThermal.State[] brakeThermal=new SpatialBrakeThermal.State[4];
        private readonly SpatialBrakeThermal.Result[] lastBrakeThermal=new SpatialBrakeThermal.Result[4];
        private readonly double[] brakeThermalLoss=new double[4];
        private readonly SpatialBrakeWear.State initialBrakeWearState;
        private readonly SpatialBrakeWear.State[] brakeWear=new SpatialBrakeWear.State[4];
        private readonly double[] brakeImpactDamage=new double[4];
        private readonly SpatialBrakeHydraulics.State initialCircuitA,initialCircuitB;
        private readonly SpatialBrakeHydraulics.State[] brakeCircuits=new SpatialBrakeHydraulics.State[2];
        private readonly double[] circuitImpact=new double[2];
        private readonly SpatialBrakeFluid.State initialFluidA,initialFluidB;
        private readonly SpatialBrakeFluid.State[] brakeFluid=new SpatialBrakeFluid.State[2];
        private readonly SpatialBrakeFluid.Result[] lastBrakeFluid=new SpatialBrakeFluid.Result[2];
        private readonly SpatialBrakePressure.State[] brakePressure=new SpatialBrakePressure.State[4];
        private readonly SpatialAbsValve.Mode[] absValve=new SpatialAbsValve.Mode[4];
        private readonly double[] ebdCutTorque=new double[4];
        // Peak removed pre-caliper request during the last mechanical tick.
        public double LastEbdCutTorque(RefinedSuspensionSupport.Corner c)=>ebdCutTorque[Index(c)];
        public SpatialAbsValve.Mode AbsValveMode(RefinedSuspensionSupport.Corner c)=>absValve[Index(c)];
        public SpatialBrakePressure.State BrakePressure(RefinedSuspensionSupport.Corner c)=>brakePressure[Index(c)];
        public SpatialBrakeFluid.State BrakeFluid(int circuit)
        {
            if(circuit<0||circuit>=2)throw new ArgumentOutOfRangeException(nameof(circuit));
            return brakeFluid[circuit];
        }
        public SpatialBrakeFluid.Result LastBrakeFluid(int circuit)
        {
            if(circuit<0||circuit>=2)throw new ArgumentOutOfRangeException(nameof(circuit));
            return lastBrakeFluid[circuit];
        }
        private double FluidFactor(int i)=>ExperimentalBrakeFluid?brakeFluid[SpatialBrakeHydraulics.Circuit(i)].Factor:1;
        public SpatialBrakeHydraulics.State BrakeCircuit(int circuit)
        {
            if(circuit<0||circuit>=2)throw new ArgumentOutOfRangeException(nameof(circuit));
            return brakeCircuits[circuit];
        }
        public double BrakeBias(RefinedSuspensionSupport.Corner c)=>ExperimentalBrakeHydraulics?SpatialBrakeHydraulics.Bias(Index(c)):1;
        public SpatialBrakeWear.State BrakeWear(RefinedSuspensionSupport.Corner c)=>brakeWear[Index(c)];
        public double EffectiveBrakeFactor(RefinedSuspensionSupport.Corner c)
        {
            int i=Index(c);
            if(detached[i])return 0;
            return BrakeCapacity(i)*(ExperimentalBrakeHydraulics?brakeCircuits[SpatialBrakeHydraulics.Circuit(i)].PressureFactor:1)*FluidFactor(i);
        }
        private double BrakeCapacity(int i)
        {
            double factor=ExperimentalBrakeThermal?brakeThermal[i].Factor:1;
            return ExperimentalBrakeWear?factor*brakeWear[i].Factor:factor;
        }
        public SpatialBrakeThermal.State BrakeThermal(RefinedSuspensionSupport.Corner c)=>brakeThermal[Index(c)];
        public SpatialBrakeThermal.Result LastBrakeThermal(RefinedSuspensionSupport.Corner c)=>lastBrakeThermal[Index(c)];
        private readonly SpatialTirePressure.State[] tirePressure=new SpatialTirePressure.State[4];
        private readonly double[] tireImpactDamage=new double[4];
        public SpatialTirePressure.State TirePressure(RefinedSuspensionSupport.Corner c)=>tirePressure[Index(c)];
        public SpatialTireCondition.State TireCondition(RefinedSuspensionSupport.Corner c)=>tireCondition[Index(c)];
        public SpatialTireCondition.Result LastTireCondition(RefinedSuspensionSupport.Corner c)=>lastTireCondition[Index(c)];
        public SpatialTireRelaxation TireRelaxationState(RefinedSuspensionSupport.Corner c)=>tireRelaxation[Index(c)];
        private float guardDuration=-1;
        private int guardMinimum;
        public long MaterialGuardEvaluations { get; private set; }
        private int CachedMaterialMinimum(float h)
        {
            // Solver material bounds are immutable for this chassis instance.
            if(h!=guardDuration){guardMinimum=Solver.MinimumMaterialSubsteps(h);guardDuration=h;MaterialGuardEvaluations++;}
            return guardMinimum;
        }
        private const double WheelInertia=RefinedWheelRotation.DefaultInertia,Radius=RefinedUnsprungSuspension.Radius;
#if VECTOR_LAB_RESEARCH_HARNESS
        private bool researchSeedClosed;
        // Initial condition only: no torque injection during a simulated tick.
        internal double SeedResearchRollingSpin()
        {
            if(researchSeedClosed||DetachedWheelCount!=0||BrokenGuideCount!=0)throw new InvalidOperationException("Rolling spin seed requires a fresh rig");
            var values=new double[4];double energy=0;
            for(int i=0;i<4;i++)
            {
                var corner=(RefinedSuspensionSupport.Corner)i;
                double speed=Vector3.Dot(velocity[i],WheelHeading(corner));
                if(!(speed>=0&&speed<=12)||spin[i]!=0)throw new InvalidOperationException("Invalid initial rolling spin state");
                values[i]=speed/TireRadius(i);energy+=.5*WheelInertia*values[i]*values[i];
            }
            Array.Copy(values,spin,4);researchSeedClosed=true;return energy;
        }
#endif
        public const float GuideStiffness=120000f,GuideDamping=1200f,GuideMaxForce=20000f;
        public float GuideStiffnessScale { get; }
        private readonly float guideStiffness,guideDamping;
        private const float InboardWeight=.25f;
        // Strut top: a weighted point between the lower rail mount pair and the
        // real pillar nodes directly above it (1.25 m). The rail pair alone is
        // only 0.04 m above the hub centre, so a small dip flipped the strut
        // axis and the body fell through the wheels. Splitting the impulse with
        // the same weights keeps the resultant force and moment exact.
        public const float StrutUpperWeight=1f/3;
        private static readonly int[,] upperMounts={{30,41},{31,42},{2,37},{3,38}};
        public int UpperMountNode(RefinedSuspensionSupport.Corner c,int slot)
        {
            if(slot<0||slot>1)throw new ArgumentOutOfRangeException(nameof(slot));
            return upperMounts[Index(c),slot];
        }
        // Kept: made anew for every wheel of every substep they were most of what the whole game left for the memory to clear up.
        private NodeBeamSolver stateOf;private Func<int,Vector3> localState,velocityState;
        private void KeepStates(){if(stateOf==Solver)return;localState=Solver.LocalPosition;velocityState=Solver.Velocity;stateOf=Solver;}
        private Func<int,Vector3> LocalState{get{KeepStates();return localState;}}
        private Func<int,Vector3> VelocityState{get{KeepStates();return velocityState;}}
        private Vector3 StrutTop(int i,Func<int,Vector3> state)
        {
            var c=(RefinedSuspensionSupport.Corner)i;
            var lower=(state(layout.MountNode(c,0))+state(layout.MountNode(c,1)))*.5f;
            var upper=(state(upperMounts[i,0])+state(upperMounts[i,1]))*.5f;
            return lower*(1-StrutUpperWeight)+upper*StrutUpperWeight;
        }
        private readonly float[,] guideRestLength=new float[4,2];
        private readonly GuideSample[,] guides=new GuideSample[4,2];
        // Optional synthetic failure threshold, not calibrated component strength.
        public const float GuideBreakStrain=.12f;
        public enum FailureCause { None, Overstrain, AnchorLost, Commanded }
        public readonly struct GuideFailure
        {
            public readonly FailureCause Cause;
            public readonly float Strain;
            public readonly double Time;
            public GuideFailure(FailureCause cause,float strain,double time){Cause=cause;Strain=strain;Time=time;}
        }
        // For driving: links first bend and leave the wheel crooked, and only a very hard blow tears them;
        // a wheel that is off is a solid disc instead of an upright rolling point.
        public bool HubsBend;
        // LinkForce is what one link carries before it gives way, N.
        public const float LinkBends=.05f,LinkTears=.45f,LinkForce=75000;
        // Wheel turned out by bent links (radians) at most, and by a torn one.
        public const float BentToe=.16f,TornToe=.26f;
        private readonly float[] toe=new float[4],lean=new float[4];
        private readonly SpatialLooseWheel[] loose=new SpatialLooseWheel[4];
        private readonly Vector3[] looseKick=new Vector3[4],looseShift=new Vector3[4];
        public SpatialLooseWheel Loose(int i)=>loose[i];
        // Turned to the right, radians.
        public float Toe(RefinedSuspensionSupport.Corner c)=>toe[Index(c)];
        // How much of its load a bent wheel drags with, 0 for a sound one.
        public double Rub(int i)=>detached[i]?0:SpatialCrashStop.Rub(toe[i],lean[i],Vector3.Dot(hub[i]-StrutTop(i,LocalState),RailForward(i)));
        // How far a wheel that still hangs on its links can go against the body: up to the bump stop,
        // inwards, outwards and along the car. Without this a hard blow folded it under the floor.
        public const float LeastStrut=.17f,MostInwards=.09f,MostOutwards=.14f,MostAlong=.26f;
        // How far a hub drops below its place at rest before the damper holds it.
        public const float Rebound=.09f;
        // What the stops held back in the last tick, N s; more than this in one tick shears a link off.
        public const float StopShears=125;
        private readonly float[] stopped=new float[4];
        private readonly double[] sheared=new double[4];
        public float HardestStop { get; private set; }
        // Jammed: the tire presses on the cabin as well. Then the stops only hold and do not push back, or the two would shake
        // the wheel between them until it came off a car that had long been standing.
        private void HoldHub(int i,float dt,bool jammed)
        {
            if(detached[i])return;
            var c=(RefinedSuspensionSupport.Corner)i;int a=layout.MountNode(c,0),b=layout.MountNode(c,1),d=upperMounts[i,0],e=upperMounts[i,1];
            if(!graph.IsAttached(a)||!graph.IsAttached(b))return;
            // All in the frame of the body's own cabin: a car on its side or its roof keeps its wheels as well.
            var ahead=RailForward(i);var up=Attitude().Up;var side=Vector3.Cross(up,ahead);if(side.sqrMagnitude<1e-4f)return;side=side.normalized;if(i%2==0)side=side*-1;
            var fore=Vector3.Cross(up,side).normalized;if(Vector3.Dot(fore,ahead)<0)fore=fore*-1;
            // The four places on the body that hold it, taken as one stiff piece that reaches down to the hub: what the hub
            // gets, the body gives at the same point. Given at the top of the strut instead, both made a couple that turned a wreck for ever.
            var held=new Mount(Solver,a,b,d,e);if(!held.Sound)return;
            for(int k=0;k<3;k++)
            {
                var way=k==0?up*-1:k==1?side:fore;float off=Vector3.Dot(hub[i]-StrutTop(i,LocalState),way),over;Vector3 push;
                // Down to the end of the damper, up to the bump stop.
                float longest=freeLength[i]-layout.RestCompression(c)+Rebound;bool slack=k==0&&off>longest;
                if(slack){over=off-longest;push=way*-1;}else if(k==0){over=LeastStrut-off;push=way;}
                else
                {
                    float most=k==1?MostOutwards:MostAlong,least=k==1?-MostInwards:-MostAlong;
                    if(off>most){over=off-most;push=way*-1;}else{over=least-off;push=way;}
                }
                if(over<=0)continue;
                float free=1/WheelMass+held.Gives(hub[i],push);
                float apart=Vector3.Dot(velocity[i]-held.Velocity(hub[i]),push),wish=jammed?0:Math.Min(over*40,2.5f);
                if(apart>=wish)continue;
                var j=push*((wish-apart)/free);velocity[i]+=j/WheelMass;if(!slack)stopped[i]+=j.magnitude;
                held.Push(hub[i],j*-1);
            }
        }
        // Four nodes as one stiff piece: how a point of it moves and gives, and an impulse on such a point shared among them.
        // Neither push nor turn is lost or made.
        private struct Mount
        {
            private readonly NodeBeamSolver solver;private readonly int a,b,c,d;private readonly float mass;private readonly Vector3 middle;
            private Vector3 speed,turn;
            // The inverse of its inertia, by rows.
            private readonly Vector3 row0,row1,row2;
            public readonly bool Sound;
            private int Node(int k)=>k==0?a:k==1?b:k==2?c:d;
            public Mount(NodeBeamSolver solver,int a,int b,int c,int d)
            {
                this.solver=solver;this.a=a;this.b=b;this.c=c;this.d=d;mass=0;middle=speed=turn=row0=row1=row2=Vector3.zero;Sound=false;
                for(int k=0;k<4;k++){int n=k==0?a:k==1?b:k==2?c:d;float inverse=solver.InverseNodeMass(n);if(inverse<=0)return;float m=1/inverse;mass+=m;middle+=solver.LocalPosition(n)*m;speed+=solver.Velocity(n)*m;}
                middle=middle/mass;speed=speed/mass;
                double xx=0,yy=0,zz=0,xy=0,xz=0,yz=0;var spin=Vector3.zero;
                for(int k=0;k<4;k++)
                {
                    int n=k==0?a:k==1?b:k==2?c:d;float m=1/solver.InverseNodeMass(n);var p=solver.LocalPosition(n)-middle;
                    xx+=m*(p.y*p.y+p.z*p.z);yy+=m*(p.x*p.x+p.z*p.z);zz+=m*(p.x*p.x+p.y*p.y);xy-=m*p.x*p.y;xz-=m*p.x*p.z;yz-=m*p.y*p.z;spin+=Vector3.Cross(p,solver.Velocity(n))*m;
                }
                double c00=yy*zz-yz*yz,c01=xz*yz-xy*zz,c02=xy*yz-xz*yy,det=xx*c00+xy*c01+xz*c02,size=(xx+yy+zz)/3;
                if(!(det>1e-5*size*size*size))return;
                row0=new Vector3((float)(c00/det),(float)(c01/det),(float)(c02/det));row1=new Vector3((float)(c01/det),(float)((xx*zz-xz*xz)/det),(float)((xy*xz-xx*yz)/det));
                row2=new Vector3((float)(c02/det),(float)((xy*xz-xx*yz)/det),(float)((xx*yy-xy*xy)/det));turn=new Vector3(Vector3.Dot(row0,spin),Vector3.Dot(row1,spin),Vector3.Dot(row2,spin));Sound=true;
            }
            private Vector3 Turned(Vector3 by)=>new Vector3(Vector3.Dot(row0,by),Vector3.Dot(row1,by),Vector3.Dot(row2,by));
            public Vector3 Velocity(Vector3 at)=>speed+Vector3.Cross(turn,at-middle);
            public float Gives(Vector3 at,Vector3 way){var arm=Vector3.Cross(at-middle,way);return 1/mass+Vector3.Dot(arm,Turned(arm));}
            public void Push(Vector3 at,Vector3 impulse)
            {
                var go=impulse/mass;var spin=Turned(Vector3.Cross(at-middle,impulse));speed+=go;turn+=spin;
                for(int k=0;k<4;k++){int n=Node(k);solver.ApplyImpulse(n,(go+Vector3.Cross(spin,solver.LocalPosition(n)-middle))/solver.InverseNodeMass(n));}
            }
        }
        private readonly float[,] bentLength=new float[4,2];
        private void Bend(int i,int slot,float length)
        {
            float first=guideRestLength[i,slot],give=length-bentLength[i,slot],most=LinkBends*first;
            if(Math.Abs(give)>most)bentLength[i,slot]+=give-Math.Sign(give)*most;
        }
        private void Skew(int i)
        {
            // Slot 1 lies ahead at the front, slot 0 at the rear.
            int ahead=i<2?1:0;float Out(int slot)=>guideFailures[i,slot].Cause!=FailureCause.None?0:bentLength[i,slot]-guideRestLength[i,slot];
            bool torn=guideFailures[i,0].Cause!=FailureCause.None||guideFailures[i,1].Cause!=FailureCause.None;
            // Outwards at the front end turns a left wheel to the left.
            float away=(Out(ahead)-Out(1-ahead))/.35f,aim=torn?guideFailures[i,ahead].Cause!=FailureCause.None?TornToe:-TornToe:Mathf.Clamp(away,-BentToe,BentToe);
            float tilt=torn?.17f:Mathf.Clamp(-(Out(0)+Out(1))*.6f,-.09f,.12f);
            aim*=i%2==0?-1:1;const float step=.03f;toe[i]+=Mathf.Clamp(aim-toe[i],-step,step);lean[i]+=Mathf.Clamp(tilt-lean[i],-step,step);
        }
        // What the wheels that came off do; call after every tick. The box of the car keeps them out of its body.
        internal void MoveLooseWheels(RefinedSpatialRoad road,SpatialObstacleField field,int[] near,Vector3 center,float dt)
        {
            for(int i=0;i<4;i++)
            {
                var w=loose[i];if(w==null)continue;
                w.Push(looseKick[i],looseShift[i]);looseKick[i]=looseShift[i]=Vector3.zero;
                var a=Attitude();var right=Vector3.Cross(a.Up,a.Forward).normalized;var middle=center+a.Up*.02f-a.Forward*.1f;var half=new Vector3(.62f,.3f,1.75f);
                var carSpeed=Solver.Momentum()/Mathf.Max(1,TotalMass-4*WheelMass);
                if(w.Still>=60&&carSpeed.sqrMagnitude>.04f&&(w.Place-center).sqrMagnitude<16)w.Wake();
                if(!w.Clear)
                {
                    var d=w.Place-middle;float reach=w.Reach(right);
                    w.Clear=Math.Abs(Vector3.Dot(d,right))>half.x+reach||Math.Abs(Vector3.Dot(d,a.Forward))>half.z+(float)Radius||Math.Abs(Vector3.Dot(d,a.Up))>half.y+(float)Radius;
                }
                int count=field!=null?field.Select(w.Place.x,w.Place.z,2,near):obstacles.Length;
                w.Step(dt,at=>
                {
                    if(road==null)return(new Vector3(at.x,0,at.z),Vector3.up);
                    if(road.Terrain==null){var s=road.At(at);return(s.Point,s.Normal);}
                    double y=road.Terrain.Height(at.x,at.y,at.z,out double dx,out double dz);
                    return(new Vector3(at.x,(float)y,at.z),new Vector3((float)-dx,1,(float)-dz).normalized);
                },wheel=>
                {
                    for(int b=0;b<count;b++)
                    {
                        var box=field!=null?field.Box(near[b]):worldObstacles[b];if(box==null)continue;
                        wheel.Box((box.Min+box.Max)*.5f,(box.Max-box.Min)*.5f,new Vector3(1,0,0),new Vector3(0,1,0),new Vector3(0,0,1),box.Velocity);
                    }
                    if(wheel.Clear)wheel.Box(middle,half,right,a.Up,a.Forward,carSpeed);
                });
                hub[i]=w.Place-Solver.Origin;velocity[i]=w.Speed;spin[i]=w.Spin;detachedForward[i]=w.Ahead;detachedVisualPose[i]=w.Pose;
            }
        }
        private readonly GuideFailure[,] guideFailures=new GuideFailure[4,2];
        private readonly bool[] detached=new bool[4];
        private readonly Vector3[] detachedForward=new Vector3[4];
        private readonly SpatialWheelPose[] detachedVisualPose=new SpatialWheelPose[4];
        private readonly bool guidesOn;
        public bool Breakable { get; private set; }
        // Hubs may tear off here, or no longer. What has begun to break stays breakable.
        internal void MayBreak(bool on){if(on==Breakable||on&&!guidesOn)return;if(!on)for(int i=0;i<4;i++)for(int slot=0;slot<2;slot++)if(guideFailures[i,slot].Cause!=FailureCause.None)return;Breakable=on;}
        public bool ExperimentalCamberTraction { get; }
        public bool ExperimentalLoadSensitivity { get; }
        public bool ExperimentalTireRelaxation { get; }
        public bool ExperimentalLowSpeedTraction { get; }
        public bool ExperimentalLowSpeedBrakeCoupling { get; }
        public int LastCoupledBrakeContacts { get; private set; }
        public bool ExperimentalMechanicalParking { get; }
        private readonly SpatialMechanicalParkingBrake.State initialParkingLeft,initialParkingRight;
        private readonly SpatialMechanicalParkingBrake.State[] parkingCable=new SpatialMechanicalParkingBrake.State[4];
        private readonly double[] parkingLoss=new double[4],parkingUsed=new double[4],parkingPeakTorque=new double[4];
        public double LastMechanicalParkingLoss=>parkingLoss[2]+parkingLoss[3];
        public double LastMechanicalParkingLossAt(RefinedSuspensionSupport.Corner c)=>parkingLoss[Index(c)];
        public double LastMechanicalParkingImpulse(RefinedSuspensionSupport.Corner c)=>parkingUsed[Index(c)];
        public double LastMechanicalParkingTorque(RefinedSuspensionSupport.Corner c)=>parkingPeakTorque[Index(c)];
        public SpatialMechanicalParkingBrake.State ParkingCable(RefinedSuspensionSupport.Corner c)=>parkingCable[Index(c)];
        public bool MechanicalParkingRequested { get; private set; }
        private void ClearParkingDiagnostics()
        {
            Array.Clear(parkingLoss,0,4);Array.Clear(parkingUsed,0,4);Array.Clear(parkingPeakTorque,0,4);
        }
        // Reference toggle for deterministic benchmark comparisons only.
        public bool AdaptiveLowSpeedBrakePasses { get; set; }=true;
        public int LastCoupledBrakePasses { get; private set; }
        public int LastCoupledBrakeContactEvaluations { get; private set; }
        public int LastCoupledBrakeEvaluations { get; private set; }
        public int LastCoupledBrakeFixedPoints { get; private set; }
        public int LastCoupledBrakeBudgetStops { get; private set; }
        public double LastCoupledBrakePeakSlip { get; private set; }
        private void ResetCoupledBrakeDiagnostics()
        {
            LastCoupledBrakeContacts=LastCoupledBrakePasses=LastCoupledBrakeContactEvaluations=LastCoupledBrakeEvaluations=0;
            LastCoupledBrakeFixedPoints=LastCoupledBrakeBudgetStops=0;LastCoupledBrakePeakSlip=0;
        }
        public int LastLowSpeedContacts { get; private set; }
        public int LastLowSpeedSaturated { get; private set; }
        public double LastLowSpeedPeakWeight { get; private set; }
        public bool ExperimentalTireCondition { get; }
        public bool ExperimentalTirePressure { get; }
        public bool ExperimentalPressureMechanics { get; }
        public bool ExperimentalBrakeThermal { get; }
        public bool ExperimentalBrakeWear { get; }
        public bool ExperimentalBrakeHydraulics { get; }
        public bool ExperimentalBrakeFluid { get; }
        public bool ExperimentalBrakePressure { get; }
        public bool ExperimentalAbsValve { get; }
        public bool ExperimentalEbd { get; }
        public bool ExperimentalEsc { get; }
        public bool ExperimentalDriftMode { get; }
        public bool DriftModeActive { get; private set; }
        private readonly bool initialDriftMode;
        // Called between physics ticks. Only the policy selection changes;
        // no reset of mechanical, thermal, brake or assist history.
        public bool SetDriftMode(bool active)
        {
            if(active&&!ExperimentalDriftMode)return false;
            if(DriftModeActive!=active)
            {
                DriftModeActive=active;
                LastDriftAllowance=driftSliceAllowance=0;
            }
            return true;
        }
        public double LastDriftAllowance { get; private set; }
        private double driftSliceAllowance;
        public bool ExperimentalRsc { get; }
        public bool ExperimentalRscBrake { get; }
        public bool ExperimentalAssistStabilization { get; }
        public bool ExperimentalAssistFailsafe { get; }
        public SpatialAssistFailsafe.Status LastAssistStatus { get; private set; }
        public SpatialAssistFault LastAssistFaults { get; private set; }
        private static readonly int[] assistReferenceNodes={7,8,14,15,21,22};
        private readonly double[] assistNominalLengths=new double[15],assistSurface=new double[4];
        // Reference path remains available for exact A/B validation. Cache
        // lifetime is one AssistStatus call, never across coupling slices.
        public bool ReuseAssistSamples { get; set; }=true;
        public int LastAssistSurfaceEvaluations { get; private set; }
        public int LastAssistNominalEvaluations { get; private set; }
        private double SampleAssistSurface(int i,RefinedTireDrive.Command command)
        {
            LastAssistSurfaceEvaluations++;
            var support=samples[i];
            double surface=EffectiveTireSurface(i,support.GroundForce,Math.Min(2,command.Surface*support.SurfaceGrip));
            if(!ExperimentalSlidingGripAssist)return surface;
            var forward=RailForward(i);var normal=support.GroundNormal;
            forward-=normal*Vector3.Dot(forward,normal);
            if(!support.Attached||detached[i]||forward.sqrMagnitude<=1e-6f)return 0;
            forward=forward.normalized;
            double angle=command.SteerDegrees*Math.PI/180;
            if(angle!=0)forward=(forward*(float)Math.Cos(angle)+Vector3.Cross(normal,forward)*(float)Math.Sin(angle)).normalized;
            double factor=slidingGrip[i].CurrentFactor(Vector3.Dot(velocity[i],forward),
                Vector3.Dot(velocity[i],Vector3.Cross(normal,forward)),support.GroundForce,surface);
            LastAssistMinimumGripFactor=Math.Min(LastAssistMinimumGripFactor,factor);
            return surface*factor;
        }
        // Pairwise cabin lengths detect significant deformation even if the
        // damaged reference nodes remain graph-connected.
        private bool AssistReferencesValid()
        {
            int pair=0;
            for(int a=0;a<assistReferenceNodes.Length;a++)
            {
                int i=assistReferenceNodes[a];
                if(!graph.IsAttached(i))return false;
                for(int b=a+1;b<assistReferenceNodes.Length;b++)
                {
                    int j=assistReferenceNodes[b];
                    double nominal=assistNominalLengths[pair++];
                    if(!ReuseAssistSamples){LastAssistNominalEvaluations++;nominal=(Model.Node(i).Position-Model.Node(j).Position).magnitude;}
                    double current=(Solver.LocalPosition(i)-Solver.LocalPosition(j)).magnitude;
                    if(!SpatialAssistFailsafe.ReferenceLengthValid(current,nominal))return false;
                }
            }
            for(int w=0;w<4;w++)
            for(int j=0;j<2;j++)
                if(!graph.IsAttached(layout.MountNode((RefinedSuspensionSupport.Corner)w,j)))return false;
            return true;
        }
        private SpatialAssistFailsafe.Status AssistStatus(RefinedTireDrive.Command[] commands)
        {
            int support=0,brake=0,traction=0;
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                if(samples[i].Attached&&EffectiveBrakeFactor(c)>=SpatialAssistFailsafe.MinimumBrakeFactor)brake|=1<<i;
                if(!samples[i].Attached||samples[i].GroundForce<=100)continue;
                support|=1<<i;
                if(commands!=null)
                {
                    double surface=SampleAssistSurface(i,commands[i]);
                    if(ReuseAssistSamples)assistSurface[i]=surface;
                    if(surface>0)traction|=1<<i;
                }
            }
            return SpatialAssistFailsafe.Evaluate(commands!=null,DetachedWheelCount!=0,BrokenGuideCount!=0,
                AssistReferencesValid(),support,brake,traction);
        }
        private SpatialAssistRelease escRelease,rscRelease;
        private int rscHeldMask;
        public double EscFilteredFactor=>escRelease.Factor;
        public double RscFilteredFactor=>rscRelease.Factor;
        public double EscReleaseHold=>escRelease.HoldRemaining;
        public double RscReleaseHold=>rscRelease.HoldRemaining;
        public SpatialRscController.BrakeResult LastRscBrake { get; private set; }
        public bool LastRscSuppressedEsc { get; private set; }
        private SpatialRscController.BrakeRequest coordinatedBrake;
        private readonly double[] rscAddedTorque=new double[4],combinedServicePeak=new double[4];
        public double LastRscAddedTorque(RefinedSuspensionSupport.Corner c)=>rscAddedTorque[Index(c)];
        public SpatialRscController.Result LastRsc { get; private set; }
        public SpatialRoadEquilibrium.Result InitialRoadEquilibrium { get; private set; }
        public bool ExperimentalEscRoadFrame { get; }
        public SpatialEscRoadFrame.Result LastEscRoadFrame { get; private set; }
        private SpatialRscRoadFrame.Quality sharedRoadQuality;
        private Vector3 sharedRoadNormal;
        private void SampleAssistRoadNormal()
        {
            sharedRoadNormal=Vector3.zero;
            int mask=0;
            for(int i=0;i<4;i++)
            {
                if(samples[i].GroundForce>0&&samples[i].GroundNormal.y<SpatialRscRoadFrame.MinimumUp)
                {sharedRoadQuality=SpatialRscRoadFrame.Quality.ExcessSlope;return;}
                if(samples[i].Attached&&samples[i].GroundForce>100)mask|=1<<i;
            }
            sharedRoadQuality=SpatialRscRoadFrame.TryNormal(mask,samples[0].GroundNormal,samples[1].GroundNormal,
                samples[2].GroundNormal,samples[3].GroundNormal,out sharedRoadNormal);
        }
        public bool ExperimentalRscRoadFrame { get; }
        public SpatialRscRoadFrame.Result LastRscRoadFrame { get; private set; }
        private bool rscRoadHistory;
        private double rscPreviousBank;
        private void ResetRscRoadFrame()
        {
            LastRscRoadFrame=default;rscRoadHistory=false;rscPreviousBank=0;
        }
        public double LastRscAppliedEngineFactor { get; private set; }=1;
        public double LastRscRejectedAxleAngularImpulse { get; private set; }
        public SpatialEscController.Result LastEsc { get; private set; }
        private SpatialEscController.Result escSlice;
        // Minimum factor actually passed to positive propulsion this tick.
        public double LastEscAppliedEngineFactor { get; private set; }=1;
        // Positive external axle request removed before differential/TCS (Nms).
        // Not an energy loss; physical engine throttle reduction has no equivalent axle command.
        public double LastEscRejectedAxleAngularImpulse { get; private set; }
        private readonly double[] escAddedTorque=new double[4];
        public double LastEscAddedTorque(RefinedSuspensionSupport.Corner c)=>escAddedTorque[Index(c)];
        public bool ExperimentalAbs { get; }
        public bool ExperimentalTcs { get; }
        public bool TcsLaunchCompensation { get; }
        // Road cars pull away with all the grip there is; the research car keeps its first controller.
        public bool TcsWholeFriction { get; set; }
        // Sliding on purpose: the driven wheels may turn this share faster than the road passes, instead of just not slipping. 0 is off.
        public double WheelspinShare { get; set; }
        public double PhysicalEngineOmega { get; private set; }=SpatialEngineClutch.IdleOmega;
        public bool PhysicalEngineRunning { get; private set; }=true;
        private double lowEngineSpeedSeconds;
        public int BrokenGuideCount { get; private set; }
        public int DetachedWheelCount { get; private set; }
        // Slices in which a tire pressed on the cabin since the last reset.
        public int WheelCabinHits { get; private set; }
        public double WheelCabinImpulse { get; private set; }
        public float WheelCabinClearance(RefinedSuspensionSupport.Corner c)
        {int i=Index(c);return SpatialWheelCabinContact.Clearance(Solver,hub[i],WheelAxis(i),TireRadius(i));}
        public bool Guided { get; }
        public bool GroundContact { get; }
        public NodeBeamSolver Solver { get; }
        public RefinedFrontChassis Model { get; }
        // For driving: the sheets of a whole car do not ring either, and pushing against something does not keep them swinging.
        public bool SteadyBody;
        public float TotalMass=>layout.TotalMass+4*WheelMass;
        public readonly struct Sample
        {
            public readonly Vector3 Mount,Hub,Axis,ForceOnBody,GroundNormal,ExtraGroundForce;
            public readonly float Compression,GroundForce,SurfaceGrip;
            public readonly bool Attached;
            public Sample(Vector3 mount,Vector3 hub,Vector3 axis,Vector3 force,float compression,float ground,bool attached,Vector3 normal,float grip,Vector3 extraGroundForce=default)
            {Mount=mount;Hub=hub;Axis=axis;ForceOnBody=force;Compression=compression;GroundForce=ground;Attached=attached;GroundNormal=normal;SurfaceGrip=grip;ExtraGroundForce=extraGroundForce;}
        }
        // A compliant axial link between the hub and a weighted point on
        // two real chassis nodes. The same weights distribute its reaction.
        public readonly struct GuideSample
        {
            public readonly Vector3 Anchor,Hub,ForceOnHub;
            public readonly float Extension,Length,RestLength;
            public readonly bool Attached;
            public GuideSample(Vector3 anchor,Vector3 hub,Vector3 force,float length,float rest,bool attached)
            {Anchor=anchor;Hub=hub;ForceOnHub=force;Length=length;RestLength=rest;Extension=length-rest;Attached=attached;}
        }
        // Actual per-corner ground normal forces, never redistributed by a heuristic.
        public readonly struct WheelLoads
        {
            public readonly float FrontLeft,FrontRight,RearLeft,RearRight;
            public WheelLoads(float fl,float fr,float rl,float rr)
            {FrontLeft=fl;FrontRight=fr;RearLeft=rl;RearRight=rr;}
            public float Front=>FrontLeft+FrontRight;
            public float Rear=>RearLeft+RearRight;
            public float Left=>FrontLeft+RearLeft;
            public float Right=>FrontRight+RearRight;
            public float Total=>Front+Rear;
            public float FrontFraction=>Total>1e-5f?Front/Total:0;
            public float RightFraction=>Total>1e-5f?Right/Total:0;
        }
        public readonly struct BodyAttitude
        {
            public readonly Vector3 Forward,Right,Up;
            public readonly float PitchDegrees,RollDegrees;
            public BodyAttitude(Vector3 forward,Vector3 right,Vector3 up,float pitch,float roll)
            {Forward=forward;Right=right;Up=up;PitchDegrees=pitch;RollDegrees=roll;}
        }
        // Frame from real body points: positive pitch = nose up,
        // positive roll = right side up. Both independent of world yaw.
        public static BodyAttitude MeasureAttitude(Vector3 front,Vector3 rear,Vector3 right,Vector3 left)
        {
            var longitudinal=front-rear;var lateral=right-left;
            if(!Finite(longitudinal)||!Finite(lateral)||longitudinal.sqrMagnitude<1e-6f)
                throw new ArgumentException("Invalid longitudinal body reference");
            var f=longitudinal.normalized;
            var projected=lateral-f*Vector3.Dot(lateral,f);
            if(projected.sqrMagnitude<1e-6f)throw new ArgumentException("Degenerate lateral body reference");
            var r=projected.normalized;var u=Vector3.Cross(f,r).normalized;
            float pitch=Mathf.Atan2(f.y,Mathf.Sqrt(f.x*f.x+f.z*f.z))*Mathf.Rad2Deg;
            float roll=Mathf.Atan2(r.y,u.y)*Mathf.Rad2Deg;
            return new BodyAttitude(f,r,u,pitch,roll);
        }
        public BodyAttitude Attitude()
        {
            // Central cabin rings, not deforming bumper tips or wheel hubs.
            Vector3 front=(Solver.LocalPosition(21)+Solver.LocalPosition(22))*.5f;
            Vector3 rear=(Solver.LocalPosition(7)+Solver.LocalPosition(8))*.5f;
            Vector3 right=(Solver.LocalPosition(8)+Solver.LocalPosition(15)+Solver.LocalPosition(22))/3f;
            Vector3 left=(Solver.LocalPosition(7)+Solver.LocalPosition(14)+Solver.LocalPosition(21))/3f;
            return MeasureAttitude(front,rear,right,left);
        }
        public WheelLoads InstantaneousLoads(float[] groundHeights)
        {
            if(groundHeights==null||groundHeights.Length!=4)throw new ArgumentException("Expected four ground heights");
            return new WheelLoads(Evaluate(RefinedSuspensionSupport.Corner.FrontLeft,groundHeights[0]).GroundForce,
                Evaluate(RefinedSuspensionSupport.Corner.FrontRight,groundHeights[1]).GroundForce,
                Evaluate(RefinedSuspensionSupport.Corner.RearLeft,groundHeights[2]).GroundForce,
                Evaluate(RefinedSuspensionSupport.Corner.RearRight,groundHeights[3]).GroundForce);
        }
        public readonly struct Tick
        {
            public readonly Vector3 SpringImpulse,GroundImpulse,GravityImpulse,GuideImpulseOnBody,TireImpulse,BodyContactImpulse;
            public readonly double DriveWork,TireLoss,BrakeLoss,MaxAngularResidual,DifferentialLoss,RearInputAngularImpulse,RejectedAxleAngularImpulse,MaxDifferentialResidual;
            public readonly WheelLoads MeanLoads;
            public readonly int CurbCcdHits;
            public readonly double CurbCcdLoss,PressureRollingLoss;
            public readonly double PressureElasticBefore,PressureElasticAfter;
            public double PressureElasticRelease=>PressureElasticBefore-PressureElasticAfter;
            public readonly Vector3 BodyTerrainImpulse;
            public readonly int BodyTerrainHits;
            public readonly double BodyTerrainWork;
            public readonly float BodyTerrainMaxPenetration;
            public readonly Vector3 BodyTerrainFrictionImpulse;
            public readonly double BodyTerrainNormalWork,BodyTerrainFrictionLoss;
            public readonly bool BodyTerrainEnergyAudited;
            public readonly double BodyTerrainElasticStart,BodyTerrainElasticEnd,BodyTerrainNormalResidual,BodyTerrainMaxPositiveSliceResidual;
            public readonly int AbsWheelMask,AbsInterventions;
            public readonly double AbsReleasedAngularImpulse;
            public readonly int TcsWheelMask,TcsInterventions;
            public readonly double TcsCutAngularImpulse,TcsRejectedAxleAngularImpulse;
            public readonly bool PhysicalPowertrain;
            public readonly double EngineCombustionWork,EngineDragLoss,EngineClutchLoss,EngineEnergyResidual,EngineMaxSliceResidual;
            public readonly double EngineStarterWork,EngineGearLoss,EngineFinalDriveLoss;
            public readonly int EngineStalls,EngineStarts,EngineStarterSlices;
            public readonly double FrontAligningImpulse,FrontLeftCurbImpulse,FrontRightCurbImpulse;
            public readonly float AttachedFrontLeftLoad,AttachedFrontRightLoad;
            // Hub share is already inside GroundImpulse (like curb reactions),
            // body share inside BodyContactImpulse. Do not add them again.
            public readonly Vector3 ObstacleHubImpulse,ObstacleBodyImpulse;
            public readonly int ObstacleHubHits;
            public readonly double ObstacleHubLoss;
            public Tick(Vector3 spring,Vector3 ground,Vector3 gravity,Vector3 guide=default,Vector3 tire=default,double driveWork=0,double tireLoss=0,double brakeLoss=0,double angular=0,WheelLoads meanLoads=default,Vector3 bodyContact=default,double differentialLoss=0,double rearInput=0,double rejected=0,double differentialResidual=0,int curbCcdHits=0,double curbCcdLoss=0,Vector3 bodyTerrainImpulse=default,int bodyTerrainHits=0,double bodyTerrainWork=0,float bodyTerrainMaxPenetration=0,Vector3 bodyTerrainFrictionImpulse=default,double bodyTerrainFrictionLoss=0,
                bool bodyTerrainEnergyAudited=false,double bodyTerrainElasticStart=0,double bodyTerrainElasticEnd=0,double bodyTerrainMaxPositiveSliceResidual=0,
                int absWheelMask=0,int absInterventions=0,double absReleasedAngularImpulse=0,
                int tcsWheelMask=0,int tcsInterventions=0,double tcsCutAngularImpulse=0,double tcsRejectedAxleAngularImpulse=0,
                bool physicalPowertrain=false,double engineCombustionWork=0,double engineDragLoss=0,double engineClutchLoss=0,
                double engineEnergyResidual=0,double engineMaxSliceResidual=0,
                double engineStarterWork=0,int engineStalls=0,int engineStarts=0,int engineStarterSlices=0,double engineGearLoss=0,double engineFinalDriveLoss=0,
                double frontAligningImpulse=0,double frontLeftCurbImpulse=0,double frontRightCurbImpulse=0,
                float attachedFrontLeftLoad=0,float attachedFrontRightLoad=0,double pressureRollingLoss=0,
                double pressureElasticBefore=0,double pressureElasticAfter=0,
                Vector3 obstacleHubImpulse=default,int obstacleHubHits=0,double obstacleHubLoss=0,Vector3 obstacleBodyImpulse=default)
            {ObstacleHubImpulse=obstacleHubImpulse;ObstacleHubHits=obstacleHubHits;ObstacleHubLoss=obstacleHubLoss;ObstacleBodyImpulse=obstacleBodyImpulse;
                FrontAligningImpulse=frontAligningImpulse;FrontLeftCurbImpulse=frontLeftCurbImpulse;FrontRightCurbImpulse=frontRightCurbImpulse;
                AttachedFrontLeftLoad=attachedFrontLeftLoad;AttachedFrontRightLoad=attachedFrontRightLoad;PressureRollingLoss=pressureRollingLoss;
                PressureElasticBefore=pressureElasticBefore;PressureElasticAfter=pressureElasticAfter;
                EngineGearLoss=engineGearLoss;EngineFinalDriveLoss=engineFinalDriveLoss;
                EngineStarterWork=engineStarterWork;EngineStalls=engineStalls;EngineStarts=engineStarts;EngineStarterSlices=engineStarterSlices;
                PhysicalPowertrain=physicalPowertrain;EngineCombustionWork=engineCombustionWork;EngineDragLoss=engineDragLoss;
                EngineClutchLoss=engineClutchLoss;EngineEnergyResidual=engineEnergyResidual;EngineMaxSliceResidual=engineMaxSliceResidual;
                TcsWheelMask=tcsWheelMask;TcsInterventions=tcsInterventions;TcsCutAngularImpulse=tcsCutAngularImpulse;
                TcsRejectedAxleAngularImpulse=tcsRejectedAxleAngularImpulse;AbsWheelMask=absWheelMask;AbsInterventions=absInterventions;AbsReleasedAngularImpulse=absReleasedAngularImpulse;
                BodyTerrainEnergyAudited=bodyTerrainEnergyAudited;BodyTerrainElasticStart=bodyTerrainElasticStart;
                BodyTerrainElasticEnd=bodyTerrainElasticEnd;BodyTerrainMaxPositiveSliceResidual=bodyTerrainMaxPositiveSliceResidual;
                BodyTerrainNormalResidual=bodyTerrainEnergyAudited?bodyTerrainElasticEnd-bodyTerrainElasticStart+bodyTerrainWork+bodyTerrainFrictionLoss:0;
                BodyTerrainFrictionImpulse=bodyTerrainFrictionImpulse;BodyTerrainFrictionLoss=bodyTerrainFrictionLoss;
                BodyTerrainNormalWork=bodyTerrainWork+bodyTerrainFrictionLoss;BodyTerrainImpulse=bodyTerrainImpulse;BodyTerrainHits=bodyTerrainHits;BodyTerrainWork=bodyTerrainWork;
                BodyTerrainMaxPenetration=bodyTerrainMaxPenetration;CurbCcdHits=curbCcdHits;CurbCcdLoss=curbCcdLoss;SpringImpulse=spring;GroundImpulse=ground;GravityImpulse=gravity;GuideImpulseOnBody=guide;TireImpulse=tire;
                DriveWork=driveWork;TireLoss=tireLoss;BrakeLoss=brakeLoss;MaxAngularResidual=angular;MeanLoads=meanLoads;BodyContactImpulse=bodyContact;DifferentialLoss=differentialLoss;
                RearInputAngularImpulse=rearInput;RejectedAxleAngularImpulse=rejected;MaxDifferentialResidual=differentialResidual;}
        }
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        private static int Index(RefinedSuspensionSupport.Corner c)
        {int i=(int)c;if(i<0||i>=4)throw new ArgumentOutOfRangeException(nameof(c));return i;}
        public RefinedSpatialSuspension(bool guided=false,bool groundContact=false,float initialRollDegrees=0,float initialClearance=0,bool breakable=false,bool drivingSupports=false,float guideStiffnessScale=1,bool experimentalCamberTraction=false,bool experimentalAbs=false,bool experimentalTcs=false,bool tcsLaunchCompensation=true,bool experimentalStructuralPowertrain=false,bool experimentalLoadSensitivity=false,bool experimentalTireRelaxation=false,bool experimentalTireCondition=false,bool experimentalTirePressure=false,bool experimentalPressureMechanics=false,bool experimentalBrakeThermal=false,SpatialBrakeThermal.State initialBrakeHeat=default,bool experimentalBrakeWear=false,SpatialBrakeWear.State initialBrakeWear=default,bool experimentalBrakeHydraulics=false,
            SpatialBrakeHydraulics.State initialCircuitA=default,SpatialBrakeHydraulics.State initialCircuitB=default,
            bool experimentalBrakeFluid=false,SpatialBrakeFluid.State initialFluidA=default,SpatialBrakeFluid.State initialFluidB=default,
            bool experimentalBrakePressure=false,bool experimentalAbsValve=false,bool experimentalEbd=false,bool experimentalEsc=false,bool experimentalRsc=false,bool experimentalRscBrake=false,bool experimentalAssistStabilization=false,bool experimentalAssistFailsafe=false,bool experimentalRscRoadFrame=false,bool experimentalEscRoadFrame=false,RefinedSpatialRoad initialRoad=null,bool settleInitialRoad=false,bool experimentalLowSpeedTraction=false,bool experimentalLowSpeedBrakeCoupling=false,bool experimentalMechanicalParking=false,
            SpatialMechanicalParkingBrake.State initialParkingLeft=default,SpatialMechanicalParkingBrake.State initialParkingRight=default,bool experimentalSlidingGrip=false,bool experimentalSlidingGripAssist=false,bool experimentalLsdCondition=false,SpatialLsdCondition.State initialLsdCondition=default,bool experimentalDriftMode=false,bool startInDriftMode=true,
            StaticBoxContact[] obstacles=null,bool yieldingStructure=false,CarSpec car=null)
        {
            // Null or empty keeps the original solver construction and hub path.
            this.obstacles=obstacles==null?Array.Empty<StaticBoxContact>():(StaticBoxContact[])obstacles.Clone();
            worldObstacles=(StaticBoxContact[])this.obstacles.Clone();hubReceived=new Vector3[this.obstacles.Length];
            foreach(var box in this.obstacles)if(box==null)throw new ArgumentException("Null obstacle");
            var solverBoxes=this.obstacles.Length>0?this.obstacles:null;
            ExperimentalLoadSensitivity=experimentalLoadSensitivity;ExperimentalTireRelaxation=experimentalTireRelaxation;
            ExperimentalSlidingGrip=experimentalSlidingGrip;
            if(!experimentalLsdCondition&&(initialLsdCondition.Heat!=0||initialLsdCondition.Wear!=0))
                throw new ArgumentException("Initial LSD condition requires enabled condition model");
            ExperimentalLsdCondition=experimentalLsdCondition;this.initialLsdCondition=initialLsdCondition;LsdCondition=initialLsdCondition;
            if(experimentalSlidingGripAssist&&!experimentalSlidingGrip)throw new ArgumentException("Sliding grip assist requires sliding grip");
            ExperimentalSlidingGripAssist=experimentalSlidingGripAssist;
            if(experimentalDriftMode&&(!experimentalEsc||!experimentalTcs||!experimentalAssistFailsafe||
                !experimentalEscRoadFrame||!experimentalSlidingGripAssist))
                throw new ArgumentException("Drift mode requires ESC, TCS, road frame, failsafe and grip-aware assist");
            ExperimentalDriftMode=experimentalDriftMode;
            initialDriftMode=experimentalDriftMode&&startInDriftMode;DriftModeActive=initialDriftMode;
            ExperimentalLowSpeedTraction=experimentalLowSpeedTraction;
            if(!experimentalMechanicalParking&&(initialParkingLeft.CableDamage!=0||initialParkingRight.CableDamage!=0))throw new ArgumentException("Parking damage requires mechanical parking");
            ExperimentalMechanicalParking=experimentalMechanicalParking;this.initialParkingLeft=initialParkingLeft;this.initialParkingRight=initialParkingRight;
            if(experimentalLowSpeedBrakeCoupling&&!experimentalLowSpeedTraction)throw new ArgumentException("Coupled braking requires low speed traction");
            ExperimentalLowSpeedBrakeCoupling=experimentalLowSpeedBrakeCoupling;
            ExperimentalTireCondition=experimentalTireCondition;ExperimentalTirePressure=experimentalTirePressure;
            if(experimentalPressureMechanics&&!experimentalTirePressure)throw new ArgumentException("Pressure mechanics requires pressure state");
            ExperimentalPressureMechanics=experimentalPressureMechanics;
            if(!experimentalBrakeThermal&&initialBrakeHeat.Heat!=0)throw new ArgumentException("Initial brake heat requires brake thermal model");
            ExperimentalBrakeThermal=experimentalBrakeThermal;initialBrakeState=initialBrakeHeat;
            if(experimentalBrakeWear&&!experimentalBrakeThermal)throw new ArgumentException("Brake wear requires thermal model");
            if(!experimentalBrakeWear&&(initialBrakeWear.Wear!=0||initialBrakeWear.HeatDamage!=0||initialBrakeWear.ImpactDamage!=0))
                throw new ArgumentException("Initial brake wear requires wear model");
            ExperimentalBrakeWear=experimentalBrakeWear;initialBrakeWearState=initialBrakeWear;
            if(!experimentalBrakeHydraulics&&(initialCircuitA.Damage!=0||initialCircuitA.LostFraction!=0||
                initialCircuitB.Damage!=0||initialCircuitB.LostFraction!=0))
                throw new ArgumentException("Initial circuit damage requires hydraulic model");
            ExperimentalBrakeHydraulics=experimentalBrakeHydraulics;this.initialCircuitA=initialCircuitA;this.initialCircuitB=initialCircuitB;
            if(experimentalBrakeFluid&&(!experimentalBrakeThermal||!experimentalBrakeHydraulics))
                throw new ArgumentException("Brake fluid requires thermal and hydraulic models");
            if(!experimentalBrakeFluid&&(initialFluidA.Heat!=0||initialFluidB.Heat!=0))
                throw new ArgumentException("Initial fluid heat requires fluid model");
            ExperimentalBrakeFluid=experimentalBrakeFluid;this.initialFluidA=initialFluidA;this.initialFluidB=initialFluidB;
            if(experimentalBrakePressure&&!experimentalBrakeHydraulics)throw new ArgumentException("Brake pressure requires hydraulics");
            ExperimentalBrakePressure=experimentalBrakePressure;
            if(experimentalAbsValve&&(!experimentalBrakePressure||!experimentalAbs))
                throw new ArgumentException("ABS valve requires pressure model and ABS");
            ExperimentalAbsValve=experimentalAbsValve;
            if(experimentalEbd&&(!experimentalBrakePressure||!experimentalAbs))
                throw new ArgumentException("EBD requires pressure model and ABS");
            ExperimentalEbd=experimentalEbd;
            if(experimentalEsc&&!experimentalEbd)throw new ArgumentException("ESC requires EBD, ABS and pressure");
            ExperimentalEsc=experimentalEsc;
            if(experimentalRsc&&!experimentalEsc)throw new ArgumentException("RSC requires ESC");
            ExperimentalRsc=experimentalRsc;
            if(experimentalRscBrake&&!experimentalRsc)throw new ArgumentException("RSC brake requires RSC");
            ExperimentalRscBrake=experimentalRscBrake;
            if(experimentalAssistStabilization&&!experimentalEsc)throw new ArgumentException("Assist stabilization requires ESC");
            ExperimentalAssistStabilization=experimentalAssistStabilization;
            if(experimentalAssistFailsafe&&!experimentalEsc)throw new ArgumentException("Assist failsafe requires ESC");
            ExperimentalAssistFailsafe=experimentalAssistFailsafe;
            if(experimentalRscRoadFrame&&!experimentalRsc)throw new ArgumentException("Road-relative frame requires RSC");
            ExperimentalRscRoadFrame=experimentalRscRoadFrame;
            if(experimentalEscRoadFrame&&!experimentalEsc)throw new ArgumentException("ESC road frame requires ESC");
            ExperimentalEscRoadFrame=experimentalEscRoadFrame;
            ExperimentalCamberTraction=experimentalCamberTraction;ExperimentalAbs=experimentalAbs;ExperimentalTcs=experimentalTcs;TcsLaunchCompensation=tcsLaunchCompensation;
            if(breakable&&!guided)throw new ArgumentException("Breakable hubs require guide links");
            // Stiffer guides for the driving vehicle. Damping scales with the
            // square root so the link damping ratio is unchanged. Explicit
            // stability at the 2.08 ms coupling slice: omega*h ~ 0.5 at 10x.
            if(float.IsNaN(guideStiffnessScale)||guideStiffnessScale<1||guideStiffnessScale>20)
                throw new ArgumentOutOfRangeException(nameof(guideStiffnessScale));
            GuideStiffnessScale=guideStiffnessScale;
            guideStiffness=GuideStiffness*guideStiffnessScale;guideDamping=GuideDamping*(float)Math.Sqrt(guideStiffnessScale);
            Breakable=breakable;guidesOn=guided;
            if(initialRoad!=null&&groundContact)throw new ArgumentException("Road spawn cannot use flat body plane");
            if(settleInitialRoad&&(initialRoad==null||!guided||initialRoad.Shape==RefinedSpatialRoad.Profile.Flat||initialRoad.Shape==RefinedSpatialRoad.Profile.Curb))
                throw new ArgumentException("Static road settlement requires guided nonflat road spawn");
            if(!Finite(initialRollDegrees)||Math.Abs(initialRollDegrees)>180||!Finite(initialClearance)||initialClearance<0||initialClearance>2||
                (!groundContact&&(initialRollDegrees!=0||initialClearance!=0)))throw new ArgumentException("Invalid spatial initial pose");
            Guided=guided;GroundContact=groundContact;
            var model=new RefinedFrontChassis(refineCabinSkin:true,bodyMassScale:RefinedUnsprungSuspension.MassNeutralBodyScale,drivingSupports:drivingSupports,yieldingStructure:yieldingStructure);
            Model=model;
            if(ExperimentalAssistFailsafe)
            {
                int pair=0;
                for(int a=0;a<assistReferenceNodes.Length;a++)
                for(int b=a+1;b<assistReferenceNodes.Length;b++)
                    assistNominalLengths[pair++]=(model.Node(assistReferenceNodes[a]).Position-model.Node(assistReferenceNodes[b]).Position).magnitude;
            }
            layout=new RefinedSuspensionSupport(model,car);
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                for(int slot=0;slot<2;slot++)
                {
                    var lower=model.Node(layout.MountNode(c,slot));var upper=model.Node(upperMounts[i,slot]);
                    if(upper.Fixed||Mathf.Abs(upper.Position.x-lower.Position.x)>1e-4f||
                        Mathf.Abs(upper.Position.z-lower.Position.z)>1e-4f||upper.Position.y<lower.Position.y+.5f)
                        throw new InvalidOperationException("Unsupported upper strut mount layout");
                }
                var mount=StrutTop(i,n=>model.Node(n).Position);
                float preload=layout.RestCompression(c);
                float load=preload*layout.Spring;
                restHub[i]=new Vector3(mount.x,RefinedUnsprungSuspension.Radius-(load+WheelMass*G)/RefinedUnsprungSuspension.TireRate,mount.z);
                float length=mount.y-restHub[i].y;
                if(length<=.001f)throw new InvalidOperationException("Invalid spatial strut rest geometry");
                freeLength[i]=length+preload;
                for(int slot=0;slot<2;slot++)
                {
                    int a=layout.MountNode(c,slot),b=layout.MountNode((RefinedSuspensionSupport.Corner)(i^1),slot);
                    var anchor=model.Node(a).Position*(1-InboardWeight)+model.Node(b).Position*InboardWeight;
                    guideRestLength[i,slot]=(anchor-restHub[i]).magnitude;
                    if(guideRestLength[i,slot]<.1f)throw new InvalidOperationException("Invalid guide rest geometry");
                }
            }
            if(groundContact)
            {
                // Transform chassis and hubs together. Keep original spring/link
                // lengths and masses; only initial pose and ground clearance change.
                var rotation=Quaternion.AngleAxis(initialRollDegrees,Vector3.forward);
                float lift=0;
                if(initialRollDegrees!=0||initialClearance>0)
                {
                    float low=float.PositiveInfinity;
                    for(int i=0;i<model.NodeCount;i++)
                    {
                        var n=model.Node(i);low=Mathf.Min(low,(rotation*n.Position).y-n.Radius);
                    }
                    for(int i=0;i<4;i++)low=Mathf.Min(low,(rotation*restHub[i]).y-(float)Radius);
                    lift=Mathf.Max(0,initialClearance-low);
                    for(int i=0;i<4;i++)restHub[i]=rotation*restHub[i]+Vector3.up*lift;
                }
                Solver=model.CreateSolver(optimized:true,cachePatchBounds:true,groupFaceTravel:true,
                    drivingGround:true,drivingRollDegrees:initialRollDegrees,drivingLift:lift,drivingBoxes:solverBoxes,constrainDrivingBoxes:solverBoxes!=null);
                if(solverBoxes!=null)Solver.RejectSeparatedStaticBoxes=true;
                Solver.RejectSeparatedStaticPlanes=true;Solver.ReuseBendGeometry=true;
            }
            else if(initialRoad!=null&&initialRoad.Shape!=RefinedSpatialRoad.Profile.Flat&&initialRoad.Shape!=RefinedSpatialRoad.Profile.Curb)
            {
                // Rigidly align to the local tangent at the spawn origin.
                // Keep suspension spring/guide rest geometry unchanged.
                var pose=SpatialRoadSpawn.Create(initialRoad,model,restHub);
                if(settleInitialRoad)
                {
                    var tops=new Vector3[4];var anchors=new Vector3[4,2];
                    for(int i=0;i<4;i++)
                    {
                        var c=(RefinedSuspensionSupport.Corner)i;tops[i]=StrutTop(i,n=>model.Node(n).Position);
                        for(int slot=0;slot<2;slot++)
                        {
                            int a=layout.MountNode(c,slot),b=layout.MountNode((RefinedSuspensionSupport.Corner)(i^1),slot);
                            anchors[i,slot]=model.Node(a).Position*(1-InboardWeight)+model.Node(b).Position*InboardWeight;
                        }
                    }
                    InitialRoadEquilibrium=SpatialRoadEquilibrium.Create(initialRoad,model,layout,pose,restHub,tops,anchors,freeLength,guideRestLength,guideStiffness);
                    pose=InitialRoadEquilibrium.Pose;
                    Array.Copy(InitialRoadEquilibrium.Hubs,restHub,4);
                }
                else for(int i=0;i<4;i++)restHub[i]=pose.Transform(restHub[i]);
                Solver=model.CreateSolver(optimized:true,cachePatchBounds:true,groupFaceTravel:true,
                    roadPose:true,drivingRollDegrees:pose.Roll,drivingPitchDegrees:pose.Pitch,drivingLift:pose.Lift,drivingBoxes:solverBoxes,constrainDrivingBoxes:solverBoxes!=null);
                Solver.RejectSeparatedStaticBoxes=true;Solver.RejectSeparatedStaticPlanes=true;Solver.ReuseBendGeometry=true;
            }
            else if(solverBoxes!=null)
            {
                // Same options as the preset below plus the obstacle boxes.
                Solver=model.CreateSolver(optimized:true,cachePatchBounds:true,groupFaceTravel:true,roadPose:true,drivingBoxes:solverBoxes,constrainDrivingBoxes:solverBoxes!=null);
                Solver.RejectSeparatedStaticBoxes=true;Solver.RejectSeparatedStaticPlanes=true;Solver.ReuseBendGeometry=true;
            }
            else Solver=model.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse);
            Solver.CullStaticPairs=true;Solver.CullFaceContacts=true;Solver.ContinueThroughSevereDamage=true;Solver.CarryMotionRounding=true;
            graph=new RefinedComponentGraph(model,Solver);
            if(experimentalStructuralPowertrain)powertrainStructure=new SpatialPowertrainStructure(model,Solver,graph);
            Reset();
            for(int i=0;i<4;i++)foreach(var box in this.obstacles)
                if(SpatialWheelObstacleContact.Clearance(box,hub[i],WheelAxis(i),(float)Radius)<-1e-6f)
                    throw new ArgumentException("Initial wheel overlaps an obstacle");
        }
        private readonly StaticBoxContact[] obstacles,worldObstacles;
        public int ObstacleCount=>obstacles.Length;
        internal StaticBoxContact Obstacle(int i)=>worldObstacles[i];
        // Body and wheels together, since the box was last placed.
        internal Vector3 ObstacleReceived(int i)=>Solver.BoxReceived(i)+hubReceived[i];
        private readonly Vector3[] hubReceived;
        private Vector3 HitMovingBox(int i,int b,StaticBoxContact box,Vector3 axis)
        {
            var shift=Solver.BoxShift(box);
            var contact=SpatialWheelObstacleContact.Resolve(box,hub[i]-shift,velocity[i]-box.Velocity,WheelMass,axis,TireRadius(i),loose[i]==null&&Solver.Middle.HasValue?Solver.Middle.Value-shift:(Vector3?)null);
            if(contact.Correction==0&&contact.Impulse.sqrMagnitude==0)return Vector3.zero;
            hub[i]=contact.Position+shift;velocity[i]=contact.Velocity+box.Velocity;hubReceived[b]-=contact.Impulse;
            return contact.Impulse;
        }
        internal void ReplaceObstacle(int i,StaticBoxContact world)
        {
            Solver.ReplaceBox(i,world);
            worldObstacles[i]=world;obstacles[i]=world.Relative(Solver.Origin);hubReceived[i]=Vector3.zero;
        }
        // Axle direction of the unsteered wheel. Detached wheels keep the last
        // attached heading, like the visual pose.
        private Vector3 WheelAxis(int i)
        {
            var forward=detached[i]?detachedForward[i]:RailForward(i);
            if(loose[i]!=null)return loose[i].Axle;
            var axis=Vector3.Cross(Vector3.up,forward);
            return axis.sqrMagnitude>1e-8f?axis.normalized:Vector3.right;
        }
        public void Reset()
        {
            Solver.Reset();graph.Refresh();powertrainStructure?.Invalidate();
#if VECTOR_LAB_RESEARCH_HARNESS
            researchSeedClosed=false;
#endif
            DriftModeActive=initialDriftMode;
            LsdCondition=initialLsdCondition;LastLsdCondition=default;LastLsdAppliedFactor=1;
            Array.Clear(tireDiagnostics,0,4);ClearTireYaw();
            Array.Copy(worldObstacles,obstacles,obstacles.Length);Array.Clear(hubReceived,0,hubReceived.Length);
            Array.Copy(restHub,hub,4);Array.Clear(velocity,0,4);Array.Clear(spin,0,4);Array.Clear(tireRelaxation,0,4);for(int i=0;i<4;i++)ResetSlidingGrip(i);
            LastLowSpeedContacts=LastLowSpeedSaturated=0;LastLowSpeedPeakWeight=0;ResetCoupledBrakeDiagnostics();
            Array.Clear(tireCondition,0,4);Array.Clear(lastTireCondition,0,4);Array.Clear(tireConditionLoss,0,4);
            Array.Clear(tirePressure,0,4);Array.Clear(tireImpactDamage,0,4);
            for(int i=0;i<4;i++){brakeThermal[i]=initialBrakeState;brakeWear[i]=initialBrakeWearState;}
            Array.Clear(brakeImpactDamage,0,4);
            Array.Clear(parkingCable,0,4);parkingCable[2]=initialParkingLeft;parkingCable[3]=initialParkingRight;
            MechanicalParkingRequested=false;ClearParkingDiagnostics();
            brakeCircuits[0]=initialCircuitA;brakeCircuits[1]=initialCircuitB;Array.Clear(circuitImpact,0,2);
            brakeFluid[0]=initialFluidA;brakeFluid[1]=initialFluidB;Array.Clear(lastBrakeFluid,0,2);
            Array.Clear(brakePressure,0,4);Array.Clear(absValve,0,4);Array.Clear(ebdCutTorque,0,4);
            Array.Clear(escAddedTorque,0,4);LastEsc=escSlice=default;LastEscAppliedEngineFactor=1;LastEscRejectedAxleAngularImpulse=0;
            LastRsc=default;LastRscAppliedEngineFactor=1;LastRscRejectedAxleAngularImpulse=0;
            ResetRscBrake();escRelease.Reset();rscRelease.Reset();rscHeldMask=0;ResetRscRoadFrame();LastEscRoadFrame=default;sharedRoadQuality=default;sharedRoadNormal=Vector3.zero;
            LastAssistStatus=default;LastAssistFaults=SpatialAssistFault.None;
            LastAssistSurfaceEvaluations=LastAssistNominalEvaluations=0;
            LastAssistMinimumGripFactor=LastTcsMinimumGripFactor=1;
            LastDifferentialAbsoluteImpulse=LastDifferentialImpulseBudget=0;
            LastDriftAllowance=driftSliceAllowance=0;
            Array.Clear(lastBrakeThermal,0,4);Array.Clear(brakeThermalLoss,0,4);
            Array.Clear(guideFailures,0,guideFailures.Length);Array.Clear(detached,0,4);
            Array.Clear(detachedForward,0,4);Array.Clear(detachedVisualPose,0,4);
            Array.Clear(toe,0,4);Array.Clear(lean,0,4);Array.Clear(loose,0,4);Array.Clear(looseKick,0,4);Array.Clear(looseShift,0,4);Array.Copy(guideRestLength,bentLength,bentLength.Length);
            BrokenGuideCount=DetachedWheelCount=WheelCabinHits=0;Array.Clear(stopped,0,4);Array.Clear(sheared,0,4);HardestStop=0;WheelCabinImpulse=0;PhysicalEngineOmega=SpatialEngineClutch.IdleOmega;
            PhysicalEngineRunning=true;lowEngineSpeedSeconds=0;
        }
        public Vector3 HubPosition(RefinedSuspensionSupport.Corner c)=>hub[Index(c)]+Solver.Origin;
        // Hubs, guides and obstacles follow the solver's origin. Flat ground
        // and terrain only: the analytic test roads reject a moved origin.
        internal void Face(int quarters){Solver.Face(quarters);for(int i=0;i<4;i++)hub[i]=NodeBeamSolver.Quarter(hub[i],quarters);}
        internal void Put(Vector3 about,float sine,float cosine,Vector3 to,Vector3 speed,float rolling)
        {
            for(int i=0;i<4;i++)
            {
                hub[i]=NodeBeamSolver.Turned(hub[i]+Solver.Origin-about,sine,cosine)+to;velocity[i]=NodeBeamSolver.Turned(velocity[i],sine,cosine)+speed;
                spin[i]=rolling/TireRadius(i);tireRelaxation[i].Reset();ResetSlidingGrip(i);
            }
            Solver.Put(about,sine,cosine,to,speed);for(int i=0;i<4;i++)hub[i]-=Solver.Origin;
            for(int i=0;i<obstacles.Length;i++)obstacles[i]=worldObstacles[i].Relative(Solver.Origin);
        }
        // The whole car, body and wheels, gets this speed more, and turns by so many radians a second.
        internal void Throw(Vector3 speed,Vector3 turn,Vector3 about)
        {
            for(int i=0;i<Model.NodeCount;i++)if(!Model.Node(i).Fixed)Solver.ApplyImpulse(i,(speed+Vector3.Cross(turn,Solver.LocalPosition(i)-about))*Model.Node(i).Mass);
            for(int i=0;i<4;i++)velocity[i]+=speed+Vector3.Cross(turn,hub[i]-about);
        }
        internal void Relocate(Vector3 by)
        {
            if(by.y!=0)throw new ArgumentException("Horizontal only");
            Solver.Relocate(by);for(int i=0;i<obstacles.Length;i++)obstacles[i]=worldObstacles[i].Relative(Solver.Origin);
        }
        internal void ShiftOrigin(Vector3 delta)
        {
            if(delta.y!=0)throw new ArgumentException("Horizontal origin shift only");
            Solver.ShiftOrigin(delta);
            for(int i=0;i<4;i++)hub[i]-=delta;
            for(int i=0;i<obstacles.Length;i++)obstacles[i]=worldObstacles[i].Relative(Solver.Origin);
        }
        public Vector3 HubVelocity(RefinedSuspensionSupport.Corner c)=>velocity[Index(c)];
        public double AngularSpeed(RefinedSuspensionSupport.Corner c)=>spin[Index(c)];
        public double Rpm(RefinedSuspensionSupport.Corner c)=>AngularSpeed(c)*60/(2*Math.PI);
        public Vector3 WheelHeading(RefinedSuspensionSupport.Corner c)
        {
            int i=Index(c);
            var heading=detached[i]?detachedForward[i]:RailForward(i);
            heading.y=0;
            return heading.sqrMagnitude>1e-6f?heading.normalized:Vector3.forward;
        }
        // Read-only geometric estimate from the strut and longitudinal rail.
        // The hub is a point mass, not a rigid upright; this is deliberately
        // separate from the existing tangent-plane traction/contact model.
        public SpatialWheelPose WheelPose(RefinedSuspensionSupport.Corner c)
        {
            int i=Index(c);
            return detached[i]?detachedVisualPose[i]:AttachedWheelPose(i);
        }
        private SpatialWheelPose AttachedWheelPose(int i)
        {
            var pose=SpatialWheelPose.FromGeometry(RailForward(i),StrutTop(i,LocalState)-hub[i]);
            if(toe[i]==0&&lean[i]==0)return pose;
            // The top leans in.
            float inward=i%2==0?1:-1;
            return SpatialWheelPose.FromGeometry(pose.Forward*(float)Math.Cos(toe[i])+pose.Right*(float)Math.Sin(toe[i]),pose.Up+pose.Right*(lean[i]*inward));
        }
        // How far the middle of a tire stays off the ground: its radius, and less once the car lies on its side,
        // where the flat side of the wheel meets the ground.
        private float Standing(int i,Vector3 strut,Vector3 normal)
        {
            float radius=TireRadius(i);if(!HubsBend||Vector3.Dot(strut,normal)>.7f)return radius;
            var axle=Vector3.Cross(Attitude().Up,RailForward(i));if(axle.sqrMagnitude<1e-4f)return radius;
            float flat=Math.Abs(Vector3.Dot(axle.normalized,normal));if(flat<=.6f)return radius;
            float share=Mathf.Clamp01((flat-.6f)/.25f);share=share*share*(3-2*share);
            return radius+(radius*(float)Math.Sqrt(Math.Max(0,1-flat*flat))+SpatialLooseWheel.HalfWidth*flat-radius)*share;
        }
        // Effective rolling contact arm, not a mesh collision or independent camber state.
        private float TireRadius(int i)=>ExperimentalPressureMechanics?SpatialTirePressureMechanics.Radius(tirePressure[i]):(float)Radius;
        private float TireRate(int i)=>ExperimentalPressureMechanics?SpatialTirePressureMechanics.Rate(tirePressure[i]):RefinedUnsprungSuspension.TireRate;
        private float TireDamping(int i)=>ExperimentalPressureMechanics?SpatialTirePressureMechanics.Damping(tirePressure[i]):RefinedUnsprungSuspension.TireDamping;
        public float EffectiveTireRadius(RefinedSuspensionSupport.Corner c)=>TireRadius(Index(c));
        public Vector3 ContactPoint(RefinedSuspensionSupport.Corner c)=>HubPosition(c)-Vector3.up*TireRadius(Index(c));
        public Vector3 Momentum()
        {
            var p=Solver.Momentum();
            for(int i=0;i<4;i++)p+=velocity[i]*WheelMass;
            return p;
        }
        // Apply an external pure angular impulse to the body using three
        // force couples on real mobile cabin nodes. No pose teleport or net push.
        public void ApplyBodyAngularImpulse(Vector3 angularImpulse)
        {
            if(!Finite(angularImpulse)||angularImpulse.magnitude>10000)throw new ArgumentException("Invalid body angular impulse");
            int[] a={14,7,14},b={15,21,16};
            var lever=new Vector3[3];
            Vector3 x=Vector3.zero,y=Vector3.zero,z=Vector3.zero;
            graph.Refresh();
            for(int i=0;i<3;i++)
            {
                if(!graph.IsAttached(a[i])||!graph.IsAttached(b[i]))throw new InvalidOperationException("Detached body torque reference");
                var r=Solver.LocalPosition(b[i])-Solver.LocalPosition(a[i]);lever[i]=r;
                x+=Vector3.right*r.sqrMagnitude-r*r.x;
                y+=Vector3.up*r.sqrMagnitude-r*r.y;
                z+=Vector3.forward*r.sqrMagnitude-r*r.z;
            }
            float det=Vector3.Dot(x,Vector3.Cross(y,z));
            if(!Finite(det)||Math.Abs(det)<1e-6f)throw new InvalidOperationException("Degenerate body torque references");
            var lambda=new Vector3(Vector3.Dot(angularImpulse,Vector3.Cross(y,z)),
                Vector3.Dot(x,Vector3.Cross(angularImpulse,z)),Vector3.Dot(x,Vector3.Cross(y,angularImpulse)))/det;
            if(!Finite(lambda))throw new InvalidOperationException("Invalid body torque solution");
            for(int i=0;i<3;i++)
            {
                var j=Vector3.Cross(lambda,lever[i]);
                Solver.ApplyImpulse(a[i],-j);Solver.ApplyImpulse(b[i],j);
            }
        }
        public void ApplyHubImpulse(RefinedSuspensionSupport.Corner c,Vector3 impulse)
        {
            int i=Index(c);
            if(!Finite(impulse))throw new ArgumentException("Invalid hub impulse");
            velocity[i]+=impulse/WheelMass;
        }
        public bool IsWheelDetached(RefinedSuspensionSupport.Corner c)=>detached[Index(c)];
        public GuideFailure Failure(RefinedSuspensionSupport.Corner c,int slot)
        {
            int i=Index(c);
            if(slot<0||slot>1)throw new ArgumentOutOfRangeException(nameof(slot));
            return guideFailures[i,slot];
        }
        private Vector3 RailForward(int i)
        {
            var c=(RefinedSuspensionSupport.Corner)i;
            int a=layout.MountNode(c,0),b=layout.MountNode(c,1);
            return Solver.LocalPosition(i<2?b:a)-Solver.LocalPosition(i<2?a:b);
        }
        private void RecordFailure(int i,int slot,FailureCause cause,float strain)
        {
            if(guideFailures[i,slot].Cause!=FailureCause.None)return;
            guideFailures[i,slot]=new GuideFailure(cause,strain,Solver.ElapsedTime);BrokenGuideCount++;
            if(guideFailures[i,0].Cause!=FailureCause.None&&guideFailures[i,1].Cause!=FailureCause.None&&!detached[i])
            {
                // Release the strut and powered connection with the last rail
                // heading; do not change hub position, velocity, spin or mass.
                detachedForward[i]=RailForward(i).normalized;
                detachedVisualPose[i]=AttachedWheelPose(i);
                tireRelaxation[i].Reset();ResetSlidingGrip(i);detached[i]=true;DetachedWheelCount++;
                if(HubsBend)
                {
                    var pose=detachedVisualPose[i];
                    // The side that tore last drags on it and tips it over.
                    float tip=(slot==0?1:-1)*1.1f+(float)Math.Sin(i*2.3+Solver.ElapsedTime)*.5f;
                    loose[i]=new SpatialLooseWheel(WheelMass,(float)WheelInertia,TireRadius(i),hub[i]+Solver.Origin,velocity[i],pose.Right,pose.Forward,(float)spin[i],
                        pose.Up*tip+pose.Forward*(i%2==0?-.9f:.9f));
                }
            }
        }
        public bool BreakGuide(RefinedSuspensionSupport.Corner c,int slot)
        {
            int i=Index(c);
            if(!Breakable)throw new InvalidOperationException("Guide failure disabled");
            if(slot<0||slot>1)throw new ArgumentOutOfRangeException(nameof(slot));
            if(guideFailures[i,slot].Cause!=FailureCause.None)return false;
            graph.Refresh();
            var g=EvaluateGuide(c,slot);
            RecordFailure(i,slot,FailureCause.Commanded,g.Extension/g.RestLength);
            return true;
        }
        private void RefreshDamage()
        {
            if(!Breakable)return;
            for(int i=0;i<4;i++)
            for(int slot=0;slot<2;slot++)
            {
                if(guideFailures[i,slot].Cause!=FailureCause.None)continue;
                var g=EvaluateGuide((RefinedSuspensionSupport.Corner)i,slot);
                float strain=g.Extension/g.RestLength;
                if(HubsBend&&g.Attached){strain=g.Length/guideRestLength[i,slot]-1;Bend(i,slot,g.Length);}
                if(!g.Attached)RecordFailure(i,slot,FailureCause.AnchorLost,strain);
                else if(Math.Abs(strain)>=(HubsBend?LinkTears:GuideBreakStrain))RecordFailure(i,slot,FailureCause.Overstrain,strain);
            }
            if(HubsBend)for(int i=0;i<4;i++)
            {
                float held=stopped[i];stopped[i]=0;HardestStop=Math.Max(HardestStop,held);if(detached[i])continue;
                if(held>StopShears&&Solver.ElapsedTime>=sheared[i])
                {int slot=guideFailures[i,1].Cause==FailureCause.None?1:0;sheared[i]=Solver.ElapsedTime+.8;RecordFailure(i,slot,FailureCause.Overstrain,held/StopShears);if(detached[i])continue;}
                Skew(i);
            }
        }
        public GuideSample EvaluateGuide(RefinedSuspensionSupport.Corner c,int slot)
        {
            int i=Index(c);
            if(slot<0||slot>1)throw new ArgumentOutOfRangeException(nameof(slot));
            int a=layout.MountNode(c,slot),b=layout.MountNode((RefinedSuspensionSupport.Corner)(i^1),slot);
            var anchor=Solver.LocalPosition(a)*(1-InboardWeight)+Solver.LocalPosition(b)*InboardWeight;
            var anchorVelocity=Solver.Velocity(a)*(1-InboardWeight)+Solver.Velocity(b)*InboardWeight;
            var delta=anchor-hub[i];float length=delta.magnitude,rest=bentLength[i,slot];
            if(!Finite(length)||!Finite(anchorVelocity)||!Finite(velocity[i]))throw new InvalidOperationException("Invalid guide state");
            bool attached=Guided&&!detached[i]&&guideFailures[i,slot].Cause==FailureCause.None&&graph.IsAttached(a)&&graph.IsAttached(b)&&
                graph.IsAttached(layout.MountNode(c,0))&&graph.IsAttached(layout.MountNode(c,1));
            // A collapsed link has no defined axis; fail rather than invent a direction.
            if(attached&&length<1e-5f&&!Breakable)throw new InvalidOperationException("Collapsed guide link");
            Vector3 force=Vector3.zero;
            if(attached&&length>=1e-5f)
            {
                var axis=delta/length;
                float rate=Vector3.Dot(anchorVelocity-velocity[i],axis);
                float most=HubsBend?LinkForce:GuideMaxForce,tension=Mathf.Clamp(guideStiffness*(length-rest)+guideDamping*rate,-most,most);
                force=axis*tension;
                if(!Finite(force))throw new InvalidOperationException("Invalid guide force");
            }
            return new GuideSample(anchor,hub[i],force,length,rest,attached);
        }
        public Sample Evaluate(RefinedSuspensionSupport.Corner c,float groundHeight)
        {
            int i=Index(c);
            if(!Finite(groundHeight))throw new ArgumentException("Invalid ground height");
            return EvaluateSurface(c,new RefinedSpatialRoad.Sample(new Vector3(hub[i].x,groundHeight,hub[i].z),Vector3.up,1));
        }
        // Pressed deeper than any road does it, the walls of a tire fold and rub and give back little of what they took.
        // Without it a car that came down on tires whose springs were at their end was thrown up again as by a trampoline.
        public const float TireFolds=.04f,TireFoldDamping=400000f,MostFoldDamping=14000f;
        private float TirePush(int i,float pressed,float leaving)
        {
            float damping=TireDamping(i),spring=TireRate(i)*pressed;
            // The damping counts from the most a tire can bear, not from what its spring would have pushed so far down.
            if(HubsBend&&pressed>TireFolds){damping+=Mathf.Min(MostFoldDamping,TireFoldDamping*(pressed-TireFolds));spring=Mathf.Min(spring,RefinedUnsprungSuspension.MaxTireForce);}
            return Mathf.Clamp(spring-damping*leaving,0,RefinedUnsprungSuspension.MaxTireForce);
        }
        public Sample EvaluateRoad(RefinedSuspensionSupport.Corner c,RefinedSpatialRoad road)
        {
            if(road==null)throw new ArgumentNullException(nameof(road));
            int i=Index(c);
            var surface=road.ContactAt(hub[i],Solver.Origin);
            var extra=Vector3.zero;
            if(road.TryAdditionalCurbContact(hub[i],out var curb))
            {
                float penetration=TireRadius(i)-Vector3.Dot(hub[i]-curb.Point,curb.Normal);
                if(penetration>0)
                {
                    float force=TirePush(i,penetration,Vector3.Dot(velocity[i],curb.Normal));
                    extra=curb.Normal*force;
                }
            }
            return EvaluateSurface(c,surface,extra);
        }
        // Evaluate both pressure states at identical final hub geometry and
        // road faces. No position or impulse change is made by this audit.
        private void AuditPressureCommit(int i,SpatialTirePressure.State previous,SpatialTirePressure.State next,
            float[] groundHeights,RefinedSpatialRoad road,out double before,out double after)
        {
            var position=hub[i];
            var primary=road==null?new RefinedSpatialRoad.Sample(new Vector3(position.x,groundHeights[i],position.z),Vector3.up,1):
                road.ContactAt(position,Solver.Origin);
            double distance=Vector3.Dot(position-primary.Point,primary.Normal);
            before=SpatialTirePressureMechanics.ElasticEnergy(previous,distance);
            after=SpatialTirePressureMechanics.ElasticEnergy(next,distance);
            if(road!=null&&road.TryAdditionalCurbContact(position,out var curb))
            {
                distance=Vector3.Dot(position-curb.Point,curb.Normal);
                before+=SpatialTirePressureMechanics.ElasticEnergy(previous,distance);
                after+=SpatialTirePressureMechanics.ElasticEnergy(next,distance);
            }
            if(!Finite(before)||!Finite(after)||after>before+1e-8*Math.Max(1,before))
                throw new InvalidOperationException("Pressure commit increased elastic potential");
        }
        private Sample EvaluateSurface(RefinedSuspensionSupport.Corner c,RefinedSpatialRoad.Sample surface,Vector3 extraGroundForce=default)
        {
            int i=Index(c);
            int a=layout.MountNode(c,0),b=layout.MountNode(c,1);
            var mount=StrutTop(i,LocalState);
            var mountVelocity=StrutTop(i,VelocityState);
            var delta=mount-hub[i];float length=delta.magnitude;
            bool attached=!detached[i]&&graph.IsAttached(a)&&graph.IsAttached(b)&&
                graph.IsAttached(upperMounts[i,0])&&graph.IsAttached(upperMounts[i,1]);
            if(!Finite(length)||!Finite(mountVelocity)||!Finite(velocity[i])||(attached&&length<1e-5f))
                throw new InvalidOperationException("Invalid spatial strut geometry");
            var axis=length>=1e-5f?delta/length:Vector3.zero;
            float raw=freeLength[i]-length,compression=Mathf.Clamp(raw,0,RefinedSuspensionSupport.MaxCompression);
            float compressionRate=Vector3.Dot(velocity[i]-mountVelocity,axis);
            float force=attached&&raw>0?Mathf.Clamp(layout.Spring*compression+
                layout.Damper*compressionRate,0,RefinedSuspensionSupport.MaxForce):0;
            float penetration=Standing(i,axis,surface.Normal)-Vector3.Dot(hub[i]-surface.Point,surface.Normal);
            float ground=penetration>0?TirePush(i,penetration,Vector3.Dot(velocity[i],surface.Normal)):0;
            if(!Finite(force)||!Finite(ground)||!Finite(extraGroundForce))throw new InvalidOperationException("Invalid spatial force");
            return new Sample(mount,hub[i],axis,axis*force,compression,ground,attached,surface.Normal,surface.Grip,extraGroundForce);
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        // Axle-wide cut before distribution to preserve the equal-torque
        // shaft model. Measurements are sampled before the coupling impulses.
        private double EffectiveTireSurface(int i,double load,double surface)
        {
            double effective=ExperimentalLoadSensitivity?SpatialTireLoadSensitivity.Surface(load,surface):surface;
            if(ExperimentalTireCondition)effective*=tireCondition[i].GripFactor;
            return ExperimentalTirePressure?effective*tirePressure[i].GripFactor:effective;
        }
        private double TcsWheelTorqueLimit(int i,Sample support,RefinedTireDrive.Command command,double requested,float h)
        {
            var forward=RailForward(i);var normal=support.GroundNormal;
            forward-=normal*Vector3.Dot(forward,normal);
            bool valid=forward.sqrMagnitude>1e-6f;
            if(!valid||!support.Attached||detached[i])return 0;
            forward=forward.normalized;
            double angle=command.SteerDegrees*Math.PI/180;
            if(angle!=0)forward=(forward*(float)Math.Cos(angle)+Vector3.Cross(normal,forward)*(float)Math.Sin(angle)).normalized;
            double speed=Vector3.Dot(velocity[i],forward);
            if(WheelspinShare>0)
            {
                double way=Math.Sign(requested),along=Math.Max(0,way*speed),rim=Math.Max(along+3,along/(1-WheelspinShare));
                return way*Math.Min(Math.Abs(requested),Math.Max(0,(rim/TireRadius(i)-way*spin[i])*WheelInertia/h));
            }
            double surface=EffectiveTireSurface(i,support.GroundForce,Math.Min(2,command.Surface*support.SurfaceGrip));
            if(ExperimentalSlidingGripAssist)
            {
                double factor=slidingGrip[i].CurrentFactor(speed,Vector3.Dot(velocity[i],Vector3.Cross(normal,forward)),
                    support.GroundForce,surface);
                LastTcsMinimumGripFactor=Math.Min(LastTcsMinimumGripFactor,factor);
                surface*=factor;
            }
            return SpatialTcsController.Limit(speed,spin[i],TireRadius(i),WheelInertia,
                requested,support.GroundForce,surface,h,TcsLaunchCompensation,driftSliceAllowance,TcsWholeFriction);
        }
        private SpatialEscController.Result EvaluateEsc(RefinedTireDrive.Command[] commands,out bool valid)
        {
            valid=false;
            if(commands==null||DetachedWheelCount!=0)return default;
            Vector3 front=Vector3.zero,rear=Vector3.zero,fv=Vector3.zero,rv=Vector3.zero;
            int available=0;double grip=0;
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                for(int j=0;j<2;j++)
                {
                    int node=layout.MountNode(c,j);
                    if(!graph.IsAttached(node))return default;
                    if(i<2){front+=Solver.LocalPosition(node)*.25f;fv+=Solver.Velocity(node)*.25f;}
                    else{rear+=Solver.LocalPosition(node)*.25f;rv+=Solver.Velocity(node)*.25f;}
                }
                if(ExperimentalAssistFailsafe&&ReuseAssistSamples)
                {
                    if((LastAssistStatus.AvailableMask&(1<<i))!=0){available|=1<<i;grip+=assistSurface[i];}
                }
                else if(samples[i].Attached&&samples[i].GroundForce>100&&EffectiveBrakeFactor(c)>0&&
                    (!ExperimentalAssistFailsafe||(LastAssistStatus.AvailableMask&(1<<i))!=0))
                {
                    double surface=SampleAssistSurface(i,commands[i]);
                    if(surface>0){available|=1<<i;grip+=surface;}
                }
            }
            if(available==0)return default;
            if(ExperimentalEscRoadFrame)
            {
                if(sharedRoadQuality!=SpatialRscRoadFrame.Quality.Ready)
                {LastEscRoadFrame=new SpatialEscRoadFrame.Result(sharedRoadQuality);return default;}
                LastEscRoadFrame=SpatialEscRoadFrame.Estimate(front-rear,fv,rv,sharedRoadNormal);
                var frame=LastEscRoadFrame;
                if(!frame.Valid)return default;
                valid=frame.Speed>SpatialEscController.MinimumSpeed;
                if(DriftModeActive&&valid&&!MechanicalParkingRequested&&available==15&&BrokenGuideCount==0&&
                    commands[0].BrakeTorque==0&&commands[1].BrakeTorque==0&&commands[2].BrakeTorque==0&&commands[3].BrakeTorque==0)
                {
                    driftSliceAllowance=SpatialEscController.DriftAllowance(frame.Speed,frame.LateralSpeed,frame.Yaw);
                    LastDriftAllowance=Math.Max(LastDriftAllowance,driftSliceAllowance);
                }
                return SpatialEscController.Evaluate(frame.Speed,.5*(commands[0].SteerDegrees+commands[1].SteerDegrees),
                    frame.Wheelbase,frame.Yaw,grip*.25,available,frame.LateralSpeed,frame.LateralGravity,frame.NormalGravity,driftSliceAllowance);
            }
            Vector3 axis=front-rear;axis.y=0;
            double length=axis.magnitude;
            if(!(length>=.5&&length<=6))return default;
            var forward=axis.normalized;var right=Vector3.Cross(Vector3.up,forward);
            var centerVelocity=(fv+rv)*.5f;
            double speed=Vector3.Dot(centerVelocity,forward);
            double lateralSpeed=Vector3.Dot(centerVelocity,right);
            double yaw=Vector3.Dot(fv-rv,right)/length;
            valid=speed>SpatialEscController.MinimumSpeed;
            return SpatialEscController.Evaluate(speed,.5*(commands[0].SteerDegrees+commands[1].SteerDegrees),length,yaw,grip*.25,available,lateralSpeed);
        }
        private SpatialRscController.Result EvaluateRsc(RefinedTireDrive.Command[] commands,double h,out bool valid)
        {
            valid=false;
            if(commands==null||DetachedWheelCount!=0)return default;
            // Same connected cabin ring references used by Attitude().
            if(!graph.IsAttached(7)||!graph.IsAttached(8)||!graph.IsAttached(14)||
                !graph.IsAttached(15)||!graph.IsAttached(21)||!graph.IsAttached(22))return default;
            double left=0,right=0;
            for(int i=0;i<4;i++)
            {
                if(!samples[i].Attached)return default;
                if(samples[i].GroundForce<=0)continue;
                // World-up estimator is not qualified for banking/slopes.
                if(!ExperimentalRscRoadFrame&&samples[i].GroundNormal.y<.98f)return default;
                if((i&1)==0)left+=samples[i].GroundForce;else right+=samples[i].GroundForce;
            }
            BodyAttitude attitude;
            try{attitude=Attitude();}catch(ArgumentException){return default;}
            var forward=attitude.Forward;forward.y=0;
            if(forward.sqrMagnitude<.25f)return default;
            var span=(Solver.LocalPosition(8)+Solver.LocalPosition(15)+Solver.LocalPosition(22)-
                Solver.LocalPosition(7)-Solver.LocalPosition(14)-Solver.LocalPosition(21))/3f;
            var deltaVelocity=(Solver.Velocity(8)+Solver.Velocity(15)+Solver.Velocity(22)-
                Solver.Velocity(7)-Solver.Velocity(14)-Solver.Velocity(21))/3f;
            double width=Vector3.Dot(span,attitude.Right);
            if(!(width>=.3&&width<=3))return default;
            double rate=Vector3.Dot(deltaVelocity,attitude.Up)/width*180/Math.PI;
            double speed=Vector3.Dot(Solver.Momentum()/SprungMass,forward.normalized);
            if(double.IsNaN(rate)||double.IsInfinity(rate)||double.IsNaN(speed)||double.IsInfinity(speed))return default;
            valid=speed>SpatialRscController.MinimumSpeed&&left+right>=.2*TotalMass*G;
            if(!ExperimentalRscRoadFrame)return SpatialRscController.Evaluate(speed,attitude.RollDegrees,rate,left,right,TotalMass*G);
            if(!valid){ResetRscRoadFrame();return default;}
            var quality=sharedRoadQuality;var normal=sharedRoadNormal;
            if(quality!=SpatialRscRoadFrame.Quality.Ready)
            {
                ResetRscRoadFrame();LastRscRoadFrame=new SpatialRscRoadFrame.Result(quality);
                valid=false;return default;
            }
            // Use speed along the body forward projected onto the local road.
            var tangent=attitude.Forward-normal*Vector3.Dot(attitude.Forward,normal);
            if(tangent.sqrMagnitude<.25f){ResetRscRoadFrame();valid=false;return default;}
            if(normal.x!=0||normal.z!=0)speed=Vector3.Dot(Solver.Momentum()/SprungMass,tangent.normalized);
            if(!Finite(speed)||speed<=SpatialRscController.MinimumSpeed){ResetRscRoadFrame();valid=false;return default;}
            LastRscRoadFrame=SpatialRscRoadFrame.Estimate(attitude,normal,rate,rscRoadHistory,rscPreviousBank,h);
            var frame=LastRscRoadFrame;
            rscRoadHistory=frame.Valid||frame.State==SpatialRscRoadFrame.Quality.Warming||frame.State==SpatialRscRoadFrame.Quality.RapidChange;
            rscPreviousBank=rscRoadHistory?frame.Bank:0;
            valid=frame.Valid;
            return valid?SpatialRscController.Evaluate(speed,frame.RelativeRoll,frame.RelativeRate,left,right,TotalMass*G):default;
        }
        private void ResetRscBrake()
        {
            LastRscBrake=default;coordinatedBrake=default;LastRscSuppressedEsc=false;
            Array.Clear(rscAddedTorque,0,4);Array.Clear(combinedServicePeak,0,4);
        }
        private SpatialRscController.BrakeResult EvaluateRscBrake(RefinedTireDrive.Command[] commands)
        {
            if(commands==null||DetachedWheelCount!=0)return default;
            int supported=0,available=0;
            for(int i=0;i<4;i++)
            {
                if(!samples[i].Attached)return default;
                if(samples[i].GroundForce<=100)continue;
                supported|=1<<i;
                var c=(RefinedSuspensionSupport.Corner)i;
                if(ExperimentalAssistFailsafe&&ReuseAssistSamples)
                {
                    if((LastAssistStatus.AvailableMask&(1<<i))!=0&&commands[i].BrakeTorque<RefinedWheelRotation.MaximumTorque)
                        available|=1<<i;
                }
                else if(EffectiveBrakeFactor(c)>0&&(!ExperimentalAssistFailsafe||(LastAssistStatus.AvailableMask&(1<<i))!=0)&&
                    commands[i].BrakeTorque<RefinedWheelRotation.MaximumTorque&&SampleAssistSurface(i,commands[i])>0)
                    available|=1<<i;
            }
            return SpatialRscController.SelectBrake(LastRsc,supported,available,ExperimentalAssistStabilization,rscHeldMask);
        }
        // Tire force scales with load, so equal front and rear tires make a
        // neutral car that stops straightening itself above about 30 m/s. A
        // softer front response gives road-car understeer (about 3.9 deg/g at
        // .65) without changing the grip limit. 1 keeps the research tires.
        private double frontLateralStiffness=1;
        public double FrontLateralStiffness
        {
            get=>frontLateralStiffness;
            set
            {
                if(!(value>=.5&&value<=1))throw new ArgumentOutOfRangeException(nameof(value));
                frontLateralStiffness=value;
            }
        }
        private RefinedTireDrive.Result ApplyTire(int i,Sample support,RefinedTireDrive.Command command,float h,out double absReleased,out double aligningImpulse,out double rollingLoss)
        {
            absReleased=0;aligningImpulse=0;rollingLoss=0;
            double radius=TireRadius(i);
            var forward=detached[i]?detachedForward[i]:RailForward(i);
            var normal=support.GroundNormal;
            forward-=normal*Vector3.Dot(forward,normal);
            bool valid=forward.sqrMagnitude>1e-6f;
            forward=valid?forward.normalized:Vector3.zero;
            double angle=detached[i]?0:command.SteerDegrees*Math.PI/180+toe[i];
            if(angle!=0)
                forward=(forward*(float)Math.Cos(angle)+Vector3.Cross(normal,forward)*(float)Math.Sin(angle)).normalized;
            var right=Vector3.Cross(normal,forward);
            double u=Vector3.Dot(velocity[i],forward),v=Vector3.Dot(velocity[i],right);
            double w0=spin[i];
            // A detached hub is not powered by the chassis, but a free wheel can
            // still roll against the road. With no valid rail frame use no traction.
            double drive=support.Attached?command.DriveTorque*h:0;
            double w=w0+drive/WheelInertia;
            double driveWork=.5*WheelInertia*(w*w-w0*w0);
            double load=valid?support.GroundForce:0;
            double surface=EffectiveTireSurface(i,load,Math.Min(2,command.Surface*support.SurfaceGrip));
            if(ExperimentalSlidingGrip)
            {
                if(support.Attached&&!detached[i])
                {
                    gripFactor[i]=slidingGrip[i].Step(u,radius*w,v,load,surface,h);
                    surface*=gripFactor[i];
                }
                else ResetSlidingGrip(i);
            }
            double lateralStiffness=i<2?FrontLateralStiffness:1;
            var tire=RefinedTireFriction.Evaluate(u,v,w,load,radius,surface,lateralStiffness);
            double inverse=1.0/WheelMass,slip=radius*w-u,rollingInverse=inverse+radius*radius/WheelInertia;
            double jx=tire.LongitudinalForce*h,jy=tire.LateralForce*h;
            jx=Math.Sign(jx)*Math.Min(Math.Abs(jx),Math.Abs(slip)/rollingInverse);
            jy=Math.Sign(jy)*Math.Min(Math.Abs(jy),Math.Abs(v)/inverse);
            if(ExperimentalCamberTraction&&support.Attached&&!detached[i]&&load>0&&surface>0)
            {
                // Signed top lean relative to the road, not world vertical.
                // Rotate the axle about the estimated upright as in presentation.
                var pose=AttachedWheelPose(i);
                var axle=pose.Right*(float)Math.Cos(angle)-pose.Forward*(float)Math.Sin(angle);
                double lean=-Vector3.Dot(axle,normal);
                var experimental=SpatialCamberTraction.Evaluate(u,v,slip,tire,load,surface,lean,h,inverse,rollingInverse,lateralStiffness);
                jx=experimental.Longitudinal;jy=experimental.Lateral;
            }
            if(ExperimentalTireRelaxation&&support.Attached&&!detached[i])
            {
                var response=tireRelaxation[i].Step(jx,jy,u,radius*w,v,load,surface,h,inverse,rollingInverse);
                jx=response.Longitudinal;jy=response.Lateral;
            }
            else if(ExperimentalTireRelaxation)tireRelaxation[i].Reset();
            double lowWeight=0;
            if(ExperimentalLowSpeedTraction&&support.Attached&&!detached[i]&&valid&&load>0&&surface>0)
            {
                var low=SpatialLowSpeedTraction.Evaluate(u,radius*w,v,jx,jy,load,surface,h,inverse,rollingInverse);
                if(low.Weight>0)
                {
                    lowWeight=low.Weight;jx=low.Longitudinal;jy=low.Lateral;
                    LastLowSpeedContacts++;if(low.Saturated)LastLowSpeedSaturated++;
                    LastLowSpeedPeakWeight=Math.Max(LastLowSpeedPeakWeight,low.Weight);
                    // Synchronize the transient model with the delivered
                    // impulse so it does not retain a hidden stale demand.
                    if(ExperimentalTireRelaxation)tireRelaxation[i].CommitDelivered(jx,jy,load,surface,h);
                }
            }
            double drivenSpin=w;
            // Longitudinal force at the effective bottom contact arm produces
            // axle torque -R*jx. Lateral overturning moment is not modeled yet.
            double contactLoss=jx*slip-jy*v-.5*(rollingInverse*jx*jx+inverse*jy*jy);
            w-=radius*jx/WheelInertia;
            double contacted=w;
            double serviceRequest=command.BrakeTorque;
            if(ExperimentalRscBrake)
            {
                if((coordinatedBrake.WheelMask&(1<<i))!=0)
                {
                    double extra=Math.Min(coordinatedBrake.Esc,RefinedWheelRotation.MaximumTorque-serviceRequest);
                    serviceRequest+=extra;escAddedTorque[i]=Math.Max(escAddedTorque[i],extra);
                    double rscExtra=Math.Min(coordinatedBrake.Rsc,RefinedWheelRotation.MaximumTorque-serviceRequest);
                    serviceRequest+=rscExtra;rscAddedTorque[i]=Math.Max(rscAddedTorque[i],rscExtra);
                }
                combinedServicePeak[i]=Math.Max(combinedServicePeak[i],serviceRequest);
            }
            else if(ExperimentalEsc&&(escSlice.WheelMask&(1<<i))!=0)
            {
                double extra=Math.Min(escSlice.Request,RefinedWheelRotation.MaximumTorque-serviceRequest);
                serviceRequest+=extra;escAddedTorque[i]=Math.Max(escAddedTorque[i],extra);
            }
            double hydraulicRequest=ExperimentalBrakeHydraulics?
                SpatialBrakeHydraulics.RequestedTorque(i,serviceRequest,brakeCircuits[SpatialBrakeHydraulics.Circuit(i)]):serviceRequest;
            double effectiveRequest=hydraulicRequest*FluidFactor(i);
            if(ExperimentalEbd)
            {
                double limited=support.Attached&&!detached[i]?
                    SpatialEbdController.Limit(effectiveRequest,u+jx*inverse,load,surface,radius,jy/h):0;
                ebdCutTorque[i]=Math.Max(ebdCutTorque[i],effectiveRequest-limited);
                effectiveRequest=limited;
            }
            if(ExperimentalBrakePressure)
            {
                int circuit=SpatialBrakeHydraulics.Circuit(i);
                double ceiling=support.Attached&&!detached[i]?brakeCircuits[circuit].PressureFactor*FluidFactor(i):0;
                double target=Math.Min(ceiling,effectiveRequest/RefinedWheelRotation.MaximumTorque);
                double vapor=ExperimentalBrakeFluid?brakeFluid[circuit].VaporFraction:0;
                SpatialBrakePressure.Result response;
                if(ExperimentalAbsValve)
                {
                    var valve=SpatialAbsValve.Step(absValve[i],brakePressure[i],target,ceiling,vapor,
                        u+jx*inverse,w,radius,surface,support.Attached&&!detached[i]&&load>0,h);
                    absValve[i]=valve.Valve;response=valve.Pressure;
                }
                else response=SpatialBrakePressure.Step(brakePressure[i],target,ceiling,vapor,h);
                brakePressure[i]=response.Stored;
                effectiveRequest=response.Mean*RefinedWheelRotation.MaximumTorque;
            }
            double requestedBrake=ExperimentalBrakePressure?effectiveRequest*BrakeCapacity(i):hydraulicRequest*BrakeCapacity(i)*FluidFactor(i);
            double mechanicalRequest=MechanicalParkingRequested&&i>=2?
                SpatialMechanicalParkingBrake.AdditionalTorque(requestedBrake,parkingCable[i].Torque(BrakeCapacity(i),support.Attached&&!detached[i])):0;
            parkingPeakTorque[i]=Math.Max(parkingPeakTorque[i],mechanicalRequest);
            double brake=support.Attached?-Math.Sign(w)*Math.Min(requestedBrake*h,Math.Abs(w)*WheelInertia):0;
            if(ExperimentalAbs&&support.Attached&&!detached[i]&&load>0&&surface>0&&brake!=0)
            {
                // Use the post-contact velocity and spin, before the brake.
                double limited=SpatialAbsController.Limit(u+jx*inverse,w,radius,WheelInertia,Math.Abs(brake),surface);
                absReleased=Math.Max(0,Math.Abs(brake)-limited);
                brake=-Math.Sign(w)*limited;
            }
            w+=brake/WheelInertia;if(Math.Abs(w)<1e-12)w=0;
            double brakeLoss=.5*WheelInertia*(contacted*contacted-w*w);
            double mechanicalLoss=0,mechanicalUsed=0;
            if(mechanicalRequest>0)
            {
                var mechanical=SpatialMechanicalParkingBrake.Apply(w,WheelInertia,mechanicalRequest*h);
                w=mechanical.Spin;brake+=mechanical.Impulse;brakeLoss+=mechanical.Loss;
                mechanicalLoss=mechanical.Loss;mechanicalUsed=Math.Abs(mechanical.Impulse);
            }
            // At this speed ABS is below its activation threshold. EBD and
            // pressure were sampled once using the provisional contact;
            // only the committed impulses below enter the energy ledgers.
            if(ExperimentalLowSpeedBrakeCoupling&&lowWeight>0&&(requestedBrake>0||mechanicalRequest>0)&&support.Attached&&!detached[i]&&
                Math.Abs(u+jx*inverse)<=SpatialAbsController.MinimumSpeed)
            {
                var coupled=SpatialLowSpeedBrakeCoupling.Evaluate(u,v,drivenSpin,jx,jy,radius,WheelInertia,inverse,
                    load*surface*RefinedTireFriction.LongitudinalMu*h,load*surface*RefinedTireFriction.LateralMu*h,
                    (requestedBrake+mechanicalRequest)*h,lowWeight,AdaptiveLowSpeedBrakePasses);
                jx=coupled.Longitudinal;jy=coupled.Lateral;w=coupled.Spin;brake=coupled.BrakeImpulse;
                contactLoss=coupled.ContactLoss;brakeLoss=coupled.BrakeLoss;
                // Shared caliper: both demands act on the same rotational DOF.
                // In the low-speed combined solve allocate actual work and
                // absolute impulse in proportion to the two effective budgets.
                if(mechanicalRequest>0)
                {
                    double share=mechanicalRequest/(requestedBrake+mechanicalRequest);
                    mechanicalLoss=coupled.BrakeLoss*share;mechanicalUsed=coupled.BrakeUsed*share;
                }
                LastCoupledBrakeContacts++;
                LastCoupledBrakePasses+=coupled.Iterations;LastCoupledBrakeContactEvaluations+=coupled.ContactEvaluations;
                LastCoupledBrakeEvaluations+=coupled.BrakeEvaluations;
                if(coupled.Reason==SpatialLowSpeedBrakeCoupling.StopReason.FixedPoint)LastCoupledBrakeFixedPoints++;
                if(coupled.Reason==SpatialLowSpeedBrakeCoupling.StopReason.BudgetLimited)LastCoupledBrakeBudgetStops++;
                LastCoupledBrakePeakSlip=Math.Max(LastCoupledBrakePeakSlip,Math.Max(Math.Abs(coupled.RemainingSlip),Math.Abs(coupled.RemainingLateral)));
                if(ExperimentalTireRelaxation)tireRelaxation[i].CommitDelivered(jx,jy,load,surface,h);
            }
            parkingLoss[i]+=mechanicalLoss;parkingUsed[i]+=mechanicalUsed;
            var impulse=forward*(float)jx+right*(float)jy;
            if(i<2&&support.Attached&&!detached[i]&&valid)
                aligningImpulse=SpatialForceFeedback.AligningImpulse(jy,u,v);
            double rollingImpulse=0;
            if(ExperimentalPressureMechanics&&load>0&&surface>0)
            {
                var resistance=SpatialTirePressureMechanics.Apply(tirePressure[i],w,load,surface,h,WheelInertia);
                w=resistance.Spin;rollingImpulse=resistance.AngularImpulse;rollingLoss=resistance.Loss;
            }
            double residual=WheelInertia*(w-w0)-drive-brake-rollingImpulse+radius*jx;
            if(!Finite(w)||Math.Abs(w)>2000||!Finite(contactLoss)||contactLoss< -1e-7||
                !Finite(brakeLoss)||brakeLoss< -1e-7||!Finite(residual))throw new InvalidOperationException("Spatial tire audit failed");
            tireDiagnostics[i]=new TireSliceDiagnostic(valid,support.Attached&&!detached[i],h,load,surface,
                ExperimentalSlidingGrip?gripFactor[i]:1,radius,u,v,drivenSpin,w,jx,jy,mechanicalLoss);
            if(CaptureTireYawLedger)tireYaw[i]=tireYaw[i].Add(tireYawOrigin,hub[i],
                forward*(float)jx,right*(float)jy,load*h);
            velocity[i]+=impulse/WheelMass;spin[i]=w;
            return new RefinedTireDrive.Result(impulse,driveWork,contactLoss,brakeLoss,residual);
        }
        public Tick Step(float dt,int substeps,float[] groundHeights)=>Advance(dt,substeps,groundHeights,null);
        public Tick StepDriven(float dt,int substeps,float[] groundHeights,RefinedTireDrive.Command[] commands)
        {
            if(!Guided||commands==null||commands.Length!=4)throw new ArgumentException("Spatial drive requires guided hubs and four commands");
            for(int i=0;i<4;i++)commands[i].Validate();
            return Advance(dt,substeps,groundHeights,commands);
        }
        public Tick StepOnRoad(float dt,int substeps,RefinedSpatialRoad road,RefinedTireDrive.Command[] commands=null)
        {
            // The existing body collision plane is flat; don't combine it
            // with a different wheel-only surface and claim terrain collision.
            if(road==null||GroundContact)throw new ArgumentException("Road experiment requires wheel-only ground contact");
            if(commands!=null)
            {
                if(!Guided||commands.Length!=4)throw new ArgumentException("Spatial drive requires guided hubs and four commands");
                for(int i=0;i<4;i++)commands[i].Validate();
            }
            return Advance(dt,substeps,null,commands,road);
        }
        // Existing automatic powertrain commands can feed this axle adapter.
        // The sum of the two rear commands is the requested axle input torque.
        public double RearCarrierRpm=>(Rpm(RefinedSuspensionSupport.Corner.RearLeft)+Rpm(RefinedSuspensionSupport.Corner.RearRight))*.5;
        public Tick StepRearAxle(float dt,int substeps,float[] groundHeights,RefinedTireDrive.Command[] commands,RefinedAxleDifferential differential,SpatialEngineClutch.Control? engine=null,bool parking=false)
        {
            if(!Guided||differential==null||commands==null||commands.Length!=4)
                throw new ArgumentException("Rear axle requires guided hubs and four commands");
            for(int i=0;i<4;i++)commands[i].Validate();
            if(commands[0].DriveTorque!=0||commands[1].DriveTorque!=0)throw new ArgumentException("Rear axle cannot power front wheels");
            return Advance(dt,substeps,groundHeights,commands,null,differential,engine,parking);
        }
        public Tick StepRearAxleOnRoad(float dt,int substeps,RefinedSpatialRoad road,RefinedTireDrive.Command[] commands,RefinedAxleDifferential differential,SpatialEngineClutch.Control? engine=null,bool parking=false)
        {
            if(road==null||GroundContact||!Guided||differential==null||commands==null||commands.Length!=4)
                throw new ArgumentException("Terrain rear axle requires guided hubs, wheel-only ground and four commands");
            for(int i=0;i<4;i++)commands[i].Validate();
            if(commands[0].DriveTorque!=0||commands[1].DriveTorque!=0)throw new ArgumentException("Rear axle cannot power front wheels");
            return Advance(dt,substeps,null,commands,road,differential,engine,parking);
        }
        public float SprungMass=>layout.TotalMass;
        private Tick Advance(float dt,int substeps,float[] groundHeights,RefinedTireDrive.Command[] commands,RefinedSpatialRoad road=null,RefinedAxleDifferential differential=null,SpatialEngineClutch.Control? engine=null,bool parking=false)
        {
            if(!Finite(dt)||dt<=0||dt>1f/120||substeps<4||substeps>1024||substeps%Slices!=0||
                (road==null&&(groundHeights==null||groundHeights.Length!=4)))throw new ArgumentException("Invalid spatial tick");
            if(road==null)for(int i=0;i<4;i++)if(!Finite(groundHeights[i]))throw new ArgumentException("Invalid ground height");
            if(engine.HasValue&&(differential==null||commands==null||commands[2].DriveTorque!=0||commands[3].DriveTorque!=0))
                throw new ArgumentException("Physical engine cannot be combined with external rear drive");
            if(parking&&(!ExperimentalMechanicalParking||commands==null))throw new ArgumentException("Mechanical parking requires enabled driven rig");
            if(ExperimentalDriftMode&&differential!=null&&differential.Kind!=RefinedAxleDifferential.Mode.LimitedSlip)
                throw new ArgumentException("Drift mode requires limited-slip axle");
            if(ExperimentalLsdCondition&&differential!=null&&differential.Kind!=RefinedAxleDifferential.Mode.LimitedSlip)
                throw new ArgumentException("LSD condition requires limited-slip axle");
            LastLsdAppliedFactor=ExperimentalLsdCondition?LsdCondition.Factor:1;LastLsdCondition=default;
            MechanicalParkingRequested=parking;ClearParkingDiagnostics();Array.Clear(tireDiagnostics,0,4);ClearTireYaw();
            float h=dt/Slices;int inner=substeps/Slices;
            int minimum=CachedMaterialMinimum(h);
            if(minimum==0||inner<minimum)throw new ArgumentException("Spatial material step guard");
#if VECTOR_LAB_RESEARCH_HARNESS
            researchSeedClosed=true;
#endif
            bool captureYaw=CaptureTireYawLedger&&commands!=null;
            // Only vertical normal/gravity forces can be excluded from yaw
            // without measuring their application points. Conservatively
            // disallow body contact, terrain contact, breakage and nonflat road.
            bool yawEligible=captureYaw&&!GroundContact&&!Breakable&&
                (road==null||road.Shape==RefinedSpatialRoad.Profile.Flat&&!road.UseBodyTerrainContact);
            double bodyYawStart=0,hubYawStart=0;
            if(captureYaw)
            {
                tireYawOrigin=(Solver.LocalPosition(14)+Solver.LocalPosition(15))*.5f;
                var heading=Attitude().Forward;heading.y=0;
                LastTireYawHeading=heading.sqrMagnitude>1e-6f?heading.normalized:Vector3.forward;
                bodyYawStart=LocalBodyYaw(tireYawOrigin);hubYawStart=LocalHubYaw(tireYawOrigin);
            }
            Vector3 spring=Vector3.zero,ground=Vector3.zero,gravity=Vector3.zero,guide=Vector3.zero,tireImpulse=Vector3.zero;
            double driveWork=0,tireLoss=0,brakeLoss=0,angular=0,differentialLoss=0,rearInput=0,rejected=0,differentialResidual=0;
            LastLowSpeedContacts=LastLowSpeedSaturated=0;LastLowSpeedPeakWeight=0;ResetCoupledBrakeDiagnostics();
            if(ExperimentalTireCondition)Array.Clear(tireConditionLoss,0,4);
            if(ExperimentalBrakeThermal)Array.Clear(brakeThermalLoss,0,4);
            if(ExperimentalBrakeWear)Array.Clear(brakeImpactDamage,0,4);
            if(ExperimentalBrakeHydraulics)Array.Clear(circuitImpact,0,2);
            if(ExperimentalEbd)Array.Clear(ebdCutTorque,0,4);
            if(ExperimentalEsc){Array.Clear(escAddedTorque,0,4);LastEsc=escSlice=default;LastEscAppliedEngineFactor=1;LastEscRejectedAxleAngularImpulse=0;}
            if(ExperimentalRsc){LastRsc=default;LastRscAppliedEngineFactor=1;LastRscRejectedAxleAngularImpulse=0;}
            if(ExperimentalRscBrake)ResetRscBrake();
            LastAssistSurfaceEvaluations=LastAssistNominalEvaluations=0;
            LastAssistMinimumGripFactor=LastTcsMinimumGripFactor=1;
            LastDifferentialAbsoluteImpulse=LastDifferentialImpulseBudget=0;
            LastDriftAllowance=driftSliceAllowance=0;
            if(ExperimentalAssistFailsafe){LastAssistStatus=default;LastAssistFaults=SpatialAssistFault.None;}
            if(ExperimentalAssistStabilization&&commands==null){escRelease.Reset();rscRelease.Reset();rscHeldMask=0;}
            // No-command research path does not integrate tire torque at all.
            // Discard any previous pressure rather than replay it on re-entry.
            if(ExperimentalBrakePressure&&commands==null){Array.Clear(brakePressure,0,4);Array.Clear(absValve,0,4);}
            if(ExperimentalTirePressure)Array.Clear(tireImpactDamage,0,4);
            int ccdHits=0;double ccdLoss=0,pressureRollingLoss=0;
            int absMask=0,absInterventions=0;double absReleased=0;
            int tcsMask=0,tcsInterventions=0;double tcsCut=0,tcsRejected=0;
            double engineStart=.5*SpatialEngineClutch.EngineInertia*PhysicalEngineOmega*PhysicalEngineOmega;
            double combustion=0,engineDrag=0,clutchLoss=0,engineMaxSliceResidual=0,starterWork=0;
            int stalls=0,starts=0,starterSlices=0;
            double gearLoss=0,finalDriveLoss=0;
            Vector3 bodyTerrain=Vector3.zero;int bodyTerrainHits=0;double bodyTerrainWork=0;
            float bodyTerrainDepth=0;
            Vector3 bodyTerrainFriction=Vector3.zero;double bodyTerrainFrictionLoss=0;
            float fl=0,fr=0,rl=0,rr=0,attachedFl=0,attachedFr=0;
            double frontAligning=0,frontLeftCurb=0,frontRightCurb=0;
            var contactBefore=Solver.ContactImpulse;
            var boxBefore=Solver.BoxContactImpulse;var constraintBefore=Solver.StaticConstraintImpulse;
            Vector3 obstacleHub=Vector3.zero;int obstacleHubHits=0;double obstacleHubLoss=0;
            bool audit=road!=null&&road.AuditBodyTerrainEnergy;
            double elasticStart=audit?SpatialBodyTerrainContact.StoredEnergy(Model,Solver,road):0;
            double elasticPrevious=elasticStart,maxPositiveSliceResidual=0;
            for(int slice=0;slice<Slices;slice++)
            {
                graph.Refresh();RefreshDamage();
                for(int i=0;i<4;i++)
                {
                    var c=(RefinedSuspensionSupport.Corner)i;
                    samples[i]=road==null?Evaluate(c,groundHeights[i]):EvaluateRoad(c,road);
                    if(Guided)for(int slot=0;slot<2;slot++)guides[i,slot]=EvaluateGuide(c,slot);
                }
                if(ExperimentalAssistFailsafe){LastAssistStatus=AssistStatus(commands);LastAssistFaults|=LastAssistStatus.Faults;}
                if(ExperimentalEscRoadFrame||ExperimentalRscRoadFrame)SampleAssistRoadNormal();
                bool escValid=false,rscValid=false;
                driftSliceAllowance=0;
                if(ExperimentalEsc)
                {
                    if(ExperimentalEscRoadFrame)LastEscRoadFrame=default;
                    escSlice=!ExperimentalAssistFailsafe||LastAssistStatus.EscAllowed?EvaluateEsc(commands,out escValid):default;
                    if(ExperimentalEscRoadFrame&&!escValid)escRelease.Reset();
                    LastEsc=escSlice;
                }
                if(ExperimentalRsc)
                {
                    if(ExperimentalRscRoadFrame)LastRscRoadFrame=default;
                    LastRsc=!ExperimentalAssistFailsafe||LastAssistStatus.RscAllowed?EvaluateRsc(commands,h,out rscValid):default;
                    if(ExperimentalRscRoadFrame&&!rscValid)
                    {
                        if(LastRscRoadFrame.State!=SpatialRscRoadFrame.Quality.Warming&&LastRscRoadFrame.State!=SpatialRscRoadFrame.Quality.RapidChange)
                        {rscRoadHistory=false;rscPreviousBank=0;}
                        rscRelease.Reset();rscHeldMask=0;
                    }
                }
                if(ExperimentalAssistFailsafe)
                {
                    if(!escValid)escRelease.Reset();
                    if(!rscValid){rscRelease.Reset();rscHeldMask=0;}
                }
                if(ExperimentalRscBrake)
                {
                    LastRscBrake=!ExperimentalAssistFailsafe||LastAssistStatus.RscAllowed?EvaluateRscBrake(commands):default;
                    rscHeldMask=ExperimentalAssistStabilization?LastRscBrake.WheelMask:0;
                    coordinatedBrake=SpatialRscController.Coordinate(escSlice,LastRscBrake);
                    LastRscSuppressedEsc|=LastRscBrake.Active&&escSlice.Active&&escSlice.WheelMask!=LastRscBrake.WheelMask;
                }
                bool rearConnected=samples[2].Attached&&samples[3].Attached;
                double carrierBefore=.5*(spin[2]+spin[3]);
                double rearRequest=differential==null?0:commands[2].DriveTorque+commands[3].DriveTorque;
                double escFactor=escSlice.EngineFactor,rscFactor=LastRsc.EngineFactor;
                if(ExperimentalAssistStabilization)
                {
                    bool positive=rearConnected&&(engine.HasValue?engine.Value.Gear>0&&engine.Value.Throttle>0:rearRequest>0);
                    escFactor=escRelease.Step(escFactor,positive&&escValid,h);
                    rscFactor=rscRelease.Step(rscFactor,positive&&rscValid,h);
                }
                if(ExperimentalEsc&&rearConnected&&!engine.HasValue&&rearRequest>0)
                {
                    double rawRequest=rearRequest;
                    rearRequest*=escFactor;
                    LastEscRejectedAxleAngularImpulse+=(rawRequest-rearRequest)*h;
                    LastEscAppliedEngineFactor=Math.Min(LastEscAppliedEngineFactor,escFactor);
                    // RSC is an absolute ceiling, not a second multiplicative cut.
                    if(ExperimentalRsc&&rscFactor<escFactor)
                    {
                        double limited=rawRequest*rscFactor;
                        LastRscRejectedAxleAngularImpulse+=(rearRequest-limited)*h;
                        rearRequest=limited;
                        LastRscAppliedEngineFactor=Math.Min(LastRscAppliedEngineFactor,rscFactor);
                    }
                }
                var split=differential==null?default:differential.Distribute(rearRequest,samples[2].Attached,samples[3].Attached);
                if(differential!=null)
                {
                    if(engine.HasValue)
                    {
                        var c=engine.Value;
                        var structure=StructuralPowertrain;
                        bool available=!structure.HasValue||structure.Value.EngineAvailable;
                        if(!available){PhysicalEngineRunning=false;lowEngineSpeedSeconds=0;}
                        double engagement=rearConnected?c.Engagement*(structure?.TransferFactor??1):0;
                        double throttle=c.Throttle*(structure?.EngineFactor??1);
                        bool firing=available&&(!c.IgnitionSimulation||PhysicalEngineRunning);
                        // Scale combustion command before the candidate and TCS retry;
                        // never scale wheel impulse or back-drive after the energy solve.
                        if(ExperimentalEsc&&rearConnected&&firing&&c.Gear>0&&throttle>0)
                        {
                            double factor=escFactor;
                            if(ExperimentalRsc&&rscFactor<factor)
                            {
                                factor=rscFactor;
                                LastRscAppliedEngineFactor=Math.Min(LastRscAppliedEngineFactor,factor);
                            }
                            throttle*=factor;
                            LastEscAppliedEngineFactor=Math.Min(LastEscAppliedEngineFactor,escFactor);
                        }
                        else if(ExperimentalAssistStabilization){escRelease.Reset();rscRelease.Reset();}
                        bool starter=available&&c.IgnitionSimulation&&!firing&&c.StarterRequested;
                        var candidate=SpatialEngineClutch.Step(PhysicalEngineOmega,spin[2],spin[3],c.Gear,throttle,engagement,h,c.MaxDriveWheelTorque,firing,starter,c.DrivetrainLosses,c.Car);
                        var actual=candidate;
                        double requested=candidate.WheelImpulse/h;
                        // TCS limits positive engine-to-wheel transfer only.
                        // Back-drive is a passive engine braking reaction.
                        if(ExperimentalTcs&&candidate.ClutchImpulse>0&&requested!=0)
                        {
                            double left=TcsWheelTorqueLimit(2,samples[2],commands[2],requested,h);
                            double right=TcsWheelTorqueLimit(3,samples[3],commands[3],requested,h);
                            double limit=Math.Min(Math.Abs(left),Math.Abs(right));
                            if(limit<Math.Abs(requested))
                            {
                                actual=SpatialEngineClutch.Step(PhysicalEngineOmega,spin[2],spin[3],c.Gear,throttle,engagement,h,limit,firing,starter,c.DrivetrainLosses,c.Car);
                                double cut=candidate.WheelImpulse-actual.WheelImpulse;
                                if(Math.Abs(cut)>0)
                                {
                                    if(Math.Abs(left)<=limit)tcsMask|=1<<2;
                                    if(Math.Abs(right)<=limit)tcsMask|=1<<3;
                                    tcsInterventions++;tcsCut+=2*Math.Abs(cut);tcsRejected+=2*cut;
                                }
                            }
                        }
                        PhysicalEngineOmega=actual.EngineOmega;
                        starterWork+=actual.StarterWork;if(starter)starterSlices++;
                        if(c.IgnitionSimulation)
                        {
                            if(PhysicalEngineRunning)
                            {
                                lowEngineSpeedSeconds=actual.EngineRpm<SpatialEngineClutch.StallRpm?lowEngineSpeedSeconds+h:0;
                                if(lowEngineSpeedSeconds>=SpatialEngineClutch.StallSeconds)
                                {PhysicalEngineRunning=false;lowEngineSpeedSeconds=0;stalls++;}
                            }
                            else if(starter&&actual.EngineRpm>=SpatialEngineClutch.RestartRpm)
                            {PhysicalEngineRunning=true;lowEngineSpeedSeconds=0;starts++;}
                        }
                        combustion+=actual.CombustionWork;engineDrag+=actual.DragLoss;clutchLoss+=actual.ClutchLoss;
                        gearLoss+=actual.GearLoss;finalDriveLoss+=actual.FinalDriveLoss;
                        engineMaxSliceResidual=Math.Max(engineMaxSliceResidual,Math.Abs(actual.EnergyResidual));
                        // Apply actual wheel impulse only through the existing
                        // tire integrator; do NOT copy candidate wheel speeds.
                        split=differential.Distribute(2*actual.WheelImpulse/h,samples[2].Attached,samples[3].Attached);
                    }
                    else if(ExperimentalTcs&&split.Left!=0)
                    {
                        double requested=split.Left;
                        double left=TcsWheelTorqueLimit(2,samples[2],commands[2],requested,h);
                        double right=TcsWheelTorqueLimit(3,samples[3],commands[3],requested,h);
                        double limited=Math.Sign(requested)*Math.Min(Math.Abs(left),Math.Abs(right));
                        double cut=requested-limited;
                        if(Math.Abs(cut)>0)
                        {
                            // Mask identifies limiting wheels, not all wheels
                            // affected by the common axle torque reduction.
                            if(Math.Abs(left)<=Math.Abs(limited))tcsMask|=1<<2;
                            if(Math.Abs(right)<=Math.Abs(limited))tcsMask|=1<<3;
                            tcsInterventions++;tcsCut+=2*Math.Abs(cut)*h;tcsRejected+=2*cut*h;
                            split=new RefinedAxleDifferential.Split(limited,limited,split.Rejected);
                        }
                    }
                    rearInput+=(split.Left+split.Right)*h;rejected+=split.Rejected*h;
                }
                fl+=samples[0].GroundForce;fr+=samples[1].GroundForce;
                rl+=samples[2].GroundForce;rr+=samples[3].GroundForce;
                if(samples[0].Attached&&!detached[0])attachedFl+=samples[0].GroundForce;
                if(samples[1].Attached&&!detached[1])attachedFr+=samples[1].GroundForce;
                for(int i=0;i<4;i++)
                {
                    var c=(RefinedSuspensionSupport.Corner)i;
                    var j=samples[i].ForceOnBody*h;
                    if(yawEligible&&(!samples[i].Attached||detached[i]||samples[i].GroundNormal.x!=0||
                        samples[i].GroundNormal.z!=0||samples[i].ExtraGroundForce.sqrMagnitude>0))yawEligible=false;
                    var roadImpulse=samples[i].GroundNormal*(samples[i].GroundForce*h);
                    // The secondary curb impulse is an external reaction,
                    // not additional tire grip. Include it in momentum audit.
                    if(samples[i].ExtraGroundForce.sqrMagnitude>0)
                        roadImpulse+=samples[i].ExtraGroundForce*h;
                    var lowerShare=j*(.5f*(1-StrutUpperWeight));var upperShare=j*(.5f*StrutUpperWeight);
                    Solver.ApplyImpulse(layout.MountNode(c,0),lowerShare);
                    Solver.ApplyImpulse(layout.MountNode(c,1),lowerShare);
                    Solver.ApplyImpulse(upperMounts[i,0],upperShare);
                    Solver.ApplyImpulse(upperMounts[i,1],upperShare);
                    if(CaptureTireYawLedger&&commands!=null)transferYaw[i]=transferYaw[i].Add(tireYawOrigin,samples[i].Mount,hub[i],j,false);
                    // Equal and opposite central strut impulses, plus external gravity and normal support.
                    var guideHub=Vector3.zero;
                    if(Guided)for(int slot=0;slot<2;slot++)
                    {
                        var g=guides[i,slot];
                        if(!g.Attached)continue;
                        var impulse=g.ForceOnHub*h;
                        Solver.ApplyImpulse(layout.MountNode(c,slot),-impulse*(1-InboardWeight));
                        Solver.ApplyImpulse(layout.MountNode((RefinedSuspensionSupport.Corner)(i^1),slot),-impulse*InboardWeight);
                        if(CaptureTireYawLedger&&commands!=null)transferYaw[i]=transferYaw[i].Add(tireYawOrigin,g.Anchor,hub[i],-impulse,true);
                        guideHub+=impulse;guide-=impulse;
                    }
                    velocity[i]+=(roadImpulse-j+guideHub+Vector3.down*(WheelMass*G*h))/WheelMass;
                    // Before it moves, with all else that pushes it. Held only afterwards, a wheel that bent links press against its
                    // stop went a little further than its speed in every slice, and a wreck in the air began to turn by itself.
                    bool jammed=false;
                    if(Model.YieldingStructure)
                    {
                        var cabin=SpatialWheelCabinContact.Resolve(Solver,hub[i],velocity[i],WheelMass,WheelAxis(i),TireRadius(i),h);
                        if(cabin.Clearance<0)
                        {
                            jammed=true;
                            if(loose[i]!=null){looseKick[i]+=cabin.Impulse;looseShift[i]+=cabin.Position-hub[i];}
                            hub[i]=cabin.Position;velocity[i]=cabin.Velocity;WheelCabinHits++;WheelCabinImpulse+=cabin.Impulse.magnitude;}
                    }
                    if(HubsBend)HoldHub(i,h,jammed);
                    if(commands!=null)
                    {
                        var command=commands[i];
                        if(differential!=null&&i>=2)command=new RefinedTireDrive.Command(i==2?split.Left:split.Right,command.BrakeTorque,command.Surface,command.SteerDegrees);
                        var result=ApplyTire(i,samples[i],command,h,out double released,out double aligning,out double rollingLoss);
                        pressureRollingLoss+=rollingLoss;
                        frontAligning+=aligning;
                        if(released>0){absMask|=1<<i;absInterventions++;absReleased+=released;}
                        tireImpulse+=result.Impulse;driveWork+=result.DriveWork;
                        tireLoss+=result.ContactLoss;brakeLoss+=result.BrakeLoss;
                        if(ExperimentalTireCondition)tireConditionLoss[i]+=Math.Max(0,result.ContactLoss);
                        if(ExperimentalBrakeThermal)brakeThermalLoss[i]+=Math.Max(0,result.BrakeLoss);
                        angular=Math.Max(angular,Math.Abs(result.AngularResidual));
                    }
                    else
                    {
                        if(ExperimentalTireRelaxation)tireRelaxation[i].Reset();
                        if(ExperimentalSlidingGrip)ResetSlidingGrip(i);
                    }
                    if(road!=null&&road.TrySweepCurb(hub[i],velocity[i]*h,TireRadius(i),out var hit))
                    {
                        var before=velocity[i];
                        var response=SpatialCurbSweep.Resolve(hub[i],before,h,WheelMass,hit);
                        hub[i]=response.Position;velocity[i]=response.Velocity;
                        var curbImpulse=(velocity[i]-before)*WheelMass;
                        roadImpulse+=curbImpulse;
                        if(ExperimentalTirePressure)
                            tireImpactDamage[i]=Math.Min(1,tireImpactDamage[i]+SpatialTirePressure.ImpactDamage(curbImpulse.magnitude));
                        if(ExperimentalBrakeWear)
                            brakeImpactDamage[i]=Math.Min(1,brakeImpactDamage[i]+SpatialBrakeWear.CollisionIncrement(curbImpulse.magnitude));
                        if(ExperimentalMechanicalParking&&i>=2)parkingCable[i]=parkingCable[i].Impact(curbImpulse.magnitude);
                        if(ExperimentalBrakeHydraulics)
                        {
                            int circuit=SpatialBrakeHydraulics.Circuit(i);
                            circuitImpact[circuit]=Math.Min(1,circuitImpact[circuit]+SpatialBrakeHydraulics.ImpactIncrement(curbImpulse.magnitude));
                        }
                        if(samples[i].Attached&&!detached[i])
                        {
                            if(i==0)frontLeftCurb+=curbImpulse.magnitude;
                            if(i==1)frontRightCurb+=curbImpulse.magnitude;
                        }
                        ccdHits++;ccdLoss+=response.KineticLoss;
                    }
                    else hub[i]+=velocity[i]*h;
                    if(obstacles.Length>0)
                    {
                        // Frictionless, inelastic endpoint contact. The hub is
                        // pushed to the face; the guides and strut carry the
                        // reaction into the body on the next slices.
                        var axis=WheelAxis(i);
                        for(int b=0;b<obstacles.Length;b++)
                        {
                            var box=obstacles[b];if(box.Velocity!=Vector3.zero){obstacleHub+=HitMovingBox(i,b,box,axis);continue;}
                            var contact=SpatialWheelObstacleContact.Resolve(box,hub[i],velocity[i],WheelMass,axis,TireRadius(i),loose[i]==null?Solver.Middle:null);
                            if(contact.Correction==0&&contact.Impulse.sqrMagnitude==0)continue;
                            hub[i]=contact.Position;velocity[i]=contact.Velocity;
                            roadImpulse+=contact.Impulse;
                            obstacleHub+=contact.Impulse;obstacleHubHits++;obstacleHubLoss+=contact.KineticLoss;
                        }
                    }
                    if(!Finite(hub[i])||!Finite(velocity[i]))throw new InvalidOperationException("Nonfinite hub state");
                    spring+=j;ground+=roadImpulse;
                }
                if(differential!=null)
                {
                    double deliveredAxleTorque=split.Left+split.Right;
                    var coupling=differential.Couple(spin[2],spin[3],WheelInertia,h,rearConnected,deliveredAxleTorque,carrierBefore,LastLsdAppliedFactor);
                    LastDifferentialAbsoluteImpulse+=Math.Abs(coupling.LeftImpulse);
                    if(rearConnected&&differential.Kind==RefinedAxleDifferential.Mode.LimitedSlip)
                        LastDifferentialImpulseBudget+=differential.CouplingCapacity(deliveredAxleTorque,carrierBefore,LastLsdAppliedFactor)*h;
                    spin[2]=coupling.LeftSpeed;spin[3]=coupling.RightSpeed;
                    differentialLoss+=coupling.Loss;differentialResidual=Math.Max(differentialResidual,Math.Abs(coupling.Residual));
                }
                double sliceNormalWork=0;
                if(road!=null&&road.UseBodyTerrainContact)
                {
                    var contact=SpatialBodyTerrainContact.Apply(Model,Solver,road,h);
                    bodyTerrain+=contact.Impulse;bodyTerrainHits+=contact.Hits;
                    bodyTerrainWork+=contact.Work;bodyTerrainDepth=Mathf.Max(bodyTerrainDepth,contact.MaxPenetration);
                    bodyTerrainFriction+=contact.FrictionImpulse;bodyTerrainFrictionLoss+=contact.FrictionLoss;
                    sliceNormalWork=contact.NormalWork;
                }
                Solver.Step(h,inner,Vector3.down*G);
                if(audit)
                {
                    double elasticNext=SpatialBodyTerrainContact.StoredEnergy(Model,Solver,road);
                    double residual=elasticNext-elasticPrevious+sliceNormalWork;
                    maxPositiveSliceResidual=Math.Max(maxPositiveSliceResidual,residual);
                    elasticPrevious=elasticNext;
                }
                gravity+=Vector3.down*(TotalMass*G*h);
            }
            graph.Refresh();RefreshDamage();
            // Apply thermal/wear updates only after the full mechanical tick;
            // all four wheels used the previous committed condition throughout.
            if(ExperimentalTireCondition)
            {
                for(int i=0;i<4;i++)
                {
                    var result=SpatialTireCondition.Step(tireCondition[i],tireConditionLoss[i],
                        Math.Min(300,velocity[i].magnitude),dt);
                    if(Math.Abs(result.Residual)>1e-7*Math.Max(1,tireCondition[i].Heat+result.ContactLoss))
                        throw new InvalidOperationException("Tire heat ledger failed");
                    lastTireCondition[i]=result;tireCondition[i]=result.Stored;
                }
            }
            // Service brake fade is held at the previous committed
            // temperature during all coupling slices, before the ABS cap.
            if(ExperimentalBrakeThermal)
                for(int i=0;i<4;i++)
                {
                    var result=SpatialBrakeThermal.Step(brakeThermal[i],brakeThermalLoss[i],
                        Math.Min(300,velocity[i].magnitude),dt);
                    if(Math.Abs(result.Residual)>1e-7*Math.Max(1,brakeThermal[i].Heat+result.Input))
                        throw new InvalidOperationException("Brake heat ledger failed");
                    if(ExperimentalBrakeWear)
                        brakeWear[i]=SpatialBrakeWear.Step(brakeWear[i],result.Input,
                            .5*brakeThermal[i].TemperatureC+.5*result.Stored.TemperatureC,brakeImpactDamage[i],dt);
                    lastBrakeThermal[i]=result;brakeThermal[i]=result.Stored;
                }
            // Transfer existing rotor heat, not a second mechanical source.
            // Use the previous circuit fill, then commit hydraulic leakage.
            if(ExperimentalBrakeFluid)
            {
                for(int circuit=0;circuit<2;circuit++)
                {
                    int a=circuit,b=3-circuit;
                    var result=SpatialBrakeFluid.Step(brakeFluid[circuit],brakeThermal[a],brakeThermal[b],
                        brakeCircuits[circuit].Fill,Math.Min(300,.5*velocity[a].magnitude+.5*velocity[b].magnitude),dt);
                    double scale=Math.Max(1,brakeFluid[circuit].Heat+brakeThermal[a].Heat+brakeThermal[b].Heat);
                    if(!Finite(result.Residual)||Math.Abs(result.Residual)>1e-7*scale)
                        throw new InvalidOperationException("Brake fluid heat ledger failed");
                    lastBrakeFluid[circuit]=result;brakeFluid[circuit]=result.Stored;
                    lastBrakeThermal[a]=lastBrakeThermal[a].WithFluidTransfer(result.First,result.FirstTransfer);
                    lastBrakeThermal[b]=lastBrakeThermal[b].WithFluidTransfer(result.Second,result.SecondTransfer);
                    brakeThermal[a]=result.First;brakeThermal[b]=result.Second;
                }
            }
            // Hold circuit integrity across mechanical slices. Commit
            // leakage and broken-line damage only at full tick completion.
            if(ExperimentalBrakeHydraulics)
            {
                for(int circuit=0;circuit<2;circuit++)
                {
                    double demand=0;
                    for(int i=0;i<4;i++)if(SpatialBrakeHydraulics.Circuit(i)==circuit)
                    {
                        if(detached[i])circuitImpact[circuit]=1;
                        if(commands!=null)demand=Math.Max(demand,
                            (ExperimentalRscBrake?combinedServicePeak[i]:Math.Min(RefinedWheelRotation.MaximumTorque,commands[i].BrakeTorque+(ExperimentalEsc?escAddedTorque[i]:0)))/RefinedWheelRotation.MaximumTorque);
                    }
                    brakeCircuits[circuit]=SpatialBrakeHydraulics.Step(brakeCircuits[circuit],circuitImpact[circuit],demand,dt);
                    if(ExperimentalBrakePressure)
                    {
                        // Clamp committed pressure to the new ceiling before
                        // exposing it to diagnostics or the next mechanical tick.
                        double ceiling=brakeCircuits[circuit].PressureFactor*(ExperimentalBrakeFluid?brakeFluid[circuit].Factor:1);
                        for(int i=0;i<4;i++)if(SpatialBrakeHydraulics.Circuit(i)==circuit)
                        {
                            brakePressure[i]=new SpatialBrakePressure.State(detached[i]?0:Math.Min(ceiling,brakePressure[i].Fraction));
                            if(detached[i]||ceiling==0)absValve[i]=SpatialAbsValve.Mode.Inactive;
                        }
                    }
                }
            }
            // Commit pressure after the mechanical tick, so all slices used
            // the same previous pressure. Detached and airborne tires leak too.
            double pressureElasticBefore=0,pressureElasticAfter=0;
            if(ExperimentalTirePressure)
                for(int i=0;i<4;i++)
                {
                    var next=SpatialTirePressure.Step(tirePressure[i],tireImpactDamage[i],dt);
                    if(ExperimentalPressureMechanics)
                    {
                        AuditPressureCommit(i,tirePressure[i],next,groundHeights,road,out double before,out double after);
                        pressureElasticBefore+=before;pressureElasticAfter+=after;
                    }
                    tirePressure[i]=next;
                }
            double engineResidual=engine.HasValue?.5*SpatialEngineClutch.EngineInertia*PhysicalEngineOmega*PhysicalEngineOmega-
                engineStart+driveWork-combustion-starterWork+engineDrag+clutchLoss+gearLoss+finalDriveLoss:0;
            if(engine.HasValue&&(!Finite(engineResidual)||Math.Abs(engineResidual)>1e-6*Math.Max(1,engineStart+combustion+starterWork)))
                throw new InvalidOperationException("Integrated engine/clutch transfer audit failed");
            if(ExperimentalAssistFailsafe)
            {
                // Re-sample committed contact and brake capacity. Preserve
                // applied-tick telemetry but never carry invalid filter state.
                for(int i=0;i<4;i++)
                {
                    var c=(RefinedSuspensionSupport.Corner)i;
                    samples[i]=road==null?Evaluate(c,groundHeights[i]):EvaluateRoad(c,road);
                }
                LastAssistStatus=AssistStatus(commands);LastAssistFaults|=LastAssistStatus.Faults;
                if(!LastAssistStatus.EscAllowed){escRelease.Reset();if(ExperimentalEscRoadFrame)LastEscRoadFrame=default;}
                if(ExperimentalEscRoadFrame||ExperimentalRscRoadFrame)
                {
                    SampleAssistRoadNormal();
                    if(sharedRoadQuality!=SpatialRscRoadFrame.Quality.Ready)
                    {
                        if(ExperimentalEscRoadFrame){LastEscRoadFrame=new SpatialEscRoadFrame.Result(sharedRoadQuality);escRelease.Reset();}
                        if(ExperimentalRscRoadFrame){ResetRscRoadFrame();LastRscRoadFrame=new SpatialRscRoadFrame.Result(sharedRoadQuality);rscRelease.Reset();rscHeldMask=0;}
                    }
                }
                if(!LastAssistStatus.RscAllowed){rscRelease.Reset();if(ExperimentalRscRoadFrame)ResetRscRoadFrame();}
                if(!LastAssistStatus.RscAllowed||(rscHeldMask&LastAssistStatus.AvailableMask)==0)rscHeldMask=0;
            }
            if(ExperimentalLsdCondition)
            {
                LastLsdCondition=SpatialLsdCondition.Step(LsdCondition,differentialLoss,Math.Min(300,(Solver.Momentum()/SprungMass).magnitude),dt);
                LsdCondition=LastLsdCondition.Stored;
            }
            if(captureYaw)
            {
                double tractionYaw=0,bodyReactionYaw=0,hubReactionYaw=0;
                for(int i=0;i<4;i++)
                {
                    tractionYaw+=tireYaw[i].Yaw;bodyReactionYaw+=transferYaw[i].BodyYaw;hubReactionYaw+=transferYaw[i].HubYaw;
                }
                yawEligible&=ccdHits==0&&bodyTerrainHits==0&&obstacleHubHits==0&&
                    (Solver.ContactImpulse-contactBefore).sqrMagnitude==0&&
                    (Solver.StaticConstraintImpulse-constraintBefore).sqrMagnitude==0;
                LastOrbitalYawAudit=new OrbitalYawAudit(yawEligible,LocalBodyYaw(tireYawOrigin)-bodyYawStart,
                    LocalHubYaw(tireYawOrigin)-hubYawStart,tractionYaw,bodyReactionYaw,hubReactionYaw);
            }
            var bodyContact=Solver.ContactImpulse-contactBefore+bodyTerrain;var obstacleBody=Vector3.zero;
            if(obstacles.Length>0)
            {
                // Sustained box pressure is a constraint force, not an impact.
                var held=Solver.StaticConstraintImpulse-constraintBefore;
                bodyContact+=held;obstacleBody=Solver.BoxContactImpulse-boxBefore+held;
            }
            if(Model.YieldingStructure)
            {
                float pushed=obstacleBody.magnitude;
                if(!Solver.HasMovingBoxes&&pushed>0&&Vector3.Dot(Solver.Momentum(),obstacleBody)>0)
                {
                    // Crumpled metal pushes back with only a part of the force that crumpled it. The obstacle gives that much less.
                    var less=obstacleBody*-RefinedFrontChassis.Unloading;var by=less/(TotalMass-(detached[0]?WheelMass:0)-(detached[1]?WheelMass:0)-(detached[2]?WheelMass:0)-(detached[3]?WheelMass:0));
                    for(int i=0;i<Solver.NodeCount;i++)Solver.ApplyImpulse(i,by*Model.Node(i).Mass);
                    for(int i=0;i<4;i++)if(!detached[i])velocity[i]+=by;
                    obstacleBody+=less;bodyContact+=less;
                }
                if(SteadyBody)Solver.SettleDamage(14,RefinedFrontChassis.SteadyRate/(1+pushed/RefinedFrontChassis.SteadyImpulse),dt,true);
                else if(pushed<RefinedFrontChassis.SettleImpulse)Solver.SettleDamage(14,RefinedFrontChassis.SettleRate,dt);
            }
            return new Tick(spring,ground,gravity,guide,tireImpulse,driveWork,tireLoss,brakeLoss,angular,
                new WheelLoads(fl/Slices,fr/Slices,rl/Slices,rr/Slices),bodyContact,differentialLoss,rearInput,rejected,differentialResidual,ccdHits,ccdLoss,
                bodyTerrain,bodyTerrainHits,bodyTerrainWork,bodyTerrainDepth,bodyTerrainFriction,bodyTerrainFrictionLoss,
                audit,elasticStart,elasticPrevious,maxPositiveSliceResidual,absMask,absInterventions,absReleased,
                tcsMask,tcsInterventions,tcsCut,tcsRejected,engine.HasValue,combustion,engineDrag,clutchLoss,engineResidual,engineMaxSliceResidual,starterWork,stalls,starts,starterSlices,gearLoss,finalDriveLoss,
                frontAligning,frontLeftCurb,frontRightCurb,attachedFl/Slices,attachedFr/Slices,pressureRollingLoss,pressureElasticBefore,pressureElasticAfter,
                obstacleHub,obstacleHubHits,obstacleHubLoss,obstacleBody);
        }
    }
}
