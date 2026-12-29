using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Figures of stone and bronze, kneaded from soft lumps that run into each other: the beasts before the gate of the palace, those on its
    // roofs, and the two statues of the square. The skin round them is found once and kept.
    public sealed class SpatialCitySculpture
    {
        public sealed class Skin{public Vector3[] Vertices,Normals;public int[] Triangles;}
        // Limb: from A to B, thinner or thicker. Ball: Size are its three radii. Block: Size are half its sides, Ra how round the edges are.
        private enum Sort { Limb, Ball, Block }
        private struct Lump{public Sort Sort;public Vector3 A,B,Size;public float Ra,Rb,Blend;public bool Cut;}
        private readonly List<Lump> lumps=new List<Lump>();
        private Func<Vector3,float> grain;
        private static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        private void Limb(Vector3 a,Vector3 b,float ra,float rb,float blend=.05f)=>lumps.Add(new Lump{Sort=Sort.Limb,A=a,B=b,Ra=ra,Rb=rb,Blend=blend});
        private void Ball(Vector3 at,Vector3 radii,float blend=.05f)=>lumps.Add(new Lump{Sort=Sort.Ball,A=at,Size=radii,Blend=blend});
        private void Ball(Vector3 at,float r,float blend=.05f)=>Ball(at,V(r,r,r),blend);
        private void Block(Vector3 at,Vector3 half,float round,float blend=.02f)=>lumps.Add(new Lump{Sort=Sort.Block,A=at,Size=half,Ra=round,Blend=blend});
        private void Away(Vector3 at,Vector3 half,float round,float blend=.02f)=>lumps.Add(new Lump{Sort=Sort.Block,A=at,Size=half,Ra=round,Blend=blend,Cut=true});
        private static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
        private static float Root(float v)=>(float)Math.Sqrt(v);
        private static float From(in Lump l,Vector3 p)
        {
            var d=p-l.A;switch(l.Sort)
            {
                case Sort.Limb:{var way=l.B-l.A;float t=Math.Max(0,Math.Min(1,Dot(d,way)/Math.Max(1e-9f,Dot(way,way))));var q=d-way*t;return Root(Dot(q,q))-(l.Ra+(l.Rb-l.Ra)*t);}
                case Sort.Ball:{var a=V(d.x/l.Size.x,d.y/l.Size.y,d.z/l.Size.z);var b=V(a.x/l.Size.x,a.y/l.Size.y,a.z/l.Size.z);float k=Root(Dot(a,a)),m=Root(Dot(b,b));return m<1e-6f?-Math.Min(l.Size.x,Math.Min(l.Size.y,l.Size.z)):k*(k-1)/m;}
                default:{var q=V(Math.Abs(d.x)-l.Size.x+l.Ra,Math.Abs(d.y)-l.Size.y+l.Ra,Math.Abs(d.z)-l.Size.z+l.Ra);var o=V(Math.Max(q.x,0),Math.Max(q.y,0),Math.Max(q.z,0));return Root(Dot(o,o))+Math.Min(Math.Max(q.x,Math.Max(q.y,q.z)),0)-l.Ra;}
            }
        }
        // Metres to the skin, less than nothing inside.
        private float At(Vector3 p)
        {
            float d=9;foreach(var l in lumps)
            {
                float e=From(l,p);if(l.Cut)e=-e;float h=Math.Max(0,l.Blend-Math.Abs(d-e))/l.Blend;if(l.Cut)d=Math.Max(d,e)+h*h*l.Blend*.25f;else d=Math.Min(d,e)-h*h*l.Blend*.25f;
            }
            return grain!=null&&Math.Abs(d)<.1f?d+grain(p):d;
        }
        // The skin on a net of cubes: one corner in every cube through which it goes, moved to where the skin is.
        private Skin Cast(Vector3 lo,Vector3 hi,float step)
        {
            int nx=(int)((hi.x-lo.x)/step)+2,ny=(int)((hi.y-lo.y)/step)+2,nz=(int)((hi.z-lo.z)/step)+2;var d=new float[nx*ny*nz];Vector3 P(int i,int j,int k)=>V(lo.x+i*step,lo.y+j*step,lo.z+k*step);int At_(int i,int j,int k)=>i+nx*(j+ny*k);
            // Whole blocks far from the skin need no closer look.
            const int block=6;float wide=block*step*.95f;for(int c=0;c<nz;c+=block)for(int b=0;b<ny;b+=block)for(int a=0;a<nx;a+=block)
            {
                float middle=At(P(a,b,c)+V(1,1,1)*(block*step*.5f));bool far=Math.Abs(middle)>wide*1.7f+.05f;
                for(int k=c;k<Math.Min(nz,c+block);k++)for(int j=b;j<Math.Min(ny,b+block);j++)for(int i=a;i<Math.Min(nx,a+block);i++)d[At_(i,j,k)]=far?middle:At(P(i,j,k));
            }
            var corner=new int[d.Length];var v=new List<Vector3>();var n=new List<Vector3>();var t=new List<int>();
            for(int k=0;k<nz-1;k++)for(int j=0;j<ny-1;j++)for(int i=0;i<nx-1;i++)
            {
                corner[At_(i,j,k)]=-1;int inside=0;for(int q=0;q<8;q++)if(d[At_(i+(q&1),j+(q>>1&1),k+(q>>2))]<0)inside++;if(inside==0||inside==8)continue;
                var sum=V(0,0,0);int cuts=0;for(int q=0;q<8;q++)for(int axis=0;axis<3;axis++)
                {
                    if((q>>axis&1)!=0)continue;int r=q|1<<axis;float a=d[At_(i+(q&1),j+(q>>1&1),k+(q>>2))],b=d[At_(i+(r&1),j+(r>>1&1),k+(r>>2))];if(a<0==b<0)continue;float s=a/(a-b);
                    sum+=V((q&1)+(axis==0?s:0),(q>>1&1)+(axis==1?s:0),(q>>2)+(axis==2?s:0));cuts++;
                }
                var p=P(i,j,k)+sum*(step/cuts);const float e=.004f;var g=V(At(p+V(e,0,0))-At(p-V(e,0,0)),At(p+V(0,e,0))-At(p-V(0,e,0)),At(p+V(0,0,e))-At(p-V(0,0,e)));
                corner[At_(i,j,k)]=v.Count;v.Add(p);n.Add(g.normalized);
            }
            for(int k=1;k<nz-1;k++)for(int j=1;j<ny-1;j++)for(int i=1;i<nx-1;i++)for(int axis=0;axis<3;axis++)
            {
                float a=d[At_(i,j,k)],b=d[axis==0?At_(i+1,j,k):axis==1?At_(i,j+1,k):At_(i,j,k+1)];if(a<0==b<0)continue;
                int p=corner[At_(i,j,k)],q=axis==0?corner[At_(i,j-1,k)]:axis==1?corner[At_(i,j,k-1)]:corner[At_(i-1,j,k)],r=axis==0?corner[At_(i,j-1,k-1)]:axis==1?corner[At_(i-1,j,k-1)]:corner[At_(i-1,j-1,k)],s=axis==0?corner[At_(i,j,k-1)]:axis==1?corner[At_(i-1,j,k)]:corner[At_(i,j-1,k)];
                if(p<0||q<0||r<0||s<0)continue;void Add(int x,int y,int z){if(Vector3.Dot(Vector3.Cross(v[y]-v[x],v[z]-v[x]),n[x]+n[y]+n[z])<0)(y,z)=(z,y);t.Add(x);t.Add(y);t.Add(z);}Add(p,q,r);Add(p,r,s);
            }
            // In a sharp crease the slope at a corner may lean away from a face beside it: there the face has a corner of its own.
            for(int c=0;c<t.Count;c+=3){var face=Vector3.Cross(v[t[c+1]]-v[t[c]],v[t[c+2]]-v[t[c]]);for(int q=c;q<c+3;q++)if(Vector3.Dot(face,n[t[q]])<0){v.Add(v[t[q]]);n.Add(face.normalized);t[q]=v.Count-1;}}
            return new Skin{Vertices=v.ToArray(),Normals=n.ToArray(),Triangles=t.ToArray()};
        }
        private static Skin haetae,king,admiral,beast,ridge,dragon;
        // All of them look to -z and stand on y = 0.
        // A beast that eats fire: it sits, broad and curly, its eyes wide open. 2.3 m high.
        public static Skin Haetae{get{if(haetae!=null)return haetae;var s=new SpatialCitySculpture();
            s.Limb(V(0,.62f,.42f),V(0,1.16f,-.22f),.47f,.42f,.12f);s.Ball(V(0,.95f,-.40f),V(.40f,.46f,.28f),.10f);s.Limb(V(0,1.2f,-.22f),V(0,1.62f,-.38f),.41f,.44f,.10f);
            foreach(float e in new[]{-1f,1f})
            {
                s.Ball(V(e*.40f,.44f,.38f),V(.29f,.44f,.46f),.05f);s.Limb(V(e*.46f,.13f,.30f),V(e*.47f,.12f,-.16f),.16f,.14f,.05f);s.Limb(V(e*.31f,1.02f,-.36f),V(e*.31f,.16f,-.52f),.20f,.155f,.05f);s.Ball(V(e*.31f,.13f,-.68f),V(.20f,.14f,.22f),.04f);
                for(int k=-1;k<2;k++){s.Ball(V(e*.31f+k*.115f,.10f,-.87f),V(.062f,.09f,.09f),.015f);s.Ball(V(e*.47f+k*.10f,.09f,-.31f),V(.055f,.08f,.08f),.015f);}
                s.Ball(V(e*.50f,1.92f,-.44f),V(.10f,.19f,.14f),.03f);s.Ball(V(e*.20f,2.06f,-.91f),V(.19f,.085f,.13f),.03f);s.Ball(V(e*.19f,1.92f,-.93f),V(.118f,.118f,.12f),.012f);s.Ball(V(e*.20f,1.92f,-1.03f),V(.045f,.045f,.04f),.006f);
                s.Ball(V(e*.24f,1.66f,-1.02f),V(.17f,.13f,.17f),.05f);s.Ball(V(e*.30f,1.48f,-.86f),V(.14f,.12f,.16f),.03f);
                // Curls down the sides of the neck.
                for(int row=0;row<4;row++)for(int k=0;k<4;k++)s.Ball(V(e*(.44f+.03f*row),1.98f-row*.20f,-.36f+k*.17f-row*.02f),.105f,.014f);
            }
            s.Ball(V(0,1.86f,-.50f),V(.51f,.46f,.50f),.08f);s.Ball(V(0,1.68f,-.92f),V(.36f,.22f,.28f),.07f);s.Ball(V(0,1.82f,-1.17f),V(.18f,.10f,.10f),.03f);foreach(float e in new[]{-1f,1f})s.Ball(V(e*.11f,1.79f,-1.19f),V(.075f,.065f,.075f),.02f);
            s.Ball(V(0,1.42f,-.86f),V(.30f,.11f,.27f),.04f);s.Away(V(0,1.545f,-1.10f),V(.27f,.040f,.20f),.03f,.03f);for(int k=-3;k<4;k++)s.Block(V(k*.072f,1.555f,-1.10f+Math.Abs(k)*.022f),V(.030f,.045f,.022f),.010f,.006f);
            for(int row=0;row<4;row++)for(int k=-2;k<3;k++)s.Ball(V(k*.18f,2.24f-row*.20f-Math.Abs(k)*.045f,-.34f+row*.12f+Math.Abs(k)*.01f),.115f,.014f);s.Ball(V(0,2.30f,-.62f),V(.09f,.11f,.09f),.03f);
            // A bell on a band round the neck, and the tail that curls up on its back.
            for(int k=0;k<14;k++){double a=Math.PI*(k/13.0)-Math.PI;s.Ball(V((float)Math.Cos(a)*.47f,1.24f+.05f*(float)Math.Sin(a),-.36f+(float)Math.Sin(a)*.40f),.055f,.01f);}s.Ball(V(0,1.10f,-.80f),.115f,.012f);
            for(int k=0;k<9;k++){double a=k*.62;s.Ball(V((float)Math.Sin(a)*.16f,.42f+k*.085f,.86f-.012f*k),.15f-.008f*k,.025f);}
            s.grain=p=>p.y>.35f&&p.y<1.25f&&p.z>-.42f?-.011f*(float)Math.Abs(Math.Sin(p.y*19)*Math.Cos((p.x+p.z)*15)):0;return haetae=s.Cast(V(-.85f,-.02f,-1.45f),V(.85f,2.55f,1.15f),.040f);}}
        // Sejong on his throne, a book in one hand, the other held out. 1.9 high; drawn larger.
        public static Skin King{get{if(king!=null)return king;var s=new SpatialCitySculpture();
            s.Block(V(0,.27f,.14f),V(.46f,.27f,.40f),.03f);s.Block(V(0,.94f,.46f),V(.40f,.66f,.05f),.03f,.02f);s.Ball(V(0,1.62f,.46f),V(.26f,.12f,.05f),.05f);foreach(float e in new[]{-1f,1f}){s.Limb(V(e*.42f,.54f,.46f),V(e*.42f,1.64f,.46f),.045f,.04f,.02f);s.Ball(V(e*.42f,1.70f,.46f),.06f,.02f);s.Limb(V(e*.47f,.80f,.42f),V(e*.47f,.80f,-.20f),.040f,.045f,.02f);s.Limb(V(e*.47f,.50f,-.18f),V(e*.47f,.80f,-.18f),.035f,.035f,.02f);}s.Block(V(0,.06f,-.56f),V(.44f,.06f,.30f),.02f);
            s.Ball(V(0,.62f,.02f),V(.40f,.24f,.34f),.08f);s.Limb(V(0,.70f,.10f),V(0,1.16f,.07f),.27f,.235f,.08f);s.Limb(V(-.23f,1.19f,.06f),V(.23f,1.19f,.06f),.125f,.125f,.07f);
            foreach(float e in new[]{-1f,1f}){s.Limb(V(e*.18f,.66f,.05f),V(e*.23f,.63f,-.44f),.175f,.155f,.06f);s.Limb(V(e*.23f,.63f,-.46f),V(e*.24f,.24f,-.50f),.155f,.185f,.05f);s.Limb(V(e*.18f,.16f,-.55f),V(e*.20f,.155f,-.80f),.070f,.058f,.02f);}
            s.Block(V(0,.36f,-.48f),V(.26f,.20f,.10f),.08f,.08f);
            // Wide sleeves that hang from the wrists.
            s.Limb(V(.31f,1.16f,.06f),V(.43f,.86f,-.06f),.125f,.135f,.05f);s.Limb(V(.43f,.86f,-.06f),V(.25f,.86f,-.40f),.130f,.095f,.05f);s.Ball(V(.33f,.74f,-.26f),V(.10f,.20f,.19f),.05f);s.Ball(V(.21f,.88f,-.50f),V(.055f,.045f,.075f),.02f);s.Block(V(.17f,.94f,-.52f),V(.15f,.018f,.11f),.008f,.006f);s.Block(V(.17f,.965f,-.52f),V(.135f,.014f,.10f),.008f,.004f);
            s.Limb(V(-.31f,1.16f,.06f),V(-.46f,.90f,-.10f),.125f,.13f,.05f);s.Limb(V(-.46f,.90f,-.10f),V(-.38f,1.05f,-.44f),.125f,.095f,.05f);s.Ball(V(-.43f,.84f,-.28f),V(.10f,.21f,.17f),.05f);s.Ball(V(-.37f,1.10f,-.53f),V(.050f,.032f,.080f),.02f);for(int k=0;k<4;k++)s.Limb(V(-.405f+k*.024f,1.105f,-.58f),V(-.415f+k*.030f,1.125f,-.665f),.014f,.010f,.006f);
            s.Ball(V(0,1.00f,-.165f),V(.105f,.105f,.035f),.012f);for(int k=0;k<22;k++){double a=k*Math.PI/11;s.Ball(V((float)Math.Cos(a)*.275f,.83f,.09f+(float)Math.Sin(a)*.265f),V(.040f,.030f,.040f),.012f);}
            s.Limb(V(0,1.24f,.05f),V(0,1.40f,.01f),.085f,.070f,.03f);Head(s,1.51f,-.01f);
            // The cap with its two wings, folds in the robe.
            s.Limb(V(0,1.585f,.01f),V(0,1.635f,.01f),.122f,.118f,.01f);s.Ball(V(0,1.665f,.0f),V(.106f,.070f,.106f),.012f);s.Ball(V(0,1.735f,.055f),V(.095f,.105f,.058f),.02f);foreach(float e in new[]{-1f,1f})s.Limb(V(e*.045f,1.70f,.115f),V(e*.062f,1.90f,.13f),.034f,.016f,.01f);
            s.grain=p=>p.y<1.15f&&p.y>.12f&&p.z<.36f?.007f*(float)Math.Sin(p.x*38+Math.Sin(p.y*7)*1.6):0;return king=s.Cast(V(-.66f,-.02f,-1.0f),V(.66f,2.02f,.66f),.026f);}}
        private static void Head(SpatialCitySculpture s,float y,float z)
        {
            s.Ball(V(0,y,z),V(.098f,.130f,.115f),.03f);s.Ball(V(0,y-.075f,z-.035f),V(.074f,.060f,.075f),.03f);s.Ball(V(0,y-.012f,z-.122f),V(.017f,.034f,.022f),.015f);s.Ball(V(0,y+.034f,z-.098f),V(.070f,.014f,.022f),.02f);
            foreach(float e in new[]{-1f,1f}){s.Ball(V(e*.099f,y-.012f,z+.008f),V(.014f,.036f,.022f),.01f);s.Ball(V(e*.036f,y+.010f,z-.101f),V(.016f,.009f,.010f),.006f);s.Limb(V(e*.008f,y-.050f,z-.122f),V(e*.052f,y-.070f,z-.095f),.011f,.006f,.01f);}
            s.Limb(V(0,y-.085f,z-.105f),V(0,y-.235f,z-.125f),.040f,.012f,.03f);
        }
        // Admiral Yi in his armour, the long sword before him. 2.05 high; drawn larger.
        public static Skin Admiral{get{if(admiral!=null)return admiral;var s=new SpatialCitySculpture();
            s.Block(V(0,.03f,-.02f),V(.34f,.03f,.30f),.01f);foreach(float e in new[]{-1f,1f}){s.Limb(V(e*.12f,.9f,0),V(e*.15f,.20f,0),.11f,.085f,.03f);s.Limb(V(e*.15f,.14f,.05f),V(e*.17f,.125f,-.19f),.080f,.062f,.03f);}
            s.Limb(V(0,1.02f,0),V(0,.50f,.015f),.215f,.315f,.04f);s.Away(V(0,.10f,0),V(.6f,.18f,.6f),.01f,.02f);foreach(float e in new[]{-1f,1f}){s.Limb(V(e*.15f,.36f,0),V(e*.15f,.12f,0),.088f,.080f,.02f);s.Limb(V(e*.15f,.14f,.05f),V(e*.17f,.125f,-.19f),.080f,.062f,.03f);}s.Block(V(0,.03f,-.02f),V(.34f,.03f,.30f),.01f);s.Away(V(0,.52f,-.33f),V(.012f,.22f,.10f),.005f,.02f);
            s.Limb(V(0,1.08f,0),V(0,1.42f,0),.205f,.225f,.06f);s.Limb(V(-.21f,1.46f,0),V(.21f,1.46f,0),.105f,.105f,.05f);foreach(float e in new[]{-1f,1f})s.Ball(V(e*.305f,1.475f,0),V(.125f,.085f,.135f),.02f);
            for(int k=0;k<24;k++){double a=k*Math.PI/12;s.Ball(V((float)Math.Cos(a)*.222f,1.055f,(float)Math.Sin(a)*.215f),V(.036f,.034f,.036f),.010f);}s.Ball(V(0,1.055f,-.225f),V(.055f,.050f,.025f),.008f);
            s.Limb(V(.31f,1.43f,0),V(.435f,1.17f,.06f),.088f,.080f,.03f);s.Limb(V(.435f,1.17f,.06f),V(.245f,1.06f,-.14f),.076f,.058f,.03f);s.Ball(V(.22f,1.06f,-.175f),V(.055f,.045f,.050f),.02f);
            s.Limb(V(-.31f,1.43f,0),V(-.415f,1.18f,-.06f),.088f,.078f,.03f);s.Limb(V(-.415f,1.18f,-.06f),V(-.335f,1.05f,-.27f),.074f,.056f,.03f);s.Ball(V(-.325f,1.045f,-.315f),V(.052f,.058f,.050f),.02f);s.Limb(V(-.325f,1.34f,-.325f),V(-.335f,1.00f,-.325f),.021f,.021f,.006f);s.Ball(V(-.325f,1.13f,-.325f),V(.062f,.012f,.062f),.004f);s.Limb(V(-.33f,1.10f,-.325f),V(-.355f,.075f,-.345f),.028f,.022f,.006f);
            s.Limb(V(0,1.50f,.02f),V(0,1.61f,.02f),.125f,.105f,.03f);Head(s,1.70f,-.01f);foreach(float e in new[]{-1f,1f})s.Ball(V(e*.112f,1.645f,.02f),V(.026f,.105f,.080f),.012f);
            s.Ball(V(0,1.785f,.005f),V(.128f,.125f,.132f),.01f);s.Ball(V(0,1.765f,-.025f),V(.160f,.016f,.172f),.008f);s.Limb(V(0,1.89f,0),V(0,2.07f,0),.024f,.008f,.012f);s.Ball(V(0,1.93f,0),V(.045f,.018f,.045f),.008f);for(int k=0;k<5;k++)s.Ball(V(0,1.955f-.012f*k,.03f+.022f*k),.020f,.01f);
            // Plates of the armour in rows.
            s.grain=p=>p.y>.32f&&p.y<1.42f&&Math.Abs(p.x)<.36f&&p.z>-.26f?-.006f*(float)Math.Abs(Math.Sin(p.y*52)*Math.Cos(Math.Atan2(p.z,p.x)*13)):0;return admiral=s.Cast(V(-.56f,-.02f,-.46f),V(.56f,2.12f,.42f),.024f);}}
        // One of those that sit in a row on the hips of a roof, .5 high.
        public static Skin Beast{get{if(beast!=null)return beast;var s=new SpatialCitySculpture();s.Limb(V(0,.12f,.05f),V(0,.28f,-.01f),.095f,.075f,.04f);s.Ball(V(0,.39f,-.03f),V(.072f,.080f,.080f),.02f);s.Ball(V(0,.37f,-.115f),V(.038f,.030f,.040f),.02f);foreach(float e in new[]{-1f,1f}){s.Limb(V(e*.07f,.26f,-.03f),V(e*.075f,.04f,-.12f),.032f,.028f,.02f);s.Ball(V(e*.09f,.06f,.03f),V(.05f,.07f,.09f),.02f);s.Ball(V(e*.05f,.47f,.0f),V(.018f,.035f,.02f),.01f);}
            return beast=s.Cast(V(-.18f,-.03f,-.21f),V(.18f,.54f,.19f),.034f);}}
        // The end of a great ridge: a beak that bites into it, a tail that curls up. 1.5 high, flat in x; it looks to -z.
        public static Skin Ridge{get{if(ridge!=null)return ridge;var s=new SpatialCitySculpture();s.Block(V(0,.35f,.05f),V(.20f,.38f,.32f),.10f,.06f);s.Limb(V(0,.70f,.16f),V(0,1.12f,.26f),.24f,.17f,.10f);s.Limb(V(0,1.12f,.26f),V(0,1.34f,.02f),.17f,.12f,.06f);s.Limb(V(0,1.34f,.02f),V(0,1.16f,-.10f),.11f,.05f,.04f);s.Limb(V(0,.52f,-.22f),V(0,.38f,-.52f),.17f,.06f,.05f);s.Limb(V(0,.16f,-.20f),V(0,.12f,-.42f),.13f,.07f,.04f);
            foreach(float e in new[]{-1f,1f}){s.Ball(V(e*.20f,.62f,-.10f),V(.06f,.085f,.085f),.012f);s.Limb(V(e*.19f,.80f,.02f),V(e*.21f,.74f,-.24f),.045f,.025f,.02f);for(int k=0;k<4;k++)s.Ball(V(e*.20f,.30f+k*.16f,.24f+.02f*k),.075f,.012f);}
            return ridge=s.Cast(V(-.34f,-.06f,-.66f),V(.34f,1.52f,.52f),.055f);}}
        // The head of a dragon where a hip ends, .55 high.
        public static Skin Dragon{get{if(dragon!=null)return dragon;var s=new SpatialCitySculpture();s.Limb(V(0,.14f,.22f),V(0,.24f,-.02f),.13f,.14f,.05f);s.Ball(V(0,.24f,-.18f),V(.11f,.085f,.15f),.04f);s.Ball(V(0,.12f,-.14f),V(.085f,.04f,.13f),.02f);foreach(float e in new[]{-1f,1f}){s.Ball(V(e*.085f,.33f,-.07f),.045f,.01f);s.Limb(V(e*.07f,.36f,.03f),V(e*.10f,.54f,.16f),.035f,.014f,.02f);}
            return dragon=s.Cast(V(-.22f,-.02f,-.36f),V(.22f,.60f,.38f),.040f);}}
    }
}
