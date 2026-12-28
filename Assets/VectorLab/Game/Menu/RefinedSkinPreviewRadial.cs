#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Everything that has no button of its own on the gamepad: the car under the left
    // shoulder button, the trip under the right one. Held, the right stick aims and
    // letting go does it, while steering, gas and brake go on as before.
    public sealed partial class RefinedSkinPreview
    {
        private readonly PadWheel carWheel=new PadWheel(),lifeWheel=new PadWheel();
        // Belongs to a wheel in this frame: other tasks of the same buttons wait.
        private bool wheelBusy;
        // For pictures: which wheel, and what is aimed at.
        private (bool Car,int Pick)? wheelFilm;
        private bool WheelOpen=>carWheel.Open||lifeWheel.Open||wheelFilm.HasValue;
        private bool wheelCar;
        private int wheelPick=-1;
        private float wheelSeen;
        private bool washHeld;
        private float washUntil;
        private readonly float[] windowPulseUntil=new float[CarControls.Windows];
        private readonly int[] windowPulseDir=new int[CarControls.Windows];

        private readonly struct WheelSlot
        {
            public readonly string Title,State,Glyph;
            public readonly bool On;
            // Without one the slot is grey and does nothing.
            public readonly Action Run;
            public WheelSlot(string title,string state,string glyph,bool on,Action run){Title=title;State=state;Glyph=glyph;On=on;Run=run;}
        }

        // ---- What the slots do ----

        private void SwitchHeadlamps(){controls.Lamps=controls.Lamps==CarControls.Beam.Off?CarControls.Beam.Low:controls.Lamps==CarControls.Beam.Low?CarControls.Beam.High:CarControls.Beam.Off;}
        // One touch runs a window all the way.
        private void PulseWindow(int which,int way){windowPulseDir[which]=way;windowPulseUntil[which]=Time.unscaledTime+.08f;}
        private void ToggleWindow(int which)
        {
            int way=controls.Window(which)>.05f?-1:1;PulseWindow(which,way);
            Toast(UiIcon.Mark,PlayerText("Window."+which)+"  "+PlayerText(way>0?"Wheel.Opens":"Wheel.Closes")+Unpowered);
        }
        private void ToggleWindows()
        {
            int way=controls.Opening>.05?-1:1;for(int i=0;i<CarControls.Windows;i++)PulseWindow(i,way);
            Toast(UiIcon.Mark,PlayerText("Window.4")+"  "+PlayerText(way>0?"Wheel.Opens":"Wheel.Closes")+Unpowered);
        }
        private void SprayGlass()
        {
            washUntil=Time.unscaledTime+.85f;
            if(!controls.Ignition||controls.Fluid<=0)Toast(UiIcon.Wipers,controls.Ignition?PlayerText("WasherEmpty"):PlayerText("Key.Washer")+Unpowered);
        }
        // Where the lever would go next: out of P and N into D, standing between D and R, driving into N.
        private RefinedDrivingPowertrain.GearLever LeverNext()
        {
            var now=powertrain.Lever??RefinedDrivingPowertrain.GearLever.Drive;
            if(now!=RefinedDrivingPowertrain.GearLever.Drive)return RefinedDrivingPowertrain.GearLever.Drive;
            return Mathf.Abs(DrivingForwardSpeed)<1.5f?RefinedDrivingPowertrain.GearLever.Reverse:RefinedDrivingPowertrain.GearLever.Neutral;
        }
        private void StepRadioVolume(int way)
        {
            gameSettings.RadioVolume=Mathf.Clamp01(Mathf.Round((gameSettings.RadioVolume+way*.1f)*20)/20);MarkMenuDirty();
            Toast(UiIcon.Sound,PlayerText("RadioVolume")+"  "+Mathf.RoundToInt(gameSettings.RadioVolume*100)+"%");
        }
        private void TurnStation(int way){if(musicOn)TurnMusic(way);else Touch(way,()=>TurnRadio(way));}

        private readonly List<WheelSlot> wheelSlots=new List<WheelSlot>(8);
        private List<WheelSlot> WheelSlots(bool car)
        {
            var all=wheelSlots;all.Clear();
            string OnOff(bool on)=>PlayerText(on?"On":"Off");
            void Add(string title,string state,string glyph,bool on,Action run,bool can=true)=>all.Add(new WheelSlot(PlayerText(title),state,glyph,on,can?run:null));
            if(car)
            {
                bool going=Mathf.Abs(DrivingForwardSpeed)>1.5f,lever=gameSettings.Gears==GearMode.Lever;
                Add(controls.EngineOn?"Wheel.Stop":"Wheel.Start",controls.EngineOn&&going?PlayerText("Wheel.NotGoing"):"","Engine",controls.EngineOn,TurnKey,!controls.EngineOn||!going);
                Add("Key.Autopilot",Piloted?PlayerText("On"):CityActive?PlayerText("Off"):PlayerText("Wheel.NoMap"),"Pilot",Piloted,ToggleAutopilot,CityActive);
                Add("Key.Wipers",PlayerText("Wipers."+controls.Wiping),"Wipers",controls.Wiping!=CarControls.Wipers.Off,SwitchWipers);
                Add("Key.Washer","","Washer",false,SprayGlass);
                Add("Key.Defroster",PlayerText("Defroster."+DefrosterNames[DefrosterState]),"Heat",DefrosterState!=0,SwitchDefroster);
                Add("Wheel.Lever",lever?PlayerText("Lever."+LeverNext()):PlayerText(powertrain.ManualTransmission?"Wheel.ByButtons":"Wheel.ByPedals"),"Lever",false,()=>MoveLever((int)LeverNext()-(int)(powertrain.Lever??RefinedDrivingPowertrain.GearLever.Drive)),lever&&!powertrain.ManualTransmission);
                Add("Window.4",PlayerText(controls.Opening>.05?"Wheel.Open":"Wheel.Closed"),"Windows",controls.Opening>.05,ToggleWindows);
                Add("Window.0",PlayerText(controls.Window(0)>.05?"Wheel.Open":"Wheel.Closed"),"Window",controls.Window(0)>.05,()=>ToggleWindow(0));
                Add("Wheel.Power",controls.EngineOn?PlayerText("Wheel.Running"):controls.Supply==CarControls.Power.Off?PlayerText("Off"):PlayerText("Wheel.Power."+controls.Supply),"Power",controls.Supply!=CarControls.Power.Off,SwitchPower,!controls.EngineOn);
                return all;
            }
            Add("Wheel.Map",HasTown?"":PlayerText("Wheel.NoMap"),"Map",false,OpenTownMap,HasTown);
            Add("Wheel.Bag",OnFoot||SpatialSpeed<25?"":PlayerText("Wheel.TooFast"),"Bag",false,OpenBag,!mending&&(OnFoot||SpatialSpeed<25));
            if(OnFoot)
            {
                Add("Key.TimeOfDay",PlayerText("Time."+TimeOfDay),"Sun",false,()=>SetTimeOfDay(SpatialDaytime.Next(TimeOfDay)));
                Add("Wheel.Reset","","Reset",false,AskReset);
                Add("Wheel.Hud",OnOff(showDrivingHud),"Hud",showDrivingHud,()=>showDrivingHud=!showDrivingHud);return all;
            }
            Add("Wheel.Job",CityMap?PlayerText(JobActive?"Wheel.JobStop":"Wheel.JobStart"):PlayerText("Wheel.NoMap"),"Job",JobActive,ToggleCityJob,CityMap);
            Add("Wheel.Reset","","Reset",false,AskReset);
            bool drift=spatialSession!=null&&spatialSession.DriftModeActive;Add("Key.Drift",OnOff(drift),"Drift",drift,()=>ToggleDriftMode());
            Add("Wheel.Hud",OnOff(showDrivingHud),"Hud",showDrivingHud,()=>showDrivingHud=!showDrivingHud);
            Add("Wheel.Music",OnOff(musicOn),"Music",musicOn,PressMusic);
            // Radio, television and directions are on it.
            Add("Touch","","Screen",false,()=>OpenTouch(),TouchCan);
            return all;
        }

        // ---- Reading the pad ----

        private void CloseWheels(){carWheel.Reset();lifeWheel.Reset();wheelBusy=false;washHeld=false;}
        // True while a wheel has the right stick and the face buttons.
        private bool UpdateWheels()
        {
            bool pad=gamepadEnabled&&gamepadArmed&&!padProfile.ExplicitDevices&&PadFocus;
            if(!pad||HandsOff||InShop||padDraft!=null||spatialSession==null){CloseWheels();return false;}
            bool car=!lifeWheel.Open&&!OnFoot&&PadHeld(PadAction.CarMenu),life=!carWheel.Open&&!car&&PadHeld(PadAction.LifeMenu);
            float x=PadAxis(0,LookX),y=PadAxis(0,LookY);
            bool confirm=PadButtonDown(0,0),cancel=PadButtonDown(0,1);
            bool busy=carWheel.Open||lifeWheel.Open||car||life;
            void Work(PadWheel wheel,bool held,bool ofCar)
            {
                if(!held&&!wheel.Open){wheel.Reset();return;}
                var slots=WheelSlots(ofCar);int run=wheel.Step(held,confirm,cancel,x,y,slots.Count);
                if(wheel.Open){wheelCar=ofCar;wheelPick=wheel.Pick;}
                if(wheel.Moved)rumble.Tap(.3);
                if(run>=0&&slots[run].Run!=null){wheelPick=run;rumble.Tap(.7);slots[run].Run();}
            }
            Work(carWheel,car,true);Work(lifeWheel,life,false);
            // For as long as the confirm button is held on it, like the lever in the car.
            washHeld=carWheel.Open&&carWheel.Pick==2&&PadButtonHeld(0,0);
            if(lifeWheel.Open&&!OnFoot)
            {
                float side=DPad(5),up=DPad(6);
                if(Mathf.Abs(up)>.5f&&Mathf.Abs(padUpBefore)<=.5f)StepRadioVolume(up>0?1:-1);
                if(Mathf.Abs(side)>.5f&&Mathf.Abs(padSideBefore)<=.5f)TurnStation(side>0?1:-1);
            }
            if(busy)KeepDPad();
            return wheelBusy=busy;
        }
        // What is held now is no new press later.
        private void KeepDPad(){padSideBefore=DPad(5);padUpBefore=DPad(6);}

        // ---- Drawing ----

        // Lines on a field of 24 x 24.
        private static readonly Dictionary<string,float[][]> WheelLines=new Dictionary<string,float[][]>
        {
            {"Power",new[]{new[]{12f,3,12,11},new[]{7.5f,5.8f,5,9,4.5f,13,6.5f,17,10,19.4f,14,19.4f,17.5f,17,19.5f,13,19,9,16.5f,5.8f}}},
            {"Window",new[]{new[]{4f,18,4,12,9,5,20,5,20,18,4,18},new[]{8f,14,12,10},new[]{12f,15,17,10}}},
            {"Windows",new[]{new[]{2f,17,2,12,6,6,11,6,11,17,2,17},new[]{13.5f,17,13.5f,6,19,6,22,12,22,17,13.5f,17}}},
            {"Washer",new[]{new[]{3f,20,7,16,12,14.4f,17,16,21,20},new[]{12f,11,12,3},new[]{8f,11.5f,5.5f,5},new[]{16f,11.5f,18.5f,5}}},
            {"Map",new[]{new[]{3f,6,9,4,15,6,21,4,21,18,15,20,9,18,3,20,3,6},new[]{9f,4,9,18},new[]{15f,6,15,20}}},
            {"Bag",new[]{new[]{5f,8,19,8,20.5f,20,3.5f,20,5,8},new[]{8.5f,11,8.5f,6.5f,10,4.2f,12,3.5f,14,4.2f,15.5f,6.5f,15.5f,11}}},
            {"Job",new[]{new[]{4f,8,12,4,20,8,20,17,12,21,4,17,4,8},new[]{4f,8,12,12,20,8},new[]{12f,12,12,21}}},
            {"Reset",new[]{new[]{6f,7,9,4.8f,13,4.2f,17,6,19.6f,10,19.4f,14.4f,16.6f,18.2f,12.4f,19.8f,8,18.6f,5,15.4f},new[]{5.6f,2.8f,5.6f,7.6f,10.4f,7.6f}}},
            {"Hud",new[]{new[]{3f,17,3.6f,12,6.8f,7.8f,12,6,17.2f,7.8f,20.4f,12,21,17},new[]{12f,17,16,11}}},
            {"Music",new[]{new[]{9f,17,9,5,19,3.4f,19,15},new[]{9f,17,7.6f,19.4f,5,19.4f,4.4f,17.4f,6,15.8f,9,16.6f},new[]{19f,15,17.6f,17.4f,15,17.4f,14.4f,15.4f,16,13.8f,19,14.6f}}},
            {"Screen",new[]{new[]{2.5f,5,21.5f,5,21.5f,17,2.5f,17,2.5f,5},new[]{12f,17,12,20.5f},new[]{8f,20.5f,16,20.5f},new[]{6f,8.5f,11,8.5f,11,13.5f,6,13.5f,6,8.5f},new[]{14f,9,18.5f,9},new[]{14f,13,18.5f,13}}},
            {"Tv",new[]{new[]{2.5f,5,21.5f,5,21.5f,17,2.5f,17,2.5f,5},new[]{7f,20.5f,17,20.5f},new[]{10f,8.2f,15,11,10,13.8f,10,8.2f}}},
            {"Search",new[]{new[]{16f,10,15.2f,13,13,15.2f,10,16,7,15.2f,4.8f,13,4,10,4.8f,7,7,4.8f,10,4,13,4.8f,15.2f,7,16,10},new[]{14.4f,14.4f,20.5f,20.5f}}},
            {"Car",new[]{new[]{3f,18,3,12.5f,5,11,7,6,17,6,19,11,21,12.5f,21,18,3,18},new[]{5f,11,19,11},new[]{5.6f,14.6f,8,14.6f},new[]{16f,14.6f,18.4f,14.6f},new[]{5f,18,5,20.4f},new[]{19f,18,19,20.4f}}},
            {"Close",new[]{new[]{6f,6,18,18},new[]{18f,6,6,18}}},{"Plus",new[]{new[]{12f,5,12,19},new[]{5f,12,19,12}}},{"Minus",new[]{new[]{5f,12,19,12}}},
            {"Here",new[]{new[]{12f,3,20,20,12,16,4,20,12,3}}},{"Up",new[]{new[]{5f,15,12,8,19,15}}},{"Down",new[]{new[]{5f,9,12,16,19,9}}},
            {"Shift",new[]{new[]{12f,4,20,12,15.5f,12,15.5f,19,8.5f,19,8.5f,12,4,12,12,4}}},{"Erase",new[]{new[]{8f,5,21,5,21,19,8,19,2.5f,12,8,5},new[]{11.5f,9,17.5f,15},new[]{17.5f,9,11.5f,15}}},
            {"Play",new[]{new[]{8f,4.5f,19,12,8,19.5f,8,4.5f},new[]{10f,8.4f,15.5f,12,10,15.6f,10,8.4f},new[]{11.6f,11,11.6f,13}}},{"Pause",new[]{new[]{8f,5,8,19},new[]{9.6f,5,9.6f,19},new[]{14.4f,5,14.4f,19},new[]{16f,5,16,19}}},
            {"Next",new[]{new[]{5f,5,14.5f,12,5,19,5,5},new[]{17.5f,5,17.5f,19}}},{"Previous",new[]{new[]{19f,5,9.5f,12,19,19,19,5},new[]{6.5f,5,6.5f,19}}},
            {"Lamps",new[]{new[]{12f,5,6.5f,5,3.5f,8.5f,3,12,3.5f,15.5f,6.5f,19,12,19,12,5},new[]{15f,7,21,8.5f},new[]{15f,12,21,13.5f},new[]{15f,17,21,18.5f}}},{"Hazard",new[]{new[]{12f,3.5f,21.5f,20,2.5f,20,12,3.5f},new[]{12f,9.5f,17,17.6f,7,17.6f,12,9.5f}}},
            {"Radio",new[]{new[]{3f,9,21,9,21,20,3,20,3,9},new[]{6f,9,17,3.4f},new[]{6.6f,14.5f,8.4f,12.4f,10.6f,13,11.2f,15.4f,9.4f,17,7.2f,16.6f,6.6f,14.5f},new[]{14f,13,18,13},new[]{14f,16,18,16}}},
        };
        private void WheelGlyph(string glyph,float x,float y,float size,Color color)
        {
            if(!WheelLines.TryGetValue(glyph,out var lines))
            {
                UiPicture(glyph=="Engine"?UiIcon.Ignition:glyph=="Wipers"?UiIcon.Wipers:glyph=="Heat"?UiIcon.Heat:glyph=="Lever"?UiIcon.Lever:glyph=="Pilot"?UiIcon.Wheel:glyph=="Drift"?UiIcon.Drift:UiIcon.Sun,x-size*.5f,y-size*.5f,size,color);
                return;
            }
            float k=size/24*menuScale;var at=new Vector2((x-size*.5f)*menuScale,(y-size*.5f)*menuScale);
            foreach(var line in lines)for(int i=2;i<line.Length;i+=2)Stroke(at+new Vector2(line[i-2],line[i-1])*k,at+new Vector2(line[i],line[i+1])*k,1.7f*k,color);
        }
        private readonly Dictionary<int,(Texture2D Ring,Texture2D Slice)> wheelTextures=new Dictionary<int,(Texture2D,Texture2D)>();
        private const float WheelInner=.50f;
        // A flat dark ring cut into slices, and one slice at the top by itself.
        private (Texture2D Ring,Texture2D Slice) WheelTexture(int count)
        {
            if(wheelTextures.TryGetValue(count,out var made)&&made.Ring!=null)return made;
            const int size=640;const float half=size*.5f,edge=half*.6f;
            Texture2D New()=>new Texture2D(size,size,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var ring=new Color32[size*size];var slice=new Color32[size*size];float wide=360f/count;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float dx=(x+.5f-half)/half,dy=(y+.5f-half)/half,r=Mathf.Sqrt(dx*dx+dy*dy),angle=Mathf.Atan2(dx,dy)*Mathf.Rad2Deg;
                float band=Mathf.Clamp01((.985f-r)*edge)*Mathf.Clamp01((r-WheelInner)*edge);
                // The gap is as wide outside as inside.
                float off=Mathf.Repeat(angle+wide*.5f,wide),near=Mathf.Min(off,wide-off)*Mathf.Deg2Rad*r;
                float cut=Mathf.Clamp01((near-.005f)*edge);
                ring[y*size+x]=new Color(.030f,.034f,.040f,band*cut*.80f);
                bool top=Mathf.Abs(angle)<wide*.5f;float rim=Mathf.Clamp01((r-.962f)*edge);
                var ink=Color.Lerp(new Color(1,1,1,.15f),new Color(UiMark.r,UiMark.g,UiMark.b,1),rim);
                slice[y*size+x]=new Color(ink.r,ink.g,ink.b,top?ink.a*band*cut:0);
            }
            made=(New(),New());made.Ring.SetPixels32(ring);made.Ring.Apply(false,true);made.Slice.SetPixels32(slice);made.Slice.Apply(false,true);
            return wheelTextures[count]=made;
        }
        private void ReleaseWheels(){foreach(var pair in wheelTextures.Values){Destroy(pair.Ring);Destroy(pair.Slice);}wheelTextures.Clear();foreach(var icon in padIconCache.Values)Destroy(icon);padIconCache.Clear();if(padBody!=null)Destroy(padBody);}
        private void DrawWheels()
        {
            if(menu==null||Event.current.type!=EventType.Repaint)return;
            if(wheelFilm.HasValue){wheelCar=wheelFilm.Value.Car;wheelPick=wheelFilm.Value.Pick;}
            bool open=WheelOpen&&!menu.Open;
            wheelSeen=menu.Open?0:Calm||motion.Still?open?1:0:Mathf.MoveTowards(wheelSeen,open?1:0,Mathf.Min(Time.unscaledDeltaTime,.05f)*(open?10:7));
            if(wheelSeen<=.01f||spatialSession==null)return;
            PrepareMenuStyles();
            float seen=UiMotion.Out(wheelSeen),keep=uiAlpha,w=UiWidth,h=UiHeight,cx=w*.5f,cy=h*.5f;uiAlpha=seen;
            var slots=WheelSlots(wheelCar);int count=slots.Count,pick=wheelPick<count?wheelPick:-1;var texture=WheelTexture(count);
            float outer=236*(.93f+.07f*seen),inner=outer*WheelInner,middle=outer*.755f;
            var matrix=GUI.matrix;var color=GUI.color;var heading=menuCard.alignment;var state=stateStyle.alignment;var label=menuLabel.alignment;
            try
            {
                menuCard.alignment=stateStyle.alignment=menuLabel.alignment=TextAnchor.MiddleCenter;
                UiShadow(cx-outer*1.5f,cy-outer*1.5f,outer*3,outer*3,.55f);
                float hub=(inner+1)*menuScale;UiRound(new Rect(cx*menuScale-hub,cy*menuScale-hub,hub*2,hub*2),new Color(.030f,.034f,.040f,.58f),hub);
                GUI.color=new Color(1,1,1,seen);GUI.DrawTexture(Scaled(cx-outer,cy-outer,outer*2,outer*2),texture.Ring);
                if(pick>=0)
                {
                    GUIUtility.RotateAroundPivot(pick*(360f/count),new Vector2(cx,cy)*menuScale);
                    GUI.color=new Color(1,1,1,seen*(slots[pick].Run==null?.35f:1));GUI.DrawTexture(Scaled(cx-outer,cy-outer,outer*2,outer*2),texture.Slice);GUI.matrix=matrix;
                }
                GUI.color=color;
                for(int i=0;i<count;i++)
                {
                    float angle=(i*360f/count-90)*Mathf.Deg2Rad,x=cx+Mathf.Cos(angle)*middle,y=cy+Mathf.Sin(angle)*middle;var slot=slots[i];bool here=i==pick,can=slot.Run!=null;
                    float dim=can?here?1:.86f:.36f;
                    WheelGlyph(slot.Glyph,x,y-15,here?33:30,here&&can||slot.On&&can?new Color(UiMark.r,UiMark.g,UiMark.b,dim):new Color(UiText.r,UiText.g,UiText.b,dim));
                    UiLabel(Scaled(x-62,y+7,124,22),slot.Title,stateStyle,new Color(UiText.r,UiText.g,UiText.b,dim));
                }
                // The middle names what is aimed at, and how it stands now.
                if(pick>=0)
                {
                    var slot=slots[pick];bool more=slot.State!="";
                    UiLabel(Scaled(cx-inner,cy-(more?25:16),inner*2,32),slot.Title,menuCard,slot.Run==null?UiMuted:UiText);
                    if(more)UiLabel(Scaled(cx-inner,cy+7,inner*2,24),slot.State,stateStyle,slot.On&&slot.Run!=null?UiMark:UiMuted);
                }
                else
                {
                    UiLabel(Scaled(cx-inner,cy-34,inner*2,32),PlayerText(wheelCar?"Wheel.Car":"Wheel.Life"),menuCard,UiText);
                    DrawPadIconAt(cx-13,cy+4,PadIcon.RS,26);
                }
                // One line of help on the road below it.
                stateStyle.alignment=TextAnchor.MiddleLeft;
                var help=new List<(PadIcon Icon,string Text)>{(PadIconForButton(gameSettings.PadButton(wheelCar?PadAction.CarMenu:PadAction.LifeMenu)),PlayerText("Wheel.LetGo")),(PadIcon.A,PlayerText("Wheel.Again")),(PadIcon.B,PlayerText("Cancel"))};
                if(!wheelCar&&!OnFoot){help.Add((PadIcon.DUD,PlayerText("Wheel.Volume")));help.Add((PadIcon.DLR,PlayerText("Wheel.Station")));}
                float Wide(string text)=>stateStyle.CalcSize(new GUIContent(text)).x/menuScale+4;
                float all=-18;foreach(var one in help)all+=24+7+Wide(one.Text)+18;
                float hx=cx-all*.5f,hy=cy+outer+16;UiBox(hx-16,hy-6,all+32,36,new Color(UiPanel.r,UiPanel.g,UiPanel.b,.72f));
                foreach(var one in help){DrawPadIconAt(hx,hy,one.Icon,24);float wide=Wide(one.Text);UiLabel(Scaled(hx+31,hy,wide,24),one.Text,stateStyle,UiText);hx+=24+7+wide+18;}
            }
            finally{GUI.matrix=matrix;GUI.color=color;menuCard.alignment=heading;stateStyle.alignment=state;menuLabel.alignment=label;uiAlpha=keep;}
        }
    }
}
#endif
