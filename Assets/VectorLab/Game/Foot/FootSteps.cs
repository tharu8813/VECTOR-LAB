using System;
using UnityEngine;
using Turn=VectorLab.Research.TownPeople.Turn;
using Bone=VectorLab.Research.TownPeople.Bone;
using Once=VectorLab.Research.TownPeople.Once;

namespace VectorLab.Research
{
    // The recorded first and last steps and turns on the spot of the player. While one of
    // them plays the body goes exactly as fast as it did in the recording, so that the
    // standing foot has no reason to slide. Between them the walk and the run go round.
    public sealed class FootSteps
    {
        private const int Parts=TownPeople.Bones;
        private const double Dt=FootPlayer.Dt;
        // Turns wider than this on the spot come before the first step, radians.
        public const double Wide=.87;
        private sealed class Known
        {
            public TownPeople.Passage Move;
            // Which foot stands, and where both are against the body.
            public bool[] Left,Right;
            public Vector3[] ToeL,ToeR;
        }
        private struct Play
        {
            public Known Of;public Once Kind;public bool Mirror,Leaving;public double At,AtBefore,Weight,WeightBefore,Rate;
            public bool On=>Of!=null&&!Leaving;
        }
        private readonly Known[] known=new Known[TownPeople.Onces];
        private readonly TownPeople.Person who;
        private readonly float size;
        private readonly FootPose walk;
        private readonly Turn[] body=new Turn[Parts],side=new Turn[Parts];
        private Play now,last;
        private double goal;
        // Counts the feet that came down in these moves.
        public int Treads { get; private set; }
        public bool Busy=>now.On;
        public Once Playing=>now.Kind;
        public FootSteps(TownPeople all,TownPeople.Person who)
        {
            this.who=who;size=who.Joints[0].y;walk=new FootPose(all,who);
            for(int k=0;k<known.Length;k++)
            {
                var m=all.Of(who,(Once)k);var n=known[k]=new Known{Move=m,ToeL=new Vector3[m.Frames],ToeR=new Vector3[m.Frames],Left=new bool[m.Frames],Right=new bool[m.Frames]};
                var l=new Vector3[m.Frames];var r=new Vector3[m.Frames];
                for(int f=0;f<m.Frames;f++)
                {
                    l[f]=Toe(m,f,Bone.LeftToe);r[f]=Toe(m,f,Bone.RightToe);var ahead=new Vector3(0,0,m.Along[f]*size);n.ToeL[f]=l[f]-ahead;n.ToeR[f]=r[f]-ahead;
                }
                for(int f=0;f<m.Frames;f++)
                {
                    int a=Math.Max(0,f-1),b=Math.Min(m.Frames-1,f+1);bool Stands(Vector3[] v){var d=v[b]-v[a];d.y=0;return d.magnitude*30/(b-a)<.22f&&v[f].y<.06f;}
                    n.Left[f]=Stands(l);n.Right[f]=Stands(r);
                }
            }
        }
        // The ball of a foot where the recording had it on the ground.
        private Vector3 Toe(TownPeople.Passage m,int f,Bone toe)
        {
            Turn World(int b)=>m.Turns[f*Parts+b]*who.Rest[b].Back;var at=new Vector3(m.Hips[f].x*size,size*(1+m.Hips[f].y),m.Hips[f].z*size);
            for(int b=(int)toe-3;b<=(int)toe;b++){int up=TownPeople.Parent[b];at+=World(up)*(who.Joints[b]-who.Joints[up]);}
            at=Turn.About(1,-m.Left[f])*at;at.z+=m.Along[f]*size;return at;
        }
        private static float Value(float[] of,double at){double f=Math.Max(0,Math.Min(of.Length-1,at*30));int a=Math.Min(of.Length-2,(int)f);return of[a]+(of[a+1]-of[a])*(float)(f-a);}
        private static int Frame(in Play p)=>Math.Max(0,Math.Min(p.Of.Move.Frames-1,(int)Math.Round(p.At*30)));
        private double Speed(TownPeople.Passage m,double at)=>(Value(m.Along,at+.05)-Value(m.Along,Math.Max(0,at-.05)))*size/(at+.05-Math.Max(0,at-.05));
        private static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
        // How far the feet of one picture are from those of the round; the foot that stands counts most.
        private static double Apart(Vector3 l,Vector3 r,Vector3 a,Vector3 b)
        {
            bool left=l.y<r.y;Vector3 d=left?a-l:b-r,e=left?b-r:a-l;return Math.Sqrt(d.z*d.z+d.y*d.y*4+d.x*d.x*.3)*5+Math.Sqrt(e.z*e.z+e.y*e.y+e.x*e.x*.3)*2;
        }
        private void Feet(double stride,double speed,out Vector3 l,out Vector3 r){walk.Pose(stride,speed,0,0,body,out var hip);walk.Feet(body,hip,out l,out r);}
        private static Vector3 Mirrored(Vector3 v)=>new Vector3(-v.x,v.y,v.z);

        private void Begin(Once kind,double at,double rate,bool mirror=false)
        {
            if(now.Of!=null)last=now;last.Leaving=true;now=new Play{Of=known[(int)kind],Kind=kind,At=at,AtBefore=at,Rate=rate,Mirror=mirror};
        }
        // Over into the round of the walk, at the foot where this move is.
        private void Leave(FootPlayer p,bool round=true)
        {
            if(!now.On)return;now.Leaving=true;
            if(round&&now.Weight>.7&&now.Kind<Once.Left90)
            {
                int f=Frame(now);Vector3 a=now.Mirror?Mirrored(now.Of.ToeR[f]):now.Of.ToeL[f],b=now.Mirror?Mirrored(now.Of.ToeL[f]):now.Of.ToeR[f];double best=double.MaxValue,at=0;
                for(int i=0;i<64;i++){Feet(i/64.0,Math.Max(.7,p.Speed),out var l,out var r);double off=Apart(a,b,l,r);if(off<best){best=off;at=i/64.0;}}
                p.Stride=Math.Floor(p.Stride)+at;p.StrideBefore=p.Stride;
            }
        }
        // Struck, or somewhere else.
        public void Release(){now.Leaving=last.Leaving=true;Fade();}
        private void Fade()
        {
            now.AtBefore=now.At;now.WeightBefore=now.Weight;last.AtBefore=last.At;last.WeightBefore=last.Weight;
            void Go(ref Play p,double up,double down)
            {
                if(p.Of==null)return;if(!p.Leaving){p.Weight=Math.Min(1,p.Weight+Dt/up);return;}
                p.At=Math.Min(p.Of.Move.Seconds,p.At+Dt*p.Rate);p.Weight-=Dt/down;if(p.Weight<=0)p=default;
            }
            double soft=now.Kind==Once.RunStop?.22:now.Kind==Once.WalkStop?.2:.13;Go(ref now,soft,.2);Go(ref last,.13,.2);
        }
        private double Advance(float[] what)
        {
            double was=Value(what,now.At);int f=Frame(now);now.At=Math.Min(now.Of.Move.Seconds,now.At+Dt*now.Rate);int g=Frame(now);
            for(int i=f+1;i<=g;i++)if(now.Of.Left[i]&&!now.Of.Left[i-1]||now.Of.Right[i]&&!now.Of.Right[i-1])Treads++;
            return Value(what,now.At)-was;
        }
        // Once a tick, before the body moves. Asked is the wish, 0 to 1, off where it points against the
        // heading, top the speed it leads to, pace the speed now. True when the move leads:
        // then forward is the speed and spin the turning, or not a number when the turning is free.
        public bool Guide(FootPlayer p,double asked,double off,bool run,double top,double pace,bool bumped,out double forward,out double spin)
        {
            Fade();forward=0;spin=double.NaN;bool wants=asked>.05;
            if(bumped)Leave(p);
            if(now.On)switch(now.Kind)
            {
                case Once.WalkStart:case Once.RunStart:
                    if(!wants||Math.Abs(off)>1.4||now.At>=now.Of.Move.Seconds-.19||top<.4){Leave(p);break;}
                    // From a walk into a run at once, as in a recording that does the same.
                    if(run&&now.Kind==Once.WalkStart&&pace>.9){Leave(p);break;}
                    forward=Advance(now.Of.Move.Along)*size/Dt;return true;
                case Once.WalkStop:case Once.RunStop:
                    if(wants){Leave(p);break;}
                    if(now.At>=now.Of.Move.Seconds-.02){Leave(p,false);return true;}
                    now.Rate+=(1.1-now.Rate)*Dt*(now.Kind==Once.RunStop?.7:1.6);forward=Advance(now.Of.Move.Along)*size/Dt;return true;
                default:
                    if(wants)goal=p.Heading+off;double rest=Math.IEEERemainder(goal-p.Heading,2*Math.PI),way=now.Mirror?-1:1;var left=now.Of.Move.Left;
                    double full=left[left.Length-1]*way*Math.PI/180,still=full-Value(left,now.At)*way*Math.PI/180;
                    // Round enough to go, the wish has turned about, or done.
                    if(wants&&top>.4&&Math.Abs(rest)<.5){Leave(p);break;}
                    if(Math.Abs(rest)<.01&&Math.Abs(still)<.05||now.At>=now.Of.Move.Seconds-.02||rest*full<0&&Math.Abs(rest)>.3){Leave(p);return false;}
                    double step=Advance(left)*way*Math.PI/180,much=Math.Abs(still)<.05?1:Math.Max(0,Math.Min(2,rest/still));spin=step*much/Dt;return true;
            }
            if(bumped)return false;
            if(wants&&pace<.35)
            {
                if(Math.Abs(off)>Wide)
                {
                    bool about=Math.Abs(off)>1.9;goal=p.Heading+off;var turn=about?Once.Left180:off>0?Once.Left90:Once.Right90;Begin(turn,about?.07:off>0?.33:.05,known[(int)turn].Move.Seconds*(about?.72:.82),about&&off<0);spin=0;return true;
                }
                if(top>.4)
                {
                    var kind=run?Once.RunStart:Once.WalkStart;var m=known[(int)kind].Move;
                    Begin(kind,run?.06:.15,Math.Max(.7,Math.Min(1.55,top/Math.Max(.5,Speed(m,m.Seconds-.2)))));return true;
                }
            }
            if(!wants&&pace>.7&&!now.On)
            {
                // Into the last steps with the foot that is on its way.
                var kind=pace>2.2?Once.RunStop:Once.WalkStop;var k=known[(int)kind];var m=k.Move;double best=double.MaxValue,at=0,rate=1;bool mirror=false,runs=kind==Once.RunStop;float end=m.Along[m.Frames-1];Feet(p.Stride,pace,out var footL,out var footR);
                for(int f=0;f<m.Frames;f++)
                {
                    double v=Speed(m,f/30.0),r=pace/Math.Max(.1,v);if(r>1.7||r<.55)continue;
                    for(int s=0;s<2;s++)
                    {
                        double cost=Apart(footL,footR,s==1?Mirrored(k.ToeR[f]):k.ToeL[f],s==1?Mirrored(k.ToeL[f]):k.ToeR[f])+(runs?m.Along[f]*size*.3:(end-m.Along[f])*size*.9)+Math.Abs(Math.Log(r))*(runs?.1:.35);
                        if(cost<best){best=cost;at=f/30.0;rate=r;mirror=s==1;}
                    }
                }
                if(best<double.MaxValue){Begin(kind,at,rate,mirror);forward=pace;return true;}
            }
            return false;
        }

        // ---- The picture ----

        // How much of what is seen is one of these moves; part is the place between two ticks.
        public double Share(double part)
        {double W(in Play p)=>p.Of==null?0:Ease(p.WeightBefore+(p.Weight-p.WeightBefore)*part);return 1-(1-W(now))*(1-W(last));}
        // The feet that stand in the move, for the stance to hold; false when the walk is what is seen.
        public bool Stands(out bool left,out bool right)
        {
            left=right=false;if(now.Of==null||now.Weight<.5)return false;int f=Frame(now);
            left=now.Mirror?now.Of.Right[f]:now.Of.Left[f];right=now.Mirror?now.Of.Left[f]:now.Of.Right[f];return true;
        }
        // Lays the move over a posed walk.
        public void Lay(Turn[] local,ref Vector3 pelvis,double part,double lying)
        {Lay(last,local,ref pelvis,part,lying);Lay(now,local,ref pelvis,part,lying);}
        private void Lay(in Play p,Turn[] local,ref Vector3 pelvis,double part,double lying)
        {
            if(p.Of==null)return;float w=(float)(Ease(p.WeightBefore+(p.Weight-p.WeightBefore)*part)*Math.Max(0,1-lying*5));if(w<=0)return;
            var m=p.Of.Move;double at=Math.Max(0,Math.Min(m.Frames-1,(p.AtBefore+(p.At-p.AtBefore)*part)*30));int a=Math.Min(m.Frames-2,(int)at);float t=(float)(at-a);
            for(int i=0;i<Parts;i++)body[i]=Turn.Blend(m.Turns[a*Parts+i],m.Turns[(a+1)*Parts+i],t)*who.Rest[i].Back;var hip=m.Hips[a]+(m.Hips[a+1]-m.Hips[a])*t;
            if(p.Mirror)
            {
                for(int i=0;i<Parts;i++){var q=body[Other(i)];side[i]=new Turn(q.X,-q.Y,-q.Z,q.W);}Array.Copy(side,body,Parts);hip.x=-hip.x;
            }
            for(int i=0;i<Parts;i++)local[i]=Turn.Blend(local[i],i==0?body[0]:body[TownPeople.Parent[i]].Back*body[i],w);
            pelvis+=(new Vector3(who.Joints[0].x+hip.x*size,size*(1+hip.y),who.Joints[0].z+hip.z*size)-pelvis)*w;
        }
        // The same bone on the other side.
        private static int Other(int i)=>i<(int)Bone.LeftClavicle?i:i<(int)Bone.RightClavicle?i+4:i<(int)Bone.LeftThigh?i-4:i<(int)Bone.RightThigh?i+4:i-4;
    }
}
