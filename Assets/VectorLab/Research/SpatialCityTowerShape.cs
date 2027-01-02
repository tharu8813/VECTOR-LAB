using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The tower on Namsan from the outside: a hall of glass under wide eaves, a slender shaft with ribs of light, the bowl with its
    // decks one over the other, and a mast of lattice in red and white. Glass that one looks through is hung by CityView while
    // somebody is near; from afar panes that mirror the sky stand in its place.
    public static partial class SpatialCityScenery
    {
        // Half the shaft at a height over the place.
        private static float ShaftWide(float y)=>4.4f-(y-5)*.01399f;
        private static void TowerOutside()
        {
            var top=PeakAt(0,0);double gate=PeakGate;Vector3 At(double a,double r,float y=0)=>PeakAt(a,r,y);
            void Drum(float y0,float y1,float r0,float r1,Part part,int sides=-48)=>bars.Add((top+Vector3.up*y0,top+Vector3.up*y1,r0,r1,part,sides));
            // Rings that close a drum above or below; the lift goes through the middle.
            void Ring(float y,float r0,float r1,Part part,bool up=true){const int n=48;for(int i=0;i<n;i++){double a=gate+i*2*Math.PI/n,b=a+2*Math.PI/n;slopes.Add((At(a,r0,y),At(a,r1,y),At(b,r1,y),At(b,r0,y),up?Vector3.up:Vector3.down,part));}}
            void Slab(float y0,float y1,float r0,float r1,Part edge,Part over,Part under){Drum(y0,y1,r1,r1,edge);Ring(y1,r0,r1,over);Ring(y0,r0,r1,under,false);}
            void Turn_(Part part,params float[] p){for(int i=0;i+3<p.Length;i+=2)Drum(p[i],p[i+2],p[i+1],p[i+3],part);}
            void Rail(float y,float r,int posts){for(int i=0;i<posts;i++){double a=gate+(i+.5)*2*Math.PI/posts,b=a+2*Math.PI/posts;bars.Add((At(a,r,y),At(a,r,y+1.05f),.025f,.025f,Part.Metal,5));foreach(float h in new[]{.5f,1.05f})bars.Add((At(a,r,y+h),At(b,r,y+h),.028f,.028f,Part.Metal,5));}}

            // ---- The hall ----
            Drum(-1,.5f,13,13,Part.Trim);Ring(.5f,2.6f,13,Part.Trim);Drum(-.05f,.06f,13.05f,13.05f,Part.Lamp);
            // Slim fins before the joints of the glass, and 12 grounded exterior columns with colliders.
            for(int i=0;i<36;i++){double a=gate+(i+.5)*Math.PI/18;var p=At(a,11.62,.5f);bars.Add((p,p+Vector3.up*4.1f,.055f,.055f,Part.Dark,6));if(i%3==1){var col=At(a,13.3,-.5f);bars.Add((col,At(a,13.3,4.7f),.12f,.12f,Part.LineWhite,10));poles.Add(new StaticBoxContact(col+new Vector3(-.16f,0,-.16f),col+new Vector3(.16f,4.7f,.16f)));}}
            Drum(4.28f,4.62f,11.55f,11.55f,Part.Dark);
            Slab(SpatialCityTower.Eaves,5.02f,9.2f,SpatialCityTower.EavesWide,Part.LineWhite,Part.Trim,Part.Wood);Ring(4.605f,12.2f,12.42f,Part.Lamp,false);for(int i=0;i<36;i++){double a=gate+(i+.5)*Math.PI/18;bars.Add((At(a,13.75,4.56f),At(a,13.75,4.63f),.09f,.09f,Part.Lamp,8));}
            // The storey over it: glass behind upright boards, and a garden on its roof.
            Drum(5.02f,8.3f,9.45f,9.45f,Part.TowerGlazing);for(int i=0;i<96;i++){double a=gate+i*Math.PI/48;bars.Add((At(a,9.85,5.02f),At(a,9.85,8.3f),.075f,.075f,Part.Wood,4));}
            foreach(float y in new[]{6.1f,7.2f})Drum(y,y+.06f,9.80f,9.80f,Part.Metal);Slab(8.3f,8.75f,3.6f,10.5f,Part.LineWhite,Part.Grass,Part.Trim);Drum(8.30f,8.36f,10.52f,10.52f,Part.Lamp);Rail(8.75f,10.2f,40);
            for(int i=0;i<14;i++){double a=gate+(i+.5)*Math.PI/7;bushes.Add((At(a,9.1,9.05f),.62f));bushes.Add((At(a+.2,7.6,9.0f),.5f));}

            // ---- The shaft ----
            Turn_(Part.Trim,8.75f,6.6f,9.05f,5.6f,9.4f,4.95f,9.65f,4.5f);Drum(5,75.6f,4.4f,ShaftWide(75.6f),Part.Wall);
            // Ribs with a line of light beside each; the back belongs to the lift.
            foreach(double k in new[]{-.36,.36,-.70,.70}){double a=gate+k*Math.PI;bars.Add((At(a,4.42,8.7f),At(a,ShaftWide(76)+.05,76),.50f,.42f,Part.Trim,12));foreach(int s in new[]{-1,1}){double b=a+s*.145;bars.Add((At(b,4.44,9.7f),At(b,ShaftWide(75)+.05,75),.05f,.05f,Part.Lamp,5));}}
            for(float y=16;y<74;y+=11.6f){float r=ShaftWide(y)+.05f;Drum(y,y+.22f,r,r,Part.Trim);}
            // The lift looks out at the back.
            {var back=(At(gate+Math.PI,1)-At(0,0)).normalized;var side=new Vector3(-back.z,0,back.x);for(float y=SpatialCityTower.GlassLow;y<SpatialCityTower.GlassHigh-1;y+=4.08f){float e=Math.Min(SpatialCityTower.GlassHigh,y+4.08f);Vector3 Q(float s,float h)=>top+back*(ShaftWide(h)+.03f)+side*s+Vector3.up*h;slopes.Add((Q(-1.3f,y),Q(-1.3f,e),Q(1.3f,e),Q(1.3f,y),back,Part.TowerGlazing));bars.Add((Q(-1.3f,y),Q(1.3f,y),.06f,.06f,Part.Metal,6));foreach(int s in new[]{-1,1})bars.Add((Q(s*1.32f,y),Q(s*1.32f,e),.08f,.08f,Part.Metal,6));}}

            // ---- The decks ----
            Turn_(Part.LineWhite,75.2f,ShaftWide(75.2f)+.02f,76.2f,3.95f,77.4f,4.9f,78.7f,6.3f,80,8.1f,81.1f,9.9f,81.75f,11.0f);
            for(int i=0;i<36;i++){double a=gate+(i+.5)*Math.PI/18;Vector3 last=At(a,ShaftWide(75.2f)+.05,75.2f);foreach(var (y,r) in new[]{(76.2f,3.98f),(77.4f,4.93f),(78.7f,6.33f),(80f,8.13f),(81.1f,9.93f),(81.75f,11.03f)}){var p=At(a,r,y);bars.Add((last,p,.045f,.045f,Part.Trim,5));last=p;}bars.Add((At(a,11.32,82.1f),At(a,11.72,86.2f),.05f,.05f,Part.Dark,6));}
            Drum(81.75f,82.1f,11.35f,11.35f,Part.LineWhite);Ring(81.75f,10.9f,11.35f,Part.LineWhite,false);Drum(81.86f,81.98f,11.38f,11.38f,Part.Lamp);Ring(82.1f,10.6f,11.35f,Part.Trim);
            Slab(86.2f,86.95f,3,12.2f,Part.LineWhite,Part.Trim,Part.LineWhite);Drum(86.44f,86.62f,12.23f,12.23f,Part.Lamp);
            Drum(86.95f,90.2f,10.9f,10.6f,Part.Glass);for(int i=0;i<36;i++){double a=gate+(i+.5)*Math.PI/18;bars.Add((At(a,10.94,86.95f),At(a,10.64,90.2f),.05f,.05f,Part.Dark,6));}Rail(86.95f,11.85f,48);
            Slab(90.2f,90.8f,3,11.3f,Part.LineWhite,Part.Trim,Part.LineWhite);Drum(90.40f,90.54f,11.33f,11.33f,Part.Lamp);Rail(90.8f,11,44);
            Drum(90.8f,93.5f,8.3f,8.0f,Part.GlassTwo);for(int i=0;i<24;i++){double a=gate+(i+.5)*Math.PI/12;bars.Add((At(a,8.34,90.8f),At(a,8.04,93.5f),.05f,.05f,Part.Dark,6));}Slab(93.5f,94,3,8.8f,Part.LineWhite,Part.Trim,Part.LineWhite);
            Turn_(Part.LineWhite,94,8.0f,94.8f,6.6f,95.8f,5.0f,97,3.7f,98.4f,2.9f);

            // ---- The mast ----
            Drum(98.4f,108,2.9f,2.5f,Part.Wall,24);foreach(float y in new[]{100.4f,103.6f,106.8f}){Drum(y,y+.16f,3.7f,3.7f,Part.Metal,-24);Ring(y+.16f,2.5f,3.7f,Part.Metal);Ring(y,2.5f,3.7f,Part.Metal,false);Rail(y+.16f,3.6f,16);}
            // Dishes and flat aerials about it.
            for(int i=0;i<10;i++){double a=i*2.4;float y=101.7f+i%3*3.2f;var p=At(a,2.6,y);var n=(At(a,1)-At(a,0)).normalized;if(i%2==0){bars.Add((p,p+n*.55f,.12f,.12f,Part.Metal,6));bars.Add((p+n*.5f,p+n*.95f,.30f,.72f,Part.LineWhite,14));}else foreach(int s in new[]{-1,1}){var q=p+n*.9f+Vector3.Cross(Vector3.up,n)*(s*.32f);bars.Add((q-Vector3.up*.8f,q+Vector3.up*.8f,.12f,.12f,Part.LineWhite,4));}}
            Drum(108,108.5f,2.7f,2.7f,Part.Trim,24);
            // Four legs with struts, then a pole.
            const int bays=9;float Leg(float y)=>1.75f-(y-108.5f)*.043f;for(int k=0;k<bays;k++)
            {
                float y=108.5f+k*3,e=y+3;var paint=k%2==0?Part.Red:Part.LineWhite;for(int i=0;i<4;i++)
                {double a=gate+(i+.5)*Math.PI/2,b=a+Math.PI/2;var p=At(a,Leg(y),y);var q=At(a,Leg(e),e);bars.Add((p,q,.13f,.13f,paint,6));bars.Add((p,At(b,Leg(e),e),.05f,.05f,paint,4));bars.Add((At(b,Leg(y),y),q,.05f,.05f,paint,4));bars.Add((q,At(b,Leg(e),e),.07f,.07f,paint,4));}
            }
            Drum(108.5f,135.5f,.22f,.18f,Part.Metal,8);Drum(135.4f,135.7f,1.0f,1.0f,Part.Metal,16);for(int k=0;k<6;k++)Drum(135.6f+k*3.5f,139.1f+k*3.5f,.44f-k*.055f,.385f-k*.055f,k%2==0?Part.LineWhite:Part.Red,12);
            // Illuminated aviation warning beacons against aircraft.
            foreach(float y in new[]{121.7f,135.9f,156.7f})for(int i=0;i<(y>150?1:4);i++){var bp=y>150?top+Vector3.up*y:At(gate+(i+.5)*Math.PI/2,Leg(Math.Min(y,135.5f))+.12f,y);bits.Add((bp,Vector3.one*(y>150?.56f:.32f),Part.Red));bits.Add((bp+Vector3.up*(y>150?.28f:.16f),Vector3.one*(y>150?.44f:.26f),Part.Lamp));}
            // Solid as walls round the hall; people walk through the one before the door.
            for(int i=0;i<16;i++){double a=gate+i*Math.PI/8;var way=new Vector3((float)-Math.Sin(a),0,(float)Math.Cos(a));poles.Add(StaticBoxContact.Turned(At(a,12.4,2),new Vector3(2.7f,3,.45f),way));}
            TowerDoorway(top,gate);
        }
        // Steps between two walls with plants, and a roof of its own over the door.
        private static void TowerDoorway(Vector3 top,double gate)
        {
            var way=new Vector3((float)Math.Cos(gate),0,(float)Math.Sin(gate));var side=new Vector3(-way.z,0,way.x);Vector3 C(float r,float s,float y)=>top+way*r+side*s+Vector3.up*y;
            void Slab(float r0,float r1,float s0,float s1,float y0,float y1,Part part,Part under)
            {
                slopes.Add((C(r0,s0,y1),C(r1,s0,y1),C(r1,s1,y1),C(r0,s1,y1),Vector3.up,part));slopes.Add((C(r0,s0,y0),C(r1,s0,y0),C(r1,s1,y0),C(r0,s1,y0),Vector3.down,under));slopes.Add((C(r1,s0,y0),C(r1,s0,y1),C(r1,s1,y1),C(r1,s1,y0),way,part));slopes.Add((C(r0,s0,y0),C(r0,s0,y1),C(r0,s1,y1),C(r0,s1,y0),way*-1,part));
                slopes.Add((C(r0,s0,y0),C(r0,s0,y1),C(r1,s0,y1),C(r1,s0,y0),side*-1,part));slopes.Add((C(r0,s1,y0),C(r0,s1,y1),C(r1,s1,y1),C(r1,s1,y0),side,part));
            }
            Slab(16.9f,17.2f,-2.66f,2.66f,3.98f,4.86f,Part.Dark,Part.Dark);const float w=SpatialCityTower.StepWide;for(int k=0;k<3;k++)Slab(12.9f,13.42f+k*.45f,-w,w,-.05f,.5f-k*.17f,Part.Trim,Part.Trim);
            Slab(11.5f,17.2f,-3.9f,3.9f,3.62f,3.98f,Part.LineWhite,Part.Wood);Slab(16.6f,16.8f,-3.5f,3.5f,3.59f,3.63f,Part.Lamp,Part.Lamp);foreach(int q in new[]{-1,1}){Slab(12.4f,16.4f,q*3.1f-.05f,q*3.1f+.05f,3.59f,3.63f,Part.Lamp,Part.Lamp);
                var p=C(16.5f,q*3.45f,0);bars.Add((p,p+Vector3.up*3.62f,.12f,.12f,Part.Dark,10));poles.Add(StaticBoxContact.Turned(p+Vector3.up*1.5f,new Vector3(.14f,2,.14f),way));
                Slab(13.0f,15.2f,q*2.75f-.4f,q*2.75f+.4f,-.05f,.62f,Part.Trim,Part.Trim);Slab(13.1f,15.1f,q*2.75f-.3f,q*2.75f+.3f,.6f,.635f,Part.Grass,Part.Grass);for(int i=0;i<4;i++)bushes.Add((C(13.35f+i*.5f,q*2.75f,.82f),.34f));poles.Add(StaticBoxContact.Turned(C(14.1f,q*2.75f,.2f),new Vector3(1.1f,.45f,.4f),way));
                bars.Add((C(12.95f,q*2.2f,.5f),C(12.95f,q*2.2f,1.42f),.03f,.03f,Part.Metal,6));bars.Add((C(14.35f,q*2.2f,0),C(14.35f,q*2.2f,.95f),.03f,.03f,Part.Metal,6));bars.Add((C(12.95f,q*2.2f,1.42f),C(14.35f,q*2.2f,.95f),.03f,.03f,Part.Metal,6));}
        }
    }
}
