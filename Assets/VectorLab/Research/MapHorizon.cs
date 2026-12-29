using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Land beyond the drivable map, drawing only: a wide ring that starts at
    // the edge of the map, rises into hills and carries strips of forest.
    public sealed class MapHorizon
    {
        private static readonly float[] Rings={-6,0,8,20,40,70,110,170,250,360,500,700,950,1300,1750,2300,3000};
        public const float Reach=3000,StripStep=15,StripHeight=15;
        private readonly float minX,maxX,minZ,maxZ,hills,clear;
        private readonly bool meadow,circuit;
        private readonly double seed;
        // Around all of the land outside of the city: hills go on where they end there, and in the west lies the open sea.
        private bool world;
        // Clear keeps the forest away from the ends of a runway.
        public MapHorizon(float minX,float maxX,float minZ,float maxZ,float hills,bool meadow=false,float clear=0,bool circuit=false)
        {this.circuit=circuit;this.minX=minX;this.maxX=maxX;this.minZ=minZ;this.maxZ=maxZ;this.hills=hills;this.meadow=meadow;this.clear=clear;seed=minX*.013+maxZ*.007;}
        public static MapHorizon For(RefinedDrivingTrack track)
        {
            bool runway=track.Scenario==RefinedDrivingTrack.Mode.Runway;
            // Behind the hills around the city; one sees over them from the tower.
            if(track.Scenario==RefinedDrivingTrack.Mode.City&&OuterLand.Here)return new MapHorizon((float)OuterLand.West,(float)OuterLand.East,(float)OuterLand.South,(float)OuterLand.North,190){world=true};
            if(track.Scenario==RefinedDrivingTrack.Mode.City){const float past=570;return new MapHorizon((float)SpatialCity.EdgeMinX-past,(float)SpatialCity.EdgeMaxX+past,(float)SpatialCity.EdgeMinZ-past,(float)SpatialCity.EdgeMaxZ+past,190);}
            if(track.Scenario==RefinedDrivingTrack.Mode.Meadow)return new MapHorizon(-SpatialMeadow.HalfSize,SpatialMeadow.HalfSize,-SpatialMeadow.HalfSize,SpatialMeadow.HalfSize,150,true);
            if(track.Scenario==RefinedDrivingTrack.Mode.Circuit)return new MapHorizon(-Circuit.BoundHalfWidth,Circuit.BoundHalfWidth,Circuit.BoundMinZ,Circuit.BoundMaxZ,170,false,0,true);
            return new MapHorizon(-track.BoundHalfWidth,track.BoundHalfWidth,track.BoundMinZ,track.BoundMaxZ,runway?110:130,false,runway?130:0);
        }
        public double Distance(double x,double z)
        {
            double dx=Math.Max(0,Math.Max(minX-x,x-maxX)),dz=Math.Max(0,Math.Max(minZ-z,z-maxZ));
            return Math.Sqrt(dx*dx+dz*dz);
        }
        private static double Smooth(double a,double b,double x){x=Math.Max(0,Math.Min(1,(x-a)/(b-a)));return x*x*(3-2*x);}
        public float Height(double x,double z)
        {
            double d=Distance(x,z),y=meadow?SpatialMeadow.Height(x,z,out _,out _):circuit?Circuit.Hills(x,z,out _,out _):0;
            double rough=.5+.5*Math.Sin(x/310+seed)*Math.Sin(z/370+1.7+seed)+.28*Math.Sin((x+z)/170+seed*2)+.14*Math.Sin((x-1.7*z)/83);
            if(world)
            {
                double cx=Math.Max(minX+20,Math.Min(maxX-20,x)),cz=Math.Max(minZ+20,Math.Min(maxZ-20,z)),land=OuterLand.Ground(cx,cz),wet=1-Smooth(-1900,-1150,x);
                return (float)((land*(1-Smooth(0,900,d))+(60+hills*rough)*Smooth(0,900,d))*(1-wet)-14*wet);
            }
            y+=hills*Smooth(150,2600,d)*Math.Max(.12,rough)+4*Smooth(20,200,d)*Math.Sin(x/95+seed)*Math.Sin(z/120);
            return (float)y;
        }
        private Vector3 Normal(double x,double z)
        {
            const double e=2;return new Vector3(-(Height(x+e,z)-Height(x-e,z))/(float)(2*e),1,-(Height(x,z+e)-Height(x,z-e))/(float)(2*e)).normalized;
        }
        private static List<float> Steps(float from,float to,float step)
        {
            int n=Math.Max(1,(int)Math.Round((to-from)/step));var list=new List<float>();
            for(int i=0;i<n;i++)list.Add(from+(to-from)*i/n);
            return list;
        }
        public SpatialDrivingRoadPreset.SurfaceMesh CreateGround()
        {
            // The same walk around the map for every ring, two metres apart where hills must meet.
            var around=new List<(float X,float Z,double SideX,double SideZ)>();float step=meadow?4:circuit?5:15;
            foreach(float x in Steps(minX,maxX,step))around.Add((x,minZ,0,-1));
            Corner(maxX,minZ,1,-1);foreach(float z in Steps(minZ,maxZ,step))around.Add((maxX,z,1,0));
            Corner(maxX,maxZ,1,1);foreach(float x in Steps(minX,maxX,step))around.Add((maxX+minX-x,maxZ,0,1));
            Corner(minX,maxZ,-1,1);foreach(float z in Steps(minZ,maxZ,step))around.Add((minX,maxZ+minZ-z,-1,0));
            Corner(minX,minZ,-1,-1);
            // A quarter turn, always the same way round.
            void Corner(float x,float z,int sx,int sz)
            {
                for(int i=0;i<=8;i++){double a=Math.PI*i/16,first=Math.Cos(a),last=Math.Sin(a);around.Add((x,z,sx==sz?sx*first:sx*last,sx==sz?sz*last:sz*first));}
            }
            int count=around.Count;var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector3>();var triangles=new List<int>();
            for(int r=0;r<Rings.Length;r++)foreach(var p in around)
            {
                float x=(float)(p.X+p.SideX*Rings[r]),z=(float)(p.Z+p.SideZ*Rings[r]);
                // The first ring dives under the map, so no gap can show.
                vertices.Add(new Vector3(x,Height(x,z)-(r==0?.5f:.03f),z));normals.Add(r==0?Vector3.up:Normal(x,z));
                // Bent more and more, so the repeating picture draws no stripes on the hills.
                double bend=34*Smooth(10,260,Rings[r]);
                uv.Add(new Vector3((float)(x+bend*Math.Sin(z/97+x/230)),(float)(z+bend*Math.Sin(x/81-z/210)),0));
            }
            for(int r=0;r<Rings.Length-1;r++)for(int i=0;i<count;i++)
            {
                int a=r*count+i,b=r*count+(i+1)%count,c=a+count,d=b+count;
                Add(a,b,d);Add(a,d,c);
            }
            void Add(int a,int b,int c)
            {
                var up=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);
                if(up.sqrMagnitude<1e-6f)return;
                triangles.Add(a);if(up.y>0){triangles.Add(b);triangles.Add(c);}else{triangles.Add(c);triangles.Add(b);}
            }
            return new SpatialDrivingRoadPreset.SurfaceMesh(vertices.ToArray(),normals.ToArray(),triangles.ToArray(),Array.Empty<int>(),uv.ToArray());
        }
        // Cards of far trees along winding lines on the hills.
        public SpatialDrivingRoadPreset.SurfaceMesh CreateForest()
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector3>();var triangles=new List<int>();uint state=20261225;
            double Next(){state=state*1664525u+1013904223u;return (state>>8)/16777216.0;}
            for(int i=0;i<8;i++)Next();
            for(int strip=0;strip<230;strip++)
            {
                // Mostly near the map, where single trees can still be told apart.
                double d=45+1500*Math.Pow(Next(),1.7),x,z,length=2*(maxX-minX+maxZ-minZ),at=Next()*length;
                double w=maxX-minX,h=maxZ-minZ,heading;
                if(at<w){x=minX+at;z=minZ-d;heading=0;}else if((at-=w)<w){x=minX+at;z=maxZ+d;heading=0;}
                else if((at-=w)<h){x=minX-d;z=minZ+at;heading=Math.PI/2;}else{x=maxX+d;z=minZ+at-h;heading=Math.PI/2;}
                if(at>=h&&heading>0)z=minZ+at-h;
                heading+=(Next()-.5)*1.2;double curve=(Next()-.5)*.10,u=Next();int steps=6+(int)(Next()*16);float tall=StripHeight*(float)(.75+.6*Next());bool joined=false;
                for(int i=0;i<=steps;i++)
                {
                    bool keep=Distance(x,z)>30&&Math.Abs(x)>clear;
                    if(keep)
                    {
                        var foot=new Vector3((float)x,Height(x,z)-1.2f,(float)z);int first=vertices.Count;
                        vertices.Add(foot);vertices.Add(foot+Vector3.up*tall);
                        // Lit like an open crown from every side.
                        for(int k=0;k<2;k++){normals.Add(Vector3.up);uv.Add(new Vector3((float)(u+i*.25),k,0));}
                        if(joined)triangles.AddRange(new[]{first-2,first-1,first+1,first-2,first+1,first});
                    }
                    joined=keep;heading+=curve;x+=Math.Cos(heading)*StripStep;z+=Math.Sin(heading)*StripStep;
                }
            }
            return new SpatialDrivingRoadPreset.SurfaceMesh(vertices.ToArray(),normals.ToArray(),triangles.ToArray(),Array.Empty<int>(),uv.ToArray());
        }
    }
}
