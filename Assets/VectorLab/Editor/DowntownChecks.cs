using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The schools with their grounds, and the new centre with its station, its city hall and its palace.
    public static class DowntownChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Downtown: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void InSeoul(Action check){SpatialCity.Use(SpatialCity.Plan.Seoul);try{check();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}
        // What of a solid reaches onto a round place on the ground, null when nothing does.
        private static string Blocked(SpatialObstacleField field,double x,double z,float r)
        {
            var ids=new int[SpatialObstacleField.Slots];int n=field.Select(x,z,r+.1f,ids);for(int k=0;k<n;k++){var b=field.Box(ids[k]);if(b.Min.y<SpatialCityScenery.Base+1.7f&&b.Max.y>SpatialCityScenery.Base+.25f&&x+r>b.Min.x&&x-r<b.Max.x&&z+r>b.Min.z&&z-r<b.Max.z)return F($"{b.Min} to {b.Max}");}return null;
        }
        public static void Schools()
        {
            Look();InSeoul(Look);
            void Look()
            {
                var grounds=SpatialCitySchools.Lay();Require(grounds.Count==(SpatialCity.Seoul?6:1),F($"{grounds.Count} schools in {SpatialCity.Current}"));var kinds=new HashSet<string>();var field=SpatialCityScenery.CreateField();string all="";
                foreach(var s in SpatialCityVenues.All)if(SpatialCityVenues.Taught(s.Sort))Require(SpatialCity.Blocks[s.Block].Use==SpatialCity.District.School,F($"{SpatialCityNames.Of(s,false)} stands among the shops at {s.Middle}"));
                foreach(var c in grounds)
                {
                    var site=SpatialCityVenues.All.Single(s=>s.Block==c.Block&&s.Sort==c.Sort);string name=SpatialCityNames.Of(site,false);Require(kinds.Add(string.Join(" ",c.Extras.OrderBy(e=>e))),name+" is made like another one");Require(site.Side==c.Side,name+" looks away from its gate");
                    // From the pavement through the gate and straight on to the door, two abreast.
                    float door=c.Front-1.2f;for(float v=-1;v<door;v+=.5f)foreach(float u in new[]{-1.1f,0,1.1f}){var p=c.At(c.Gate+u,v);string by=Blocked(field,p.x,p.z,.3f);Require(by==null,F($"The way into {name} is blocked {v:F1} m behind the pavement by {by}"));}
                    // Everywhere else a wall or a house shuts the ground off from the street.
                    int open=0,walls=0;foreach(var (from,to) in new[]{(new Vector3(0,.12f,0),new Vector3(c.Wide,.12f,0)),(new Vector3(0,c.Deep-.12f,0),new Vector3(c.Wide,c.Deep-.12f,0)),(new Vector3(.12f,0,0),new Vector3(.12f,c.Deep,0)),(new Vector3(c.Wide-.12f,0,0),new Vector3(c.Wide-.12f,c.Deep,0))})
                    {float l=(to-from).magnitude;for(float s=.6f;s<l-.6f;s+=.5f){var q=from+(to-from)*(s/l);if(q.y<1&&Math.Abs(q.x-c.Gate)<SpatialCitySchools.GateHalf+1.2f)continue;walls++;var p=c.At(q.x,q.y);if(Blocked(field,p.x,p.z,.05f)==null)open++;}}
                    Require(open==0,F($"The wall round {name} has holes: {open} of {walls}"));
                    // Room to play: the largest free round place before the building.
                    float most=0;for(float u=6;u<c.Wide-6;u+=3)for(float v=6;v<c.Front-4;v+=3){float r=most;while(r<20&&u-r-1>0&&u+r+1<c.Wide&&v-r-1>0&&Free(u,v,r+1))r++;most=Math.Max(most,r);}
                    bool Free(float u,float v,float r){for(int k=0;k<16;k++)foreach(float t in new[]{r,r*.5f}){double a=k*Math.PI/8;var p=c.At(u+(float)Math.Cos(a)*t,v+(float)Math.Sin(a)*t);if(Blocked(field,p.x,p.z,.3f)!=null)return false;}return true;}
                    Require(most>=8,F($"{name} has no playground: {most:F0} m"));all+=F($" {name} {c.Wide:F0}x{c.Deep:F0} m, {most*2:F0} m to play, {string.Join("+",c.Extras)};");
                }
                Debug.Log("VECTOR LAB SCHOOLS PASS | "+SpatialCity.Current+":"+all);
            }
        }
        public static void Centre()=>InSeoul(()=>
        {
            var places=SpatialCity.Blocks.Where(b=>b.Use==SpatialCity.District.Landmark).ToArray();Require(places.Length==4,"The station, the city hall, the square and the palace: "+places.Length);var field=SpatialCityScenery.CreateField();
            var station=places.Single(b=>b.Z0<-300);var palace=places.Single(b=>b.Z1>300);double axis=SpatialCity.RoadX[25];Require(SpatialCity.KindX(25)==SpatialCity.Road.Boulevard&&Math.Abs((palace.X0+palace.X1)*.5-axis)<1,"The boulevard ends at the middle of the palace");Require(Math.Abs(station.X1-(axis-SpatialCity.Half(SpatialCity.Road.Boulevard)))<.1,"The station lies at the boulevard");
            // On foot through the middle arch of the great gate and through the second one into the court before the throne.
            float z0=(float)(palace.Z0+palace.Walk);for(float z=z0-1;z<z0+92;z+=.5f)foreach(float x in new[]{-1f,0,1f}){string by=Blocked(field,axis+x,z,.3f);Require(by==null,F($"The way of the king is blocked at {z:F0} by {by}"));}
            // Higher and denser than elsewhere.
            double Share(Func<SpatialCityScenery.Building,bool> here){int n=0,tall=0;foreach(var h in SpatialCityScenery.Buildings)if(h.Solid&&here(h)&&SpatialCity.BlockAt((h.X0+h.X1)*.5,(h.Z0+h.Z1)*.5)!=null){n++;if(h.Floors>=16)tall++;}return tall/(double)Math.Max(1,n);}
            double centre=Share(h=>h.X0>1640&&h.X1<2120&&h.Z0>-155&&h.Z1<110),old=Share(h=>SpatialCity.OldTown(h.X0,h.Z0));Require(centre>.3&&centre>old*3,F($"The new centre is no centre: {centre:P0} tall, {old:P0} in the old town"));
            Debug.Log(F($"VECTOR LAB CENTRE PASS | {centre:P0} of its houses have sixteen floors, {old:P0} in the old town"));
        });
    }
}
