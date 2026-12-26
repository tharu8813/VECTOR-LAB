using System;
using UnityEngine;
using Turn=VectorLab.Research.TownPeople.Turn;
using Bone=VectorLab.Research.TownPeople.Bone;

namespace VectorLab.Research
{
    // Falling forward onto the hands, and getting up again: push up, on all fours, one
    // foot forward, out of the crouch. There is no recording of it in the library.
    // The toes of the right foot stay where they are, and whatever is lowest lies on
    // the ground, so nothing sinks in or floats.
    public sealed class PersonFall
    {
        // Share of the time; back, chest and head leaning forwards; then for the right and the left leg
        // thigh and shin (0 hangs down, forwards is positive) and the foot with its toes down;
        // upper arm forwards and out, forearm forwards and out; hands on the ground; face turned aside.
        private static readonly double[][] fall=
        {
            new double[]{0, 0,0,0, 0,0,0, 0,0,0, 0,0,0,0, 0,0},
            new double[]{.28, 13,24,-6, 26,-24,4, -6,-44,34, 46,24,74,8, 0,0},
            new double[]{.60, 44,40,6, 10,-62,48, -16,-74,62, 66,26,88,16, .25,0},
            new double[]{.82, 76,66,30, -62,-84,70, -52,-98,76, 48,48,84,30, .7,12},
            new double[]{1, 88,87,72, -88,-90,74, -83,-95,78, 26,76,88,20, 0,52}
        };
        private static readonly double[][] rise=
        {
            new double[]{0, 88,87,72, -88,-90,74, -83,-95,78, 26,76,88,20, 0,52},
            new double[]{.17, 87,72,46, -84,-90,72, -78,-94,76, -20,50,50,10, 1,14},
            new double[]{.38, 74,68,42, -14,-90,64, 16,-92,62, 20,14,20,4, 1,0},
            new double[]{.56, 60,58,34, 48,-62,44, 72,-34,16, 34,10,36,0, .35,0},
            new double[]{.76, 40,36,20, 42,-34,18, 54,-14,2, 24,10,34,0, 0,0},
            new double[]{.90, 15,13,6, 17,-13,6, 20,-24,10, 8,6,14,0, 0,0},
            new double[]{1, 0,0,0, 0,0,0, 0,0,0, 0,0,0,0, 0,0}
        };
        private const int Parts=TownPeople.Bones;
        private readonly Turn[] world=new Turn[Parts],lean=new Turn[Parts];
        private readonly Vector3[] at=new Vector3[Parts];

        // Smooth through the rows, still at both ends.
        private static double Row(double[][] rows,double t,int column)
        {
            int n=rows.Length;if(t<=0)return rows[0][column];if(t>=1)return rows[n-1][column];
            int i=0;while(t>rows[i+1][0])i++;
            // Never past a row that is higher or lower than both its neighbours.
            double Way(int k)
            {
                if(k==0||k==n-1)return 0;double a=(rows[k][column]-rows[k-1][column])/(rows[k][0]-rows[k-1][0]),b=(rows[k+1][column]-rows[k][column])/(rows[k+1][0]-rows[k][0]);
                return a*b<=0?0:2*a*b/(a+b);
            }
            double h=rows[i+1][0]-rows[i][0],s=(t-rows[i][0])/h,s2=s*s,s3=s2*s;
            return (2*s3-3*s2+1)*rows[i][column]+(s3-2*s2+s)*h*Way(i)+(3*s2-2*s3)*rows[i+1][column]+(s3-s2)*h*Way(i+1);
        }
        // Lying from 0, upright, to 1. Takes the turns of somebody standing, in the frame of the whole person, and lays them down.
        public void Lay(TownPeople.Person p,Turn[] turns,double lying,bool rising,out Vector3 pelvis)
        {
            var rows=rising?rise:fall;double t=rising?1-lying:lying;double K(int c)=>Row(rows,t,c);
            Turn Tilt(double forward)=>Turn.About(0,forward);
            void Put(Bone b,Turn q)=>lean[(int)b]=q;
            // How the toes stand on the ground upright; they start and end there.
            for(int i=0;i<Parts;i++)world[i]=turns[i]*p.Rest[i].Back;Reach(p,Vector3.zero);
            var toe=at[(int)Bone.RightToe];float floor=Math.Min(toe.y,at[(int)Bone.LeftToe].y),toes=Math.Min(p.Joints[(int)Bone.RightToe].y,p.Joints[(int)Bone.LeftToe].y);
            double back=K(1),chest=K(2),head=K(3);
            Put(Bone.Pelvis,Tilt(back));Put(Bone.Spine,Tilt(back+(chest-back)*.35));Put(Bone.Spine1,Tilt(back+(chest-back)*.7));Put(Bone.Spine2,Tilt(chest));
            Put(Bone.Neck,Tilt(chest+(head-chest)*.5)*Turn.About(1,K(15)*.4));Put(Bone.Head,Tilt(head)*Turn.About(1,K(15)));
            for(int side=-1;side<=1;side+=2)
            {
                int leg=side<0?7:4;Bone thigh=side<0?Bone.LeftThigh:Bone.RightThigh,blade=side<0?Bone.LeftClavicle:Bone.RightClavicle;double apart=side*(4+10*Math.Sin(Math.PI*Math.Min(1,Math.Max(0,back/110))));
                Put(thigh,Turn.About(2,apart*.6)*Tilt(-K(leg)));Put(thigh+1,Turn.About(2,apart*.35)*Tilt(-K(leg+1)));Put(thigh+2,Tilt(K(leg+2)));Put(thigh+3,Tilt(K(leg+2)*.8));
                Put(blade,Tilt(chest));Put(blade+1,Turn.About(2,side*K(11))*Tilt(-K(10)));Put(blade+2,Turn.About(2,side*K(13))*Tilt(-K(12)));Put(blade+3,lean[(int)blade+2]);
            }
            if(t<=0&&!rising||t>=1&&rising)for(int i=0;i<Parts;i++)lean[i]=Turn.None;
            for(int i=0;i<Parts;i++){turns[i]=lean[i]*turns[i];world[i]=turns[i]*p.Rest[i].Back;}
            pelvis=Set(p,toe,floor,toes);
            // The hands hold the ground beside the chest.
            float plant=(float)K(14);
            if(plant>.001f)for(int side=-1;side<=1;side+=2)
            {
                int a=(int)(side<0?Bone.LeftUpperArm:Bone.RightUpperArm),b=a+1,c=a+2;float size=p.Joints[0].y;
                var goal=new Vector3(side*.27f*size,.045f,toe.z+1.27f*size);goal=at[c]+(goal-at[c])*plant;
                var root=at[a];float l1=(at[b]-root).magnitude,l2=(at[c]-at[b]).magnitude;var way=goal-root;float far=way.magnitude;way=way/far;float r=Math.Max(Math.Abs(l1-l2)+.05f,Math.Min((l1+l2)*.985f,far));
                var pole=new Vector3(side*.8f,.35f,-1);pole=(pole-way*Vector3.Dot(pole,way)).normalized;var old=at[b]-root;old=old-way*Vector3.Dot(old,way);if(old.magnitude>1e-3f)pole=(pole*plant+old.normalized*(1-plant)).normalized;
                float along=(l1*l1+r*r-l2*l2)/(2*r),off=(float)Math.Sqrt(Math.Max(0,l1*l1-along*along));var bent=way*along+pole*off;var end=way*r;
                var one=FootPose.Between(at[b]-root,bent);var two=FootPose.Between(at[c]-at[b],end-bent);turns[a]=one*turns[a];turns[b]=two*turns[b];
                // Palm down, fingers ahead and a little outwards.
                var flat=Turn.About(1,side*12)*Turn.About(2,side*84)*Tilt(-86)*lean[c].Back*turns[c];turns[c]=Turn.Blend(two*turns[c],flat,plant);
            }
        }
        private void Reach(TownPeople.Person p,Vector3 pelvis)
        {for(int i=0;i<Parts;i++)at[i]=i==0?pelvis:at[TownPeople.Parent[i]]+world[TownPeople.Parent[i]]*(p.Joints[i]-p.Joints[TownPeople.Parent[i]]);}
        private Vector3 Set(TownPeople.Person p,Vector3 toe,float floor,float toes)
        {
            Reach(p,Vector3.zero);float high=-9;
            void Rest(Bone b,float thick)=>high=Math.Max(high,thick-at[(int)b].y);
            Rest(Bone.LeftToe,toes);Rest(Bone.RightToe,toes);Rest(Bone.LeftFoot,.055f);Rest(Bone.RightFoot,.055f);Rest(Bone.LeftCalf,.062f);Rest(Bone.RightCalf,.062f);
            Rest(Bone.Pelvis,.125f);Rest(Bone.Spine2,.14f);Rest(Bone.Head,.075f);Rest(Bone.LeftForearm,.05f);Rest(Bone.RightForearm,.05f);Rest(Bone.LeftHand,.035f);Rest(Bone.RightHand,.035f);
            var pelvis=new Vector3(p.Joints[0].x,high,p.Joints[0].z+toe.z-at[(int)Bone.RightToe].z);Reach(p,pelvis);return pelvis;
        }
    }
}
