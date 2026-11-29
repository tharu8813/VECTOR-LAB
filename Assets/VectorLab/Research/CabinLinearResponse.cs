using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Small-displacement tangent of the axial + straight-bend cabin only.
    // Rear ring clamped, no crush, plasticity, contact or prestress.
    public sealed class CabinLinearResponse
    {
        public enum LoadCase { Axial, Bending, Torsion }
        public readonly struct Result
        {
            public readonly double Displacement,Stiffness,Energy,Residual,MaxDisplacement;
            public Result(double d,double k,double energy,double residual,double maximum)
            {Displacement=d;Stiffness=k;Energy=energy;Residual=residual;MaxDisplacement=maximum;}
        }
        private readonly double[,] matrix,factor;
        private readonly int size,rings;
        public CabinLinearResponse(bool dense,bool referenceMatched=false)
        {
            if(referenceMatched&&!dense)throw new ArgumentException("Reference matching applies only to dense cabin.");
            var coarse=new RefinedChassis();var fine=new DenseCabinChassis(referenceMatched);
            rings=dense?5:3;int count=rings*7;size=(count-7)*3;
            matrix=new double[size,size];factor=new double[size,size];
            NodeBeamSolver.NodeSpec Node(int i)=>dense?fine.Node(i):coarse.Node(i);
            NodeBeamSolver.BeamSpec Beam(int i)=>dense?fine.Beam(i):coarse.Beam(i);
            NodeBeamSolver.BendSpec Bend(int i)=>dense?fine.Bend(i):coarse.Bend(i);
            int beams=dense?fine.BeamCount:coarse.BeamCount;
            int bends=dense?fine.BendCount:coarse.BendCount;
            for(int i=0;i<beams;i++)
            {
                var b=Beam(i);
                if(b.A>=count||b.B>=count)continue;
                if(b.TensionOnly)throw new InvalidOperationException("Unilateral beam in linear coupon.");
                Vector3 delta=Node(b.B).Position-Node(b.A).Position;
                double length=Math.Sqrt((double)delta.x*delta.x+(double)delta.y*delta.y+(double)delta.z*delta.z);
                var row=new double[size];
                for(int q=0;q<3;q++)
                {
                    Add(row,b.A,q,-delta[q]/length);
                    Add(row,b.B,q,delta[q]/length);
                }
                Accumulate(row,b.Stiffness);
            }
            for(int i=0;i<bends;i++)
            {
                var j=Bend(i);var left=Beam(j.LeftBeam);var right=Beam(j.RightBeam);
                int middle=left.A==right.A||left.A==right.B?left.A:left.B;
                int a=left.A==middle?left.B:left.A,b=right.A==middle?right.B:right.A;
                if(a>=count||b>=count||middle>=count)continue;
                Vector3 u=Node(a).Position-Node(middle).Position,v=Node(b).Position-Node(middle).Position;
                double l=u.magnitude,m=v.magnitude;
                if(Vector3.Dot(u.normalized,v.normalized)>-.99999f)
                    throw new InvalidOperationException("Nonstraight bend in linear coupon.");
                // U = .5*k*|P*(da-db)/L + P*(dc-db)/R|^2,
                // P projects transverse to the undeformed straight member.
                for(int p=0;p<3;p++)
                {
                    var row=new double[size];
                    for(int q=0;q<3;q++)
                    {
                        double t=(p==q?1:0)-(double)u[p]*u[q]/(l*l);
                        Add(row,a,q,t/l);Add(row,b,q,t/m);Add(row,middle,q,-t*(1/l+1/m));
                    }
                    Accumulate(row,j.Stiffness);
                }
            }
            // Cholesky; never hide a mechanism with a diagonal regularizer.
            for(int i=0;i<size;i++)for(int j=0;j<=i;j++)
            {
                double q=matrix[i,j];
                for(int k=0;k<j;k++)q-=factor[i,k]*factor[j,k];
                if(i==j)
                {
                    if(!(q>1e-6)||double.IsInfinity(q))throw new InvalidOperationException("Singular cabin tangent.");
                    factor[i,j]=Math.Sqrt(q);
                }
                else factor[i,j]=q/factor[j,j];
            }
        }
        private static void Add(double[] row,int node,int axis,double value)
        {if(node>=7)row[(node-7)*3+axis]+=value;}
        private void Accumulate(double[] row,double stiffness)
        {
            for(int i=0;i<size;i++)if(row[i]!=0)
                for(int j=0;j<size;j++)if(row[j]!=0)matrix[i,j]+=stiffness*row[i]*row[j];
        }
        public Result Solve(LoadCase mode,double load)
        {
            if(!(load>0)||double.IsInfinity(load))throw new ArgumentException("Positive finite load required.");
            var f=new double[size];int first=(rings-1)*7;
            if(mode==LoadCase.Torsion)
            {
                Add(f,first,1,-load/1.44);Add(f,first+1,1,load/1.44);
            }
            else if(mode==LoadCase.Axial||mode==LoadCase.Bending)
                for(int i=0;i<7;i++)Add(f,first+i,mode==LoadCase.Axial?2:1,load/7);
            else throw new ArgumentOutOfRangeException(nameof(mode));
            var y=new double[size];var x=new double[size];
            for(int i=0;i<size;i++)
            {
                double q=f[i];for(int j=0;j<i;j++)q-=factor[i,j]*y[j];
                y[i]=q/factor[i,i];
            }
            for(int i=size-1;i>=0;i--)
            {
                double q=y[i];for(int j=i+1;j<size;j++)q-=factor[j,i]*x[j];
                x[i]=q/factor[i,i];
            }
            double work=0,energy=0,residual=0,maximum=0;
            for(int i=0;i<size;i++)
            {
                double kx=0;for(int j=0;j<size;j++)kx+=matrix[i,j]*x[j];
                work+=f[i]*x[i];energy+=.5*x[i]*kx;
                residual=Math.Max(residual,Math.Abs(kx-f[i]));
                maximum=Math.Max(maximum,Math.Abs(x[i]));
            }
            double displacement=work/load; // work-conjugate mean deflection or twist (rad)
            if(!(displacement>0))throw new InvalidOperationException("Invalid compliance.");
            return new Result(displacement,load/displacement,energy,residual,maximum);
        }
    }
}
