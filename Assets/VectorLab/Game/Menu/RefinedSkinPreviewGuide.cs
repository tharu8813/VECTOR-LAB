#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Figures at the lower right, what happened to the car and what to do about it, times
    // on the drift courses, and the keys before the first metre.
    public sealed partial class RefinedSkinPreview
    {
        private readonly DrivingAlerts drivingAlerts=new DrivingAlerts();
        private readonly DriftPractice driftPractice=new DriftPractice();
        // Has moved off since the car was built.
        private bool departed;

        // ---- Figures at the lower right ----

        // The same place in every view. Right and bottom are its edges.
        private void DrawCompact(float right,float bottom)
        {
            const float width=300,height=134;float left=right-width,top=bottom-height;
            var v=solver.Momentum()/SprungMass;double speed=new Vector3(v.x,0,v.z).magnitude;
            var data=new RefinedDrivingHudData(speed,powertrain.EngineRpm,powertrain.Gear,0,0,0,steering,1);
            shownRevs=Mathf.Lerp(shownRevs,(float)powertrain.EngineRpm,1-Mathf.Exp(-14*Time.unscaledDeltaTime));
            if(speed>2)departed=true;
            UiBox(left,top,width,height,new Color(.05f,.06f,.075f,.72f),14);
            DrawLamps(left+width*.5f,top+9);
            // Gear with its state in words where the figure alone does not say it.
            bool off=!controls.EngineOn||spatialSession!=null&&spatialSession.ExperimentalIgnition&&!spatialSession.Rig.PhysicalEngineRunning,shifting=powertrain.Shifting&&powertrain.Gear!=0;
            var lever=powertrain.Lever;bool park=lever==RefinedDrivingPowertrain.GearLever.Park,neutral=lever.HasValue?lever==RefinedDrivingPowertrain.GearLever.Neutral:powertrain.ManualTransmission&&powertrain.Gear==0,reverse=powertrain.Gear<0;
            string gear=park?"P":neutral?"N":reverse?"R":lever.HasValue&&!powertrain.Holding?"D"+Mathf.Max(1,powertrain.Gear):powertrain.Holding?"M"+powertrain.Gear:data.Gear;
            string state=off?"Gear.Off":shifting?"Gear.Shifting":park?"Gear.Park":neutral?"Gear.Neutral":reverse?"Gear.Reverse":null;
            UiOutline(left+18,top+40,58,44,off?UiSerious:shifting?UiCaution:UiMuted,8,1.5f);
            UiLabel(Scaled(left+18,top+40,58,43),gear,gearStyle,shifting?UiCaution:off?UiMuted:UiMark);
            if(state!=null)UiLabel(Scaled(left+2,top+86,90,18),PlayerText(state),stateStyle,off?UiSerious:UiText);
            UiLabel(Scaled(left+90,top+28,width-90-62,72),ShownSpeed(speed,data.SpeedKmh).ToString(),bigStyle,UiText);
            UiLabel(Scaled(right-56,top+70,44,18),SpeedUnit,unitStyle,UiMuted);
            DrawFuelGauge(left+124,top+96,92);
            // Revolutions as a thin line with its red end.
            float x=left+18,y=top+112,long_=width-36,red=(float)(RefinedDrivingPowertrain.RedlineRpm/MaxRevs),at=Mathf.Clamp01(shownRevs/MaxRevs);
            UiBox(x,y,long_,6,new Color(1,1,1,.14f),3);UiBox(x+long_*red,y,long_*(1-red),6,new Color(1,.33f,.27f,.45f),3);
            if(at>.01f)UiBox(x,y,Mathf.Max(6,long_*at),6,at>=red?UiSerious:UiText,3);
            for(int i=1;i<8;i++)UiBox(x+long_*i/8f-.5f,y-4,1,3,UiMuted,0);
        }

        // ---- What happened, and what to do ----

        private DrivingAlerts.Help helpFor=DrivingAlerts.Help.None;private bool helpKorean,helpPad;private string helpText="";
        private string HelpText(DrivingAlerts.Help help)
        {
            // Put together only when it changes.
            if(help==helpFor&&helpKorean==PlayerKorean&&helpPad==menuPadUsed)return helpText;
            helpFor=help;helpKorean=PlayerKorean;helpPad=menuPadUsed;
            string Key(DriveKey key)=>MenuText.KeyLabel(gameSettings.Key(key),PlayerKorean);string Pad(int button)=>MenuText.PadButton(button,PlayerKorean);
            return helpText=string.Format(PlayerText("Help."+help),helpPad?Pad(padProfile.StarterButton):Key(DriveKey.Starter),Key(DriveKey.LeverOn),Key(DriveKey.LeverBack),
                helpPad?Pad(gameSettings.PadButton(PadAction.Pause))+" →":Key(DriveKey.Reset),helpPad?Pad(gameSettings.PadButton(PadAction.ParkingBrake)):Key(DriveKey.ParkingBrake));
        }
        private float Banner(float middle,float y,UiIcon icon,string text,Color color)
        {
            float width=Mathf.Max(260,menuLabel.CalcSize(new GUIContent(text)).x/menuScale+66);
            UiBox(middle-width*.5f,y,width,38,UiPanel,8);UiPicture(icon,middle-width*.5f+12,y+8,22,color);
            UiLabel(Scaled(middle-width*.5f+44,y,width-56,37),text,menuLabel,UiText);return y+44;
        }
        private float DrawHelp(float middle,float y)
        {
            var help=drivingAlerts.Now;if(help==DrivingAlerts.Help.None)return y;
            var icon=help==DrivingAlerts.Help.ParkingBrake?UiIcon.Parking:help==DrivingAlerts.Help.LeverFree||help==DrivingAlerts.Help.LeverFirst?UiIcon.Lever:
                help==DrivingAlerts.Help.HoldStarter||help==DrivingAlerts.Help.BrakeAndStart||help==DrivingAlerts.Help.NeutralAndStart||help==DrivingAlerts.Help.StartEngine?UiIcon.Ignition:UiIcon.Warning;
            return Banner(middle,y,icon,HelpText(help),DrivingAlerts.Vital(help)?UiSerious:UiCaution);
        }
        private float DrawAlerts(float middle,float y)
        {
            foreach(var item in drivingAlerts.Shown)
                y=Banner(middle,y,NoticeIcon(item.Notice),item.Notice==DrivingNotices.Notice.WheelLost?PlayerText(DrivingAlerts.WheelText(item.Wheels)):NoticeText(item.Notice),DrivingNotices.Serious(item.Notice)?UiSerious:UiCaution);
            return DrawHelp(middle,y);
        }

        // ---- Drift courses ----

        private DriftPractice.Missing PracticeLacks()=>DriftPractice.Lacks(spatialDriftLab,SpatialFlatRoad||spatialSession?.Road?.Shape==RefinedSpatialRoad.Profile.Flat,spatialTireMode!=0,spatialDifferential,spatialTcs,
            new SpatialAssistSettings(spatialTireMode!=0,spatialAbs,spatialAssistOptions).Has(SpatialAssistOptions.Esc),!MapActive);
        private static string Seconds(double time)=>time.ToString("F1",System.Globalization.CultureInfo.InvariantCulture);
        private string Timed(string id,double time)=>string.Format(PlayerText(id),Seconds(time));
        private void DrawPractice(float middle,float y)
        {
            if(MapActive||spatialDriftCourse==RefinedDrivingTrack.DriftCourse.None||spatialSession==null)return;
            if(driftMetrics==null)
            {
                string all="";foreach(DriftPractice.Missing one in Enum.GetValues(typeof(DriftPractice.Missing)))
                    if(one!=DriftPractice.Missing.None&&(PracticeLacks()&one)!=0)all+=(all==""?"  ":", ")+PlayerText("Lack."+one);
                if(all!="")Banner(middle,y,UiIcon.Drift,PlayerText("Drift.Lacks")+all,UiCaution);return;
            }
            bool drift=spatialSession.DriftModeActive;double best=driftPractice.Best(track.Course,drift),now=driftPractice.Current;const float width=330;
            UiBox(middle-width*.5f,y,width,72,UiPanel,10);
            bool sliding=now>=.3,result=!sliding&&driftPractice.ShowsResult;
            string big=sliding?Timed("Drift.Now",now):result?Timed(driftPractice.Record?"Drift.Record":"Drift.Result",driftPractice.Last):PlayerText("Course."+track.Course);
            var align=menuCard.alignment;menuCard.alignment=TextAnchor.MiddleCenter;
            UiLabel(Scaled(middle-width*.5f,y+8,width,32),big,menuCard,sliding||result&&driftPractice.Record?UiMark:UiText);menuCard.alignment=align;
            UiLabel(Scaled(middle-width*.5f,y+42,width,22),PlayerText(drift?"Drift.On":"Drift.Normal")+"   ·   "+(best>0?Timed("Drift.Best",best):PlayerText("Drift.None"))+
                (driftPractice.Total>0?"   ·   "+Timed("Drift.Total",driftPractice.Total):""),stateStyle,UiMuted);
        }

        // ---- Contextual controls guide ----

        // Compact, situation-aware key guide at the lower left: adapts to keyboard/gamepad,
        // on-foot vs driving, stopped vs moving, rain, night, and driver-seat view.
        private void DrawHint(float x,float y)
        {
            if(radialOpen||InShop||menuCheck)return;
            if(Mathf.Abs(DrivingForwardSpeed)>2)departed=true;
            bool pad=menuPadUsed,kr=PlayerKorean;
            string Key(DriveKey key)=>MenuText.KeyLabel(gameSettings.Key(key),kr);
            string Pad(PadAction act)=>MenuText.PadButton(gameSettings.PadButton(act),kr);
            string RadialBadge()=>kr?"↑ 원형메뉴":"D-Up Wheel";
            string RadialLabel()=>kr?"단축 메뉴":"Quick menu";

            var items=new System.Collections.Generic.List<(string Key,string Label)>(5);
            if(OnFoot)
            {
                if(pad)
                {
                    items.Add((kr?"L스틱":"L-Stick",kr?"이동":"Move"));
                    items.Add((Pad(PadAction.Foot),kr?"탑승 / 내리기":"Board"));
                    items.Add((RadialBadge(),kr?"가방 · 지도":"Bag · Map"));
                    items.Add((Pad(PadAction.Camera),PlayerText("Key.Camera")));
                }
                else
                {
                    items.Add((Key(DriveKey.Forward)+Key(DriveKey.Left)+Key(DriveKey.Reverse)+Key(DriveKey.Right),kr?"이동":"Move"));
                    items.Add(("Shift",kr?"달리기":"Run"));
                    items.Add((Key(DriveKey.Foot),kr?"상호작용 / 탑승":"Use / Board"));
                    items.Add(("B",PlayerText("Radial.Bag")));
                    items.Add((Key(DriveKey.Navigation),kr?"지도":"Map"));
                }
            }
            else if(Mathf.Abs(DrivingForwardSpeed)<1.5f)
            {
                if(!controls.EngineOn)
                {
                    if(pad)
                    {
                        items.Add((MenuText.PadButton(padProfile.StarterButton,kr),PlayerText("Key.Starter")));
                        items.Add((Pad(PadAction.Foot),kr?"하차":"Exit"));
                        items.Add((RadialBadge(),RadialLabel()));
                        items.Add((Pad(PadAction.Camera),PlayerText("Key.Camera")));
                    }
                    else
                    {
                        items.Add((Key(DriveKey.Starter),PlayerText("Key.Starter")));
                        items.Add((Key(DriveKey.Power),kr?"전원":"Power"));
                        items.Add((Key(DriveKey.Foot),kr?"하차":"Exit"));
                        items.Add((Key(DriveKey.Camera),PlayerText("Key.Camera")));
                    }
                }
                else if(pad)
                {
                    items.Add((MenuText.PadAxis(GameSettings.AxisOf(padProfile,1),kr),PlayerText("Axis.1")));
                    items.Add((MenuText.PadAxis(GameSettings.AxisOf(padProfile,2),kr),PlayerText(powertrain.ManualTransmission?"Axis.2":"BrakeBack")));
                    items.Add((Pad(PadAction.ParkingBrake),PlayerText("Key.ParkingBrake")));
                    items.Add((RadialBadge(),RadialLabel()));
                    items.Add((Pad(PadAction.Foot),kr?"하차":"Exit"));
                }
                else
                {
                    items.Add((Key(DriveKey.Forward)+"/"+Key(DriveKey.Reverse),kr?"가속/후진":"Drive"));
                    items.Add((Key(DriveKey.Brake),PlayerText("Key.Brake")));
                    items.Add((Key(DriveKey.ParkingBrake),PlayerText("Key.ParkingBrake")));
                    items.Add((Key(DriveKey.Foot),kr?"하차":"Exit"));
                    items.Add((Key(DriveKey.Navigation),kr?"지도":"Map"));
                }
            }
            else if(Raining&&controls.Wiping==CarControls.Wipers.Off)
            {
                if(pad)
                {
                    items.Add((kr?"↓":"D-Down",PlayerText("Key.Wipers")));
                    items.Add((Pad(PadAction.Lights),PlayerText("Key.Lights")));
                    items.Add((RadialBadge(),kr?"워셔 · 성에":"Wash · Defrost"));
                    items.Add((Pad(PadAction.Camera),PlayerText("Key.Camera")));
                }
                else
                {
                    items.Add((Key(DriveKey.Wipers),PlayerText("Key.Wipers")));
                    items.Add((Key(DriveKey.Washer),PlayerText("Key.Washer")));
                    items.Add((Key(DriveKey.Defroster),PlayerText("Key.Defroster")));
                    items.Add((Key(DriveKey.Lights),PlayerText("Key.Lights")));
                }
            }
            else if(skyLook.Dark>.35f||skyLook.Lamps>.5f)
            {
                if(pad)
                {
                    items.Add((Pad(PadAction.Lights),PlayerText("Key.Lights")));
                    items.Add((kr?"←/→":"D-Left/Right",kr?"방향지시등":"Signals"));
                    items.Add((RadialBadge(),kr?"상향등 · 메뉴":"Beam · Menu"));
                    items.Add((Pad(PadAction.Camera),PlayerText("Key.Camera")));
                }
                else
                {
                    items.Add((Key(DriveKey.Lights),PlayerText("Key.Lights")));
                    items.Add((Key(DriveKey.HighBeam),PlayerText("Key.HighBeam")));
                    items.Add((Key(DriveKey.SignalLeft)+"/"+Key(DriveKey.SignalRight),kr?"방향지시등":"Signals"));
                    items.Add((Key(DriveKey.Camera),PlayerText("Key.Camera")));
                }
            }
            else if(InDriverSeat)
            {
                if(pad)
                {
                    items.Add((kr?"R스틱":"R-Stick",kr?"시선":"Look"));
                    items.Add((kr?"←/→":"D-Left/Right",kr?"방향지시등":"Signals"));
                    items.Add((RadialBadge(),kr?"라디오 · 창문":"Radio · Win"));
                    items.Add((Pad(PadAction.Camera),PlayerText("Key.Camera")));
                }
                else
                {
                    items.Add((Key(DriveKey.LookLeft)+"/"+Key(DriveKey.LookRight),kr?"좌우 살피기":"Look"));
                    items.Add((Key(DriveKey.Radio),kr?"라디오":"Radio"));
                    items.Add((Key(DriveKey.WindowPick)+"/"+Key(DriveKey.WindowDown)+"/"+Key(DriveKey.WindowUp),kr?"창문":"Windows"));
                    items.Add((Key(DriveKey.Camera),PlayerText("Key.Camera")));
                }
            }
            else
            {
                if(pad)
                {
                    items.Add((kr?"←/→":"D-Left/Right",kr?"방향지시등":"Signals"));
                    items.Add((kr?"↓":"D-Down",PlayerText("Key.Wipers")));
                    items.Add((RadialBadge(),RadialLabel()));
                    items.Add((Pad(PadAction.Camera),PlayerText("Key.Camera")));
                }
                else
                {
                    items.Add((Key(DriveKey.SignalLeft)+"/"+Key(DriveKey.SignalRight),kr?"방향지시등":"Signals"));
                    items.Add((Key(DriveKey.Camera),PlayerText("Key.Camera")));
                    items.Add((Key(DriveKey.Navigation),kr?"지도":"Map"));
                    items.Add(("B",PlayerText("Radial.Bag")));
                    items.Add((Key(DriveKey.Pause),PlayerText("Key.Pause")));
                }
            }

            bool second=!OnFoot&&!pad&&Mathf.Abs(DrivingForwardSpeed)<1.5f&&(powertrain.ManualTransmission||powertrain.Lever.HasValue);
            float total=16;
            foreach(var it in items)
            {
                float kw=Mathf.Max(26,stateStyle.CalcSize(new GUIContent(it.Key)).x/menuScale+14);
                float lw=stateStyle.CalcSize(new GUIContent(it.Label)).x/menuScale;
                total+=kw+lw+22;
            }
            UiBox(x-12,y-(second?38:6),Mathf.Max(total,second?420:260),second?68:36,new Color(.05f,.06f,.075f,.62f),8);
            if(second)
            {
                if(powertrain.ManualTransmission)UiKey(x,y-32,"1–6",PlayerText("GearHint"));
                else if(powertrain.Lever.HasValue)UiKey(x,y-32,Key(DriveKey.LeverBack)+"  "+Key(DriveKey.LeverOn),PlayerText("LeverHint"));
            }
            float at=x;
            foreach(var it in items)at=UiKey(at,y,it.Key,it.Label);
        }

        // ---- Test lab and signs ----

        public void OpenLab(){if(!CanResume)return;Resume();showDevelopmentHud=true;showDrivingDiagnostics=false;showDrivingHud=true;}
        // For pictures: -vector-lab road=GripStep,course=Skidpad
        private void LabFromCommandLine(string[] args)
        {
            int at=Array.IndexOf(args,"-vector-lab");if(at<0||at+1>=args.Length)return;
            foreach(string part in args[at+1].Split(','))
            {
                var pair=part.Split('=');
                if(pair[0]=="road")spatialTireMode=(int)Enum.Parse(typeof(SpatialDrivingRoadPreset.Mode),pair[1],true);
                else if(pair[0]=="course")SetPractice((RefinedDrivingTrack.DriftCourse)Enum.Parse(typeof(RefinedDrivingTrack.DriftCourse),pair[1],true));
                else throw new ArgumentException("Unknown lab setting "+part);
            }
            ResetPreview();
        }
        // Every switch a course needs, for checks and pictures; the player sets them in the test lab.
        private void SetPractice(RefinedDrivingTrack.DriftCourse course)
        {
            spatialTireMode=(int)SpatialDrivingRoadPreset.Mode.AdvancedFlat;spatialDriftLab=spatialAbs=spatialTcs=true;spatialAssistOptions=SpatialAssistOptions.All;
            spatialDifferential=RefinedAxleDifferential.Mode.LimitedSlip;spatialDriftCourse=course;
        }
        private void CreateSigns(Func<string,SpatialDrivingRoadPreset.SurfaceMesh,Material,Transform,Renderer> piece)
        {
            var signs=MeadowActive?CourseSigns.Meadow():CircuitActive?CourseSigns.Racing():track.Course!=RefinedDrivingTrack.DriftCourse.None?CourseSigns.Course(track):null;if(signs==null)return;
            Color[] colors={new Color(.45f,.47f,.5f),new Color(.95f,.70f,.04f),new Color(.03f,.03f,.035f),new Color(.86f,.87f,.86f),new Color(.02f,.24f,.13f),new Color(.75f,.05f,.04f)};
            foreach(CourseSigns.Part part in Enum.GetValues(typeof(CourseSigns.Part)))
            {
                var mesh=signs.CreateMesh(part);if(mesh.High.Length==0)continue;
                var material=MakeMaterial("Course sign "+part,colors[(int)part]);mapMaterials.Add(material);piece("Signs "+part,mesh,material,null);
            }
        }
    }
}
#endif
