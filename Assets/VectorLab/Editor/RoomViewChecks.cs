using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Whoever looks out of a room sees its front from behind: nothing there may have only an outside, or one looks through a wall.
    public static class RoomViewChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private struct Face{public Vector3 A,U,V,N;public string Name;public bool Both;}
        // Drawn from both sides, or glass and film that one looks through anyway.
        private static bool Both(SpatialCityScenery.Part p){string n=p.ToString();return n=="Bark"||n=="Letters"||n=="Curb"||n=="RoadSign"||n=="Leaves"||n=="Red"||n=="Awning"||n.Contains("Glass")||n.Contains("Window")||n.Contains("Leaf")||n.Contains("Blade")||n.Contains("Branch")||n=="TreeLine"||n=="Shop";}
        private static Vector3 Turn(SpatialCityScenery.ShopSpace r,Vector3 p)=>r.Turn(p)+Vector3.up*p.y;
        private static bool Hit(in Face f,Vector3 o,Vector3 d,out float t)
        {
            t=0;var p=Vector3.Cross(d,f.V);float det=Vector3.Dot(f.U,p);if(Math.Abs(det)<1e-9f)return false;var s=o-f.A;float u=Vector3.Dot(s,p)/det;if(u<0||u>1)return false;
            var q=Vector3.Cross(s,f.U);float v=Vector3.Dot(d,q)/det;if(v<0||u+v>1)return false;t=Vector3.Dot(f.V,q)/det;return t>.01f;
        }
        private static void Add(List<Face> to,IReadOnlyList<Vector3> p,IReadOnlyList<Vector3> n,IReadOnlyList<int> tri,string name,bool both,Vector3 at,float reach)
        {
            for(int i=0;i+2<tri.Count;i+=3)
            {
                var a=p[tri[i]];var m=(a+p[tri[i+1]]+p[tri[i+2]])/3;if((m-at).sqrMagnitude>reach*reach&&(a-at).sqrMagnitude>reach*reach)continue;
                to.Add(new Face{A=a,U=p[tri[i+1]]-a,V=p[tri[i+2]]-a,N=n[tri[i]],Name=name,Both=both});
            }
        }
        public static void Town()=>Whole(SpatialCity.Plan.Town);
        public static void Seoul()=>Whole(SpatialCity.Plan.Seoul);
        private static void Whole(SpatialCity.Plan plan)
        {
            SpatialCity.Use(plan);try
            {
                var made=SpatialCityScenery.CreateMeshes().Where(p=>!p.Far).ToList();var picked=SpatialCityScenery.Rooms.Where(r=>r.Y>-1).GroupBy(r=>(r.Fit,r.Hall!=null)).SelectMany(g=>g.Take(g.Key.Item2?1:3)).ToList();
                var open=new Dictionary<string,(int N,Vector3 At,string Of)>();int rays=0,bad=0;
                System.Threading.Tasks.Parallel.ForEach(picked,r=>
                {
                    var faces=new List<Face>();float wide=r.Hi-r.Lo;var mid=r.At(wide*.5f,0);const float reach=9;for(int k=0;k<made.Count;k++)Add(faces,made[k].Mesh.Vertices,made[k].Mesh.Normals,made[k].Mesh.High,made[k].Part.ToString(),Both(made[k].Part),mid,reach+wide*.5f);
                    ShopRooms f;lock(open)f=r.Fill();foreach(var b in new[]{f.Mesh,f.Signs,f.Boards})if(b.Corners>0){var m=b.ToMesh();Add(faces,m.Vertices.Select(p=>r.Corner+Turn(r,p)).ToArray(),m.Normals.Select(p=>Turn(r,p)).ToArray(),m.High,"room",false,mid,99);}
                    var all=faces.ToArray();
                    foreach(float x in new[]{.25f,.75f})foreach(float z in new[]{1.2f,2.6f})
                    {
                        var eye=r.At(wide*x,Math.Min(z,r.Depth*.8f))+Vector3.up*1.6f;
                        for(int a=-14;a<=14;a++)for(int e=-9;e<=9;e++)
                        {
                            double turn=a*.105,lift=e*.105;var d=Turn(r,new Vector3((float)(Math.Sin(turn)*Math.Cos(lift)),(float)Math.Sin(lift),-(float)(Math.Cos(turn)*Math.Cos(lift))));float best=1e9f,back=1e9f;string name="";Vector3 at=default;
                            for(int i=0;i<all.Length;i++){ref var q=ref all[i];if(!Hit(q,eye,d,out float t)||t>=best)continue;if(q.Both)continue;if(Vector3.Dot(q.N,d)<0)best=t;else if(t<back){back=t;name=q.Name;at=eye+d*t;}}
                            // A back within a hand of something that is seen is only the inside of a thin thing.
                            bool through=back<best-.35f&&(at-mid).magnitude<reach;// What stands in the room itself is seen from below or behind only by odd looks; a home looks out through the picture of its windows on purpose.
                            if(name=="room"||r.Fit==ShopRooms.Fit.Home&&(name=="Apartment"||name=="ApartmentTwo"))through=false;lock(open){rays++;if(through){bad++;string key=name+" "+(r.Hall!=null?r.Fit.ToString():"shops");open.TryGetValue(key,out var v);open[key]=(v.N+1,v.N==0?new Vector3(Vector3.Dot(at-r.Corner,r.Turn(Vector3.right)),at.y-r.Corner.y,Vector3.Dot(at-r.Corner,r.Turn(Vector3.forward))):v.At,F($"{r.Fit} hall {r.Hall!=null} eye {x*wide:F1} of {wide:F1} deep {r.Depth:F1} turn {turn*57.3:F0} lift {lift*57.3:F0} back {back:F2} then {best:F2} house at {r.Corner.x:F1}/{r.Corner.z:F1} side {r.Side}"));}}
                        }
                    }
                });
                string text=F($"{plan}: {picked.Count} rooms, {rays} looks out, {bad} through something: ")+string.Join(", ",open.OrderByDescending(o=>o.Value.N).Take(30).Select(o=>F($"{o.Key} {o.Value.N} ({o.Value.At.x:F2} {o.Value.At.y:F2} {o.Value.At.z:F2}) {o.Value.Of}")));
                Debug.Log("VECTOR LAB ROOM VIEW | "+text);if(bad*1000>rays)throw new InvalidOperationException(text);
            }
            finally{SpatialCity.Use(SpatialCity.Plan.Town);}
        }
    }
}
