#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Down the stairs at the street, through the passage and to the gates, all of it on foot.
    public sealed partial class RefinedSkinPreview
    {
        private int stationTold=-1;
        // How far down those stairs somebody is, 0 in the street and 1 in the passage.
        private float WayDown=>OnFoot&&CityActive&&!Riding&&footY<SpatialCityScenery.Base-.02&&(SpatialCityEntrances.Of(foot.Position.X,footY,foot.Position.Z)!=null||SpatialCityEntrances.Through(foot.Position.X,footY,foot.Position.Z)!=null)?Mathf.Clamp01((SpatialCityScenery.Base-(float)footY)/2.4f):0;
        // The station in whose passages or on whose stairs somebody is.
        private static SpatialCityVenues.Site StationAt(double x,double y,double z)=>SpatialCityEntrances.Of(x,y,z)?.Station??SpatialCityEntrances.Through(x,y,z)?.Station;
        // Once a tick on foot: the name of the station when one has come down.
        private void StepWayDown()
        {
            if(Riding||!Below){if(!Riding&&footY>-.5)stationTold=-1;return;}if(indoor?.Site?.Sunk!=true)return;int stop=MetroLine.Stop(indoor.Site);if(stop==stationTold)return;stationTold=stop;Toast(UiIcon.Mark,MetroLine.Name(stop,PlayerKorean)+(PlayerKorean?"":" Station"));
        }
    }
}
#endif
