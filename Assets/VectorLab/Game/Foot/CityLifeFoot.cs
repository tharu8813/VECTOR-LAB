using System;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The player on foot as part of the town: drivers stop for them, people walk
    // around them, and nothing is put down or taken away in front of them.
    public sealed partial class CityLife
    {
        private TrafficVehicle foot;
        private bool footOut;
        private TrafficVector footAt,footStood;
        private double footSince;
        public void OnFoot(TrafficVector at,TrafficVector velocity)
        {
            if(foot==null){foot=new TrafficVehicle{Walker=true,Length=.6,Width=.6};World.Join(foot);}
            footOut=true;footAt=at;
            // Like the others, they concern drivers only on the road.
            if(SpatialCity.Curb(at.X,at.Z,out _,out _)<-.3){foot.Position=Away(80);foot.Speed=0;footStood=foot.Position;return;}
            // For how long they have been standing there.
            if((at-footStood).Length>.4||velocity.Length>.3){footStood=at;footSince=World.Time;}foot.StoppedTime=World.Time-footSince;
            foot.Position=at;foot.Speed=velocity.Length;if(foot.Speed>.1)foot.Heading=velocity.Angle;
        }
        // Carried by a bus: there for the city, but in nobody's way.
        public void InBus(TrafficVector at){footOut=true;footAt=at;if(foot!=null){foot.Position=Away(80);foot.Speed=0;}}
        public void OffFoot(){footOut=false;if(foot!=null){foot.Position=Away(80);foot.Speed=0;}}
        private bool Unseen(TrafficVector p,double far)=>(p-Player.Position).Length>far&&(!footOut||(p-footAt).Length>far);
        private void GiveWay(Person p,ref TrafficVector wish)
        {
            if(!footOut)return;var gap=p.Position-footAt;double d=gap.Length;if(d>1.3||d<1e-3)return;
            wish+=gap*((1.3-d)*1.1/d);if(TrafficVector.Dot(gap,wish)>=0)return;
            // To their right, but not off the kerb: then to the other side. Nobody walks through somebody.
            var side=wish.Normalized.Left*-1;var beside=p.Position+side*.7;if(!p.Path.Exists(q=>q.OnRoad)&&SpatialCity.Curb(beside.X,beside.Z,out _,out _)>-.3)side*=-1;
            wish+=side*((SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>-.8?1.3:.7)*(1.3-d));if(d<.5){double into=TrafficVector.Dot(wish,gap*(1/d));if(into<0)wish-=gap*(into/d);}
        }
    }
}
