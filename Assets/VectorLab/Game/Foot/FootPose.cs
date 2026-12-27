using System;
using UnityEngine;
using Turn=VectorLab.Research.TownPeople.Turn;
using Bone=VectorLab.Research.TownPeople.Bone;

namespace VectorLab.Research
{
    // How hard somebody breathes. The breath goes on from where it is when it gets faster or
    // slower: time multiplied by a rate that changes would run through many breaths at once.
    public sealed class Breath
    {
        // 0 at rest to 1 after a long run.
        public double Exertion { get; private set; }
        // Breaths drawn so far.
        public double Drawn { get; private set; }
        public void Step(double speed,double dt)
        {
            bool runs=speed>3.2;Exertion=Math.Max(0,Math.Min(1,Exertion+(runs?.45:-.18)*dt));Drawn+=(.28+Exertion*.38)*dt;
        }
    }

    // Adds two things to the recorded standing and walking of the town's people:
    // the recorded runs, for the player only, and feet that reach
    // the ground where it is higher or lower than under the body.
    public sealed class FootPose
    {
        // Metres of one cycle, two steps, at a speed in the runs, and how much more for each metre per second.
        public const double RunCycle=2.11,RunSpeed=2.88,Longer=.47,RunFrom=2.1,RunFull=3.2;
        private const int Parts=TownPeople.Bones;
        private readonly TownPeople all;
        public readonly TownPeople.Person Who;
        private readonly Turn[] one=new Turn[Parts],two=new Turn[Parts],world=new Turn[Parts];
        private readonly Vector3[] at=new Vector3[Parts];

        public static double Share(double speed){double t=Math.Max(0,Math.Min(1,(speed-RunFrom)/(RunFull-RunFrom)));return t*t*(3-2*t);}
        public static double Cycle(double speed)
        {double k=Share(speed),walk=TownPeople.Cycle(Math.Min(speed,2.2));return walk+(RunCycle+Longer*(speed-RunSpeed)-walk)*k;}

        // The least turn from one direction to another.
        public static Turn Between(Vector3 a,Vector3 b)
        {
            a=a.normalized;b=b.normalized;float w=1+Vector3.Dot(a,b);if(w<1e-5f)return Turn.About(0,180);
            var c=Vector3.Cross(a,b);float l=1/(float)Math.Sqrt(c.sqrMagnitude+w*w);return new Turn(c.x*l,c.y*l,c.z*l,w*l);
        }
        public FootPose(TownPeople all,TownPeople.Person who){this.all=all;Who=who;}
        private static void Unroll(Turn[] local,Turn[] into)
        {for(int i=0;i<Parts;i++)into[i]=i==0?local[0]:into[TownPeople.Parent[i]]*local[i];}
        private static void Roll(Turn[] from,Turn[] into,int first=0)
        {for(int i=0;i<Parts;i++)into[first+i]=i==0?from[0]:from[TownPeople.Parent[i]].Back*from[i];}

        // Like TownPeople.Pose, for every speed up to the run.
        public void Pose(double stride,double speed,double seconds,double lying,Turn[] local,out Vector3 pelvis,bool rising=false,TownPeople.Kind standing=TownPeople.Kind.Idle)
        {
            all.Pose(Who,stride,speed,seconds,lying,local,out pelvis,standing,rising);double k=Share(speed)*Math.Max(0,1-lying*5);if(k<=0)return;
            // Between an easy run and a sprint both are mixed; all of them start with the left foot in front.
            TownPeople.Move run=all.Of(Who,TownPeople.Kind.Run),fast=all.Of(Who,TownPeople.Kind.RunFast);float quick=(float)Math.Max(0,Math.Min(1,(speed-run.Speed)/(fast.Speed-run.Speed))),share=(float)k;
            Take(run,stride,one,out var low);Take(fast,stride,two,out var high);for(int i=0;i<Parts;i++)world[i]=Turn.Blend(one[i],two[i],quick);
            for(int i=0;i<Parts;i++)one[i]=world[i]*Who.Rest[i].Back;Roll(one,two);for(int i=0;i<Parts;i++)local[i]=Turn.Blend(local[i],two[i],share);
            var hip=low+(high-low)*quick;float size=Who.Joints[0].y;pelvis+=(new Vector3(Who.Joints[0].x+hip.x*size,size*(1+hip.y),Who.Joints[0].z+hip.z*size)-pelvis)*share;
        }
        private static void Take(TownPeople.Move m,double at,Turn[] into,out Vector3 hip)
        {
            at=(at-Math.Floor(at))*m.Frames;int a=(int)at%m.Frames,b=(a+1)%m.Frames;float t=(float)(at-Math.Floor(at));
            for(int i=0;i<Parts;i++)into[i]=Turn.Blend(m.Turns[a*Parts+i],m.Turns[b*Parts+i],t);hip=m.Hips[a]+(m.Hips[b]-m.Hips[a])*t;
        }
        // Leans the upper body, degrees forwards and to the left, and turns the eyes by degrees to the left.
        public static void Carry(Turn[] local,double forward,double left,double gaze)
        {
            void Add(Bone b,double f,double l,double g){int i=(int)b;local[i]=Turn.About(1,-g)*Turn.About(2,l)*Turn.About(0,f)*local[i];}
            Add(Bone.Pelvis,forward*.25,left*.4,0);Add(Bone.Spine,forward*.35,left*.3,gaze*.08);Add(Bone.Spine2,forward*.4,left*.2,gaze*.17);
            // The head stays level.
            Add(Bone.Neck,-forward*.4,-left*.35,gaze*.3);Add(Bone.Head,-forward*.4,-left*.35,gaze*.45);
        }
        // Whoever bends down that far with Carry leans in over the feet, which stay flat where they were.
        public void Bow(Turn[] local,ref Vector3 pelvis,double forward)
        {
            double tilt=forward*.25;float leg=Who.Joints[(int)Bone.Pelvis].y-Who.Joints[(int)Bone.LeftFoot].y,a=(float)(tilt*Math.PI/180);pelvis+=new Vector3(0,-leg*(1-(float)Math.Cos(a)),leg*(float)Math.Sin(a));
            foreach(var b in new[]{Bone.LeftFoot,Bone.RightFoot})local[(int)b]=Turn.About(0,-tilt)*local[(int)b];
        }
        // Bends the knees by that much; the feet stay where they are.
        public void Sink(Turn[] local,ref Vector3 pelvis,float down)
        {
            if(down<=.001f)return;Unroll(local,world);Reach(pelvis);Vector3 al=at[(int)Bone.LeftFoot],ar=at[(int)Bone.RightFoot];pelvis.y-=down;pelvis.z-=down*.35f;Reach(pelvis);
            Leg(Bone.LeftThigh,al,0,Turn.None,Turn.None);Leg(Bone.RightThigh,ar,0,Turn.None,Turn.None);Roll(world,local);
        }
        // Off the ground by that much: the knees come up, the toes hang and the arms go out a little; less of it out of a run, whose stride stays.
        public static void Air(Turn[] local,double lift,double speed)
        {
            double k=Math.Max(0,Math.Min(1,(lift-.03)/.30));k=k*k*(3-2*k)*(1-.55*Math.Max(0,Math.Min(1,(speed-1.5)/2.5)));if(k<=0)return;
            void Add(Bone b,double back,double side){int i=(int)b;local[i]=Turn.About(2,side*k)*Turn.About(0,back*k)*local[i];}
            Add(Bone.LeftThigh,-34,0);Add(Bone.RightThigh,-20,0);Add(Bone.LeftThigh+1,56,0);Add(Bone.RightThigh+1,46,0);Add(Bone.LeftFoot,16,0);Add(Bone.RightFoot,20,0);
            Add(Bone.LeftUpperArm,-14,-24);Add(Bone.RightUpperArm,-14,24);Add(Bone.LeftForearm,-26,0);Add(Bone.RightForearm,-26,0);Add(Bone.Spine,5,0);
        }
        // Spares a hurt leg, the right one for 1 and the left for -1: the body dips and leans over it while it carries, and on
        // both feet the weight stays on the other. The feet stay where they are. Who is badly hurt holds the thigh with a free hand.
        public void Limp(Turn[] local,ref Vector3 pelvis,double stride,double speed,double much,int side,bool freeHand)
        {
            if(much<=.01)return;float gait=(float)Math.Min(1,speed/.5),on=(float)Math.Max(0,Wounds.Sway(stride,side))*gait,k=(float)much;
            Unroll(local,world);Reach(pelvis);Vector3 al=at[(int)Bone.LeftFoot],ar=at[(int)Bone.RightFoot];
            pelvis+=new Vector3(side*(.022f*on-.018f*(1-gait))*k,-(.05f*on+.014f)*k,0);Reach(pelvis);Leg(Bone.LeftThigh,al,0,Turn.None,Turn.None);Leg(Bone.RightThigh,ar,0,Turn.None,Turn.None);Roll(world,local);
            double left=-side*(9*on-3*(1-gait))*k,ahead=8*k;void Add(Bone b,double f,double l){int i=(int)b;local[i]=Turn.About(2,l)*Turn.About(0,f)*local[i];}
            Add(Bone.Spine,ahead*.5,left*.55);Add(Bone.Spine2,ahead*.5,left*.45);Add(Bone.Neck,-ahead*.25,-left*.4);Add(Bone.Head,-ahead*.25,-left*.4);
            float holds=freeHand?Math.Max(0,Math.Min(1,(k-.5f)/.22f)):0;if(holds<=0)return;
            Unroll(local,world);Reach(pelvis);int thigh=(int)(side>0?Bone.RightThigh:Bone.LeftThigh);Hand(local,pelvis,at[thigh]+(at[thigh+1]-at[thigh])*.42f+new Vector3(side*.07f,.03f,.10f),holds,side<0);
        }
        // Subtle life while standing or walking: breathing chest/shoulders, gentle idle weight shift,
        // and natural head/neck gaze following the player's camera direction.
        public static void BreatheAndLook(Turn[] local,ref Vector3 pelvis,double seconds,double speed,Breath breath,double lookYawDeg,double lookPitchDeg)
        {
            double idle=Math.Max(0,1-speed/.35);
            double breathAmp=.75+breath.Exertion*1.35;
            double b=Math.Sin(breath.Drawn*Math.PI*2);
            local[(int)Bone.Spine]=Turn.About(0,-b*breathAmp*.45)*local[(int)Bone.Spine];
            local[(int)Bone.Spine2]=Turn.About(0,-b*breathAmp*.75)*local[(int)Bone.Spine2];
            local[(int)Bone.LeftClavicle]=Turn.About(2,-b*breathAmp*.55)*local[(int)Bone.LeftClavicle];
            local[(int)Bone.RightClavicle]=Turn.About(2,b*breathAmp*.55)*local[(int)Bone.RightClavicle];
            if(idle>0)
            {
                double sway=Math.Sin(seconds*.17*Math.PI*2)*idle;
                pelvis.x+=(float)(sway*.009);
                local[(int)Bone.Pelvis]=Turn.About(2,sway*.85)*local[(int)Bone.Pelvis];
                local[(int)Bone.Spine]=Turn.About(2,-sway*.55)*local[(int)Bone.Spine];
            }
            double yaw=Math.Max(-42,Math.Min(42,lookYawDeg));
            double pitch=Math.Max(-16,Math.Min(16,lookPitchDeg));
            if(Math.Abs(yaw)>.2||Math.Abs(pitch)>.2)
            {
                local[(int)Bone.Spine2]=Turn.About(1,yaw*.15)*Turn.About(0,pitch*.12)*local[(int)Bone.Spine2];
                local[(int)Bone.Neck]=Turn.About(1,yaw*.35)*Turn.About(0,pitch*.33)*local[(int)Bone.Neck];
                local[(int)Bone.Head]=Turn.About(1,yaw*.50)*Turn.About(0,pitch*.55)*local[(int)Bone.Head];
            }
        }
        // The right hand, or the left one, to a place in the frame of the figure, as far as the arm reaches; share blends from the arm as it hangs.
        public void Hand(Turn[] local,Vector3 pelvis,Vector3 target,float share,bool leftHand=false)
        {
            if(share<=0)return;Unroll(local,world);Reach(pelvis);
            int clav=(int)(leftHand?Bone.LeftClavicle:Bone.RightClavicle),a=clav+1,b=a+1,c=a+2,side=leftHand?-1:1;
            Vector3 dest=at[c]+(target-at[c])*share;
            // Subtle anatomical clavicle follow-through before solving the 2-bone arm IK.
            Vector3 toTarget=(dest-at[a]).normalized;
            float lift=Mathf.Clamp(toTarget.y,-.4f,.85f)*14f*share;
            float reachFwd=Mathf.Clamp(toTarget.z,-.3f,.9f)*10f*share;
            local[clav]=Turn.About(1,-reachFwd*side)*Turn.About(2,lift*side)*local[clav];
            Unroll(local,world);Reach(pelvis);
            target=at[c]+(target-at[c])*share;
            Vector3 root=at[a],way=target-root;float l1=(at[b]-root).magnitude,l2=(at[c]-at[b]).magnitude,far=way.magnitude;if(far<1e-4f)return;way=way/far;float r=Math.Max(Math.Abs(l1-l2)+.05f,Math.Min((l1+l2)*.99f,far));
            var old=(at[c]-root).normalized;var elbow=(at[b]-root)-old*Vector3.Dot(at[b]-root,old);var pole=elbow.normalized*(1-share)+(Vector3.down+new Vector3(.55f*side,0,-.35f))*share;pole=(pole-way*Vector3.Dot(pole,way)).normalized;
            float along=(l1*l1+r*r-l2*l2)/(2*r),aside=(float)Math.Sqrt(Math.Max(0,l1*l1-along*along));var bent=way*along+pole*aside;
            var one=Between(at[b]-root,bent);var two=Between(at[c]-at[b],way*r-bent);world[a]=one*world[a];world[b]=two*world[b];world[c]=two*world[c];Roll(world,local);
            ArmRoom.Of(Who).Keep(local,pelvis,leftHand,!leftHand);
        }
        // The right hand round a bar: its middle, the way it runs from the little finger to the thumb, and where the fingers point before they close.
        // Gives back how far the hand stays away from it, m.
        public float Grip(Turn[] local,Vector3 pelvis,Vector3 bar,Vector3 way,Vector3 along,GripHand hand,float radius,float share)
        {
            if(share<=0)return 0;var turn=NozzleHold.To(hand.Across,hand.Along,way,along);var wrist=bar-turn*(hand.Along*hand.BarAlong+hand.Palm*(GripHand.BarOut+radius-GripHand.BarRadius));
            Hand(local,pelvis,wrist,share);Unroll(local,world);Reach(pelvis);int c=(int)Bone.RightHand;var fore=world[c-1];local[c]=fore.Back*Turn.Blend(world[c],turn,share);return(at[c]-wrist).magnitude;
        }
        // A palm flat on something: its place there and the way it pushes, the fingers up.
        public void Press(Turn[] local,Vector3 pelvis,Vector3 palm,Vector3 into,GripHand hand,float share,bool left)
        {
            if(share<=0)return;into=into.normalized;var up=(Vector3.up-into*into.y+into*.12f).normalized;into=(into-up*Vector3.Dot(into,up)).normalized;
            float side=Vector3.Dot(Vector3.Cross(hand.Across,hand.Along),hand.Palm)<0?-1:1;var turn=NozzleHold.To(hand.Across,hand.Along,Vector3.Cross(up,into)*side,up);
            Set(local,pelvis,palm-turn*(hand.Along*.075f+hand.Palm*.020f),turn,share,left);
        }
        // The wrist to a place, and the hand turned that way.
        public void Set(Turn[] local,Vector3 pelvis,Vector3 wrist,Turn turn,float share,bool left)
        {if(share<=0)return;Hand(local,pelvis,wrist,share,left);Unroll(local,world);Reach(pelvis);int c=(int)(left?Bone.LeftHand:Bone.RightHand);local[c]=world[c-1].Back*Turn.Blend(world[c],turn,share);}
        // Both ankles to places in the frame of the figure, each foot tipped by degrees with the toes down.
        public void Legs(Turn[] local,Vector3 pelvis,Vector3 left,Vector3 right,double tipL,double tipR)
        {
            Unroll(local,world);Reach(pelvis);Leg(Bone.LeftThigh,left,0,Turn.None,Turn.None);Leg(Bone.RightThigh,right,0,Turn.None,Turn.None);
            world[(int)Bone.LeftFoot]=world[(int)Bone.LeftToe]=Turn.About(0,tipL);world[(int)Bone.RightFoot]=world[(int)Bone.RightToe]=Turn.About(0,tipR);Roll(world,local);
        }
        // Height of the balls of the feet when standing.
        public float Sole=>Who.Joints[(int)Bone.LeftToe].y;
        public Vector3 Joint(Turn[] local,Vector3 pelvis,Bone b){Unroll(local,world);Reach(pelvis);return at[(int)b];}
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
