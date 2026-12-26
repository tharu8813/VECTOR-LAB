using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace VectorLab.Research
{
    // Every larger drop on the windows of a car, one by one. Rain lands and drops
    // grow until weight, wind or the push of the drive breaks the grip of the
    // glass; then they run in fits and starts, swallow others, leave beads behind
    // and stop when they have become too small. The fine ones between them are
    // only drawn, except where a drop has run and taken them along.
    public sealed class GlassDrops
    {
        [StructLayout(LayoutKind.Sequential)]public struct Drop{public float X,Y,R,Seed,Vx,Vy,Way,Next;}
        // First and number of the drops that touch a cell; how clean a drop has swept it, 0 to 1.
        [StructLayout(LayoutKind.Sequential)]public struct Cell{public uint Range;public float Swept;}
        public const int Most=6144,MostInCell=20;
        // Side of a cell and radius of a common drop that just runs down upright glass, m.
        public const float Side=.015f;
        private const float Common=.0026f,Smallest=.00035f,Largest=.0055f;
        // Push that the glass holds for that drop, m/s2; share of it once it runs; speed for each m/s2 beyond.
        private const float Grip=8,Sliding=.8f,Runs=.018f,Fastest=.8f,Wind=.038f;
        // The windscreen is seen at a flat angle, where the height of a drop makes it look longer up the glass.
        public const float Tall=2.3f;

        public readonly Drop[] Drops=new Drop[Most];
        public int Count { get; private set; }
        public readonly Cell[] Cells;
        public readonly int[] Touching=new int[Most*6];
        public int Touches { get; private set; }
        // Of every window: lower left corner on its marks, columns, first cell; rows.
        public readonly Vector4[] Panes=new Vector4[8];
        public readonly float[] Rows=new float[8];
        public int Windows=>right.Length;

        private readonly byte[] pane=new byte[Most];
        private readonly bool[] glass;
        private readonly Vector3[] right,up;
        private readonly float[] wind,flat;
        private readonly int[] first,columns,rows;
        private readonly float[] lowX,lowY,due;
        private readonly int[] held;
        private readonly int front=-1;
        private uint random=2463534242;
        private float time,sweep;
        private int way,wiped;

        public GlassDrops(CarModel car)
        {
            int n=Math.Min(8,car.Windows.Length);right=new Vector3[n];up=new Vector3[n];wind=new float[n];flat=new float[n];
            first=new int[n];columns=new int[n];rows=new int[n];lowX=new float[n];lowY=new float[n];due=new float[n];held=new int[n];
            var part=car.Glass;int all=0;
            for(int i=0;i<n;i++)
            {
                var c=car.Windows[i].Corners;right[i]=((c[1]-c[0])+(c[2]-c[3])).normalized;
                var rise=(c[3]-c[0])+(c[2]-c[1]);up[i]=(rise-right[i]*Vector3.Dot(rise,right[i])).normalized;
                bool side=Math.Abs(right[i].z)>.6f;var middle=(c[0]+c[1]+c[2]+c[3])*.25f;
                // The rear window lies in the wake of the roof.
                wind[i]=side?.8f:middle.z>0?1:.15f;flat[i]=(float)Math.Sqrt(Math.Max(0,1-up[i].y*up[i].y-right[i].y*right[i].y));
                if(car.Windows[i].Laminated&&front<0)front=i;
                float x0=9,x1=-9,y0=9,y1=-9;
                for(int v=0;v<part.Pane.Length;v++)if(part.Pane[v]==i){x0=Math.Min(x0,part.U[v]);x1=Math.Max(x1,part.U[v]);y0=Math.Min(y0,part.V[v]);y1=Math.Max(y1,part.V[v]);}
                if(x1<x0){x0=x1=y0=y1=0;}
                lowX[i]=x0;lowY[i]=y0;columns[i]=(int)((x1-x0)/Side)+1;rows[i]=(int)((y1-y0)/Side)+1;first[i]=all;all+=columns[i]*rows[i];
                Panes[i]=new Vector4(x0,y0,columns[i],first[i]);Rows[i]=rows[i];
            }
            Cells=new Cell[Math.Max(1,all)];glass=new bool[Cells.Length];
            // Cells whose middle lies on the glass.
            foreach(var group in part.Groups)for(int i=0;i<group.Indices.Length;i+=3)
            {
                int a=group.Indices[i],b=group.Indices[i+1],c=group.Indices[i+2],w=part.Pane[a];if(w>=n)continue;
                float ax=part.U[a],ay=part.V[a],bx=part.U[b]-ax,by=part.V[b]-ay,cx=part.U[c]-ax,cy=part.V[c]-ay,d=bx*cy-by*cx;if(Math.Abs(d)<1e-10f)continue;
                int u0=Column(w,ax+Math.Min(0,Math.Min(bx,cx))),u1=Column(w,ax+Math.Max(0,Math.Max(bx,cx))),v0=Row(w,ay+Math.Min(0,Math.Min(by,cy))),v1=Row(w,ay+Math.Max(0,Math.Max(by,cy)));
                for(int y=v0;y<=v1;y++)for(int x=u0;x<=u1;x++)
                {
                    float px=lowX[w]+(x+.5f)*Side-ax,py=lowY[w]+(y+.5f)*Side-ay,p=(px*cy-py*cx)/d,q=(bx*py-by*px)/d;
                    if(p>=-.001f&&q>=-.001f&&p+q<=1.001f)glass[first[w]+y*columns[w]+x]=true;
                }
            }
        }
        public int Pane(int drop)=>pane[drop];
        // Speed of a drop in the car's own axes.
        public Vector3 Velocity(int drop)=>right[pane[drop]]*Drops[drop].Vx+up[pane[drop]]*Drops[drop].Vy;
        public void Clear(){Count=0;Array.Clear(due,0,due.Length);for(int i=0;i<Cells.Length;i++)Cells[i]=default;Touches=0;sweep=0;way=wiped=0;}

        // Rain 0 to 1; speed ahead in m/s; speeding up ahead and to the right in m/s2; place of the wipers 0 to 1.
        public void Step(float dt,float rain,float speed,float ahead,float toRight,float wipers)
        {
            if(!(dt>0))return;
            dt=Math.Min(dt,.1f);if(Count==0&&rain<=0&&Touches==0){sweep=wipers;return;}
            ahead=Bound(ahead,12);toRight=Bound(toRight,12);
            int parts=(int)Math.Ceiling(dt*50);float part=dt/parts,from=sweep;
            for(int i=1;i<=parts;i++){Move(part,rain,speed,ahead,toRight);Wipe(from+(wipers-from)*i/parts);Pack();Sort();}
        }
        private void Move(float dt,float rain,float speed,float ahead,float toRight)
        {
            time+=dt;float air=-Wind*speed*Math.Abs(speed),fades=(float)Math.Exp(-dt*(.2f+.8f*rain)),ease=1-(float)Math.Exp(-dt*12);
            for(int i=0;i<Cells.Length;i++)Cells[i].Swept*=fades;
            int before=Count;
            for(int i=0;i<before;i++)
            {
                ref var d=ref Drops[i];if(d.R<=0)continue;
                int w=pane[i];d.R=Math.Min(Largest,d.R+(rain>0?.00012f*rain*Math.Min(.6f,Open(w,speed))/(1+.015f*Math.Abs(speed)):-.00012f)*dt);if(d.R<Smallest){d.R=0;continue;}
                float size=d.R/Common,gust=1+.3f*(float)Math.Sin(time*(7+5*d.Seed)+d.Seed*40+d.X*9);
                // Weight and the drive push the whole drop, the wind only its surface.
                var push=new Vector3(-toRight,-9.81f,-ahead);float blow=air*wind[w]*gust/size;
                float x=Vector3.Dot(push,right[w])+right[w].z*blow,y=Vector3.Dot(push,up[w])+up[w].z*blow;
                // The wind parts in the middle of the windscreen.
                if(w==front)x+=-blow*.35f*Bound((d.X-lowX[w])/(columns[w]*Side)*2-1,1);
                float all=(float)Math.Sqrt(x*x+y*y),v=(float)Math.Sqrt(d.Vx*d.Vx+d.Vy*d.Vy);int cell=At(w,d.X,d.Y);
                // Glass is never equally clean: here a drop hangs on, there it slips.
                float hold=Grip/(size*size)*(.4f+1.3f*Chance((int)Math.Floor(d.X*190),(int)Math.Floor(d.Y*190),w))*(v>.004f?Sliding:1);
                if(cell>=0)hold*=1-.3f*Cells[cell].Swept;
                float tx=0,ty=0;
                if(all>hold)
                {
                    float run=Math.Min(Fastest,(all-hold)*Runs*size*(float)Math.Sqrt(size));x/=all;y/=all;
                    // It winds along the glass, and likes to follow where another one ran.
                    float bend=(Smooth(d.X*70,d.Y*70,w)-.5f)*1.5f,reach=d.R+Side*.7f;int l=At(w,d.X+(x*1.5f-y)*reach,d.Y+(y*1.5f+x)*reach),r=At(w,d.X+(x*1.5f+y)*reach,d.Y+(y*1.5f-x)*reach);
                    if(l>=0&&r>=0)bend+=Bound(Cells[l].Swept-Cells[r].Swept,.6f)*.7f;
                    bend*=1-.6f*Math.Min(1,run*2);
                    tx=(x-y*bend)*run;ty=(y+x*bend)*run;
                }
                d.Vx+=(tx-d.Vx)*ease;d.Vy+=(ty-d.Vy)*ease;v=(float)Math.Sqrt(d.Vx*d.Vx+d.Vy*d.Vy);
                if(v<.002f){d.Vx=d.Vy=0;if((i+(int)(time*50))%8==0)Meet(i,cell);continue;}
                float went=v*dt;d.X+=d.Vx*dt;d.Y+=d.Vy*dt;d.Way+=went;cell=At(w,d.X,d.Y);
                if(cell<0){d.R=0;continue;}
                // Takes the fine drops along, wets the glass behind and leaves beads there.
                float volume=d.R*d.R*d.R;volume+=went*2*d.R*.00003f*(1-Cells[cell].Swept)*(rain>0?1:.3f)-volume*went*2.2f;
                Cells[cell].Swept=Math.Max(Cells[cell].Swept,Math.Min(1,d.R/.002f));
                if(d.Way>d.Next)
                {
                    float bead=d.R*(.2f+.22f*Next());d.Way=0;d.Next=.003f+.011f*Next()+d.R;
                    if(bead>Smallest&&Count<Most-64){float off=(Next()-.5f)*d.R*.5f;if(Add(w,d.X-d.Vx/v*(d.R*1.7f+bead)-d.Vy/v*off,d.Y-d.Vy/v*(d.R*1.7f+bead)+d.Vx/v*off,bead))volume-=bead*bead*bead;}
                }
                d.R=volume>0?(float)Math.Pow(volume,1/3.0):0;if(d.R<Smallest){d.R=0;continue;}
                Meet(i,cell);
            }
            if(rain<=0)return;
            // Every window has room of its own, so that a slow one does not take it all.
            Array.Clear(held,0,held.Length);for(int i=0;i<Count;i++)held[pane[i]]++;
            for(int w=0;w<right.Length;w++)
            {
                due[w]+=dt*rain*(110+7*Math.Min(30,Math.Abs(speed)))*Open(w,speed)*columns[w]*rows[w]*Side*Side;
                while(due[w]>1)
                {
                    due[w]--;float x=lowX[w]+Next()*columns[w]*Side,y=lowY[w]+Next()*rows[w]*Side,k=Next();int cell=At(w,x,y);
                    if(cell<0||Count>=Most-256||held[w]>(w==front?1500:900)*columns[w]*rows[w]*Side*Side)continue;
                    if(Add(w,x,y,.0006f+.0016f*k*k))Meet(Count-1,cell);
                }
            }
        }
        // Water of the washer, for so many seconds, over the field of both wipers.
        public void Spray(float seconds)
        {
            if(front<0||!(seconds>0))return;
            for(int k=(int)Math.Ceiling(Math.Min(.1f,seconds)*3000);k>0&&Count<Most-256;k--)
            {
                var b=CarControls.Blades[k%2];b.At(Next(),.25f+.7f*(float)Math.Sqrt(Next()),out float x,out float y);
                if(At(front,x,y)>=0)Add(front,x,y,.0011f+.0026f*Next()*Next());
            }
        }
        // How much rain a window catches.
        private float Open(int w,float speed)=>w==front?.25f+.5f*flat[w]+.06f*Math.Max(0,speed):wind[w]>.5f?.45f+.02f*Math.Abs(speed):(.25f+.5f*flat[w])/(1+.1f*Math.Abs(speed));
        // Two drops that touch are one.
        private void Meet(int i,int cell)
        {
            if(cell<0)return;
            ref var d=ref Drops[i];uint range=Cells[cell].Range;int from=(int)(range>>8),to=from+(int)(range&255);
            for(int k=from;k<to;k++)
            {
                int j=Touching[k];if(j==i||pane[j]!=pane[i])continue;
                ref var o=ref Drops[j];if(o.R<=0)continue;
                float x=o.X-d.X,y=o.Y-d.Y,near=(d.R+o.R)*.92f;if(x*x+y*y>near*near)continue;
                float a=d.R*d.R*d.R,b=o.R*o.R*o.R,sum=a+b,share=b/sum;
                if(b>a){d.Seed=o.Seed;d.Way=o.Way;d.Next=o.Next;}
                d.X+=x*share;d.Y+=y*share;d.Vx+=(o.Vx-d.Vx)*share;d.Vy+=(o.Vy-d.Vy)*share;
                d.R=Math.Min(Largest,(float)Math.Pow(sum,1/3.0));o.R=0;
            }
        }
        // The blades take all drops between their last place and this one, and leave a row where they turn back.
        private void Wipe(float now)
        {
            float low=Math.Min(sweep,now)-.012f,high=Math.Max(sweep,now)+.012f;int turn=now>sweep?1:now<sweep?-1:0;
            if(turn==0||front<0)return;
            for(int i=0;i<Count;i++)
            {
                if(pane[i]!=front||Drops[i].R<=0)continue;
                foreach(var b in CarControls.Blades)
                {
                    float x=b.Along-Drops[i].X,y=Drops[i].Y-b.Up,r=(float)Math.Sqrt(x*x+y*y);if(r<b.Length*CarControls.Rubber||r>b.Length)continue;
                    float s=((float)Math.Atan2(y,x)-b.Rest)/b.Turn;if(s>low&&s<high){Drops[i].R=0;wiped++;break;}
                }
            }
            if(turn<0&&way>0&&sweep>.9f)
                foreach(var b in CarControls.Blades)
                    for(int k=Math.Min(26,wiped/6);k>0&&Count<Most-128;k--)
                    {b.At(Math.Min(1.04f,sweep+.03f),CarControls.Rubber+(1-CarControls.Rubber)*Next(),out float x,out float y);if(At(front,x,y)>=0)Add(front,x,y,.0007f+.0013f*Next());}
            if(turn!=way){way=turn;wiped=0;}
            sweep=now;
        }
        private bool Add(int w,float x,float y,float r)
        {
            if(Count>=Most||At(w,x,y)<0)return false;
            pane[Count]=(byte)w;Drops[Count++]=new Drop{X=x,Y=y,R=r,Seed=Next(),Next=.006f};return true;
        }
        private void Pack()
        {
            int n=0;for(int i=0;i<Count;i++)if(Drops[i].R>0){if(n!=i){Drops[n]=Drops[i];pane[n]=pane[i];}n++;}
            Count=n;
        }
        // Lists the drops of every cell, as they are drawn: drawn out when they run.
        private void Sort()
        {
            for(int i=0;i<Cells.Length;i++)Cells[i].Range=0;
            for(int i=0;i<Count;i++){Around(i,out int w,out int x0,out int x1,out int y0,out int y1);for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){ref uint n=ref Cells[first[w]+y*columns[w]+x].Range;if(n<MostInCell)n++;}}
            uint at=0;for(int i=0;i<Cells.Length;i++){uint n=Cells[i].Range;if(at+n>Touching.Length)n=0;Cells[i].Range=at<<8;at+=n;if(n==0)Cells[i].Range=at<<8;}
            Touches=(int)at;
            for(int i=0;i<Count;i++)
            {
                Around(i,out int w,out int x0,out int x1,out int y0,out int y1);
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
                {
                    int c=first[w]+y*columns[w]+x;ref uint range=ref Cells[c].Range;uint n=range&255,end=c+1<Cells.Length?Cells[c+1].Range>>8:at;
                    if((range>>8)+n>=end)continue;
                    Touching[(range>>8)+n]=i;range++;
                }
            }
        }
        public static float Stretch(float speed)=>Math.Min(1.8f,speed*14);
        private void Around(int i,out int w,out int x0,out int x1,out int y0,out int y1)
        {
            ref var d=ref Drops[i];w=pane[i];float v=(float)Math.Sqrt(d.Vx*d.Vx+d.Vy*d.Vy),r=d.R*1.2f,back=d.R*(Stretch(v)*1.3f);
            float x=v>0?-d.Vx/v*back:0,y=v>0?-d.Vy/v*back:0;
            x0=Column(w,d.X-r+Math.Min(0,x));x1=Column(w,d.X+r+Math.Max(0,x));r=d.R*(w==front?Tall:1.2f);y0=Row(w,d.Y-r+Math.Min(0,y));y1=Row(w,d.Y+r+Math.Max(0,y));
        }
        private int Column(int w,float x)=>Math.Max(0,Math.Min(columns[w]-1,(int)((x-lowX[w])/Side)));
        private int Row(int w,float y)=>Math.Max(0,Math.Min(rows[w]-1,(int)((y-lowY[w])/Side)));
        // Cell at a place, or -1 beside the glass.
        private int At(int w,float x,float y)
        {
            float u=(x-lowX[w])/Side,v=(y-lowY[w])/Side;if(!(u>=0&&v>=0&&u<columns[w]&&v<rows[w]))return -1;
            int c=first[w]+(int)v*columns[w]+(int)u;return glass[c]?c:-1;
        }
        private float Next(){random^=random<<13;random^=random>>17;random^=random<<5;return (random&0xffffff)/16777216f;}
        private static float Chance(int x,int y,int w){uint h=(uint)(x*374761393+y*668265263+w*69069);h=(h^(h>>13))*1274126177;return ((h^(h>>16))&0xffff)/65536f;}
        private static float Smooth(float x,float y,int w)
        {
            int a=(int)Math.Floor(x),b=(int)Math.Floor(y);x-=a;y-=b;x*=x*(3-2*x);y*=y*(3-2*y);
            float low=Chance(a,b,w+9)*(1-x)+Chance(a+1,b,w+9)*x,high=Chance(a,b+1,w+9)*(1-x)+Chance(a+1,b+1,w+9)*x;return low+(high-low)*y;
        }
        private static float Bound(float x,float most)=>float.IsNaN(x)?0:Math.Max(-most,Math.Min(most,x));
    }
}
