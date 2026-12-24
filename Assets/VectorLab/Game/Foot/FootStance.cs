using System;
using UnityEngine;
using Turn=VectorLab.Research.TownPeople.Turn;

namespace VectorLab.Research
{
    // Stands a posed figure on uneven ground, frame by frame: the height of the
    // body, and of each foot, follow the ground without jumping over a kerb.
    public sealed class FootStance
    {
        private readonly FootPose pose;
        private float body,left,right;
        private bool ready;
        public float Body=>body;
        public FootStance(FootPose pose){this.pose=pose;}
        public void Reset(){ready=false;}
        // Place and heading (radians) of the figure on the map; the ground as it is drawn.
        public void Stand(double x,double z,double heading,double speed,double lying,float dt,Func<double,double,double> ground,Turn[] local,ref Vector3 pelvis)
        {
            double fx=Math.Cos(heading),fz=Math.Sin(heading);
            float Ground(Vector3 p,double ahead)=>(float)ground(x+p.x*fz+(p.z+ahead)*fx,z-p.x*fx+(p.z+ahead)*fz);
            pose.Feet(local,pelvis,out var l,out var r);float under=(Ground(Vector3.zero,-.12)+Ground(Vector3.zero,.12))*.5f;
            // Tilt with the hill, but not with the edge of a kerb.
            double Rise(double dx,double dz)=>(ground(x+dx*.35,z+dz*.35)-ground(x-dx*.35,z-dz*.35))/.7;
            double Near(double dx,double dz)=>(ground(x+dx*.1,z+dz*.1)-ground(x-dx*.1,z-dz*.1))/.2;
            double slope=Rise(fx,fz),side=Rise(fz,-fx);bool edge=Math.Abs(slope-Near(fx,fz))>.12||Math.Abs(side-Near(fz,-fx))>.12;
            // The heels stand on the hill and the tilt brings the toes down to it; at an edge the whole sole must clear it.
            float wantL=edge?Math.Max(Ground(l,-.13),Ground(l,.05)):Ground(l,-.13),wantR=edge?Math.Max(Ground(r,-.13),Ground(r,.05)):Ground(r,-.13);
            if(!ready||Math.Abs(under-body)>.6f){body=under;left=wantL;right=wantR;ready=true;}
            float k=1-(float)Math.Exp(-(8+3*speed)*dt),q=1-(float)Math.Exp(-(12+7*speed)*dt);body+=(under-body)*k;left+=(wantL-left)*q;right+=(wantR-right)*q;
            if(lying>=1)return;float up=(float)(1-lying);
            var tilt=edge?Turn.None:Turn.About(2,Math.Atan(side)*180/Math.PI)*Turn.About(0,-Math.Atan(slope)*180/Math.PI);
            pose.Plant(local,ref pelvis,Limit(left-body)*up,Limit(right-body)*up,Turn.Blend(Turn.None,tilt,up));
        }
        private static float Limit(float x)=>Math.Max(-.32f,Math.Min(.32f,x));
    }
}
