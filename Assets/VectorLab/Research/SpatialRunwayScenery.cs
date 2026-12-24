using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Airport buildings and lights of the runway. Solid parts feed both the
    // obstacle field and the drawing; the rest is only drawn.
    public static class SpatialRunwayScenery
    {
        public enum Part { Wall, Roof, Glass, Door, Concrete, WhiteLight, GreenLight, RedLight, FloodLight }
        public readonly struct Piece
        {
            public readonly Vector3 Min,Max;
            public readonly Part Kind;
            public readonly bool Solid;
            public Piece(float x0,float x1,float y0,float y1,float z0,float z1,Part kind,bool solid)
            {Min=new Vector3(x0,y0,z0);Max=new Vector3(x1,y1,z1);Kind=kind;Solid=solid;}
        }
        // Paved area between the runway and the buildings.
        public const float ApronMinX=-64,ApronMinZ=20,ApronMaxZ=430;
        public const float EndBarrierZ=RefinedDrivingTrack.RunwayLength+45;
        private static Piece[] pieces;
        public static IReadOnlyList<Piece> Pieces=>pieces??(pieces=Create());
        private static Piece[] Create()
        {
            var list=new List<Piece>();
            void Solid(float x0,float x1,float y0,float y1,float z0,float z1,Part kind)=>list.Add(new Piece(x0,x1,y0,y1,z0,z1,kind,true));
            void Detail(float x0,float x1,float y0,float y1,float z0,float z1,Part kind)=>list.Add(new Piece(x0,x1,y0,y1,z0,z1,kind,false));
            // Bases go below the ground so that nothing slips under a wall.
            foreach(float z in new[]{30f,80f,330f,380f})
            {
                Solid(-97,-67,-1,11,z,z+36,Part.Wall);Detail(-97.5f,-66.5f,11,11.8f,z-.5f,z+36.5f,Part.Roof);
                Detail(-67,-66.9f,0,8.5f,z+4,z+32,Part.Door);
            }
            Solid(-95,-70,-1,13,180,300,Part.Wall);Detail(-96,-67,13,13.8f,179,301,Part.Roof);
            for(int i=0;i<2;i++)Detail(-70,-69.9f,1.5f+6*i,5.5f+6*i,184,296,Part.Glass);
            // Control tower; the cabin overhangs the shaft.
            Solid(-86,-79,-1,30,143,150,Part.Concrete);
            Solid(-88,-77,30,31,141,152,Part.Concrete);Solid(-87.5f,-77.5f,31,34,141.5f,151.5f,Part.Glass);
            Detail(-88,-77,34,34.6f,141,152,Part.Roof);
            // Fire stations beyond the taxiway.
            foreach(float z in new[]{985f,1985f})
            {
                Solid(84,97,-1,7,z,z+30,Part.Wall);Detail(83.5f,97.5f,7,7.6f,z-.5f,z+30.5f,Part.Roof);
                for(int i=0;i<4;i++)Detail(83.9f,84,0,4.5f,z+2+7*i,z+7+7*i,Part.Door);
            }
            // Stops a car that never braked, just past the paved end.
            Solid(-RefinedDrivingTrack.RunwayHalfWidth-3,RefinedDrivingTrack.RunwayHalfWidth+3,-1,2.2f,EndBarrierZ,EndBarrierZ+1.5f,Part.Concrete);
            void Light(float x,float z,Part kind)=>Detail(x-.14f,x+.14f,0,.3f,z-.14f,z+.14f,kind);
            float edge=RefinedDrivingTrack.RunwayHalfWidth+.6f,end=RefinedDrivingTrack.RunwayLength;
            for(float z=0;z<=end;z+=60){Light(-edge,z,Part.WhiteLight);Light(edge,z,Part.WhiteLight);}
            for(int i=-10;i<=10;i++){if(Math.Abs(i)>1)Light(2.2f*i,-29,Part.GreenLight);Light(2.2f*i,end+31,Part.RedLight);}
            foreach(var lamp in FloodLights)Detail(lamp.Position.x-.2f,lamp.Position.x+.2f,lamp.Position.y,lamp.Position.y+.25f,lamp.Position.z-.8f,lamp.Position.z+.8f,Part.FloodLight);
            return list.ToArray();
        }
        // Rubber sheets around both touchdown zones, clear of the lines' height.
        public static IEnumerable<MapMesh.Box> Rubber
        {
            get
            {
                for(int end=0;end<2;end++)for(int i=0;i<12;i++)
                {
                    float z=190+38*i,x=i%2==0?-3.6f:3.4f;
                    yield return new MapMesh.Box(new Vector3(x+(i%3-1)*.9f,.017f+.0008f*(i%4),end==0?z:RefinedDrivingTrack.RunwayLength-z),new Vector3(9,0,70),end==0?0:180);
                }
            }
        }
        // Lamps on the fronts of the buildings, shining down and away from the wall.
        public readonly struct FloodLight
        {
            public readonly Vector3 Position,Direction;
            public FloodLight(float x,float y,float z,float away)
            {Position=new Vector3(x,y,z);Direction=new Vector3(1.4f*away,-1,0).normalized;}
        }
        public static readonly FloodLight[] FloodLights=CreateFloodLights();
        private static FloodLight[] CreateFloodLights()
        {
            var list=new List<FloodLight>();
            foreach(float z in new[]{30f,80f,330f,380f})list.Add(new FloodLight(-66.2f,10,z+18,1));
            foreach(float z in new[]{195f,240f,285f})list.Add(new FloodLight(-66.7f,12.4f,z,1));
            foreach(float z in new[]{985f,1985f})list.Add(new FloodLight(83.2f,6,z+15,-1));
            return list.ToArray();
        }
        public static SpatialObstacleField CreateField()
        {
            var boxes=new List<StaticBoxContact>();
            foreach(var p in Pieces)if(p.Solid)boxes.Add(new StaticBoxContact(p.Min,p.Max));
            return new SpatialObstacleField(boxes.ToArray());
        }
        // Every box of one kind in one mesh, without the hidden bottoms.
        public static SpatialDrivingRoadPreset.SurfaceMesh CreateMesh(Part kind)
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var triangles=new List<int>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                var n=Vector3.Cross(b-a,c-a).normalized;int first=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                for(int i=0;i<4;i++)normals.Add(n);
                triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);
                triangles.Add(first);triangles.Add(first+2);triangles.Add(first+3);
            }
            foreach(var p in Pieces)
            {
                if(p.Kind!=kind)continue;
                Vector3 l=p.Min,h=p.Max;Vector3 V(int x,int y,int z)=>new Vector3(x==0?l.x:h.x,y==0?l.y:h.y,z==0?l.z:h.z);
                Quad(V(0,1,0),V(0,1,1),V(1,1,1),V(1,1,0));
                Quad(V(0,0,0),V(0,1,0),V(1,1,0),V(1,0,0));Quad(V(1,0,1),V(1,1,1),V(0,1,1),V(0,0,1));
                Quad(V(0,0,1),V(0,1,1),V(0,1,0),V(0,0,0));Quad(V(1,0,0),V(1,1,0),V(1,1,1),V(1,0,1));
            }
            return new SpatialDrivingRoadPreset.SurfaceMesh(vertices.ToArray(),normals.ToArray(),triangles.ToArray(),Array.Empty<int>());
        }
    }
}
