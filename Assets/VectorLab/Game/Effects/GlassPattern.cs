#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Game
{
    // Lines of a cracked window and what stays in the frame of a broken one,
    // in window coordinates 0..1. The same window always gets the same pattern.
    public static class GlassPattern
    {
        // Vertex number, window, place in the window, offset along its edges in
        // metres, distance outward in metres, colour. Three make a triangle.
        public delegate void Put(int at,int pane,float u,float v,float x,float y,float inset,Vector4 color);
        private const int Rays=17,Rings=6;
        private static float Hash(int a,int b,int c)
        {uint h=unchecked((uint)a*73856093u^(uint)b*19349663u^(uint)c*83492791u);h=unchecked((h^(h>>13))*1274126177u);return ((h^(h>>16))&0xffff)/65535f;}
        // Returns the next free vertex.
        public static int Cracks(int pane,float u,float v,float width,float height,Put put,int at)
        {
            var white=new Vector4(.80f,.90f,.92f,.80f);
            float Angle(int ray)=>(ray+.7f*Hash(pane,ray%Rays,1))*6.2831853f/Rays;
            float Reach(int ring)=>.06f*(ring+1)*(1+.45f*ring);
            void Node(int ray,int ring,out float x,out float y)
            {
                float a=Angle(ray)+(Hash(pane,ray%Rays,10+ring)-.5f)*.16f,r=ring<0?0:Reach(ring)*(.82f+.36f*Hash(pane,ray%Rays,30+ring));
                x=u+(float)Math.Cos(a)*r/width;y=v+(float)Math.Sin(a)*r/height;
            }
            void Line(float x0,float y0,float x1,float y1,float half,Vector4 color)
            {
                if(!Clip(ref x0,ref y0,ref x1,ref y1))return;
                float dx=(x1-x0)*width,dy=(y1-y0)*height,length=(float)Math.Sqrt(dx*dx+dy*dy);if(length<.002f)return;
                float ox=-dy/length*half,oy=dx/length*half;
                put(at++,pane,x0,y0,-ox,-oy,.006f,color);put(at++,pane,x1,y1,-ox,-oy,.006f,color);put(at++,pane,x0,y0,ox,oy,.006f,color);
                put(at++,pane,x0,y0,ox,oy,.006f,color);put(at++,pane,x1,y1,-ox,-oy,.006f,color);put(at++,pane,x1,y1,ox,oy,.006f,color);
            }
            for(int ray=0;ray<Rays;ray++)
            {
                for(int ring=0;ring<Rings;ring++)
                {
                    // Some cracks stop short.
                    if(ring>2&&Hash(pane,ray,2)<.16f*(ring-1))break;
                    Node(ray,ring-1,out float x0,out float y0);Node(ray,ring,out float x1,out float y1);
                    Line(x0,y0,x1,y1,.0024f-.0002f*ring,white);
                    if(Hash(pane,ray,50+ring)<.25f+.1f*ring)continue;
                    Node(ray+1,ring,out float x2,out float y2);
                    var faint=white;faint.w*=.75f;Line(x1,y1,x2,y2,.0016f,faint);
                }
            }
            // Crushed white where it was struck.
            for(int ray=0;ray<Rays;ray++)
            {
                Node(ray,0,out float x0,out float y0);Node(ray+1,0,out float x1,out float y1);
                if(!Inside(x0,y0)||!Inside(x1,y1)||!Inside(u,v))continue;
                put(at++,pane,u,v,0,0,.005f,new Vector4(.8f,.88f,.9f,.6f));put(at++,pane,x0,y0,0,0,.005f,new Vector4(.8f,.88f,.9f,.1f));put(at++,pane,x1,y1,0,0,.005f,new Vector4(.8f,.88f,.9f,.1f));
            }
            return at;
        }
        // A dark opening with pieces left along the frame.
        // Windshields hold together better than side windows, which crumble.
        public static int Remains(int pane,bool laminated,float width,float height,Put put,int at)
        {
            var dark=new Vector4(.012f,.013f,.015f,1);
            put(at++,pane,0,0,0,0,-.02f,dark);put(at++,pane,1,0,0,0,-.02f,dark);put(at++,pane,1,1,0,0,-.02f,dark);
            put(at++,pane,0,0,0,0,-.02f,dark);put(at++,pane,1,1,0,0,-.02f,dark);put(at++,pane,0,1,0,0,-.02f,dark);
            for(int edge=0;edge<4;edge++)
            {
                float length=edge%2==0?width:height,other=edge%2==0?height:width;int teeth=Math.Max(3,(int)(length/(laminated?.06f:.09f)));
                for(int k=0;k<teeth;k++)
                {
                    if(Hash(pane,edge*64+k,3)<(laminated?.35f:.72f))continue;
                    float a=k/(float)teeth,b=(k+1f)/teeth,tip=a+(b-a)*(.15f+.7f*Hash(pane,edge*64+k,4)),deep=Math.Min(.35f,(.012f+(laminated?.11f:.045f)*Hash(pane,edge*64+k,5)*Hash(pane,edge*64+k,7))/other);
                    float shade=.05f+.08f*Hash(pane,edge*64+k,6);var color=new Vector4(shade*.5f,shade,shade*1.2f,.95f);var rim=new Vector4(.16f,.24f,.26f,.95f);
                    Corner(a-.4f*(b-a)*Hash(pane,edge*64+k,8),0,color);Corner(b+.4f*(b-a)*Hash(pane,edge*64+k,9),0,color);Corner(tip,deep,rim);
                }
                void Corner(float along,float deep,Vector4 color)
                {
                    along=Math.Max(0,Math.Min(1,along));float u=edge==0?along:edge==1?1-deep:edge==2?1-along:deep,v=edge==0?deep:edge==1?along:edge==2?1-deep:1-along;
                    put(at++,pane,u,v,0,0,0,color);
                }
            }
            return at;
        }
        private static bool Inside(float u,float v)=>u>=0&&u<=1&&v>=0&&v<=1;
        private static bool Clip(ref float x0,ref float y0,ref float x1,ref float y1)
        {
            float from=0,to=1,dx=x1-x0,dy=y1-y0;
            bool Edge(float p,float q)
            {
                if(p==0)return q>=0;
                float r=q/p;if(p<0){if(r>to)return false;from=Math.Max(from,r);}else{if(r<from)return false;to=Math.Min(to,r);}
                return true;
            }
            if(!Edge(-dx,x0)||!Edge(dx,1-x0)||!Edge(-dy,y0)||!Edge(dy,1-y0)||to<=from)return false;
            float ax=x0,ay=y0;x0=ax+dx*from;y0=ay+dy*from;x1=ax+dx*to;y1=ay+dy*to;return true;
        }
    }
}
#endif
