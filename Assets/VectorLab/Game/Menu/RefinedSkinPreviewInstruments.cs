#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // The instruments the player sees while driving. The development panel
    // with its test switches stays behind F3.
    public sealed partial class RefinedSkinPreview
    {
        private const int HintTicks=8*120;
        private bool showDevelopmentHud;
        // Test keys reset the car or change the physics, so a stray press must not reach them.
        private bool DevelopmentKeys=>menu==null||showDevelopmentHud;
        private bool PlayerInstruments=>spatialDrivingMode&&!showDevelopmentHud&&padDraft==null;
        private GUIStyle speedStyle,gearStyle,chipStyle;
        private readonly List<DrivingNotices.Notice> notices=new List<DrivingNotices.Notice>();
        private void CycleDevelopmentHud()
        {
            if(!spatialDrivingMode||showDevelopmentHud&&!showDrivingDiagnostics)showDrivingDiagnostics=!showDrivingDiagnostics;
            else{showDevelopmentHud=!showDevelopmentHud;showDrivingDiagnostics=false;}
        }
        private bool PlayerKorean=>menu!=null?menu.Korean:SystemKorean;
        private string PlayerText(string id)=>MenuText.Get(id,PlayerKorean);
        private void PrepareInstrumentStyles()
        {
            float before=menuScale;PrepareMenuStyles();
            if(speedStyle!=null&&before==menuScale)return;
            GUIStyle Sized(int size,TextAnchor anchor)=>new GUIStyle(menuTitle){fontSize=Mathf.Max(8,Mathf.RoundToInt(size*menuScale)),alignment=anchor};
            speedStyle=Sized(66,TextAnchor.MiddleRight);gearStyle=Sized(44,TextAnchor.MiddleCenter);chipStyle=Sized(14,TextAnchor.MiddleCenter);
        }
        private void DrawInstruments()
        {
            if(Event.current.type!=EventType.Repaint)return;
            var matrix=GUI.matrix;var color=GUI.color;var content=GUI.contentColor;
            try
            {
                GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;GUI.contentColor=Color.white;
                PrepareInstrumentStyles();
                float w=Screen.width/menuScale,h=Screen.height/menuScale;
                // Without the menu, as in the editor, nothing else says why the car stands.
                if(menu==null&&(failed||outsideTrack||!running)&&showDrivingHud)
                {
                    HudFill(Scaled(w*.5f-200,h*.4f,400,54),MenuShade);
                    HudLabel(Scaled(w*.5f-200,h*.4f,400,54),PlayerText(failed?"PauseFailed":outsideTrack?"PauseOutside":"Pause"),menuValue,HudWarning);
                }
                if(!showDrivingHud||solver==null||failed)return;
                DrawGauges(w-344,h-150);
                DrawNotices(w*.5f,28);
                if(completed<HintTicks)DrawHint(28,h-54);
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.contentColor=content;}
        }
        private void DrawGauges(float x,float y)
        {
            const float width=316,height=122;
            var v=solver.Momentum()/SprungMass;double speed=new Vector3(v.x,0,v.z).magnitude;
            var data=new RefinedDrivingHudData(speed,powertrain.EngineRpm,powertrain.Gear,0,0,0,steering,1);
            HudFill(Scaled(x,y,width,height),MenuShade);
            HudLabel(Scaled(x+8,y+4,146,72),ShownSpeed(speed,data.SpeedKmh).ToString(),speedStyle,Color.white);
            HudLabel(Scaled(x+162,y+40,60,26),SpeedUnit,menuSmall,MenuMuted);
            string gear=powertrain.ManualTransmission&&powertrain.Gear==0?"N":data.Gear;
            HudLabel(Scaled(x+214,y+4,62,72),gear,gearStyle,powertrain.Shifting?HudWarning:HudAccent);
            // Upright bars of the brake and the throttle.
            Pedal(x+280,y+14,lastBrake,HudDanger);Pedal(x+294,y+14,Mathf.Max(lastThrottle,lastReverse),HudAccent);
            const int parts=26;float part=(width-28)/parts;
            for(int i=0;i<parts;i++)
            {
                bool lit=(i+.5f)/parts<data.RpmFraction,high=i>=parts*.88f;
                HudFill(Scaled(x+14+i*part,y+82,part-2,9),lit?(high?HudDanger:HudAccent):high?new Color(.42f,.17f,.17f):HudTrack);
            }
            DrawLamps(x+14,y+97);
        }
        private void Pedal(float x,float y,float pressed,Color color)
        {
            const float height=54;float filled=height*Mathf.Clamp01(pressed);
            HudFill(Scaled(x,y,9,height),HudTrack);HudFill(Scaled(x,y+height-filled,9,filled),color);
        }
        private void DrawLamps(float x,float y)
        {
            if(spatialSession==null)return;
            var assists=new SpatialAssistHudData(spatialSession);
            void Chip(string text,float width,bool on,Color color)
            {
                HudLabel(Scaled(x,y,width,19),text,chipStyle,on?color:new Color(1,1,1,.22f));x+=width+4;
            }
            void Assist(string name,SpatialAssistHudData.Lamp lamp)=>
                Chip(name,38,lamp==SpatialAssistHudData.Lamp.Active||lamp==SpatialAssistHudData.Lamp.Fault,lamp==SpatialAssistHudData.Lamp.Fault?HudDanger:HudWarning);
            Assist("ABS",assists.Abs);Assist("TCS",assists.Tcs);Assist("ESC",assists.Esc);
            Chip(PlayerText("Lamp.Lights"),58,HeadlightsOn,HudAccent);
            Chip("P",18,spatialParkingBrake,HudDanger);
            if(spatialSession.DriftModeAvailable)Chip(PlayerText("Lamp.Drift"),62,spatialSession.DriftModeActive,HudWarning);
        }
        private void DrawNotices(float middle,float y)
        {
            DrivingNotices.Collect(spatialSession,spatialParkingBrake,Mathf.Max(lastThrottle,lastReverse),displayedShiftDecision,notices);
            foreach(var notice in notices)
            {
                var color=DrivingNotices.Serious(notice)?HudDanger:HudWarning;
                HudFill(Scaled(middle-190,y,380,34),MenuShade);HudFill(Scaled(middle-190,y,5,34),color);
                HudLabel(Scaled(middle-180,y,360,34),string.Format(PlayerText("Notice."+notice),MenuText.KeyLabel(gameSettings.Key(DriveKey.Starter),PlayerKorean)),menuValue,Color.white);
                y+=40;
            }
        }
        // The first seconds after a start or reset, with the player's own keys.
        private void DrawHint(float x,float y)
        {
            bool pad=menuPadUsed;
            string Name(DriveKey key,PadAction action)=>(pad?MenuText.PadButton(gameSettings.PadButton(action),PlayerKorean):MenuText.KeyLabel(gameSettings.Key(key),PlayerKorean))+"  "+PlayerText("Key."+key);
            string text=Name(DriveKey.Reset,PadAction.Reset)+"      "+Name(DriveKey.Camera,PadAction.Camera)+"      "+
                (pad?Name(DriveKey.Pause,PadAction.Pause):"Esc  "+PlayerText("Key.Pause"));
            if(powertrain.ManualTransmission&&!pad)text=PlayerText("GearHint")+"\n"+text;
            float height=powertrain.ManualTransmission&&!pad?52:30;
            HudFill(Scaled(x,y+30-height,560,height),MenuShade);HudLabel(Scaled(x+14,y+30-height,540,height),text,menuSmall,MenuMuted);
        }
    }
}
#endif
