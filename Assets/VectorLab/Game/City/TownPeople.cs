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
        public const string Magic="VLMAN1";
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
        // Woman and man: idle, walk, fast walk.
        public Move[] Moves;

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
                    all.Moves=new Move[Count(16)];
                    for(int i=0;i<all.Moves.Length;i++)
                    {
                        var m=all.Moves[i]=new Move{Name=r.ReadString(),Frames=Count(2000),Seconds=N(),Metres=N()};if(m.Frames<2||m.Seconds<=0)throw new ArgumentException("Move length");
                        m.Turns=new Turn[m.Frames*Bones];m.Hips=new Vector3[m.Frames];
                        for(int f=0;f<m.Frames;f++){m.Hips[f]=P();for(int b=0;b<Bones;b++)m.Turns[f*Bones+b]=T();}
                    }
                    if(all.Moves.Length!=6||r.BaseStream.Position!=data.Length)throw new ArgumentException("Extra data");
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
        // Lying goes from 0, upright, to 1; the body itself is laid down by the caller.
        public void Pose(Person p,double stride,double speed,double seconds,double lying,Turn[] local,out Vector3 pelvis)
        {
            int first=p.Woman?0:3;Move idle=Moves[first],walk=Moves[first+1],fast=Moves[first+2];
            float go=(float)Math.Min(1,Math.Max(0,(speed-.05)/.6)),quick=(float)Math.Min(1,Math.Max(0,(speed-walk.Speed)/Math.Max(.1,fast.Speed-walk.Speed)));
            float sum=0;var hip=Vector3.zero;
            Add(idle,seconds/idle.Seconds,1-go,ref sum,ref hip);Add(walk,stride,go*(1-quick),ref sum,ref hip);Add(fast,stride,go*quick,ref sum,ref hip);
            if(lying>0)
            {
                // Limbs fall apart; on the way up the knees are bent.
                float l=(float)lying,up=(float)Math.Sin(Math.PI*lying);for(int i=0;i<Bones;i++)lean[i]=Turn.None;
                void Bend(Bone b,double forward,double out_=0)=>lean[(int)b]=Turn.About(2,out_)*Turn.About(0,-forward);
                Bend(Bone.LeftUpperArm,30*l+20*up,-28*l);Bend(Bone.RightUpperArm,55*l+20*up,34*l);Bend(Bone.LeftForearm,25*l);Bend(Bone.RightForearm,40*l);
                Bend(Bone.LeftThigh,10*l+60*up,-7*l);Bend(Bone.LeftCalf,-16*l-80*up);Bend(Bone.RightThigh,24*l+48*up,9*l);Bend(Bone.RightCalf,-38*l-70*up);Bend(Bone.Spine1,16*up);
                for(int i=1;i<Bones;i++)lean[i]=lean[Parent[i]]*lean[i];
                for(int i=0;i<Bones;i++)turns[i]=lean[i]*turns[i];
                hip.y-=.34f*up*(1-l);
            }
            for(int i=0;i<Bones;i++)lean[i]=turns[i]*p.Rest[i].Back;
            for(int i=0;i<Bones;i++)local[i]=i==0?lean[0]:lean[Parent[i]].Back*lean[i];
            float size=p.Joints[0].y;pelvis=new Vector3(p.Joints[0].x+hip.x*size,size*(1+hip.y),p.Joints[0].z+hip.z*size);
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
