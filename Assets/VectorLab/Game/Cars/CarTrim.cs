using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VectorLab.Research
{
    // What covers the bare sheet metal round the windows, seen from the seats: linings of
    // the front pillars, frames, seals and sills of the doors, the corner at the mirror
    // with its small loudspeaker, the black edge of the windscreen and the foot of the mirror.
    public static partial class CarCabin
    {
        // Edges of a pane in order, in metres on the pane and in the car.
        public static List<int> Outline(CarModel.Part part,int pane)
        {
            var place=new Dictionary<Vector3,int>();var used=new Dictionary<(int,int),int>();var next=new Dictionary<int,List<int>>();
            int Key(int i){if(!place.TryGetValue(part.Vertices[i],out int k))place.Add(part.Vertices[i],k=i);return k;}
            foreach(var g in part.Groups)for(int i=0;i<g.Indices.Length;i+=3)
            {
                if(part.Pane[g.Indices[i]]!=pane)continue;
                for(int j=0;j<3;j++){int a=Key(g.Indices[i+j]),b=Key(g.Indices[i+(j+1)%3]);if(a==b)continue;var e=a<b?(a,b):(b,a);used[e]=used.TryGetValue(e,out int n)?n+1:1;}
            }
            void Add(int a,int b){if(!next.TryGetValue(a,out var l))next.Add(a,l=new List<int>());l.Add(b);}
            foreach(var e in used)if(e.Value==1){Add(e.Key.Item1,e.Key.Item2);Add(e.Key.Item2,e.Key.Item1);}
            var best=new List<int>();var done=new HashSet<int>();
            foreach(int start in next.Keys)
            {
                if(done.Contains(start))continue;var loop=new List<int>();int at=start;
                while(at>=0&&done.Add(at)){loop.Add(at);int to=-1;foreach(int k in next[at])if(!done.Contains(k)){to=k;break;}at=to;}
                if(loop.Count>best.Count)best=loop;
            }
            return best;
        }
        // The line of the pillar at the windscreen and at the door, from the dashboard to the roof; left side.
        private static readonly Vector3[] AtScreen=
        {
            new Vector3(-.735f,.835f,1.090f),new Vector3(-.722f,.890f,1.02f),new Vector3(-.710f,.930f,.960f),new Vector3(-.696f,.970f,.883f),new Vector3(-.682f,1.010f,.807f),new Vector3(-.668f,1.046f,.732f),new Vector3(-.653f,1.082f,.656f),new Vector3(-.636f,1.117f,.579f),
            new Vector3(-.619f,1.152f,.503f),new Vector3(-.599f,1.188f,.418f),new Vector3(-.572f,1.228f,.325f),new Vector3(-.540f,1.252f,.235f)
        };
        private static readonly Vector3[] AtDoor=
        {
            new Vector3(-.806f,.800f,1.010f),new Vector3(-.788f,.860f,.965f),new Vector3(-.772f,.910f,.905f),new Vector3(-.752f,.960f,.820f),new Vector3(-.735f,1.000f,.735f),new Vector3(-.720f,1.036f,.655f),new Vector3(-.702f,1.075f,.580f),new Vector3(-.684f,1.110f,.505f),
            new Vector3(-.664f,1.150f,.420f),new Vector3(-.645f,1.186f,.325f),new Vector3(-.630f,1.214f,.225f),new Vector3(-.616f,1.234f,.110f)
        };
        private static Vector3 Side(Vector3 p,int s)=>new Vector3(s<0?p.x:-p.x,p.y,p.z);
        private static void Pillars(Kit kit)
        {
            const int across=9;int n=AtScreen.Length;
            foreach(int s in new[]{-1,1})
            {
                var skin=new Vector3[n,across];var into=new Vector3(.76f,-.42f,-.49f);
                for(int i=0;i<n;i++)for(int k=0;k<across;k++)
                {
                    float t=k/(across-1f),bulge=(float)Math.Pow(Math.Sin(Math.PI*t),.6);
                    var a=AtScreen[i]+new Vector3(.010f,-.006f,-.010f);var b=AtDoor[i]+new Vector3(.030f,-.012f,-.004f);
                    // The upper end goes in behind the lining of the roof.
                    float end=Mathf.Clamp01((i-n+4)/3f);end*=end;skin[i,k]=Side(a+(b-a)*t+into*(.032f*bulge*(1-end))+new Vector3(-.012f,.034f,.006f)*end,s);
                }
                kit[Lining].Sheet(skin,Side(into,s));
                // Between the end of the dashboard and the door.
                kit[Lining].Quad(Side(new Vector3(-.64f,.838f,.79f),s),Side(new Vector3(-.64f,.838f,1.12f),s),Side(new Vector3(-.79f,.838f,1.12f),s),Side(new Vector3(-.845f,.838f,.79f),s),Vector3.up);
            }
        }
        // The black print round the windscreen: a solid edge, then rows of dots that get smaller.
        private static void Print(Kit kit,CarModel car)
        {
            var map=new WindscreenMap(car);if(!map.Found)return;var glass=car.Glass;var loop=Outline(glass,map.Pane);int n=loop.Count;if(n<8)return;
            var marks=new Vector3[n];for(int i=0;i<n;i++)marks[i]=new Vector3(glass.U[loop[i]],glass.V[loop[i]],0);
            float low=marks.Min(m=>m.y),high=marks.Max(m=>m.y),turn=0;for(int i=0;i<n;i++){var a=marks[i];var b=marks[(i+1)%n];turn+=a.x*b.y-b.x*a.y;}
            // A point so far inside the edge, evenly along it.
            var length=new float[n+1];for(int i=0;i<n;i++)length[i+1]=length[i]+(marks[(i+1)%n]-marks[i]).magnitude;
            Vector3 In(int i){var d=marks[(i+1)%n]-marks[i];d=new Vector3(-d.y,d.x,0)*(turn>0?1:-1);return d.normalized;}
            float Wide(Vector3 m)
            {
                float up=(m.y-low)/(high-low),top=Mathf.Clamp01((up-.93f)/.05f),foot=Mathf.Clamp01((.12f-up)/.08f);
                float middle=top*Mathf.Clamp01((.13f-Math.Abs(m.x))/.03f);return .026f+.016f*top+.032f*foot+.075f*middle;
            }
            Vector3 On(Vector3 m,float lift){map.At(m.x,m.y,glass.Vertices,glass.Normals,out var p,out var normal);if(normal.y<0)normal=normal*-1;return p-normal*lift;}
            void At(float s,out Vector3 edge,out Vector3 inward)
            {
                s=(s%length[n]+length[n])%length[n];int i=0;while(i<n-1&&s>length[i+1])i++;float t=(s-length[i])/Math.Max(1e-6f,length[i+1]-length[i]);
                edge=marks[i]+(marks[(i+1)%n]-marks[i])*t;var a=(In((i+n-1)%n)+In(i)).normalized;var b=(In(i)+In((i+1)%n)).normalized;inward=(a+(b-a)*t).normalized;
            }
            int steps=(int)(length[n]/.03f);var sheet=new Vector3[steps+1,4];
            for(int i=0;i<=steps;i++){At(length[n]*i/steps,out var e,out var d);float w=Wide(e);for(int k=0;k<4;k++)sheet[i,k]=On(e+d*(w*k/3f-.014f*(k==0?1:0)),.003f);}
            kit[Black].Sheet(sheet,new Vector3(0,-.5f,-.8f));
            const float pitch=.0056f;int dots=(int)(length[n]/pitch);
            for(int row=0;row<4;row++)for(int i=0;i<dots;i++)
            {
                At(length[n]*(i+.5f*(row%2))/dots,out var e,out var d);var c=e+d*(Wide(e)+.0018f+row*.0046f);float r=.0023f-row*.00045f;var on=new Vector3[4];
                for(int k=0;k<4;k++)on[k]=On(c+new Vector3(k==0?-r:k==2?r:0,k==1?r:k==3?-r:0,0),.003f);kit[Black].Quad(on[0],on[1],on[2],on[3],new Vector3(0,-.5f,-.8f));
            }
            // The slots that blow at the glass, on the shelf in front of it.
            Block(kit[Gloss],-.56f,.56f,.874f,.8800f,.945f,.985f);for(float x=-.555f;x<.555f;x+=.0125f)Block(kit[Black],x,x+.0045f,.876f,.8830f,.943f,.987f);
            // The foot of the mirror with the camera and the rain sensor, from the roof down the glass.
            float topMiddle=low;for(int i=0;i<n;i++){var a=marks[i];var b=marks[(i+1)%n];if(a.x<0!=b.x<0)topMiddle=Math.Max(topMiddle,a.y+(b.y-a.y)*(a.x/(a.x-b.x)));}
            const int rows=9,cols=11;var cover=new Vector3[rows,cols];
            for(int i=0;i<rows;i++)for(int k=0;k<cols;k++)
            {
                float t=i/(rows-1f),x=k/(cols-1f)*2-1,half=.060f-.016f*t,deep=(.034f*Mathf.Clamp01((1-t)/.16f)*(1-.25f*t))*(float)Math.Pow(Math.Max(0,1-x*x*x*x),.5);
                cover[i,k]=On(new Vector3(x*half,topMiddle+.012f-t*.135f,0),.0035f+deep);
            }
            kit[Black].Sheet(cover,new Vector3(0,-.5f,-.8f));
        }
        // Shell, frame and arm of the mirror under the roof, whose glass has that middle and those half sizes.
        public static CarModel.Part InnerMirror(Vector3 at,Vector3 normal,Vector3 right,Vector3 up,float wide,float high)
        {
            var kit=new Kit();const int round=40;
            // A rectangle with round corners, so much larger than the glass.
            Vector3[] Ring(float more,float radius,float deep)
            {
                var r=new Vector3[round+1];float w=wide+more-radius,h=high+more-radius;
                for(int i=0;i<=round;i++){int q=i%round/(round/4);double a=Math.PI/2*(q+(i%round%(round/4))/(round/4-1.0));float x=(q==0||q==3?w:-w)+radius*(float)Math.Cos(a),y=(q<2?h:-h)+radius*(float)Math.Sin(a);r[i]=at+right*x+up*y+normal*deep;}
                return r;
            }
            Vector3[,] Rows(params Vector3[][] rings){var p=new Vector3[round+1,rings.Length];for(int i=0;i<=round;i++)for(int k=0;k<rings.Length;k++)p[i,k]=rings[k][i];return p;}
            kit[Gloss].Sheet(Rows(Ring(-.0015f,.004f,.0008f),Ring(.0010f,.006f,.0024f),Ring(.0050f,.0095f,.0020f)),normal);
            kit[Black].Sheet(Rows(Ring(.0050f,.0095f,.0020f),Ring(.0068f,.011f,-.0030f),Ring(.0060f,.012f,-.0120f),Ring(-.0010f,.014f,-.0210f),Ring(-.0110f,.012f,-.0265f),Ring(-high+.0005f,.0004f,-.0285f)),normal*-1);
            // Behind the glass: hides the mist and the rain on the windscreen, which are drawn after it.
            Vector3 Corner(float x,float y)=>at+right*(x*wide)+up*(y*high)-normal*.0010f;kit[Gloss].Quad(Corner(-1,-1),Corner(1,-1),Corner(1,1),Corner(-1,1),normal);
            // The arm to the foot on the glass, with a joint at either end.
            var back=at-normal*.026f;var foot=new Vector3(at.x,1.222f,.478f);kit[Black].Rod(at-normal*.020f,back-normal*.007f,.0165f,.0125f,18);kit[Black].Rod(back,foot,.0082f,.0095f,14);kit[Black].Rod(foot,foot+new Vector3(0,.012f,.022f),.0165f,.0165f,18);
            // The tab against dazzle.
            var low=at-up*(high+.004f)-normal*.006f;kit[Black].Rod(low,low-up*.011f,.0055f,.0045f,12);
            return kit.Join(255);
        }
        public static CarModel.Part Trim(CarModel car){var kit=new Kit();if(!car.Plain)Pillars(kit);Print(kit,car);return kit.Join(255);}

        // Frame, seal and sill round the glass of a door, and the corner in front of it.
        public static CarModel.Part Frame(CarModel car,int panel)
        {
            if(panel<2||panel>5)return null;var glass=CarModel.Only(car.Glass,panel);if(glass==null)return null;
            int pane=-1;foreach(byte p in glass.Pane)if(p<car.Windows.Length){pane=p;break;}if(pane<0)return null;
            var loop=Outline(glass,pane);int n=loop.Count;if(n<(car.Plain?3:6))return null;int s=panel%2==0?-1:1;
            var c=car.Windows[pane].Corners;var into=Vector3.Cross(c[1]-c[0],c[3]-c[0]).normalized;if(into.x*s>0)into=into*-1;
            var middle=Vector3.zero;foreach(int i in loop)middle+=glass.Vertices[i]*(1f/n);
            var kit=new Kit();
            // Away from the glass, and into the cabin.
            float[,] frame={{-.022f,.002f},{-.026f,.014f},{-.022f,.030f},{-.010f,.042f},{.006f,.051f},{.044f,.052f},{.056f,.030f}},sill={{-.005f,.002f},{-.007f,.009f},{.001f,.013f},{.003f,.030f},{.011f,.038f},{.040f,.036f},{.075f,-.012f}};
            // Slim about the panes of the others, some of which have a bar between two windows.
            if(car.Plain)for(int k=0;k<7;k++){frame[k,0]*=.42f;frame[k,1]*=.42f;}
            var all=new Vector3[n+1,7];
            for(int i=0;i<=n;i++)
            {
                Vector3 p=glass.Vertices[loop[i%n]],a=glass.Vertices[loop[(i+n-1)%n]],b=glass.Vertices[loop[(i+1)%n]];
                var o=(Vector3.Cross((p-a).normalized,into)+Vector3.Cross((b-p).normalized,into)).normalized;if(Vector3.Dot(o,p-middle)<0)o=o*-1;
                float low=Mathf.Clamp01((-.55f-o.y)/.25f);
                for(int k=0;k<7;k++)all[i,k]=p+o*(frame[k,0]+(sill[k,0]-frame[k,0])*low)+into*(frame[k,1]+(sill[k,1]-frame[k,1])*low);
            }
            Vector3[,] Some(int from,int to){var r=new Vector3[n+1,to-from+1];for(int i=0;i<=n;i++)for(int k=from;k<=to;k++)r[i,k-from]=all[i,k];return r;}
            kit[Black].Sheet(Some(0,2),into);kit[Lining].Sheet(Some(2,6),into);
            if(panel<4)
            {
                // The corner that carries the mirror outside.
                const int up=7,on=9;var sheet=new Vector3[up,on];
                Vector3 g0=Side(new Vector3(-.777f,.914f,.585f),s),g1=Side(new Vector3(-.713f,1.052f,.622f),s),f0=Side(new Vector3(-.779f,.902f,.945f),s),f1=Side(new Vector3(-.718f,1.050f,.650f),s);
                Vector3 On(float x,float y){var l=g0+(g1-g0)*y;var r=f0+(f1-f0)*y;return l+(r-l)*x+into*(.046f+.006f*(float)Math.Sin(Math.PI*x)*(float)Math.Sin(Math.PI*Math.Min(1,y*1.2f)));}
                for(int i=0;i<up;i++)for(int k=0;k<on;k++)sheet[i,k]=On(k/(on-1f),i/(up-1f));
                kit[Black].Sheet(sheet,into);
                var at=On(.42f,.34f);kit[Metal].Rod(at-into*.004f,at+into*.0035f,.0300f,.0290f,28);kit[Black].Rod(at,at+into*.0042f,.0268f,.0268f,28);
                Vector3 e=(On(.6f,.34f)-at).normalized,h=Vector3.Cross(e,into).normalized;
                for(int ring=0;ring<4;ring++)for(int k=0;k<Math.Max(1,ring*6);k++){double a=2*Math.PI*k/Math.Max(1,ring*6);var q=at+(e*(float)Math.Cos(a)+h*(float)Math.Sin(a))*(ring*.0070f)+into*.0044f;kit[Gloss].Rod(q-into*.001f,q,.0021f,.0021f,6);}
            }
            return kit.Join((byte)panel);
        }
    }
}
