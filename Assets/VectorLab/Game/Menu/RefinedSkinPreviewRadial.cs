#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Circular quick-action menu opened with D-pad Up on a gamepad so every
    // keyboard-only shortcut is reachable without running out of buttons.
    public sealed partial class RefinedSkinPreview
    {
        private bool radialOpen;
        private int radialPage,radialPick;
        private float radialUpBefore,radialSideBefore;
        private float radialWashUntil,radialWindowUntil;
        private int radialWindowDir=1;
        private Vector2 radialStick;
        private Texture2D radialRingTex;

        private readonly struct RadialItem
        {
            public readonly string Title,State;
            public readonly Action Run;
            public RadialItem(string title,string state,Action run){Title=title;State=state;Run=run;}
        }

        private string RadialOnOff(bool on)=>PlayerKorean?(on?"켜짐":"꺼짐"):(on?"On":"Off");

        private RadialItem[] RadialItems(int page)
        {
            if(page==0)
            {
                string beam=controls.Lamps==CarControls.Beam.High?(PlayerKorean?"상향":"High"):controls.Lamps==CarControls.Beam.Low?(PlayerKorean?"하향":"Low"):(PlayerKorean?"꺼짐":"Off");
                string lever=powertrain.Lever.HasValue?powertrain.Lever.Value.ToString():(powertrain.Gear<0?"R":powertrain.Gear==0?"N":"D");
                return new[]
                {
                    new RadialItem(PlayerText("Key.HighBeam"),beam,SwitchHighBeam),
                    new RadialItem(PlayerText("Key.Hazards"),RadialOnOff(controls.Hazards),()=>controls.ToggleHazards()),
                    new RadialItem(PlayerText("Key.Washer"),Time.unscaledTime<radialWashUntil?RadialOnOff(true):"",()=>{radialWashUntil=Time.unscaledTime+1.2f;if(!controls.Ignition||controls.Fluid<=0)Toast(UiIcon.Wipers,controls.Ignition?PlayerText("WasherEmpty"):PlayerText("Key.Washer")+Unpowered);}),
                    new RadialItem(PlayerText("Key.Defroster"),PlayerText("Defroster."+DefrosterNames[DefrosterState]),SwitchDefroster),
                    new RadialItem(PlayerText("Key.Power"),PlayerText("Power."+controls.Supply),SwitchPower),
                    new RadialItem(PlayerText("Radial.Windows"),PlayerText(radialWindowDir>0?"Radial.Close":"Radial.Open"),()=>{radialWindowDir=-radialWindowDir;radialWindowUntil=Time.unscaledTime+1.6f;if(!controls.Ignition)Toast(UiIcon.Mark,PlayerText("Window."+windowPicked)+Unpowered);}),
                    new RadialItem(PlayerText("Key.WindowPick"),PlayerText("Window."+windowPicked),PickWindow),
                    new RadialItem(PlayerText("Radial.Lever"),lever,()=>{if(powertrain.Lever==RefinedDrivingPowertrain.GearLever.Drive)MoveLever(-3);else MoveLever(1);}),
                };
            }
            if(page==1)
            {
                return new[]
                {
                    new RadialItem(PlayerText("Radial.Bag"),bag.Count>0?bag.Count.ToString():"",()=>{if(!InShop&&!mending&&(!OnFoot?SpatialSpeed<25:true))OpenBag();}),
                    new RadialItem(PlayerText("Key.Navigation"),"",()=>{if(HasTown)OpenTownMap();}),
                    new RadialItem(PlayerText("Key.Radio"),"",()=>Touch(0,()=>{MusicOff();SwitchRadio();})),
                    new RadialItem(PlayerText("Key.RadioNext"),"",()=>{if(musicOn)TurnMusic(1);else Touch(1,()=>TurnRadio(1));}),
                    new RadialItem(PlayerText("Key.Music"),RadialOnOff(musicOn),PressMusic),
                    new RadialItem(PlayerText("Key.RadioBack"),"",()=>{if(musicOn)TurnMusic(-1);else Touch(-1,()=>TurnRadio(-1));}),
                };
            }
            return new[]
            {
                new RadialItem(PlayerText("Key.Drift"),RadialOnOff(spatialSession!=null&&spatialSession.DriftModeActive),()=>{if(!OnFoot)ToggleDriftMode();}),
                new RadialItem(PlayerText("Key.TimeOfDay"),PlayerText("Time."+TimeOfDay),()=>{if(spatialDrivingMode)SetTimeOfDay(SpatialDaytime.Next(TimeOfDay));}),
                new RadialItem(PlayerText("Key.Map"),PlayerText("Map."+MapNames[(int)spatialMap]),()=>{if(spatialDrivingMode)NextMap();}),
                new RadialItem(PlayerText("Key.Hud"),RadialOnOff(showDrivingHud),()=>{showDrivingHud=!showDrivingHud;}),
                new RadialItem(PlayerText("Key.Mute"),RadialOnOff(soundMuted),()=>{soundMuted=!soundMuted;if(soundMuted)drivingAudio?.Stop();}),
            };
        }

        private bool UpdateRadialMenu()
        {
            if(menuCheck||menu==null||menu.Open||InShop||padDraft!=null||!running)
            {radialOpen=false;radialUpBefore=0;radialSideBefore=0;return false;}
            bool pad=gamepadEnabled&&gamepadArmed&&!padProfile.ExplicitDevices;
            if(!pad){radialOpen=false;radialUpBefore=0;radialSideBefore=0;return false;}

            float up=DPad(6),side=DPad(5);
            bool upPressed=up>.5f&&radialUpBefore<=.5f;
            bool leftPressed=side<-.5f&&radialSideBefore>=-.5f;
            bool rightPressed=side>.5f&&radialSideBefore<=.5f;
            radialUpBefore=up;radialSideBefore=side;

            if(upPressed)
            {
                if(!radialOpen){radialOpen=true;radialPage=OnFoot?1:0;radialPick=0;radialStick=Vector2.zero;}
                else radialOpen=false;
                return true;
            }
            if(!radialOpen)return false;

            // Cancel with B, Escape or Pause.
            if(PadButtonDown(0,1)||Input.GetKeyDown(KeyCode.Escape)||PadPressed(PadAction.Pause))
            {radialOpen=false;return true;}

            // Switch pages with LB / RB.
            int prevBtn=padProfile.DownButton>=0?padProfile.DownButton:4;
            int nextBtn=padProfile.UpButton>=0?padProfile.UpButton:5;
            if(PadButtonDown(0,prevBtn)||PadButtonDown(0,4)){radialPage=(radialPage+2)%3;radialPick=0;}
            else if(PadButtonDown(0,nextBtn)||PadButtonDown(0,5)){radialPage=(radialPage+1)%3;radialPick=0;}

            var items=RadialItems(radialPage);
            int count=items.Length;
            if(radialPick<0||radialPick>=count)radialPick=0;

            // Aim with either stick (right stick preferred if moved, otherwise left stick).
            Vector2 rs=new Vector2(LookAxis(LookX),LookAxis(LookY));
            Vector2 ls=new Vector2(PadAxis(0,0),PadAxis(0,1));
            Vector2 stick=rs.sqrMagnitude>ls.sqrMagnitude?rs:ls;
            radialStick=stick;
            if(stick.magnitude>.35f)
            {
                // Top is 0 deg, clockwise: x right, -y up.
                float deg=Mathf.Atan2(stick.x,-stick.y)*Mathf.Rad2Deg;
                if(deg<0)deg+=360;
                float step=360f/count;
                radialPick=((int)Mathf.Floor((deg+step*.5f)/step))%count;
            }
            else if(leftPressed)radialPick=(radialPick+count-1)%count;
            else if(rightPressed)radialPick=(radialPick+1)%count;

            // Confirm with A (button 0).
            if(PadButtonDown(0,0))
            {
                var chosen=items[radialPick];
                radialOpen=false;
                chosen.Run?.Invoke();
            }
            return true;
        }

        private Texture2D RadialRingTexture()
        {
            if(radialRingTex!=null)return radialRingTex;
            const int size=256;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var px=new Color32[size*size];
            float half=size*.5f;
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float dx=(x+.5f-half)/half,dy=(y+.5f-half)/half;
                float r=Mathf.Sqrt(dx*dx+dy*dy);
                float a=0;
                Color c=new Color(.05f,.06f,.08f,1);
                if(r<=.98f)
                {
                    float outer=Mathf.Clamp01((.98f-r)*45f);
                    float inner=Mathf.Clamp01((r-.42f)*45f);
                    float ring=outer*inner;
                    float edge=Mathf.Clamp01(1-Mathf.Abs(r-.96f)*60f)+Mathf.Clamp01(1-Mathf.Abs(r-.43f)*60f);
                    c=Color.Lerp(new Color(.05f,.06f,.08f,1),new Color(1,1,1,1),Mathf.Clamp01(edge)*.22f);
                    a=Mathf.Clamp01(ring*.78f+edge*.22f);
                }
                px[y*size+x]=new Color(c.r,c.g,c.b,a);
            }
            tex.SetPixels32(px);tex.Apply(false,true);
            return radialRingTex=tex;
        }

        private void DrawRadialMenu()
        {
            if(!radialOpen||menuCheck||menu==null||menu.Open)return;
            PrepareMenuStyles();
            float w=Screen.width/menuScale,h=Screen.height/menuScale;
            float cx=w*.5f,cy=h*.5f;
            const float radius=165f,ringRadius=220f;
            var matrix=GUI.matrix;var color=GUI.color;var content=GUI.contentColor;
            try
            {
                // Soft circular ring backdrop.
                GUI.color=Color.white;
                GUI.DrawTexture(Scaled(cx-ringRadius,cy-ringRadius,ringRadius*2,ringRadius*2),RadialRingTexture());

                var items=RadialItems(radialPage);
                int count=items.Length;
                if(radialPick<0||radialPick>=count)radialPick=0;

                // Center hub: page title + selected action.
                string pageKey=radialPage==0?"Radial.Car":radialPage==1?"Radial.Media":"Radial.World";
                var alignCard=menuCard.alignment;var alignState=stateStyle.alignment;var alignLabel=menuLabel.alignment;
                menuCard.alignment=TextAnchor.MiddleCenter;stateStyle.alignment=TextAnchor.MiddleCenter;menuLabel.alignment=TextAnchor.MiddleCenter;

                UiLabel(Scaled(cx-88,cy-42,176,20),(radialPage+1)+"/3  "+PlayerText(pageKey),stateStyle,UiMark);
                UiLabel(Scaled(cx-90,cy-18,180,28),items[radialPick].Title,menuCard,UiText);
                if(!string.IsNullOrEmpty(items[radialPick].State))
                    UiLabel(Scaled(cx-88,cy+12,176,20),items[radialPick].State,stateStyle,UiMuted);

                // Pointer dot on inner ring.
                if(radialStick.magnitude>.2f)
                {
                    Vector2 dir=radialStick.normalized;
                    float px=cx+dir.x*88f,py=cy+dir.y*88f;
                    UiBox(px-5,py-5,10,10,UiMark,5);
                }

                // Radial slices around the circle.
                for(int i=0;i<count;i++)
                {
                    float angle=(i*(360f/count)-90f)*Mathf.Deg2Rad;
                    float ix=cx+Mathf.Cos(angle)*radius;
                    float iy=cy+Mathf.Sin(angle)*radius;
                    bool picked=i==radialPick;
                    const float pw=128f,ph=46f;
                    UiBox(ix-pw*.5f,iy-ph*.5f,pw,ph,picked?UiMark:new Color(.08f,.095f,.12f,.92f),10);
                    if(!picked)UiOutline(ix-pw*.5f,iy-ph*.5f,pw,ph,new Color(1,1,1,.14f),10,1f);
                    Color fg=picked?new Color(.05f,.06f,.08f,1):UiText;
                    Color sub=picked?new Color(.12f,.14f,.18f,.9f):UiMuted;
                    bool hasState=!string.IsNullOrEmpty(items[i].State);
                    UiLabel(Scaled(ix-pw*.5f+6,iy-(hasState?19:11),pw-12,22),items[i].Title,menuLabel,fg);
                    if(hasState)UiLabel(Scaled(ix-pw*.5f+6,iy+2,pw-12,18),items[i].State,stateStyle,sub);
                }

                // Footer hint below the wheel.
                string hint=PlayerText("Radial.Hint");
                float hw=Mathf.Max(360,stateStyle.CalcSize(new GUIContent(hint)).x/menuScale+32);
                UiBox(cx-hw*.5f,cy+ringRadius+12,hw,30,UiPanel,8);
                UiLabel(Scaled(cx-hw*.5f,cy+ringRadius+12,hw,30),hint,stateStyle,UiText);

                menuCard.alignment=alignCard;stateStyle.alignment=alignState;menuLabel.alignment=alignLabel;
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.contentColor=content;}
        }
    }
}
#endif
