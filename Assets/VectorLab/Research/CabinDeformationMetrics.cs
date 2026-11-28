using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Compare matching longitudinal stations independently of rigid motion.
    // These are skeleton-relative metrics, not passenger-space penetration.
    public static class CabinDeformationMetrics
    {
        public readonly struct Side
        {
            public readonly float Inward,WidthLoss;
            public Side(float inward,float width){Inward=inward;WidthLoss=width;}
        }
        public static Side MeasureSide(Func<int,Vector3> position,int rings,bool left,bool commonStationsOnly=false)
        {
            Validate(position,rings);
            int end=(rings-1)*7;
            float inward=0,width=0;
            for(int local=0;local<3;local++)
            {
                int a=local==0?0:local==1?2:4,b=a+1;
                Vector3 axis=position(b)-position(a)+position(end+b)-position(end+a);
                if(axis.sqrMagnitude<1e-10f)throw new InvalidOperationException("Undefined transverse reference.");
                axis=axis.normalized;
                int side=left?a:b;
                for(int ring=0;ring<rings;ring++)
                {
                    if(commonStationsOnly&&rings==5&&ring%2!=0)continue;
                    int o=ring*7;float t=ring/(float)(rings-1);
                    Vector3 reference=position(side)*(1-t)+position(end+side)*t;
                    inward=Mathf.Max(inward,Vector3.Dot(position(o+side)-reference,axis)*(left?1:-1));
                    width=Mathf.Max(width,1.44f-Vector3.Distance(position(o+a),position(o+b)));
                }
            }
            return new Side(inward,width);
        }
        public static RefinedChassis.RoofGeometry MeasureRoof(Func<int,Vector3> position,int rings,bool commonStationsOnly=false)
        {
            Validate(position,rings);
            float sag=0,height=0;
            for(int ring=0;ring<rings;ring++)
            {
                if(commonStationsOnly&&rings==5&&ring%2!=0)continue;
                int o=ring*7;
                Vector3 left=position(o+2)-position(o),right=position(o+3)-position(o+1);
                Vector3 up=left+right;
                if(up.sqrMagnitude<1e-10f)throw new InvalidOperationException("Undefined roof reference.");
                sag=Mathf.Max(sag,Vector3.Dot((position(o+2)+position(o+3))*.5f-position(o+6),up.normalized));
                height=Mathf.Max(height,Mathf.Max(.9f-left.magnitude,.9f-right.magnitude));
            }
            return new RefinedChassis.RoofGeometry(sag,height);
        }
        private static void Validate(Func<int,Vector3> position,int rings)
        {if(position==null||(rings!=3&&rings!=5))throw new ArgumentException("Expected three or five seven-node rings.");}
    }
}
