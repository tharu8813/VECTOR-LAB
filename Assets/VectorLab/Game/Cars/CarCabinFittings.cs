using System;
using UnityEngine;

namespace VectorLab.Research
{
    // What is fixed to the dashboard of the other cars: trim, air vents, the panel for the heating, the frame of the
    // screen, and one thing that only this kind of car has. The style of the car says which of them.
    public static partial class CarCabin
    {
        public static void ScreenAxes(CarStyle style,out Vector3 right,out Vector3 up,out Vector3 face)
        {double a=style.ScreenLean*Math.PI/180;right=Vector3.right;up=new Vector3(0,(float)Math.Cos(a),(float)Math.Sin(a));face=new Vector3(0,(float)Math.Sin(a),-(float)Math.Cos(a));}
        private static void Fittings(Kit kit,CarStyle style)
        {
            Vector3 up=Vector3.up,near=Vector3.back,right=Vector3.right;Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
            float screenLeft=style.Screen.x-style.ScreenWide-.012f,screenRight=style.Screen.x+style.ScreenWide+.012f,screenFoot=style.Screen.y-style.ScreenHigh-.012f;bool deep=screenFoot<.76f;
            // Trim: broad and framed, or a plain strip.
            if(style.Rich){Band(kit,Metal,V(-.672f,.802f,.690f),V(.672f,.802f,.690f),up,near,.0275f,.0072f,5);Band(kit,Wood,V(-.669f,.802f,.690f),V(.669f,.802f,.690f),up,near,.0250f,.0100f,5);Band(kit,Glow,V(-.660f,.7700f,.684f),V(.660f,.7700f,.684f),up,near,.0014f,.0050f);}
            else{Band(kit,Black,V(-.669f,.800f,.692f),V(.669f,.800f,.692f),up,near,.0300f,.0060f,6);Band(kit,Wood,V(.190f,.802f,.690f),V(.655f,.802f,.690f),up,near,.0210f,.0100f,5);Band(kit,Wood,V(-.655f,.802f,.690f),V(-.575f,.802f,.690f),up,near,.0210f,.0100f,5);}
            Vents(kit,style,deep?screenLeft:float.NaN,screenRight);
            foreach(var (x0,x1) in new[]{(-.665f,-.605f),(.222f,.665f)}){Band(kit,style.Rich?Leather:Black,V(x0,.6985f,.6655f),V(x1,.6985f,.6655f),up,near,.0265f,.0150f,3.4);if(style.Rich)Seam(kit,V(x0+.014f,.7185f,.6525f),V(x1-.014f,.7185f,.6525f));}
            if(style.DashHigh==1&&style.Rich)Seam(kit,V(.24f,.8803f,.755f),V(.66f,.8803f,.755f));
            Air(kit,style,V(.05f,deep&&screenFoot<.67f?Math.Min(.664f,screenFoot-.030f):.664f,.668f),deep&&screenFoot<.71f);
            // Glove box.
            {
                float z(float y)=>.6805f-(y-.60f)*.21f-.0008f;const float l=.26f,r=.64f,lo=.562f,hi=.660f;
                foreach(float y in new[]{lo,hi})kit[Gloss].Quad(V(l,y-.0016f,z(y-.0016f)),V(l,y+.0016f,z(y+.0016f)),V(r,y+.0016f,z(y+.0016f)),V(r,y-.0016f,z(y-.0016f)),near);
                foreach(float x in new[]{l,r})kit[Gloss].Quad(V(x-.0016f,lo,z(lo)),V(x-.0016f,hi,z(hi)),V(x+.0016f,hi,z(hi)),V(x+.0016f,lo,z(lo)),near);
                if(style.Rich)Band(kit,Metal,V(.400f,.645f,z(.645f)),V(.500f,.645f,z(.645f)),up,near,.0042f,.0075f);else Tile(kit,Black,V(.45f,.640f,z(.640f)),right,up,near,.030f,.012f,0,.010f,.003f,4);
            }
            Frame(kit,style);
            switch(style.More)
            {
                case CarStyle.Extra.Handle:
                    // To hold on to, screwed to the dashboard.
                    Band(kit,Black,V(.300f,.800f,.640f),V(.600f,.800f,.640f),up,near,.0125f,.0125f,2);foreach(float x in new[]{.315f,.585f}){Band(kit,Black,V(x,.800f,.690f),V(x,.800f,.636f),up,right,.0150f,.0120f,3);foreach(int s in new[]{-1,1})kit[Metal].Rod(V(x+s*.022f,.800f,.682f),V(x+s*.022f,.800f,.676f),.0055f,.0050f,6);}
                    foreach(float x in new[]{screenLeft-.006f,screenRight+.006f})foreach(int s in new[]{-1,1})kit[Metal].Rod(V(x,.800f+s*.017f,.684f),V(x,.800f+s*.017f,.677f),.0048f,.0044f,6);break;
                case CarStyle.Extra.Meter:
                {
                    // The meter and the terminal for cards, on feet.
                    var at=V(.245f,.915f,.690f);Tile(kit,Black,at,right,up,near,.062f,.026f,-.030f,.014f,.005f,5);Tile(kit,Gloss,at,right,up,near,.056f,.019f,0,.0148f,.0006f,6);kit[Black].Rod(V(.245f,.86f,.705f),V(.245f,.90f,.705f),.012f,.012f,10);
                    // The sum itself stands on the screen.
                    for(int k=0;k<4;k++)Tile(kit,Red,at+right*(-.036f+.024f*k),right,up,near,.0070f,.0016f,0,.0156f,.0003f,5);
                    var card=V(.405f,.905f,.690f);var lean=new Vector3(0,.5f,-.866f);var high=new Vector3(0,.866f,.5f);Tile(kit,Black,card,right,high,lean,.034f,.045f,-.018f,.008f,.004f,5);Tile(kit,Glow,card+high*.022f,right,high,lean,.026f,.016f,0,.0088f,.0006f,5);for(int k=0;k<12;k++)Tile(kit,Mark,card+right*((k%3-1)*.017f)+high*(-.006f-k/3*.010f),right,high,lean,.0055f,.0034f,0,.0096f,.0006f,4);kit[Black].Rod(V(.405f,.85f,.705f),V(.405f,.89f,.700f),.011f,.011f,10);
                    break;
                }
                case CarStyle.Extra.Tray:
                    // Papers and a bottle on the shelf over the glove box.
                    foreach(float z in new[]{.640f,.790f})Tile(kit,Black,V(.430f,.845f,z),right,up,near,.215f,.018f,-.004f,.004f,.002f,8);foreach(float x in new[]{.215f,.645f})Tile(kit,Black,V(x,.845f,.715f),Vector3.forward,up,right,.075f,.018f,-.004f,.004f,.002f,8);Tile(kit,Black,V(.430f,.832f,.715f),right,Vector3.forward,up,.212f,.074f,-.006f,.002f,.001f,8);
                    Tile(kit,Mark,V(.350f,.834f,.715f),right,Vector3.forward,up,.080f,.058f,0,.006f,.001f,20);Tile(kit,Metal,V(.350f,.842f,.765f),right,Vector3.forward,up,.020f,.006f,0,.004f,.001f,6);for(int k=0;k<5;k++)Tile(kit,Black,V(.350f,.840f,.745f-k*.014f),right,Vector3.forward,up,.055f-(k%3)*.010f,.0010f,0,.0006f,.0001f,6);
                    kit[Glow].Rod(V(.560f,.834f,.715f),V(.560f,.905f,.715f),.026f,.026f,20);kit[Glow].Rod(V(.560f,.905f,.715f),V(.560f,.925f,.715f),.026f,.011f,20);kit[Black].Rod(V(.560f,.925f,.715f),V(.560f,.940f,.715f),.013f,.013f,16);break;
                case CarStyle.Extra.Clocks:
                    // A stop watch in the middle of the dashboard.
                    {var c=V(style.Screen.x,.945f,.690f);kit[Black].Rod(c+Vector3.forward*.030f,c,.026f,.031f,32);kit[Metal].Rod(c,c+near*.004f,.031f,.029f,32,false);kit[Gloss].Rod(c+near*.0005f,c+near*.001f,.0285f,.0285f,32);for(int k=0;k<12;k++){double a=k*Math.PI/6;var o=new Vector3((float)Math.Cos(a),(float)Math.Sin(a),0);kit[Mark].Rod(c+o*.0215f+near*.0016f,c+o*.0255f+near*.0016f,.0008f,.0008f,5);}kit[Red].Rod(c+near*.0022f,c+new Vector3(.010f,.018f,-.0022f),.0010f,.0006f,6);kit[Metal].Rod(c+near*.001f,c+near*.0036f,.0028f,.0022f,12);}break;
            }
        }
        private static void DigitIn(Kit kit,string name,int digit,float x,float y,float z,float w,float h)
        {
            int on=new[]{119,36,93,109,46,107,123,37,127,111}[digit];const float t=.0011f;
            void Stroke(int bit,float x0,float x1,float y0,float y1){if((on>>bit&1)!=0)kit[name].Quad(new Vector3(x0-t,y0-t,z),new Vector3(x0-t,y1+t,z),new Vector3(x1+t,y1+t,z),new Vector3(x1+t,y0-t,z),Vector3.back);}
            Stroke(0,x-w,x+w,y+h,y+h);Stroke(1,x-w,x-w,y,y+h);Stroke(2,x+w,x+w,y,y+h);Stroke(3,x-w,x+w,y,y);Stroke(4,x-w,x-w,y-h,y);Stroke(5,x+w,x+w,y-h,y);Stroke(6,x-w,x+w,y-h,y-h);
        }
        // The body of the screen. One that stands free has an arm behind it.
        private static void Frame(Kit kit,CarStyle style)
        {
            ScreenAxes(style,out var r,out var u,out var n);var at=style.Screen;float w=style.ScreenWide,h=style.ScreenHigh,rim=style.Free?.007f:.011f;
            if(style.Free){Tile(kit,Metal,at,r,u,n,w+rim,h+rim,-.008f,.007f,.002f,14);kit[Black].Rod(at-n*.006f-u*(h*.5f),at-n*.075f-u*(h*.9f),.022f,.028f,14);}
            else Tile(kit,Black,at,r,u,n,w+rim+.004f,h+rim+.004f,-.050f,.0040f,.0030f,10);
            Tile(kit,Gloss,at,r,u,n,w+rim*.75f,h+rim*.75f,-.004f,.0090f,.0012f,16);
            // Keys and a wheel for the sound where the screen is small.
            if(style.Rich||style.Free||style.ScreenHigh>.09f)return;
            var foot=at-u*(h+rim+.013f);foreach(int s in new[]{-1,1})kit[Metal].Rod(foot+r*(s*(w-.012f)),foot+r*(s*(w-.012f))+n*.014f,.0105f,.0098f,20);for(int k=0;k<4;k++)Tile(kit,Black,foot+r*((k-1.5f)*(w-.030f)*.55f),r,u,n,(w-.030f)*.24f,.0060f,-.010f,.0075f,.0015f,4);
        }
        private static void Vents(Kit kit,CarStyle style,float left,float rightOf)
        {
            Vector3 up=Vector3.up,near=Vector3.back,right=Vector3.right;Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);bool split=!float.IsNaN(left);const float y0=.744f,z0=.674f;
            // Beside a tall screen the middle ones make room.
            float a=split?Math.Max(-.135f,left-.028f):-.045f,b=split?rightOf+.028f:.105f;
            if(style.Vents==CarStyle.Vent.Slot)
            {
                foreach(var (x0,x1) in new[]{(-.665f,-.585f),(split?rightOf+.010f:-.120f,.665f)})
                {
                    float half=(x1-x0)*.5f,m=(x0+x1)*.5f;Tile(kit,Metal,V(m,y0,z0),right,up,near,half+.0025f,.0125f,-.012f,.0065f,.0012f,8);Tile(kit,Black,V(m,y0,z0),right,up,near,half,.0100f,-.010f,.0068f,.0004f,8);for(float x=x0+.010f;x<x1-.004f;x+=.018f)kit[Gloss].Box(x-.0008f,x+.0008f,y0-.009f,y0+.009f,z0-.0105f,z0-.004f,true);
                }
                return;
            }
            foreach(float x in new[]{-.622f,a,b,.622f})
            {
                var c=V(x,y0,z0);
                if(style.Vents==CarStyle.Vent.Round)
                {
                    c.y=y0-.004f;kit[Black].Rod(c+Vector3.forward*.02f,c+near*.004f,.034f,.0325f,32,false);kit[Metal].Rod(c+near*.004f,c+near*.010f,.0325f,.0295f,32,false);kit[Black].Rod(c,c+near*.003f,.0300f,.0300f,32);
                    for(int k=0;k<6;k++){double t=k*Math.PI/3;var o=new Vector3((float)Math.Cos(t),(float)Math.Sin(t),0);kit[Gloss].Rod(c+o*.007f+near*.006f,c+o*.0290f+near*.006f,.0016f,.0022f,6);}
                    kit[style.TrimMetal>0?Metal:Wood].Rod(c+near*.002f,c+near*.011f,.0085f,.0070f,18);
                }
                else
                {
                    bool tall=style.Vents==CarStyle.Vent.Tall;float w=tall?.0165f:.036f,h=tall?.036f:.0190f;if(tall)c.y-=.004f;
                    Tile(kit,style.Rich?Metal:Black,c,right,up,near,w+.003f,h+.003f,-.012f,.0070f,.0015f,8);Tile(kit,Gloss,c,right,up,near,w,h,-.010f,.0074f,.0004f,10);
                    int n=tall?6:3;for(int k=0;k<n;k++){float y=c.y+(k-(n-1)*.5f)*(2*h/(n+.6f));kit[Lining].Box(c.x-w+.003f,c.x+w-.003f,y-.0012f,y+.0012f,z0-.0120f,z0-.0070f,true);}
                    Tile(kit,Metal,c,right,up,near,.0045f,.0060f,0,.0140f,.0012f,4);
                }
            }
        }
        // Three great knobs, a row of keys, or switches to flip.
        private static void Air(Kit kit,CarStyle style,Vector3 at,bool small)
        {
            Vector3 up=Vector3.up,near=Vector3.back,right=Vector3.right;
            if(style.Climate==CarStyle.Air.Glass&&!small){Climate(kit,at);return;}
            if(style.Climate==CarStyle.Air.Knobs&&!small)
            {
                Tile(kit,Black,at,right,up,near,.1450f,.0440f,-.012f,.0070f,.0025f,6);
                for(int k=-1;k<=1;k++)
                {
                    var c=at+right*(k*.092f)+near*.007f;kit[Gloss].Rod(c,c+near*.003f,.0340f,.0335f,36);kit[style.Rich?Metal:Wood].Rod(c+near*.003f,c+near*.006f,.0275f,.0265f,32,false);kit[Black].Rod(c+near*.003f,c+near*.022f,.0245f,.0215f,28);kit[Mark].Rod(c+near*.0224f+up*.008f,c+near*.0224f+up*.018f,.0011f,.0011f,6);
                    for(int m=0;m<11;m++){double a=Math.PI*(1.25-.15*m);var o=new Vector3((float)Math.Cos(a),(float)Math.Sin(a),0);kit[k==-1&&m<5?Glow:k==-1&&m>6?Red:Mark].Rod(c+o*.0292f+near*.0034f,c+o*.0318f+near*.0034f,.0007f,.0007f,5);}
                }
                return;
            }
            float w=small?.095f:.140f;
            if(style.Climate==CarStyle.Air.Toggles||small)
            {
                // Between bars, each with a lamp over it.
                Tile(kit,Metal,at,right,up,near,w,small?.0215f:.0300f,-.012f,.0060f,.0015f,8);Tile(kit,Black,at,right,up,near,w-.003f,small?.0190f:.0275f,-.010f,.0066f,.0008f,8);int n=small?6:8;
                for(int k=0;k<n;k++){float x=at.x+(k-(n-1)*.5f)*(2*w-.022f)/n;var c=new Vector3(x,at.y-.003f,at.z-.0066f);Tile(kit,Metal,c,right,up,near,.0070f,.0110f,0,.0095f,.0030f,4);Tile(kit,k==n/2?Red:k%3==0?Glow:Mark,c+up*.0145f,right,up,near,.0040f,.0009f,0,.0006f,.0001f,4);}
                return;
            }
            Tile(kit,Black,at,right,up,near,.1480f,.0420f,-.012f,.0070f,.0020f,8);Tile(kit,Gloss,at+up*.018f,right,up,near,.0600f,.0165f,0,.0078f,.0006f,10);
            foreach(int s in new[]{-1,1}){DigitIn(kit,Mark,2,at.x+s*.034f-.007f,at.y+.018f,at.z-.0081f,.0040f,.0080f);DigitIn(kit,Mark,s<0?1:2,at.x+s*.034f+.007f,at.y+.018f,at.z-.0081f,.0040f,.0080f);}for(int k=0;k<5;k++)kit[k<3?Glow:Mark].Quad(new Vector3(at.x-.012f+k*.005f,at.y+.011f,at.z-.0081f),new Vector3(at.x-.012f+k*.005f,at.y+.014f+k*.0022f,at.z-.0081f),new Vector3(at.x-.009f+k*.005f,at.y+.014f+k*.0022f,at.z-.0081f),new Vector3(at.x-.009f+k*.005f,at.y+.011f,at.z-.0081f),near);
            for(int k=0;k<9;k++){float x=(k-4)*.0305f;Tile(kit,Gloss,at+right*x-up*.0200f+near*.007f,right,up,near,.0135f,.0105f,-.004f,.0050f,.0015f,5);Tile(kit,k==4?Red:Mark,at+right*x-up*.0190f+near*.012f,right,up,near,.0050f-(k%3)*.0012f,.0009f,0,.0003f,.0001f,4);}
            foreach(int s in new[]{-1,1})Tile(kit,Metal,at+right*(s*.110f)+up*.018f+near*.007f,right,up,near,.0260f,.0085f,-.004f,.0070f,.0020f,5);
        }
    }
}
