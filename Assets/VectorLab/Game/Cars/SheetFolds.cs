using System;
using UnityEngine;

namespace VectorLab.Research
{
    // How the sheet metal of a crushed car lies. Plain numbers only: CarBodySkin and its Burst twin both use it.
    public static class SheetFolds
    {
        // Sheet metal hardly becomes shorter: pushed together it lays itself into folds across that direction, flat between
        // sharp creases. How far they stand out follows from the length that is missing.
        public const float FoldLength=.23f,Steepest=.62f;
        private const int Count=7;
        // No array: the Burst version reads them too.
        private static Vector3 Ways(int k)=>k switch{0=>new Vector3(1,0,0),1=>new Vector3(0,1,0),2=>new Vector3(0,0,1),3=>new Vector3(.7071f,0,.7071f),4=>new Vector3(-.7071f,0,.7071f),5=>new Vector3(0,.7071f,.7071f),_=>new Vector3(0,-.7071f,.7071f)};
        public static bool Fold(Vector3 q,Vector3 way,Vector3 wide,Vector3 slant,out Vector3 was,out float high,out float slope,out float crease)
        {
            was=Vector3.zero;high=slope=crease=0;var t=Vector3.Cross(Math.Abs(way.y)<.9f?new Vector3(0,1,0):new Vector3(1,0,0),way).normalized;var b=Vector3.Cross(way,t);
            Vector3 Pulled(Vector3 a)=>new Vector3(wide.x*a.x+slant.x*a.y+slant.z*a.z,slant.x*a.x+wide.y*a.y+slant.y*a.z,slant.z*a.x+slant.y*a.y+wide.z*a.z);
            float tt=Vector3.Dot(t,Pulled(t)),bb=Vector3.Dot(b,Pulled(b)),tb=Vector3.Dot(t,Pulled(b)),half=(tt+bb)*.5f,root=(float)Math.Sqrt((tt-bb)*(tt-bb)*.25f+tb*tb);
            float missing=1-(float)Math.Sqrt(Math.Max(.05f,half-root));if(missing<.012f)return false;
            // The direction it was pushed together in.
            float angle=.5f*(float)Math.Atan2(2*tb,tt-bb)+(float)Math.PI*.5f;was=t*(float)Math.Cos(angle)+b*(float)Math.Sin(angle);
            float share=Math.Min(1,(missing-.012f)/.04f);missing=Math.Min(missing,.4f);float steep=share*Math.Min(Steepest,(float)Math.Sqrt(1/((1-missing)*(1-missing))-1)),sum=0;
            // No two folds of a crumpled sheet are alike.
            float drift=.42f*(float)Math.Sin(q.x*4.1f+q.y*3.7f+1.3f)+.33f*(float)Math.Sin(q.z*3.3f-q.x*3.1f)+.2f*(float)Math.Sin(q.y*6.9f+q.z*2.3f+.6f);
            for(int k=0;k<Count;k++)
            {
                float with=Vector3.Dot(was,Ways(k)),w=with*with;w*=w;w*=w;if(w<.02f)continue;
                float turn=Vector3.Dot(q,Ways(k))/FoldLength+drift+k*.37f;
                high+=w*(Crease(turn,out float one)*FoldLength+Crease(turn*2.63f+drift,out float two)*FoldLength*.1f);slope+=w*Math.Sign(with)*(one+two*.26f);sum+=w;
            }
            if(sum<=0)return false;high*=steep/sum;slope*=steep/sum;crease=Math.Min(1,steep*1.6f);return true;
        }
        // Up and down between creases with a slope of one, a little round at the creases.
        private static float Crease(float at,out float slope)
        {
            float f=at-(float)Math.Floor(at),up=f<.5f?f:1-f;slope=f<.5f?1:-1;float edge=Math.Min(up,.5f-up);
            const float round=.05f;if(edge<round){float in01=edge/round;slope*=in01;up=up<.25f?round*.5f+up*up/(2*round):.5f-round*.5f-(.5f-up)*(.5f-up)/(2*round);}
            return up-.25f;
        }
        // Folded flat: keep the old direction instead of none.
        public static Vector3 Upright(Vector3 t,Vector3 b,Vector3 old)
        {
            var n=Vector3.Cross(t,b);float length=n.magnitude;return length>1e-4f?n/length:old;
        }
    }
}
