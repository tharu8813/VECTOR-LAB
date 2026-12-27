#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Down the stairs at the street: from the passage under the pavement one comes to the gates of the nearest station.
    public sealed partial class RefinedSkinPreview
    {
        private SpatialCityEntrances.Entrance goingTo;
        private float arrivesLate;
        // How far down those stairs somebody is, 0 in the street and 1 in the passage.
        private float WayDown=>OnFoot&&CityActive&&!Riding&&SpatialCityEntrances.Of(foot.Position.X,footY,foot.Position.Z)!=null?Mathf.Clamp01((SpatialCityScenery.Base-(float)footY)/2.4f):0;
        // Once a tick on foot.
        private void StepWayDown()
        {
            if(goingTo!=null)
            {
                // It stays dark until the hall is there.
                if(!footChanged)return;if(Time.unscaledTime<arrivesLate&&!cityView.HallShown(goingTo.Station)){footSwap=Time.unscaledTime-FadeOut;return;}
                Toast(UiIcon.Mark,Say(MetroLine.Name(MetroLine.Stop(goingTo.Station),true)+" 개찰구 앞",MetroLine.Name(MetroLine.Stop(goingTo.Station),false)+" station, at the gates"));goingTo=null;return;
            }
            if(FootSwapping||footY>-1.5)return;var e=SpatialCityEntrances.Of(foot.Position.X,footY,foot.Position.Z);if(e==null||Riding)return;
            e.Local(foot.Position.X,foot.Position.Z,out _,out float ahead);if(ahead>SpatialCityEntrances.Leaves){goingTo=e;BeginFade();}
        }
        private void ComeToGates()
        {
            arrivesLate=Time.unscaledTime+4;foreach(var t in HouseOf(goingTo.Station).Things)if(t.What==ShopRooms.Use.GateIn&&t.Arg==0){Appear(t.At-t.Way*.9f,t.Way);cameraSnap=true;return;}
        }
    }
}
#endif
