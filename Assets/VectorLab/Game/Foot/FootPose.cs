using System;
using UnityEngine;
using Turn=VectorLab.Research.TownPeople.Turn;
using Bone=VectorLab.Research.TownPeople.Bone;

namespace VectorLab.Research
{
    // Adds two things to the recorded standing and walking of the town's people:
    // a run, worked out from how the legs of a runner move, and feet that reach
    // the ground where it is higher or lower than under the body.
    public sealed class FootPose
    {
        public const int Frames=64;
        // One cycle is two steps. The foot is on the ground for this part of it.
        public const double RunCycle=2.72,Stance=.31,RunFrom=1.75,RunFull=3;
        private const int Parts=TownPeople.Bones;
        private readonly TownPeople all;
        public readonly TownPeople.Person Who;
        private readonly Turn[] run=new Turn[Frames*Parts],world=new Turn[Parts];
        private readonly Vector3[] hips=new Vector3[Frames],at=new Vector3[Parts];

        public static double Share(double speed){double t=Math.Max(0,Math.Min(1,(speed-RunFrom)/(RunFull-RunFrom)));return t*t*(3-2*t);}
        public static double Cycle(double speed)
        {double k=Share(speed),walk=TownPeople.Cycle(Math.Min(speed,2.2));return walk+(RunCycle*(.4+.6*speed/FootPlayer.Run)-walk)*k;}

        // The least turn from one direction to another.
        public static Turn Between(Vector3 a,Vector3 b)
        {
            a=a.normalized;b=b.normalized;float w=1+Vector3.Dot(a,b);if(w<1e-5f)return Turn.About(0,180);
            var c=Vector3.Cross(a,b);float l=1/(float)Math.Sqrt(c.sqrMagnitude+w*w);return new Turn(c.x*l,c.y*l,c.z*l,w*l);
        }
        private static double Sin(double d)=>Math.Sin(d*Math.PI/180);
        private static double Cos(double d)=>Math.Cos(d*Math.PI/180);
        // Smooth line through points that are not evenly spaced.
        private static double Line(double[] x,double[] y,double t)
        {
            int i=1;while(i<x.Length-3&&t>x[i+1])i++;
            double h=x[i+1]-x[i],k=(t-x[i])/h,a=(y[i+1]-y[i-1])/(x[i+1]-x[i-1])*h,b=(y[i+2]-y[i])/(x[i+2]-x[i])*h,k2=k*k,k3=k2*k;
            return (2*k3-3*k2+1)*y[i]+(k3-2*k2+k)*a+(3*k2-2*k3)*y[i+1]+(k3-k2)*b;
        }
        public FootPose(TownPeople all,TownPeople.Person who){this.all=all;Who=who;BuildRun();}

        private void BuildRun()
        {
            var joints=Who.Joints;Vector3 J(Bone b)=>joints[(int)b];
            double thigh=(J(Bone.LeftCalf)-J(Bone.LeftThigh)).magnitude,shank=(J(Bone.LeftFoot)-J(Bone.LeftCalf)).magnitude,leg=thigh+shank,size=leg/.795;
            var sole=J(Bone.LeftToe)-J(Bone.LeftFoot);double stand=J(Bone.Pelvis).y,floor=J(Bone.LeftToe).y;
            // Angles of the left leg in degrees: thigh forward, knee bent, heel up.
            var hip=new double[Frames];var knee=new double[Frames];var foot=new double[Frames];var toes=new double[Frames];
            double High(double u)=>stand-.052*size+.024*size*Math.Cos(4*Math.PI*(u-.405));
            double[] heelAt={-.1,0,.05,.16,.24,Stance,.40,.5},heel={-20,-5,0,2,24,56,88,100};
            void Ground(double u,out double t,out double k,out double f)
            {
                // The toes stay where they came down while the body moves on.
                f=Line(heelAt,heel,u);double z=.425*size-RunCycle*size*u,y=floor+Math.Max(0,-f)*.0035;
                double az=z-(sole.y*Sin(f)+sole.z*Cos(f)),ay=y-(sole.y*Cos(f)-sole.z*Sin(f)),down=High(u)-ay;
                double r=Math.Min(leg*.999,Math.Sqrt(az*az+down*down)),bend=Math.Acos(Math.Max(-1,Math.Min(1,(thigh*thigh+shank*shank-r*r)/(2*thigh*shank))));
                k=180-bend*180/Math.PI;t=(Math.Atan2(az,down)+Math.Acos(Math.Max(-1,Math.Min(1,(thigh*thigh+r*r-shank*shank)/(2*thigh*r)))))*180/Math.PI;
            }
            // Through the air: the heel comes up behind, the knee swings forward, the shin reaches out.
            double[] when={Stance-.05,Stance,.40,.50,.62,.74,.86,.95,1,1.05},ta={0,0,-22,-4,21,40,43,34,0,0},ka={0,0,40,80,101,86,50,22,0,0},fa={0,0,78,92,84,46,6,-8,0,0};
            foreach(int i in new[]{0,1,8,9})Ground(when[i]>=1?when[i]-1:when[i],out ta[i],out ka[i],out fa[i]);
            for(int i=0;i<Frames;i++)
            {
                double u=i/(double)Frames;
                if(u<=Stance)Ground(u,out hip[i],out knee[i],out foot[i]);else{hip[i]=Line(when,ta,u);knee[i]=Line(when,ka,u);foot[i]=Line(when,fa,u);}
                toes[i]=u<=Stance?Math.Min(foot[i],0):foot[i]*Math.Min(1,(u-Stance)/.12)*.9;
            }
            // How the arms hang and the shoulders sit comes from the recording.
            var local=new Turn[Parts];var idle=new Turn[Parts];all.Pose(Who,0,0,0,0,local,out _);Unroll(local,idle);
            for(int i=0;i<Frames;i++)
            {
                double u=i/(double)Frames,swing=Math.Cos(2*Math.PI*(u-.93));
                void Put(Bone b,Turn t)=>world[(int)b]=t;
                Put(Bone.Pelvis,Turn.About(1,7*swing)*Turn.About(2,2.5*Math.Sin(2*Math.PI*(u-.02)))*Turn.About(0,5));
                Put(Bone.Spine,Turn.About(1,3*swing)*Turn.About(0,8));Put(Bone.Spine1,Turn.About(1,-3*swing)*Turn.About(0,9.5));
                double shoulders=-9*swing;Put(Bone.Spine2,Turn.About(1,shoulders)*Turn.About(0,10));Put(Bone.Neck,Turn.About(1,-3*swing)*Turn.About(0,8));Put(Bone.Head,Turn.About(0,3));
                foreach(int s in new[]{-1,1})
                {
                    Bone clavicle=s<0?Bone.LeftClavicle:Bone.RightClavicle,upper=clavicle+1,fore=clavicle+2,hand=clavicle+3;
                    Put(clavicle,world[(int)Bone.Spine2]*(idle[(int)Bone.Spine2].Back*idle[(int)clavicle]));
                    // Each arm goes with the leg of the other side, the elbow stays bent.
                    double back=swing*-s,reach=-13-31*back,bent=92-13*back;
                    var around=Turn.About(1,shoulders);var hang=idle[(int)upper]*(J(fore)-J(upper));var low=idle[(int)fore]*(J(hand)-J(fore));
                    var to=around*(Turn.About(2,s*11)*(Turn.About(0,-reach)*Vector3.down));var r=Between(hang,to);Put(upper,r*idle[(int)upper]);
                    var on=around*(Turn.About(1,-s*17)*(Turn.About(2,s*4)*(Turn.About(0,-(reach+bent))*Vector3.down)));var q=Between(r*low,on)*r;Put(fore,q*idle[(int)fore]);Put(hand,q*idle[(int)hand]);
                    int f=(i+(s<0?0:Frames/2))%Frames;Bone t=s<0?Bone.LeftThigh:Bone.RightThigh;var inward=Turn.About(2,-s*2.6);
                    void Leg(Bone b,Bone next,double tilt){var now=idle[(int)b]*(J(next)-J(b));Put(b,Between(now,inward*(Turn.About(0,tilt)*Vector3.down))*idle[(int)b]);}
                    Leg(t,t+1,-hip[f]);Leg(t+1,t+2,knee[f]-hip[f]);
                    // The feet point nearly straight ahead.
                    Turn Level(Bone b){var ahead=idle[(int)b]*(J(t+3)-J(t+2));ahead.y=0;return Turn.About(1,s*6)*Between(ahead,Vector3.forward)*idle[(int)b];}
                    var flat=Level(t+2);var hold=flat*(J(t+3)-J(t+2));var rest=new Vector3(hold.x,sole.y,(float)Math.Sqrt(Math.Max(1e-4,hold.sqrMagnitude-hold.x*hold.x-sole.y*sole.y)));flat=Between(hold,rest)*flat;
                    Put(t+2,Turn.About(0,foot[f])*flat);Put(t+3,Turn.About(0,toes[f])*flat);
                }
                Roll(world,run,i*Parts);
                hips[i]=new Vector3((float)(.012*size*Math.Sin(2*Math.PI*(u+.10))),(float)High(u),0);
            }
        }
        private static void Unroll(Turn[] local,Turn[] into)
        {for(int i=0;i<Parts;i++)into[i]=i==0?local[0]:into[TownPeople.Parent[i]]*local[i];}
        private static void Roll(Turn[] from,Turn[] into,int first=0)
        {for(int i=0;i<Parts;i++)into[first+i]=i==0?from[0]:from[TownPeople.Parent[i]].Back*from[i];}

        // Like TownPeople.Pose, for every speed up to the run.
        public void Pose(double stride,double speed,double seconds,double lying,Turn[] local,out Vector3 pelvis)
        {
            all.Pose(Who,stride,speed,seconds,lying,local,out pelvis);double k=Share(speed)*(1-lying);if(k<=0)return;
            double f=(stride-Math.Floor(stride))*Frames;int a=(int)f%Frames,b=(a+1)%Frames;float t=(float)(f-Math.Floor(f)),share=(float)k;
            for(int i=0;i<Parts;i++)local[i]=Turn.Blend(local[i],Turn.Blend(run[a*Parts+i],run[b*Parts+i],t),share);
            pelvis+=(hips[a]+(hips[b]-hips[a])*t-pelvis)*share;
        }
        // Leans the upper body, degrees forwards and to the left, and turns the eyes by degrees to the left.
        public static void Carry(Turn[] local,double forward,double left,double gaze)
        {
            void Add(Bone b,double f,double l,double g){int i=(int)b;local[i]=Turn.About(1,-g)*Turn.About(2,l)*Turn.About(0,f)*local[i];}
            Add(Bone.Pelvis,forward*.25,left*.4,0);Add(Bone.Spine,forward*.35,left*.3,gaze*.08);Add(Bone.Spine2,forward*.4,left*.2,gaze*.17);
            // The head stays level.
            Add(Bone.Neck,-forward*.4,-left*.35,gaze*.3);Add(Bone.Head,-forward*.4,-left*.35,gaze*.45);
        }
        // The right hand to a place in the frame of the figure, as far as the arm reaches; share blends from the arm as it hangs.
        public void Hand(Turn[] local,Vector3 pelvis,Vector3 target,float share)
        {
            if(share<=0)return;Unroll(local,world);Reach(pelvis);const int a=(int)Bone.RightUpperArm,b=a+1,c=a+2;target=at[c]+(target-at[c])*share;
            Vector3 root=at[a],way=target-root;float l1=(at[b]-root).magnitude,l2=(at[c]-at[b]).magnitude,far=way.magnitude;if(far<1e-4f)return;way=way/far;float r=Math.Max(Math.Abs(l1-l2)+.05f,Math.Min((l1+l2)*.99f,far));
            var old=(at[c]-root).normalized;var elbow=(at[b]-root)-old*Vector3.Dot(at[b]-root,old);var pole=elbow.normalized*(1-share)+(Vector3.down+new Vector3(.55f,0,-.35f))*share;pole=(pole-way*Vector3.Dot(pole,way)).normalized;
            float along=(l1*l1+r*r-l2*l2)/(2*r),aside=(float)Math.Sqrt(Math.Max(0,l1*l1-along*along));var bent=way*along+pole*aside;
            var one=Between(at[b]-root,bent);var two=Between(at[c]-at[b],way*r-bent);world[a]=one*world[a];world[b]=two*world[b];world[c]=two*world[c];Roll(world,local);
        }
        // Height of the balls of the feet when standing.
        public float Sole=>Who.Joints[(int)Bone.LeftToe].y;
        // Where the balls of the feet are, to ask for the ground below them.
        public void Feet(Turn[] local,Vector3 pelvis,out Vector3 left,out Vector3 right)
        {Unroll(local,world);Reach(pelvis);left=at[(int)Bone.LeftToe];right=at[(int)Bone.RightToe];}
        private void Reach(Vector3 pelvis)
        {for(int i=0;i<Parts;i++)at[i]=i==0?pelvis:at[TownPeople.Parent[i]]+world[TownPeople.Parent[i]]*(Who.Joints[i]-Who.Joints[TownPeople.Parent[i]]);}
        // Lifts or lowers the feet by that much against the flat ground the moves were made for,
        // and tilts them with it. The body sinks as far as the lower standing foot needs.
        public void Plant(Turn[] local,ref Vector3 pelvis,float left,float right,Turn tilt,Vector3 shiftL=default,Vector3 shiftR=default,double yawL=0,double yawR=0)
        {
            Unroll(local,world);Reach(pelvis);
            float Weight(Bone toe)=>Math.Max(0,1-Math.Max(0,at[(int)toe].y-.02f)/.10f);
            float wl=Weight(Bone.LeftToe),wr=Weight(Bone.RightToe),sink=Math.Min(0,Math.Min(left*wl,right*wr));
            Vector3 al=at[(int)Bone.LeftFoot],ar=at[(int)Bone.RightFoot];
            // The ball of the foot is what stays; the heel turns about it.
            Turn tl=Turn.About(1,-yawL),tr=Turn.About(1,-yawR);Vector3 bl=at[(int)Bone.LeftToe],br=at[(int)Bone.RightToe];
            al=bl+shiftL+tl*(al-bl)+Vector3.up*left;ar=br+shiftR+tr*(ar-br)+Vector3.up*right;
            pelvis.y+=sink;Reach(pelvis);float drop=Math.Max(Short(Bone.LeftThigh,al)*wl,Short(Bone.RightThigh,ar)*wr);
            if(drop>0){pelvis.y-=Math.Min(.09f,drop);Reach(pelvis);}
            Leg(Bone.LeftThigh,al,wl,tilt,tl);Leg(Bone.RightThigh,ar,wr,tilt,tr);
            Roll(world,local);
        }
        // How much too high the hip is for the leg to reach.
        private float Short(Bone thigh,Vector3 ankle)
        {
            int a=(int)thigh;float l=((at[a+1]-at[a]).magnitude+(at[a+2]-at[a+1]).magnitude)*.998f;var d=at[a]-ankle;float flat=d.x*d.x+d.z*d.z;
            return Math.Max(0,d.y-(float)Math.Sqrt(Math.Max(.01f,l*l-flat)));
        }
        private void Leg(Bone thigh,Vector3 ankle,float weight,Turn tilt,Turn twist)
        {
            int a=(int)thigh,b=a+1,c=a+2;Vector3 hip=at[a],knee=at[b],was=at[c];float l1=(knee-hip).magnitude,l2=(was-knee).magnitude;
            var way=ankle-hip;float far=way.magnitude;if(far<1e-4f)return;float r=Math.Max(Math.Abs(l1-l2)+.02f,Math.Min((l1+l2)*.9995f,far));way=way/far;
            // The knee keeps pointing where it did.
            var old=(was-hip).normalized;var pole=(knee-hip)-old*Vector3.Dot(knee-hip,old);if(pole.sqrMagnitude<1e-5f)pole=world[a]*Vector3.forward;
            pole=pole-way*Vector3.Dot(pole,way);pole=pole.normalized;
            float along=(l1*l1+r*r-l2*l2)/(2*r),aside=(float)Math.Sqrt(Math.Max(0,l1*l1-along*along));var bent=way*along+pole*aside;
            world[a]=Between(knee-hip,bent)*world[a];world[b]=Between(was-knee,way*r-bent)*world[b];
            var lean=Turn.Blend(Turn.None,tilt,weight);lean=lean*twist;world[c]=lean*world[c];world[c+1]=lean*world[c+1];
        }
    }
}
