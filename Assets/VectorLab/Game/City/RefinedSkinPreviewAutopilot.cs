#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The car drives itself: on and off, how fast, and where to. With directions switched on it goes there and stops at the kerb, without
    // them it follows the road. Whoever turns the wheel, brakes or pulls the parking brake has the car back at once.
    public sealed partial class RefinedSkinPreview
    {
        private bool Piloted=>cityLife!=null&&cityLife.PilotOn&&!OnFoot;
        private bool pilotWas;
        private TrafficVector pilotNamed;private string pilotName;
        private string PilotGoalName{get{var to=cityLife.PilotGoal.Value;if(pilotName==null||(to-pilotNamed).Length>.5){pilotNamed=to;pilotName=guide!=null&&(guide.Goal-to).Length<1?GoalName:Say("목적지","Destination");}return pilotName;}}
        // The driver of the traffic signals its turns; which way it did last.
        private int pilotSignal,manualSignalLane=-1;
        // For checks, which hold the pedals themselves otherwise.
        private bool pilotCheck;
        private string PilotSpeed=>Mathf.RoundToInt((float)cityLife.PilotPace*(gameSettings.Mph?2.2369363f:3.6f)).ToString();
        private string PilotKey=>menuPadUsed&&gameSettings.Gears==GearMode.Automatic?MenuText.PadButton(padProfile.UpButton,PlayerKorean):MenuText.KeyLabel(gameSettings.Key(DriveKey.Autopilot),PlayerKorean);

        private void ToggleAutopilot()
        {
            if(OnFoot||InShop||spatialSession==null||!running)return;if(Piloted){StopAutopilot(PlayerText("Pilot.Off"));return;}
            void No(string why)=>Toast(UiIcon.Warning,PlayerText("Key.Autopilot")+"  ·  "+PlayerText(why));
            if(cityLife==null||!CityActive){No("Pilot.NoTown");return;}if(EngineDead||fuel.Empty||SpatialDetachedWheels>0||SpatialBrokenGuides>0||spatialSession.ExperimentalIgnition||spatialSession.ExperimentalPhysicalPowertrain){No("Pilot.Broken");return;}
            if(!cityLife.PilotStarts(CityLife.Limits(spatialSession.Car),unchecked((int)completed)+1)){No("Pilot."+cityLife.PilotSays);return;}
            if(!controls.EngineOn&&!controls.Cranking)controls.Crank();spatialParkingBrake=false;handBrake.Reset();if(spatialSession.DriftModeActive)ToggleDriftMode();gearRequest.Clear();
            if(!SimpleAutomatic&&!powertrain.ManualTransmission&&powertrain.Lever!=RefinedDrivingPowertrain.GearLever.Drive&&DrivingForwardSpeed>-.3f)powertrain.Select(RefinedDrivingPowertrain.GearLever.Drive,DrivingForwardSpeed);
            pilotWas=true;pilotSignal=0;manualSignalLane=-1;if(Guiding)cityLife.PilotTo(guide.Goal);FootNoise(FootSound.Kind.Bell,.3f);
            Toast(UiIcon.Wheel,PlayerText("Key.Autopilot")+"  ·  "+(cityLife.PilotGoal.HasValue?GoalName:PlayerText("Pilot.Along")));
        }
        private void StopAutopilot(string why)
        {
            if(cityLife==null||!cityLife.PilotOn){pilotWas=false;return;}cityLife.PilotStops();EndAutopilot();if(why!=null)Toast(UiIcon.Wheel,PlayerText("Key.Autopilot")+"  ·  "+why);
        }
        private void EndAutopilot(){pilotWas=false;if(pilotSignal!=0&&controls.Turning!=CarControls.Signal.Off)controls.Indicate(controls.Turning);pilotSignal=0;}
        // Ten more or ten less; below the lowest it goes by the signs again.
        private void PilotFaster(int way)
        {
            // The speed on the signs is one of the steps: there it goes by them again. Slower than the slowest stays the slowest.
            if(!Piloted||way==0)return;double unit=gameSettings.Mph?2.2369363:3.6,step=gameSettings.Mph?5:10,signs=Math.Round(cityLife.PilotLimit*unit/step)*step,now=cityLife.PilotPace>0?cityLife.PilotPace*unit:signs,to=Math.Max(step,Math.Round((now+way*step)/step)*step);
            cityLife.PilotPace=to==signs?0:Math.Min(to/unit,CityLife.PilotMost);Toast(UiIcon.Wheel,PlayerText("Pilot.Speed")+"  "+(cityLife.PilotPace>0?PilotSpeed+" "+SpeedUnit:PlayerText("Pilot.Signs")));
        }
        // Once a frame.
        private void StepAutopilot()
        {
            if(cityLife==null){pilotWas=false;return;}if(cityLife.PilotOn&&(OnFoot||InShop)){StopAutopilot(null);return;}
            if(!cityLife.PilotOn)
            {
                // Share the player's manual turn signal with traffic AI so nearby drivers can yield when merging.
                cityLife.Player.Indicator=controls.Hazards?0:controls.Turning==CarControls.Signal.Left?1:controls.Turning==CarControls.Signal.Right?-1:0;
                if(!pilotWas)return;EndAutopilot();FootNoise(FootSound.Kind.Bell,.3f);
                if(cityLife.PilotThere){spatialParkingBrake=true;Toast(UiIcon.Mark,PlayerText("Pilot.There"));}else Toast(UiIcon.Warning,PlayerText("Key.Autopilot")+"  ·  "+PlayerText("Pilot."+cityLife.PilotSays));return;
            }
            pilotWas=true;if(EngineDead||fuel.Empty||SpatialDetachedWheels>0){StopAutopilot(PlayerText("Pilot.Broken"));return;}
            if(!controls.EngineOn&&!controls.Cranking)controls.Crank();
            // To wherever the directions lead, also when they change on the way; they end a little before the car is there.
            var goal=cityLife.PilotGoal;if(Guiding){if(!goal.HasValue||(goal.Value-guide.Goal).Length>1){if(!cityLife.PilotTo(guide.Goal))guide.Stop();else if(goal.HasValue)Toast(UiIcon.Mark,GoalName);}}
            else if(goal.HasValue&&guide!=null&&!guide.Arrived)cityLife.PilotTo(null);
            // Keep Navigation synchronized with Autopilot's planned lane route only when it actually ends at the current destination lane.
            var planned=cityLife.Player.Driver?.PlannedRoute;
            if(Guiding&&cityLife.PilotGoal.HasValue&&planned!=null&&planned.Count>0&&cityLife.PilotGoalLane>=0&&planned[planned.Count-1]==cityLife.PilotGoalLane)
                guide.FollowLanes(planned,cityLife.Player.Driver.PlannedIndex,cityLife.Player.LaneDistance,cityLife.PilotGoalAt,cityLife.PilotGoalLane);
            int userSide=controls.Turning==CarControls.Signal.Left?1:controls.Turning==CarControls.Signal.Right?-1:0;
            if(userSide!=pilotSignal&&!controls.Hazards)
            {
                // Player manually toggled the blinker: steer autopilot turn or guided lane change.
                bool accepted=cityLife.PilotIndicate(userSide);
                pilotSignal=userSide;
                manualSignalLane=userSide==0?-1:cityLife.Player.Lane;
                if(!accepted&&controls.Turning!=CarControls.Signal.Off)
                {
                    // Keep the signal even when the route cannot change.
                    if(userSide!=0&&cityLife.PilotGoal.HasValue)Toast(UiIcon.Wheel,Say("경로 유지를 위해 차선 변경 불가","Keeping lane for route"));
                }
            }
            else
            {
                int side=cityLife.Player.Indicator;
                if(manualSignalLane>=0)
                {
                    if(cityLife.Player.Lane==manualSignalLane&&(side==0||side==pilotSignal))return;
                    manualSignalLane=-1;
                }
                if(side!=pilotSignal&&!controls.Hazards)
                {
                    var want=side>0?CarControls.Signal.Left:side<0?CarControls.Signal.Right:CarControls.Signal.Off;if(controls.Turning!=want)controls.Indicate(want==CarControls.Signal.Off?controls.Turning:want);pilotSignal=side;
                }
            }
        }
        private float aebToastUntil;
        // At the beginning of a tick: the pedals and the wheel are the autopilot's, unless the player takes them.
        private void PilotDrives(ref float gas,ref float reverse,ref float brake,ref float desired,bool steers)
        {
            if(spatialSession==null)return;
            if(!Piloted)
            {
                // Manual-driving AEB (Automatic Emergency Braking): intervenes just before an imminent forward collision
                // unless the driver overrides by flooring the throttle or steering hard around the obstacle.
                if(!scriptedDrive&&!OnFoot&&!InShop&&cityLife!=null&&DrivingForwardSpeed>5.5f&&gas<.85f&&Mathf.Abs(desired)<.5f&&brake<.5f&&HitIn()<.75)
                {
                    brake=Mathf.Max(brake,.95f);gas=0;
                    if(Time.unscaledTime>aebToastUntil){aebToastUntil=Time.unscaledTime+3f;Toast(UiIcon.Warning,Say("긴급 제동 작동 (AEB)","AEB Emergency Braking"));}
                }
                return;
            }
            bool takes=pilotCheck?Mathf.Abs(scriptedSteer)>.25f:steers||brake>.12f||reverse>.12f||spatialParkingBrake;if(takes){StopAutopilot(PlayerText("Pilot.Yours"));return;}
            var p=cityLife.PilotPedals(spatialSession);float own=pilotCheck?0:gas;reverse=p.Reverse;desired=p.Steer;gas=own>.12f&&reverse<=0?Mathf.Max(own,p.Gas):p.Gas;brake=own>.12f&&reverse<=0?0:p.Brake;
            // With the lever, or with every gear by hand, that is its work too.
            if(powertrain.ManualTransmission)
            {
                int gear=powertrain.Gear,to=gear;if(reverse>0){if(gear>=0&&Mathf.Abs(DrivingForwardSpeed)<.6f)to=-1;}else if(gear<1){if(DrivingForwardSpeed>-.5f)to=1;}
                else if(DrivingForwardSpeed<2)to=1;else if(powertrain.EngineRpm>2700+1600*gas&&gear<6)to=gear+1;else if(powertrain.EngineRpm<1350&&gear>1)to=gear-1;
                if(to!=gear&&!powertrain.Shifting)gearRequest.Request(to);if(reverse>0){gas=gear<0?reverse:0;brake=gear<0?0:.4f;reverse=0;}
            }
            else if(powertrain.PedalsOnly)
            {
                var to=reverse>0?RefinedDrivingPowertrain.GearLever.Reverse:RefinedDrivingPowertrain.GearLever.Drive;if(powertrain.Lever!=to&&Mathf.Abs(DrivingForwardSpeed)<.8f)powertrain.Select(to,DrivingForwardSpeed);
                if(reverse>0){bool set=powertrain.Lever==to;gas=set?reverse:0;brake=set?0:.4f;reverse=0;}
            }
        }
        // Whether it is on, how fast it means to go, and what it does; above the instruments.
        private void DrawAutopilot(float middle,float y)
        {
            float seen=motion.To("pilot",0,Piloted?1:0,9);if(seen<.02f||cityLife==null)return;float keep=uiAlpha;uiAlpha*=seen;bool on=Piloted;var word=on?cityLife.PilotSays:CityLife.PilotWord.None;var wait=on?cityLife.Player.Wait:WaitReason.None;
            string set=on&&cityLife.PilotPace>0?PilotSpeed:Mathf.RoundToInt((float)(on?cityLife.PilotLimit:0)*(gameSettings.Mph?2.2369363f:3.6f)).ToString();
            var d=on?cityLife.Player.Driver:null;
            string doing=word==CityLife.PilotWord.Joins?PlayerText("Pilot.Joins"):
                d!=null&&d.YieldingEmergency?Say("긴급차량 양보","Yielding"):
                d!=null&&d.Passing?Say("추월 중","Overtaking"):
                d!=null&&(d.Changing||d.ManualLaneChange!=0)?(cityLife.Player.Indicator>0||d.ManualLaneChange>0?Say("좌측 차선 변경","Changing left"):Say("우측 차선 변경","Changing right")):
                wait==WaitReason.Signal?PlayerText("Pilot.Signal"):wait==WaitReason.Leader?PlayerText("Pilot.Leader"):wait!=WaitReason.None?PlayerText("Pilot.Waits"):on&&cityLife.PilotGoal.HasValue?PilotGoalName:PlayerText("Pilot.Along");
            const float width=330,high=44;float x=middle-width*.5f;UiBox(x,y,width,high,UiPanel,10);UiBox(x,y+6,3,high-12,UiMark,2);UiPicture(UiIcon.Wheel,x+14,y+11,22,UiMark);
            UiLabel(Scaled(x+46,y+3,172,22),PlayerText("Key.Autopilot"),menuLabel,UiMark);UiLabel(Scaled(x+46,y+22,190,18),doing,stateLeft,UiMuted);
            UiLabel(Scaled(x+width-126,y+3,112,22),set+" "+SpeedUnit,menuRight,UiText);UiLabel(Scaled(x+width-126,y+22,112,18),PlayerText(on&&cityLife.PilotPace>0?"Pilot.Set":"Pilot.Signs"),stateRight_,UiMuted);uiAlpha=keep;
        }
        private GUIStyle stateRightMade;private GUIStyle stateRight_{get{if(stateRightMade==null)stateRightMade=new GUIStyle(stateLeft);stateRightMade.fontSize=stateLeft.fontSize;stateRightMade.alignment=TextAnchor.MiddleRight;return stateRightMade;}}
    }
}
#endif
