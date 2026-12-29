using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Windows that lie deep in their walls: the wall around them is cut out of the picture of the
    // front, the panes stand behind it, and the edges between cast their shadows on the glass.
    public static partial class SpatialCityScenery
    {
        // A window in its field of 3.2 by 3.3 m, as tools/SurfaceMaps/surfaces.cjs paints it, and how deep it lies.
        public readonly struct Opening
        {
            public readonly float X0,X1,Y0,Y1,Deep;public readonly bool Sill;
            public Opening(float x0,float x1,float y0,float y1,float deep,bool sill){X0=x0;X1=x1;Y0=y0;Y1=y1;Deep=deep;Sill=sill;}
        }
        public static Opening OpeningOf(Style style)=>style switch
        {
            Style.Office=>new Opening(.16f,3.04f,.95f,2.85f,.205f,false),Style.Brick=>new Opening(.75f,2.45f,.9f,2.55f,.19f,true),
            Style.Tile=>new Opening(.5f,2.7f,.85f,2.6f,.17f,true),Style.Apartment=>new Opening(.22f,2.98f,.42f,2.82f,.20f,false),_=>default
        };
        // Higher up nobody sees the depth any more.
        private const int DeepFloors=9;
        private static void Front(MapBuilder b,MapBuilder trim,Style style,int side,float plane,float a0,float a1,float from,int floors,int bays,float u0,float v0,MapBuilder photo=null)
        {
            var o=OpeningOf(style);int deep=o.Deep>0?Math.Min(floors,DeepFloors):0;float top=from+floors*FloorHeight,cut=from+deep*FloorHeight,w=(a1-a0)/bays,scale=w/BayWidth,inner=plane+(side%2==0?o.Deep:-o.Deep);
            // The wall itself, from the picture of the front or from a photograph in metres.
            void Face(float l,float r,float y0,float y1,float ul,float ur,float vl,float vh){if(photo!=null)photo.Wall(side,plane,l,r,y0,y1,l,r,y0,y1);else b.Wall(side,plane,l,r,y0,y1,ul,ur,vl,vh);}
            void Edge(Vector3 p,Vector3 q,Vector3 r,Vector3 s,Vector3 way,Vector3 tp,Vector3 tq,Vector3 tr,Vector3 ts){if(photo!=null)photo.Quad(p,q,r,s,way);else b.Quad(p,q,r,s,way,tp,tq,tr,ts);}
            if(deep<floors)b.Wall(side,plane,a0,a1,cut,top,u0,u0+bays/4f,v0+deep/4f,v0+floors/4f);
            if(deep==0)return;
            // All panes at once; the wall hides the rest.
            b.Wall(side,inner,a0,a1,from+o.Y0,cut-(FloorHeight-o.Y1),u0,u0+bays/4f,v0+o.Y0/FloorHeight/4,v0+(deep-1+o.Y1/FloorHeight)/4);
            float A(int k,float x)=>a0+(k*BayWidth+x)*scale;float U(int k,float x)=>u0+(k+x/BayWidth)/4;float V(int f,float y)=>v0+(f+y/FloorHeight)/4;
            for(int f=0;f<=deep;f++)
            {
                float low=f==0?from:from+(f-1)*FloorHeight+o.Y1,high=f==deep?cut:from+f*FloorHeight+o.Y0;
                Face(a0,a1,low,high,u0,u0+bays/4f,f==0?v0:V(f-1,o.Y1),f==deep?v0+deep/4f:V(f,o.Y0));
                if(f==deep)break;
                float y0=from+f*FloorHeight+o.Y0,y1=from+f*FloorHeight+o.Y1;
                for(int k=0;k<=bays;k++)
                {
                    float l=k==0?a0:A(k-1,o.X1),r=k==bays?a1:A(k,o.X0);
                    Face(l,r,y0,y1,k==0?u0:U(k-1,o.X1),k==bays?u0+bays/4f:U(k,o.X0),V(f,o.Y0),V(f,o.Y1));
                }
                Vector3 P(float a,float y,bool back)=>side<2?new Vector3(back?inner:plane,y,a):new Vector3(a,y,back?inner:plane);
                var along=side<2?Vector3.forward:Vector3.right;const float strip=.09f;
                for(int k=0;k<bays;k++)
                {
                    float l=A(k,o.X0),r=A(k,o.X1);
                    foreach(bool left in new[]{true,false})
                    {
                        float a=left?l:r,near=left?U(k,o.X0-strip):U(k,o.X1+strip),edge=left?U(k,o.X0):U(k,o.X1);
                        Edge(P(a,y0,false),P(a,y1,false),P(a,y1,true),P(a,y0,true),left?along:-along,new Vector3(near,V(f,o.Y0),0),new Vector3(near,V(f,o.Y1),0),new Vector3(edge,V(f,o.Y1),0),new Vector3(edge,V(f,o.Y0),0));
                    }
                    Edge(P(l,y1,false),P(r,y1,false),P(r,y1,true),P(l,y1,true),Vector3.down,new Vector3(U(k,o.X0),V(f,o.Y1+strip),0),new Vector3(U(k,o.X1),V(f,o.Y1+strip),0),new Vector3(U(k,o.X1),V(f,o.Y1),0),new Vector3(U(k,o.X0),V(f,o.Y1),0));
                    Edge(P(l,y0,false),P(r,y0,false),P(r,y0,true),P(l,y0,true),Vector3.up,new Vector3(U(k,o.X0),V(f,o.Y0-strip),0),new Vector3(U(k,o.X1),V(f,o.Y0-strip),0),new Vector3(U(k,o.X1),V(f,o.Y0),0),new Vector3(U(k,o.X0),V(f,o.Y0),0));
                    // Match the subdivisions of the glass in TownOpening. Keep real
                    // mullions at street level where their side faces are visible.
                    if(f<2)
                    {
                        int panes=style==Style.Office||style==Style.Apartment?3:2;
                        for(int j=1;j<panes;j++)
                        {
                            float axis=l+(r-l)*j/panes;
                            trim.Ledge(side,inner,axis-.032f,axis+.032f,y0+.008f,y1-.008f,.006f,.092f);
                        }
                        if(o.Sill)trim.Ledge(side,plane,l-.055f,r+.055f,y1+.006f,y1+.105f,-.012f,.095f);
                    }
                    // The stone under it throws the rain, and a shadow, clear of the wall.
                    if(o.Sill&&f<6)trim.Ledge(side,plane,l-.07f,r+.07f,y0-.094f,y0-.004f,-.008f,.13f);
                }
            }
        }
    }
}
