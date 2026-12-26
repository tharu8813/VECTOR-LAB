using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Shared reset-time physics and visual configuration. No mesh collision.
    public static class SpatialDrivingRoadPreset
    {
        public enum Mode { Legacy, AdvancedFlat, Curb, LowGrip, SplitGrip, GripStep, GripSwap, Grade, Bank, Ripple }
        public const int Count=10;
        public const float TransitionZ=6,CurbHeight=.15f,LowGrip=.2f,Cell=.5f;
        private static readonly string[] names={"LEGACY","ADVANCED FLAT","CURB 15 cm","LOW GRIP","SPLIT GRIP","GRIP STEP","GRIP SWAP","GRADE 10%","BANK 10%","RIPPLE"};
        private static readonly string[] instructions={"Flat test pad.","Advanced flat test pad.","Raised 15 cm curb at Z = 6 m.","Low grip 0.2 over the entire pad.","Left grip 1.0 / right 0.2.","Grip 1.0 -> 0.2 at Z = 6 m.","Left/right grip swaps at Z = 6 m.","10% uphill grade.","10% cross slope, rising to the right.","5 cm sinusoidal surface, wavelength 8 m."};
        public static string Name(Mode mode)=>names[(int)mode];
        public static string Instruction(Mode mode)=>instructions[(int)mode];
        public static RefinedSpatialRoad Create(Mode mode)
        {
            switch(mode)
            {
                case Mode.Legacy:case Mode.AdvancedFlat:return null;
                case Mode.Curb:return new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Curb,CurbHeight,
                    curbStart:TransitionZ,useCurbCcd:true,useBodyTerrainContact:true,bodyTerrainFriction:.4f);
                case Mode.LowGrip:return Road(grip:LowGrip);
                case Mode.SplitGrip:return Road(layout:RefinedSpatialRoad.GripLayout.SplitX);
                case Mode.GripStep:return Road(layout:RefinedSpatialRoad.GripLayout.StepZ);
                case Mode.GripSwap:return Road(layout:RefinedSpatialRoad.GripLayout.SplitThenSwap);
                case Mode.Grade:return Road(RefinedSpatialRoad.Profile.Grade,.1f);
                case Mode.Bank:return Road(RefinedSpatialRoad.Profile.Bank,.1f);
                case Mode.Ripple:return Road(RefinedSpatialRoad.Profile.Ripple,.05f);
                default:throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }
        private static RefinedSpatialRoad Road(RefinedSpatialRoad.Profile shape=RefinedSpatialRoad.Profile.Flat,float amplitude=0,
            float grip=1,RefinedSpatialRoad.GripLayout layout=RefinedSpatialRoad.GripLayout.Uniform)=>
            new RefinedSpatialRoad(shape,amplitude,grip:grip,useClosestPointContact:true,
                useBodyTerrainContact:true,bodyTerrainFriction:.4f,gripLayout:layout,alternateGrip:LowGrip,gripTransitionZ:TransitionZ);
        public sealed class SurfaceMesh
        {
            public readonly Vector3[] Vertices,Normals;
            public readonly int[] High,Low;
            // Null: laid over the shape in metres, see MapMesh.
            public readonly Vector3[] Uv;
            internal SurfaceMesh(Vector3[] vertices,Vector3[] normals,int[] high,int[] low,Vector3[] uv=null)
            {Vertices=vertices;Normals=normals;High=high;Low=low;Uv=uv;}
        }
        // One square of the meadow. Edges are shared, so tiles meet exactly.
        public const int MeadowTile=100,MeadowTiles=(int)SpatialMeadow.HalfSize/MeadowTile;
        public static SurfaceMesh CreateMeadowTile(int tileX,int tileZ)
        {
            const int cells=50;
            var vertices=new Vector3[(cells+1)*(cells+1)];var normals=new Vector3[vertices.Length];var triangles=new List<int>(cells*cells*6);
            for(int z=0;z<=cells;z++)
            for(int x=0;x<=cells;x++)
            {
                int index=z*(cells+1)+x,b=index+1,c=index+cells+1,d=c+1;
                MeadowPoint(tileX*MeadowTile+2.0*x,tileZ*MeadowTile+2.0*z,0,out vertices[index],out normals[index]);
                if(x<cells&&z<cells)triangles.AddRange(new[]{index,c,b,b,c,d});
            }
            return new SurfaceMesh(vertices,normals,triangles.ToArray(),Array.Empty<int>());
        }
        // The same tile for far away. Its edges hang down, so no gap shows beside a fine one.
        public static SurfaceMesh CreateFarMeadowTile(int tileX,int tileZ)
        {
            const int cells=12,side=cells+3;
            var vertices=new Vector3[side*side];var normals=new Vector3[vertices.Length];var triangles=new List<int>();
            for(int z=0;z<side;z++)
            for(int x=0;x<side;x++)
            {
                int index=z*side+x,b=index+1,c=index+side,d=c+1;double Along(int i)=>(double)MeadowTile*Math.Max(0,Math.Min(cells,i-1))/cells;
                MeadowPoint(tileX*MeadowTile+Along(x),tileZ*MeadowTile+Along(z),x==0||z==0||x==side-1||z==side-1?-1.2:0,out vertices[index],out normals[index]);
                if(x<side-1&&z<side-1)triangles.AddRange(new[]{index,c,b,b,c,d});
            }
            return new SurfaceMesh(vertices,normals,triangles.ToArray(),Array.Empty<int>());
        }
        // Dirt road ribbon, lifted above the coarser grass mesh. It is wider than
        // the road, because its picture ends in a ragged edge.
        public const float RoadPictureWidth=9.2f,RoadPictureLength=18.4f;
        public static SurfaceMesh CreateMeadowRoad()
        {
            const int across=5;int rows=(int)(2*SpatialMeadow.HalfSize)+1;
            var vertices=new Vector3[across*rows];var normals=new Vector3[vertices.Length];var uv=new Vector3[vertices.Length];var triangles=new List<int>();
            for(int z=0;z<rows;z++)
            for(int x=0;x<across;x++)
            {
                double wz=z-SpatialMeadow.HalfSize,wx=SpatialMeadow.RoadX(wz,out _)+RoadPictureWidth*(x/(across-1.0)-.5);
                int index=z*across+x,b=index+1,c=index+across,d=c+1;
                MeadowPoint(wx,wz,.018,out vertices[index],out normals[index]);uv[index]=new Vector3(x/(across-1f),z/RoadPictureLength,0);
                if(x<across-1&&z<rows-1)triangles.AddRange(new[]{index,c,b,b,c,d});
            }
            return new SurfaceMesh(vertices,normals,triangles.ToArray(),Array.Empty<int>(),uv);
        }
        private static void MeadowPoint(double x,double z,double lift,out Vector3 point,out Vector3 normal)
        {
            double y=SpatialMeadow.Height(x,z,out double dx,out double dz);
            point=new Vector3((float)x,(float)(y+lift),(float)z);normal=new Vector3((float)-dx,1,(float)-dz).normalized;
        }
        // Ramps only, lifted 3 mm so their edges do not flicker on the pad.
        public static SurfaceMesh CreateRampMesh(RefinedSpatialRoad road)
        {
            if(road?.Terrain==null)throw new ArgumentException("Expected terrain");
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var triangles=new List<int>();
            for(int r=0;r<road.Terrain.RampCount;r++)
            {
                var ramp=road.Terrain.RampAt(r);
                int nx=(int)Math.Ceiling((ramp.MaxX-ramp.MinX)/.2),nz=(int)Math.Ceiling((ramp.MaxZ-ramp.MinZ)/.25),first=vertices.Count,stride=nx+1;
                for(int z=0;z<=nz;z++)
                for(int x=0;x<=nx;x++)
                {
                    int index=first+z*stride+x;
                    var sample=road.At(new Vector3((float)(ramp.MinX+(ramp.MaxX-ramp.MinX)*x/nx),0,(float)(ramp.MinZ+(ramp.MaxZ-ramp.MinZ)*z/nz)));
                    vertices.Add(sample.Point+Vector3.up*.003f);normals.Add(sample.Normal);
                    if(x==nx||z==nz)continue;
                    int b=index+1,c=index+stride,d=c+1;
                    triangles.AddRange(new[]{index,c,b,b,c,d});
                }
            }
            return new SurfaceMesh(vertices.ToArray(),normals.ToArray(),triangles.ToArray(),Array.Empty<int>());
        }
        // Shared half-meter grid; preset hard material boundaries align with cells.
        public static SurfaceMesh CreateMesh(RefinedSpatialRoad road)
        {
            if(road==null||road.Shape==RefinedSpatialRoad.Profile.Curb||road.GripBlendWidth!=0)
                throw new ArgumentException("Expected continuous-height hard-material preset");
            int nx=(int)(2*RefinedDrivingTrack.HalfWidth/Cell),nz=(int)((RefinedDrivingTrack.MaxZ-RefinedDrivingTrack.MinZ)/Cell);
            int stride=nx+1;
            var vertices=new Vector3[stride*(nz+1)];var normals=new Vector3[vertices.Length];
            var high=new List<int>();var low=new List<int>();
            for(int z=0;z<=nz;z++)
            for(int x=0;x<=nx;x++)
            {
                int index=z*stride+x;
                var point=new Vector3(-RefinedDrivingTrack.HalfWidth+x*Cell,0,RefinedDrivingTrack.MinZ+z*Cell);
                var sample=road.At(point);
                vertices[index]=sample.Point;normals[index]=sample.Normal;
                if(x==nx||z==nz)continue;
                var group=road.GripAt(point+new Vector3(Cell*.5f,0,Cell*.5f))<.5f?low:high;
                int b=index+1,c=index+stride,d=c+1;
                group.Add(index);group.Add(c);group.Add(b);group.Add(b);group.Add(c);group.Add(d);
            }
            return new SurfaceMesh(vertices,normals,high.ToArray(),low.ToArray());
        }
    }
}
