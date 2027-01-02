using System;
using UnityEngine;
using Turn=VectorLab.Research.TownPeople.Turn;
using Bone=VectorLab.Research.TownPeople.Bone;

namespace VectorLab.Research
{
    // Takes a body from one move into another that begins somewhere else: what lies between
    // the two is kept and let go of within a moment, so that nothing jumps and nothing lags.
    public sealed class PoseEase
    {
        private readonly Turn[] last=new Turn[TownPeople.Bones],off=new Turn[TownPeople.Bones];
        private Vector3 lastHip,offHip;
        private float clock=1,length=1;
        private bool ready,broken;
        public void Reset(){ready=broken=false;clock=length=1;}
        public void Break(float seconds){if(ready){broken=true;length=seconds;}}
        public void Apply(Turn[] local,ref Vector3 pelvis,float dt)
        {
            if(broken&&ready){for(int i=0;i<last.Length;i++)off[i]=last[i]*local[i].Back;offHip=lastHip-pelvis;clock=0;broken=false;}
            if(clock<length)
            {
                clock+=dt;float t=Math.Min(1,clock/length),k=1-t*t*t*(t*(t*6-15)+10);
                for(int i=0;i<last.Length;i++)local[i]=Turn.Blend(Turn.None,off[i],k)*local[i];pelvis+=offHip*k;
            }
            Array.Copy(local,last,last.Length);lastHip=pelvis;ready=true;
        }
    }

    // One of the people of the town seen from near by: feet that stay where they stand and
    // step round when the body turns, a body that leans into its way, a bearing of its own.
    public sealed class WalkerMotion
    {
        // For pictures.
        public static bool Frighten;
        private readonly TownPeople all;
        private readonly TownPeople.Person who;
        private readonly FootPose pose;
        private readonly FootStance stance;
        // How lame they are, 0 to 1, and on which leg.
        public double Limp;
        public int Lame=1;
        private double limps;
        private readonly PoseEase ease=new PoseEase();
        private readonly double stoop,chin,elbows,phase,breathRate,turnStiff,turnDamp;
        private TownPeople.Kind kind;
        private bool ready,wasDown;
        private double lastSpeed,lastHeading,lean,bank,fright,shown;
        public WalkerMotion(TownPeople all,TownPeople.Person who,int look)
        {
            this.all=all;this.who=who;pose=new FootPose(all,who);stance=new FootStance(pose);
            double Part(int salt){double v=Math.Sin(look*12.9898+salt*78.233)*43758.5453;return v-Math.Floor(v);}
            stoop=-1.5+5*Part(1)*Part(1);chin=-3+6*Part(2);elbows=-1+4*Part(3);phase=Part(4)*20;
            breathRate=.22+.10*Part(5);turnStiff=95+30*Part(6);turnDamp=2*Math.Sqrt(turnStiff);
        }
        public void Reset(){ready=false;ease.Reset();stance.Reset();lean=bank=fright=0;}
        // Moved by something else, a fall: what comes after begins from there.
        public void Follow(Turn[] turns,Vector3 pelvis,double heading){ease.Reset();ease.Apply(turns,ref pelvis,0);stance.Reset();Facing=lastHeading=heading;spin=lean=bank=fright=limps=lastSpeed=shown=0;ready=wasDown=true;}
        // Which way the body is seen to face: into a turn and out of it, a moment behind the way it goes.
        public double Facing { get; private set; }
        private double spin;
        // All lengths in the body's own measure. Gives back the height it stands at.
        public float Pose(double x,double z,double heading,double stride,double speed,double seconds,double lying,bool rising,TownPeople.Kind doing,double seat,double gaze,bool afraid,float dt,Func<double,double,double> ground,Turn[] turns,out Vector3 pelvis)
        {
            bool down=lying>0;if(ready&&(doing!=kind||down!=wasDown&&!down))ease.Break(doing==TownPeople.Kind.Umbrella||kind==TownPeople.Kind.Umbrella?.3f:.45f);kind=doing;wasDown=down;
            if(!ready||down){Facing=heading;spin=0;}
            else for(double left=Math.Min(.1,dt);left>1e-6;left-=.01)
            {
                double t=Math.Min(.01,left),off=Math.IEEERemainder(heading-Facing,2*Math.PI);spin+=(off*turnStiff-spin*turnDamp)*t;Facing=Math.IEEERemainder(Facing+spin*t,2*Math.PI);
            }
            heading=Facing;if(!ready){lastSpeed=shown=speed;lastHeading=heading;}
            // The step grows out of standing and dies away into it.
            shown+=Math.Max(-3.2*dt,Math.Min(3.6*dt,speed-shown));
            if(!down&&seat<=0&&shown>FootPose.RunFrom)pose.Pose(stride,shown,seconds,0,turns,out pelvis);else all.Pose(who,stride,down?speed:shown,seconds,lying,turns,out pelvis,doing,rising,seat);
            if(down)ease.Reset();else ease.Apply(turns,ref pelvis,dt);
            if(dt>1e-4f)
            {
                double push=(speed-lastSpeed)/dt,round=Math.IEEERemainder(heading-lastHeading,2*Math.PI)/dt;lastSpeed=speed;lastHeading=heading;
                lean+=(Math.Max(-5,Math.Min(6,push*2.2))-lean)*(1-Math.Exp(-6*dt));
                bank+=(Math.Max(-6,Math.Min(6,Math.Atan(speed*round/9.81)*50))-bank)*(1-Math.Exp(-6*dt));
                fright+=((afraid||Frighten?1:0)-fright)*(1-Math.Exp(-(afraid||Frighten?11:2.2)*dt));
            }
            ready=true;if(down){stance.Reset();limps=0;lean=bank=fright=0;return(float)ground(x,z);}
            double sit=Math.Max(0,seat),up=1-sit;
            FootPose.Carry(turns,(lean+stoop)*up,bank*up,0);
            double breath=Math.Sin((seconds+phase)*Math.PI*2*breathRate);
            void Add(Bone b,Turn t){turns[(int)b]=t*turns[(int)b];}
            Add(Bone.Spine2,Turn.About(0,-breath*.7));Add(Bone.LeftClavicle,Turn.About(2,-breath*.5));Add(Bone.RightClavicle,Turn.About(2,breath*.5));
            if(doing!=TownPeople.Kind.Text&&doing!=TownPeople.Kind.Phone)
            {
                Add(Bone.Head,Turn.About(0,chin));TownPeople.Glance(turns,gaze);
                if(doing!=TownPeople.Kind.Umbrella&&sit<=0){Add(Bone.LeftUpperArm,Turn.About(2,elbows));Add(Bone.RightUpperArm,Turn.About(2,-elbows));}
            }
            if(fright>.01&&sit<=0)Flinch(turns,(float)fright,doing==TownPeople.Kind.Umbrella);
            limps+=Math.Max(-.8*dt,Math.Min(.8*dt,Limp-limps));if(sit<=0)pose.Limp(turns,ref pelvis,stride,shown,limps,Lame,doing==TownPeople.Kind.Idle||doing==TownPeople.Kind.Waiting||doing==TownPeople.Kind.Look);
            // At a table the feet are where the chair has them.
            if(sit>0||doing==TownPeople.Kind.Sit||seat<0&&(doing==TownPeople.Kind.Talk||doing==TownPeople.Kind.Listen)){stance.Reset();ArmRoom.Of(who).Keep(turns,pelvis);return(float)ground(x,z);}
            stance.Stand(x,z,heading,speed,0,dt,ground,turns,ref pelvis);ArmRoom.Of(who).Keep(turns,pelvis);return stance.Body;
        }
        // Shoulders up, hands before the body.
        private static void Flinch(Turn[] local,float k,bool oneHand)
        {
            void Raise(Bone b,double degrees)
            {
                // About the axis across the whole person, whichever way the bone above points.
                var above=Turn.None;for(int i=TownPeople.Parent[(int)b];i>=0;i=TownPeople.Parent[i])above=local[i]*above;
                local[(int)b]=above.Back*Turn.About(0,-degrees)*above*local[(int)b];
            }
            local[(int)Bone.Spine]=Turn.About(0,-9*k)*local[(int)Bone.Spine];local[(int)Bone.Neck]=Turn.About(0,6*k)*local[(int)Bone.Neck];
            local[(int)Bone.LeftClavicle]=Turn.About(2,9*k)*local[(int)Bone.LeftClavicle];local[(int)Bone.RightClavicle]=Turn.About(2,-9*k)*local[(int)Bone.RightClavicle];
            Raise(Bone.LeftUpperArm,24*k);Raise(Bone.LeftForearm,88*k);if(!oneHand){Raise(Bone.RightUpperArm,33*k);Raise(Bone.RightForearm,76*k);}
        }
    }
}
