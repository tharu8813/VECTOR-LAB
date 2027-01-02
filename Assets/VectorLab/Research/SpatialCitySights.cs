using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // The great places of the city centre by name: for the map, for whoever wants to be led there, and for the stops before them.
    public static class SpatialCitySights
    {
        public sealed class Sight
        {
            public string Id,Korean,English;public SpatialCity.Block Block;
            // Its middle, and the place at the kerb where one gets out of a car.
            public double X,Z,GoalX,GoalZ;
            public string Name(bool ko)=>ko?Korean:English;
        }
        private static Sight[] all;private static SpatialCity.Block[] of;
        public static Sight[] All
        {
            get
            {
                var blocks=SpatialCity.Blocks;if(of==blocks)return all;var list=new List<Sight>();foreach(var b in blocks)
                {
                    if(b.Use!=SpatialCity.District.Landmark)continue;double x=(b.X0+b.X1)*.5,z=(b.Z0+b.Z1)*.5;var s=new Sight{Block=b,X=x,Z=z,GoalX=x,GoalZ=z};
                    if(b.Z1>300){s.Id="Palace";s.Korean="청복궁";s.English="Cheongbokgung Palace";if(SpatialCity.RoadX.Length>25)s.GoalX=SpatialCity.RoadX[25];s.GoalZ=b.Z0-3;}
                    else if(b.Z0<-300){s.Id="Terminal";s.Korean="서율역";s.English="Seoyul Station";s.GoalX=b.X1+3;}
                    else if(b.I0==24){s.Id="CityHall";s.Korean="서율시청 · 서율광장";s.English="City Hall · Seoyul Plaza";s.GoalX=b.X1+3;}
                    else{s.Id="Square";s.Korean="광덕문광장";s.English="Gwangdeokmun Square";s.GoalX=b.X0-3;}
                    list.Add(s);
                }
                all=list.ToArray();of=blocks;return all;
            }
        }
        // The one a place at the kerb belongs to.
        public static Sight At(double x,double z,double room=22){foreach(var s in All){double dx=Math.Max(0,Math.Max(s.Block.X0-x,x-s.Block.X1)),dz=Math.Max(0,Math.Max(s.Block.Z0-z,z-s.Block.Z1));if(dx*dx+dz*dz<room*room)return s;}return null;}
    }
}
