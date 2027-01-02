using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Where no rain falls: under the roof of the house one stands in or before, in the tower and in the car park.
    // Every place is a box turned about its height, or a round one, dry from its roof down.
    public static class RainShelter
    {
        public const int Most=8;
        // Its middle at the height of the roof, along its width, and half its width and depth; a depth below zero makes it round.
        public struct Place{public Vector3 Middle,Along;public float Wide,Deep;}
        private static readonly List<Place> places=new List<Place>();
        public static IReadOnlyList<Place> Places=>places;
        public static void Clear()=>places.Clear();
        public static bool Dry(Vector3 p){for(int i=0;i<places.Count;i++)if(Dry(places[i],p))return true;return false;}
        // The shader of the drops does the same.
        public static bool Dry(Place q,Vector3 p)
        {
            var d=p-q.Middle;if(d.y>0)return false;if(q.Deep<0)return d.x*d.x+d.z*d.z<q.Wide*q.Wide;
            return Math.Abs(d.x*q.Along.x+d.z*q.Along.z)<q.Wide&&Math.Abs(d.z*q.Along.x-d.x*q.Along.z)<q.Deep;
        }
        // What shelters around "eye"; the house is the one the player is in or stands before.
        public static void Look(Vector3 eye,Indoor house)
        {
            places.Clear();if(house!=null)foreach(var r in house.Rooms)
            {
                if(r.Fit==ShopRooms.Fit.Roof||places.Count>=Most-3)continue;var m=r.At(r.W*.5f,r.D*.5f);
                places.Add(new Place{Middle=new Vector3(m.x,r.Corner.y+r.Tall+.25f,m.z),Along=r.Right,Wide=r.W*.5f+.08f,Deep=r.D*.5f+.08f});
            }
            // The pavilion.
            if(SpatialCityHill.Here&&Math.Abs(eye.x-SpatialCityPeak.TerraceX)<30&&Math.Abs(eye.z-SpatialCityPeak.TerraceZ)<30&&places.Count<Most)
                places.Add(new Place{Middle=new Vector3((float)SpatialCityPeak.TerraceX,(float)SpatialCityHill.Top+SpatialCityScenery.Base+SpatialCityScenery.PavilionTall,(float)SpatialCityPeak.TerraceZ),Along=Vector3.right,Wide=SpatialCityScenery.PavilionWide-.3f,Deep=-1});
            if(SpatialCityTower.Here&&SpatialCityTower.Near(eye.x,eye.z,40))
            {
                // From the deck down everything lies under it, so the hall has the wider roof of its own.
                var top=SpatialCityTower.Top;
                if(places.Count<Most)places.Add(new Place{Middle=top+Vector3.up*(SpatialCityTower.High+SpatialCityTower.DeckTall),Along=Vector3.right,Wide=SpatialCityTower.Wide+.1f,Deep=-1});
                if(places.Count<Most)places.Add(new Place{Middle=top+Vector3.up*SpatialCityTower.Eaves,Along=Vector3.right,Wide=SpatialCityTower.EavesWide,Deep=-1});
            }
            else if(SpatialCityParking.Inside(eye.x,eye.z,40)&&places.Count<Most)
            {
                var s=SpatialCityParking.Tower(eye.x,eye.z,40);places.Add(new Place{Middle=new Vector3((s.X0+s.X1)*.5f,SpatialCityParking.Height(SpatialCityParking.Levels-1)-.1f,(float)s.Middle),Along=Vector3.right,Wide=(s.X1-s.X0)*.5f,Deep=s.Half});
            }
            // Petrol station canopies shelter both vehicles and pedestrians underneath.
            if(places.Count<Most&&SpatialCityStation.Sites!=null)
            {
                for(int i=0;i<SpatialCityStation.Sites.Length&&places.Count<Most;i++)
                {
                    var st=SpatialCityStation.Sites[i];var c=st.Move(270.7f,(float)SpatialCity.CurbHeight+5.35f,(float)SpatialCityStation.MiddleZ);
                    if(Math.Abs(eye.x-c.x)<32f&&Math.Abs(eye.z-c.z)<32f)
                        places.Add(new Place{Middle=c,Along=Vector3.right,Wide=9.7f,Deep=10.5f});
                }
            }
            // No rain falls inside mountain tunnels or underground urban underpasses.
            if(SpatialCityScenery.InTunnel(eye.x,eye.y,eye.z)&&places.Count<Most)
                places.Add(new Place{Middle=new Vector3(eye.x,eye.y+12f,eye.z),Along=Vector3.right,Wide=140f,Deep=140f});
        }
    }
}
