using System;
using System.Collections.Generic;
using UnityEngine;
using Turn=VectorLab.Research.TownPeople.Turn;
using Bone=VectorLab.Research.TownPeople.Bone;

namespace VectorLab.Research
{
    // Keeps the arms of somebody out of their own body. How wide the body and the legs are and how thick
    // the arms comes from the skin of each person; the elbow makes room first, the hand only when it is inside itself.
    public sealed class ArmRoom
    {
        private const int Parts=TownPeople.Bones,Trunk=4,Slices=24;
        // How deep a sleeve may press into a shirt, m.
        public const float Soft=.012f;
        private readonly TownPeople.Person who;
        // Half width, middle and half depth of the body by height, as it was made.
        private readonly float[] wide=new float[Slices],middle=new float[Slices],deep=new float[Slices];
        private readonly float low,step;
        private readonly float thigh,fore,upper,hand;
        private readonly Turn[] world=new Turn[Parts];
        private readonly Vector3[] at=new Vector3[Parts];
        private static readonly Dictionary<TownPeople.Person,ArmRoom> known=new Dictionary<TownPeople.Person,ArmRoom>();
        public static ArmRoom Of(TownPeople.Person p){if(!known.TryGetValue(p,out var r))known.Add(p,r=new ArmRoom(p));return r;}
        private ArmRoom(TownPeople.Person p)
        {
            who=p;var s=p.Shapes[0];var j=p.Joints;low=j[(int)Bone.LeftThigh].y-.06f;float high=j[(int)Bone.LeftUpperArm].y+.02f;step=(high-low)/(Slices-1);
            float Share(int i,Func<int,bool> of){float sum=0;for(int k=0;k<4;k++)if(of(s.Bones[i*4+k]))sum+=s.Shares[i*4+k]/255f;return sum;}
            var x=new List<float>[Slices];var z=new List<float>[Slices];for(int i=0;i<Slices;i++){x[i]=new List<float>();z[i]=new List<float>();}
            for(int i=0;i<s.Vertices.Length;i++)
            {
                var v=s.Vertices[i];if(Share(i,b=>b<Trunk||b==(int)Bone.LeftThigh||b==(int)Bone.RightThigh)<.8f)continue;int k=(int)Math.Round((v.y-low)/step);
                for(int n=Math.Max(0,k-1);n<=Math.Min(Slices-1,k+1);n++){x[n].Add(Math.Abs(v.x));z[n].Add(v.z);}
            }
            for(int i=0;i<Slices;i++)
            {
                if(x[i].Count<6){if(i>0){wide[i]=wide[i-1];middle[i]=middle[i-1];deep[i]=deep[i-1];}else{wide[i]=.15f;deep[i]=.1f;}continue;}
                x[i].Sort();z[i].Sort();float front=z[i][(int)((z[i].Count-1)*.98f)],back=z[i][(int)((z[i].Count-1)*.02f)];wide[i]=x[i][(int)((x[i].Count-1)*.97f)];middle[i]=(front+back)*.5f;deep[i]=(front-back)*.5f;
            }
            // How far the skin is from the bone, in the middle of it.
            float Thick(Bone from,Bone to,float a,float b)
            {
                Vector3 o=j[(int)from],w=j[(int)to]-o;float l=w.magnitude;w=w/l;var far=new List<float>();
                for(int i=0;i<s.Vertices.Length;i++){if(Share(i,k=>k==(int)from)<.6f)continue;var d=s.Vertices[i]-o;float t=Vector3.Dot(d,w)/l;if(t>a&&t<b)far.Add((d-w*(t*l)).magnitude);}
                if(far.Count<5)return .045f;far.Sort();return far[far.Count/2];
            }
            thigh=Thick(Bone.LeftThigh,Bone.LeftCalf,.3f,.7f);upper=Thick(Bone.RightUpperArm,Bone.RightForearm,.5f,.9f);fore=Thick(Bone.RightForearm,Bone.RightHand,.3f,.9f);hand=.022f;
        }
        private void Lay(Turn[] local,Vector3 pelvis)
        {
            for(int i=0;i<Parts;i++){int up=TownPeople.Parent[i];if(i==0){world[0]=local[0];at[0]=pelvis;}else{world[i]=world[up]*local[i];at[i]=at[up]+world[up]*(who.Joints[i]-who.Joints[up]);}}
        }
        // Asked for hundreds of times in every picture: nothing is put on the heap for it.
        private static readonly int[] Thighs={(int)Bone.LeftThigh,(int)Bone.RightThigh};
        private static readonly float[] UpperPlaces={.8f,1f},ForePlaces={.33f,.66f};
        // The way out for a place with that much round it, none when it is free.
        private Vector3 Out(Vector3 p,float round,int side)
        {
            var most=Vector3.zero;float worst=0;round-=Soft;
            for(int b=0;b<Trunk;b++)
            {
                var q=world[b].Back*(p-at[b])+who.Joints[b];float from=b==0?low:who.Joints[b].y,to=b==Trunk-1?low+step*(Slices-1):who.Joints[b+1].y;if(q.y<from-.02f||q.y>to+.02f)continue;
                float f=Math.Max(0,Math.Min(Slices-1.001f,(q.y-low)/step));int k=(int)f;f-=k;float a=wide[k]+(wide[k+1]-wide[k])*f+round,m=middle[k]+(middle[k+1]-middle[k])*f,d=deep[k]+(deep[k+1]-deep[k])*f+round,x=q.x,z=q.z-m;
                // Never out through the other side.
                if(x*side<a*.12f)x=x*side<-a*.35f?x:a*.12f*side;float s=(float)Math.Sqrt(x*x/(a*a)+z*z/(d*d));if(s>=1)continue;
                var g=new Vector3(x/(a*a),0,z/(d*d));float l=g.magnitude,deepIn=Math.Min(.16f,(1-s)*s/Math.Max(1e-4f,l));if(deepIn<=worst)continue;worst=deepIn;most=world[b]*(g*(deepIn/l));
            }
            foreach(int b in Thighs)
            {
                Vector3 o=at[b],w=at[b+1]-o;float l=w.magnitude;w=w/l;var d=p-o;float t=Vector3.Dot(d,w);if(t<.05f||t>l+.03f)continue;d=d-w*t;float far=d.magnitude,room=thigh+round;if(far>=room||far<1e-4f||room-far<=worst)continue;worst=room-far;most=d*(worst/far);
            }
            return most;
        }
        // How deep the arms are in the body, m, at the worst place.
        public float Inside(Turn[] local,Vector3 pelvis,out bool left)
        {
            Lay(local,pelvis);float worst=0;left=false;
            foreach(int side in new[]{-1,1})
            {
                int a=(int)(side<0?Bone.LeftUpperArm:Bone.RightUpperArm);Vector3 s=at[a],e=at[a+1],w=at[a+2],tip=Tip(a);
                foreach(var (p,r) in new[]{(s+(e-s)*.8f,upper),(e,upper),(e+(w-e)*.33f,fore),(e+(w-e)*.66f,fore),(w,fore),(tip,hand)}){float d=Out(p,r,side).magnitude;if(d>worst){worst=d;left=side<0;}}
            }
            return worst;
        }
        // The middle of the hand.
        private Vector3 Tip(int upperArm){int h=upperArm+2;return at[h]+world[h]*((who.Joints[h]-who.Joints[h-1]).normalized*.085f);}
        // Moves the arms out of the body, the elbow first.
        public void Keep(Turn[] local,Vector3 pelvis,bool leftArm=true,bool rightArm=true)
        {
            Lay(local,pelvis);if(leftArm)Free(local,-1);if(rightArm)Free(local,1);
        }
        private void Free(Turn[] local,int side)
        {
            int a=(int)(side<0?Bone.LeftUpperArm:Bone.RightUpperArm),b=a+1,c=a+2;Vector3 s=at[a],e0=at[b],w0=at[c],tip=Tip(a)-w0,e=e0,w=w0;float l1=(e0-s).magnitude,l2=(w0-e0).magnitude;bool moved=false;
            for(int pass=0;pass<10;pass++)
            {
                Vector3 elbow=Vector3.zero,wrist=Vector3.zero;
                foreach(float t in UpperPlaces)elbow+=Out(s+(e-s)*t,upper,side)*(t<1?.7f:.7f);
                foreach(float t in ForePlaces){var d=Out(e+(w-e)*t,fore,side);elbow+=d*(1-t);wrist+=d*(t*.7f);}
                var at_=Out(w,fore,side);var end=Out(w+tip,hand,side);wrist+=at_.sqrMagnitude>end.sqrMagnitude?at_:end;
                if(elbow.sqrMagnitude+wrist.sqrMagnitude<1e-7f)break;moved=true;w+=wrist*.8f;e+=elbow*.9f;
                // Back to the lengths of the bones: the elbow on its circle round the line from the shoulder to the hand.
                var way=w-s;float far=way.magnitude;if(far<1e-4f)break;way=way/far;float r=Math.Max(Math.Abs(l1-l2)+.05f,Math.Min((l1+l2)*.995f,far));w=s+way*r;float along=(l1*l1+r*r-l2*l2)/(2*r),aside=(float)Math.Sqrt(Math.Max(0,l1*l1-along*along));
                var pole=e-s;pole=pole-way*Vector3.Dot(pole,way);if(pole.sqrMagnitude<1e-6f){pole=e0-s;pole=pole-way*Vector3.Dot(pole,way);}if(pole.sqrMagnitude<1e-8f)break;e=s+way*along+pole.normalized*aside;
            }
            if(!moved)return;
            var hold=world[c];world[a]=FootPose.Between(e0-s,e-s)*world[a];var bend=FootPose.Between(w0-e0,w-e);world[b]=bend*world[b];
            local[a]=world[a-1].Back*world[a];local[b]=world[a].Back*world[b];local[c]=world[b].Back*hold;at[b]=e;at[c]=w;
        }
    }
}
