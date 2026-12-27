using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;

// Draws the shops of ShopRooms without the game.
//   dotnet run -- <Goods.png> look <out.png>    all of them as seen from the street
//   dotnet run -- <Goods.png> halls <out.png> <VenueSign.png> [0 from the street, 1 from the back]    the halls of the larger places
//   dotnet run -- <Goods.png> view <out.png> <VenueSign.png> <MetroSign.png> <hall> <x,y,z,turn,tip ...>    one hall from places inside it
//   dotnet run -- - where               where the shops near the middle of the town are
//   dotnet run -- <Goods.png> far <Shop.png>    straight pictures for shops far away, 4 by 4
static class Program
{
    static byte[] tex;static int tw,th;
    static void Main(string[] a)
    {
        if(a.Length>1&&a[1]=="where"){SpatialCityScenery.CreateMeshes();foreach(var r in SpatialCityScenery.Rooms)if(Math.Abs(r.Middle.x)<220&&Math.Abs(r.Middle.z)<220)Console.WriteLine($"{r.Fit} {r.Side} {r.Sign} {r.Middle.x:F1} {r.Middle.z:F1} w{r.Hi-r.Lo:F1} d{r.Depth:F1}");return;}
        if(a.Length>3&&a[1]=="halls"){Halls(a);return;}
        if(a.Length>6&&a[1]=="view"){View(a);return;}
        (tex,tw,th)=Read(a[0]);bool far=a[1]=="far";int n=5,w=far?512:640,h=far?512:400;var all=new byte[w*n*h*n*3];
        Parallel.For(0,25,i=>
        {
            const int s=2;float width=far?5.1f:i%4==0?4.4f:5.3f,depth=a.Length>3?2.4f:4.6f;int sign=SignFor(i);var room=new ShopRooms((ShopRooms.Fit)i,width,depth,true,77+i*13,sign);var m=room.Mesh.ToMesh();
            Console.WriteLine($"{(ShopRooms.Fit)i}: {m.High.Length/3} triangles, {room.Spots.Count} people");
            var pic=far?Straight(m,width,depth,w*s,h*s):Look(m,width,w*s,h*s);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)for(int c=0;c<3;c++){int v=0;for(int j=0;j<s;j++)for(int k=0;k<s;k++)v+=pic[((y*s+j)*w*s+x*s+k)*3+c];all[(((i/n)*h+y)*w*n+(i%n)*w+x)*3+c]=(byte)(v/(s*s));}
        });
        Write(a[2],all,w*n,h*n);
    }
    // Every hall once, seen from above the door or from the far corner.
    static void Halls(string[] a)
    {
        var goods=Read(a[0]);var signs=Read(a[3]);bool back=a.Length>4&&a[4]=="1";var halls=new System.Collections.Generic.List<SpatialCityVenues.Hall>();var seen=new System.Collections.Generic.HashSet<ShopRooms.Fit>();
        foreach(var s in SpatialCityVenues.All)foreach(var x in s.Halls)if(seen.Add(x.Fit))halls.Add(x);const int n=4,w=640,h=400;int rows=(halls.Count+n-1)/n;var all=new byte[w*n*h*rows*3];
        for(int i=0;i<halls.Count;i++)
        {
            var x=halls[i];var room=x.Fill();Console.WriteLine($"{i} {x.Fit}: {room.Mesh.Triangles} triangles, {room.Spots.Count} people");float W=x.Site.HallWide,D=x.Site.HallDeep;var eye=back?new Vector3(W-.6f,2.4f,D-.6f):new Vector3(W*.5f,2.1f,-2.5f);double turn=back?Math.PI+.75:0,c=Math.Cos(turn),q=Math.Sin(turn);const int s=2;float f=w*s*.5f;
            Map map=(Vector3 p,out float px,out float py,out float z)=>{var d=p-eye;z=(float)(d.x*q+d.z*c);float r=(float)(d.x*c-d.z*q);px=w*s*.5f+r*f/z;py=h*s*.47f-(d.y+z*.10f)*f/z;};
            var depth=new float[w*s*h*s];Array.Fill(depth,1e9f);var pic=new byte[w*s*h*s*3];(tex,tw,th)=goods;Draw(room.Mesh.ToMesh(),w*s,h*s,map,.3f,pic,depth);(tex,tw,th)=signs;if(room.Signs.Corners>0)Draw(room.Signs.ToMesh(),w*s,h*s,map,.3f,pic,depth);
            for(int y=0;y<h;y++)for(int u=0;u<w;u++)for(int k=0;k<3;k++){int v=0;for(int j=0;j<s;j++)for(int m=0;m<s;m++)v+=pic[((y*s+j)*w*s+u*s+m)*3+k];all[(((i/n)*h+y)*w*n+(i%n)*w+u)*3+k]=(byte)(v/(s*s));}
        }
        Write(a[2],all,w*n,h*rows);
    }
    static void View(string[] a)
    {
        var goods=Read(a[0]);var signs=Read(a[3]);var boards=Read(a[4]);SpatialCityVenues.Hall hall=null;foreach(var v in SpatialCityVenues.All)foreach(var x in v.Halls)if(hall==null&&x.Fit.ToString()==a[5])hall=x;var room=hall.Fill();Console.WriteLine($"{hall.Fit}: {room.Mesh.Triangles} triangles, {room.Blocks.Count} blocks");
        const int w=960,h=600,s=2;int count=a.Length-6,n=Math.Min(2,count),rows=(count+n-1)/n;var all=new byte[w*n*h*rows*3];
        for(int i=0;i<count;i++)
        {
            var q=Array.ConvertAll(a[6+i].Split(','),t=>float.Parse(t,System.Globalization.CultureInfo.InvariantCulture));var eye=new Vector3(q[0],q[1],q[2]);double t0=q[3]*Math.PI/180,t1=q[4]*Math.PI/180,c=Math.Cos(t0),d0=Math.Sin(t0),e=Math.Cos(t1),g=Math.Sin(t1);float f=w*s*.55f;
            Map map=(Vector3 p,out float px,out float py,out float z)=>{var d=p-eye;double ahead=d.x*d0+d.z*c,r=d.x*c-d.z*d0;z=(float)(ahead*e+d.y*g);double up=d.y*e-ahead*g;px=(float)(w*s*.5+r*f/z);py=(float)(h*s*.5-up*f/z);};
            var depth=new float[w*s*h*s];Array.Fill(depth,1e9f);var pic=new byte[w*s*h*s*3];(tex,tw,th)=goods;Draw(room.Mesh.ToMesh(),w*s,h*s,map,.15f,pic,depth);if(room.Signs.Corners>0){(tex,tw,th)=signs;Draw(room.Signs.ToMesh(),w*s,h*s,map,.15f,pic,depth);}if(room.Boards.Corners>0){(tex,tw,th)=boards;Draw(room.Boards.ToMesh(),w*s,h*s,map,.15f,pic,depth);}
            for(int y=0;y<h;y++)for(int u=0;u<w;u++)for(int k=0;k<3;k++){int v=0;for(int j=0;j<s;j++)for(int m=0;m<s;m++)v+=pic[((y*s+j)*w*s+u*s+m)*3+k];all[(((i/n)*h+y)*w*n+(i%n)*w+u)*3+k]=(byte)(v/(s*s));}
        }
        Write(a[2],all,w*n,h*rows);
    }
    static int SignFor(int fit)=>new[]{2,1,3,10,9,20,8,0,16,7,14,17,15,12,4,73,70,11,50,53,56,59,62,65,68}[fit];
    static byte[] Look(SpatialDrivingRoadPreset.SurfaceMesh m,float width,int w,int h)
    {
        var eye=new Vector3(width*.36f,1.6f,-2.6f);float f=w*.62f;return Draw(m,w,h,(Vector3 p,out float x,out float y,out float z)=>{var d=p-eye;z=d.z;x=w*.5f+(d.x+d.z*-.10f)*f/z;y=h*.5f-(d.y+d.z*.04f)*f/z;});
    }
    // The back wall with all that stands before it fills the picture; strips of ceiling and floor above and below, as SpatialCityScenery lays it out.
    static byte[] Straight(SpatialDrivingRoadPreset.SurfaceMesh m,float width,float depth,int w,int h)
    {
        var wall=Draw(m,w,h,(Vector3 p,out float x,out float y,out float z)=>{z=p.z+3;float k=9f/(9f+p.z*.55f);x=w*((p.x/width-.5f)*k+.5f)*1f;y=h*(1-(.04f+.82f*((p.y/3f-.5f)*k+.5f)));},.02f);return wall;
    }
    delegate void Map(Vector3 p,out float x,out float y,out float z);
    static byte[] Draw(SpatialDrivingRoadPreset.SurfaceMesh m,int w,int h,Map map,float near=.3f,byte[] onto=null,float[] behind=null)
    {
        var pic=onto??new byte[w*h*3];var depth=behind??new float[w*h];if(behind==null)Array.Fill(depth,1e9f);
        for(int t=0;t<m.High.Length;t+=3)
        {
            int i=m.High[t],j=m.High[t+1],k=m.High[t+2];map(m.Vertices[i],out float x0,out float y0,out float z0);map(m.Vertices[j],out float x1,out float y1,out float z1);map(m.Vertices[k],out float x2,out float y2,out float z2);if(z0<near||z1<near||z2<near)continue;
            float area=(x1-x0)*(y2-y0)-(x2-x0)*(y1-y0);if(Math.Abs(area)<1e-4f||onto!=null&&area<0)continue;
            int ax=Math.Max(0,(int)Math.Min(x0,Math.Min(x1,x2))),bx=Math.Min(w-1,(int)Math.Max(x0,Math.Max(x1,x2))+1),ay=Math.Max(0,(int)Math.Min(y0,Math.Min(y1,y2))),by=Math.Min(h-1,(int)Math.Max(y0,Math.Max(y1,y2))+1);
            Vector3 u0=m.Uv[i],u1=m.Uv[j],u2=m.Uv[k];
            for(int y=ay;y<=by;y++)for(int x=ax;x<=bx;x++)
            {
                float px=x+.5f,py=y+.5f,b1=((px-x0)*(y2-y0)-(x2-x0)*(py-y0))/area,b2=((x1-x0)*(py-y0)-(px-x0)*(y1-y0))/area,b0=1-b1-b2;if(b0<0||b1<0||b2<0)continue;
                float q=b0/z0+b1/z1+b2/z2,z=1/q;if(z>=depth[y*w+x])continue;var uv=(u0*(b0/z0)+u1*(b1/z1)+u2*(b2/z2))*z;
                int tx=Math.Clamp((int)(uv.x*tw),0,tw-1),ty=Math.Clamp((int)((1-uv.y)*th),0,th-1),o=(ty*tw+tx)*4;if(tex[o+3]<128)continue;depth[y*w+x]=z;
                for(int c=0;c<3;c++){double v=Math.Pow(tex[o+c]/255.0,2.2)*uv.z*.8;pic[(y*w+x)*3+c]=(byte)Math.Min(255,255*Math.Pow(v/(1+v*.12),1/2.2));}
            }
        }
        return pic;
    }
    static (byte[],int,int) Read(string file)
    {
        var b=File.ReadAllBytes(file);int at=8,w=0,h=0,n=3;using var z=new MemoryStream();int I(int i)=>b[i]<<24|b[i+1]<<16|b[i+2]<<8|b[i+3];
        while(at<b.Length){int len=I(at);string t=Encoding.ASCII.GetString(b,at+4,4);if(t=="IHDR"){w=I(at+8);h=I(at+12);n=b[at+17]==6?4:3;}if(t=="IDAT")z.Write(b,at+8,len);at+=12+len;}
        z.Position=0;using var raw=new MemoryStream();using(var d=new ZLibStream(z,CompressionMode.Decompress))d.CopyTo(raw);var r=raw.GetBuffer();int s=w*n;var p=new byte[s*h];
        for(int y=0;y<h;y++){int f=r[y*(s+1)];for(int i=0;i<s;i++){int v=r[y*(s+1)+1+i],l=i>=n?p[y*s+i-n]:0,u=y>0?p[(y-1)*s+i]:0,q=i>=n&&y>0?p[(y-1)*s+i-n]:0,e=0;if(f==1)e=l;else if(f==2)e=u;else if(f==3)e=(l+u)/2;else if(f==4){int m=l+u-q,A=Math.Abs(m-l),B=Math.Abs(m-u),C=Math.Abs(m-q);e=A<=B&&A<=C?l:B<=C?u:q;}p[y*s+i]=(byte)(v+e);}}
        if(n==4)return (p,w,h);var full=new byte[w*h*4];for(int i=0;i<w*h;i++){for(int c=0;c<3;c++)full[i*4+c]=p[i*3+c];full[i*4+3]=255;}return (full,w,h);
    }
    static void Write(string file,byte[] p,int w,int h)
    {
        using var raw=new MemoryStream();for(int y=0;y<h;y++){raw.WriteByte((byte)(y>0?2:0));for(int i=0;i<w*3;i++)raw.WriteByte((byte)(p[y*w*3+i]-(y>0?p[(y-1)*w*3+i]:0)));}
        using var z=new MemoryStream();using(var d=new ZLibStream(z,CompressionLevel.SmallestSize,true))d.Write(raw.GetBuffer(),0,(int)raw.Length);
        using var o=File.Create(file);o.Write(new byte[]{137,80,78,71,13,10,26,10});byte[] B(int v)=>new[]{(byte)(v>>24),(byte)(v>>16),(byte)(v>>8),(byte)v};
        void Chunk(string t,byte[] d){var all=new byte[4+d.Length];Encoding.ASCII.GetBytes(t).CopyTo(all,0);d.CopyTo(all,4);o.Write(B(d.Length));o.Write(all);uint c=~0u;foreach(var v in all){c^=v;for(int k=0;k<8;k++)c=(c&1)!=0?0xedb88320^(c>>1):c>>1;}o.Write(B((int)~c));}
        var head=new byte[13];B(w).CopyTo(head,0);B(h).CopyTo(head,4);head[8]=8;head[9]=2;Chunk("IHDR",head);Chunk("IDAT",z.ToArray());Chunk("IEND",Array.Empty<byte>());
    }
}
