using System;
using UnityEngine;

namespace VectorLab.Research
{
    // A headlight goes out for good once the body around it is pushed in.
    public sealed class HeadlightDamage
    {
        // Judged by eye: a light bump leaves the lamp alone, a post at 20 km/h does not.
        public const float Limit=.16f;
        public const float Side=.62f,Up=.3f,Ahead=2.25f;
        public readonly RefinedFrontChassis Model;
        private readonly int[] node=new int[2];
        private readonly Vector3[] rest=new Vector3[2],now=new Vector3[2];
        private readonly bool[] broken=new bool[2];
        public bool Broken(int side)=>broken[side];
        public int Working=>(broken[0]?0:1)+(broken[1]?0:1);
        // How far ahead of the car's centre the lamp is now; a crushed nose carries it back.
        public float Reach(int side)=>Ahead+Mathf.Clamp(now[side].z-rest[side].z,-1.5f,0);
        public HeadlightDamage(RefinedFrontChassis model)
        {
            Model=model??throw new ArgumentNullException(nameof(model));
            var center=(model.Node(14).Position+model.Node(15).Position)*.5f;
            for(int side=0;side<2;side++)
            {
                var lamp=center+new Vector3(side==0?-Side:Side,Up,Ahead);float best=float.MaxValue;
                for(int i=0;i<model.NodeCount;i++)
                {
                    float distance=(model.Node(i).Position-lamp).sqrMagnitude;
                    if(distance<best){best=distance;node[side]=i;}
                }
                rest[side]=now[side]=model.Node(node[side]).Position-center;
            }
        }
        public void Follow(Func<int,Vector3> position,Vector3 center,Vector3 up,Vector3 forward)
        {
            var right=Vector3.Cross(up,forward).normalized;
            for(int side=0;side<2;side++)
            {
                var offset=position(node[side])-center;
                now[side]=new Vector3(Vector3.Dot(offset,right),Vector3.Dot(offset,up),Vector3.Dot(offset,forward));
                broken[side]|=(now[side]-rest[side]).magnitude>Limit;
            }
        }
    }
}
