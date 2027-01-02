using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Horizontal tire adapter: wheel spin is independent, but horizontal
    // motion is constrained to the two body mount nodes. Unsprung scalar
    // mass remains vertical-only; no extra effective body mass is invented.
    public sealed class RefinedTireDrive
    {
        public readonly struct Command
        {
            public readonly double DriveTorque,BrakeTorque,Surface,SteerDegrees;
            public Command(double drive,double brake=0,double surface=1,double steerDegrees=0)
            {DriveTorque=drive;BrakeTorque=brake;Surface=surface;SteerDegrees=steerDegrees;}
            public void Validate()
            {
                if(!Finite(DriveTorque)||Math.Abs(DriveTorque)>RefinedWheelRotation.MaximumTorque||
                    !Finite(BrakeTorque)||BrakeTorque<0||BrakeTorque>RefinedWheelRotation.MaximumTorque||
                    !Finite(Surface)||Surface<0||Surface>2||!Finite(SteerDegrees)||Math.Abs(SteerDegrees)>RefinedDrivingPowertrain.MaxSteeringDegrees)throw new ArgumentException("Invalid tire command");
            }
        }
        public readonly struct Result
        {
            public readonly Vector3 Impulse;
            public readonly double DriveWork,ContactLoss,BrakeLoss,AngularResidual;
            public Result(Vector3 impulse,double drive,double contact,double brake,double angular)
            {Impulse=impulse;DriveWork=drive;ContactLoss=contact;BrakeLoss=brake;AngularResidual=angular;}
        }
        private const double I=RefinedWheelRotation.DefaultInertia,R=RefinedUnsprungSuspension.Radius;
        private readonly int[] mountA=new int[4],mountB=new int[4];
        private readonly double[] inverseMass=new double[4];
        private readonly double[] previousSteering=new double[4];
        private readonly float[] steerCos=new float[4],steerSin=new float[4];
        private readonly NodeBeamSolver solver;
        private readonly double[] spin=new double[4];
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        internal RefinedTireDrive(RefinedFrontChassis model,RefinedSuspensionSupport layout,NodeBeamSolver solver)
        {
            this.solver=solver;
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                mountA[i]=layout.MountNode(c,0);mountB[i]=layout.MountNode(c,1);
                inverseMass[i]=.25*(1.0/model.Node(mountA[i]).Mass+1.0/model.Node(mountB[i]).Mass);
                previousSteering[i]=double.NaN;
            }
        }
        internal void Reset(){Array.Clear(spin,0,spin.Length);}
        public double AngularSpeed(RefinedSuspensionSupport.Corner c)=>spin[(int)c];
        public double Rpm(RefinedSuspensionSupport.Corner c)=>AngularSpeed(c)*60/(2*Math.PI);
        internal Result Apply(RefinedSuspensionSupport.Corner c,RefinedUnsprungSuspension.Sample support,Command command,float h)
        {
            int i=(int)c,a=mountA[i],b=mountB[i];
            // Longitudinal direction follows the local lower structural rail.
            var forward=solver.Position(i<2?b:a)-solver.Position(i<2?a:b);
            forward.y=0;
            bool valid=forward.sqrMagnitude>1e-6f;
            forward=valid?forward.normalized:Vector3.forward;
            if(command.SteerDegrees!=0)
            {
                // The command angle stays constant across all coupling slices,
                // but the deforming rail and contact velocity remain live.
                if(previousSteering[i]!=command.SteerDegrees)
                {
                    double angle=command.SteerDegrees*Math.PI/180;
                    steerCos[i]=(float)Math.Cos(angle);steerSin[i]=(float)Math.Sin(angle);
                    previousSteering[i]=command.SteerDegrees;
                }
                forward=(forward*steerCos[i]+Vector3.Cross(Vector3.up,forward)*steerSin[i]).normalized;
            }
            var right=Vector3.Cross(Vector3.up,forward);
            var velocity=(solver.Velocity(a)+solver.Velocity(b))*.5f;
            double u=Vector3.Dot(velocity,forward),v=Vector3.Dot(velocity,right);
            double w0=spin[i],drive=command.DriveTorque*h,w=w0+drive/I;
            double driveWork=.5*I*(w*w-w0*w0);
            double load=support.Attached&&valid?support.TireForce:0;
            var tire=RefinedTireFriction.Evaluate(u,v,w,load,R,command.Surface);
            // Equal half impulses at both nodes: centroid inverse mass
            // equals one quarter of their individual inverse mass sum.
            double inverse=inverseMass[i];
            double slip=R*w-u;
            double jx=tire.LongitudinalForce*h,jy=tire.LateralForce*h;
            jx=Math.Sign(jx)*Math.Min(Math.Abs(jx),Math.Abs(slip)/(inverse+R*R/I));
            jy=Math.Sign(jy)*Math.Min(Math.Abs(jy),Math.Abs(v)/inverse);
            var impulse=forward*(float)jx+right*(float)jy;
            double contactLoss=jx*slip-jy*v-.5*((inverse+R*R/I)*jx*jx+inverse*jy*jy);
            w-=R*jx/I;
            double contacted=w;
            double brake=-Math.Sign(w)*Math.Min(command.BrakeTorque*h,Math.Abs(w)*I);
            w+=brake/I;if(Math.Abs(w)<1e-12)w=0;
            double brakeLoss=.5*I*(contacted*contacted-w*w);
            double angularResidual=I*(w-w0)-drive-brake+R*jx;
            if(!Finite(w)||Math.Abs(w)>2000||!Finite(contactLoss)||contactLoss< -1e-7||
                !Finite(brakeLoss)||brakeLoss< -1e-7||!Finite(angularResidual))
                throw new InvalidOperationException("Coupled tire audit failed");
            solver.ApplyImpulse(a,impulse*.5f);solver.ApplyImpulse(b,impulse*.5f);
            spin[i]=w;
            return new Result(impulse,driveWork,contactLoss,brakeLoss,angularResidual);
        }
    }
}
