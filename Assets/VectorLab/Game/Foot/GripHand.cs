using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The people of the town have hands without finger bones. This finds the fingers in the
    // skin of a stretched hand and bends them round a bar, as on a steering wheel.
    public sealed class GripHand
    {
        // Of the hand as it was made: along the fingers, across from the little finger to the index, out of the palm.
        public Vector3 Along { get; private set; }
        public Vector3 Across { get; private set; }
        public Vector3 Palm { get; private set; }
        public bool Found { get; }
        // The bar a closed hand holds, from the wrist: along and out of the palm, m, and its radius.
        public const float BarOut=.027f,BarRadius=.016f;
        public float BarAlong=>Knuckle*size-BarRadius;
        // Where the knuckles are from the wrist, and how far a closed finger has turned after each joint, degrees.
        private const float Knuckle=.080f,Usual=.164f;
        private readonly float size=1;
        private static readonly double[] Turns={70,155,200};
        private readonly TownPeople.Shape shape;
        private readonly Vector3 wrist;
        private readonly int hand;
        // Middle line of each finger from the knuckle to its end, index first: along, across and out of the palm.
        private readonly Vector3[,] line=new Vector3[4,5];
        private readonly float[] length=new float[4];
        private Vector3 thumbRoot,thumbWay;
        private float thumbLength;
        public GripHand(TownPeople.Person who,TownPeople.Shape shape,bool left)
        {
            this.shape=shape;hand=(int)(left?TownPeople.Bone.LeftHand:TownPeople.Bone.RightHand);wrist=who.Joints[hand];var arm=(wrist-who.Joints[hand-1]).normalized;
            // For a hand whose fingers cannot be told apart, which then stays open.
            Along=arm;Across=Vector3.Cross(arm,Vector3.up).normalized;Palm=Vector3.Cross(Along,Across);
            float reach=0;for(int i=0;i<shape.Vertices.Length;i++)if(Share(i)>.5f)reach=Math.Max(reach,Vector3.Dot(shape.Vertices[i]-wrist,arm));size=reach/Usual;if(!(size>.6f&&size<1.5f))return;
            var fingers=Pieces(arm,.110f*size);if(fingers.Count<4)return;fingers.Sort((a,b)=>b.Count.CompareTo(a.Count));fingers.RemoveRange(4,fingers.Count-4);
            Vector3 Middle(List<int> l){var m=Vector3.zero;foreach(int i in l)m+=shape.Vertices[i]-wrist;return m*(1f/l.Count);}
            // The thumb is the piece nearest to the wrist; the index lies next to it.
            var parts=Pieces(arm,.070f*size);if(parts.Count<2)return;parts.Sort((a,b)=>Far(a,arm).CompareTo(Far(b,arm)));var thumb=parts[0];if(thumb.Count<8)return;
            var beside=Middle(thumb);fingers.Sort((a,b)=>(Middle(a)-beside).sqrMagnitude.CompareTo((Middle(b)-beside).sqrMagnitude));
            var ends=new Vector3[4];for(int k=0;k<4;k++)ends[k]=Middle(fingers[k]);
            Along=(ends[1]+ends[2]).normalized;var side=ends[0]-ends[3];Across=(side-Along*Vector3.Dot(side,Along)).normalized;Palm=Vector3.Cross(Along,Across);
            if(Vector3.Dot(Palm,beside-(ends[0]+ends[3])*.5f)<0)Palm=Palm*-1;
            // Knuckles lie in the solid part of the hand, each in the direction of its finger.
            var knuckles=new Vector3[4];
            for(int pass=0;pass<2;pass++)
            {
                for(int k=0;k<4;k++)
                {
                    float share=(1.5f-k)*.021f*size;var sum=Vector3.zero;int n=0;
                    for(int i=0;i<shape.Vertices.Length;i++)
                    {
                        if(Share(i)<.5f)continue;var d=shape.Vertices[i]-wrist;float a=Vector3.Dot(d,Along),b=Vector3.Dot(d,Across);
                        if(Math.Abs(a-Knuckle*size)<.013f&&Math.Abs(b-share)<.013f&&(d-beside).magnitude>.024f*size){sum+=d;n++;}
                    }
                    if(n<3)return;var m=sum*(1f/n);knuckles[k]=m+Along*(Knuckle*size-Vector3.Dot(m,Along))+Across*(share-Vector3.Dot(m,Across));
                }
                if(pass>0)break;Along=(knuckles[0]+knuckles[1]+knuckles[2]+knuckles[3]).normalized;Across=(Across-Along*Vector3.Dot(Across,Along)).normalized;
                var palm=Vector3.Cross(Along,Across);Palm=Vector3.Dot(palm,Palm)<0?palm*-1:palm;
            }
            for(int k=0;k<4;k++)
            {
                float a0=9,a1=-9;var way=(ends[k]-knuckles[k]).normalized;foreach(int i in fingers[k]){float a=Vector3.Dot(shape.Vertices[i]-wrist,way);a0=Math.Min(a0,a);a1=Math.Max(a1,a);}
                var near=Vector3.zero;var far=Vector3.zero;int n=0,f=0;foreach(int i in fingers[k]){var d=shape.Vertices[i]-wrist;if(Vector3.Dot(d,way)<(a0+a1)*.5f){near+=d;n++;}else{far+=d;f++;}}
                near=near*(1f/Math.Max(1,n));far=far*(1f/Math.Max(1,f));var end=far+(far-near).normalized*Math.Max(0,a1-Vector3.Dot(far,way));
                var all=new[]{knuckles[k],(knuckles[k]+near)*.5f,near,far,end};for(int j=0;j<5;j++){line[k,j]=In(all[j]);if(j>0)length[k]+=(line[k,j]-line[k,j-1]).magnitude;}
            }
            Vector3 low=Vector3.zero,high=Vector3.zero;int c=0,h=0;float mid=Vector3.Dot(beside,Along);foreach(int i in thumb){var d=shape.Vertices[i]-wrist;if(Vector3.Dot(d,Along)<mid){low+=d;c++;}else{high+=d;h++;}}
            if(c==0||h==0)return;low=low*(1f/c);high=high*(1f/h);thumbWay=(high-low).normalized;thumbRoot=low-thumbWay*(.052f*size);foreach(int i in thumb)thumbLength=Math.Max(thumbLength,Vector3.Dot(shape.Vertices[i]-wrist-thumbRoot,thumbWay));Found=true;
        }
        private Vector3 In(Vector3 d)=>new Vector3(Vector3.Dot(d,Along),Vector3.Dot(d,Across),Vector3.Dot(d,Palm));
        private Vector3 Out(Vector3 d)=>Along*d.x+Across*d.y+Palm*d.z;
        private float Far(List<int> l,Vector3 way){float far=0;foreach(int i in l)far=Math.Max(far,Vector3.Dot(shape.Vertices[i]-wrist,way));return far;}
        private float Share(int i){float s=0;for(int k=0;k<4;k++)if(shape.Bones[i*4+k]==hand)s+=shape.Shares[i*4+k]/255f;return s;}
        // Connected pieces of the hand farther from the wrist than that, points of the same place as one.
        private List<List<int>> Pieces(Vector3 way,float beyond)
        {
            var place=new Dictionary<Vector3,int>();var root=new Dictionary<int,int>();int Key(int i){if(!place.TryGetValue(shape.Vertices[i],out int k))place.Add(shape.Vertices[i],k=i);return k;}
            int Root(int i){while(root[i]!=i)i=root[i]=root[root[i]];return i;}
            foreach(var list in shape.Triangles)for(int i=0;i<list.Length;i+=3)
            {
                int a=Key(list[i]),b=Key(list[i+1]),c=Key(list[i+2]);bool ok=true;foreach(int k in new[]{a,b,c})ok&=Share(k)>.5f&&Vector3.Dot(shape.Vertices[k]-wrist,way)>=beyond;if(!ok)continue;
                foreach(int k in new[]{a,b,c})if(!root.ContainsKey(k))root.Add(k,k);int r=Root(a);root[Root(b)]=r;root[Root(c)]=r;
            }
            var all=new Dictionary<int,List<int>>();foreach(int i in new List<int>(root.Keys)){int r=Root(i);if(!all.TryGetValue(r,out var l))all.Add(r,l=new List<int>());l.Add(i);}
            return new List<List<int>>(all.Values);
        }
        private static float Smooth(float t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
        // The nearest place of the middle line of finger k: how far along it, and which way it runs there.
        private float Nearest(int k,Vector3 p,out Vector3 on,out Vector3 way,out float s)
        {
            float best=9,before=0;on=way=default;s=0;
            for(int j=0;j<4;j++)
            {
                var a=line[k,j];var d=line[k,j+1]-a;float l=d.magnitude;if(l<1e-6f)continue;d=d*(1/l);float t=Math.Max(0,Math.Min(l,Vector3.Dot(p-a,d))),far=(p-a-d*t).magnitude;
                if(far<best)
                {
                    best=far;on=a+d*t;s=before+t;
                    // Turning evenly from one piece to the next.
                    var other=t>l*.5f?j<3?line[k,j+2]-line[k,j+1]:d:j>0?line[k,j]-line[k,j-1]:d;way=(d+(other.normalized-d)*Math.Abs(t/l-.5f)).normalized;
                }
                before+=l;
            }
            return best;
        }
        // How far a closed finger has turned out of the palm at that place, radians.
        private double Goal(int k,float s,double first)
        {
            double Ramp(float at)=>Smooth((s-at)/.016f+.5f);double g=Turns[0]+(Turns[1]-Turns[0])*Ramp(length[k]*.43f)+(Turns[2]-Turns[1])*Ramp(length[k]*.72f);
            return first+(g*Math.PI/180-first)*Smooth(s/.014f);
        }
        // Where the points of this hand go when it closes; the others are left alone.
        public void Close(Vector3[] vertices,Vector3[] normals)
        {
            if(!Found)return;var over=(Along*.16f+Across*.50f+Palm*.85f).normalized;var axis=Vector3.Cross(thumbWay,over).normalized;double wide=Math.Acos(Math.Max(-1,Math.Min(1,Vector3.Dot(thumbWay,over))));
            for(int i=0;i<shape.Vertices.Length;i++)
            {
                float mine=Share(i);if(mine<=0)continue;var d=shape.Vertices[i]-wrist;var at=In(d);
                int k=0;float near=9;for(int j=0;j<4;j++){float far=Nearest(j,at,out _,out _,out _);if(far<near){near=far;k=j;}}
                float along=Vector3.Dot(d-thumbRoot,thumbWay),t=Math.Max(0,Math.Min(thumbLength,along)),off=(d-thumbRoot-thumbWay*t).magnitude,thumb=Smooth((near-off)/.012f+.5f)*Smooth(along/.02f);
                var p=d;var n=shape.Normals[i];
                if(thumb>0)
                {
                    // Over the near side of the bar and up along it, its end bent round.
                    var q=Vector3.zero;const int steps=16;float h=t/steps;Vector3 Way(float s){var w=About(thumbWay,axis,wide*Smooth(s/.034f));return About(w,Across,Sense*.55*-1*Smooth((s-thumbLength*.62f)/.016f));}
                    for(int s=0;s<steps;s++)q+=Way((s+.5f)*h)*h;
                    Vector3 Set(Vector3 v)=>About(About(v,axis,wide*Smooth(t/.034f)),Across,Sense*.55*-1*Smooth((t-thumbLength*.62f)/.016f));
                    q=thumbRoot+q+Set(d-thumbRoot-thumbWay*t);p+=(q-p)*thumb;n=(n+(Set(shape.Normals[i])-n)*thumb).normalized;
                }
                if(thumb<1)
                {
                    Nearest(k,at,out var on,out var way,out float s);
                    if(s>0)
                    {
                        var start=(line[k,1]-line[k,0]).normalized;double first=Math.Atan2(start.z,start.x),now=Math.Atan2(way.z,way.x);
                        double x=line[k,0].x,z=line[k,0].z;const int steps=24;float h=s/steps;for(int j=0;j<steps;j++){double w=Goal(k,(j+.5f)*h,first);x+=h*Math.Cos(w);z+=h*Math.Sin(w);}
                        double turn=Goal(k,s,first)-now;var rest=at-on;float c=(float)Math.Cos(turn),e=(float)Math.Sin(turn);
                        var q=new Vector3((float)x+rest.x*c-rest.z*e,line[k,0].y+(on.y-line[k,0].y)*.25f+rest.y,(float)z+rest.x*e+rest.z*c);var m=In(shape.Normals[i]);m=new Vector3(m.x*c-m.z*e,m.y,m.x*e+m.z*c);
                        p+=(Out(q)-p)*(1-thumb);n=(n+(Out(m)-n)*(1-thumb)).normalized;
                    }
                }
                vertices[i]=wrist+d+(p-d)*Math.Min(1,mine*1.2f);normals[i]=n;
            }
        }
        // 1 when a turn about Across leads from Along to Palm.
        private double Sense=>Vector3.Dot(Vector3.Cross(Across,Along),Palm)<0?-1:1;
        private static Vector3 About(Vector3 v,Vector3 axis,double angle){float s=(float)Math.Sin(angle),c=(float)Math.Cos(angle);return v*c+Vector3.Cross(axis,v)*s+axis*(Vector3.Dot(axis,v)*(1-c));}
    }
}
