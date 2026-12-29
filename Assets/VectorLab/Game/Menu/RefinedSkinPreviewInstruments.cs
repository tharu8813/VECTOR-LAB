#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // What the player sees while driving: the car's instrument cluster at the
    // foot of the screen, warnings, and short answers to pressed keys. The
    // development panel with its test switches stays behind F3.
    public sealed partial class RefinedSkinPreview
    {
        private const float ToastSeconds=1.8f;
        private bool showDevelopmentHud;
        // Test keys reset the car or change the physics, so a stray press must not reach them.
        private bool DevelopmentKeys=>menu==null||showDevelopmentHud;
        private bool PlayerInstruments=>spatialDrivingMode&&!showDevelopmentHud&&padDraft==null;
        private readonly List<DrivingNotices.Notice> notices=new List<DrivingNotices.Notice>();
        private Texture2D speedDial,revDial;
        private float dialSize,shownSpeed,shownRevs;
        private bool dialMph;
        private string toastText="";private UiIcon toastIcon;private float toastUntil;
        private (RefinedDrivingHandling.CameraMode Camera,CarControls.Beam Lights,bool Parking,bool Silent,SpatialDaytime.Time Time,bool Drift) told;
        private bool toldReady;
        private void CycleDevelopmentHud()
        {
            if(!spatialDrivingMode||showDevelopmentHud&&!showDrivingDiagnostics)showDrivingDiagnostics=!showDrivingDiagnostics;
            else{showDevelopmentHud=!showDevelopmentHud;showDrivingDiagnostics=false;}
        }
        private bool PlayerKorean=>menu!=null?menu.Korean:SystemKorean;
        private string PlayerText(string id)=>MenuText.Get(id,PlayerKorean);
        private void DrawInstruments()
        {
            if(Event.current.type!=EventType.Repaint)return;
            var matrix=GUI.matrix;var color=GUI.color;var content=GUI.contentColor;float keep=uiAlpha;
            try
            {
                GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;GUI.contentColor=Color.white;
                PrepareUiPictures();PrepareMenuStyles();
                float w=UiWidth,h=UiHeight;
                // Without the menu, as in the editor, nothing else says why the car stands.
                if(menu==null&&(failed||outsideTrack||!running)&&showDrivingHud)
                {
                    UiBox(w*.5f-200,h*.4f,400,54,UiPanel);
                    UiLabel(Scaled(w*.5f-200,h*.4f,400,54),PlayerText(failed?"PauseFailed":outsideTrack?"PauseOutside":"Pause"),menuValue,UiCaution);
                }
                if(solver==null||failed)return;
                NoteChanges();DrawFootFade();DrawMending();
                // The screens in the car do not fade with the display.
                uiAlpha=1;bool dashboard=DrawDashboard();uiAlpha=keep*(menu!=null?HudShare:1);float hud=menu==null?showDrivingHud?1:0:motion.To("hudOn",0,showDrivingHud?1:0,11);
                // The bag has the whole screen to itself.
                if(BagOpen){DrawBag(w,h);return;}
                // Nothing of the game lies over the view of the car's screen but what warns.
                if(LookingAtScreen){hud*=1-Mathf.Clamp01(touchNear*2);}
                if(!OnFoot)drivingAlerts.Step(spatialSession,spatialParkingBrake&&!handBrake.Pulled,Mathf.Max(lastThrottle,lastReverse),ShiftNoticeShown?displayedShiftDecision:RefinedDrivingPowertrain.ShiftDecision.None);
                if(LookingAtScreen&&(touchHeld||hud<.02f)){DrawAlerts(w*.5f,24);return;}
                DrawCaptions((CityMap||CircuitActive)&&showDrivingHud?28+MapWide+16:14,h-(gameSettings.Instruments==InstrumentStyle.Compact||!showDrivingHud||OnFoot?142:ClusterHeight+24));
                if(!showDrivingHud&&hud<.02f){if(!OnFoot&&(DrivingAlerts.Vital(drivingAlerts.Now)||Mathf.Max(lastThrottle,lastReverse)>.3f))DrawHelp(w*.5f,24);return;}
                uiAlpha*=hud;
                bool map=!InShop&&!phoneShoots&&(DrawSmallMap(h)||DrawCircuitMap(h));float left=map?28+MapWide+16:28;
                if(OnFoot&&phoneShoots){DrawPhoneOverlay(w,h);return;}if(OnFoot){DrawFoot(w,h,left);DrawJobHud(w,h);if(menu!=null)DrawGuideList(w,h,true);DrawPhoneOverlay(w,h);return;}
                bool compact=gameSettings.Instruments==InstrumentStyle.Compact;
                DrawStationMark(w,h);DrawDriveThru(w,h);DrawCalledMarks(w,h);DrawJobHud(w,h);
                if(!dashboard){if(compact)DrawCompact(w-40,h-32);else DrawCluster(w*.5f,h);}
                float under=DrawAlerts(w*.5f,24);DrawPractice(w*.5f,Mathf.Max(under,24));DrawLap(w*.5f,Mathf.Max(under,24));
                DrawAutopilot(w*.5f,h-(compact||dashboard?64:ClusterHeight+56));DrawToast(w*.5f,h-(compact?92:ClusterHeight+52)-(Piloted?compact||dashboard?14:52:0));
                DrawDamage(left,h-120);
                if(menu!=null)DrawGuideList(w,h,false);
                DrawPhoneOverlay(w,h);
            }
            finally{uiAlpha=keep;GUI.matrix=matrix;GUI.color=color;GUI.contentColor=content;}
        }

        // ---- Cluster ----

        private const float ClusterHeight=164,DialRadius=72,Sweep=125,MaxRevs=8000;
        private float DialMost=>gameSettings.Mph?160:260;
        // Faces with their marks are painted once for a window size; only numbers and needles are drawn each frame.
        private void PrepareDials()
        {
            float size=Mathf.Ceil(DialRadius*2*menuScale);
            if(speedDial!=null&&size==dialSize&&dialMph==gameSettings.Mph)return;
            if(speedDial!=null)Destroy(speedDial);if(revDial!=null)Destroy(revDial);if(uiNeedle!=null)Destroy(uiNeedle);
            dialSize=size;dialMph=gameSettings.Mph;
            speedDial=PaintDial((int)size,gameSettings.Mph?32:26,2,2);revDial=PaintDial((int)size,32,4,(float)(RefinedDrivingPowertrain.RedlineRpm/MaxRevs));
            const int length=128,wide=16;
            uiNeedle=new Texture2D(wide,length,TextureFormat.RGBA32,false){name="Needle",wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[wide*length];
            for(int y=0;y<length;y++)for(int x=0;x<wide;x++)
            {
                // Slim towards the tip, which is at the top.
                float half=Mathf.Lerp(5.5f,2f,y/(length-1f));
                pixels[y*wide+x]=new Color(1,1,1,Mathf.Clamp01(half-Mathf.Abs(x-7.5f)+.5f)*Mathf.Clamp01(length-1-y));
            }
            uiNeedle.SetPixels(pixels);uiNeedle.Apply();
        }
        private static Texture2D PaintDial(int size,int marks,int major,float red)
        {
            var dial=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Dial",wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[size*size];float r=size*.5f,unit=r/DialRadius;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float dx=x+.5f-r,dy=y+.5f-r,d=Mathf.Sqrt(dx*dx+dy*dy);
                float cover=Mathf.Clamp01(r-d);
                if(cover<=0){pixels[y*size+x]=Color.clear;continue;}
                // Metal ring, then a face a little lighter at the top.
                float rim=Mathf.Clamp01(d-(r-3.2f*unit)+.5f),top=dy/r*.5f+.5f;
                var color=Color.Lerp(Color.Lerp(new Color(.035f,.042f,.055f),new Color(.095f,.11f,.135f),top*top),Color.Lerp(new Color(.2f,.21f,.23f),new Color(.74f,.76f,.79f),top),rim);
                float angle=Mathf.Atan2(dx,dy)*Mathf.Rad2Deg,at=(angle+Sweep)/(2*Sweep);
                if(rim<=0&&at>-.03f&&at<1.03f)
                {
                    int mark=Mathf.Clamp(Mathf.RoundToInt(at*marks),0,marks);bool big=mark%major==0;
                    float off=Mathf.Abs(at-(float)mark/marks)*2*Sweep*Mathf.Deg2Rad*d,outer=r-6*unit,inner=outer-(big?9:5)*unit;
                    float line=Mathf.Clamp01((big?1.1f:.6f)*unit-off+.5f)*Mathf.Clamp01(outer-d+.5f)*Mathf.Clamp01(d-inner+.5f);
                    bool high=(float)mark/marks>=red-1e-3f;
                    // A band along the edge where the engine must not go.
                    float band=at>=red&&at<=1?Mathf.Clamp01(outer-d+.5f)*Mathf.Clamp01(d-(outer-3*unit)+.5f):0;
                    color=Color.Lerp(color,new Color(.9f,.22f,.18f),band);
                    color=Color.Lerp(color,high?new Color(1,.33f,.27f):big?new Color(.95f,.94f,.92f):new Color(.62f,.65f,.69f),line);
                }
                color.a=cover;pixels[y*size+x]=color;
            }
            dial.SetPixels(pixels);dial.Apply(false,true);return dial;
        }
        private void DrawDial(Texture2D face,float cx,float cy,float value,float most,float step,float shown,Color? red)
        {
            GUI.DrawTexture(Scaled(cx-DialRadius,cy-DialRadius,DialRadius*2,DialRadius*2),face);
            for(float n=0;n<=most+.01f;n+=step)
            {
                float a=(n/most*2-1)*Sweep*Mathf.Deg2Rad,r=DialRadius-25;
                UiLabel(Scaled(cx+Mathf.Sin(a)*r-20,cy-Mathf.Cos(a)*r-9,40,18),((int)n).ToString(),dialStyle,red.HasValue&&n>=6.5f?red.Value:UiText);
            }
            var matrix=GUI.matrix;var pivot=new Vector2(cx,cy)*menuScale;
            GUIUtility.RotateAroundPivot((Mathf.Clamp01(shown/most)*2-1)*Sweep,pivot);
            var old=GUI.color;GUI.color=DialMark;
            GUI.DrawTexture(new Rect(pivot.x-2.6f*menuScale,pivot.y-(DialRadius-11)*menuScale,5.2f*menuScale,(DialRadius-1)*menuScale),uiNeedle);
            GUI.color=old;GUI.matrix=matrix;
            UiBox(cx-9,cy-9,18,18,new Color(.16f,.17f,.2f),9);UiBox(cx-5,cy-5,10,10,new Color(.05f,.06f,.07f),5);
        }
        private void DrawCluster(float middle,float bottom)
        {
            PrepareDials();
            const float width=560;float left=middle-width*.5f,top=bottom-ClusterHeight,cy=top+12+DialRadius;
            var v=solver.Momentum()/SprungMass;double speed=new Vector3(v.x,0,v.z).magnitude;
            var data=new RefinedDrivingHudData(speed,powertrain.EngineRpm,powertrain.Gear,0,0,0,steering,1);
            int digits=ShownSpeed(speed,data.SpeedKmh);
            float exact=(float)speed*(gameSettings.Mph?2.2369363f:3.6f),blend=1-Mathf.Exp(-14*Time.unscaledDeltaTime);
            shownSpeed=Mathf.Lerp(shownSpeed,exact,blend);shownRevs=Mathf.Lerp(shownRevs,(float)powertrain.EngineRpm,blend);
            // The hood around both dials.
            UiBox(left,top,width,ClusterHeight+30,new Color(.05f,.06f,.075f,.94f),40);UiOutline(left,top,width,ClusterHeight+30,new Color(1,1,1,.12f),40);
            DrawDial(revDial,left+14+DialRadius,cy,0,8,1,shownRevs/1000,UiSerious);
            DrawDial(speedDial,left+width-14-DialRadius,cy,0,DialMost,gameSettings.Mph?20:40,shownSpeed,null);
            UiLabel(Scaled(left+14+DialRadius-50,cy+26,100,18),"×1000 rpm",unitStyle,UiMuted);
            UiLabel(Scaled(left+width-14-DialRadius-50,cy+26,100,18),SpeedUnit,unitStyle,UiMuted);
            // Display between the dials: speed in figures, gear, pedals and temperature.
            UiLabel(Scaled(middle-60,top+28,120,48),digits.ToString(),speedStyle,UiText);
            UiLabel(Scaled(middle-60,top+70,120,16),SpeedUnit,unitStyle,UiMuted);
            string gear=powertrain.ManualTransmission&&powertrain.Gear==0?"N":data.Gear;
            if(powertrain.Lever.HasValue)DrawLever(middle,top+88);
            else UiLabel(Scaled(middle-24,top+88,48,34),gear,gearStyle,powertrain.Shifting?UiCaution:DialMark);
            Pedal(middle-62,top+92,lastBrake,UiSerious);Pedal(middle+54,top+92,Mathf.Max(lastThrottle,lastReverse),UiGood);
            DrawTemperature(middle-66,top+130,62);DrawFuelGauge(middle+6,top+130,62);
            DrawLamps(middle,top+8);
        }
        // The same instruments on the dashboard of the car, for the driver's seat.
        private RenderTexture clusterPicture,middlePicture;
        private float tripMetres,tripSeconds;
        private RenderTexture Sized(RenderTexture picture,string name,float w,float h,bool mipmap=true)
        {
            int x=Mathf.RoundToInt(w*menuScale),y=Mathf.RoundToInt(h*menuScale);
            if(picture!=null&&picture.width==x&&picture.height==y)return picture;
            if(picture!=null)Destroy(picture);
            return new RenderTexture(x,y,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name=name,useMipMap=mipmap,autoGenerateMips=mipmap,filterMode=mipmap?FilterMode.Trilinear:FilterMode.Bilinear,anisoLevel=mipmap?8:1};
        }
        private static void Onto(RenderTexture picture,System.Action draw)
        {
            var old=RenderTexture.active;RenderTexture.active=picture;GL.PushMatrix();
            try{GL.LoadPixelMatrix(0,picture.width,picture.height,0);GL.Clear(true,true,new Color(.012f,.014f,.018f));draw();}
            finally{GL.PopMatrix();RenderTexture.active=old;}
        }
        private bool DrawDashboard()
        {
            if(!InDriverSeat||!carView.HasCluster)return false;
            const float width=600,height=ClusterHeight;clusterPicture=Sized(clusterPicture,"Dashboard",width,height);Onto(clusterPicture,()=>DrawCluster(width*.5f,height));
            // The page of that car while it is only looked at; what can be touched is finer, for eyes that are near.
            bool own=!touchHeld&&!tv.Speaking&&!carView.Style.Original;var size=own?ScreenSize:TouchSize;float keep=menuScale;if(!own)menuScale=keep*(touchHeld?1.45f:1);
            try{middlePicture=Sized(middlePicture,"Middle display",size.x,size.y);Onto(middlePicture,()=>{if(!DrawTouch(size.x,size.y))DrawCarScreen(size.x,size.y);});}
            finally{menuScale=keep;}
            return true;
        }
        private void DrawTrip(float width,float height)
        {
            if(radio.Speaking)DrawRadio(width);else UiLabel(Scaled(20,10,200,26),PlayerText("Trip"),menuLabel,UiMark);
            if(!radio.Speaking&&DefrosterState>0)UiLabel(Scaled(width-300,10,280,26),PlayerText("Key.Defroster")+"  "+PlayerText("Defroster."+DefrosterNames[DefrosterState]),menuRight,controls.Ignition?UiCaution:UiFaint);
UiBox(20,40,width-40,1.5f,UiLine,1);
            float unit=gameSettings.Mph?1609.344f:1000,mean=tripSeconds>1?tripMetres/tripSeconds*3600/unit:0;int seconds=(int)tripSeconds;
            void Line(int row,string name,string value)
            {float y=50+row*40;UiLabel(Scaled(20,y,190,32),PlayerText(name),menuLabel,UiMuted);UiLabel(Scaled(width-190,y,170,32),value,menuRight,UiText);}
            Line(0,"Trip.Distance",(tripMetres/unit).ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+(gameSettings.Mph?" mi":" km"));
            Line(1,"Trip.Time",(seconds/60)+":"+(seconds%60).ToString("00"));
            Line(2,"Trip.Mean",Mathf.RoundToInt(mean)+" "+SpeedUnit);
        }
        // P R N D with the place of the lever, and the gear that is in, marked M when held by hand.
        private void DrawLever(float middle,float y)
        {
            var lever=powertrain.Lever.Value;
            for(int i=0;i<4;i++)
            {
                bool here=(int)lever==i;float x=middle-48+i*24;
                if(here)UiBox(x+1,y+1,22,20,DialMark,4);
                UiLabel(Scaled(x,y,24,21),"PRND".Substring(i,1),menuValue,here?UiInk:UiMuted);
            }
            if(lever==RefinedDrivingPowertrain.GearLever.Drive)
                UiLabel(Scaled(middle-30,y+21,60,18),(powertrain.Holding?"M":"D")+powertrain.Gear,unitStyle,powertrain.Shifting?UiCaution:powertrain.Holding?UiMark:UiText);
        }
        private void Pedal(float x,float y,float pressed,Color color)
        {
            const float height=30;float filled=height*Mathf.Clamp01(pressed);
            UiBox(x,y,8,height,UiLine,2);if(filled>.5f)UiBox(x,y+height-filled,8,filled,color,2);
        }
        private void DrawTemperature(float x,float y,float width)
        {
            if(spatialSession==null)return;
            var heat=new SpatialPowertrainHudData(spatialSession);
            if(!heat.ThermalEnabled)return;
            float at=Mathf.Clamp01((float)(heat.EngineC-20)/(float)(SpatialPowertrainThermal.EngineFadeStartC-20)*.85f);
            bool hot=heat.Has(SpatialPowertrainHudData.Warning.EngineHot);
            UiPicture(UiIcon.Heat,x-2,y-4,15,hot?UiSerious:UiMuted);
            UiBox(x+18,y+2,width-18,4,UiLine,2);UiBox(x+18+(width-18)*.85f,y+2,(width-18)*.15f,4,new Color(1,.33f,.27f,.5f),2);
            UiBox(x+16+(width-18)*at,y-1,4,10,hot?UiSerious:UiText,2);
        }
        // Every lamp keeps its place and is dark while there is nothing to say, as in a car.
        // Beside the road only those that have something to say are shown.
        private void DrawLamps(float middle,float y,bool litOnly=false)
        {
            float dark=litOnly?0:.1f;
            if(spatialSession==null)return;
            var assists=new SpatialAssistHudData(spatialSession);var power=new SpatialPowertrainHudData(spatialSession);
            const float size=17,pitch=20;bool drift=spatialSession.Rig.ExperimentalDriftMode||spatialSession.DriftModeActive;
            float x=middle-(drift?8:7)*pitch*.5f+1.5f;var green=new Color(.25f,.88f,.42f);
            UiPicture(UiIcon.SignalLeft,middle-112,y-1,20,controls.LeftLit?green:new Color(1,1,1,dark));UiPicture(UiIcon.SignalRight,middle+92,y-1,20,controls.RightLit?green:new Color(1,1,1,dark));
            void Lamp(UiIcon icon,bool on,Color color){UiPicture(icon,x,y,size,on?color:new Color(1,1,1,dark));x+=pitch;}
            void Assist(UiIcon icon,SpatialAssistHudData.Lamp lamp)=>
                Lamp(icon,lamp==SpatialAssistHudData.Lamp.Active||lamp==SpatialAssistHudData.Lamp.Fault,lamp==SpatialAssistHudData.Lamp.Fault?UiSerious:UiCaution);
            if(controls.Shining==CarControls.Beam.High)Lamp(UiIcon.HighBeam,true,new Color(.35f,.6f,1));else Lamp(UiIcon.Lights,HeadlightsOn,green);
            Lamp(UiIcon.Wipers,controls.Wiping!=CarControls.Wipers.Off&&controls.Ignition,green);Lamp(UiIcon.Parking,spatialParkingBrake||assists.BrakeFailed,UiSerious);
            Assist(UiIcon.Abs,assists.Abs);Assist(UiIcon.Traction,assists.Tcs);Assist(UiIcon.Stability,assists.Esc);
            Lamp(UiIcon.Engine,power.Has(SpatialPowertrainHudData.Warning.EngineFailed|SpatialPowertrainHudData.Warning.Structure|SpatialPowertrainHudData.Warning.EngineHot|SpatialPowertrainHudData.Warning.DryCoolant),
                power.Critical?UiSerious:UiCaution);
            if(drift)Lamp(UiIcon.Drift,spatialSession.DriftModeActive,UiCaution);
        }

        // ---- Around it ----

        private string NoticeText(DrivingNotices.Notice notice)=>string.Format(PlayerText("Notice."+notice),MenuText.KeyLabel(gameSettings.Key(DriveKey.Starter),PlayerKorean),MenuText.KeyLabel(gameSettings.Key(DriveKey.LeverOn),PlayerKorean));
        private static UiIcon NoticeIcon(DrivingNotices.Notice notice)
        {
            switch(notice)
            {
                case DrivingNotices.Notice.EngineFailed:case DrivingNotices.Notice.EngineSmoking:case DrivingNotices.Notice.Stalled:case DrivingNotices.Notice.TransferFailed:return UiIcon.Engine;
                case DrivingNotices.Notice.BrakesFailed:case DrivingNotices.Notice.BrakesWeak:return UiIcon.Brakes;
                case DrivingNotices.Notice.ParkingBrake:return UiIcon.Parking;
                case DrivingNotices.Notice.EngineOff:return UiIcon.Ignition;
                case DrivingNotices.Notice.LeverFree:return UiIcon.Lever;
                case DrivingNotices.Notice.WheelLost:case DrivingNotices.Notice.SuspensionBroken:return UiIcon.Wheel;
                case DrivingNotices.Notice.CoolantEmpty:case DrivingNotices.Notice.EngineBurning:case DrivingNotices.Notice.EngineSteaming:case DrivingNotices.Notice.EngineHot:case DrivingNotices.Notice.ClutchHot:case DrivingNotices.Notice.CoolantLeak:return UiIcon.Heat;
                default:return UiIcon.Warning;
            }
        }
        // A key that changes something without a trace on the screen gets a short answer.
        private void NoteChanges()
        {
            var now=(cameraMode,controls.Lamps,spatialParkingBrake:spatialParkingBrake&&!handBrake.Pulled,soundMuted,TimeOfDay,spatialSession!=null&&spatialSession.DriftModeActive);
            if(!toldReady||completed<2){told=now;toldReady=true;return;}
            void Say(UiIcon icon,string text)=>Toast(icon,text);
            if(now.cameraMode!=told.Camera)Say(UiIcon.Camera,PlayerText("Camera."+now.cameraMode));
            else if(now.Lamps!=told.Lights)Say(now.Lamps==CarControls.Beam.High?UiIcon.HighBeam:UiIcon.Lights,PlayerText("Key.Lights")+"  "+PlayerText("Beam."+now.Lamps)+Unpowered);
            else if(now.spatialParkingBrake!=told.Parking)Say(UiIcon.Parking,PlayerText("Key.ParkingBrake")+"  "+PlayerText(now.spatialParkingBrake?"On":"Off"));
            else if(now.soundMuted!=told.Silent)Say(now.soundMuted?UiIcon.Silent:UiIcon.Sound,PlayerText("Sound")+"  "+PlayerText(now.soundMuted?"Off":"On"));
            else if(now.TimeOfDay!=told.Time)Say(UiIcon.Sun,PlayerText("Time."+now.TimeOfDay));
            else if(now.Item6!=told.Drift)Say(UiIcon.Drift,PlayerText("Key.Drift")+"  "+PlayerText(now.Item6?"On":"Off"));
            told=now;
        }
        private void DrawToast(float middle,float y)
        {
            float left=toastUntil-Time.unscaledTime;
            if(left<=0||toastText=="")return;
            // An open wheel has the lower half; the answer to it comes above it.
            if(wheelSeen>.01f)y=UiHeight*.5f-292;
            // Up into its place, and away again.
            float came=motion.Still?1:UiMotion.Out((ToastSeconds-left)/.28f),alpha=came*Mathf.Clamp01(left*4),width=menuLabel.CalcSize(new GUIContent(toastText)).x/menuScale+58,x=middle-width*.5f;if(!Calm)y+=10*(1-came);
            var panel=UiPanel;panel.a*=alpha;UiBox(x,y,width,36,panel);
            UiPicture(toastIcon,x+14,y+8,20,new Color(UiMark.r,UiMark.g,UiMark.b,alpha));
            UiLabel(Scaled(x+42,y,width-46,35),toastText,menuLabel,new Color(UiText.r,UiText.g,UiText.b,alpha));
        }
        // The car from above, once something is broken: lost wheels and a failed engine in red.
        private void DrawDamage(float x,float y)
        {
            if(spatialSession==null)return;
            var rig=spatialSession.Rig;var power=new SpatialPowertrainHudData(spatialSession);
            bool engine=power.Has(SpatialPowertrainHudData.Warning.EngineFailed),worn=power.Has(SpatialPowertrainHudData.Warning.Structure|SpatialPowertrainHudData.Warning.Leak);
            if(rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0&&!engine&&!worn)return;
            float w=46,h=96;
            UiBox(x-14,y-10,w+28,h+20,UiPanel,10);UiOutline(x+7,y,w-14,h,UiMuted,10,2);
            UiBox(x+13,y+6,w-26,20,engine?UiSerious:worn?UiCaution:UiFaint,4);UiBox(x+13,y+34,w-26,34,UiLine,4);
            for(int i=0;i<4;i++)
            {
                var corner=(RefinedSuspensionSupport.Corner)i;
                bool front=corner==RefinedSuspensionSupport.Corner.FrontLeft||corner==RefinedSuspensionSupport.Corner.FrontRight,
                    left=corner==RefinedSuspensionSupport.Corner.FrontLeft||corner==RefinedSuspensionSupport.Corner.RearLeft,lost=rig.IsWheelDetached(corner);
                float wx=left?x-2:x+w-8,wy=front?y+13:y+h-31;
                if(lost)UiOutline(wx,wy,10,20,UiSerious,3,2);else UiBox(wx,wy,10,20,UiText,3);
            }
        }
    }
}
#endif
