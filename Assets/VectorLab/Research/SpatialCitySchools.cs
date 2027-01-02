using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The schools: each has a block of its own with a wall and a gate, a playground and a main building behind it, as in Korea. One walks
    // from the gate straight to the door. What else stands there differs: an annex, a gym, a canteen, a nursery school, a library.
    public static class SpatialCitySchools
    {
        public enum Extra { Annex, Gym, Canteen, Nursery, Library, Hall, Bridge, Track, Lawn, Playground, Court }
        // Along is measured from the left end of the ground for whoever comes in, Deep from the pavement at the gate.
        public sealed class Campus
        {
            public int Block;public SpatialCityVenues.Sort Sort;public int Side;
            // The ground behind the pavement.
            public float X0,X1,Z0,Z1;
            // The middle of the gate and of the door, and how deep the front of the main building lies.
            public float Gate,Front;
            // The wings beside the part one can walk into.
            public float WingLeft,WingRight;
            public Extra[] Extras;
            public float Wide=>Side<2?Z1-Z0:X1-X0;
            public float Deep=>Side<2?X1-X0:Z1-Z0;
            public Vector3 At(float along,float deep,float y=0)=>Side==2?new Vector3(X0+along,y,Z0+deep):Side==3?new Vector3(X1-along,y,Z1-deep):Side==0?new Vector3(X0+deep,y,Z1-along):new Vector3(X1-deep,y,Z0+along);
            public Vector3 Right=>Side==2?Vector3.right:Side==3?Vector3.left:Side==0?Vector3.back:Vector3.forward;
            public Vector3 Into=>MapBuilder.Normal(Side)*-1;
            public bool Has(Extra e)=>Array.IndexOf(Extras,e)>=0;
        }
        public const float GateHalf=3.6f;
        // One for every block that belongs to a school, in the order of the blocks.
        public static List<Campus> Lay()
        {
            var list=new List<Campus>();foreach(var b in SpatialCity.Blocks)
            {
                if(b.Use!=SpatialCity.District.School)continue;float walk=(float)b.Walk;var c=new Campus{Block=b.Id,Side=2,X0=(float)b.X0+walk,X1=(float)b.X1-walk,Z0=(float)b.Z0+walk,Z1=(float)b.Z1-walk};
                void Is(SpatialCityVenues.Sort sort,float gate,float back,float left,float right,params Extra[] extras){c.Sort=sort;c.Gate=gate;c.Front=c.Deep-back;c.WingLeft=left;c.WingRight=right;c.Extras=extras;}
                switch(SpatialCity.Seoul?b.I0:-1)
                {
                    case 8:Is(SpatialCityVenues.Sort.Middle,42,16.5f,14,17,Extra.Gym,Extra.Court);break;
                    case 22:Is(SpatialCityVenues.Sort.High,60,46,23,20,Extra.Annex,Extra.Gym,Extra.Canteen,Extra.Track,Extra.Court);break;
                    case 27 when b.J0<2:Is(SpatialCityVenues.Sort.University,97,20,24,24,Extra.Library,Extra.Annex,Extra.Hall,Extra.Canteen,Extra.Lawn);break;
                    case 27:Is(SpatialCityVenues.Sort.Middle,36,28,13,29,Extra.Annex,Extra.Bridge,Extra.Canteen,Extra.Track);break;
                    case 28:c.Side=0;Is(SpatialCityVenues.Sort.School,48,16.5f,0,22,Extra.Nursery,Extra.Playground);break;
                    default:Is(SpatialCityVenues.Sort.School,50,16.5f,23,23,Extra.Canteen,Extra.Playground);break;
                }
                list.Add(c);
            }
            return list;
        }
        public static Campus Of(int block){foreach(var c in Lay())if(c.Block==block)return c;return null;}
    }

    public static partial class SpatialCityScenery
    {
        // Boards with the name of a place that is no shop: which way they face, their plane, middle, height and width.
        private static readonly List<(int Side,float Plane,float Middle,float Y,float Wide,int Sign,bool City)> plates=new List<(int,float,float,float,float,int,bool)>();
        private static void School(SpatialCity.Block b)
        {
            // The dice of the town go on as if a plain house stood here, so that nothing else moves when a school changes.
            var kept=dice;for(int k=0;k<2;k++)kept.Next();{float a0=(float)(b.X0+b.Walk),a1=(float)(b.X1-b.Walk),n0=(float)(b.Z0+b.Walk),n1=(float)(b.Z1-b.Walk),way=a0+(a1-a0)*.62f;for(float x=a0+4;x<a1-3;x+=8)if(Math.Abs(x-way-3.5f)>5)kept.Next();for(float z=n0+10;z<n1-24;z+=8)kept.Next();}
            dice=new Dice(4100+b.Id);try{Grounds(SpatialCitySchools.Of(b.Id));}finally{dice=kept;}
        }
        private static void Grounds(SpatialCitySchools.Campus c)
        {
            float w=c.Wide,d=c.Deep,front=c.Front,gate=c.Gate;bool tall=c.Sort!=SpatialCityVenues.Sort.School,old=!SpatialCity.Seoul;
            // By how far along and deep it lies.
            void Box_(float u0,float u1,float v0,float v1,float y0,float y1,Part part,bool solid=false){var p=c.At(u0,v0);var q=c.At(u1,v1);Slab(p.x,q.x,y0,y1,p.z,q.z,part,solid);}
            void Floor_(float u0,float u1,float v0,float v1,Part part,float y=.012f){var p=c.At(u0,v0);var q=c.At(u1,v1);sheets.Add((Math.Min(p.x,q.x),Math.Max(p.x,q.x),Math.Min(p.z,q.z),Math.Max(p.z,q.z),Base+y,part));}
            Building House_(float u0,float u1,float v0,float v1,int floors,Style style){var p=c.At(u0,v0);var q=c.At(u1,v1);return House(Math.Min(p.x,q.x),Math.Max(p.x,q.x),Math.Min(p.z,q.z),Math.Max(p.z,q.z),floors,style,0,0);}
            void Tree_(float u,float v,float high){var p=c.At(u,v);Plant(p.x,p.z,high);}
            Vector3 P(float u,float v,float y)=>c.At(u,v,Base+y);
            void Rod(Vector3 a,Vector3 e,float r,Part part){bars.Add((a,e,r,r,part,8));}
            void Post_(float u,float v,float high,float r,Part part){var p=P(u,v,0);Rod(p,p+Vector3.up*high,r,part);poles.Add(new StaticBoxContact(p+new Vector3(-r,-.5f,-r),p+new Vector3(r,high,r)));}

            // ---- the main building: the part with the walkable halls is a place of its own, its wings are not ----
            var style=c.Sort==SpatialCityVenues.Sort.School?Style.Tile:c.Sort==SpatialCityVenues.Sort.Middle?Style.Brick:c.Sort==SpatialCityVenues.Sort.High?Style.Office:Style.Glass;int floors=c.Sort==SpatialCityVenues.Sort.School?4:c.Sort==SpatialCityVenues.Sort.Middle?5:c.Sort==SpatialCityVenues.Sort.High?6:7;
            float deep=c.Sort==SpatialCityVenues.Sort.University?17:14,l0=gate-15-c.WingLeft,r1=gate+15+c.WingRight;
            if(c.WingLeft>0)House_(l0,gate-15.02f,front+.4f,front+deep-.4f,floors,style);if(c.WingRight>0)House_(gate+15.02f,r1,front+.4f,front+deep-.4f,floors,style);
            // Bright stripes on the narrow ends tell the schools apart from afar.
            var tone=c.Sort==SpatialCityVenues.Sort.School?new[]{Part.LineYellow,Part.RoofGreen,Part.Red}:c.Sort==SpatialCityVenues.Sort.Middle?new[]{Part.RoofGreen,Part.Trim,Part.RoofGreen}:c.Sort==SpatialCityVenues.Sort.High?new[]{Part.RoofTile,Part.Panel,Part.RoofTile}:new[]{Part.Trim,Part.Dark,Part.Trim};
            foreach(float e in new[]{l0,r1}){if(e==gate-15||e==gate+15)continue;for(int k=0;k<3;k++)Box_(e<gate?e-.12f:e,e<gate?e:e+.12f,front+1.6f+k*1.5f,front+2.8f+k*1.5f,.2f,floors*FloorHeight-.6f,tone[k]);}

            // ---- the way in, the wall and the gate ----
            Floor_(gate-3,gate+3,0,front,Part.Cobbles,.022f);const float g=SpatialCitySchools.GateHalf;
            void Fence(float u0,float u1,float v0,float v1)
            {
                Box_(u0,u1,v0,v1,0,.7f,c.Sort==SpatialCityVenues.Sort.Middle?Part.WallRedBrick:Part.Wall,true);bool along=u1-u0>v1-v0;float length=along?u1-u0:v1-v0;int posts=Math.Max(1,(int)(length/2.5f));var iron=c.Sort==SpatialCityVenues.Sort.University?Part.Dark:Part.RoofGreen;
                Vector3 F(float t,float y)=>along?P(u0+length*t,(v0+v1)*.5f,y):P((u0+u1)*.5f,v0+length*t,y);foreach(float y in new[]{.95f,1.7f})bars.Add((F(0,y),F(1,y),.025f,.025f,iron,4));for(int k=0;k<=posts;k++)bars.Add((F(k/(float)posts,.7f),F(k/(float)posts,1.8f),.035f,.035f,iron,4));
            }
            Fence(0,gate-g-.7f,0,.25f);Fence(gate+g+.7f,w,0,.25f);Fence(0,.25f,.25f,d);Fence(w-.25f,w,.25f,d);Fence(.25f,w-.25f,d-.25f,d);
            bool great=c.Sort==SpatialCityVenues.Sort.University;float high=great?6.4f:2.6f;foreach(int i in new[]{-1,1})
            {
                float m=gate+i*(g+.35f);Box_(m-.42f,m+.42f,-.08f,.86f,0,high,great?Part.Trim:Part.WallRedBrick,true);Box_(m-.52f,m+.52f,-.18f,.96f,high,high+.16f,Part.Trim);
                // The leaf of the gate stands open along the wall.
                if(!great){float a=i<0?m-.5f-5.2f:m+.5f;Box_(a,a+5.2f,.34f,.42f,.12f,1.5f,Part.Metal);for(int k=0;k<9;k++)Box_(a+.2f+k*.6f,a+.26f+k*.6f,.31f,.45f,.12f,1.7f,Part.Metal);}
            }
            int sign=SpatialCityNames.Sign(c.Sort,c.Block);
            if(great){Box_(gate-g-.8f,gate+g+.8f,-.02f,.8f,high-1.5f,high+.2f,Part.Trim);Box_(gate-g-1.1f,gate+g+1.1f,-.2f,.98f,high+.2f,high+.5f,Part.Dark);Plate(gate,-.03f,high-.65f,6.4f,sign);}
            else Plate(gate+g+2.6f,-.012f,1.05f,3.4f,sign,true);
            void Plate(float u,float v,float y,float wide,int name,bool board=false)
            {
                if(board){Box_(u-wide*.5f-.12f,u+wide*.5f+.12f,-.01f,.3f,.62f,1.5f,Part.Trim);}var p=c.At(u,v-.012f);plates.Add((c.Side,c.Side<2?p.x:p.z,c.Side<2?p.z:p.x,Base+y,wide,name,false));
            }
            // Trees along the wall and in turn beside the way in.
            for(float u=4;u<w-3;u+=8)if(Math.Abs(u-gate)>7.5f)Tree_(u,2.4f,dice.Range(5,7.5f));for(float v=11;v<front-9;v+=9)foreach(int i in new[]{-1,1})Tree_(gate+i*4.4f,v,dice.Range(4.6f,6));
            // Flags before the door, and a step to speak from at the edge of the playground.
            for(int k=0;k<3;k++)Post_(gate+7+k*.9f,front-6.2f,8-k*.5f,.05f,Part.Metal);

            // ---- what else stands here ----
            void Pitch(float u0,float u1,float v0,float v1,bool track)
            {
                Floor_(u0,u1,v0,v1,Part.Sand,.01f);float mu=(u0+u1)*.5f,mv=(v0+v1)*.5f;bool along=u1-u0>v1-v0;
                // Goals at the short ends.
                foreach(int i in new[]{-1,1})
                {
                    Vector3 G(float back,float side,float y)=>along?P(i<0?u0+3-back:u1-3+back,mv+side,y):P(mu+side,i<0?v0+3-back:v1-3+back,y);foreach(float s in new[]{-3f,3f}){Rod(G(0,s,0),G(0,s,2.3f),.055f,Part.Trim);Rod(G(0,s,2.3f),G(1.5f,s,0),.03f,Part.Trim);}
                    Rod(G(0,-3,2.3f),G(0,3,2.3f),.055f,Part.Trim);Rod(G(1.5f,-3,.05f),G(1.5f,3,.05f),.03f,Part.Trim);
                }
                if(!track)return;
                // Lanes to run in, round at both ends.
                float hu=(u1-u0)*.5f-1.2f,hv=(v1-v0)*.5f-1.2f;for(int lane=0;lane<4;lane++)
                {
                    float a=hu-lane*1.2f,e=hv-lane*1.2f,r=Math.Min(a,e),su=a-r,sv=e-r;const int arc=40;Vector3 last=default;for(int k=0;k<=arc;k++){double t=2*Math.PI*k/arc;float x=(float)Math.Cos(t),z=(float)Math.Sin(t);var p=P(mu+Math.Sign(Math.Round(x,4))*su+x*r,mv+Math.Sign(Math.Round(z,4))*sv+z*r,.022f);if(k>0)Stripe(last,p,.07f,Part.LineWhite);last=p;}
                }
            }
            void Stage(float u,float v){Box_(u-4,u+4,v-1.6f,v+1.6f,0,1.1f,Part.Trim,true);foreach(float a in new[]{-3.7f,3.7f})foreach(float e in new[]{-1.3f,1.3f})Rod(P(u+a,v+e,1.1f),P(u+a,v+e,3.9f),.06f,Part.Metal);Box_(u-4.4f,u+4.4f,v-2,v+2,3.9f,4.08f,tone[1]);for(int k=0;k<4;k++)Box_(u-1.4f,u+1.4f,v-1.6f-(4-k)*.3f,v-1.6f-(3-k)*.3f,0,(k+1)*.22f,Part.Trim);}
            void Court_(float u0,float u1,float v0,float v1)
            {
                Floor_(u0,u1,v0,v1,Part.RoofGreen,.012f);foreach(var (a,b1,e,f) in new[]{(u0+.6f,u1-.6f,v0+.6f,v0+.68f),(u0+.6f,u1-.6f,v1-.68f,v1-.6f),(u0+.6f,u0+.68f,v0+.6f,v1-.6f),(u1-.68f,u1-.6f,v0+.6f,v1-.6f),(u0+.6f,u1-.6f,(v0+v1)*.5f-.04f,(v0+v1)*.5f+.04f)})Floor_(a,b1,e,f,Part.LineWhite,.02f);
                foreach(int i in new[]{-1,1}){float m=(u0+u1)*.5f,v=i<0?v0+.2f:v1-.2f;Post_(m,v,3.2f,.08f,Part.Metal);Rod(P(m,v,3.1f),P(m,v-i*1.2f,3.3f),.05f,Part.Metal);Box_(m-.9f,m+.9f,Math.Min(v-i*1.2f,v-i*1.26f),Math.Max(v-i*1.2f,v-i*1.26f),2.9f,3.95f,Part.Trim);Box_(m-.23f,m+.23f,Math.Min(v-i*1.3f,v-i*1.72f),Math.Max(v-i*1.3f,v-i*1.72f),3.03f,3.06f,Part.Red);}
            }
            void Play(float u,float v)
            {
                Floor_(u-9,u+9,v-7,v+7,Part.Sand,.014f);
                // Swings, a slide from a small tower, and bars to hang from in three heights.
                foreach(float s in new[]{-7f,-2f})foreach(float e in new[]{-1f,1f})Rod(P(u+s,v-3+e,0),P(u+s,v-3,2.4f),.05f,Part.Red);Rod(P(u-7.1f,v-3,2.4f),P(u-1.9f,v-3,2.4f),.05f,Part.Red);
                foreach(float s in new[]{-5.6f,-3.4f}){foreach(float e in new[]{-.2f,.2f})Rod(P(u+s+e,v-3,2.4f),P(u+s+e,v-3,.5f),.012f,Part.Metal);Box_(u+s-.25f,u+s+.25f,v-3.1f,v-2.9f,.46f,.5f,Part.Dark);}
                Box_(u+3,u+5,v-4,v-2,1.5f,1.62f,Part.LineYellow);foreach(float a in new[]{3.1f,4.9f})foreach(float e in new[]{-3.9f,-2.1f})Post_(u+a,v+e,3.0f,.06f,Part.RoofGreen);hips.Add(Roofed(u+2.7f,u+5.3f,v-4.3f,v-1.7f,3.0f,.9f,Part.Red));
                {var a0=P(u+3.3f,v-2,1.6f);var a1=P(u+4.7f,v-2,1.6f);var b0=P(u+3.3f,v+1.4f,.25f);var b1=P(u+4.7f,v+1.4f,.25f);slopes.Add((a0,a1,b1,b0,(Vector3.up+c.Into*.4f).normalized,Part.LineYellow));slopes.Add((a0-Vector3.up*.05f,a1-Vector3.up*.05f,b1-Vector3.up*.05f,b0-Vector3.up*.05f,(Vector3.down-c.Into*.4f).normalized,Part.Red));}
                for(int k=0;k<4;k++)Post_(u-7+k*1.7f,v+4.4f,1.3f+k*.3f,.05f,Part.RoofTile);for(int k=0;k<3;k++)Rod(P(u-7+k*1.7f,v+4.4f,1.3f+k*.3f),P(u-5.3f+k*1.7f,v+4.4f,1.3f+k*.3f),.03f,Part.Metal);
            }
            (float,float,float,float,float,float,Part) Roofed(float u0,float u1,float v0,float v1,float y,float rise,Part part){var p=c.At(u0,v0);var q=c.At(u1,v1);return (Math.Min(p.x,q.x),Math.Max(p.x,q.x),Math.Min(p.z,q.z),Math.Max(p.z,q.z),Base+y,rise,part);}
            // A hall under a round roof.
            void Barrel(float u0,float u1,float v0,float v1,float wall,float rise,Part skin,Part roof)
            {
                Box_(u0,u1,v0,v1,0,wall,skin,true);bool along=u1-u0>v1-v0;var p=c.At(u0,v0,Base+wall);var q=c.At(u1,v1,Base+wall);float x0=Math.Min(p.x,q.x),x1=Math.Max(p.x,q.x),z0=Math.Min(p.z,q.z),z1=Math.Max(p.z,q.z);Arch(x0,x1,z0,z1,Base+wall,rise,x1-x0>z1-z0,roof,skin);
                // A band of windows high up and doors below.
                foreach(int i in new[]{0,1}){if(along){float v=i==0?v0-.06f:v1;Box_(u0+1,u1-1,v,v+.06f,wall-2.2f,wall-.7f,Part.Panel);}else{float u=i==0?u0-.06f:u1;Box_(u,u+.06f,v0+1,v1-1,wall-2.2f,wall-.7f,Part.Panel);}}
                // Pillars at even steps, a foot of stone, a painted band and lower windows between them, on all four sides.
                foreach(int i in new[]{0,1,2,3})
                {
                    bool ends=i>1;float l=ends?v0:u0,h=ends?v1:u1,at=i==0?v0:i==1?v1:i==2?u0:u1,o=i%2==0?-1:1;int bays=Math.Max(2,(int)Math.Round((h-l)/4.4f));float step=(h-l)/bays;
                    void On_(float e0,float e1,float y0,float y1,float deep,Part part){float q0=o<0?at-deep:at,q1=o<0?at:at+deep;if(ends)Box_(q0,q1,e0,e1,y0,y1,part);else Box_(e0,e1,q0,q1,y0,y1,part);}
                    for(int k=0;k<=bays;k++)On_(Math.Max(l,l+k*step-.28f),Math.Min(h,l+k*step+.28f),0,wall,.26f,Part.Trim);
                    for(int k=0;k<bays;k++)
                    {
                        float e0=l+k*step+.28f,e1=l+(k+1)*step-.28f,mid=(e0+e1)*.5f;if(i==0&&Math.Abs(mid-(u0+u1)*.5f)<step*.5f+1.9f)continue;On_(e0,e1,0,.55f,.10f,Part.Ashlar);On_(e0,e1,.55f,1.15f,.04f,tone[0]);On_(e0,e1,1.15f,1.4f,.045f,tone[1]);
                        On_(mid-1.15f,mid+1.15f,1.95f,3.95f,.07f,Part.Trim);On_(mid-1.03f,mid-.05f,2.07f,3.83f,.085f,Part.TowerGlazing);On_(mid+.05f,mid+1.03f,2.07f,3.83f,.085f,Part.TowerGlazing);
                    }
                    On_(l,h,wall-.35f,wall,.30f,Part.Trim);
                }
                float m=(u0+u1)*.5f;Box_(m-1.8f,m+1.8f,v0-.08f,v0,0,2.6f,Part.Dark);Box_(m-2.4f,m+2.4f,v0-1.8f,v0,2.8f,2.98f,Part.Trim);foreach(float a in new[]{-2.2f,2.2f})Post_(m+a,v0-1.6f,2.8f,.07f,Part.Metal);
            }
            void Canteen(float u0,float u1,float v0,float v1)
            {
                var h=House_(u0,u1,v0,v1,2,Style.Brick);h.Shape=Shape.Town;float m=(u0+u1)*.5f;Box_(m-3,m+3,v0-1.7f,v0,2.7f,2.86f,tone[0]);foreach(float a in new[]{-2.8f,2.8f})Post_(m+a,v0-1.5f,2.7f,.06f,Part.Metal);Box_(m-1.2f,m+1.2f,v0-.06f,v0,0,2.4f,Part.Dark);
                // Pipes from the kitchen at the back.
                foreach(float a in new[]{-2f,-1.2f})Rod(P(m+a,v1+.25f,0),P(m+a,v1+.25f,8.2f),.18f,Part.Metal);
            }
            switch(c.Sort)
            {
                case SpatialCityVenues.Sort.School when c.Has(SpatialCitySchools.Extra.Nursery):
                    // Small and in many colours, with a yard of its own.
                    {
                        var n=House_(6,28,front-20,front-6,2,Style.Tile);n.Shape=Shape.Cottage;var row=new[]{Part.LineYellow,Part.Red,Part.RoofGreen,Part.RoofTile};for(int k=0;k<8;k++)Box_(6+k*2.75f,8.3f+k*2.75f,front-20.14f,front-20,2.7f,3.7f,row[k%4]);Box_(15,19,front-20.1f,front-20,0,2.4f,Part.Dark);
                        Play(17,front-34);Pitch(58,w-5,7,front-9,false);Stage(72,front-5.4f);break;
                    }
                case SpatialCityVenues.Sort.School:
                    Canteen(Math.Min(r1+4,w-19),Math.Min(r1+4,w-19)+16,front-3,front+11);Pitch(5,gate-8,6,front-8,false);Stage(22,front-4.2f);Play(gate+20,Math.Min(18,front*.5f));if(w>100)for(int k=0;k<5;k++)Tree_(w-6-k*5,9,dice.Range(5,7));break;
                case SpatialCityVenues.Sort.Middle when c.Has(SpatialCitySchools.Extra.Annex):
                    House_(74,92,front-52,front-14,4,Style.Brick);
                    // Over a glazed skybridge one comes dry from one house to the other.
                    Box_(75.5f,79,front-14.05f,front+.45f,3.5f,4.5f,Part.Panel);Box_(75.55f,78.95f,front-14.05f,front+.45f,4.5f,6.2f,Part.LitGlass);Box_(75.5f,79,front-14.05f,front+.45f,6.2f,6.7f,Part.Panel);Box_(75.3f,79.2f,front-14.05f,front+.45f,3.3f,3.5f,Part.Trim);Box_(75.3f,79.2f,front-14.05f,front+.45f,6.7f,6.95f,Part.Trim);foreach(float v in new[]{front-10,front-4})Box_(76.8f,77.6f,v-.3f,v+.3f,0,3.3f,Part.Trim,true);
                    Canteen(5,21,front-30,front-14);Pitch(44,w-5,7,front-58,true);Stage(60,front-52);Court_(6,22,12,40);break;
                case SpatialCityVenues.Sort.Middle:
                    House_(l0,l0+13,front-19,front+.38f,5,Style.Brick);Barrel(56,74,front-31,front-7,7.5f,3.2f,Part.Wall,Part.RoofTile);Pitch(5,gate-8,7,front-23,false);Court_(56,72,6,22);break;
                case SpatialCityVenues.Sort.High:
                    House_(28,90,front+29,front+42,5,Style.Office);Box_(gate-2,gate+2,front+14.02f,front+28.95f,3.5f,4.5f,Part.Panel);Box_(gate-1.95f,gate+1.95f,front+14.02f,front+28.95f,4.5f,6.1f,Part.LitGlass);Box_(gate-2,gate+2,front+14.02f,front+28.95f,6.1f,6.6f,Part.Panel);Box_(gate-2.2f,gate+2.2f,front+14.02f,front+28.95f,3.3f,3.5f,Part.Trim);Box_(gate-2.2f,gate+2.2f,front+14.02f,front+28.95f,6.6f,6.85f,Part.Trim);
                    Barrel(5,31,front-42,front-6,9,4,Part.Wall,Part.RoofGreen);Canteen(75,95,front-26,front-8);Pitch(5,gate-8,7,front-48,true);Stage(29,front-44.5f);Court_(70,86,8,36);Court_(70,86,42,70);break;
                default:
                    // Library, lecture halls, the students' house and the great hall round a lawn.
                    {
                        var lib=House_(8,50,66,98,5,Style.Glass);lib.Shape=Shape.Town;for(float u=9;u<50;u+=3.7f)Box_(u-.2f,u+.2f,65.2f,65.7f,0,17,Part.Trim,true);Box_(7.4f,50.6f,64.8f,66,16.6f,17.6f,Part.Trim);
                        House_(142,186,62,82,8,Style.Office);House_(142,162,82.05f,112,6,Style.Office);House_(12,46,16,40,3,Style.Brick);Barrel(136,184,12,42,12,6,Part.Trim,Part.RoofTile);for(float u=138;u<184;u+=5)Box_(u-.35f,u+.35f,10.6f,11.3f,0,11.6f,Part.Trim,true);Box_(136,184,10.4f,12,11.6f,12.5f,Part.Trim);
                        Floor_(62,gate-3.2f,18,front-14,Part.Grass,.012f);Floor_(gate+3.2f,132,18,front-14,Part.Grass,.012f);Floor_(52,142,(18+front)*.5f-3,(18+front)*.5f+1,Part.Cobbles,.024f);
                        for(int k=0;k<34;k++){float u=dice.Range(56,138),v=dice.Range(20,front-16);var p=c.At(u,v);if(Math.Abs(u-gate)<7||Math.Abs(v-(18+front)*.5f+1)<4||!Room(p.x,p.z,7))continue;Tree_(u,v,dice.Range(6,9));}
                        for(int k=0;k<5;k++)foreach(int i in new[]{-1,1}){var p=c.At(gate+i*4,28+k*18);Bench(p.x,p.z,i);}
                        // The clock tower over the roof of the main building.
                        break;
                    }
            }
            for(float v=12;v<d-6;v+=8){Tree_(2.2f,v,dice.Range(5,7.5f));if(old||v<front-6)Tree_(w-2.2f,v,dice.Range(5,7.5f));}
            // A school has some green behind it as well.
            for(float u=6;u<w-5&&d-front-deep>4;u+=7)Tree_(u,d-1.9f,dice.Range(5,7));
            float roofTop=c.Sort==SpatialCityVenues.Sort.University?24.3f:floors*FloorHeight;
            SchoolYard(c,l0,r1,roofTop);
        }
        // A narrow line on the ground from one point to another.
        private static void Stripe(Vector3 a,Vector3 b,float half,Part part){var s=Vector3.Cross(Vector3.up,(b-a).normalized)*half;slopes.Add((a-s,b-s,b+s,a+s,Vector3.up,part));}
        // A round roof over a rectangle, its ends closed.
        private static void Arch(float x0,float x1,float z0,float z1,float y,float rise,bool alongX,Part roof,Part ends)
        {
            const int n=10;float o=.5f,a0=alongX?z0-o:x0-o,a1=alongX?z1+o:x1+o,b0=alongX?x0-o:z0-o,b1=alongX?x1+o:z1+o,m=(a0+a1)*.5f,h=(a1-a0)*.5f;Vector3 P(float across,float along,float up)=>alongX?new Vector3(along,up,across):new Vector3(across,up,along);
            for(int k=0;k<n;k++)
            {
                double t0=Math.PI*k/n,t1=Math.PI*(k+1)/n;float c0=m-(float)Math.Cos(t0)*h,c1=m-(float)Math.Cos(t1)*h,y0=y+(float)Math.Sin(t0)*rise,y1=y+(float)Math.Sin(t1)*rise;var way=P(-(float)Math.Cos((t0+t1)*.5),0,(float)Math.Sin((t0+t1)*.5)).normalized;
                slopes.Add((P(c0,b0,y0),P(c0,b1,y0),P(c1,b1,y1),P(c1,b0,y1),way,roof));foreach(int e in new[]{0,1}){float b=e==0?b0+o:b1-o;slopes.Add((P(c0,b,y-.02f),P(c0,b,y0),P(c1,b,y1),P(c1,b,y-.02f),P(0,e==0?-1:1,0),ends));}
            }
        }
        private static void DrawPlates(Func<Part,float,float,MapBuilder> on)
        {
            foreach(var p in plates){float x=p.Side<2?p.Plane:p.Middle,z=p.Side<2?p.Middle:p.Plane;if(p.City)CityName(on(Part.CitySign,x,z),p.Side,p.Plane,p.Middle,p.Y,p.Wide,p.Sign);else VenueName(on(Part.VenueSign,x,z),p.Side,p.Plane,p.Middle,p.Y,p.Wide,p.Sign);}
        }
    }
}
