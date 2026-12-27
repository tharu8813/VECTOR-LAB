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
        private double lastX,lastZ;
        public float Body=>body;
        // A foot that stands stays where it is on the map until it is lifted.
        private struct Foot
        {
            public bool Held,Stepping,Led;
            // Where it is held; what is left of that after lifting; seconds since then.
            public double X,Z,Yaw,LeftX,LeftZ,LeftYaw;public float Since,Lift;
        }
        private Foot footL,footR;
        public const float Longest=.26f,Settle=.16f,StepTime=.34f;
        private static double Wrap(double a)=>Math.IEEERemainder(a,2*Math.PI);
        private static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
        // px, pz: where the move puts the ball of the foot; high: above its standing height.
        private static void Hold(ref Foot f,bool otherSteps,double px,double pz,double heading,float high,double speed,float dt,bool? stands=null)
        {
            f.Since+=dt;f.Lift=0;bool still=speed<.12&&!stands.HasValue;if(stands.HasValue)high=stands.Value?0:1;
            // A recorded turn keeps the standing foot where it points by itself.
            bool led=stands.HasValue;if(led&&!f.Led&&f.Held)f.LeftYaw=Wrap(f.Yaw-heading);f.Led=led;if(led&&f.Held){f.LeftYaw*=Math.Exp(-9*dt);f.Yaw=heading+f.LeftYaw;}
            if(f.Stepping)
            {
                // One small step to stand comfortably again.
                double k=Ease(f.Since/StepTime);f.Lift=(float)(.055*Math.Sin(Math.PI*Math.Min(1,f.Since/StepTime)));
                f.X=px+f.LeftX*(1-k);f.Z=pz+f.LeftZ*(1-k);f.Yaw=heading+f.LeftYaw*(1-k);
                if(f.Since>=StepTime){f.Stepping=false;f.Held=true;}
                else if(!still){f.LeftX*=1-k;f.LeftZ*=1-k;f.LeftYaw*=1-k;f.Stepping=f.Held=false;f.Since=0;}
                return;
            }
            if(f.Held)
            {
                double dx=f.X-px,dz=f.Z-pz,far=Math.Sqrt(dx*dx+dz*dz),turned=Wrap(f.Yaw-heading);
                if(still)
                {
                    if(!otherSteps&&(far>.07||Math.Abs(turned)>.42)){f.Stepping=true;f.Since=0;f.LeftX=dx;f.LeftZ=dz;f.LeftYaw=turned;}
                }
                else if(high>.045f||far>Longest||Math.Abs(turned)>1){f.Held=false;f.Since=0;f.LeftX=dx;f.LeftZ=dz;f.LeftYaw=turned;}
                if(f.Held)return;
            }
            double rest=1-Ease(f.Since/Settle);f.X=px+f.LeftX*rest;f.Z=pz+f.LeftZ*rest;f.Yaw=heading+f.LeftYaw*rest;
            if(!f.Stepping&&(still||high<.03f&&f.Since>.09f)){f.Held=true;f.LeftYaw*=rest;}
        }
        public FootStance(FootPose pose){this.pose=pose;}
        public void Reset(){ready=false;}
        // The floor itself went up or down under the figure, as in a lift: that is no kerb to be smoothed.
        public void Carry(float up){body+=up;left+=up;right+=up;}
        // In the air: the ground goes on below, but no foot stands on it.
        public void Fly(double x,double z,double heading,double speed,float dt,Func<double,double,double> ground)
        {
            float under=(float)ground(x,z);if(!ready||Math.Abs(under-body)>.6f){body=under;ready=true;}else body+=(under-body)*(1-(float)Math.Exp(-(8+3*speed)*dt));left=right=body;lastX=x;lastZ=z;footL=footR=new Foot{Since=9,Yaw=heading};
        }
        // Place and heading (radians) of the figure on the map; the ground as it is drawn.
        public void Stand(double x,double z,double heading,double speed,double lying,float dt,Func<double,double,double> ground,Turn[] local,ref Vector3 pelvis,bool? standsL=null,bool? standsR=null)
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
            bool fresh=!ready||Math.Abs(under-body)>.6f||(x-lastX)*(x-lastX)+(z-lastZ)*(z-lastZ)>1;lastX=x;lastZ=z;
            if(fresh){body=under;left=wantL;right=wantR;ready=true;}
            float k=1-(float)Math.Exp(-(8+3*speed)*dt),q=1-(float)Math.Exp(-(12+7*speed)*dt);body+=(under-body)*k;left+=(wantL-left)*q;right+=(wantR-right)*q;
            if(lying>=1)return;float up=(float)(1-lying);
            var tilt=edge?Turn.None:Turn.About(2,Math.Atan(side)*180/Math.PI)*Turn.About(0,-Math.Atan(slope)*180/Math.PI);
            Vector3 shiftL=default,shiftR=default;double yawL=0,yawR=0;
            double lx=x+l.x*fz+l.z*fx,lz=z-l.x*fx+l.z*fz,rx=x+r.x*fz+r.z*fx,rz=z-r.x*fx+r.z*fz;
            if(lying>0||fresh){footL=new Foot{Held=true,X=lx,Z=lz,Yaw=heading};footR=new Foot{Held=true,X=rx,Z=rz,Yaw=heading};}
            else
            {
                Hold(ref footL,footR.Stepping,lx,lz,heading,l.y-pose.Sole,speed,dt,standsL);Hold(ref footR,footL.Stepping,rx,rz,heading,r.y-pose.Sole,speed,dt,standsR);
                Vector3 In(in Foot f,double px,double pz,out double yaw){double dx=f.X-px,dz=f.Z-pz;yaw=Wrap(f.Yaw-heading)*180/Math.PI;return new Vector3((float)(dx*fz-dz*fx),f.Lift,(float)(dx*fx+dz*fz));}
                shiftL=In(footL,lx,lz,out yawL);shiftR=In(footR,rx,rz,out yawR);
            }
            pose.Plant(local,ref pelvis,Limit(left-body)*up,Limit(right-body)*up,Turn.Blend(Turn.None,tilt,up),shiftL,shiftR,yawL,yawR);
        }
        private static float Limit(float x)=>Math.Max(-.32f,Math.Min(.32f,x));
    }
}
