#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Controller chord & multi-tap engine + sleek segmented radial menu + Tesla-style Center Display:
    // - D-Pad Down (hold) + A/B/X/Y/LB/RB/View/Menu/L3/R3: wipers, washer, lights, defroster, power, drift, bag, map, HUD, time
    // - D-Pad Left / Right: 1x turn signal, 2x front window, 3x rear window, hold = gear lever
    // - D-Pad Up: tap = hazards, hold = segmented Radio/Media & Center Display radial wheel (release or A to pick)
    // - Tesla-style Center Display: interactive Navigation, Radio, and Music tablet (Mouse + Gamepad)
    public sealed partial class RefinedSkinPreview
    {
        private bool radialOpen,padDownChord,centerScreenOpen;
        private int radialPick,centerTab,centerFocus;
        private float radialAnim,centerNavSideBefore,centerNavUpBefore;
        private float dpadUpHeld,dpadSideHeld;
        private bool dpadUpConsumed,dpadSideHeldFired;
        private int dpadLeftTaps,dpadRightTaps;
        private float dpadLeftTimer,dpadRightTimer;
        private float padSidePrev,padUpPrev;
        private float radialWashUntil;
        private bool padWashHeld;
        private readonly float[] padWindowPulseUntil=new float[CarControls.Windows];
        private readonly int[] padWindowPulseDir=new int[CarControls.Windows];
        private Vector2 radialStick;
        private Texture2D radialWheelTex,radialWedgeTex,radialHubTex;

        private readonly struct RadialItem
        {
            public readonly string Title,State;
            public readonly Action Run;
            public RadialItem(string title,string state,Action run){Title=title;State=state;Run=run;}
        }

        private string RadialOnOff(bool on)=>PlayerKorean?(on?"켜짐":"꺼짐"):(on?"On":"Off");

        private void ToggleSingleWindow(int index)
        {
            if(index<0||index>=CarControls.Windows)return;
            int dir=controls.Window(index)>.5f?-1:1;
            padWindowPulseDir[index]=dir;
            padWindowPulseUntil[index]=Time.unscaledTime+.08f;
            string action=PlayerText(dir>0?"Radial.Open":"Radial.Close");
            Toast(UiIcon.Mark,PlayerText("Window."+index)+"  "+action+Unpowered);
        }

        private void CycleHeadlightsAll()
        {
            if(controls.Lamps==CarControls.Beam.Off)SetHeadlights(true);
            else if(controls.Lamps==CarControls.Beam.Low)controls.Lamps=CarControls.Beam.High;
            else SetHeadlights(false);
            string st=controls.Lamps==CarControls.Beam.High?(PlayerKorean?"상향등":"High beam"):controls.Lamps==CarControls.Beam.Low?(PlayerKorean?"하향등":"Low beam"):(PlayerKorean?"꺼짐":"Off");
            Toast(UiIcon.Lights,PlayerText("Key.Lights")+"  "+st+Unpowered);
        }

        private void StepRadioVolume(float delta)
        {
            if(gameSettings==null)return;
            gameSettings.RadioVolume=Mathf.Clamp01(Mathf.Round((gameSettings.RadioVolume+delta)*20f)/20f);
            MarkMenuDirty();
            Toast(UiIcon.Sound,(PlayerKorean?"라디오 볼륨  ":"Radio volume  ")+Mathf.RoundToInt(gameSettings.RadioVolume*100)+"%");
        }

        private void OpenCenterScreen(int tab=0)
        {
            if(OnFoot)return;
            centerScreenOpen=true;centerTab=Mathf.Clamp(tab,0,2);centerFocus=0;
            screenTouched=Time.unscaledTime;
            HoldMouse(false);
        }

        private RadialItem[] RadioRadialItems()
        {
            string vol=gameSettings!=null?Mathf.RoundToInt(gameSettings.RadioVolume*100)+"%":"";
            bool radOn=radio!=null&&radio.On;
            return new[]
            {
                new RadialItem(PlayerKorean?"센터 화면":"Display",PlayerKorean?"라디오·음악·내비":"Nav·Media",()=>OpenCenterScreen(0)),
                new RadialItem(PlayerKorean?"다음 방송/곡":"Next","",()=>{if(musicOn)TurnMusic(1);else Touch(1,()=>TurnRadio(1));}),
                new RadialItem(PlayerKorean?"볼륨 +":"Vol +",vol,()=>StepRadioVolume(.15f)),
                new RadialItem(PlayerKorean?"내 음악":"Music",RadialOnOff(musicOn),PressMusic),
                new RadialItem(PlayerKorean?"볼륨 -":"Vol -",vol,()=>StepRadioVolume(-.15f)),
                new RadialItem(PlayerKorean?"라디오":"Radio",RadialOnOff(radOn),()=>Touch(0,()=>{MusicOff();SwitchRadio();})),
            };
        }

        private bool UpdateRadialMenu()
        {
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            radialAnim=Mathf.MoveTowards(radialAnim,radialOpen?1:0,dt*9f);

            if(menuCheck||menu==null||menu.Open||InShop||padDraft!=null||!running)
            {
                radialOpen=false;padDownChord=false;padWashHeld=false;centerScreenOpen=false;
                dpadUpHeld=dpadSideHeld=0;dpadUpConsumed=dpadSideHeldFired=false;
                dpadLeftTaps=dpadRightTaps=0;dpadLeftTimer=dpadRightTimer=0;
                padSidePrev=padUpPrev=0;return false;
            }
            if(OnFoot&&centerScreenOpen)centerScreenOpen=false;

            // ---- 0. Tesla-style Center Display interactive input ----
            if(centerScreenOpen)
            {
                HoldMouse(false);
                if(Input.GetKeyDown(KeyCode.Escape)||PadButtonDown(0,1)||PadPressed(PadAction.Pause))
                {centerScreenOpen=false;return true;}
                if(PadButtonDown(0,4)||Input.GetKeyDown(KeyCode.Q)){centerTab=(centerTab+2)%3;centerFocus=0;}
                if(PadButtonDown(0,5)||Input.GetKeyDown(KeyCode.E)){centerTab=(centerTab+1)%3;centerFocus=0;}
                int count=CenterScreenActions(centerTab).Length;
                if(centerFocus>=count)centerFocus=0;
                float sx=gamepadEnabled&&gamepadArmed?PadAxis(0,0):0,sy=gamepadEnabled&&gamepadArmed?PadAxis(0,1):0;
                float dx=gamepadEnabled&&gamepadArmed&&!padProfile.ExplicitDevices?DPad(5):0;
                float dy=gamepadEnabled&&gamepadArmed&&!padProfile.ExplicitDevices?DPad(6):0;
                float navX=Mathf.Abs(dx)>.5f?dx:sx,navY=Mathf.Abs(dy)>.5f?-dy:sy;
                if(navX>.55f&&centerNavSideBefore<=.55f||Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D))centerFocus=(centerFocus+1)%count;
                else if(navX<-.55f&&centerNavSideBefore>=-.55f||Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A))centerFocus=(centerFocus+count-1)%count;
                if(navY>.55f&&centerNavUpBefore<=.55f||Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.S))centerFocus=(centerFocus+1)%count;
                else if(navY<-.55f&&centerNavUpBefore>=-.55f||Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.W))centerFocus=(centerFocus+count-1)%count;
                centerNavSideBefore=navX;centerNavUpBefore=navY;
                if(PadButtonDown(0,0)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))
                {
                    var acts=CenterScreenActions(centerTab);
                    if(centerFocus>=0&&centerFocus<acts.Length)acts[centerFocus].Run?.Invoke();
                }
                return true;
            }

            bool pad=gamepadEnabled&&gamepadArmed&&!padProfile.ExplicitDevices;
            if(!pad)
            {
                radialOpen=false;padDownChord=false;padWashHeld=false;
                dpadLeftTaps=dpadRightTaps=0;padSidePrev=padUpPrev=0;return false;
            }

            float up=DPad(6),side=DPad(5);
            bool upNow=up>.5f,upBefore=padUpPrev>.5f;
            bool downNow=up<-.5f;
            bool leftNow=side<-.5f,leftBefore=padSidePrev<-.5f;
            bool rightNow=side>.5f,rightBefore=padSidePrev>.5f;
            padUpPrev=up;padSidePrev=side;

            // ---- 1. D-Pad Down chord mode ----
            padDownChord=downNow&&!radialOpen;
            padWashHeld=false;
            if(padDownChord)
            {
                if(OnFoot)
                {
                    if(PadButtonDown(0,0)&&!mending)OpenBag();
                    else if(PadButtonDown(0,2)&&HasTown)OpenTownMap();
                    else if(PadButtonDown(0,3)&&spatialDrivingMode)SetTimeOfDay(SpatialDaytime.Next(TimeOfDay));
                    else if(PadButtonDown(0,1))showDrivingHud=!showDrivingHud;
                }
                else
                {
                    if(PadButtonDown(0,0))SwitchWipers();
                    if(PadButtonDown(0,1))
                    {
                        radialWashUntil=Time.unscaledTime+.85f;
                        if(!controls.Ignition||controls.Fluid<=0)Toast(UiIcon.Wipers,controls.Ignition?PlayerText("WasherEmpty"):PlayerText("Key.Washer")+Unpowered);
                    }
                    if(PadButtonHeld(0,1))padWashHeld=true;
                    if(PadButtonDown(0,2))CycleHeadlightsAll();
                    if(PadButtonDown(0,3))SwitchDefroster();
                    if(PadButtonDown(0,4))SwitchPower();
                    if(PadButtonDown(0,5))ToggleDriftMode();
                    if(PadButtonDown(0,6)&&!mending&&SpatialSpeed<25)OpenBag();
                    if(PadButtonDown(0,7))OpenCenterScreen(0);
                    if(PadButtonDown(0,8))showDrivingHud=!showDrivingHud;
                    if(PadButtonDown(0,9)&&spatialDrivingMode)SetTimeOfDay(SpatialDaytime.Next(TimeOfDay));
                }
                return true;
            }

            // ---- 2. D-Pad Up: tap = hazards, hold = radio radial wheel ----
            if(upNow)
            {
                if(!upBefore){dpadUpHeld=0;dpadUpConsumed=false;}
                dpadUpHeld+=dt;
                if(!radialOpen&&!dpadUpConsumed&&dpadUpHeld>=.26f)
                {
                    radialOpen=true;dpadUpConsumed=true;radialPick=-1;radialStick=Vector2.zero;
                }
            }
            else if(upBefore)
            {
                if(radialOpen)
                {
                    var items=RadioRadialItems();
                    int pick=radialPick;
                    radialOpen=false;
                    if(pick>=0&&pick<items.Length)items[pick].Run?.Invoke();
                }
                else if(!dpadUpConsumed&&!OnFoot)
                {
                    controls.ToggleHazards();
                    Toast(UiIcon.Hazards,PlayerText("Key.Hazards")+"  "+RadialOnOff(controls.Hazards));
                }
                dpadUpHeld=0;dpadUpConsumed=false;
            }

            if(radialOpen)
            {
                if(PadButtonDown(0,1)||Input.GetKeyDown(KeyCode.Escape)||PadPressed(PadAction.Pause))
                {radialOpen=false;dpadUpConsumed=true;return true;}

                var items=RadioRadialItems();
                int count=items.Length;
                Vector2 rs=new Vector2(LookAxis(LookX),LookAxis(LookY));
                Vector2 ls=new Vector2(PadAxis(0,0),PadAxis(0,1));
                Vector2 stick=rs.sqrMagnitude>ls.sqrMagnitude?rs:ls;
                radialStick=stick;
                if(stick.magnitude>.32f)
                {
                    float deg=Mathf.Atan2(stick.x,-stick.y)*Mathf.Rad2Deg;
                    if(deg<0)deg+=360;
                    float step=360f/count;
                    radialPick=((int)Mathf.Floor((deg+step*.5f)/step))%count;
                }
                else if(leftNow&&!leftBefore)radialPick=radialPick<0?count-1:(radialPick+count-1)%count;
                else if(rightNow&&!rightBefore)radialPick=(radialPick+1)%count;

                if(PadButtonDown(0,0)&&radialPick>=0&&radialPick<count)
                {
                    var chosen=items[radialPick];
                    radialOpen=false;dpadUpConsumed=true;
                    chosen.Run?.Invoke();
                }
                return true;
            }

            // ---- 3. D-Pad Left / Right: 1x signal, 2x front window, 3x rear window, hold = gear lever ----
            if(!OnFoot)
            {
                if(leftNow||rightNow)
                {
                    if((leftNow&&!leftBefore)||(rightNow&&!rightBefore)){dpadSideHeld=0;dpadSideHeldFired=false;}
                    dpadSideHeld+=dt;
                    if(!dpadSideHeldFired&&dpadSideHeld>=.42f)
                    {
                        dpadSideHeldFired=true;dpadLeftTaps=dpadRightTaps=0;dpadLeftTimer=dpadRightTimer=0;
                        MoveLever(leftNow?-1:1);
                    }
                }
                else if((leftBefore||rightBefore)&&!dpadSideHeldFired)
                {
                    const float window=.26f;
                    if(leftBefore)
                    {
                        dpadRightTaps=0;dpadRightTimer=0;
                        dpadLeftTaps++;dpadLeftTimer=window;
                        if(dpadLeftTaps>=3){dpadLeftTaps=0;dpadLeftTimer=0;ToggleSingleWindow(2);}
                    }
                    else
                    {
                        dpadLeftTaps=0;dpadLeftTimer=0;
                        dpadRightTaps++;dpadRightTimer=window;
                        if(dpadRightTaps>=3){dpadRightTaps=0;dpadRightTimer=0;ToggleSingleWindow(3);}
                    }
                }
                if(dpadLeftTaps>0&&(dpadLeftTimer-=dt)<=0)
                {
                    int n=dpadLeftTaps;dpadLeftTaps=0;
                    if(n==1)SwitchSignal(CarControls.Signal.Left);
                    else if(n==2)ToggleSingleWindow(0);
                }
                if(dpadRightTaps>0&&(dpadRightTimer-=dt)<=0)
                {
                    int n=dpadRightTaps;dpadRightTaps=0;
                    if(n==1)SwitchSignal(CarControls.Signal.Right);
                    else if(n==2)ToggleSingleWindow(1);
                }
            }
            return false;
        }

        // ---- Tesla-style Center Display actions & drawing ----

        private RadialItem[] CenterScreenActions(int tab)
        {
            bool kr=PlayerKorean;
            if(tab==0) // Navigation
            {
                return new[]
                {
                    new RadialItem(kr?"전체 지도 · 목적지 선택":"Open Full Map","",()=>{centerScreenOpen=false;if(HasTown)OpenTownMap();}),
                    new RadialItem(kr?"라디오 탭":"Radio Tab","",()=>{centerTab=1;centerFocus=0;}),
                    new RadialItem(kr?"음악 탭":"Music Tab","",()=>{centerTab=2;centerFocus=0;}),
                    new RadialItem(kr?"닫기":"Close","",()=>{centerScreenOpen=false;}),
                };
            }
            if(tab==1) // Radio
            {
                bool on=radio!=null&&radio.On;
                return new[]
                {
                    new RadialItem(on?(kr?"라디오 끄기":"Radio Off"):(kr?"라디오 켜기":"Radio On"),RadialOnOff(on),()=>Touch(0,()=>{MusicOff();SwitchRadio();})),
                    new RadialItem(kr?"이전 방송국":"Previous Station","",()=>Touch(-1,()=>TurnRadio(-1))),
                    new RadialItem(kr?"다음 방송국":"Next Station","",()=>Touch(1,()=>TurnRadio(1))),
                    new RadialItem(kr?"볼륨 낮추기":"Volume -","",()=>StepRadioVolume(-.15f)),
                    new RadialItem(kr?"볼륨 높이기":"Volume +","",()=>StepRadioVolume(.15f)),
                };
            }
            // Music
            return new[]
            {
                new RadialItem(musicOn?(kr?"재생 / 일시정지":"Play / Pause"):(kr?"내 음악 켜기":"Music On"),RadialOnOff(musicOn),PressMusic),
                new RadialItem(kr?"이전 곡":"Previous Track","",()=>TurnMusic(-1)),
                new RadialItem(kr?"다음 곡":"Next Track","",()=>TurnMusic(1)),
                new RadialItem(kr?"볼륨 낮추기":"Volume -","",()=>StepRadioVolume(-.15f)),
                new RadialItem(kr?"볼륨 높이기":"Volume +","",()=>StepRadioVolume(.15f)),
            };
        }

        private void DrawCenterScreen()
        {
            if(!centerScreenOpen||menuCheck||menu==null||menu.Open)return;
            PrepareMenuStyles();
            bool kr=PlayerKorean;
            float w=Screen.width/menuScale,h=Screen.height/menuScale;
            const float sw=640f,sh=360f;
            float x=(w-sw)*.5f,y=(h-sh)*.5f;

            // Tablet bezel & dark glass body.
            UiBox(x-6,y-6,sw+12,sh+12,new Color(.03f,.035f,.045f,.96f),18);
            UiOutline(x-6,y-6,sw+12,sh+12,new Color(1,1,1,.18f),18,1.5f);
            UiBox(x,y,sw,sh,new Color(.06f,.075f,.095f,.96f),14);

            // Top status bar.
            UiBox(x,y,sw,38,new Color(.035f,.045f,.06f,.95f),14);
            var alignCard=menuCard.alignment;var alignState=stateStyle.alignment;var alignLabel=menuLabel.alignment;
            stateStyle.alignment=TextAnchor.MiddleLeft;
            UiLabel(Scaled(x+16,y+6,240,26),kr?"차량 센터 디스플레이":"Center Display",menuLabel,UiText);
            stateStyle.alignment=TextAnchor.MiddleRight;
            string vol=gameSettings!=null?Mathf.RoundToInt(gameSettings.RadioVolume*100)+"%":"";
            UiLabel(Scaled(x+sw-220,y+6,204,26),(kr?"볼륨 ":"Vol ")+vol+"  ·  "+PlayerText("Time."+TimeOfDay),stateStyle,UiMuted);

            // Main content area: left live map (on Nav tab) or now-playing card, right interactive controls.
            float bodyY=y+48,bodyH=sh-106;
            float leftW=290f,rightX=x+leftW+24f,rightW=sw-leftW-40f;
            UiBox(x+14,bodyY,leftW,bodyH,new Color(.035f,.045f,.06f,.9f),10);
            if(centerTab==0&&CityMap)
            {
                var me=MapPlace;var up=MapForward;float metres=MapMetres(Mathf.Abs(DrivingForwardSpeed))*.95f;
                PaintTown(x+18,bodyY+4,leftW-8,bodyH-8,new Vector2((float)me.X,(float)me.Z)+up*(bodyH*.18f*metres),up,metres,false);
            }
            else
            {
                menuCard.alignment=TextAnchor.MiddleCenter;stateStyle.alignment=TextAnchor.MiddleCenter;
                string head=centerTab==0?(kr?"내비게이션":"Navigation"):centerTab==1?(kr?"FM / 인터넷 라디오":"Radio"):(kr?"내 음악 플레이어":"Music Player");
                string info=centerTab==1?(radio!=null&&radio.On?RadioName:(kr?"꺼짐":"Off")):centerTab==2?(musicOn?(kr?"재생 중":"Playing"):(kr?"꺼짐":"Off")):(Guiding?Far(guide.Left):(kr?"목적지 없음":"No route"));
                UiLabel(Scaled(x+24,bodyY+64,leftW-20,30),head,menuCard,UiMark);
                UiLabel(Scaled(x+24,bodyY+104,leftW-20,28),info,menuLabel,UiText);
                // Volume bar.
                float v=gameSettings!=null?gameSettings.RadioVolume:.6f;
                UiBox(x+44,bodyY+162,leftW-60,8,new Color(1,1,1,.14f),4);
                UiBox(x+44,bodyY+162,(leftW-60)*v,8,UiMark,4);
            }

            // Right side interactive buttons.
            var acts=CenterScreenActions(centerTab);
            float btnH=38f,gap=8f,by=bodyY+4;
            menuLabel.alignment=TextAnchor.MiddleLeft;stateStyle.alignment=TextAnchor.MiddleRight;
            for(int i=0;i<acts.Length;i++)
            {
                bool sel=i==centerFocus;
                Rect r=Scaled(rightX,by,rightW,btnH);
                UiBox(rightX,by,rightW,btnH,sel?UiMark:new Color(.11f,.13f,.17f,.92f),9);
                if(!sel)UiOutline(rightX,by,rightW,btnH,new Color(1,1,1,.10f),9,1f);
                Color fg=sel?new Color(.05f,.06f,.08f,1):UiText;
                UiLabel(Scaled(rightX+14,by,rightW-86,btnH),acts[i].Title,menuLabel,fg);
                if(!string.IsNullOrEmpty(acts[i].State))
                    UiLabel(Scaled(rightX+rightW-76,by,64,btnH),acts[i].State,stateStyle,sel?fg:UiMuted);
                if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&r.Contains(Event.current.mousePosition))
                {centerFocus=i;acts[i].Run?.Invoke();Event.current.Use();}
                by+=btnH+gap;
            }

            // Bottom Tesla-style dock with 3 tabs.
            float dockY=y+sh-48;
            UiBox(x,dockY,sw,48,new Color(.035f,.045f,.06f,.96f),14);
            string[] tabs=kr?new[]{"내비게이션","라디오","음악"}:new[]{"Navigation","Radio","Music"};
            float tw=140f,tx=x+(sw-tw*3-16)*.5f;
            menuLabel.alignment=TextAnchor.MiddleCenter;
            for(int t=0;t<3;t++)
            {
                bool active=t==centerTab;
                Rect tr=Scaled(tx,dockY+7,tw,34);
                UiBox(tx,dockY+7,tw,34,active?UiMark:new Color(.10f,.12f,.16f,.9f),8);
                UiLabel(tr,tabs[t],menuLabel,active?new Color(.05f,.06f,.08f,1):UiText);
                if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&tr.Contains(Event.current.mousePosition))
                {centerTab=t;centerFocus=0;Event.current.Use();}
                tx+=tw+8;
            }
            menuCard.alignment=alignCard;stateStyle.alignment=alignState;menuLabel.alignment=alignLabel;
        }

        // ---- Procedural high-res segmented radial wheel textures ----

        private void EnsureRadialTextures()
        {
            if(radialWheelTex!=null)return;
            const int size=512;float half=size*.5f;
            radialWheelTex=new Texture2D(size,size,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            radialWedgeTex=new Texture2D(size,size,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            radialHubTex=new Texture2D(256,256,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};

            var wheelPx=new Color32[size*size];
            var wedgePx=new Color32[size*size];
            const float rOut=.97f,rIn=.40f,wedgeHalfDeg=28.8f;

            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float dx=(x+.5f-half)/half,dy=(y+.5f-half)/half;
                float r=Mathf.Sqrt(dx*dx+dy*dy);
                float ang=Mathf.Atan2(dx,dy)*Mathf.Rad2Deg;
                if(ang<0)ang+=360;

                float outer=Mathf.Clamp01((rOut-r)*110f);
                float inner=Mathf.Clamp01((r-rIn)*110f);
                float band=outer*inner;
                float mod=((ang+30f)%60f)-30f;
                float divGap=Mathf.Clamp01((Mathf.Abs(mod)-.95f)*2.2f);
                float rimOut=Mathf.Clamp01(1-Mathf.Abs(r-rOut)*140f);
                float rimIn=Mathf.Clamp01(1-Mathf.Abs(r-rIn)*140f);
                float grad=Mathf.Lerp(.09f,.045f,Mathf.Clamp01((r-rIn)/(rOut-rIn)));
                float wa=band*divGap*.82f+(rimOut+rimIn)*.22f*divGap;
                Color wc=Color.Lerp(new Color(grad,grad*1.12f,grad*1.38f,1),new Color(.75f,.82f,.95f,1),Mathf.Clamp01((rimOut+rimIn)*.55f));
                wheelPx[y*size+x]=new Color(wc.r,wc.g,wc.b,Mathf.Clamp01(wa));

                float dTop=Mathf.Abs(ang>180?ang-360:ang);
                float wedgeAng=Mathf.Clamp01((wedgeHalfDeg-dTop)*2.4f);
                float wBand=Mathf.Clamp01((rOut+.015f-r)*110f)*Mathf.Clamp01((r-(rIn-.01f))*110f);
                float wRim=Mathf.Clamp01(1-Mathf.Abs(r-(rOut+.005f))*90f);
                float wGlow=Mathf.Lerp(.82f,1f,Mathf.Clamp01((r-rIn)/(rOut-rIn)));
                Color hc=Color.Lerp(new Color(.96f,.72f,.06f,1),new Color(1f,.92f,.55f,1),wRim*.75f);
                float ha=wBand*wedgeAng*(.88f*wGlow);
                wedgePx[y*size+x]=new Color(hc.r,hc.g,hc.b,Mathf.Clamp01(ha));
            }
            radialWheelTex.SetPixels32(wheelPx);radialWheelTex.Apply(false,true);
            radialWedgeTex.SetPixels32(wedgePx);radialWedgeTex.Apply(false,true);

            var hubPx=new Color32[256*256];
            for(int y=0;y<256;y++)
            for(int x=0;x<256;x++)
            {
                float dx=(x+.5f-128f)/128f,dy=(y+.5f-128f)/128f;
                float r=Mathf.Sqrt(dx*dx+dy*dy);
                float disc=Mathf.Clamp01((.96f-r)*70f);
                float rim=Mathf.Clamp01(1-Mathf.Abs(r-.94f)*70f);
                Color c=Color.Lerp(new Color(.045f,.055f,.072f,1),new Color(.95f,.76f,.20f,1),rim*.55f);
                hubPx[y*256+x]=new Color(c.r,c.g,c.b,Mathf.Clamp01(disc*.90f+rim*.35f));
            }
            radialHubTex.SetPixels32(hubPx);radialHubTex.Apply(false,true);
        }

        private void DrawRadialMenu()
        {
            if(centerScreenOpen){DrawCenterScreen();return;}
            if(radialAnim<=.01f||menuCheck||menu==null||menu.Open)return;
            PrepareMenuStyles();EnsureRadialTextures();
            float ease=1-(1-radialAnim)*(1-radialAnim);
            float w=Screen.width/menuScale,h=Screen.height/menuScale;
            float cx=w*.5f,cy=h*.5f;
            float ringR=212f*(.88f+.12f*ease),hubR=82f*(.88f+.12f*ease),labelR=146f*(.88f+.12f*ease);

            var matrix=GUI.matrix;var color=GUI.color;var content=GUI.contentColor;
            try
            {
                GUI.color=new Color(1,1,1,ease);
                GUI.DrawTexture(Scaled(cx-ringR,cy-ringR,ringR*2,ringR*2),radialWheelTex);

                var items=RadioRadialItems();
                int count=items.Length;

                if(radialPick>=0&&radialPick<count)
                {
                    var saved=GUI.matrix;
                    Vector2 pivot=new Vector2(cx*menuScale,cy*menuScale);
                    GUIUtility.RotateAroundPivot(radialPick*(360f/count),pivot);
                    GUI.color=new Color(1,1,1,ease);
                    GUI.DrawTexture(Scaled(cx-ringR,cy-ringR,ringR*2,ringR*2),radialWedgeTex);
                    GUI.matrix=saved;
                }

                GUI.color=new Color(1,1,1,ease);
                GUI.DrawTexture(Scaled(cx-hubR,cy-hubR,hubR*2,hubR*2),radialHubTex);

                var alignCard=menuCard.alignment;var alignState=stateStyle.alignment;var alignLabel=menuLabel.alignment;
                menuCard.alignment=TextAnchor.MiddleCenter;stateStyle.alignment=TextAnchor.MiddleCenter;menuLabel.alignment=TextAnchor.MiddleCenter;

                string topTitle=PlayerKorean?"라디오 · 센터 화면":"Radio & Display";
                string midTitle=radialPick>=0&&radialPick<count?items[radialPick].Title:(PlayerKorean?"스틱으로 선택":"Aim with stick");
                string subState=radialPick>=0&&radialPick<count?items[radialPick].State:(PlayerKorean?"떼면 실행":"Release to pick");
                UiLabel(Scaled(cx-72,cy-36,144,18),topTitle,stateStyle,new Color(UiMark.r,UiMark.g,UiMark.b,ease));
                UiLabel(Scaled(cx-74,cy-14,148,28),midTitle,menuCard,new Color(UiText.r,UiText.g,UiText.b,ease));
                if(!string.IsNullOrEmpty(subState))
                    UiLabel(Scaled(cx-72,cy+15,144,18),subState,stateStyle,new Color(UiMuted.r,UiMuted.g,UiMuted.b,ease));

                for(int i=0;i<count;i++)
                {
                    float angle=(i*(360f/count)-90f)*Mathf.Deg2Rad;
                    float ix=cx+Mathf.Cos(angle)*labelR;
                    float iy=cy+Mathf.Sin(angle)*labelR;
                    bool picked=i==radialPick;
                    Color fg=picked?new Color(.05f,.06f,.08f,ease):new Color(UiText.r,UiText.g,UiText.b,ease);
                    Color sub=picked?new Color(.12f,.14f,.18f,ease*.9f):new Color(UiMuted.r,UiMuted.g,UiMuted.b,ease);
                    bool hasState=!string.IsNullOrEmpty(items[i].State);
                    UiLabel(Scaled(ix-54,iy-(hasState?18:10),108,22),items[i].Title,menuLabel,fg);
                    if(hasState)UiLabel(Scaled(ix-54,iy+3,108,17),items[i].State,stateStyle,sub);
                }

                string hint=PlayerKorean?"스틱 선택 후 ↑ 떼기  ·  B 취소":"Aim & release ↑  ·  B cancel";
                float hw=Mathf.Max(260,stateStyle.CalcSize(new GUIContent(hint)).x/menuScale+28);
                UiBox(cx-hw*.5f,cy+ringR+14,hw,28,new Color(.05f,.06f,.08f,.78f*ease),14);
                UiLabel(Scaled(cx-hw*.5f,cy+ringR+14,hw,28),hint,stateStyle,new Color(UiText.r,UiText.g,UiText.b,ease));

                menuCard.alignment=alignCard;stateStyle.alignment=alignState;menuLabel.alignment=alignLabel;
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.contentColor=content;}
        }
    }
}
#endif
