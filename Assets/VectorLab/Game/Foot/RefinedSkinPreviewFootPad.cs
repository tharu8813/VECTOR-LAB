#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // The buttons of the gamepad that have nothing to do while one walks: the cross and those of A, B, X and Y that no
    // other task has. A jumps and Y does what stands beside one, as before.
    public sealed partial class RefinedSkinPreview
    {
        // Running goes on without the trigger held, until one stands again.
        private bool footStride;private float strideRest;
        // Not given to another task in the settings.
        private bool FootFree(int button)
        {
            foreach(PadAction a in Enum.GetValues(typeof(PadAction)))if(gameSettings.PadButton(a)==button)return false;return true;
        }
        private void PadFootActions()
        {
            if(PhoneOut||RidingCar||!gamepadArmed||padProfile.ExplicitDevices||HandsOff||handsRest||foot==null||boardWay!=0||InShop||ShopUiOpen||mending||fuelVisit.Choosing||foot.State!=FootPlayer.Doing.Upright)return;
            bool Pressed(int b)=>FootFree(b)&&PadFocus&&PadButtonDown(0,b);
            if(Pressed(1)){footStride=!footStride;strideRest=0;Toast(UiIcon.Mark,footStride?Say("계속 달립니다","Keeps running"):Say("걷습니다","Walks"));}
            if(Pressed(2)){if(BusAboard)RingBus();else QuickBite();}
            float side=DPad(5),up=DPad(6);bool newSide=Mathf.Abs(side)>.5f&&Mathf.Abs(padSideBefore)<=.5f,newUp=Mathf.Abs(up)>.5f&&Mathf.Abs(padUpBefore)<=.5f;
            // At once the telephone; held on to, the large map.
            if(newUp&&up>0){TakePhone();if(PhoneOut)phoneUpSince=Time.unscaledTime;return;}
            if(newUp)UseItem(umbrellaUsed??OwnUmbrella);
            else if(newSide&&side<0){OpenBag();bagSide=side;}
            else if(newSide&&CityMap)
            {
                if(Guiding)SwitchGuide();else if(TownGoal("Car",out var at)){if(GuideTo(at))Toast(UiIcon.Mark,Say("내 차까지","To my car")+"  ·  "+Far(GuideLeft));}
            }
        }
        // The first thing to eat or drink that is in the bag.
        private void QuickBite()
        {
            foreach(var item in bag)if(item.Eaten){UseItem(item);return;}
            Toast(UiIcon.Mark,Say("가방에 먹거나 마실 것이 없습니다","Nothing to eat or drink in the bag"));
        }
    }
}
#endif
