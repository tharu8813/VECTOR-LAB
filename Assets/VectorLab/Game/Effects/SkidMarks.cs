using System;
using UnityEngine;

namespace VectorLab.Game
{
    // Rubber and torn soil left on the ground, as a ring of short flat pieces.
    // World coordinates, so a moved physics origin never moves a mark. The
    // oldest pieces fade before their place is used again.
    public sealed class SkidMarks
    {
        public const int Budget=2048,FadePieces=256;
        public const float HalfWidth=.085f,Lifetime=90,FadeSeconds=20;
        public struct Piece
        {
            public Vector3 A,B,SideA,SideB;
            public float StrengthA,StrengthB,Born,Along;
            public DrivingSurface Surface;
        }
        private readonly Piece[] pieces=new Piece[Budget];
        private readonly long[] open=new long[4];
        // Pieces ever written; a piece keeps its number, its place is number % Budget.
        public long Count { get; private set; }
        public int Live=>(int)Math.Min(Count,Budget);
        // First piece changed since the drawing last read them.
        public long Dirty { get; private set; }
        public void Uploaded(){Dirty=Count;}
        public Piece this[long number]=>pieces[(int)(number%Budget)];
        public SkidMarks(){Clear();}
        public void Clear(){Count=Dirty=0;for(int i=0;i<4;i++)open[i]=-1;}
        // The shader fades with the same two terms.
        public static float Fade(long newer,float seconds)=>
            Mathf.Clamp01((Budget-newer)/(float)FadePieces)*Mathf.Clamp01((Lifetime-seconds)/FadeSeconds);
        private bool Open(int wheel)=>open[wheel]>=0&&Count-open[wheel]<Budget;
        public void Lift(int wheel)
        {
            if(Open(wheel))
            {
                ref var p=ref pieces[(int)(open[wheel]%Budget)];p.StrengthB=0;Dirty=Math.Min(Dirty,open[wheel]);
            }
            open[wheel]=-1;
        }
        public void Add(int wheel,Vector3 point,Vector3 normal,Vector3 travel,float strength,DrivingSurface surface,float now)
        {
            var side=Vector3.Cross(normal,travel).normalized*HalfWidth;
            if(side.sqrMagnitude==0){Lift(wheel);return;}
            if(!Open(wheel)){Start(wheel,point,side,0,surface,now,0);return;}
            ref var p=ref pieces[(int)(open[wheel]%Budget)];
            float length=(point-p.A).magnitude;
            // A jump means the car was moved, not that it slid there.
            if(length>3||p.Surface!=surface){Lift(wheel);Start(wheel,point,side,0,surface,now,0);return;}
            if(length<.02f)return;
            p.B=point;p.SideB=side;p.StrengthB=strength;p.Born=now;Dirty=Math.Min(Dirty,open[wheel]);
            float step=Mathf.Clamp(travel.magnitude*.025f,.15f,.6f);
            if(length>=step)Start(wheel,point,side,strength,surface,now,p.Along+length);
        }
        private void Start(int wheel,Vector3 point,Vector3 side,float strength,DrivingSurface surface,float now,float along)
        {
            open[wheel]=Count;
            pieces[(int)(Count%Budget)]=new Piece{A=point,B=point,SideA=side,SideB=side,StrengthA=strength,StrengthB=strength,Born=now,Along=along,Surface=surface};
            Dirty=Math.Min(Dirty,Count);Count++;
        }
    }
}
