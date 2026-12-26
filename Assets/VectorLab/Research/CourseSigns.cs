using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Boards along the outside of bends, posts beside the road and plates with the distance.
    // Taken from the line of the road or of a drift course. Only to look at: no collision.
    public sealed class CourseSigns
    {
        public enum Kind { Chevron, Post, Distance }
        public enum Part { Pole, Yellow, Black, White, Green, Red }
        public readonly struct Sign
        {
            public readonly Kind Kind;
            // On the ground; Facing is towards the driver who comes along the course.
            public readonly Vector3 At,Facing;
            // Bend to the right for a chevron, metres for a distance.
            public readonly bool Right;
            public readonly int Metres;
            public Sign(Kind kind,Vector3 at,Vector3 facing,bool right,int metres){Kind=kind;At=at;Facing=facing;Right=right;Metres=metres;}
        }
        public readonly Sign[] Signs;
        // First sharp point of each bend, m along the course.
        public readonly double[] Bends;
        public const float BoardWidth=.6f,BoardHeight=.75f,BoardFoot=.95f;
        // How the signs of a course are spaced, m.
        private struct Plan{public double Sharp,Before,Boards,Posts,Plates;public float Half,Beside;public bool Brakes;public Func<Vector3,bool> Taken;}
        // Chevrons in the bends of the racing circuit and boards 150, 100 and 50 m before them.
        public static CourseSigns Racing()
        {
            var line=new List<Vector3>();for(double s=0;s<Circuit.Length;s+=1){Circuit.At(s,0,out double x,out double z,out _,out _);line.Add(new Vector3((float)x,0,(float)z));}
            return new CourseSigns(line,0,new Plan{Sharp=1/140.0,Before=10,Boards=16,Half=(float)(Circuit.HalfWidth+Circuit.KerbWidth),Beside=1.1f,Brakes=true,Taken=p=>Math.Abs(p.x)<40&&Math.Abs(p.z)<290},
                p=>new Vector3(p.x,(float)Circuit.Hills(p.x,p.z,out _,out _),p.z));
        }
        public static CourseSigns Meadow()
        {
            var line=new List<Vector3>();double half=SpatialMeadow.HalfSize-12;
            for(double z=-half;z<=half;z+=1)line.Add(new Vector3((float)SpatialMeadow.RoadX(z,out _),0,(float)z));
            int start=line.FindIndex(p=>p.z>=0);
            return new CourseSigns(line,start,new Plan{Sharp=1/230.0,Before=26,Boards=20,Posts=25,Plates=100,Half=SpatialMeadow.RoadHalfWidth,Beside=1.7f},
                p=>new Vector3(p.x,(float)SpatialMeadow.Height(p.x,p.z,out _,out _),p.z));
        }
        public static CourseSigns Course(RefinedDrivingTrack track)
        {
            // Even steps along the painted line.
            var line=new List<Vector3>();float left=0;
            for(int i=1;i<track.CoursePointCount;i++)
            {
                var a=track.CoursePoint(i-1);var d=track.CoursePoint(i)-a;float length=d.magnitude;if(length<1e-4f)continue;
                for(;left<length;left+=1)line.Add(a+d*(left/length));left-=length;
            }
            return new CourseSigns(line,0,new Plan{Sharp=.045,Before=4,Boards=7,Posts=0,Plates=20,Half=RefinedDrivingTrack.CourseHalfWidth,Beside=1.4f},p=>p);
        }
        private CourseSigns(List<Vector3> line,int start,Plan plan,Func<Vector3,Vector3> ground)
        {
            int n=line.Count;var along=new double[n];for(int i=1;i<n;i++)along[i]=along[i-1]+(line[i]-line[i-1]).magnitude;
            Vector3 Way(int i)=>(line[Math.Min(n-1,i+2)]-line[Math.Max(0,i-2)]).normalized;
            var bend=new double[n];
            for(int i=3;i<n-3;i++){var a=Way(i-3);var b=Way(i+3);bend[i]=Math.Asin(Math.Max(-1,Math.Min(1,Vector3.Cross(a,b).y)))/(along[i+3]-along[i-3]);}
            var signs=new List<Sign>();var starts=new List<double>();
            // Off the road everywhere, also where the course crosses itself.
            // Nor in the way of a car that comes from the start of a painted course.
            bool Free(Vector3 p){if(plan.Taken!=null){if(plan.Taken(p))return false;}else if(plan.Posts==0&&Math.Abs(p.x)<4&&p.z<line[0].z+1)return false;foreach(var q in line)if((p-q).sqrMagnitude<(plan.Half+.7f)*(plan.Half+.7f))return false;return true;}
            void Add(Kind kind,int i,float side,bool right,int metres)
            {
                var way=Way(i);var p=line[i]+new Vector3(way.z,0,-way.x)*side*(plan.Half+plan.Beside);
                if(Free(p))signs.Add(new Sign(kind,ground(p),way*-1,right,metres));
            }
            int At(double s){int i=Array.BinarySearch(along,s);return Math.Max(0,Math.Min(n-1,i<0?~i:i));}
            var boards=new List<(double From,double To,bool Right)>();
            for(int i=0;i<n;)
            {
                if(Math.Abs(bend[i])<plan.Sharp){i++;continue;}
                bool right=bend[i]>0;int j=i;while(j+1<n&&bend[j+1]*(right?1:-1)>=plan.Sharp)j++;
                if(along[j]-along[i]>plan.Boards*.7)
                {
                    starts.Add(along[i]);boards.Add((along[i]-plan.Before,along[j],right));
                    for(double s=Math.Max(0,along[i]-plan.Before);s<=along[j];s+=plan.Boards)Add(Kind.Chevron,At(s),right?-1:1,right,0);
                }
                i=j+1;
            }
            if(plan.Posts>0)for(double s=0;s<along[n-1];s+=plan.Posts)for(int side=-1;side<=1;side+=2)
            {
                bool board=false;foreach(var b in boards)board|=s>b.From-4&&s<b.To+4&&(b.Right?-1:1)==side;
                if(!board)Add(Kind.Post,At(s),side,false,0);
            }
            if(plan.Brakes)for(int i=0;i<starts.Count;i++)foreach(int metres in new[]{150,100,50})
                if(starts[i]-metres>(i==0?0:boards[i-1].To+15))Add(Kind.Distance,At(starts[i]-metres),boards[i].Right?-1:1,false,metres);
            if(plan.Plates>0)for(double s=plan.Plates;along[start]+s<along[n-1];s+=plan.Plates)Add(Kind.Distance,At(along[start]+s),1,false,(int)Math.Round(s));
            Signs=signs.ToArray();Bends=starts.ToArray();
        }

        // ---- Shapes ----

        private sealed class Builder
        {
            public readonly List<Vector3> V=new List<Vector3>(),N=new List<Vector3>();public readonly List<int> T=new List<int>();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int k=V.Count;var n=Vector3.Cross(b-a,c-a).normalized;V.Add(a);V.Add(b);V.Add(c);V.Add(d);for(int i=0;i<4;i++)N.Add(n);
                T.Add(k);T.Add(k+1);T.Add(k+2);T.Add(k);T.Add(k+2);T.Add(k+3);
            }
        }
        // Which of seven strokes make a figure: top, both upper, middle, both lower, foot.
        private static readonly int[] Figures={0b1110111,0b0100100,0b1011101,0b1101101,0b0101110,0b1101011,0b1111011,0b0100101,0b1111111,0b1101111};
        public SpatialDrivingRoadPreset.SurfaceMesh CreateMesh(Part part)
        {
            var mesh=new Builder();
            foreach(var sign in Signs)
            {
                var up=Vector3.up;var n=sign.Facing;
                // Corner points in the plane of a face: to the right as its reader sees it, and up.
                void Face(Vector3 toReader,float off,float x0,float y0,float x1,float y1)
                {
                    var r=Vector3.Cross(up,toReader*-1);var o=sign.At+toReader*off;
                    mesh.Quad(o+r*x0+up*y0,o+r*x0+up*y1,o+r*x1+up*y1,o+r*x1+up*y0);
                }
                void Box(float half,float y0,float y1)
                {
                    var side=Vector3.Cross(up,n);Face(n,half,-half,y0,half,y1);Face(n*-1,half,-half,y0,half,y1);Face(side,half,-half,y0,half,y1);Face(side*-1,half,-half,y0,half,y1);
                    var o=sign.At+up*y1;mesh.Quad(o-side*half-n*half,o-side*half+n*half,o+side*half+n*half,o+side*half-n*half);
                }
                if(sign.Kind==Kind.Post)
                {
                    if(part==Part.White){Box(.05f,-.3f,.62f);Box(.05f,.8f,.9f);}
                    else if(part==Part.Black)Box(.049f,.62f,.8f);
                    else if(part==Part.Red){Face(n,.053f,-.03f,.65f,.03f,.77f);Face(n*-1,.053f,-.03f,.65f,.03f,.77f);}
                    continue;
                }
                bool chevron=sign.Kind==Kind.Chevron;float w=chevron?BoardWidth:.62f,h=chevron?BoardHeight:.36f,foot=chevron?BoardFoot:.75f;
                if(part==Part.Pole)Box(.035f,-.3f,foot+h);
                foreach(int turn in new[]{1,-1})
                {
                    var to=n*turn;
                    if(part==(chevron?Part.Yellow:Part.Green))Face(to,.045f,-w*.5f,foot,w*.5f,foot+h);
                    if(chevron&&part==Part.Black)
                    {
                        // Towards the inside of the bend, from both ways.
                        float s=(sign.Right?1:-1)*turn;var r=Vector3.Cross(up,to*-1)*s;var o=sign.At+to*.052f+up*foot;
                        Vector3 P(float x,float y)=>o+r*x+up*y;
                        float t=w*.42f,x0=-w*.40f,tip=w*.36f,low=h*.08f,mid=h*.5f,top=h*.92f;
                        void Stroke(Vector3 a,Vector3 b,Vector3 c,Vector3 d){if(s>0)mesh.Quad(a,b,c,d);else mesh.Quad(d,c,b,a);}
                        Stroke(P(x0,low),P(x0+tip,mid),P(x0+tip+t,mid),P(x0+t,low));Stroke(P(x0+tip,mid),P(x0,top),P(x0+t,top),P(x0+tip+t,mid));
                    }
                    if(!chevron&&part==Part.White)
                    {
                        string text=sign.Metres.ToString(System.Globalization.CultureInfo.InvariantCulture);const float dw=.11f,dh=.2f,gap=.055f,line=.028f;
                        float x=-(text.Length*dw+(text.Length-1)*gap)*.5f,y=foot+(h-dh)*.5f;
                        foreach(char c in text)
                        {
                            int f=Figures[c-'0'];void On(int bit,float ax,float ay,float bx,float by){if((f&1<<bit)!=0)Face(to,.052f,x+ax,y+ay,x+bx,y+by);}
                            On(0,0,dh-line,dw,dh);On(1,0,dh*.5f,line,dh);On(2,dw-line,dh*.5f,dw,dh);On(3,0,(dh-line)*.5f,dw,(dh+line)*.5f);
                            On(4,0,0,line,dh*.5f);On(5,dw-line,0,dw,dh*.5f);On(6,0,0,dw,line);x+=dw+gap;
                        }
                    }
                }
            }
            return new SpatialDrivingRoadPreset.SurfaceMesh(mesh.V.ToArray(),mesh.N.ToArray(),mesh.T.ToArray(),Array.Empty<int>());
        }
    }
}
