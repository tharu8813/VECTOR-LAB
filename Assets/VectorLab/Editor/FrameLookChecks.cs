using System;
using VectorLab.Research;

namespace VectorLab
{
    // Pictures without a scene must not pass for good ones: that happened with black and plain grey frames.
    public static class FrameLookChecks
    {
        private const int W=320,H=180;
        private static byte[] Paint(Func<int,int,(double R,double G,double B)> at)
        {
            var p=new byte[W*H*3];
            for(int y=0;y<H;y++)for(int x=0;x<W;x++){var c=at(x,y);int i=(y*W+x)*3;p[i]=(byte)Math.Clamp(c.R,0,255);p[i+1]=(byte)Math.Clamp(c.G,0,255);p[i+2]=(byte)Math.Clamp(c.B,0,255);}
            return p;
        }
        // Sky, a road with lines and houses with windows.
        private static (double,double,double) Street(int x,int y,double light)
        {
            if(y>120&&(x<90||x>230)){bool window=x/12%2==0&&y/10%2==0;return window?(40*light,52*light,66*light):(150*light,92*light,74*light);}
            if(y>90)return (120*light,160*light,(200+y*.2)*light);
            if(Math.Abs(x-160)<3+(90-y)/12&&y/9%2==0)return (215*light,212*light,205*light);
            double grain=((x*7919+y*104729)%17)-8;return ((86+grain)*light,(86+grain)*light,(88+grain)*light);
        }
        public static void Run()
        {
            void Bad(string name,byte[] picture,string fault,bool night=false)
            {string found=FrameLook.Of(picture,W,H).Fault(night);if(found!=fault)throw new InvalidOperationException(name+": "+(found??"passed")+", expected "+fault);}
            var random=new Random(4);
            Bad("black",Paint((x,y)=>(0,0,0)),"black");Bad("black at night",Paint((x,y)=>(1,1,2)),"black",true);
            Bad("white",Paint((x,y)=>(255,255,255)),"white");
            Bad("grey",Paint((x,y)=>(128,128,128)),"one plain colour");Bad("grey at night",Paint((x,y)=>(40,40,40)),"one plain colour",true);
            Bad("grey with grain",Paint((x,y)=>{double g=120+random.Next(5);return (g,g,g);}),"one plain colour");
            Bad("sky only",Paint((x,y)=>(60+y*.5,100+y*.5,150+y*.5)),"nothing in it");
            Bad("magenta wall",Paint((x,y)=>{if(x>250)return (255,0,255);return Street(x,y,1);}),"missing shader");
            // Panels at the border must not hide an empty middle.
            Bad("panels over grey",Paint((x,y)=>x<60||x>260?Street(x,y,1):(128,128,128)),"one plain colour");
            foreach(var (light,night) in new[]{(1.0,false),(.55,false),(1.2,false),(.16,true)})
            {var look=FrameLook.Of(Paint((x,y)=>Street(x,y,light)),W,H);if(look.Fault(night)!=null)throw new InvalidOperationException("A street at "+light+" failed as "+look.Fault(night)+": "+look);}
        }
    }
}
