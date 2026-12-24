using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // People of the town: one mesh over thirteen bones, dressed in different ways,
    // and the way they walk, stand, fall and get up. Faces +Z, soles at zero.
    public sealed class TownFigure
    {
        public enum Bone { Pelvis, Chest, Head, LeftArm, LeftHand, RightArm, RightHand, LeftThigh, LeftShin, LeftFoot, RightThigh, RightShin, RightFoot }
        public const int Bones=13,Looks=16,Colours=64;
        public static readonly int[] Parent={-1,0,1,1,3,1,5,0,7,8,0,10,11};
        public static readonly Vector3[] Joint=
        {
            new Vector3(0,.95f,0),new Vector3(0,1.12f,0),new Vector3(0,1.47f,0),
            new Vector3(-.185f,1.40f,0),new Vector3(-.21f,1.12f,0),new Vector3(.185f,1.40f,0),new Vector3(.21f,1.12f,0),
            new Vector3(-.09f,.91f,0),new Vector3(-.095f,.49f,0),new Vector3(-.1f,.08f,-.01f),new Vector3(.09f,.91f,0),new Vector3(.095f,.49f,0),new Vector3(.1f,.08f,-.01f)
        };
        public Vector3[] Vertices,Normals;
        // Colour number of every corner, two bones and the share of the first.
        public int[] Colour,BoneA,BoneB;
        public float[] ShareA;
        public int[] Triangles;
        public float Scale;

        // Skin, hair and cloth colours, sRGB.
        public static readonly (float R,float G,float B)[] Palette=Paints();
        private static (float,float,float)[] Paints()
        {
            var c=new (float,float,float)[Colours];
            var some=new[]{(.86f,.68f,.56f),(.80f,.60f,.47f),(.90f,.74f,.63f),(.70f,.50f,.38f),
                (.07f,.06f,.06f),(.16f,.10f,.07f),(.30f,.19f,.12f),(.62f,.61f,.60f),
                (.10f,.11f,.14f),(.16f,.20f,.30f),(.24f,.30f,.42f),(.36f,.34f,.31f),(.55f,.50f,.42f),(.20f,.20f,.21f),(.82f,.80f,.76f),(.05f,.05f,.06f),
                (.88f,.88f,.88f),(.62f,.12f,.13f),(.16f,.32f,.55f),(.20f,.38f,.28f),(.83f,.62f,.20f),(.46f,.24f,.36f),(.72f,.66f,.56f),(.32f,.34f,.38f),
                (.90f,.55f,.50f),(.42f,.52f,.62f),(.12f,.14f,.20f),(.60f,.38f,.22f),(.95f,.94f,.90f),(.35f,.10f,.12f),(.52f,.16f,.13f),(.97f,.97f,.97f)};
            for(int i=0;i<c.Length;i++)c[i]=some[i%some.Length];return c;
        }
        private readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
        private readonly List<int> colour=new List<int>(),a=new List<int>(),b=new List<int>(),tri=new List<int>();
        private readonly List<float> share=new List<float>();
        private int sides;

        private struct Ring{public Vector3 C;public float X,Z;public int A,B;public float S;public int Colour;}
        private static Ring R(float x,float y,float z,float rx,float rz,int a,int b,float s,int colour)=>new Ring{C=new Vector3(x,y,z),X=rx,Z=rz,A=a,B=b,S=s,Colour=colour};
        // A tube through rings, closed at both ends; slightly square across like bodies are.
        private void Loft(params Ring[] rings)
        {
            for(int k=0;k+1<rings.Length;k++)
            {
                // A new colour starts with its own corners, so that edges of clothes stay sharp.
                int first=v.Count;
                for(int e=0;e<2;e++)
                {
                    var r=rings[k+e];var before=rings[Math.Max(0,k+e-1)];var after=rings[Math.Min(rings.Length-1,k+e+1)];var axis=after.C-before.C;
                    for(int i=0;i<=sides;i++)
                    {
                        double t=2*Math.PI*i/sides;float c=(float)Math.Cos(t),s=(float)Math.Sin(t);float q=1/(float)Math.Pow(Math.Pow(Math.Abs(c),2.5)+Math.Pow(Math.Abs(s),2.5),1/2.5);
                        bool level=Math.Abs(axis.y)>=Math.Abs(axis.z);
                        var o=level?new Vector3(c*q*r.X,0,s*q*r.Z):new Vector3(c*q*r.X,s*q*r.Z,0);v.Add(r.C+o);
                        float grow=((after.X-before.X)+(after.Z-before.Z))*.5f/Math.Max(.01f,axis.magnitude);
                        var normal=level?new Vector3(c/Math.Max(.01f,r.X),0,s/Math.Max(.01f,r.Z)):new Vector3(c/Math.Max(.01f,r.X),s/Math.Max(.01f,r.Z),0);
                        n.Add((normal.normalized-axis.normalized*Math.Max(-3,Math.Min(3,grow))).normalized);
                        colour.Add(rings[k].Colour);a.Add(r.A);b.Add(r.B);share.Add(r.S);
                    }
                }
                for(int i=0;i<sides;i++)Quad(first+i,first+i+1,first+sides+2+i,first+sides+1+i);
            }
            Cap(rings[0],rings[1]);Cap(rings[rings.Length-1],rings[rings.Length-2]);
            void Cap(Ring r,Ring inner)
            {
                if(r.X<.012f)return;
                var way=(r.C-inner.C).normalized;int first=v.Count;bool level=Math.Abs(way.y)>=Math.Abs(way.z);
                v.Add(r.C);n.Add(way);
                for(int i=0;i<=sides;i++){double t=2*Math.PI*i/sides;float c=(float)Math.Cos(t),s=(float)Math.Sin(t);float q=1/(float)Math.Pow(Math.Pow(Math.Abs(c),2.5)+Math.Pow(Math.Abs(s),2.5),1/2.5);v.Add(r.C+(level?new Vector3(c*q*r.X,0,s*q*r.Z):new Vector3(c*q*r.X,s*q*r.Z,0)));n.Add(way);}
                for(int i=0;i<sides+2;i++){colour.Add(r.Colour);a.Add(r.A);b.Add(r.B);share.Add(r.S);}
                for(int i=0;i<sides;i++)Face(first,first+1+i,first+2+i);
            }
        }
        private void Face(int p,int q,int r)
        {
            var cross=Vector3.Cross(v[q]-v[p],v[r]-v[p]);if(cross.sqrMagnitude<1e-14f)return;
            tri.Add(p);if(Vector3.Dot(cross,n[p]+n[q]+n[r])>=0){tri.Add(q);tri.Add(r);}else{tri.Add(r);tri.Add(q);}
        }
        private void Quad(int p,int q,int r,int s){Face(p,q,r);Face(p,r,s);}
        private void Ball(Vector3 c,float x,float y,float z,int bone,int paint,int rows)
        {
            int first=v.Count;
            for(int j=0;j<=rows;j++)for(int i=0;i<=sides;i++)
            {
                double p=Math.PI*j/rows,t=2*Math.PI*i/sides;var d=new Vector3((float)(Math.Sin(p)*Math.Cos(t)),(float)Math.Cos(p),(float)(Math.Sin(p)*Math.Sin(t)));
                v.Add(c+new Vector3(d.x*x,d.y*y,d.z*z));n.Add(new Vector3(d.x/x,d.y/y,d.z/z).normalized);colour.Add(paint);a.Add(bone);b.Add(bone);share.Add(1);
            }
            for(int j=0;j<rows;j++)for(int i=0;i<sides;i++){int k=first+j*(sides+1)+i;Quad(k,k+1,k+sides+2,k+sides+1);}
        }

        // One of the ways people look; the coarse one is for those far away.
        public static TownFigure Create(int look,bool coarse)
        {
            var f=new TownFigure{sides=coarse?6:12};var dice=new System.Random(look*7919+3);
            int Pick(params int[] from)=>from[dice.Next(from.Length)];
            bool woman=look%2==1,child=look==6||look==13,old=look==9||look==4;f.Scale=(child?.74f:woman?.945f:1.01f)*(1+.05f*((float)dice.NextDouble()-.5f));
            int skin=Pick(0,0,1,2,2,3),hair=old?7:Pick(4,4,5,4,6),top=Pick(16,17,18,19,20,21,22,23,24,25),under=Pick(8,9,10,11,12,13),shoe=Pick(15,14,8,27);
            bool skirt=woman&&look%4==1,coat=!skirt&&look%3==0,shortSleeves=look%5==2,bag=look%4==2;float slim=woman?.90f:1,hip=woman?1.06f:.97f;
            const int P=0,C=1,H=2;
            // Trunk: coat, shirt or dress, with the trousers' waist below.
            var trunk=new List<Ring>();int cloth=coat?Pick(8,11,12,26,27):top;
            if(!coat)trunk.Add(R(0,.86f,0,.135f*hip,.10f,P,P,1,skirt?under:under));
            else{trunk.Add(R(0,.62f,0,.185f*hip,.135f,P,P,1,cloth));}
            trunk.Add(R(0,.93f,0,.158f*hip,.112f,P,P,1,coat?cloth:under));trunk.Add(R(0,.99f,0,.150f*hip,.108f,P,C,.8f,cloth));
            trunk.Add(R(0,1.09f,.004f,.136f*slim,.100f,P,C,.4f,cloth));trunk.Add(R(0,1.24f,.010f,.160f*slim,woman?.118f:.112f,C,C,1,cloth));
            trunk.Add(R(0,1.35f,.002f,.175f*slim,.106f,C,C,1,cloth));trunk.Add(R(0,1.42f,-.008f,.150f*slim,.080f,C,C,1,cloth));trunk.Add(R(0,1.462f,-.010f,.072f,.060f,C,C,1,cloth));
            f.Loft(trunk.ToArray());
            if(skirt)f.Loft(R(0,.50f,.01f,.215f,.17f,P,P,1,under),R(0,.62f,.008f,.205f,.16f,P,P,1,under),R(0,.74f,.005f,.19f,.145f,P,P,1,under),R(0,.94f,0,.162f,.116f,P,P,1,under));
            // Cloth below the hips goes with the leg on its side.
            for(int i=0;i<f.v.Count;i++)if(f.v[i].y<.8f)
            {f.b[i]=f.v[i].x<0?7:10;f.share[i]=1-Math.Min(1,(.8f-f.v[i].y)/.16f)*.85f*Math.Min(1,Math.Abs(f.v[i].x)/.06f*.5f+.5f);}
            f.Loft(R(0,1.44f,-.012f,.056f,.055f,C,C,1,skin),R(0,1.50f,-.004f,.050f,.052f,C,H,.5f,skin),R(0,1.56f,.004f,.050f,.054f,H,H,1,skin));
            // Head narrows towards the chin; hair covers its back and top.
            f.Loft(R(0,1.505f,.040f,.026f,.026f,H,H,1,skin),R(0,1.525f,.026f,.050f,.060f,H,H,1,skin),R(0,1.565f,.014f,.066f,.082f,H,H,1,skin),R(0,1.61f,.008f,.073f,.092f,H,H,1,skin),R(0,1.655f,.004f,.075f,.094f,H,H,1,skin),R(0,1.70f,-.002f,.066f,.083f,H,H,1,skin),R(0,1.728f,-.006f,.040f,.052f,H,H,1,skin));
            f.Loft(R(0,woman?1.40f:1.555f,-.052f,woman?.070f:.056f,.040f,woman?C:H,H,woman?.5f:1,hair),R(0,1.58f,-.040f,.078f,.066f,H,H,1,hair),R(0,1.65f,-.028f,.084f,.082f,H,H,1,hair),R(0,1.70f,-.008f,.080f,.094f,H,H,1,hair),R(0,1.735f,-.004f,.060f,.076f,H,H,1,hair),R(0,1.752f,-.006f,.026f,.034f,H,H,1,hair));
            if(!coarse)
            {
                f.Loft(R(0,1.60f,.095f,.011f,.010f,H,H,1,skin),R(0,1.585f,.106f,.013f,.012f,H,H,1,skin),R(0,1.577f,.098f,.012f,.008f,H,H,1,skin));
                foreach(int s in new[]{-1,1}){f.Ball(new Vector3(s*.029f,1.622f,.088f),.011f,.006f,.008f,H,4,4);f.Ball(new Vector3(s*.029f,1.640f,.090f),.016f,.0035f,.006f,H,hair==7?7:4,4);f.Ball(new Vector3(s*.074f,1.612f,-.002f),.010f,.020f,.014f,H,skin,4);}
                f.Ball(new Vector3(0,1.548f,.086f),.019f,.0045f,.008f,H,30,4);
            }
            foreach(int s in new[]{-1,1})
            {
                int up=s<0?3:5,low=up+1,thigh=s<0?7:10,shin=thigh+1,foot=thigh+2;int sleeve=shortSleeves&&!coat?skin:cloth,leg=skirt?skin:under;
                f.Loft(R(s*.150f*slim,1.425f,-.005f,.040f,.050f,C,up,.8f,cloth),R(s*.182f*slim,1.390f,-.004f,.045f,.053f,up,C,.7f,cloth),R(s*.200f*slim,1.29f,0,.045f,.052f,up,up,1,cloth),
                    R(s*.207f*slim,1.19f,0,.039f,.044f,up,up,1,sleeve),R(s*.212f*slim,1.12f,.002f,.036f,.040f,up,low,.5f,sleeve),R(s*.217f*slim,1.03f,.006f,.034f,.037f,low,low,1,sleeve),R(s*.222f*slim,.895f,.012f,.026f,.029f,low,low,1,sleeve));
                f.Loft(R(s*.222f*slim,.905f,.012f,.021f,.026f,low,low,1,skin),R(s*.225f*slim,.86f,.018f,.019f,.040f,low,low,1,skin),R(s*.224f*slim,.80f,.026f,.017f,.036f,low,low,1,skin),R(s*.220f*slim,.755f,.030f,.011f,.020f,low,low,1,skin));
                f.Loft(R(s*.075f,.93f,0,.078f*hip,.098f,P,thigh,.6f,leg),R(s*.088f,.84f,.002f,.082f*hip,.094f,thigh,P,.8f,leg),R(s*.092f,.68f,.004f,.068f,.080f,thigh,thigh,1,leg),R(s*.095f,.56f,.006f,.056f,.064f,thigh,thigh,1,leg),
                    R(s*.096f,.49f,.006f,.052f,.060f,thigh,shin,.5f,leg),R(s*.097f,.40f,-.006f,.050f,.060f,shin,shin,1,leg),R(s*.099f,.24f,-.010f,.045f,.052f,shin,shin,1,leg),R(s*.1f,.075f,-.010f,skirt?.034f:.048f,skirt?.040f:.054f,shin,shin,1,leg));
                f.Loft(R(s*.1f,.050f,-.075f,.026f,.034f,foot,foot,1,shoe),R(s*.1f,.055f,-.055f,.038f,.052f,foot,foot,1,shoe),R(s*.101f,.052f,.02f,.041f,.050f,foot,foot,1,shoe),R(s*.103f,.040f,.10f,.045f,.038f,foot,foot,1,shoe),R(s*.103f,.032f,.165f,.036f,.028f,foot,foot,1,shoe),R(s*.103f,.028f,.188f,.018f,.016f,foot,foot,1,shoe));
            }
            if(bag){int leather=Pick(8,27,29,18);f.Loft(R(0,1.06f,-.17f,.115f,.045f,C,C,1,leather),R(0,1.12f,-.18f,.135f,.066f,C,C,1,leather),R(0,1.30f,-.175f,.132f,.062f,C,C,1,leather),R(0,1.40f,-.155f,.095f,.035f,C,C,1,leather));}
            f.Vertices=f.v.ToArray();f.Normals=f.n.ToArray();f.Colour=f.colour.ToArray();f.BoneA=f.a.ToArray();f.BoneB=f.b.ToArray();f.ShareA=f.share.ToArray();f.Triangles=f.tri.ToArray();return f;
        }

        // Bend of every joint about the sideways axis, degrees, forwards positive for
        // limbs; the last two are how much the body sinks and leans.
        public static void Pose(double stride,double speed,double lying,double time,float[] bend,out float sink)
        {
            double phase=stride*2*Math.PI,go=Math.Min(1.25,speed/1.35),reach=24*go,sway=Math.Sin(time*1.1)*1.2*(1-Math.Min(1,go));
            for(int s=0;s<2;s++)
            {
                double p=phase+s*Math.PI,thigh=reach*Math.Sin(p)+3*go,swing=Math.Max(0,Math.Cos(p)),knee=4*go+58*go*swing*swing+Math.Max(0,Math.Sin(p))*4*go;
                int leg=s==0?7:10,arm=s==0?3:5;
                bend[leg]=(float)thigh;bend[leg+1]=(float)-knee;bend[leg+2]=(float)(-thigh+knee+go*(12*Math.Max(0,Math.Sin(p))-20*Math.Max(0,-Math.Sin(p)-.45)));
                bend[arm]=(float)(-reach*.85*Math.Sin(p)-2+sway);bend[arm+1]=(float)(10+14*go+8*go*Math.Max(0,-Math.Sin(p)));
            }
            bend[0]=(float)(-3*go);bend[1]=(float)(1.5*go+sway*.3);bend[2]=(float)(1*go);
            // Straight legs apart stand lower than legs together.
            sink=(float)(.86*(1-Math.Cos(reach*Math.PI/180*Math.Abs(Math.Sin(phase))))*.75);
            if(lying<=0)return;
            // On the ground: limbs fall where they like. Half way up: knees bent.
            float l=(float)lying,crouch=(float)Math.Sin(lying*Math.PI);
            for(int i=0;i<bend.Length;i++)bend[i]*=1-l;
            bend[3]+=35*l;bend[5]+=70*l;bend[4]+=30*l;bend[6]+=45*l;bend[7]+=12*l+62*crouch;bend[8]-=20*l+85*crouch;bend[10]+=28*l+50*crouch;bend[11]-=42*l+75*crouch;bend[1]-=14*crouch;
            sink+=.36f*crouch*(1-l);
        }
    }
}
