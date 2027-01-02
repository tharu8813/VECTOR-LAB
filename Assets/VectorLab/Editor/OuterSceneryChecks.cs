using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The land outside as it is drawn: how much there is, that no road is buried, and that nothing solid stands on it.
    public static class OuterSceneryChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Outer scenery: "+what);}
        private static void PortalChecks(IEnumerable<SpatialCityScenery.Piece> pieces)
        {
            OuterLand.Way way=null;
            foreach(var route in OuterLand.Ways)if(route.Name=="East"&&route.Length>750){way=route;break;}
            Require(way!=null,"Mountain route exists");
            foreach(int direction in new[]{1,-1})
            {
                double last=0;
                for(int d=-18;d<=24;d++)
                {
                    double s=direction>0?250+d:690-d;
                    OuterLand.At(way,s,1.5,out double x,out double z,out double y,out double dx,out double dz);
                    var right=new Vector3((float)dz,0,(float)-dx)*direction;
                    double mix=SpatialCityScenery.TunnelSound(new Vector3((float)x,(float)y+1.4f,(float)z),right,out _,out double offset);
                    Require(mix>=last-.001&&mix-last<.06,"Smooth acoustic transition at both mouths");
                    if(d>1)Require(offset*direction<0,"Wall nearer the correct ear");
                    last=mix;
                }
                Require(last>.99,"Full tunnel tail");
            }
            // Intersect a transverse line with the actual yellow triangles.
            foreach(double at in new[]{256.75,470.75,681.75})
            {
                OuterLand.At(way,at,0,out double x,out double z,out double y,out double dx,out double dz);
                double Along(Vector3 a)=>(a.x-x)*dx+(a.z-z)*dz;
                int hits=0;
                foreach(var part in pieces)
                {
                    if(!part.Outer||part.Part!=SpatialCityScenery.Part.LineYellow)continue;
                    var mesh=part.Mesh;
                    for(int i=0;i<mesh.High.Length;i+=3)
                    {
                        var a=mesh.Vertices[mesh.High[i]];var b=mesh.Vertices[mesh.High[i+1]];var c=mesh.Vertices[mesh.High[i+2]];
                        if(Math.Abs(a.y-y)>.2||Math.Abs((a.z-z)*dx-(a.x-x)*dz)>1)continue;
                        double u=Along(a),v=Along(b),w=Along(c);
                        if(Math.Min(u,Math.Min(v,w))<0&&Math.Max(u,Math.Max(v,w))>0)hits++;
                    }
                }
                Require(hits==4,"Two yellow ribbons, two triangles each at "+at+" m, found "+hits);
            }
        }
        public static void Run()
        {
            SpatialCity.Use(SpatialCity.Plan.Seoul);
            try
            {
                var clock=System.Diagnostics.Stopwatch.StartNew();var field=SpatialCityScenery.CreateField();double solids=clock.Elapsed.TotalSeconds;clock.Restart();var pieces=SpatialCityScenery.CreateMeshes();double drawn=clock.Elapsed.TotalSeconds;long corners=0,faces=0,all=0;int count=0;var by=new Dictionary<string,(int N,long T)>();
                foreach(var p in pieces){all+=p.Mesh.High.Length/3;if(!p.Outer)continue;count++;corners+=p.Mesh.Vertices.Length;faces+=p.Mesh.High.Length/3;by.TryGetValue(p.Part.ToString(),out var b);by[p.Part.ToString()]=(b.N+1,b.T+p.Mesh.High.Length/3);foreach(var v in p.Mesh.Vertices)Require(!float.IsNaN(v.x+v.y+v.z),"A corner nowhere in "+p.Part);}
                string text="";foreach(var b in by)text+=F($" {b.Key} {b.Value.N}/{b.Value.T/1000}k");
                PortalChecks(pieces);
                // Nothing solid on the lanes, but for the wall between both ways.
                var near=new int[64];foreach(var w in OuterLand.Ways)for(double s=w.A.Gate>=0?20:0;s<w.Length;s+=3)for(int l=-w.Lanes;l<=w.Lanes;l++)
                {
                    if(l==0)continue;OuterLand.At(w,s,Math.Sign(l)*(Math.Abs(l)-.5)*w.Lane,out double x,out double z,out double y,out _,out _);int n=field.Select(x,z,1.1f,near);for(int i=0;i<n;i++){var b=field.Box(near[i]);if(b.Max.y>y+.2&&b.Min.y<y+2&&!(OuterLand.Find((b.Min.x+b.Max.x)*.5,(b.Min.z+b.Max.z)*.5,out _,out _,out double middle)&&Math.Abs(Math.Abs(middle)-(Math.Abs(middle)<1?0:w.Half+(Math.Abs(middle)<w.Half+.7?.35:1.1)))<.1))Require(false,F($"{b.Min} to {b.Max} stands on {w.Name} {w.Id} at {x:F0} {z:F0}"));}
                }
                // The land that is drawn lies below everything that is paved and nowhere else far from what carries the wheels.
                double over=-9,off=0;string where="",far="";foreach(var p in pieces)if(p.Outer&&p.Far&&p.Part!=SpatialCityScenery.Part.Road&&p.Part!=SpatialCityScenery.Part.Sea&&p.Part!=SpatialCityScenery.Part.Sand)for(int i=0;i+2<p.Mesh.High.Length;i+=3)
                {
                    var c=(p.Mesh.Vertices[p.Mesh.High[i]]+p.Mesh.Vertices[p.Mesh.High[i+1]]+p.Mesh.Vertices[p.Mesh.High[i+2]])*(1f/3);if(!OuterLand.Beyond(c.x,c.z)||p.Mesh.Normals[p.Mesh.High[i]].y<.5f)continue;if(OuterLand.Find(c.x,c.z,out var w,out double s,out _)&&w.OnBridge(s))continue;double h=c.y-OuterLand.Rise(c.x,c.z),e=OuterLand.Edge(c.x,c.z,out _,out _);
                    if(e<0&&h>over){over=h;where=F($"{c.x:F0} {c.z:F0}");}if(e>4&&p.Part!=SpatialCityScenery.Part.White&&OuterLand.Open(c.x,c.z)&&!OuterLand.OnCircuit(c.x,c.z)&&Math.Abs(h)>off){off=Math.Abs(h);far=F($"{c.x:F0} {c.z:F0}");}
                }
                string line=F($"{count} pieces, {corners/1000}k corners, {faces/1000}k of {all/1000}k faces, solids in {solids:F1} s, meshes in {drawn:F1} s, {field.Count} solids; land over the paving {over:F2} at {where}, off by {off:F2} at {far};{text}");Require(over<.012&&off<1.5&&corners<4200000,line);Debug.Log("VECTOR LAB OUTER SCENERY PASS | "+line);
            }
            finally{SpatialCity.Use(SpatialCity.Plan.Town);}
        }
    }
}
