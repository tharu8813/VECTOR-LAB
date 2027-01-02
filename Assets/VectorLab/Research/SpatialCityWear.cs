using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Tyre tracks, oil and mended places, laid over every lane and over its lines.
    public static partial class SpatialCityScenery
    {
        private const float Film=.010f,WornPiece=28;
        private static void Worn(Func<Part,float,float,MapBuilder> on)
        {
            // Two pictures side by side; the mended one now and then.
            float Half(int lane,int piece){uint h=unchecked((uint)(lane*73856093^piece*19349663));h=(h^(h>>13))*1274126177u;return (h>>8)%100<34?.5f:0;}
            int number=0;
            foreach(var l in SpatialCity.Links)
            {
                if(l.A.OnRing&&l.B.OnRing)continue;
                int lanes=SpatialCity.Lanes(l.Kind);float wide=(float)SpatialCity.Width(l.Kind);
                // Stop wear strips outside intersections so N-S and E-W films never overlap in a grid.
                float from=(float)(l.From+(l.AlongZ?l.A.HalfZ:l.A.HalfX)),to=(float)(l.To-(l.AlongZ?l.B.HalfZ:l.B.HalfX));
                if(to-from<.5f)continue;
                for(int k=-lanes;k<lanes;k++)
                {
                    number++;float a=(float)l.At+k*wide,b=a+wide;
                    for(int piece=(int)Math.Floor(from/WornPiece);piece*WornPiece<to;piece++)
                    {
                        float s=Math.Max(from,piece*WornPiece),e=Math.Min(to,(piece+1)*WornPiece);if(e-s<.05f)continue;
                        float midA=(a+b)*.5f,midS=(s+e)*.5f;
                        if(InUnderpass(l.AlongZ?midA:midS,l.AlongZ?midS:midA))continue;
                        float u=Half(number,piece),v0=s/WornPiece-piece,v1=e/WornPiece-piece;
                        Vector3 P(float across,float along)=>l.AlongZ?new Vector3(across,Film,along):new Vector3(along,Film,across);
                        var m=P((a+b)*.5f,(s+e)*.5f);on(Part.Wear,m.x,m.z).Quad(P(a,s),P(a,e),P(b,e),P(b,s),Vector3.up,new Vector3(u+.002f,v0,0),new Vector3(u+.002f,v1,0),new Vector3(u+.498f,v1,0),new Vector3(u+.498f,v0,0));
                    }
                }
            }
            double each=SpatialCity.RingLength/Math.Round(SpatialCity.RingLength/WornPiece);
            int ringLanes=SpatialCity.Lanes(SpatialCity.Road.Ring);
            for(int k=-ringLanes;k<ringLanes;k++)
            {
                number++;double a=k*SpatialCity.LaneWidth,b=a+SpatialCity.LaneWidth;
                for(int piece=0;piece*each<SpatialCity.RingLength-1;piece++)for(int cut=0;cut<8;cut++)
                {
                    double s=(piece+cut/8.0)*each,e=s+each/8;float u=Half(number,piece),v0=cut/8f,v1=(cut+1)/8f;
                    Vector3 P(double along,double across){SpatialCity.RingPoint(along,across,out double x,out double z,out _,out _);return new Vector3((float)x,Film,(float)z);}
                    var m=P((s+e)*.5,(a+b)*.5);on(Part.Wear,m.x,m.z).Quad(P(s,a),P(e,a),P(e,b),P(s,b),Vector3.up,new Vector3(u+.002f,v0,0),new Vector3(u+.002f,v1,0),new Vector3(u+.498f,v1,0),new Vector3(u+.498f,v0,0));
                }
            }
        }
    }
}
