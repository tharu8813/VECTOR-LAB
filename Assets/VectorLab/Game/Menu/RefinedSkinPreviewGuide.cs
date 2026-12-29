#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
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
            // Straight on the picture, over a shadow without an edge: nothing square hides the road.
            const float width=292,height=128;float left=right-width,top=bottom-height;
            var v=solver.Momentum()/SprungMass;double speed=new Vector3(v.x,0,v.z).magnitude;
            var data=new RefinedDrivingHudData(speed,powertrain.EngineRpm,powertrain.Gear,0,0,0,steering,1);
            shownRevs=Mathf.Lerp(shownRevs,(float)powertrain.EngineRpm,1-Mathf.Exp(-14*Time.unscaledDeltaTime));
            if(speed>2)departed=true;
            UiShadow(left-150,top-90,width+300,height+190,.66f);UiShadow(left-40,top-30,width+120,height+90,.45f);
            DrawLamps(left+width*.5f,top-4,true);
            // Gear with its state in words where the figure alone does not say it.
            bool off=!controls.EngineOn||spatialSession!=null&&spatialSession.ExperimentalIgnition&&!spatialSession.Rig.PhysicalEngineRunning,shifting=powertrain.Shifting&&powertrain.Gear!=0;
            var lever=powertrain.Lever;bool park=lever==RefinedDrivingPowertrain.GearLever.Park,neutral=lever.HasValue?lever==RefinedDrivingPowertrain.GearLever.Neutral:powertrain.ManualTransmission&&powertrain.Gear==0,reverse=powertrain.Gear<0;
            string gear=park?"P":neutral?"N":reverse?"R":lever.HasValue&&!powertrain.Holding?"D"+Mathf.Max(1,powertrain.Gear):powertrain.Holding?"M"+powertrain.Gear:data.Gear;
            string state=off?"Gear.Off":park?"Gear.Park":neutral?"Gear.Neutral":reverse?"Gear.Reverse":null;
            // A new gear lands with a small nod.
            if(gear!=gearShown){if(gearShown!="")motion.Set("gear",0,1);gearShown=gear;}float nod=Calm?0:motion.To("gear",0,0,11);
            float red=(float)(RefinedDrivingPowertrain.RedlineRpm/MaxRevs),at=Mathf.Clamp01(shownRevs/MaxRevs);bool high=at>=red;
            UiOver(Scaled(left,top+44-6*nod,70,44),gear,gearLarge,off?UiMuted:shifting?UiCaution:UiMark);
            if(state!=null)UiOver(Scaled(left+1,top+84,120,18),PlayerText(state),stateLeft,off?UiSerious:UiMuted);
            UiOver(Scaled(left+60,top+20,width-60-44,80),ShownSpeed(speed,data.SpeedKmh).ToString(),bigStyle,UiText);
            UiOver(Scaled(right-36,top+69,40,18),SpeedUnit,unitLeft,UiMuted);
            DrawFuelGauge(right-92,top+94,92);
            // Revolutions as a fine line with its red end.
            float x=left,y=top+116,share=red*width;
            UiBox(x,y,share-2,3,new Color(1,1,1,.26f),0);UiBox(x+share,y,width-share,3,new Color(1,.33f,.27f,.55f),0);
            if(at>.005f)UiBox(x,y-(high?1:0),Mathf.Max(2,width*at),high?5:3,high?UiSerious:UiText,0);
        }

        // ---- What happened, and what to do ----

        private DrivingAlerts.Help helpFor=DrivingAlerts.Help.None;private bool helpKorean,helpPad;private string helpText="";
        private string HelpText(DrivingAlerts.Help help)
        {
            // Put together only when it changes.
            if(help==helpFor&&helpKorean==PlayerKorean&&helpPad==menuPadUsed)return helpText;
            helpFor=help;helpKorean=PlayerKorean;helpPad=menuPadUsed;
            string Key(DriveKey key)=>MenuText.KeyLabel(gameSettings.Key(key),PlayerKorean);string Pad(int button)=>MenuText.PadButton(button,PlayerKorean);
            bool menuKey_=helpPad&&padProfile.StarterButton>9;string id="Help."+help;if(helpPad&&MenuText.Has(id+".Pad")&&(menuKey_||help==DrivingAlerts.Help.LeverFree||help==DrivingAlerts.Help.LeverFirst))id+=".Pad";
            return helpText=string.Format(PlayerText(id),helpPad?Pad(menuKey_?gameSettings.PadButton(PadAction.CarMenu):padProfile.StarterButton):Key(DriveKey.Starter),Key(DriveKey.LeverOn),Key(DriveKey.LeverBack),
                helpPad?Pad(gameSettings.PadButton(PadAction.Pause))+" →":Key(DriveKey.Reset),helpPad?Pad(gameSettings.PadButton(PadAction.ParkingBrake)):Key(DriveKey.ParkingBrake),Pad(padProfile.UpButton),Pad(padProfile.DownButton));
        }
        private string gearShown="";
        // Comes down from the edge when it is new; what is told once stays where it is.
        private readonly System.Collections.Generic.Dictionary<string,(float From,int Frame)> bannerSince=new System.Collections.Generic.Dictionary<string,(float,int)>();
        private float Banner(float middle,float y,UiIcon icon,string text,Color color)
        {
            if(!bannerSince.TryGetValue(text,out var since)||since.Frame<Time.frameCount-2)since.From=motion.Now;bannerSince[text]=(since.From,Time.frameCount);
            float t=motion.Still||menu==null?1:UiMotion.Out((motion.Now-since.From)/.34f),keep=uiAlpha;uiAlpha*=t;
            float width=Mathf.Max(240,menuLabel.CalcSize(new GUIContent(text)).x/menuScale+62),x=middle-width*.5f,at=y-(Calm?0:12*(1-t));
            UiBox(x,at,width,38,UiPanel);UiBox(x,at,3,38,color,0);UiPicture(icon,x+14,at+8,22,color);
            UiLabel(Scaled(x+46,at,width-56,37),text,menuLabel,UiText);uiAlpha=keep;return y+42;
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
            new SpatialAssistSettings(spatialTireMode!=0,spatialAbs,spatialAssistOptions).Has(SpatialAssistOptions.Esc),!MapActive||FromProving);
        private static string Seconds(double time)=>time.ToString("F1",System.Globalization.CultureInfo.InvariantCulture);
        private string Timed(string id,double time)=>string.Format(PlayerText(id),Seconds(time));
        private void DrawPractice(float middle,float y)
        {
            if(MapActive&&!FromProving||spatialDriftCourse==RefinedDrivingTrack.DriftCourse.None||spatialSession==null)return;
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

        // ---- Right-side contextual controls list with procedural controller icons ----

        private enum PadIcon { None, A, B, X, Y, DUp, DDown, DLeft, DRight, DLR, DUD, DPad, LB, RB, LT, RT, LS, RS, L3, R3, View, Menu }
        private readonly System.Collections.Generic.Dictionary<PadIcon,Texture2D> padIconCache=new System.Collections.Generic.Dictionary<PadIcon,Texture2D>();

        private static Color PadInk(PadIcon icon)=>icon==PadIcon.A?new Color(.45f,.82f,.48f):icon==PadIcon.B?new Color(.95f,.46f,.42f):icon==PadIcon.X?new Color(.45f,.68f,.98f):icon==PadIcon.Y?new Color(.97f,.80f,.32f):UiText;
        // Texts that name a button are drawn as that button.
        private static Dictionary<string,PadIcon[]> padNames;
        private static bool PadNamed(string name,out PadIcon[] icons)
        {
            if(padNames==null)
            {
                padNames=new Dictionary<string,PadIcon[]>();
                foreach(bool korean in new[]{true,false})
                {
                    for(int i=0;i<10;i++)padNames[MenuText.PadButton(i,korean)]=new[]{PadIconForButton(i)};
                    foreach(int axis in new[]{0,1,3,4,5,6,8,9})padNames[MenuText.PadAxis(axis,korean)]=new[]{PadIconForAxis(axis)};
                    padNames[MenuText.Get("FootStick",korean)]=new[]{PadIcon.LS};padNames[MenuText.Get("RightStick",korean)]=new[]{PadIcon.RS};padNames[MenuText.Get("DPad",korean)]=new[]{PadIcon.DUD,PadIcon.DLR};
                }
            }
            return padNames.TryGetValue(name,out icons);
        }
        private static PadIcon PadIconForAxis(int axis)=>axis==0||axis==1?PadIcon.LS:axis==3||axis==4?PadIcon.RS:axis==5?PadIcon.DLR:axis==6?PadIcon.DUD:axis==8?PadIcon.LT:axis==9?PadIcon.RT:PadIcon.None;
        private Texture2D GetPadIcon(PadIcon icon)
        {
            if(padIconCache.TryGetValue(icon,out var tex)&&tex!=null)return tex;
            // Drawn on a field of 48, twice as fine.
            const int s=96;const float k=.5f;
            tex=new Texture2D(s,s,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var px=new Color32[s*s];
            Color dim=new Color(.42f,.44f,.47f,1),hi=new Color(.98f,.80f,.30f,1),wt=new Color(.94f,.95f,.96f,1),bg=new Color(.10f,.11f,.125f,1);
            void Circle(float cx,float cy,float r,Color c,float rimWidth=0,Color rim=default)
            {
                for(int y=0;y<s;y++)for(int x=0;x<s;x++)
                {
                    float d=Mathf.Sqrt(((x+.5f)*k-cx)*((x+.5f)*k-cx)+((y+.5f)*k-cy)*((y+.5f)*k-cy));
                    float a=Mathf.Clamp01((r-d)*2.2f);if(a<=0)continue;
                    Color col=rimWidth>0&&d>r-rimWidth?Color.Lerp(c,rim,Mathf.Clamp01((d-(r-rimWidth))*1.5f)):c;
                    var cur=(Color)px[y*s+x];px[y*s+x]=new Color(Mathf.Lerp(cur.r,col.r,a),Mathf.Lerp(cur.g,col.g,a),Mathf.Lerp(cur.b,col.b,a),Mathf.Max(cur.a,a));
                }
            }
            void RectFill(float x0,float y0,float x1,float y1,float rad,Color c)
            {
                for(int y=0;y<s;y++)for(int x=0;x<s;x++)
                {
                    float px_=(x+.5f)*k,py_=(y+.5f)*k;
                    float dx=Mathf.Max(x0+rad-px_,Mathf.Max(0,px_-(x1-rad)));
                    float dy=Mathf.Max(y0+rad-py_,Mathf.Max(0,py_-(y1-rad)));
                    float a=Mathf.Clamp01((rad-Mathf.Sqrt(dx*dx+dy*dy))*2.2f);if(a<=0)continue;
                    var cur=(Color)px[y*s+x];px[y*s+x]=new Color(Mathf.Lerp(cur.r,c.r,a),Mathf.Lerp(cur.g,c.g,a),Mathf.Lerp(cur.b,c.b,a),Mathf.Max(cur.a,a));
                }
            }
            switch(icon)
            {
                // Dark caps with a ring in the colour of the letter.
                case PadIcon.A:case PadIcon.B:case PadIcon.X:case PadIcon.Y:Circle(24,24,22,bg,2.2f,Color.Lerp(PadInk(icon),bg,.25f));break;
                case PadIcon.DUp:case PadIcon.DDown:case PadIcon.DLeft:case PadIcon.DRight:case PadIcon.DLR:case PadIcon.DUD:case PadIcon.DPad:
                    // Cross D-Pad (Texture2D y=0 is bottom, y=48 is top).
                    RectFill(17,5,31,43,4,dim);RectFill(5,17,43,31,4,dim);
                    if(icon==PadIcon.DUp||icon==PadIcon.DUD)RectFill(18,28,30,43,3,hi);
                    if(icon==PadIcon.DDown||icon==PadIcon.DUD)RectFill(18,5,30,20,3,hi);
                    if(icon==PadIcon.DLeft||icon==PadIcon.DLR)RectFill(5,18,20,30,3,hi);
                    if(icon==PadIcon.DRight||icon==PadIcon.DLR)RectFill(28,18,43,30,3,hi);
                    Circle(24,24,4.5f,bg);
                    break;
                case PadIcon.LB:case PadIcon.RB:
                    RectFill(3,11,45,37,10,bg);RectFill(5,13,43,35,8,new Color(.28f,.32f,.39f,1));
                    break;
                case PadIcon.LT:case PadIcon.RT:
                    RectFill(7,5,41,43,10,bg);RectFill(9,7,39,41,8,new Color(.24f,.28f,.35f,1));
                    break;
                case PadIcon.LS:case PadIcon.RS:
                    Circle(24,24,21,bg,2.5f,new Color(.65f,.70f,.80f,1));Circle(24,24,13,new Color(.26f,.30f,.38f,1));
                    break;
                // Pressed in: a full disc with the edge of the stick round it.
                case PadIcon.L3:case PadIcon.R3:Circle(24,24,22,new Color(.30f,.33f,.38f,1),2.4f,new Color(.72f,.75f,.80f,1));break;
                case PadIcon.View:
                    Circle(24,24,21,bg,2f,new Color(.55f,.60f,.70f,1));
                    RectFill(13,20,27,32,2,wt);RectFill(15,22,25,30,1,bg);
                    RectFill(21,14,35,26,2,wt);RectFill(23,16,33,24,1,bg);
                    break;
                case PadIcon.Menu:
                    Circle(24,24,21,bg,2f,new Color(.55f,.60f,.70f,1));
                    RectFill(14,30,34,33,1.5f,wt);RectFill(14,22.5f,34,25.5f,1.5f,wt);RectFill(14,15,34,18,1.5f,wt);
                    break;
            }
            tex.SetPixels32(px);tex.Apply(false,true);
            return padIconCache[icon]=tex;
        }

        private string PadIconGlyph(PadIcon icon)=>icon switch
        {
            PadIcon.A=>"A",PadIcon.B=>"B",PadIcon.X=>"X",PadIcon.Y=>"Y",
            PadIcon.LB=>"LB",PadIcon.RB=>"RB",PadIcon.LT=>"LT",PadIcon.RT=>"RT",
            PadIcon.LS=>"L",PadIcon.RS=>"R",PadIcon.L3=>"L3",PadIcon.R3=>"R3",_=>null
        };

        private static PadIcon PadIconForButton(int button)=>button switch
        {
            0=>PadIcon.A,1=>PadIcon.B,2=>PadIcon.X,3=>PadIcon.Y,
            4=>PadIcon.LB,5=>PadIcon.RB,6=>PadIcon.View,7=>PadIcon.Menu,
            8=>PadIcon.L3,9=>PadIcon.R3,_=>PadIcon.None
        };

        private float DrawPadIconAt(float x,float y,PadIcon icon,float size=22f)
        {
            var tex=GetPadIcon(icon);
            GUI.color=new Color(1,1,1,uiAlpha);
            GUI.DrawTexture(Scaled(x,y,size,size),tex);GUI.color=Color.white;
            string g=PadIconGlyph(icon);
            if(g!=null)
            {
                int usual=menuKey.fontSize;menuKey.fontSize=Mathf.RoundToInt(size*(g.Length>1?.44f:.52f)*menuScale);
                UiLabel(Scaled(x-2,y-size*.02f,size+4,size),g,menuKey,PadInk(icon));menuKey.fontSize=usual;
            }
            return x+size;
        }

        private readonly struct GuideRow
        {
            public readonly string KeyText,Label,Suffix;
            public readonly PadIcon Icon1,Icon2;
            public GuideRow(string keyText,string label){KeyText=keyText;Label=label;Icon1=Icon2=PadIcon.None;Suffix=null;}
            public GuideRow(PadIcon icon1,PadIcon icon2,string label,string suffix=null){KeyText=null;Icon1=icon1;Icon2=icon2;Label=label;Suffix=suffix;}
        }

        private void DrawGuideList(float w,float h,bool foot)
        {
            if(WheelOpen||InShop||PhoneOut||menuCheck&&!uiFilm||gameSettings.Hints==HintStyle.Never)return;
            if(Mathf.Abs(DrivingForwardSpeed)>2)departed=true;
            bool pad=menuPadUsed,kr=PlayerKorean;
            string Key(DriveKey key)=>MenuText.KeyLabel(gameSettings.Key(key),kr);
            PadIcon Act(PadAction a)=>PadIconForButton(gameSettings.PadButton(a));

            var rows=new System.Collections.Generic.List<GuideRow>(8);
            void PadShift(){rows.Add(new GuideRow(PadIconForButton(padProfile.DownButton),PadIconForButton(padProfile.UpButton),powertrain.ManualTransmission?(kr?"기어 내림 / 올림":"Gear down / up"):kr?"변속 레버 P쪽 / D쪽":"Lever to P / to D"));}
            string header=kr?"조작 안내":"Controls";

            if(foot)
            {
                header=kr?"도보 조작":"On Foot";
                if(pad)
                {
                    rows.Add(new GuideRow(PadIcon.LS,PadIcon.None,kr?"이동":"Move"));
                    rows.Add(new GuideRow(Act(PadAction.Foot),PadIcon.None,kr?"탑승 / 상호작용":"Board / Use"));
                    rows.Add(new GuideRow(PadIcon.RT,FootFree(1)?PadIcon.B:PadIcon.None,kr?"달리기 / 계속 달리기":"Run / keep running"));
                    if(FootFree(2))rows.Add(new GuideRow(PadIcon.X,PadIcon.None,BusAboard?(kr?"하차벨":"Stop bell"):kr?"먹기 / 마시기":"Eat / drink"));
                    rows.Add(new GuideRow(PadIcon.DUp,PadIcon.None,kr?"휴대폰 (길게: 지도)":"Phone (hold: map)"));rows.Add(new GuideRow(PadIcon.DDown,PadIcon.None,kr?"우산":"Umbrella"));rows.Add(new GuideRow(PadIcon.DLeft,PadIcon.None,kr?"가방":"Bag"));
                    rows.Add(new GuideRow(PadIcon.DRight,PadIcon.None,Guiding?(kr?"도보 / 대중교통":"Walk / transit"):kr?"내 차로 안내":"Way to my car"));
                    rows.Add(new GuideRow(Act(PadAction.ParkingBrake),PadIcon.None,PlayerText("Key.Jump")));
                    rows.Add(new GuideRow(Act(PadAction.LifeMenu),PadIcon.None,PlayerText("Wheel.HoldLife")));
                    rows.Add(new GuideRow(Act(PadAction.Camera),PadIcon.None,PlayerText("Key.Camera")));
                }
                else
                {
                    rows.Add(new GuideRow(Key(DriveKey.Forward)+Key(DriveKey.Left)+Key(DriveKey.Reverse)+Key(DriveKey.Right),kr?"이동":"Move"));
                    rows.Add(new GuideRow("Shift",kr?"달리기":"Run"));
                    rows.Add(new GuideRow(Key(DriveKey.Brake),PlayerText("Key.Jump")));
                    rows.Add(new GuideRow(Key(DriveKey.Foot),kr?"상호작용 / 탑승":"Use / Board"));
                    rows.Add(new GuideRow("B",Raining&&umbrellaUsed==null?kr?"인벤토리 (우산)":"Inventory (umbrella)":PlayerText("Wheel.Bag")));
                    rows.Add(new GuideRow(Key(DriveKey.Camera),kr?"시점 (1인칭)":"View (first person)"));
                    rows.Add(new GuideRow("Q",kr?"휴대폰":"Phone"));
                    rows.Add(new GuideRow(Key(DriveKey.Navigation),kr?"지도 / 길 안내":"Map"));
                }
            }
            else if(Piloted)
            {
                header=PlayerText("Key.Autopilot");
                if(pad)
                {
                    rows.Add(new GuideRow(PadIcon.DUD,PadIcon.None,PlayerText("Pilot.Speed")));rows.Add(new GuideRow(PadIconForButton(padProfile.UpButton),PadIcon.None,kr?"자동운전 끄기":"Switch it off"));
                    rows.Add(new GuideRow(PadIcon.LS,PadIcon.LT,kr?"직접 운전":"Take the wheel"));rows.Add(new GuideRow(PadIcon.RT,PadIcon.None,kr?"잠깐 더 빠르게":"Faster for a moment"));rows.Add(new GuideRow(Act(PadAction.LifeMenu),PadIcon.None,PlayerText("Wheel.HoldLife")));
                }
                else
                {
                    rows.Add(new GuideRow(Key(DriveKey.GearDown)+"/"+Key(DriveKey.GearUp),PlayerText("Pilot.Speed")));rows.Add(new GuideRow(Key(DriveKey.Autopilot),kr?"자동운전 끄기":"Switch it off"));
                    rows.Add(new GuideRow(Key(DriveKey.Left)+Key(DriveKey.Right)+" "+Key(DriveKey.Brake),kr?"직접 운전":"Take the wheel"));rows.Add(new GuideRow(Key(DriveKey.Forward),kr?"잠깐 더 빠르게":"Faster for a moment"));rows.Add(new GuideRow(Key(DriveKey.Navigation),kr?"목적지 고르기":"Choose where to"));
                }
            }
            else if(Mathf.Abs(DrivingForwardSpeed)<1.5f)
            {
                if(!controls.EngineOn)
                {
                    header=kr?"시동 대기":"Engine Off";
                    if(pad)
                    {
                        if(padProfile.StarterButton<10)rows.Add(new GuideRow(PadIconForButton(padProfile.StarterButton),PadIcon.None,PlayerText("Key.Starter")));
                        else if(SimpleAutomatic)rows.Add(new GuideRow(PadIcon.RT,PadIcon.None,kr?"밟으면 시동":"Press to start"));
                        rows.Add(new GuideRow(Act(PadAction.CarMenu),PadIcon.None,PlayerText("Wheel.HoldCar")));
                        rows.Add(new GuideRow(Act(PadAction.Foot),PadIcon.None,kr?"하차":"Exit"));
                        rows.Add(new GuideRow(Act(PadAction.Camera),PadIcon.None,PlayerText("Key.Camera")));
                    }
                    else
                    {
                        rows.Add(new GuideRow(Key(DriveKey.Starter),PlayerText("Key.Starter")));
                        rows.Add(new GuideRow(Key(DriveKey.Power),kr?"전원":"Power"));
                        rows.Add(new GuideRow(Key(DriveKey.Foot),kr?"하차":"Exit"));
                        rows.Add(new GuideRow(Key(DriveKey.Camera),PlayerText("Key.Camera")));
                    }
                }
                else
                {
                    header=kr?"정차 중":"Stopped";
                    if(pad)
                    {
                        rows.Add(new GuideRow(PadIcon.RT,PadIcon.None,kr?"가속":"Gas"));
                        rows.Add(new GuideRow(PadIcon.LT,PadIcon.None,powertrain.ManualTransmission?PlayerText("Key.Brake"):kr?"브레이크, 다시 누르면 후진":"Brake, again to reverse"));
                        rows.Add(new GuideRow(Act(PadAction.ParkingBrake),PadIcon.None,PlayerText("Key.ParkingBrake")));
                        if(powertrain.ManualTransmission||gameSettings.Gears==GearMode.Lever)PadShift();
                        rows.Add(new GuideRow(Act(PadAction.CarMenu),PadIcon.None,PlayerText("Wheel.HoldCar")));
                        rows.Add(new GuideRow(Act(PadAction.LifeMenu),PadIcon.None,PlayerText("Wheel.HoldLife")));
                        rows.Add(new GuideRow(Act(PadAction.Foot),PadIcon.None,kr?"하차":"Exit"));
                    }
                    else
                    {
                        rows.Add(new GuideRow(Key(DriveKey.Forward)+"/"+Key(DriveKey.Reverse),kr?"가속 / 후진":"Drive"));
                        rows.Add(new GuideRow(Key(DriveKey.Brake),PlayerText("Key.Brake")));
                        rows.Add(new GuideRow(Key(DriveKey.ParkingBrake),PlayerText("Key.ParkingBrake")));
                        if(powertrain.ManualTransmission)rows.Add(new GuideRow(Key(DriveKey.GearDown)+"/"+Key(DriveKey.GearUp),kr?"기어 변속":"Shift"));
                        else if(powertrain.Lever.HasValue)rows.Add(new GuideRow(Key(DriveKey.LeverBack)+"/"+Key(DriveKey.LeverOn),kr?"변속 레버":"Lever"));
                        rows.Add(new GuideRow(Key(DriveKey.Foot),kr?"하차":"Exit"));
                    }
                }
            }
            else if(Raining&&controls.Wiping==CarControls.Wipers.Off)
            {
                header=kr?"우천 주행":"Rain";
                if(pad)
                {
                    rows.Add(new GuideRow(Act(PadAction.CarMenu),PadIcon.None,kr?"와이퍼, 성에 제거":"Wipers, defroster"));
                    rows.Add(new GuideRow(PadIcon.DUp,PadIcon.None,PlayerText("Key.Lights")));
                }
                else
                {
                    rows.Add(new GuideRow(Key(DriveKey.Wipers),PlayerText("Key.Wipers")));
                    rows.Add(new GuideRow(Key(DriveKey.Washer),PlayerText("Key.Washer")));
                    rows.Add(new GuideRow(Key(DriveKey.Defroster),PlayerText("Key.Defroster")));
                    rows.Add(new GuideRow(Key(DriveKey.Lights),PlayerText("Key.Lights")));
                }
            }
            else if(skyLook.Dark>.35f||skyLook.Lamps>.5f)
            {
                header=kr?"야간 주행":"Night";
                if(pad)
                {
                    rows.Add(new GuideRow(PadIcon.DUp,PadIcon.None,kr?"전조등, 상향등":"Lights, high beam"));
                    rows.Add(new GuideRow(PadIcon.DLR,PadIcon.None,kr?"방향지시등":"Signals"));
                    rows.Add(new GuideRow(Act(PadAction.CarMenu),PadIcon.None,PlayerText("Wheel.HoldCar")));
                    rows.Add(new GuideRow(Act(PadAction.Camera),PadIcon.None,PlayerText("Key.Camera")));
                }
                else
                {
                    rows.Add(new GuideRow(Key(DriveKey.Lights),PlayerText("Key.Lights")));
                    rows.Add(new GuideRow(Key(DriveKey.HighBeam),PlayerText("Key.HighBeam")));
                    rows.Add(new GuideRow(Key(DriveKey.SignalLeft)+"/"+Key(DriveKey.SignalRight),kr?"방향지시등":"Signals"));
                    rows.Add(new GuideRow(Key(DriveKey.Camera),PlayerText("Key.Camera")));
                }
            }
            else if(InDriverSeat)
            {
                header=kr?"운전석":"Cockpit";
                if(pad)
                {
                    rows.Add(new GuideRow(PadIcon.RS,PadIcon.None,kr?"시선 둘러보기":"Look around"));
                    rows.Add(new GuideRow(PadIcon.DLR,PadIcon.None,kr?"방향지시등":"Signals"));
                    rows.Add(new GuideRow(Act(PadAction.CarMenu),PadIcon.None,PlayerText("Wheel.HoldCar")));
                    rows.Add(new GuideRow(Act(PadAction.LifeMenu),PadIcon.None,PlayerText("Wheel.HoldLife")));
                    rows.Add(new GuideRow(Act(PadAction.Camera),PadIcon.None,PlayerText("Key.Camera")));
                }
                else
                {
                    rows.Add(new GuideRow(Key(DriveKey.LookLeft)+"/"+Key(DriveKey.LookRight),kr?"좌우 살피기":"Look"));
                    rows.Add(new GuideRow(Key(DriveKey.Screen),PlayerText("Key.Screen")));
                    rows.Add(new GuideRow(Key(DriveKey.Radio),kr?"라디오":"Radio"));
                    rows.Add(new GuideRow(Key(DriveKey.WindowPick)+"/"+Key(DriveKey.WindowDown)+"/"+Key(DriveKey.WindowUp),kr?"창문":"Windows"));
                    rows.Add(new GuideRow(Key(DriveKey.Camera),PlayerText("Key.Camera")));
                }
            }
            else
            {
                header=kr?"주행 중":"Driving";
                if(pad)
                {
                    rows.Add(new GuideRow(Act(PadAction.ParkingBrake),PadIcon.None,kr?"누르는 동안 핸드브레이크":"Hold: handbrake"));
                    if(powertrain.ManualTransmission||gameSettings.Gears==GearMode.Lever)PadShift();
                    rows.Add(new GuideRow(PadIcon.DLR,PadIcon.None,kr?"방향지시등":"Signals"));
                    if(CityMap&&gameSettings.Gears==GearMode.Automatic)rows.Add(new GuideRow(PadIconForButton(padProfile.UpButton),PadIcon.None,PlayerText("Key.Autopilot")));
                    rows.Add(new GuideRow(Act(PadAction.CarMenu),PadIcon.None,PlayerText("Wheel.HoldCar")));
                    rows.Add(new GuideRow(Act(PadAction.LifeMenu),PadIcon.None,PlayerText("Wheel.HoldLife")));
                    rows.Add(new GuideRow(Act(PadAction.Camera),PadIcon.None,PlayerText("Key.Camera")));
                }
                else
                {
                    if(CityMap)rows.Add(new GuideRow(Key(DriveKey.Autopilot),PlayerText("Key.Autopilot")));
                    rows.Add(new GuideRow(Key(DriveKey.SignalLeft)+"/"+Key(DriveKey.SignalRight),kr?"방향지시등":"Signals"));
                    rows.Add(new GuideRow(Key(DriveKey.Camera),PlayerText("Key.Camera")));
                    rows.Add(new GuideRow(Key(DriveKey.Navigation),kr?"지도 / 길 안내":"Map"));
                    if(CityMap)rows.Add(new GuideRow("V",JobActive?(kr?"의뢰 취소":"Cancel job"):(kr?"배달/택시 의뢰":"Start job")));
                    rows.Add(new GuideRow("B",PlayerText("Wheel.Bag")));
                }
            }

            // A task without a button on this pad has nothing to show.
            rows.RemoveAll(r=>r.KeyText==null&&r.Icon1==PadIcon.None);
            // For a while when there is something new to do; standing about, or with the buttons held, for as long as that lasts.
            if(header!=hintNext){hintNext=header;hintNextAt=motion.Now;}
            if(hintNext!=hintNow&&(hintNow==""||motion.Now-hintNextAt>.7f)){hintNow=hintNext;hintAt=motion.Now;}
            bool wanted=gameSettings.Hints==HintStyle.Always||motion.Now-hintAt<9;float seen=motion.To("hints",0,wanted?1:0,7,0);if(seen<.01f)return;
            float before=uiAlpha;uiAlpha*=seen;
            const float cardW=238f,rowH=27f,padX=12f,headerH=26f;
            float cardH=headerH+rows.Count*rowH+10f;
            bool compact=gameSettings.Instruments==InstrumentStyle.Compact;
            float right=w-28f+(Calm?0:14*(1-seen));
            float bottom=foot?h-30f:h-(compact?184f:208f);
            float top=Mathf.Max(110f,bottom-cardH);
            float left=right-cardW;

            UiBox(left,top,cardW,cardH,new Color(UiPanel.r,UiPanel.g,UiPanel.b,.60f));

            var alignState=stateStyle.alignment;
            stateStyle.alignment=TextAnchor.MiddleLeft;
            UiLabel(Scaled(left+padX,top+5,cardW-padX*2,20),header,stateStyle,UiMuted);

            float ry=top+headerH+2f;
            for(int i=0;i<rows.Count;i++)
            {
                var r=rows[i];
                float ix=left+padX;
                if(r.Icon1!=PadIcon.None)
                {
                    ix=DrawPadIconAt(ix,ry+3,r.Icon1,22f);
                    if(r.Icon2!=PadIcon.None)
                    {
                        stateStyle.alignment=TextAnchor.MiddleCenter;
                        ix=DrawPadIconAt(ix+4,ry+3,r.Icon2,22f);
                        stateStyle.alignment=TextAnchor.MiddleLeft;
                    }
                    ix+=8f;
                }
                else
                {
                    float kw=Mathf.Max(26f,menuKey.CalcSize(new GUIContent(r.KeyText)).x/menuScale+12f);
                    UiOutline(ix,ry+4,kw,20,new Color(1,1,1,.36f),3,1);
                    UiLabel(Scaled(ix,ry+4,kw,20),r.KeyText,menuKey,UiText);
                    ix+=kw+8f;
                }
                UiLabel(Scaled(ix,ry+2,left+cardW-padX-ix,24),r.Label,stateStyle,UiText);
                ry+=rowH;
            }
            stateStyle.alignment=alignState;uiAlpha=before;
        }
        private string hintNow="",hintNext="";private float hintAt,hintNextAt;

        // ---- Practice courses and signs ----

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
        // Every switch a course needs, for checks and pictures.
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
