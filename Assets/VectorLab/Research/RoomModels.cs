using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Furniture, food and fittings for the inside of shops, stations and trains, made by tools/RoomImport from Poly Haven models (CC0).
    // Until they are loaded, and in checks without the game, everything keeps the plain shapes it is made of; what is in one's way is the same.
    public static class RoomModels
    {
        public const string Path="Assets/VectorLab/Game/City/Resources/Rooms/RoomModels.bytes";
        // Pictures of the sheet of things lie this much further along than those of Goods.png; those with holes twice as far.
        public const float Sheet=2,Cut=4;
        private static Dictionary<string,StreetModels.Part[][]> all;
        public static bool Here=>all!=null;
        public static void Load(byte[] data)=>all=data==null?null:StreetModels.Parse(data).Shapes;
        public static StreetModels.Part[] Get(string name)=>all!=null&&all.TryGetValue(name,out var s)?s[0]:null;
        // Into a mesh: "way" is where its front looks, light the brightness at a place for a direction.
        public static bool Put(MapBuilder into,string name,Vector3 at,Vector3 way,Vector3 size,Func<Vector3,Vector3,float> light)
        {
            var parts=Get(name);if(parts==null)return false;way.y=0;way=way.normalized;var right=Vector3.Cross(Vector3.up,way);
            foreach(var p in parts)
            {
                int n=p.Vertices.Length;var v=new Vector3[n];var m=new Vector3[n];var u=new Vector3[n];float shift=p.Look==1?Cut:Sheet;
                for(int i=0;i<n;i++)
                {
                    var q=p.Vertices[i];var k=p.Normals[i];v[i]=at+right*(q.x*size.x)+Vector3.up*(q.y*size.y)+way*(q.z*size.z);m[i]=(right*(k.x/size.x)+Vector3.up*(k.y/size.y)+way*(k.z/size.z)).normalized;
                    u[i]=new Vector3(p.Pictures[i].x+shift,p.Pictures[i].y,p.Look==2?2.6f:light(v[i],m[i]));
                }
                into.Shape(v,m,u,p.Triangles);if(p.Look!=1)continue;
                // Leaves are seen from below as well.
                var under=new Vector3[n];for(int i=0;i<n;i++)under[i]=m[i]*-1;var back=(ushort[])p.Triangles.Clone();for(int i=0;i<back.Length;i+=3)(back[i+1],back[i+2])=(back[i+2],back[i+1]);into.Shape(v,under,u,back);
            }
            return true;
        }
        // A seat of the trains and of waiting rooms: cushion and back in one, soft at every edge. Cloth: 0 grey blue, 1 rose, 2 blue leather, 3 red leather.
        // Its middle in front on the floor of the seat, "way" to where one looks when sitting; deep to the wall, high to the top of the back.
        public static bool Seat(MapBuilder into,Vector3 at,Vector3 way,float wide,float deep,float seat,float high,int cloth,Func<Vector3,Vector3,float> light)
        {
            if(all==null)return false;float t=seat;
            (float Z,float Y)[] side={(-.022f,t-.075f),(-.004f,t-.055f),(-.001f,t-.030f),(-.012f,t-.009f),(-.040f,t),(-deep*.5f,t-.010f),(-deep+.13f,t-.018f),(-deep+.10f,t+.006f),(-deep+.085f,t+.06f),(-deep+.070f,t+(high-t)*.35f),(-deep+.058f,t+(high-t)*.7f),(-deep+.045f,high-.035f),(-deep+.026f,high-.006f),(-deep+.004f,high)};
            float[] cross={-.5f,-.485f,-.45f,0,.45f,.485f,.5f},sink={.016f,.005f,0,-.002f,0,.005f,.016f};int rows=side.Length,cols=cross.Length;var v=new Vector3[rows*cols];var n=new Vector3[v.Length];var u=new Vector3[v.Length];var tri=new List<ushort>();var right=Vector3.Cross(Vector3.up,way);
            for(int i=0;i<rows;i++)for(int k=0;k<cols;k++)
            {
                // Towards its sides the cushion falls away, square to its surface.
                var a=side[Math.Max(0,i-1)];var b=side[Math.Min(rows-1,i+1)];float dz=b.Z-a.Z,dy=b.Y-a.Y,l=(float)Math.Sqrt(dz*dz+dy*dy);var up=way*(dy/l)+Vector3.up*(-dz/l);
                v[i*cols+k]=at+right*(cross[k]*wide)+way*side[i].Z+Vector3.up*side[i].Y-up*sink[k];
            }
            for(int i=0;i+1<rows;i++)for(int k=0;k+1<cols;k++)
            {
                int a=i*cols+k,b=a+1,c=a+cols,d=c+1;var f=Vector3.Cross(v[c]-v[a],v[b]-v[a]);bool turn=Vector3.Dot(f,way*.6f+Vector3.up)<0;if(turn)f=f*-1;foreach(int q in new[]{a,b,c,d})n[q]+=f.normalized;
                foreach(int q in turn?new[]{a,b,c,b,d,c}:new[]{a,c,b,b,c,d})tri.Add((ushort)q);
            }
            float x0=2+cloth%2,y0=6+cloth/2;for(int i=0;i<v.Length;i++){n[i]=n[i].normalized;u[i]=new Vector3((x0+.03f+.9f*(cross[i%cols]+.5f))/8+Sheet,1-(y0+.03f+.94f*(i/cols)/(rows-1f))/8,light(v[i],n[i]));}
            into.Shape(v,n,u,tri.ToArray());return true;
        }
    }
}
