using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Where taxis wait for whoever comes: a row of bays at the kerb, near the places people come out of, with one bay free behind to
    // drive in and one ahead to drive out. The stands are looked for in the streets that are there, like the bus stops.
    public static class TaxiStands
    {
        // Off for a city without any, for comparisons.
        public static bool Running=true;
        public const int Places=4;
        // The roof stands behind those who wait, from here to there along the kerb seen from the middle of the first taxi; the post with the sign ahead.
        public const double RoofBack=-6.9,RoofFront=-3.3,Sign=1.7,Post=.55;
        public const float High=2.5f;
        public sealed class Stand
        {
            public int Id,Block;
            // The middles of the places, the first in front; along the street, away from it, and the kerb beside the first.
            public readonly TrafficVector[] Row=new TrafficVector[Places];public TrafficVector Way,In,Kerb;
            // From the kerb to the back of the roof; 0: there is only the post.
            public double Back;
            public string Korean,English;
            public TrafficVector At(double along,double inland)=>Kerb+Way*along+In*inland;
            // Where one waits for the first taxi.
            public TrafficVector Wait=>At(-1,1.4);
            // On the bays, those kept free included.
            public bool Covers(TrafficVector p,double more=0){var d=p-Kerb;double a=TrafficVector.Dot(d,Way),w=TrafficVector.Dot(d,In);return a>-SpatialCityScenery.BayLength*(Places+.5)-more&&a<SpatialCityScenery.BayLength*1.5+more&&w<.2+more&&w>-2.6-more;}
        }
        private sealed class Plan{public Stand[] All=Array.Empty<Stand>();public StaticBoxContact[] Solids=Array.Empty<StaticBoxContact>();public SpatialCity.Block[] Of;public bool On;}
        private static Plan plan;
        private static Plan Now{get{lock(TownLock.Key()){if(plan==null||plan.Of!=SpatialCity.Blocks||plan.On!=Running)plan=Lay();return plan;}}}
        public static Stand[] All=>Now.All;
        public static StaticBoxContact[] Solids=>Now.Solids;
        public static bool Covers(TrafficVector p,double more=0){foreach(var s in All)if(s.Covers(p,more))return true;return false;}

        private static Plan Lay()
        {
            var p=new Plan{Of=SpatialCity.Blocks,On=Running};if(!Running||!SpatialCity.Seoul)return p;
            // The rows of bays, each from its beginning the way one drives.
            var rows=new List<List<TrafficVector>>();var ways=new List<TrafficVector>();
            foreach(var bay in SpatialCityScenery.CreateBays())
            {
                var at=new TrafficVector(bay.Center.x,bay.Center.z);var way=new TrafficVector(bay.Way.x,bay.Way.z);int k=rows.Count-1;
                if(k>=0&&TrafficVector.Dot(ways[k],way)>.9&&Math.Abs((rows[k][rows[k].Count-1]-at).Length-SpatialCityScenery.BayLength)<.1)rows[k].Add(at);else{rows.Add(new List<TrafficVector>{at});ways.Add(way);}
            }
            for(int k=0;k<rows.Count;k++)if(rows[k].Count>1&&TrafficVector.Dot(rows[k][1]-rows[k][0],ways[k])<0)rows[k].Reverse();
            var field=SpatialCityScenery.CreateBare();var reached=CityLife.Reached();var found=new List<Stand>();
            foreach(var (goal,ko,en) in Wanted())
            {
                bool near=false;foreach(var s in found)near|=(s.Kerb-goal).Length<170;if(near)continue;var tries=new List<(double D,int Row,int First)>();
                for(int k=0;k<rows.Count;k++)for(int i=Places+1;i+1<rows[k].Count;i++){double d=(rows[k][i]-goal).Length;if(d<150)tries.Add((d,k,i));}tries.Sort((a,b)=>a.D!=b.D?a.D.CompareTo(b.D):a.Row!=b.Row?a.Row.CompareTo(b.Row):a.First.CompareTo(b.First));
                // One with a roof, if there is any that is not much farther.
                Stand plain=null,roofed=null;double plainAt=0;foreach(var (d,k,i) in tries)
                {
                    if(plain!=null&&d>plainAt+50)break;var s=Fits(rows[k],ways[k],i,field,reached);if(s==null)continue;bool other=false;foreach(var q in found)other|=(q.Kerb-s.Kerb).Length<150;if(other)continue;
                    if(s.Back>0){roofed=s;break;}if(plain==null){plain=s;plainAt=d;}
                }
                var pick=roofed??plain;if(pick==null)continue;pick.Id=found.Count;pick.Korean=ko+" 택시 승강장";pick.English="Taxi stand, "+en;found.Add(pick);if(found.Count>=12)break;
            }
            p.All=found.ToArray();var solids=new List<StaticBoxContact>();float y=SpatialCityScenery.Base;foreach(var s in found)
            {
                solids.Add(Box(s,Sign-.05,Sign+.05,Post-.05,Post+.05,y,y+3));if(s.Back<=0)continue;
                solids.Add(Box(s,RoofBack,RoofFront,s.Back-.05,s.Back+.05,y,y+High));foreach(double a in new[]{RoofBack,RoofFront})solids.Add(Box(s,a-.05,a+.05,s.Back-.6,s.Back+.05,y,y+High));
            }
            p.Solids=solids.ToArray();return p;
        }
        private static StaticBoxContact Box(Stand s,double a0,double a1,double w0,double w1,float y0,float y1)
        {var p=s.At(a0,w0);var q=s.At(a1,w1);return new StaticBoxContact(new Vector3((float)Math.Min(p.X,q.X),y0,(float)Math.Min(p.Z,q.Z)),new Vector3((float)Math.Max(p.X,q.X),y1,(float)Math.Max(p.Z,q.Z)));}
        // What people want a taxi from, the most wanted first.
        private static IEnumerable<(TrafficVector At,string Korean,string English)> Wanted()
        {
            foreach(var s in SpatialCitySights.All)yield return (new TrafficVector(s.GoalX,s.GoalZ),s.Korean,s.English);
            foreach(var sort in new[]{SpatialCityVenues.Sort.Hospital,SpatialCityVenues.Sort.Hyper,SpatialCityVenues.Sort.University,SpatialCityVenues.Sort.Metro,SpatialCityVenues.Sort.Market,SpatialCityVenues.Sort.Officetel})foreach(var v in SpatialCityVenues.All)
                if(v.Sort==sort){var door=v.At(v.HallWide*.5f,-v.Design.Setback-2);yield return (new TrafficVector(door.x,door.z),SpatialCityNames.Of(v,true),SpatialCityNames.Of(v,false));}
        }
        private static Stand Fits(List<TrafficVector> row,TrafficVector way,int first,SpatialObstacleField field,bool[] reached)
        {
            var s=new Stand{Way=way,In=way.Left*-1};for(int i=0;i<Places;i++)s.Row[i]=row[first-i];double room=SpatialCity.Curb(s.Row[0].X,s.Row[0].Z,out _,out _);if(room<.7||room>1.7)return null;s.Kerb=s.Row[0]+s.In*room;
            var b=SpatialCity.BlockAt(s.Kerb.X+s.In.X*2,s.Kerb.Z+s.In.Z*2);if(b==null||b.Walk<2.4||!reached[b.Id])return null;s.Block=b.Id;
            for(int i=first-Places;i<=first+1;i++)
            {
                foreach(var stop in BusStops.All)if((stop.Kerb-row[i]).Length<20)return null;
                foreach(var q in SpatialCityParking.Sites)if(Math.Abs(row[i].X-q.Edge)<9&&(Math.Abs(row[i].Z-q.Middle-q.Way)<8||Math.Abs(row[i].Z-q.Middle+q.Way)<8))return null;var on=row[i]+s.In*(room+1);if(SpatialCityStation.Driven(on.X,on.Z))return null;
            }
            // Nothing that comes out of a building has to get through.
            foreach(var v in SpatialCityVenues.All)foreach(var g in v.Design.Doors)if(!g.Glass)
            {var o=v.At(g.X,-.6f);var out_=v.At(g.X,-1.6f)-o;for(int k=0;k<44;k++){var q=o+out_*(k*.5f);if(s.Covers(new TrafficVector(q.x,q.z),g.Half+.8))return null;if(SpatialCity.Curb(q.x,q.z,out _,out _)>3)break;}}
            var hits=new int[8];bool Free(double a,double w,float r)
            {
                var at=s.At(a,w);if(SpatialCity.Curb(at.X,at.Z,out _,out _)>-.25||SpatialCityStation.Driven(at.X,at.Z)||SpatialCityVenues.Of((float)at.X,(float)at.Z,.1f)>=0)return false;
                int n=field.Select(at.X,at.Z,r,hits);for(int i=0;i<n;i++)if(field.Box(hits[i]).Max.y>.3f&&field.Box(hits[i]).Min.y<2.6f)return false;return true;
            }
            // At the door behind, and where one stands before it; and the post.
            for(double a=-2;a<=.6;a+=.4)for(double w=.45;w<1.9;w+=.4)if(!Free(a,w,.25f))return null;if(!Free(Sign,Post,.2f))return null;
            bool Roof(double back)
            {
                for(double a=RoofBack-.1;a<=RoofFront+.15;a+=.4)for(double w=back-1.4;w<=back+.05;w+=.35)if(!Free(a,w,.25f))return false;
                foreach(var e in SpatialCityEntrances.All)if((new TrafficVector(e.X,e.Z)-s.At(-5,2)).Length<9)return false;
                bool Before(double x,double z){var d=new TrafficVector(x,z)-s.Kerb;double a=TrafficVector.Dot(d,way),w=TrafficVector.Dot(d,s.In);return a>RoofBack-1.4&&a<RoofFront+1.4&&w>-1&&w<back+3.4;}
                foreach(var q in SpatialCityPlaces.All)if(q.Block==b.Id&&Before(q.At.x,q.At.z))return false;foreach(var v in SpatialCityVenues.All)if(!v.Sunk)foreach(var g in v.Design.Doors){var d=v.At(g.X,-.5f);if(Before(d.x,d.z))return false;}return true;
            }
            foreach(double back in new[]{Math.Min(3.1,b.Walk-.2),b.Walk-.3,2.5})if(back>=2.3&&back<=5.8&&back<=b.Walk-.15&&Roof(back)){s.Back=back;break;}return s;
        }
    }
}
