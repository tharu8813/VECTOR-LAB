using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // What is in the bag as it is laid out: the same things on one heap, what is used first in front, in rows to walk through.
    public static class BagGrid
    {
        public const int Columns=5;
        // The own umbrella always comes first; it is not one of the things that were bought.
        public static void Fill(List<TownItem> bag,TownItem own,List<(TownItem Item,int Count)> into)
        {
            into.Clear();if(own!=null)into.Add((own,1));
            for(int rank=0;rank<4;rank++)foreach(var item in bag)
            {
                if(Rank(item)!=rank)continue;int at=into.FindIndex(1<=into.Count&&own!=null?1:0,e=>e.Item==item);
                if(at<0)into.Add((item,1));else into[at]=(item,into[at].Count+1);
            }
        }
        // Umbrellas, food, drinks, the rest.
        public static int Rank(TownItem item)=>item.Umbrella?0:!item.Eaten?3:item.Drunk?2:1;
        // The next one that way. At the edge one stays; below a short last row one comes to its end.
        public static int Move(int at,int count,int across,int down)
        {
            if(count<=0)return 0;at=Math.Max(0,Math.Min(count-1,at));if(across!=0)return Math.Max(0,Math.Min(count-1,at+across));
            int to=at+down*Columns;if(to<0)return at;if(to<count)return to;return at/Columns<(count-1)/Columns?count-1:at;
        }
        // The first row shown so that the one in focus is seen.
        public static int Top(int top,int at,int rows){int row=at/Columns;return row<top?row:row>=top+rows?row-rows+1:top;}
    }

    // A small picture of a thing, worked out from its shape: seen from above at an angle, lit from the left, with nothing behind it.
    public static class ItemPicture
    {
        public delegate void Paint(float u,float v,out float r,out float g,out float b);
        // Four bytes for each point, the lowest row first. Positions, normals and pictures as in the mesh; z of the picture is its own light.
        public static byte[] Draw(IList<UnityEngine.Vector3> at,IList<UnityEngine.Vector3> normals,IList<UnityEngine.Vector3> uv,IList<int> triangles,int size,Paint paint)
        {
            const int fine=2;const double turn=.62,tilt=.46;int n=size*fine;var depth=new float[n*n];var colour=new float[n*n*3];for(int i=0;i<depth.Length;i++)depth[i]=float.MaxValue;
            double ct=Math.Cos(turn),st=Math.Sin(turn),cp=Math.Cos(tilt),sp=Math.Sin(tilt);
            // x to the right, y up, z away from the eye.
            void See(UnityEngine.Vector3 p,out double x,out double y,out double z){x=p.x*ct-p.z*st;double f=p.x*st+p.z*ct;y=p.y*cp+f*sp;z=f*cp-p.y*sp;}
            double x0=1e9,x1=-1e9,y0=1e9,y1=-1e9;foreach(var p in at){See(p,out double x,out double y,out _);x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);}
            double scale=n*.86/Math.Max(1e-6,Math.Max(x1-x0,y1-y0)),cx=(x0+x1)*.5,cy=(y0+y1)*.5;var sx=new double[3];var sy=new double[3];var sz=new double[3];
            for(int t=0;t+2<triangles.Count;t+=3)
            {
                for(int k=0;k<3;k++){See(at[triangles[t+k]],out double x,out double y,out sz[k]);sx[k]=(x-cx)*scale+n*.5;sy[k]=(y-cy)*scale+n*.5;}
                double area=(sx[1]-sx[0])*(sy[2]-sy[0])-(sx[2]-sx[0])*(sy[1]-sy[0]);if(Math.Abs(area)<1e-9)continue;
                int ax=Math.Max(0,(int)Math.Min(sx[0],Math.Min(sx[1],sx[2]))),bx=Math.Min(n-1,(int)Math.Max(sx[0],Math.Max(sx[1],sx[2]))),ay=Math.Max(0,(int)Math.Min(sy[0],Math.Min(sy[1],sy[2]))),by=Math.Min(n-1,(int)Math.Max(sy[0],Math.Max(sy[1],sy[2])));
                for(int py=ay;py<=by;py++)for(int px=ax;px<=bx;px++)
                {
                    double qx=px+.5,qy=py+.5,b=((qx-sx[0])*(sy[2]-sy[0])-(sx[2]-sx[0])*(qy-sy[0]))/area,c=((sx[1]-sx[0])*(qy-sy[0])-(qx-sx[0])*(sy[1]-sy[0]))/area,a=1-b-c;if(a<-1e-6||b<-1e-6||c<-1e-6)continue;
                    float z=(float)(a*sz[0]+b*sz[1]+c*sz[2]);int o=py*n+px;if(z>=depth[o])continue;depth[o]=z;
                    int i=triangles[t],j=triangles[t+1],l=triangles[t+2];var normal=normals[i]*(float)a+normals[j]*(float)b+normals[l]*(float)c;var u=uv[i]*(float)a+uv[j]*(float)b+uv[l]*(float)c;
                    See(normal,out double nx,out double ny,out double nz);double long_=Math.Sqrt(nx*nx+ny*ny+nz*nz);if(long_<1e-9)long_=1;if(nz>0){nx=-nx;ny=-ny;nz=-nz;}
                    double light=.60+.46*Math.Max(0,(-.45*nx+.75*ny-.48*nz)/long_);paint(u.x,u.y,out float r,out float g,out float e);colour[o*3]=(float)(r*light);colour[o*3+1]=(float)(g*light);colour[o*3+2]=(float)(e*light);
                }
            }
            var data=new byte[size*size*4];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float r=0,g=0,b=0;int hit=0;for(int k=0;k<fine*fine;k++){int o=(y*fine+k/fine)*n+x*fine+k%fine;if(depth[o]==float.MaxValue)continue;hit++;r+=colour[o*3];g+=colour[o*3+1];b+=colour[o*3+2];}
                if(hit==0)continue;byte Of(float v)=>(byte)Math.Max(0,Math.Min(255,v/hit*255+.5f));int to=(y*size+x)*4;data[to]=Of(r);data[to+1]=Of(g);data[to+2]=Of(b);data[to+3]=(byte)(hit*255/(fine*fine));
            }
            return data;
        }
    }
}
