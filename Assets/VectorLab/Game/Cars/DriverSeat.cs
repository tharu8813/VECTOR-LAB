using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The driver's seat and the eyes of whoever sits in it, in the axes of the car as
    // it was made: +X right, +Y up from the ground, +Z forward. Wheel, instruments and
    // mirrors stay where they are, as in a car. Independent of Unity's scene.
    public struct DriverSeat
    {
        // Metres forward and up, degrees the back leans away, and how much taller the driver sits.
        public float Slide,Height,Lean,Taller;
        public const float MostSlide=.08f,Lowest=-.03f,Highest=.05f,MostLean=8,LeastLean=-6,MostTaller=.06f;
        // Eyes with the seat in the middle, and the joint between the seat and its back.
        public static readonly Vector3 Middle=new Vector3(-.36f,1.11f,-.12f),Joint=new Vector3(-.37f,.50f,-.04f);
        public Vector3 Shift=>new Vector3(0,Height,Slide);
        // A point of the back, with the driver leaning on it.
        public Vector3 Back(Vector3 p)
        {
            double a=Lean*Math.PI/180;float s=(float)Math.Sin(a),c=(float)Math.Cos(a);var d=p-Joint;
            return Joint+Shift+new Vector3(d.x,d.y*c+d.z*s,d.z*c-d.y*s);
        }
        // Whoever would look into the sun visor ducks: the eyes stay below its edge.
        public const float Ceiling=1.165f;
        public Vector3 Eye{get{var eye=Back(Middle+new Vector3(0,Taller,0));eye.y=Math.Min(eye.y,Ceiling);return eye;}}
        public bool Same(DriverSeat o)=>Slide==o.Slide&&Height==o.Height&&Lean==o.Lean&&Taller==o.Taller;

        // Height of the picture against the distance of the eyes from it: things then have their real size.
        public static float ViewAngle(float inches,float aspect,float share,float centimetres)
        {
            if(!(inches>0)||!(aspect>0)||!(share>0)||!(centimetres>0))return 0;
            double high=inches*2.54/Math.Sqrt(1+(double)aspect*aspect)*Math.Min(1,share);
            return (float)(2*Math.Atan(high/(2*centimetres))*180/Math.PI);
        }

        // Parts the seat and its back from the rest of the cabin: every connected piece that lies within them.
        public static CarModel.Part Take(CarModel.Part cabin,out CarModel.Part seat,out CarModel.Part back)
        {
            int n=cabin.Vertices.Length;var parent=new int[n];var place=new Dictionary<Vector3,int>();
            for(int i=0;i<n;i++)if(place.TryGetValue(cabin.Vertices[i],out int k))parent[i]=k;else{parent[i]=i;place.Add(cabin.Vertices[i],i);}
            int Root(int i){while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;}
            foreach(var g in cabin.Groups)for(int i=0;i<g.Indices.Length;i+=3){int a=Root(g.Indices[i]);parent[Root(g.Indices[i+1])]=a;parent[Root(g.Indices[i+2])]=a;}
            var outside=new HashSet<int>();var high=new HashSet<int>();var cloth=new HashSet<int>();
            foreach(var g in cabin.Groups)foreach(int i in g.Indices)
            {
                var v=cabin.Vertices[i];int r=Root(i);if(g.Name==CarCabin.Leather||g.Name==CarCabin.Pleats)cloth.Add(r);
                if(v.x<-.66f||v.x>-.08f||v.y<.25f||v.y>1.21f||v.z<-.36f||v.z>.46f)outside.Add(r);if(v.y>.72f)high.Add(r);
            }
            CarModel.Part Kept(int which)
            {
                var groups=new List<CarModel.Group>();
                foreach(var g in cabin.Groups)
                {
                    var list=new List<int>();
                    for(int i=0;i<g.Indices.Length;i+=3){int r=Root(g.Indices[i]),at=outside.Contains(r)||!cloth.Contains(r)?0:high.Contains(r)?2:1;if(at==which)for(int k=0;k<3;k++)list.Add(g.Indices[i+k]);}
                    if(list.Count>0)groups.Add(new CarModel.Group{Name=g.Name,Texture=g.Texture,R=g.R,G=g.G,B=g.B,Metallic=g.Metallic,Smoothness=g.Smoothness,Role=g.Role,Indices=list.ToArray()});
                }
                return groups.Count==0?null:CarModel.Compact(new CarModel.Part{Vertices=cabin.Vertices,Normals=cabin.Normals,U=cabin.U,V=cabin.V,Pane=cabin.Pane,Panel=cabin.Panel,Groups=groups.ToArray()});
            }
            seat=Kept(1);back=Kept(2);return Kept(0);
        }
    }

    // The driver's head: turned over a shoulder while asked to, and the body that goes
    // along when it looks far to the side. Fixed to the car; only the turn takes time.
    public sealed class DriverHead
    {
        // Degrees to the side for the blind spot, and seconds until most of the turn is done.
        public const float Shoulder=100,Seconds=.09f;
        public float Yaw { get; private set; }
        // -1 left, 1 right, 0 ahead.
        public void Step(float dt,int side)
        {
            if(!(dt>0))return;
            float to=Math.Sign(side)*Shoulder;Yaw+=(to-Yaw)*(1-(float)Math.Exp(-dt/Seconds));
            if(Math.Abs(Yaw-to)<.1f)Yaw=to;
        }
        public void Reset(){Yaw=0;}
        // Metres the eyes move for a look so far to the side: forward past the pillar and towards that side.
        public static Vector3 Reach(float yaw)
        {
            float t=Math.Max(0,Math.Min(1,(Math.Abs(yaw)-40)/60));t=t*t*(3-2*t);
            return yaw<0?new Vector3(-.09f*t,0,.12f*t):new Vector3(.14f*t,.01f*t,.12f*t);
        }
        public static Vector3 Eye(DriverSeat seat,float yaw)=>seat.Eye+Reach(yaw);
    }
}
