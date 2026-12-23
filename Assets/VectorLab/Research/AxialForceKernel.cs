using System;
using UnityEngine;

namespace VectorLab.Research
{
    public struct AxialForceArrays
    {
        public NodeBeamSolver.BeamSpec[] Beams;
        public Vector3[] Positions,Velocities,Initial,Forces,BendAxes;
        public float[] Original,Rest,BendLengths;
        public bool[] Broken;
        public bool CacheBend,TrackEnergy;
        public float Step;
    }
    // Axial beam forces from index start on, in beam order. Returns the first
    // beam that must break or yield, untouched, or the beam count. The solver
    // handles that beam itself and calls again from the next one.
    // Damping loss is summed in the same order when energy is tracked. State
    // changes keep a single implementation and results stay bit-identical.
    public interface IAxialForceKernel
    {
        int Run(int start,in AxialForceArrays data,ref double dampingLoss);
    }
    // Reference used outside Unity and by the parity checks.
    public sealed class ManagedAxialForceKernel:IAxialForceKernel
    {
        public static readonly ManagedAxialForceKernel Instance=new ManagedAxialForceKernel();
        public int Run(int start,in AxialForceArrays d,ref double dampingLoss)
        {
                for(int i=start;i<d.Beams.Length;i++)
                {
                    if(d.Broken[i])continue;
                    var b=d.Beams[i];
                    Vector3 a=d.Positions[b.A],z=d.Positions[b.B];
                    float dx=z.x-a.x,dy=z.y-a.y,dz=z.z-a.z;
                    float length=(float)Math.Sqrt(dx*dx+dy*dy+dz*dz);
                    float x,y,w;
                    if(length>1e-7f){x=dx/length;y=dy/length;w=dz/length;}
                    else {var initial=d.Initial[i];x=initial.x;y=initial.y;w=initial.z;}
                    float original=d.Original[i],rest=d.Rest[i];
                    float strain=(length-original)/original;
                    if((b.TensionOnly?strain:Math.Abs(strain))>=b.BreakStrain)return i;
                    if(!(b.TensionOnly&&length<=rest))
                    {
                        float excess=Math.Abs((length-rest)/original)-b.YieldStrain;
                        if(excess>0f&&b.PlasticRate>0f)return i;
                    }
                    if(d.CacheBend){d.BendLengths[i]=length;d.BendAxes[i]=new Vector3(x,y,w);}
                    if(b.TensionOnly&&length<=rest)continue;
                    Vector3 va=d.Velocities[b.A],vb=d.Velocities[b.B];
                    float speed=(vb.x-va.x)*x+(vb.y-va.y)*y+(vb.z-va.z)*w;
                    if(d.TrackEnergy)dampingLoss+=(double)b.Damping*speed*speed*d.Step;
                    float force=b.Stiffness*(length-rest)+b.Damping*speed;
                    float fx=x*force,fy=y*force,fz=w*force;
                    Vector3 fa=d.Forces[b.A];d.Forces[b.A]=new Vector3(fa.x+fx,fa.y+fy,fa.z+fz);
                    Vector3 fb=d.Forces[b.B];d.Forces[b.B]=new Vector3(fb.x-fx,fb.y-fy,fb.z-fz);
                }
            return d.Beams.Length;
        }
    }
}
