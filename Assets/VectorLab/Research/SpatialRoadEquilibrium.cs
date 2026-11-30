using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Constrained static approximation: rigid sprung body, fixed horizontal
    // hub positions, zero velocities. No tangential/friction or chassis
    // deformation equilibrium claim. Never changes spring/guide rest lengths.
    public static class SpatialRoadEquilibrium
    {
        public const int Variables=7,MaxIterations=16;
        public readonly struct Result
        {
            public readonly bool Attempted,Accepted;
            public readonly double InitialResidual,FinalResidual;
            public readonly int Iterations;
            public readonly SpatialRoadSpawn.Pose Pose;
            public readonly Vector3[] Hubs;
            public Result(bool accepted,double initial,double final,int iterations,SpatialRoadSpawn.Pose pose,Vector3[] hubs)
            {Attempted=true;Accepted=accepted;InitialResidual=initial;FinalResidual=final;Iterations=iterations;Pose=pose;Hubs=hubs;}
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static double Norm(double[] a)
        {double sum=0;foreach(double x in a)sum+=x*x;return Math.Sqrt(sum);}
        // Pivoted small dense linear solve; singular Jacobians fail closed.
        private static bool Solve(double[,] a,double[] b,out double[] x)
        {
            int n=Variables;x=new double[n];
            for(int k=0;k<n;k++)
            {
                int pivot=k;
                for(int i=k+1;i<n;i++)if(Math.Abs(a[i,k])>Math.Abs(a[pivot,k]))pivot=i;
                if(!Finite(a[pivot,k])||Math.Abs(a[pivot,k])<1e-5)return false;
                if(pivot!=k)
                {
                    for(int j=k;j<n;j++){double q=a[k,j];a[k,j]=a[pivot,j];a[pivot,j]=q;}
                    double t=b[k];b[k]=b[pivot];b[pivot]=t;
                }
                for(int i=k+1;i<n;i++)
                {
                    double scale=a[i,k]/a[k,k];
                    for(int j=k;j<n;j++)a[i,j]-=scale*a[k,j];
                    b[i]-=scale*b[k];
                }
            }
            for(int i=n-1;i>=0;i--)
            {
                double q=b[i];
                for(int j=i+1;j<n;j++)q-=a[i,j]*x[j];
                x[i]=q/a[i,i];if(!Finite(x[i]))return false;
            }
            return true;
        }
        public static Result Create(RefinedSpatialRoad road,RefinedFrontChassis model,RefinedSuspensionSupport layout,
            SpatialRoadSpawn.Pose initial,Vector3[] restHubs,Vector3[] tops,Vector3[,] anchors,
            float[] freeLength,float[,] guideRest,float guideStiffness)
        {
            var initialHubs=new Vector3[4];
            for(int i=0;i<4;i++)initialHubs[i]=initial.Transform(restHubs[i]);
            var x=new double[Variables];
            SpatialRoadSpawn.Pose Pose(double[] v)=>new SpatialRoadSpawn.Pose(
                initial.Roll+(float)(v[2]*180/Math.PI),initial.Pitch+(float)(v[1]*180/Math.PI),initial.Lift+(float)v[0]);
            Vector3[] Hubs(double[] v)
            {
                var result=new Vector3[4];
                for(int i=0;i<4;i++)result[i]=initialHubs[i]+Vector3.up*(float)v[i+3];
                return result;
            }
            bool Bounds(double[] v)
            {
                for(int i=0;i<Variables;i++)if(!Finite(v[i])||Math.Abs(v[i])>(i==1||i==2?.12:.18))return false;
                var pose=Pose(v);
                return Math.Abs(pose.Pitch)<=30&&Math.Abs(pose.Lift)<=2;
            }
            bool Clearance(SpatialRoadSpawn.Pose pose)
            {
                for(int i=0;i<model.NodeCount;i++)
                {
                    var node=model.Node(i);var p=pose.Transform(node.Position);var sample=road.ContactAt(p);
                    if(Vector3.Dot(p-sample.Point,sample.Normal)<node.Radius+.005f)return false;
                }
                return true;
            }
            double[] Residual(double[] v)
            {
                var pose=Pose(v);var hubs=Hubs(v);var center=pose.Transform(layout.RestCenterOfMass);
                var force=Vector3.down*(layout.TotalMass*RefinedSuspensionSupport.Gravity);
                var moment=Vector3.zero;var result=new double[Variables];
                for(int i=0;i<4;i++)
                {
                    var hub=hubs[i];var top=pose.Transform(tops[i]);var delta=top-hub;float len=delta.magnitude;
                    var spring=delta.normalized*Mathf.Clamp(RefinedSuspensionSupport.SpringRate*
                        Mathf.Clamp(freeLength[i]-len,0,RefinedSuspensionSupport.MaxCompression),0,RefinedSuspensionSupport.MaxForce);
                    force+=spring;moment+=Vector3.Cross(top-center,spring);
                    var wheel=-spring+Vector3.down*(RefinedSpatialSuspension.WheelMass*RefinedSuspensionSupport.Gravity);
                    for(int j=0;j<2;j++)
                    {
                        var anchor=pose.Transform(anchors[i,j]);var d=anchor-hub;
                        var guide=d.normalized*Mathf.Clamp(guideStiffness*(d.magnitude-guideRest[i,j]),
                            -RefinedSpatialSuspension.GuideMaxForce,RefinedSpatialSuspension.GuideMaxForce);
                        wheel+=guide;force-=guide;moment-=Vector3.Cross(anchor-center,guide);
                    }
                    var contact=road.ContactAt(hub);
                    float penetration=RefinedUnsprungSuspension.Radius-Vector3.Dot(hub-contact.Point,contact.Normal);
                    wheel+=contact.Normal*Mathf.Clamp(penetration*RefinedUnsprungSuspension.TireRate,0,RefinedUnsprungSuspension.MaxTireForce);
                    result[i+3]=wheel.y;
                }
                result[0]=force.y;result[1]=moment.x/2;result[2]=moment.z/2;
                return result;
            }
            var residual=Residual(x);double start=Norm(residual),best=start;int iterations=0;
            if(!Finite(start))throw new InvalidOperationException("Invalid initial static residual");
            for(int iteration=0;iteration<MaxIterations&&best>1;iteration++)
            {
                iterations=iteration+1;
                var a=new double[Variables,Variables];var rhs=new double[Variables];
                const double step=.0002;
                for(int j=0;j<Variables;j++)
                {
                    var trial=(double[])x.Clone();trial[j]+=step;var plus=Residual(trial);
                    trial[j]-=2*step;var minus=Residual(trial);
                    for(int i=0;i<Variables;i++)a[i,j]=(plus[i]-minus[i])/(2*step);
                }
                for(int i=0;i<Variables;i++)rhs[i]=-residual[i];
                if(!Solve(a,rhs,out var change))break;
                bool accepted=false;
                for(double scale=1;scale>=1.0/128;scale*=.5)
                {
                    var trial=(double[])x.Clone();
                    for(int i=0;i<Variables;i++)trial[i]+=scale*change[i];
                    if(!Bounds(trial))continue;
                    var next=Residual(trial);double norm=Norm(next);
                    if(!Finite(norm)||norm>=best||!Clearance(Pose(trial)))continue;
                    x=trial;residual=next;best=norm;accepted=true;break;
                }
                if(!accepted)break;
            }
            // Only commit a substantially better admissible solution. A
            // nonconverged attempt remains observable and never changes pose.
            double weight=(layout.TotalMass+4*RefinedSpatialSuspension.WheelMass)*RefinedSuspensionSupport.Gravity;
            bool use=best<start*.98&&best<=.03*weight&&Clearance(Pose(x));
            return new Result(use,start,use?best:start,iterations,use?Pose(x):initial,use?Hubs(x):initialHubs);
        }
    }
}
