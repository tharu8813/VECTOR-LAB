using System;
using UnityEngine;

namespace VectorLab.Research
{
    // The shapes the cabin is dressed with: rounded strips and plates of wood, leather and metal.
    public static partial class CarCabin
    {
        public const string Wood="Cabin wood";
        // A strip from a to b with round ends: half its height, half its depth about the line, and how square it is.
        private static void Band(Kit kit,string name,Vector3 a,Vector3 b,Vector3 up,Vector3 outward,float high,float deep,double square=4)
        {
            float length=(b-a).magnitude,end=Math.Min(high,length*.5f);var way=(b-a).normalized;var p=new Vector3[12,20];
            for(int i=0;i<12;i++)
            {
                double t=i<5?i/4.0:i>6?(11-i)/4.0:1,round=Math.PI/2*t,size=.02+.98*Math.Sin(round);float at=(float)(end*(1-Math.Cos(round)));
                if(i>=5)at=length-at;if(i==5)at=length/3;if(i==6)at=length*2/3;
                for(int k=0;k<20;k++){double c=k*Math.PI/10;p[i,k]=a+way*at+up*(float)(high*size*Bow(Math.Sin(c),square))+outward*(float)(deep*Math.Min(1,.4+.6*size)*Bow(Math.Cos(c),square));}
            }
            kit[name].Loft(p);
        }
        // A plate that lies on a surface: half its sides, where its foot and its face are, and how round its edge is.
        private static void Tile(Kit kit,string name,Vector3 centre,Vector3 right,Vector3 up,Vector3 face,float w,float h,float low,float high,float edge,double square=6)
        {
            var steps=new[]{(0f,low),(0f,high-edge),(edge*.3f,high-edge*.3f),(edge,high),(Math.Min(w,h)*.999f,high)};var p=new Vector3[5,32];
            for(int i=0;i<5;i++)for(int k=0;k<32;k++)
            {double c=k*Math.PI/16;p[i,k]=centre+right*(float)((w-steps[i].Item1)*Bow(Math.Cos(c),square))+up*(float)((h-steps[i].Item1)*Bow(Math.Sin(c),square))+face*steps[i].Item2;}
            kit[name].Loft(p);
        }
        // A digit of seven strokes on the glass, seen from the seats.
        private static void Digit(Kit kit,int digit,float x,float y,float z,float w,float h)
        {
            int on=new[]{119,36,93,109,46,107,123,37,127,111}[digit];const float t=.0007f;
            void Stroke(int bit,float x0,float x1,float y0,float y1){if((on>>bit&1)!=0)kit[Mark].Quad(new Vector3(x0-t,y0-t,z),new Vector3(x0-t,y1+t,z),new Vector3(x1+t,y1+t,z),new Vector3(x1+t,y0-t,z),Vector3.back);}
            Stroke(0,x-w,x+w,y+h,y+h);Stroke(1,x-w,x-w,y,y+h);Stroke(2,x+w,x+w,y,y+h);Stroke(3,x-w,x+w,y,y);Stroke(4,x-w,x-w,y-h,y);Stroke(5,x+w,x+w,y-h,y);Stroke(6,x-w,x+w,y-h,y-h);
        }
        // A thread along a line, stitch after stitch.
        private static void Seam(Kit kit,Vector3 a,Vector3 b)
        {
            float length=(b-a).magnitude;var way=(b-a).normalized;
            for(float t=0;t+.0055f<length;t+=.009f)kit[Thread].Rod(a+way*t,a+way*(t+.0055f),.0009f,.0009f,4,false);
        }
        // Wood across the whole dashboard with a line of light under it, a slim slot for the air, leather in front of the knees.
        private static void Dashboard(Kit kit)
        {
            Vector3 up=Vector3.up,near=Vector3.back,right=Vector3.right;Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
            Band(kit,Metal,V(-.672f,.802f,.690f),V(.672f,.802f,.690f),up,near,.0325f,.0075f,5);Band(kit,Wood,V(-.669f,.802f,.690f),V(.669f,.802f,.690f),up,near,.0300f,.0105f,5);
            Band(kit,Glow,V(-.660f,.7655f,.684f),V(.660f,.7655f,.684f),up,near,.0014f,.0050f);
            foreach(var (x0,x1) in new[]{(-.665f,-.585f),(-.120f,.665f)})
            {
                float half=(x1-x0)*.5f,middle=(x0+x1)*.5f;Tile(kit,Metal,V(middle,.744f,.674f),right,up,near,half+.0025f,.0145f,-.012f,.0065f,.0012f,8);Tile(kit,Black,V(middle,.744f,.674f),right,up,near,half,.0120f,-.010f,.0068f,.0004f,8);
                // Blades across and along the air.
                for(float x=x0+.008f;x<x1-.004f;x+=.0135f)kit[Gloss].Box(x-.0006f,x+.0006f,.7335f,.7545f,.6635f,.6700f,true);
                kit[Metal].Box(x0+.006f,x1-.006f,.7432f,.7448f,.6620f,.6660f,true);
                for(float x=x0+.04f;x<x1;x+=.235f)Tile(kit,Metal,V(x,.744f,.664f),right,up,near,.0060f,.0050f,-.002f,.0065f,.0012f,4);
            }
            foreach(var (x0,x1) in new[]{(-.665f,-.605f),(.222f,.665f)})
            {
                Band(kit,Leather,V(x0,.6985f,.6655f),V(x1,.6985f,.6655f),up,near,.0265f,.0150f,3.4);Seam(kit,V(x0+.014f,.7185f,.6525f),V(x1-.014f,.7185f,.6525f));
            }
            Seam(kit,V(.20f,.8803f,.755f),V(.66f,.8803f,.755f));
            Climate(kit,V(.05f,.664f,.668f));
            // Glove box: the gap round its lid, and its handle.
            {
                float z(float y)=>.6805f-(y-.60f)*.21f-.0008f;const float l=.26f,r=.64f,lo=.562f,hi=.660f;
                foreach(float y in new[]{lo,hi})kit[Gloss].Quad(V(l,y-.0016f,z(y-.0016f)),V(l,y+.0016f,z(y+.0016f)),V(r,y+.0016f,z(y+.0016f)),V(r,y-.0016f,z(y-.0016f)),near);
                foreach(float x in new[]{l,r})kit[Gloss].Quad(V(x-.0016f,lo,z(lo)),V(x-.0016f,hi,z(hi)),V(x+.0016f,hi,z(hi)),V(x+.0016f,lo,z(lo)),near);
                Band(kit,Metal,V(.400f,.645f,z(.645f)),V(.500f,.645f,z(.645f)),up,near,.0042f,.0075f);
            }
        }
        // One sheet of dark glass with two turning rings and what it shows.
        private static void Climate(Kit kit,Vector3 at)
        {
            Vector3 up=Vector3.up,near=Vector3.back,right=Vector3.right;Tile(kit,Metal,at,right,up,near,.1525f,.0475f,-.012f,.0095f,.0015f,7);Tile(kit,Gloss,at,right,up,near,.1505f,.0455f,-.010f,.0110f,.0012f,7);
            float z=at.z-.0114f;void Bar(string name,float x0,float x1,float y0,float y1)=>kit[name].Quad(new Vector3(at.x+x0,at.y+y0,z),new Vector3(at.x+x0,at.y+y1,z),new Vector3(at.x+x1,at.y+y1,z),new Vector3(at.x+x1,at.y+y0,z),near);
            foreach(int s in new[]{-1,1})
            {
                var c=at+right*(s*.115f)+near*.010f;kit[Metal].Rod(c,c+near*.017f,.0235f,.0225f,36,false);kit[Metal].Rod(c+near*.017f,c+near*.0185f,.0225f,.0205f,36,false);kit[Gloss].Rod(c+near*.010f,c+near*.0180f,.0206f,.0206f,36);
                for(int k=0;k<36;k++){double a=k*Math.PI/18;var o=new Vector3((float)Math.Cos(a),(float)Math.Sin(a),0);kit[Black].Rod(c+o*.02345f+near*.003f,c+o*.0227f+near*.0155f,.0005f,.0005f,4,false);}
                // Degrees in the middle of each ring.
                Digit(kit,2,c.x-.0048f,c.y,c.z-.0184f,.0028f,.0050f);Digit(kit,s<0?2:3,c.x+.0048f,c.y,c.z-.0184f,.0028f,.0050f);
            }
            // How strong the air blows, where it goes, and the warning lights.
            for(int k=0;k<7;k++)Bar(k<4?Mark:Black,-.036f+k*.0105f,-.029f+k*.0105f,-.002f,.002f+k*.0011f);
            for(int k=0;k<6;k++){float x=-.0625f+k*.025f;Bar(Mark,x-.0042f,x+.0042f,-.0275f,-.0262f);Bar(Mark,x-.0042f+(k%3)*.0012f,x+.0042f-(k%2)*.0020f,-.0238f,-.0225f);if(k>0)Bar(Black,x-.0128f,x-.0122f,-.031f,-.019f);}
            {
                Vector3 A=new Vector3(at.x-.0095f,at.y+.0200f,z),B=new Vector3(at.x,at.y+.0365f,z),C=new Vector3(at.x+.0095f,at.y+.0200f,z);
                foreach(var (p,q) in new[]{(A,B),(B,C),(C,A)})kit[Red].Rod(p,q,.0011f,.0011f,5);
            }
        }
        // Wood and glass round the lever, holders with a ring of light, and a padded lid to lean on.
        private static void Console(Kit kit,float y,float arm,CarStyle style)
        {
            Vector3 up=Vector3.up,ahead=Vector3.forward,right=Vector3.right;Vector3 V(float x,float h,float z)=>new Vector3(x,h,z);
            Tile(kit,Metal,V(0,y,.365f),right,ahead,up,.0925f,.2400f,-.01f,.0032f,.0014f,9);Tile(kit,Wood,V(0,y,.365f),ahead,right,up,.2375f,.0900f,-.01f,.0046f,.0014f,9);
            Tile(kit,Metal,V(0,y,.230f),right,ahead,up,.0745f,.0965f,-.01f,.0056f,.0008f,7);Tile(kit,Gloss,V(0,y,.230f),right,ahead,up,.0730f,.0950f,-.01f,.0062f,.0008f,7);
            Tile(kit,Black,V(0,y,.260f),right,ahead,up,.0140f,.0660f,0,.0075f,.0006f,4);
            // P, R, N and D are only marks beside the gate.
            for(int k=0;k<4;k++){float z=.26f+(k-1.5f)*LeverStep;Tile(kit,k==1?Red:Mark,V(.025f,y,z),right,ahead,up,.0036f,.0030f,0,.0066f,.0002f,4);}
            if(!style.Cups)for(int k=0;k<5;k++)
            {
                // Switches to flip, under little bars, instead of the holders.
                float x=(k-2)*.030f;Tile(kit,Black,V(x,y,.45f),right,ahead,up,.0120f,.0260f,0,.0060f,.0010f,4);kit[Metal].Rod(V(x,y+.004f,.45f),V(x,y+.026f,.45f+(k%2==0?.010f:-.010f)),.0030f,.0045f,10);if(k<4)kit[Metal].Rod(V(x+.015f,y,.45f),V(x+.015f,y+.020f,.45f),.0016f,.0016f,6);
            }
            if(style.Cups)foreach(float z in new[]{.405f,.505f})
            {
                // The collar stands up, so that one looks down into it: outside, lip, inside with the light at its foot, bottom.
                var c=V(0,y+.004f,z);Vector3[,] Turned(params (float Radius,float High)[] line)
                {var p=new Vector3[line.Length,40];for(int i=0;i<line.Length;i++)for(int k=0;k<40;k++){double a=k*Math.PI/20;p[i,k]=c+new Vector3((float)Math.Cos(a),0,(float)Math.Sin(a))*line[i].Radius+up*line[i].High;}return p;}
                kit[Metal].Loft(Turned((.0470f,-.004f),(.0468f,.0110f),(.0458f,.0128f),(.0440f,.0130f),(.0430f,.0122f)));
                Inward(kit[Black],Turned((.0430f,.0122f),(.0418f,.0040f)),c);Inward(kit[Glow],Turned((.0418f,.0040f),(.0412f,.0022f)),c);kit[Black].Rod(c,c+up*.0020f,.0418f,.0418f,40);
                for(int k=0;k<3;k++){double a=k*2*Math.PI/3+.5;var o=new Vector3((float)Math.Cos(a),0,(float)Math.Sin(a));kit[Gloss].Rod(c+o*.034f,c+o*.034f+up*.0085f,.0045f,.0040f,8);}
            }
            foreach(int s in new[]{-1,1})for(int k=0;k<3;k++){float z=.20f+k*.045f;Tile(kit,Black,V(s*.053f,y,z),right,ahead,up,.0125f,.0155f,0,.0095f,.0014f,4);Tile(kit,Mark,V(s*.053f,y,z),right,ahead,up,.0040f,.0008f,0,.0098f,.0001f,4);}
            // Parking brake.
            Tile(kit,Metal,V(0,y,.156f),right,ahead,up,.0200f,.0125f,0,.0100f,.0014f,4);Tile(kit,Red,V(0,y,.156f),right,ahead,up,.0070f,.0010f,0,.0104f,.0001f,4);
            // The lid opens in the middle.
            if(!style.Rest)
            {
                // An open box with a rubber floor.
                foreach(int s in new[]{-1,1})Tile(kit,Black,V(s*.082f,arm,-.112f),right,ahead,up,.0060f,.1700f,-.012f,.0220f,.0020f,8);foreach(float z in new[]{-.276f,.052f})Tile(kit,Black,V(0,arm,z),right,ahead,up,.0820f,.0060f,-.012f,.0220f,.0020f,8);
                Tile(kit,Lining,V(0,arm,-.112f),right,ahead,up,.0780f,.1600f,-.012f,.0030f,.0010f,8);return;
            }
            foreach(int s in new[]{-1,1})
            {
                Tile(kit,Leather,V(s*.0505f,arm,-.112f),right,ahead,up,.0490f,.1700f,-.012f,.0200f,.0100f,9);
                foreach(float x in new[]{.0125f,.0885f})Seam(kit,V(s*x,arm+.0203f,-.255f),V(s*x,arm+.0203f,.032f));
            }
            Tile(kit,Metal,V(0,arm,.0575f),right,ahead,up,.0150f,.0060f,-.012f,.0140f,.0020f,4);
        }
        // The inside of a round wall about a middle.
        private static void Inward(MapBuilder on,Vector3[,] p,Vector3 middle)
        {
            int n=p.GetLength(1);Vector3 To(int i,int k){var d=middle-p[i,k];d.y=0;return d.normalized;}
            for(int i=0;i+1<p.GetLength(0);i++)for(int k=0;k<n;k++){int q=(k+1)%n;on.Smooth(p[i,k],p[i,q],p[i+1,q],p[i+1,k],To(i,k),To(i,q),To(i+1,q),To(i+1,k));}
        }
        // Wood, light and leather along a door from z0 to z1. Wall: how far out it is at a height.
        private static void DoorSkin(Kit kit,int s,float z0,float z1,Func<float,float,float> wall,CarStyle style)
        {
            Vector3 up=Vector3.up,inward=new Vector3(-s,0,0);Vector3 V(float y,float z,float off){float w=wall(y,z);return new Vector3(s*((float.IsNaN(w)?.84f:w)-off),y,z);}
            void Strip(string name,float y,float high,float deep,float cut,float off=0,double square=4)=>Band(kit,name,V(y,z0+cut,off),V(y,z1-cut,off),up,inward,high,deep,square);
            // Without leather only a coloured strip, in the plainest cars.
            if(!style.Rich){Strip(Wood,.735f,.0120f,.0070f,.05f,0,3);return;}
            Strip(Metal,.752f,.0205f,.0085f,0,0,5);Strip(Wood,.752f,.0182f,.0110f,.0025f,0,5);Strip(Glow,.7270f,.0013f,.0100f,.012f);
            Strip(Leather,.6945f,.0275f,.0160f,.004f,0,3.4);Seam(kit,V(.7135f,z0+.02f,.0140f),V(.7135f,z1-.02f,.0140f));
        }
    }
}
