using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Rest-pose alignment only, not a solved static equilibrium.
    public static class SpatialRoadSpawn
    {
        public readonly struct Pose
        {
            public readonly float Roll,Pitch,Lift;
            public readonly Quaternion Rotation;
            public Pose(float roll,float pitch,float lift)
            {
                Roll=roll;Pitch=pitch;Lift=lift;
                Rotation=Quaternion.AngleAxis(pitch,Vector3.right)*Quaternion.AngleAxis(roll,Vector3.forward);
            }
            public Vector3 Transform(Vector3 point)=>Rotation*point+Vector3.up*Lift;
        }
        public static Pose Create(RefinedSpatialRoad road,RefinedFrontChassis model,Vector3[] hubs)
        {
            if(road==null||model==null||hubs==null||hubs.Length!=4||road.Shape==RefinedSpatialRoad.Profile.Curb)
                throw new ArgumentException("Invalid road spawn");
            var normal=road.At(Vector3.zero).Normal;
            float pitch=(float)(Math.Atan2(normal.z,normal.y)*180/Math.PI);
            float roll=(float)(Math.Atan2(-normal.x,Math.Sqrt(normal.y*normal.y+normal.z*normal.z))*180/Math.PI);
            var basis=new Pose(roll,pitch,0);
            float lift=0;
            // Keep original tire compression on planar roads; on a curved
            // road lift just enough to avoid extra initial penetration.
            // Recheck after translation because the projected point may move.
            for(int iteration=0;iteration<4;iteration++)
            {
                float extra=0;
                void RequireDistance(Vector3 local,float desired)
                {
                    var p=basis.Transform(local)+Vector3.up*lift;
                    var sample=road.ContactAt(p);
                    float distance=Vector3.Dot(p-sample.Point,sample.Normal);
                    extra=Mathf.Max(extra,(desired-distance)/sample.Normal.y);
                }
                for(int i=0;i<4;i++)RequireDistance(hubs[i],hubs[i].y);
                for(int i=0;i<model.NodeCount;i++)
                {
                    var n=model.Node(i);RequireDistance(n.Position,n.Radius+.01f);
                }
                if(extra<=1e-6f)break;
                lift+=extra;
            }
            if(float.IsNaN(lift)||float.IsInfinity(lift)||lift>2)throw new InvalidOperationException("Road spawn clearance out of bounds");
            return new Pose(roll,pitch,lift);
        }
    }
}
