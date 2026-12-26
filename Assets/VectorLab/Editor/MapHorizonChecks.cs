using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Drawn land around the maps and the shapes that carry pictures.
    public static class MapHorizonChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Map horizon: "+message);}
        private static bool Good(Vector3 v)=>!float.IsNaN(v.x+v.y+v.z)&&!float.IsInfinity(v.x+v.y+v.z);
        public static void Run()
        {
            string text="";
            foreach(var mode in new[]{RefinedDrivingTrack.Mode.CrashArea,RefinedDrivingTrack.Mode.Runway,RefinedDrivingTrack.Mode.Meadow,RefinedDrivingTrack.Mode.Circuit})
            {
                var track=new RefinedDrivingTrack(mode,wide:mode==RefinedDrivingTrack.Mode.CrashArea);var horizon=MapHorizon.For(track);var ground=horizon.CreateGround();var forest=horizon.CreateForest();
                Require(ground.Vertices.Length<65536&&forest.Vertices.Length<65536,"Fits small meshes");
                float highest=0,far=0;
                for(int t=0;t<ground.High.Length;t+=3)
                {
                    Vector3 a=ground.Vertices[ground.High[t]],b=ground.Vertices[ground.High[t+1]],c=ground.Vertices[ground.High[t+2]];
                    Require(Good(a)&&Vector3.Cross(b-a,c-a).y>0,"Land faces up in "+mode);
                }
                foreach(var p in ground.Vertices)
                {
                    double d=horizon.Distance(p.x,p.z);highest=Math.Max(highest,p.y);far=Math.Max(far,(float)d);
                    // Nothing may rise through the drivable map.
                    if(d==0)Require(p.y<(mode==RefinedDrivingTrack.Mode.Meadow?SpatialMeadow.Height(p.x,p.z,out _,out _):mode==RefinedDrivingTrack.Mode.Circuit?Circuit.Hills(p.x,p.z,out _,out _):0)-.02,"Under the map at "+p);
                }
                Require(highest>40&&far>2900,"Hills on the horizon");
                for(int i=0;i<forest.Vertices.Length;i++)
                {
                    var p=forest.Vertices[i];Require(Good(p)&&horizon.Distance(p.x,p.z)>25,"Forest stays outside the map");
                    if(mode==RefinedDrivingTrack.Mode.Runway)Require(Math.Abs(p.x)>100,"Runway ends are open");
                }
                Require(forest.High.Length/3>500&&forest.Uv.Length==forest.Vertices.Length,"Forest");
                text+=FormattableString.Invariant($" | {mode}: hills {highest:F0} m, {ground.High.Length/3} + {forest.High.Length/3} triangles");
            }
            // Picture axes run the right way round, so bumps are not inside out.
            foreach(var n in new[]{Vector3.up,Vector3.right,Vector3.left,Vector3.forward,Vector3.back})
            {
                var along=MapMesh.Along(n,out float w);var up=Vector3.Cross(n,along)*w;var p=new Vector3(3,5,7);var at=MapMesh.Project(p,n);
                var u=MapMesh.Project(p+along,n)-at;var v=MapMesh.Project(p+up,n)-at;
                Require(Math.Abs(u.x-1)<1e-5f&&Math.Abs(u.y)<1e-5f&&Math.Abs(v.y-1)<1e-5f&&Math.Abs(v.x)<1e-5f,"Picture axes for "+n);
            }
            var box=MapMesh.Boxes(new[]{new MapMesh.Box(new Vector3(2,1,3),new Vector3(4,2,6),30)});
            for(int t=0;t<box.High.Length;t+=3)
            {
                Vector3 a=box.Vertices[box.High[t]],b=box.Vertices[box.High[t+1]],c=box.Vertices[box.High[t+2]],n=box.Normals[box.High[t]];
                Require(Vector3.Dot(Vector3.Cross(b-a,c-a),n)>0&&Vector3.Dot(n,a-new Vector3(2,1,3))>0,"Boxes face outward");
            }
            int firs=0,trees=0;foreach(var item in SpatialMeadowScenery.Items)if(!item.Rock){trees++;if(SpatialMeadowScenery.IsFir(item))firs++;}
            Require(firs>trees/4&&firs<trees*3/4+20,"Both kinds of trees "+firs+" of "+trees);
            Debug.Log("VECTOR LAB MAP HORIZON PASS"+text+" | "+firs+" firs, "+(trees-firs)+" leaf trees");
        }
    }
}
