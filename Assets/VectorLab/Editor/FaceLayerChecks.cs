using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // No two faces of the town in one plane, neither in its houses nor in their rooms: they would flicker.
    public static class FaceLayerChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Faces: "+what);}
        private static FaceLayers.Set Of(SpatialDrivingRoadPreset.SurfaceMesh m)=>new FaceLayers.Set(m.Vertices.ToList(),m.Normals.ToList(),m.High.ToList());
        public static void Rule()
        {
            // A sign in the plane of a wall comes forward, one beside it and one on the back stay, and nothing moves twice.
            var wall=new MapBuilder();wall.Wall(3,5,0,10,0,3,0,1,0,1);var sign=new MapBuilder();sign.Wall(3,5,2,4,1,2,0,1,0,1);sign.Wall(3,5,10,12,0,3,0,1,0,1);sign.Wall(2,5,2,4,1,2,0,1,0,1);sign.Wall(3,5,3,5,1.5f,2.5f,0,1,0,1);
            int n=MapBuilder.Settle(new[]{wall,sign});var w=wall.ToMesh();var s=sign.ToMesh();float a=s.Vertices[0].z-5,b=s.Vertices[4].z-5,c=s.Vertices[8].z-5,d=s.Vertices[12].z-5;
            Require(n==2&&w.Vertices[0].z==5&&a>.001f&&a<.002f&&b==0&&c==0&&d>a+.001f&&d<.004f,F($"{n} moved: {a*1000:F2} {b*1000:F2} {c*1000:F2} {d*1000:F2} mm"));
            // Turned walls, as round the tower.
            foreach(double turn in new[]{.3,.7853982,1.1,2.9})
            {
                var x=new Vector3((float)Math.Cos(turn),0,(float)Math.Sin(turn));var o=new Vector3(-70,106,850);var way=Vector3.Cross(x,Vector3.up);var m=new MapBuilder();void Q(float x0,float x1,float y0,float y1)=>m.Quad(o+x*x0+Vector3.up*y0,o+x*x0+Vector3.up*y1,o+x*x1+Vector3.up*y1,o+x*x1+Vector3.up*y0,way);
                Q(0,8,0,3);Q(1,2,1,2);Q(8,9,0,3);var got=m.ToMesh();Require(Vector3.Dot(got.Vertices[4]-o,way)>.001f&&Math.Abs(Vector3.Dot(got.Vertices[8]-o,way))<.0004f,"A turned wall");Require(FaceLayers.Settle(new[]{Of(got)},false)==0,"Still in one plane");
            }
            Debug.Log("VECTOR LAB FACES RULE PASS");
        }
        public static void Town()=>Whole(SpatialCity.Plan.Town);
        public static void Seoul()=>Whole(SpatialCity.Plan.Seoul);
        private static void Whole(SpatialCity.Plan plan)
        {
            SpatialCity.Use(plan);try
            {
                SpatialCityScenery.Layered=false;var first=System.Diagnostics.Stopwatch.StartNew();SpatialCityScenery.CreateMeshes();double plain=first.Elapsed.TotalSeconds;Count(SpatialCityScenery.CreateMeshes(),out int before,out string where);SpatialCityScenery.Layered=true;
                var clock=System.Diagnostics.Stopwatch.StartNew();var made=SpatialCityScenery.CreateMeshes();double took=clock.Elapsed.TotalSeconds;int after=Count(made,out _,out string left);
                // The rooms behind the fronts, each in itself, and with the houses around them.
                var sets=made.Where(p=>!p.Far).Select(p=>Of(p.Mesh)).ToList();var names=made.Where(p=>!p.Far).Select(p=>p.Part.ToString()).ToList();int outside=sets.Count,rooms=0,inside=0;string own="";
                foreach(var r in SpatialCityScenery.Rooms.GroupBy(r=>r.Fit).SelectMany(g=>g.Take(3)))
                {
                    var f=r.Fill();f.Settle();rooms++;var three=new List<FaceLayers.Set>();foreach(var b in new[]{f.Mesh,f.Signs,f.Boards})if(b.Corners>0)three.Add(Of(b.ToMesh()));int n=FaceLayers.Settle(three,false);inside+=n;if(n>0&&own.Length<900)own+=F($" {r.Fit} {n}");
                    foreach(var s in three){sets.Add(new FaceLayers.Set(s.Points.Select(p=>r.Corner+r.Turn(p)).ToList(),s.Normals.Select(p=>r.Turn(p)).ToList(),s.Triangles));names.Add("room "+r.Fit);}
                }
                var kinds=new Dictionary<string,(int N,float Area,Vector3 At)>();int cross=0;FaceLayers.Settle(sets,false,(a,b,at,way,area)=>{// What looks down at a floor lies under it: nobody sees it.
                    if(a<outside&&b<outside||a>=outside&&b>=outside||way.y<-.9f)return;cross++;string k=names[a]+" on "+names[b]+" "+(way.y>.9f?"up":way.y<-.9f?"down":"wall");kinds.TryGetValue(k,out var v);kinds[k]=(v.N+1,Math.Max(v.Area,area),area>v.Area?at:v.At);});
                string text=F($"{plan}: {before} faces in the plane of another before,{where}; {after} left{left}; {rooms} rooms with {inside}{own}; {cross} between rooms and houses{Names(kinds)}; made in {took:F1} s, {plain:F1} s without");Debug.Log("VECTOR LAB FACES | "+text);Require(after==0&&inside==0&&cross==0,text);
            }
            finally{SpatialCityScenery.Layered=true;SpatialCity.Use(SpatialCity.Plan.Town);}
        }
        private static string Names(Dictionary<string,(int N,float Area,Vector3 At)> kinds)=>string.Join(",",kinds.OrderByDescending(k=>k.Value.N).Take(24).Select(k=>F($" {k.Value.N} {k.Key} ({k.Value.Area:F2} m2 at {k.Value.At.x:F1}/{k.Value.At.y:F1}/{k.Value.At.z:F1})")));
        private static int Count(List<SpatialCityScenery.Piece> made,out int count,out string where)
        {
            var kinds=new Dictionary<string,(int N,float Area,Vector3 At)>();var sets=made.Select(p=>Of(p.Mesh)).ToArray();
            count=FaceLayers.Settle(sets,false,(a,b,at,way,area)=>{string k=made[a].Part+" on "+made[b].Part;kinds.TryGetValue(k,out var v);kinds[k]=(v.N+1,Math.Max(v.Area,area),area>v.Area?at:v.At);});
            where=Names(kinds);return count;
        }
    }
}
