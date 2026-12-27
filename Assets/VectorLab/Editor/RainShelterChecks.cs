using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // No drop falls in a room: shops, halls, the tower and its deck; and it still rains before their doors.
    public static class RainShelterChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Shelter: "+what);}
        public static void Run()
        {
            int rooms=0,open=0;foreach(var plan in new[]{SpatialCity.Plan.Town,SpatialCity.Plan.Seoul})
            {
                SpatialCity.Use(plan);try
                {
                    void House(Indoor h,string what)
                    {
                        foreach(var r in h.Rooms)
                        {
                            for(int i=0;i<=4;i++)for(int k=0;k<=4;k++)foreach(float y in new[]{.1f,1.6f,r.Tall-.1f})
                            {var p=r.At(r.W*(.02f+.24f*i),r.D*(.02f+.24f*k),y);RainShelter.Look(p,h);if(r.Fit!=ShopRooms.Fit.Roof)Require(RainShelter.Dry(p),"It rains in "+what+" "+r.Fit+" at "+p);else if(y>1)Require(!RainShelter.Dry(p),"The open roof is dry: "+what);}
                            rooms++;
                        }
                        var first=h.Rooms[0];var before=first.At(first.W*.5f,-2.5f,1.5f);if(first.Corner.y<0)return;RainShelter.Look(before,h);Require(!RainShelter.Dry(before),"It rains before the door of "+what);Require(!RainShelter.Dry(before+Vector3.up*30),"And over the roof");open++;
                    }
                    foreach(var s in SpatialCityVenues.All)House(new Indoor(s),s.Sort.ToString());int n=0;foreach(var p in SpatialCityPlaces.All)if(p.Kind==SpatialCityPlaces.Kind.Shop&&n++%7==0)House(new Indoor(p),"a shop");
                    if(!SpatialCityTower.Here)continue;
                    foreach(bool deck in new[]{false,true})for(int i=0;i<24;i++)foreach(float r in new[]{0,4,8,11.2f})foreach(float y in new[]{.1f,1.6f,3.4f})
                    {double a=i*Math.PI/12;var p=SpatialCityTower.At((float)Math.Sin(a)*r,(float)Math.Cos(a)*r,(deck?SpatialCityTower.High:SpatialCityTower.Low)+y);RainShelter.Look(p,null);Require(RainShelter.Dry(p),"It rains in the tower at "+p);}
                    foreach(double rise in new[]{0,20,60,81}){var p=SpatialCityTower.At(0,0,SpatialCityTower.Low+(float)rise+1.6f);RainShelter.Look(p,null);Require(RainShelter.Dry(p),"It rains in the lift at "+rise);}
                    foreach(var p in new[]{SpatialCityTower.At(0,-19,1.6f),SpatialCityTower.At(0,-13,SpatialCityTower.High+1.6f),SpatialCityTower.At(16,0,1.6f)}){RainShelter.Look(p,null);Require(!RainShelter.Dry(p),"It rains beside the tower at "+p);}
                }
                finally{SpatialCity.Use(SpatialCity.Plan.Town);RainShelter.Clear();}
            }
            Require(rooms>60&&open>30,"Rooms: "+rooms);Debug.Log("VECTOR LAB SHELTER PASS | "+rooms+" rooms dry, rain before "+open+" doors");
        }
    }
}
