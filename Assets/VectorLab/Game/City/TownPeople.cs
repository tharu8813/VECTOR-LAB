using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace VectorLab.Research
{
    // The people of the town and how they move, made by PeopleImport from the
    // Microsoft Rocketbox library (MIT). Everybody faces +Z with the soles at
    // zero. A bone's turn is its direction in the frame of the whole person.
    public sealed class TownPeople
    {
        public enum Bone { Pelvis, Spine, Spine1, Spine2, Neck, Head, LeftClavicle, LeftUpperArm, LeftForearm, LeftHand, RightClavicle, RightUpperArm, RightForearm, RightHand,
            LeftThigh, LeftCalf, LeftFoot, LeftToe, RightThigh, RightCalf, RightFoot, RightToe }
        public const int Bones=22,Parts=3,Levels=3;
        public static readonly int[] Parent={-1,0,1,2,3,4,3,6,7,8,3,10,11,12,0,14,15,16,0,18,19,20};
        public const string Magic="VLMAN3";
        public struct Turn
        {
            public float X,Y,Z,W;
            public Turn(float x,float y,float z,float w){X=x;Y=y;Z=z;W=w;}
            public static readonly Turn None=new Turn(0,0,0,1);
            public static Turn About(int axis,double degrees)
            {double h=degrees*Math.PI/360;float s=(float)Math.Sin(h),c=(float)Math.Cos(h);return new Turn(axis==0?s:0,axis==1?s:0,axis==2?s:0,c);}
            public Turn Back=>new Turn(-X,-Y,-Z,W);
            public static Turn operator*(Turn a,Turn b)=>new Turn(a.W*b.X+a.X*b.W+a.Y*b.Z-a.Z*b.Y,a.W*b.Y-a.X*b.Z+a.Y*b.W+a.Z*b.X,a.W*b.Z+a.X*b.Y-a.Y*b.X+a.Z*b.W,a.W*b.W-a.X*b.X-a.Y*b.Y-a.Z*b.Z);
            public static Vector3 operator*(Turn q,Vector3 v){var u=new Vector3(q.X,q.Y,q.Z);var t=Vector3.Cross(u,v)*2;return v+t*q.W+Vector3.Cross(u,t);}
            public static Turn Blend(Turn a,Turn b,float t)
            {
                float s=a.X*b.X+a.Y*b.Y+a.Z*b.Z+a.W*b.W<0?-t:t,r=1-t;float x=a.X*r+b.X*s,y=a.Y*r+b.Y*s,z=a.Z*r+b.Z*s,w=a.W*r+b.W*s,l=1/(float)Math.Sqrt(x*x+y*y+z*z+w*w);
                return new Turn(x*l,y*l,z*l,w*l);
            }
        }
        public sealed class Shape
        {
            public Vector3[] Vertices,Normals;
            public float[] U,V;
            // Four bones for each corner, shares in 255ths.
            public byte[] Bones,Shares;
            // Body, head, and hair with its see-through edges.
            public int[][] Triangles;
        }
        public sealed class Person
        {
            public string Name;
            public bool Woman;
            public Vector3[] Joints;
            public Turn[] Rest;
            public Shape[] Shapes;
        }
        // Turns of all bones frame by frame; hips are the pelvis against its standing
        // height. Walks hold one cycle that starts with the left foot in front.
        public sealed class Move
        {
            public string Name;
            public int Frames;
            public float Seconds,Metres;
            public Turn[] Turns;
            public Vector3[] Hips;
            public float Speed=>Metres/Seconds;
        }
        public Person[] People;
        // First all of the women, then the same of the men.
        public enum Kind { Idle, Walk, Fast, Slow, RunSlow, Run, RunFast, Waiting, Look, Text, Phone, Talk, Listen, Umbrella, Sit }
        public const int Kinds=15;
        public Move Of(Person p,Kind kind)=>Moves[(p.Woman?0:Kinds)+(int)kind];
        public Move[] Moves;

        // A move with a beginning and an end, thirty pictures a second. Along is the way made, in
        // lengths of the leg, Left the turn made, in degrees; the body is what is left without them.
        public sealed class Passage
        {
            public string Name;
            public int Frames;
            public float Seconds;
            public float[] Along,Left;
            public Turn[] Turns;
            public Vector3[] Hips;
        }
        public enum Once { WalkStart, WalkStop, RunStart, RunStop, Left90, Right90, Left180 }
        public const int Onces=7;
        public Passage[] Passages;
        public Passage Of(Person p,Once once)=>Passages[(p.Woman?0:Onces)+(int)once];

        public static TownPeople Parse(byte[] data)
        {
            if(data==null)throw new ArgumentNullException(nameof(data));
            try
            {
                using(var r=new BinaryReader(new MemoryStream(data,false),Encoding.UTF8))
                {
                    if(Encoding.ASCII.GetString(r.ReadBytes(Magic.Length))!=Magic)throw new ArgumentException("Not a people file");
                    float N(){float x=r.ReadSingle();if(float.IsNaN(x)||Math.Abs(x)>100)throw new ArgumentException("Number out of range");return x;}
                    Vector3 P()=>new Vector3(N(),N(),N());Turn T()=>new Turn(N(),N(),N(),N());
                    int Count(int most){int n=r.ReadInt32();if(n<0||n>most)throw new ArgumentException("Count");return n;}
                    var all=new TownPeople{People=new Person[Count(64)]};
                    for(int i=0;i<all.People.Length;i++)
                    {
                        var p=all.People[i]=new Person{Name=r.ReadString(),Woman=r.ReadBoolean(),Joints=new Vector3[Bones],Rest=new Turn[Bones],Shapes=new Shape[Levels]};
                        for(int b=0;b<Bones;b++){p.Joints[b]=P();p.Rest[b]=T();}
                        for(int l=0;l<Levels;l++)
                        {
                            int n=Count(65535);var s=p.Shapes[l]=new Shape{Vertices=new Vector3[n],Normals=new Vector3[n],U=new float[n],V=new float[n],Triangles=new int[Parts][]};
                            for(int k=0;k<n;k++){s.Vertices[k]=P();s.Normals[k]=new Vector3(r.ReadSByte(),r.ReadSByte(),r.ReadSByte()).normalized;s.U[k]=N();s.V[k]=N();}
                            s.Bones=r.ReadBytes(n*4);s.Shares=r.ReadBytes(n*4);if(s.Shares.Length!=n*4)throw new EndOfStreamException();
                            foreach(byte b in s.Bones)if(b>=Bones)throw new ArgumentException("Bone number");
                            for(int k=0;k<Parts;k++){var t=s.Triangles[k]=new int[Count(200000)];if(t.Length%3!=0)throw new ArgumentException("Triangles");for(int q=0;q<t.Length;q++)if((t[q]=r.ReadUInt16())>=n)throw new ArgumentException("Corner number");}
                        }
                    }
                    all.Moves=new Move[Count(64)];
                    for(int i=0;i<all.Moves.Length;i++)
                    {
                        var m=all.Moves[i]=new Move{Name=r.ReadString(),Frames=Count(2000),Seconds=N(),Metres=N()};if(m.Frames<2||m.Seconds<=0)throw new ArgumentException("Move length");
                        m.Turns=new Turn[m.Frames*Bones];m.Hips=new Vector3[m.Frames];
                        for(int f=0;f<m.Frames;f++){m.Hips[f]=P();for(int b=0;b<Bones;b++)m.Turns[f*Bones+b]=T();}
                    }
                    all.Passages=new Passage[Count(64)];
                    for(int i=0;i<all.Passages.Length;i++)
                    {
                        var m=all.Passages[i]=new Passage{Name=r.ReadString(),Frames=Count(600),Seconds=N()};if(m.Frames<2||m.Seconds<=0)throw new ArgumentException("Move length");
                        m.Turns=new Turn[m.Frames*Bones];m.Hips=new Vector3[m.Frames];m.Along=new float[m.Frames];m.Left=new float[m.Frames];
                        for(int f=0;f<m.Frames;f++){m.Along[f]=N();m.Left[f]=r.ReadSingle();if(!(Math.Abs(m.Left[f])<400))throw new ArgumentException("Turn");m.Hips[f]=P();for(int b=0;b<Bones;b++)m.Turns[f*Bones+b]=T();}
                    }
                    if(all.Passages.Length!=2*Onces||all.Moves.Length!=2*Kinds||r.BaseStream.Position!=data.Length)throw new ArgumentException("Extra data");
                    return all;
                }
            }
            catch(EndOfStreamException e){throw new ArgumentException("People file cut short",e);}
        }
        // How far one cycle, two steps, carries at that speed.
        public static double Cycle(double speed)=>.72+.52*Math.Min(2.2,Math.Max(.2,speed));

        private readonly Turn[] turns=new Turn[Bones],lean=new Turn[Bones];
        private void Add(Move m,double at,float share,ref float sum,ref Vector3 hip)
        {
            if(share<=.001f)return;
            at=(at-Math.Floor(at))*m.Frames;int a=(int)at%m.Frames,b=(a+1)%m.Frames;float t=(float)(at-Math.Floor(at));sum+=share;float k=share/sum;
            for(int i=0;i<Bones;i++){var q=Turn.Blend(m.Turns[a*Bones+i],m.Turns[b*Bones+i],t);turns[i]=sum==share?q:Turn.Blend(turns[i],q,k);}
            var h=m.Hips[a]+(m.Hips[b]-m.Hips[a])*t;hip=sum==share?h:hip+(h-hip)*k;
        }
        // Fills the turn of every bone against its parent and the place of the pelvis.
        // Lying goes from 0, upright, to 1, face down with the toes where they stood; rising is the way back.
        // Kind: what somebody does while standing; a call or a message goes on while walking.
        public void Pose(Person p,double stride,double speed,double seconds,double lying,Turn[] local,out Vector3 pelvis,Kind kind=Kind.Idle,bool rising=false,double seat=-1)
        {
            // Known to stand or sit: the whole body comes from there, the arms from what they do.
            bool free=seat>=0&&lying<=0;
            Move idle=Of(p,free&&(seat>0||kind==Kind.Talk||kind==Kind.Listen)?Kind.Idle:kind==Kind.Talk||kind==Kind.Listen?Kind.Sit:kind),slow=Of(p,Kind.Slow),walk=Of(p,Kind.Walk),fast=Of(p,Kind.Fast);
            float go=(float)Math.Min(1,Math.Max(0,(speed-.05)/.6)),quick=(float)Math.Min(1,Math.Max(0,(speed-walk.Speed)/Math.Max(.1,fast.Speed-walk.Speed)));
            // Between two steps of a slow walk somebody nearly stands.
            float stroll=(float)Math.Min(1,Math.Max(0,(walk.Speed-speed)/(walk.Speed-slow.Speed)));
            float sum=0;var hip=Vector3.zero;
            float sit=free?(float)seat:0;sit=sit*sit*(3-2*sit);var chair=Of(p,Kind.Sit);
            Add(idle,seconds/idle.Seconds,(1-go)*(1-sit),ref sum,ref hip);Add(chair,seconds/chair.Seconds,(1-go)*sit,ref sum,ref hip);Add(slow,stride,go*stroll,ref sum,ref hip);Add(walk,stride,go*(1-quick)*(1-stroll),ref sum,ref hip);Add(fast,stride,go*quick*(1-stroll),ref sum,ref hip);
            if(lying<=0)
            {
                // At a table the arms and the head talk; on the way the phone stays at the ear or before the eyes.
                if(free&&(kind==Kind.Talk||kind==Kind.Listen))Over(Of(p,kind),seconds,1-go,true,true,1);
                else if(sit>0&&(kind==Kind.Text||kind==Kind.Umbrella))Over(Of(p,kind),seconds,sit,true,true,.7f);
                else if(sit>0&&kind==Kind.Phone){bool right=Right(p);Over(Of(p,kind),seconds,sit,!right,right,.35f);}
                else if(kind==Kind.Talk||kind==Kind.Listen)Over(Of(p,kind),seconds,1,true,true,1);
                else if(go>0&&kind==Kind.Phone){bool right=Right(p);Over(idle,seconds,go,!right,right,.35f);}
                else if(go>0&&kind==Kind.Text)Over(idle,seconds,go,true,true,.7f);
            }
            if(lying>0)
            {
                // Out of the step into the fall; getting up ends standing.
                float w=rising?1:(float)Math.Min(1,lying*5);w=w*w*(3-2*w);Array.Copy(turns,lean,Bones);var stood=hip;sum=0;hip=Vector3.zero;Add(idle,seconds/idle.Seconds,1,ref sum,ref hip);
                falls.Lay(p,turns,lying,rising,out var laid);if(w<1)for(int i=0;i<Bones;i++)turns[i]=Turn.Blend(lean[i],turns[i],w);
                for(int i=0;i<Bones;i++)lean[i]=turns[i]*p.Rest[i].Back;for(int i=0;i<Bones;i++)local[i]=i==0?lean[0]:lean[Parent[i]].Back*lean[i];
                float tall=p.Joints[0].y;pelvis=new Vector3(p.Joints[0].x+stood.x*tall,tall*(1+stood.y),p.Joints[0].z+stood.z*tall);pelvis+=(laid-pelvis)*w;
                // The last of the way up goes over into standing.
                if(rising&&lying<.15){var up=new Vector3(p.Joints[0].x+hip.x*tall,tall*(1+hip.y),p.Joints[0].z+hip.z*tall);float e=(float)(lying/.15);e=e*e*(3-2*e);pelvis=up+(pelvis-up)*e;}
                return;
            }
            for(int i=0;i<Bones;i++)lean[i]=turns[i]*p.Rest[i].Back;
            for(int i=0;i<Bones;i++)local[i]=i==0?lean[0]:lean[Parent[i]].Back*lean[i];
            float size=p.Joints[0].y;pelvis=new Vector3(p.Joints[0].x+hip.x*size,size*(1+hip.y),p.Joints[0].z+hip.z*size);
        }
        // Lays the arms and the head of one move over another.
        private void Over(Move m,double seconds,float share,bool leftArm,bool rightArm,float head)
        {
            double at=seconds/m.Seconds;at=(at-Math.Floor(at))*m.Frames;int a=(int)at%m.Frames,b=(a+1)%m.Frames;float t=(float)(at-Math.Floor(at));
            void Take(Bone from,Bone to,float k){for(int i=(int)from;i<=(int)to;i++)turns[i]=Turn.Blend(turns[i],Turn.Blend(m.Turns[a*Bones+i],m.Turns[b*Bones+i],t),k);}
            Take(Bone.Neck,Bone.Head,share*head);if(leftArm)Take(Bone.LeftUpperArm,Bone.LeftHand,share);if(rightArm)Take(Bone.RightUpperArm,Bone.RightHand,share);
        }
        private readonly PersonFall falls=new PersonFall();
        private readonly int[] ear=new int[2];
        // Which hand holds the telephone at the ear: the higher one.
        public bool Right(Person p)
        {
            int w=p.Woman?0:1;if(ear[w]!=0)return ear[w]>0;var m=Of(p,Kind.Phone);float left=0,right=0;
            for(int f=0;f<m.Frames;f++)for(int s=0;s<2;s++)
            {
                int upper=(int)(s==0?Bone.LeftUpperArm:Bone.RightUpperArm);float y=0;for(int i=upper;i<upper+2;i++)y+=(m.Turns[f*Bones+i]*p.Rest[i].Back*(p.Joints[i+1]-p.Joints[i])).y;
                if(s==0)left+=y;else right+=y;
            }
            ear[w]=right>left?1:-1;return right>left;
        }
        // Turns the head that far to the left of straight ahead, the neck and shoulders going along a little.
        public static void Glance(Turn[] local,double angle)
        {
            if(Math.Abs(angle)<1e-3)return;double d=-angle*180/Math.PI;
            void Yaw(Bone b,double share){local[(int)b]=Turn.About(1,d*share)*local[(int)b];}
            Yaw(Bone.Spine2,.12);Yaw(Bone.Neck,.36);Yaw(Bone.Head,.52);
        }
        // Where a bone ends up, for checks.
        public static Vector3 Reach(Person p,Turn[] local,Vector3 pelvis,Bone bone,out Turn turn)
        {
            int i=(int)bone;if(i==0){turn=local[0];return pelvis;}
            var at=Reach(p,local,pelvis,(Bone)Parent[i],out var up);turn=up*local[i];return at+up*(p.Joints[i]-p.Joints[Parent[i]]);
        }
    }
}
