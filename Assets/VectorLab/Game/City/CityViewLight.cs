#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // What of the town follows the light of the day.
    public sealed partial class CityView
    {
        private const float StreetLamp=6000;
        private float shownLamps=-1,shownDark=-1;
        // Every driver has an own idea of when it is dark, or wet, enough.
        private static bool Lamps(int number,in SpatialSkyClock.Look look,float rain)=>
            look.SunHeight<SpatialSkyClock.DriverLamps(number)||rain>.04f+.30f*(number*.7548777f%1);
        // Windows, shops and signs come alive after sunset.
        private void Glow(in SpatialSkyClock.Look look)
        {
            if(Math.Abs(look.Lamps-shownLamps)<.004f&&Math.Abs(look.Dark-shownDark)<.004f&&(look.Lamps>0||shownLamps==0))return;
            shownLamps=look.Lamps;shownDark=look.Dark;float lamps=look.Lamps,dark=look.Dark;
            float Between(float day,float evening,float night)=>day+(evening-day)*lamps+(night-evening)*dark;
            foreach(var pair in scenery)
            {
                float k;
                switch(pair.Key)
                {
                    case SpatialCityScenery.Part.Shop:k=Between(.34f,.8f,.95f);{float room=Between(.76f,.95f,1.05f);LightGuests(room);if(roomLook!=null)roomLook.SetFloat("_Glow",room);if(signLook!=null)signLook.SetFloat("_Glow",room);if(metroLook!=null)metroLook.SetFloat("_Glow",room);}break;
                    case SpatialCityScenery.Part.Sign:case SpatialCityScenery.Part.Banner:k=Between(0,.7f,.8f);break;
                    case SpatialCityScenery.Part.VenueSign:k=Between(.12f,.8f,.95f);break;
                    case SpatialCityScenery.Part.Boards:k=Between(.24f,.62f,.72f);break;
                    case SpatialCityScenery.Part.Rooms:k=Between(.03f,.62f,.80f);break;
                    case SpatialCityScenery.Part.Letters:k=Between(0,.95f,1.15f);break;
                    case SpatialCityScenery.Part.Office:case SpatialCityScenery.Part.Brick:case SpatialCityScenery.Part.Tile:case SpatialCityScenery.Part.Glass:case SpatialCityScenery.Part.Apartment:
                    case SpatialCityScenery.Part.OfficeTwo:case SpatialCityScenery.Part.BrickTwo:case SpatialCityScenery.Part.TileTwo:case SpatialCityScenery.Part.GlassTwo:case SpatialCityScenery.Part.ApartmentTwo:k=Between(0,1,1.8f);break;
                    case SpatialCityScenery.Part.Lamp:k=Mathf.Max(.72f,1.55f*lamps);break;
                    default:continue;
                }
                RenderMaterials.SetGlow(pair.Value,pair.Key==SpatialCityScenery.Part.Lamp?new Color(k*.94f,k*.97f,k):new Color(k,k,k));
            }
            RenderMaterials.SetGlow(taxiSign,new Color(1.1f,.95f,.45f)*lamps);
        }
    }
}
#endif
