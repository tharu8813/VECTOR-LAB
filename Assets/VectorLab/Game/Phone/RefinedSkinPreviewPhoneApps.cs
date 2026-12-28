#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // All 17 working smartphone apps: Phone, Messages, Maps, Music, Camera, Photos, Bank, Transit, Taxi, Radio, Car,
    // Weather, Clock, Health, Calculator, 2048 Blocks, and Settings. Every app is connected to live game state.
    public sealed partial class RefinedSkinPreview
    {
        private static readonly PhoneContact[] PhoneContacts={PhoneContact.Police,PhoneContact.Rescue,PhoneContact.Tow,PhoneContact.Valet,PhoneContact.Taxi};
        private RenderTexture phoneCamTex;
        private readonly List<Texture2D> phonePhotos=new List<Texture2D>();
        private float phoneCamZoom=1,phoneCamFlash;

        private void OnAppLaunched(PhoneApp app)
        {
            if(app==PhoneApp.Radio)PrepareRadio();
            if(app==PhoneApp.Music&&!musicOn){musicOn=true;phoneMusic=true;Music.Awake=true;}
        }

        private void HandleAppKey(PhoneKey key)
        {
            var app=phone.App;
            if(app==PhoneApp.Blocks)
            {
                if(key==PhoneKey.Back){phone.Backs();return;}
                if(key==PhoneKey.Select||key==PhoneKey.Other){if(phone.Blocks.Over)phone.Blocks.Restart();return;}
                if(phone.Blocks.Slide(key)){phone.Blocks.Moved=phone.Clock;PlayPhoneClip(phoneTap,.12f);}
                return;
            }
            if(app==PhoneApp.Calculator)
            {
                if(key==PhoneKey.Back){phone.Backs();return;}
                if(key<=PhoneKey.Right){phone.Calculator.Move(key);PlayPhoneClip(phoneTap,.10f);return;}
                if(key==PhoneKey.Select){phone.Calculator.Press(PhoneCalculator.Keys[phone.Calculator.Pick]);PlayPhoneClip(phoneTap,.14f);return;}
                return;
            }
            if(key==PhoneKey.Back){phone.Backs();return;}

            switch(app)
            {
                case PhoneApp.Phone:
                {
                    int rows=PhoneContacts.Length+Math.Min(4,phone.Recents.Count);
                    if(phone.Moves(key,rows))return;
                    if(key==PhoneKey.Select)
                    {
                        var who=phone.Focus<PhoneContacts.Length?PhoneContacts[phone.Focus]:phone.Recents[phone.Focus-PhoneContacts.Length].With;
                        StartPhoneCall(who);
                    }
                    break;
                }
                case PhoneApp.Messages:
                {
                    if(phone.Page==0)
                    {
                        if(phone.Moves(key,phone.Threads.Count))return;
                        if(key==PhoneKey.Select&&phone.Focus<phone.Threads.Count)phone.Push(1,(int)phone.Threads[phone.Focus].With);
                    }
                    break;
                }
                case PhoneApp.Maps:
                {
                    var spots=PhoneMapSpots();
                    int rows=spots.Count+1;
                    if(phone.Moves(key,rows))return;
                    if(key==PhoneKey.Select)
                    {
                        if(phone.Focus==0){if(HasTown){phone.PutAway();OpenTownMap();}else Toast(UiIcon.Mark,PlayerText("Wheel.NoMap"));}
                        else if(phone.Focus-1<spots.Count)
                        {
                            var s=spots[phone.Focus-1];
                            if(GuideTo(s.At))Toast(UiIcon.Mark,s.Name+"  ·  "+Far(GuideLeft));
                        }
                    }
                    break;
                }
                case PhoneApp.Music:
                {
                    if(phone.Moves(key,4))return;
                    if(key==PhoneKey.Select)
                    {
                        if(phone.Focus==0){phoneMusic=!phoneMusic;musicOn=phoneMusic;if(musicOn){if(radio.On)radio.Press();phoneRadio=false;Music.Awake=true;if(Music.Now?.Playing==false)Music.Do(MusicCommand.Toggle);}else MusicOff();}
                        else if(phone.Focus==1){phoneMusic=musicOn=true;Music.Awake=true;Music.Do(MusicCommand.Toggle);}
                        else if(phone.Focus==2)Music.Do(MusicCommand.Next);
                        else if(phone.Focus==3)Music.Do(MusicCommand.Back);
                    }
                    break;
                }
                case PhoneApp.Camera:
                {
                    if(key==PhoneKey.Up||key==PhoneKey.Right){phoneCamZoom=Mathf.Min(2.5f,phoneCamZoom+.5f);PlayPhoneClip(phoneTap,.10f);}
                    else if(key==PhoneKey.Down||key==PhoneKey.Left){phoneCamZoom=Mathf.Max(1f,phoneCamZoom-.5f);PlayPhoneClip(phoneTap,.10f);}
                    else if(key==PhoneKey.Select)TakePhonePhoto();
                    break;
                }
                case PhoneApp.Photos:
                {
                    if(phone.Page==0)
                    {
                        if(phone.Moves(key,phonePhotos.Count))return;
                        if(key==PhoneKey.Select&&phone.Focus<phonePhotos.Count)phone.Push(1,phone.Focus);
                    }
                    else if(key==PhoneKey.Other&&phone.Arg>=0&&phone.Arg<phonePhotos.Count)
                    {
                        Destroy(phonePhotos[phone.Arg]);phonePhotos.RemoveAt(phone.Arg);phone.Pop();
                    }
                    break;
                }
                case PhoneApp.Bank:
                {
                    if(phone.Moves(key,5))return;
                    if(key==PhoneKey.Select)
                    {
                        if(phone.Focus==0){if(wallet.Withdraw(50000))BankNote(Say("현금 50,000원 출금","Withdrew 50,000 KRW"));else Toast(UiIcon.Warning,Say("계좌 잔액 부족","Insufficient balance"));}
                        else if(phone.Focus==1){if(wallet.Deposit(50000))BankNote(Say("현금 50,000원 입금","Deposited 50,000 KRW"));else Toast(UiIcon.Warning,Say("현금 부족","Not enough cash"));}
                        else if(phone.Focus==2)
                        {
                            if(wallet.Pay(10000)){transitCard=Math.Max(0,transitCard)+10000;BankNote(Say("교통카드 10,000원 충전","Transit card +10,000 KRW"));}
                            else Toast(UiIcon.Warning,Say("잔액 부족","Insufficient funds"));
                        }
                        else if(phone.Focus==3){if(wallet.Borrow(500000))BankNote(Say("대출 500,000원 입금","Borrowed 500,000 KRW"));else Toast(UiIcon.Warning,Say("대출 한도 초과","Loan limit reached"));}
                        else if(phone.Focus==4){int r=wallet.Repay();if(r>0)BankNote(Say("대출 "+Won(r)+" 상환","Repaid "+Won(r)));else Toast(UiIcon.Mark,Say("상환할 대출이 없습니다","No loan to repay"));}
                    }
                    break;
                }
                case PhoneApp.Transit:
                {
                    var items=PhoneTransitRows();
                    if(phone.Moves(key,items.Count))return;
                    if(key==PhoneKey.Select&&phone.Focus<items.Count)
                    {
                        var it=items[phone.Focus];
                        if(GuideTo(it.At))Toast(UiIcon.Mark,it.Name+"  ·  "+Far(GuideLeft));
                    }
                    break;
                }
                case PhoneApp.Taxi:
                {
                    if(phone.Moves(key,2))return;
                    if(key==PhoneKey.Select)
                    {
                        if(phone.Focus==0)
                        {
                            if(cityLife==null||!HasTown)Toast(UiIcon.Warning,Say("도시에서만 호출할 수 있습니다","Available in the city only"));
                            else if(cityLife.CallCab(FootMap)!=null){Toast(UiIcon.Mark,Say("택시를 호출했습니다","Taxi called"));phone.Message(PhoneContact.Taxi,ContactName(PhoneContact.Taxi),Say("택시가 배차되었습니다. 도로변에서 기다려 주세요.","Taxi dispatched. Please wait by the road."));}
                            else Toast(UiIcon.Warning,Say("주변에 빈 택시가 없습니다","No free taxis nearby"));
                        }
                        else{cityLife?.LeaveCab();Toast(UiIcon.Mark,Say("택시 호출을 취소했습니다","Taxi cancelled"));}
                    }
                    break;
                }
                case PhoneApp.Radio:
                {
                    int rows=1+radio.Stations.Count;
                    if(phone.Moves(key,rows))return;
                    if(key==PhoneKey.Select)
                    {
                        PrepareRadio();
                        if(phone.Focus==0)
                        {
                            phoneRadio=!phoneRadio;
                            if(phoneRadio&&!radio.On){MusicOff();phoneMusic=false;radio.Press();}
                            else if(!phoneRadio&&radio.On)radio.Press();
                        }
                        else
                        {
                            int idx=phone.Focus-1;
                            if(idx>=0&&idx<radio.Stations.Count)
                            {
                                phoneRadio=true;MusicOff();phoneMusic=false;
                                radio.Pick(radio.Stations[idx].Address);
                                if(!radio.On)radio.Press();
                                if(gameSettings!=null){gameSettings.LastStation=radio.Station.Address;MarkMenuDirty();}
                            }
                        }
                    }
                    break;
                }
                case PhoneApp.Car:
                {
                    if(phone.Moves(key,6))return;
                    if(key==PhoneKey.Select)
                    {
                        switch(phone.Focus)
                        {
                            case 0:TurnKey();Toast(UiIcon.Mark,controls.EngineOn?Say("원격 시동 켜짐","Remote engine started"):Say("원격 시동 꺼짐","Remote engine off"));break;
                            case 1:controls.ToggleHazards();Toast(UiIcon.Mark,Say("비상등 전환","Hazards toggled"));break;
                            case 2:SwitchHeadlamps();Toast(UiIcon.Mark,Say("전조등 전환","Headlamps toggled"));break;
                            case 3:StartCoroutine(RemoteHorn());break;
                            case 4:StartPhoneCall(PhoneContact.Valet);break;
                            case 5:if(TownGoal("Car",out var at)&&GuideTo(at))Toast(UiIcon.Mark,Say("내 차까지 길안내 시작","Guiding to my car"));break;
                        }
                    }
                    break;
                }
                case PhoneApp.Clock:
                {
                    if(phone.Moves(key,4))return;
                    if(key==PhoneKey.Left&&phone.Focus==2)phone.Watch.Minutes=Math.Max(1,phone.Watch.Minutes-1);
                    else if(key==PhoneKey.Right&&phone.Focus==2)phone.Watch.Minutes=Math.Min(30,phone.Watch.Minutes+1);
                    else if(key==PhoneKey.Select)
                    {
                        if(phone.Focus==0)phone.Watch.Toggle();
                        else if(phone.Focus==1)phone.Watch.Lap();
                        else if(phone.Focus==2)phone.Watch.Minutes=phone.Watch.Minutes>=10?1:phone.Watch.Minutes+1;
                        else if(phone.Focus==3)phone.Watch.Count();
                    }
                    break;
                }
                case PhoneApp.Health:
                {
                    if(phone.Moves(key,2))return;
                    if(key==PhoneKey.Select)
                    {
                        if(phone.Focus==0)QuickBite();
                        else StartPhoneCall(PhoneContact.Rescue);
                    }
                    break;
                }
                case PhoneApp.Settings:
                {
                    if(phone.Moves(key,3))return;
                    if(key==PhoneKey.Select)
                    {
                        if(phone.Focus==0)phone.Silent=!phone.Silent;
                        else if(phone.Focus==1)phone.Wallpaper=(phone.Wallpaper+1)%4;
                        else if(phone.Focus==2&&cityLife!=null)
                        {
                            foreach(var c in new List<CityLife.Case>(cityLife.Cases))
                                foreach(CityLife.Service s in Enum.GetValues(typeof(CityLife.Service)))cityLife.CallOff(c,s);
                            Toast(UiIcon.Mark,Say("진행 중인 출동 요청을 취소했습니다","Cancelled active dispatch calls"));
                        }
                    }
                    break;
                }
            }
        }

        private System.Collections.IEnumerator RemoteHorn()
        {
            controls.Horn=true;yield return new WaitForSecondsRealtime(.35f);controls.Horn=false;
        }

        private void BankNote(string msg)
        {
            Toast(UiIcon.Mark,msg);
            phone.Message(PhoneContact.Bank,ContactName(PhoneContact.Bank),msg+" · "+Say("잔액 ","Balance ")+Won(wallet.Account));
        }

        private List<(string Name,TrafficVector At)> PhoneMapSpots()
        {
            var list=new List<(string,TrafficVector)>();
            if(TownGoal("Car",out var carAt))list.Add((Say("내 차","My car"),carAt));
            if(TownGoal("Home",out var homeAt))list.Add((Say("우리 집","Home"),homeAt));
            if(HasTown)
            {
                bool h=false,p=false,g=false;
                foreach(var s in SpatialCityVenues.All)
                {
                    if(!h&&s.Sort==SpatialCityVenues.Sort.Hospital){h=true;list.Add((Say("병원","Hospital"),new TrafficVector(s.Door.x,s.Door.z)));}
                    else if(!p&&s.Sort==SpatialCityVenues.Sort.Police){p=true;list.Add((Say("경찰서","Police station"),new TrafficVector(s.Door.x,s.Door.z)));}
                    else if(!g&&s.Sort==SpatialCityVenues.Sort.Garage){g=true;list.Add((Say("정비소","Workshop"),new TrafficVector(s.Door.x,s.Door.z)));}
                }
            }
            return list;
        }

        private List<(string Name,string Info,TrafficVector At)> PhoneTransitRows()
        {
            var list=new List<(string,string,TrafficVector)>();
            if(cityLife==null||!HasTown)return list;
            var me=FootMap;
            var stops=new List<(double D,BusStops.Stop S)>();
            foreach(var s in BusStops.All)stops.Add(((s.Kerb-me).Length,s));
            stops.Sort((a,b)=>a.D.CompareTo(b.D));
            for(int i=0;i<Math.Min(4,stops.Count);i++)
            {
                var s=stops[i].S;string info="";
                foreach(int k in s.Lines)
                {
                    var l=BusStops.Lines[k];double due=cityLife.Due(l,l.Index(s),out _);
                    info+=(info==""?"":" · ")+l.Number+Say("번 "," ")+(due<0?Say("정차","Here"):due>1e8?"-":due<50?Say("곧","Soon"):Math.Ceiling(due/60)+Say("분","m"));
                }
                list.Add((BusStopName(s)+" ("+Far(stops[i].D)+")",info,s.Kerb));
            }
            if(MetroTrack.Current!=null)
            {
                var m=MetroTrack.Current;
                for(int i=0;i<Math.Min(3,m.Stops.Length);i++)
                {
                    var st=m.Stops[i];double since=m.Since(i,MetroNow);
                    double left=since<MetroLine.Stands?0:Math.Max(0,m.Round-since);
                    string eta=left<=1?Say("정차 중","At platform"):Math.Ceiling(left/60)+Say("분 후"," min");
                    list.Add((Say("지하철 ","Metro ")+MetroLine.Name(i,PlayerKorean),eta,new TrafficVector(st.Door.x,st.Door.z)));
                }
            }
            return list;
        }

        // ---- Camera viewfinder & photos ----

        private void CaptureCameraViewfinder()
        {
            if(drivingCamera==null||Application.isBatchMode)return;
            if(phoneCamTex==null)phoneCamTex=new RenderTexture(240,320,16,RenderTextureFormat.ARGB32){name="PhoneCam"};
            var prevTarget=drivingCamera.targetTexture;float prevFov=drivingCamera.fieldOfView;
            drivingCamera.targetTexture=phoneCamTex;
            drivingCamera.fieldOfView=Mathf.Clamp(58f/phoneCamZoom,20f,62f);
            drivingCamera.Render();
            drivingCamera.targetTexture=prevTarget;
            drivingCamera.fieldOfView=prevFov;
        }

        private void TakePhonePhoto()
        {
            EnsurePhoneClips();PlayPhoneClip(phoneShutter,.35f);phoneCamFlash=1;
            CaptureCameraViewfinder();
            if(phoneCamTex==null)return;
            var prev=RenderTexture.active;RenderTexture.active=phoneCamTex;
            var tex=new Texture2D(phoneCamTex.width,phoneCamTex.height,TextureFormat.RGB24,false){name="PhonePhoto"};
            tex.ReadPixels(new Rect(0,0,phoneCamTex.width,phoneCamTex.height),0,0);tex.Apply();
            RenderTexture.active=prev;
            phonePhotos.Insert(0,tex);if(phonePhotos.Count>16){Destroy(phonePhotos[phonePhotos.Count-1]);phonePhotos.RemoveAt(phonePhotos.Count-1);}
            try
            {
                string dir=System.IO.Path.Combine(Application.persistentDataPath,"PhonePhotos");
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,"IMG_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".png"),tex.EncodeToPNG());
            }
            catch{}
            Toast(UiIcon.Mark,Say("사진이 저장되었습니다","Photo saved"));
        }

        private void ReleasePhoneCamera()
        {
            if(phoneCamTex!=null){phoneCamTex.Release();Destroy(phoneCamTex);phoneCamTex=null;}
            foreach(var p in phonePhotos)if(p!=null)Destroy(p);
            phonePhotos.Clear();
        }

        // ---- App Drawing ----

        private void DrawPhoneApp(float sx,float sy,float sw,float sh)
        {
            float slide=(float)((1-phone.Pushed.At)*phone.PushFrom*sw*.35);
            float x=sx+slide,y=sy+34,w=sw,h=sh-50;
            // App header bar.
            UiLabel(Scaled(x+14,y,w-28,26),AppName(phone.App),menuCard,UiText);
            UiBox(x+12,y+28,w-24,1,new Color(1,1,1,.10f),0);
            float bodyY=y+34,bodyH=h-34;

            switch(phone.App)
            {
                case PhoneApp.Phone:DrawAppPhone(x,bodyY,w,bodyH);break;
                case PhoneApp.Messages:DrawAppMessages(x,bodyY,w,bodyH);break;
                case PhoneApp.Maps:DrawAppMaps(x,bodyY,w,bodyH);break;
                case PhoneApp.Music:DrawAppMusic(x,bodyY,w,bodyH);break;
                case PhoneApp.Camera:DrawAppCamera(x,bodyY,w,bodyH);break;
                case PhoneApp.Photos:DrawAppPhotos(x,bodyY,w,bodyH);break;
                case PhoneApp.Bank:DrawAppBank(x,bodyY,w,bodyH);break;
                case PhoneApp.Transit:DrawAppTransit(x,bodyY,w,bodyH);break;
                case PhoneApp.Taxi:DrawAppTaxi(x,bodyY,w,bodyH);break;
                case PhoneApp.Radio:DrawAppRadio(x,bodyY,w,bodyH);break;
                case PhoneApp.Car:DrawAppCar(x,bodyY,w,bodyH);break;
                case PhoneApp.Weather:DrawAppWeather(x,bodyY,w,bodyH);break;
                case PhoneApp.Clock:DrawAppClock(x,bodyY,w,bodyH);break;
                case PhoneApp.Health:DrawAppHealth(x,bodyY,w,bodyH);break;
                case PhoneApp.Calculator:DrawAppCalc(x,bodyY,w,bodyH);break;
                case PhoneApp.Blocks:DrawAppBlocks(x,bodyY,w,bodyH);break;
                case PhoneApp.Settings:DrawAppSettings(x,bodyY,w,bodyH);break;
            }
        }

        private bool DrawPhoneRow(float x,float y,float w,float h,string title,string sub,bool sel,Color? accent=null)
        {
            UiBox(x+10,y,w-20,h,sel?(accent??UiMark):new Color(1,1,1,.07f),10);
            UiLabel(Scaled(x+18,y+(sub==""?0:4),w-36,sub==""?h:18),Fit(title,menuSmall,w-36),menuSmall,UiText);
            if(sub!="")UiLabel(Scaled(x+18,y+21,w-36,16),Fit(sub,unitLeft,w-36),unitLeft,sel?new Color(1,1,1,.85f):UiMuted);
            if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&Scaled(x+10,y,w-20,h).Contains(Event.current.mousePosition)){Event.current.Use();return true;}
            return false;
        }

        private void DrawAppPhone(float x,float y,float w,float h)
        {
            float cy=y+4;
            UiLabel(Scaled(x+14,cy,w-28,16),Say("긴급 · 서비스 연락처","Services & Emergency"),unitLeft,UiMuted);cy+=20;
            for(int i=0;i<PhoneContacts.Length;i++)
            {
                var who=PhoneContacts[i];
                string num=who==PhoneContact.Police?"112":who==PhoneContact.Rescue?"119":who==PhoneContact.Tow?"1588-0911":who==PhoneContact.Valet?"1588-0114":"1588-8255";
                if(DrawPhoneRow(x,cy,w,40,ContactName(who),num,phone.Focus==i,new Color(.16f,.68f,.34f)))StartPhoneCall(who);
                cy+=44;
            }
            if(phone.Recents.Count>0)
            {
                cy+=4;UiLabel(Scaled(x+14,cy,w-28,16),Say("최근 통화","Recent Calls"),unitLeft,UiMuted);cy+=18;
                for(int i=0;i<Math.Min(4,phone.Recents.Count);i++)
                {
                    var r=phone.Recents[i];int idx=PhoneContacts.Length+i;
                    if(DrawPhoneRow(x,cy,w,34,r.Name,r.Lasted>0?Clock(r.Lasted):Say("부재중/종료","Ended"),phone.Focus==idx))StartPhoneCall(r.With);
                    cy+=38;
                }
            }
        }

        private void DrawAppMessages(float x,float y,float w,float h)
        {
            if(phone.Page==0)
            {
                if(phone.Threads.Count==0){UiLabel(Scaled(x+14,y+24,w-28,24),Say("받은 메시지가 없습니다","No messages yet"),menuSmall,UiMuted);return;}
                float cy=y+6;
                for(int i=0;i<Math.Min(8,phone.Threads.Count);i++)
                {
                    var t=phone.Threads[i];string last=t.Lines.Count>0?t.Lines[t.Lines.Count-1].Text:"";
                    string label=t.Name+(t.Unread>0?" ("+t.Unread+")":"");
                    if(DrawPhoneRow(x,cy,w,44,label,last,phone.Focus==i))phone.Push(1,(int)t.With);
                    cy+=48;
                }
            }
            else
            {
                PhoneThread th=null;foreach(var t in phone.Threads)if((int)t.With==phone.Arg){th=t;break;}
                if(th==null)return;
                UiLabel(Scaled(x+14,y+2,w-28,20),th.Name,menuSmall,UiMark);
                float cy=y+28;int start=Math.Max(0,th.Lines.Count-6);
                var wrap=new GUIStyle(unitLeft){wordWrap=true,alignment=TextAnchor.UpperLeft};
                for(int i=start;i<th.Lines.Count;i++)
                {
                    var l=th.Lines[i];float bh=46;
                    UiBox(x+(l.Mine?36:12),cy,w-48,bh,l.Mine?UiMark:new Color(1,1,1,.10f),12);
                    UiLabel(Scaled(x+(l.Mine?44:20),cy+6,w-64,bh-10),l.Text,wrap,UiText);
                    cy+=bh+6;
                }
            }
        }

        private void DrawAppMaps(float x,float y,float w,float h)
        {
            if(CityMap)
            {
                var me=MapPlace;var up=MapForward;
                PaintTown(x+10,y+4,w-20,138,new Vector2((float)me.X,(float)me.Z),up,1.2f,false);
                UiOutline(x+10,y+4,w-20,138,new Color(1,1,1,.18f),10,1);
            }
            float cy=y+150;
            if(DrawPhoneRow(x,cy,w,36,Say("전체 지도 열기","Open full map"),Guiding?Say("안내 중 · ","Guiding · ")+Far(GuideLeft):Say("목적지 직접 선택","Pick any destination"),phone.Focus==0))
            {if(HasTown){phone.PutAway();OpenTownMap();}}
            cy+=42;
            var spots=PhoneMapSpots();
            for(int i=0;i<Math.Min(5,spots.Count);i++)
            {
                var s=spots[i];
                if(DrawPhoneRow(x,cy,w,36,s.Name,Far((s.At-FootMap).Length),phone.Focus==i+1))if(GuideTo(s.At))Toast(UiIcon.Mark,s.Name);
                cy+=40;
            }
        }

        private void DrawAppMusic(float x,float y,float w,float h)
        {
            var now=Music.Now;
            Album(x+w*.5f-52,y+10,104);
            var center=new GUIStyle(menuSmall){alignment=TextAnchor.MiddleCenter};
            UiLabel(Scaled(x+12,y+122,w-24,22),Fit(now==null||now.Title==""?Say("재생 중인 음악 없음","Nothing playing"):now.Title,center,w-24),center,UiText);
            UiLabel(Scaled(x+12,y+144,w-24,18),Fit(now==null?"":now.Artist,center,w-24),center,UiMuted);
            if(now!=null)Progress(now,x+18,y+170,w-36);
            float cy=y+190;
            string[] labels={phoneMusic?Say("스마트폰 음악 끄기","Phone music: ON"):Say("스마트폰 음악 켜기","Phone music: OFF"),now?.Playing==true?Say("일시정지","Pause"):Say("재생","Play"),Say("다음 곡","Next track"),Say("이전 곡","Previous track")};
            for(int i=0;i<labels.Length;i++)
            {
                if(DrawPhoneRow(x,cy,w,36,labels[i],"",phone.Focus==i,new Color(.90f,.24f,.36f)))
                {phone.Aim(i);HandleAppKey(PhoneKey.Select);}
                cy+=42;
            }
        }

        private void DrawAppCamera(float x,float y,float w,float h)
        {
            if(Event.current.type==EventType.Repaint)CaptureCameraViewfinder();
            var vr=Scaled(x+10,y+6,w-20,h-92);
            if(phoneCamTex!=null)GUI.DrawTexture(vr,phoneCamTex,ScaleMode.ScaleAndCrop,false);
            else UiBox(x+10,y+6,w-20,h-92,new Color(.04f,.04f,.05f),10);
            if(phoneCamFlash>0){phoneCamFlash=Mathf.Max(0,phoneCamFlash-Time.unscaledDeltaTime*4);UiBox(x+10,y+6,w-20,h-92,new Color(1,1,1,phoneCamFlash),10);}
            var st=new GUIStyle(unitLeft){alignment=TextAnchor.MiddleCenter};
            UiLabel(Scaled(x+10,y+h-80,w-20,18),$"Zoom {phoneCamZoom:F1}x  ·  "+Say("저장된 사진 ","Photos: ")+phonePhotos.Count,st,UiMuted);
            // Shutter button.
            UiOutline(x+w*.5f-26,y+h-56,52,52,Color.white,26,2.5f);
            UiBox(x+w*.5f-21,y+h-51,42,42,Color.white,21);
            if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&Scaled(x+w*.5f-26,y+h-56,52,52).Contains(Event.current.mousePosition)){Event.current.Use();TakePhonePhoto();}
        }

        private void DrawAppPhotos(float x,float y,float w,float h)
        {
            if(phonePhotos.Count==0){UiLabel(Scaled(x+14,y+24,w-28,24),Say("촬영한 사진이 없습니다","No photos taken yet"),menuSmall,UiMuted);return;}
            if(phone.Page==1&&phone.Arg>=0&&phone.Arg<phonePhotos.Count)
            {
                GUI.DrawTexture(Scaled(x+10,y+8,w-20,h-56),phonePhotos[phone.Arg],ScaleMode.ScaleToFit,false);
                UiLabel(Scaled(x+14,y+h-38,w-28,20),Say("X 키로 삭제 · 뒤로 가기","Press X to delete · Back"),unitLeft,UiMuted);
                return;
            }
            float pad=10,gap=6,cell=(w-pad*2-gap*2)/3f;
            for(int i=0;i<Math.Min(12,phonePhotos.Count);i++)
            {
                int r=i/3,c=i%3;float px=x+pad+c*(cell+gap),py=y+6+r*(cell+gap);
                if(phone.Focus==i)UiBox(px-2,py-2,cell+4,cell+4,UiMark,6);
                GUI.DrawTexture(Scaled(px,py,cell,cell),phonePhotos[i],ScaleMode.ScaleAndCrop,false);
                if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&Scaled(px,py,cell,cell).Contains(Event.current.mousePosition)){Event.current.Use();phone.Push(1,i);}
            }
        }

        private void DrawAppBank(float x,float y,float w,float h)
        {
            UiBox(x+10,y+4,w-20,104,new Color(.10f,.32f,.68f),14);
            UiLabel(Scaled(x+20,y+12,w-40,18),Say("계좌 잔액","Account Balance"),unitLeft,new Color(1,1,1,.78f));
            UiLabel(Scaled(x+20,y+30,w-40,28),Won(wallet.Account),menuCard,Color.white);
            UiLabel(Scaled(x+20,y+62,w-40,18),Say("현금 ","Cash ")+Won(wallet.Cash)+"  ·  "+Say("교통카드 ","Transit ")+(transitCard<0?Say("없음","None"):Won(transitCard)),unitLeft,new Color(1,1,1,.85f));
            UiLabel(Scaled(x+20,y+82,w-40,18),Say("대출 ","Loan ")+Won(wallet.Loan),unitLeft,wallet.Loan>0?UiCaution:new Color(1,1,1,.7f));

            float cy=y+118;
            string[] ops={Say("현금 출금","Withdraw cash"),Say("현금 입금","Deposit cash"),Say("교통카드 충전","Top up transit card"),Say("대출 받기","Take loan"),Say("대출 상환","Repay loan")};
            string[] subs={"50,000원","50,000원","+10,000원","+500,000원",Won(wallet.Loan)};
            for(int i=0;i<ops.Length;i++)
            {
                if(DrawPhoneRow(x,cy,w,40,ops[i],subs[i],phone.Focus==i)){phone.Aim(i);HandleAppKey(PhoneKey.Select);}
                cy+=44;
            }
        }

        private void DrawAppTransit(float x,float y,float w,float h)
        {
            var items=PhoneTransitRows();
            if(items.Count==0){UiLabel(Scaled(x+14,y+24,w-28,24),Say("도시에서 실시간 시간표를 확인할 수 있습니다","Live timetable available in the city"),unitLeft,UiMuted);return;}
            float cy=y+4;
            for(int i=0;i<Math.Min(7,items.Count);i++)
            {
                if(DrawPhoneRow(x,cy,w,46,items[i].Name,items[i].Info,phone.Focus==i,new Color(.14f,.62f,.52f)))
                {if(GuideTo(items[i].At))Toast(UiIcon.Mark,items[i].Name);}
                cy+=50;
            }
        }

        private void DrawAppTaxi(float x,float y,float w,float h)
        {
            var cab=cityLife?.Cab;
            string state=cab==null?Say("호출된 택시가 없습니다","No active taxi")
                :cab.Now==CityLife.Ride.Comes?Say("택시가 이동 중입니다","Taxi is on the way")
                :cab.Now==CityLife.Ride.Waits?Say("택시가 도착해 대기 중입니다","Taxi has arrived and is waiting")
                :cab.Now==CityLife.Ride.Rides?Say("목적지로 이동 중입니다","Riding to destination")
                :Say("운행 완료","Ride finished");
            UiBox(x+10,y+6,w-20,84,new Color(.92f,.72f,.10f,.22f),14);
            UiLabel(Scaled(x+18,y+16,w-36,22),Say("벡터 콜택시","Vector Call Taxi"),menuSmall,new Color(1,.84f,.24f));
            var wrap=new GUIStyle(unitLeft){wordWrap=true,alignment=TextAnchor.UpperLeft};
            UiLabel(Scaled(x+18,y+42,w-36,40),state+(cab!=null?" · "+Far((cab.Car.Body.Position-FootMap).Length):""),wrap,UiText);
            float cy=y+102;
            if(DrawPhoneRow(x,cy,w,44,Say("현재 위치로 택시 호출","Call taxi here"),Say("기본요금 4,800원","Base fare 4,800 KRW"),phone.Focus==0,new Color(.82f,.62f,.08f))){phone.Aim(0);HandleAppKey(PhoneKey.Select);}
            cy+=50;
            if(DrawPhoneRow(x,cy,w,44,Say("호출 취소","Cancel request"),"",phone.Focus==1)){phone.Aim(1);HandleAppKey(PhoneKey.Select);}
        }

        private void DrawAppRadio(float x,float y,float w,float h)
        {
            float cy=y+4;
            if(DrawPhoneRow(x,cy,w,40,phoneRadio?Say("라디오 끄기","Radio: ON"):Say("라디오 켜기","Radio: OFF"),radio.On?RadioName:Say("꺼짐","Off"),phone.Focus==0,new Color(.82f,.34f,.18f))){phone.Aim(0);HandleAppKey(PhoneKey.Select);}
            cy+=46;
            int start=Math.Max(0,phone.Focus-5);
            for(int i=start;i<Math.Min(radio.Stations.Count,start+6);i++)
            {
                var s=radio.Stations[i];
                if(DrawPhoneRow(x,cy,w,40,s.Name(RadioKorean),s.Frequency!=""?s.Frequency+" MHz":"Internet",phone.Focus==i+1)){phone.Aim(i+1);HandleAppKey(PhoneKey.Select);}
                cy+=44;
            }
        }

        private void DrawAppCar(float x,float y,float w,float h)
        {
            UiBox(x+10,y+4,w-20,76,new Color(.16f,.22f,.32f),14);
            UiLabel(Scaled(x+18,y+12,w-36,20),carName+"  ·  "+(controls.EngineOn?Say("시동 켜짐","Running"):Say("시동 꺼짐","Off")),menuSmall,UiText);
            UiLabel(Scaled(x+18,y+34,w-36,18),Say("거리 ","Dist ")+Far(CarDistance)+"  ·  "+Say("연료 ","Fuel ")+Mathf.RoundToInt((float)(fuel.Litres/Math.Max(1,FuelTank.Capacity)*100))+"%",unitLeft,UiMuted);
            var dmg=Damage(out _);int cost=0;foreach(var d in dmg)cost+=d.Won;
            UiLabel(Scaled(x+18,y+54,w-36,18),dmg.Count>1?Say("수리 예상 ","Repair est. ")+Won(cost):Say("차량 상태 양호","Vehicle status OK"),unitLeft,dmg.Count>1?UiCaution:UiGood);
            float cy=y+88;
            string[] ops={Say("원격 시동 / 끄기","Remote start / stop"),Say("비상등 켜기 / 끄기","Toggle hazards"),Say("전조등 켜기 / 끄기","Toggle headlamps"),Say("경적 울리기 (차 위치 확인)","Honk horn"),Say("차량 호출 (대리 운전)","Summon car (Valet)"),Say("내 차로 길안내","Guide to my car")};
            for(int i=0;i<ops.Length;i++)
            {
                if(DrawPhoneRow(x,cy,w,38,ops[i],"",phone.Focus==i)){phone.Aim(i);HandleAppKey(PhoneKey.Select);}
                cy+=42;
            }
        }

        private void DrawAppWeather(float x,float y,float w,float h)
        {
            string sky=weather.Rain>.5f?Say("비","Rain"):weather.Rain>.05f?Say("이슬비","Light Rain"):Say("맑음","Clear");
            string tod=TimeOfDay==SpatialDaytime.Time.Night?Say("밤","Night"):TimeOfDay==SpatialDaytime.Time.Evening?Say("저녁","Evening"):Say("낮","Day");
            int temp=TimeOfDay==SpatialDaytime.Time.Night?11:TimeOfDay==SpatialDaytime.Time.Day?21:16;
            if(weather.Rain>.2f)temp-=3;
            UiBox(x+10,y+8,w-20,130,new Color(.16f,.44f,.78f,.55f),16);
            var center=new GUIStyle(menuTitle){alignment=TextAnchor.MiddleCenter};
            UiLabel(Scaled(x+10,y+24,w-20,48),$"{temp}°C",center,Color.white);
            var sub=new GUIStyle(menuCard){alignment=TextAnchor.MiddleCenter};
            UiLabel(Scaled(x+10,y+78,w-20,26),sky+"  ·  "+tod,sub,UiText);
            UiLabel(Scaled(x+10,y+106,w-20,20),Say("노면 습도 ","Road wetness ")+Mathf.RoundToInt((float)(weather.Wetness*100))+"%",new GUIStyle(unitLeft){alignment=TextAnchor.MiddleCenter},new Color(1,1,1,.85f));
            UiBox(x+10,y+150,w-20,70,new Color(1,1,1,.07f),12);
            UiLabel(Scaled(x+18,y+160,w-36,20),Say("강수량","Precipitation"),unitLeft,UiMuted);
            UiLabel(Scaled(x+18,y+182,w-36,24),Mathf.RoundToInt((float)(weather.Rain*100))+"%",menuCard,UiText);
        }

        private void DrawAppClock(float x,float y,float w,float h)
        {
            var wt=phone.Watch;
            var big=new GUIStyle(menuTitle){alignment=TextAnchor.MiddleCenter};
            UiBox(x+10,y+4,w-20,86,new Color(1,1,1,.07f),14);
            UiLabel(Scaled(x+10,y+12,w-20,18),Say("스톱워치","Stopwatch"),new GUIStyle(unitLeft){alignment=TextAnchor.MiddleCenter},UiMuted);
            UiLabel(Scaled(x+10,y+32,w-20,44),$"{(int)wt.Time/60:00}:{(int)wt.Time%60:00}.{(int)(wt.Time*10)%10}",big,UiText);
            float cy=y+98;
            if(DrawPhoneRow(x,cy,w,38,wt.Runs?Say("스톱워치 정지","Stop stopwatch"):Say("스톱워치 시작","Start stopwatch"),"",phone.Focus==0)){phone.Aim(0);HandleAppKey(PhoneKey.Select);}
            cy+=42;
            if(DrawPhoneRow(x,cy,w,38,wt.Runs?Say("랩 기록","Record lap"):Say("초기화","Reset"),wt.Laps.Count>0?Say("최근 랩 ","Last lap ")+Clock(wt.Laps[0]):"",phone.Focus==1)){phone.Aim(1);HandleAppKey(PhoneKey.Select);}
            cy+=48;
            UiBox(x+10,cy,w-20,68,new Color(1,1,1,.07f),14);
            UiLabel(Scaled(x+10,cy+8,w-20,18),Say("타이머","Timer"),new GUIStyle(unitLeft){alignment=TextAnchor.MiddleCenter},UiMuted);
            string tTxt=wt.Counts?Clock(wt.Left):$"{wt.Minutes:00}:00";
            UiLabel(Scaled(x+10,cy+26,w-20,36),tTxt,new GUIStyle(menuCard){alignment=TextAnchor.MiddleCenter},wt.Counts?UiMark:UiText);
            cy+=74;
            if(DrawPhoneRow(x,cy,w,36,Say("타이머 시간 설정","Timer minutes"),$"{wt.Minutes} "+Say("분 (좌/우 조절)","min (L/R)"),phone.Focus==2)){phone.Aim(2);HandleAppKey(PhoneKey.Select);}
            cy+=40;
            if(DrawPhoneRow(x,cy,w,36,wt.Counts?Say("타이머 취소","Cancel timer"):Say("타이머 시작","Start timer"),"",phone.Focus==3)){phone.Aim(3);HandleAppKey(PhoneKey.Select);}
        }

        private void DrawAppHealth(float x,float y,float w,float h)
        {
            float hp=Mathf.Clamp01((float)(wounds.Health/100.0));
            UiBox(x+10,y+6,w-20,100,new Color(.82f,.18f,.32f,.24f),14);
            UiLabel(Scaled(x+18,y+14,w-36,18),Say("체력 상태","Health"),unitLeft,new Color(1,.6f,.7f));
            UiLabel(Scaled(x+18,y+34,w-36,30),Mathf.RoundToInt((float)wounds.Health)+" / 100",menuCard,UiText);
            UiBox(x+18,y+72,w-36,10,new Color(1,1,1,.14f),5);
            UiBox(x+18,y+72,(w-36)*hp,10,hp>.5f?UiGood:UiCaution,5);
            UiLabel(Scaled(x+18,y+86,w-36,16),Say("식사 횟수: ","Meals eaten: ")+mealsEaten,unitLeft,UiMuted);
            float cy=y+118;
            if(DrawPhoneRow(x,cy,w,42,Say("가방에서 간식 먹기","Eat snack from bag"),Say("체력 회복","Restore health"),phone.Focus==0)){phone.Aim(0);HandleAppKey(PhoneKey.Select);}
            cy+=48;
            if(DrawPhoneRow(x,cy,w,42,Say("119 구급대 호출","Call 119 Ambulance"),Say("현장 응급 처치 요청","Request medical aid"),phone.Focus==1,new Color(.82f,.20f,.24f))){phone.Aim(1);HandleAppKey(PhoneKey.Select);}
        }

        private void DrawAppCalc(float x,float y,float w,float h)
        {
            var calc=phone.Calculator;
            var right=new GUIStyle(menuTitle){alignment=TextAnchor.MiddleRight};
            UiLabel(Scaled(x+14,y+18,w-28,48),calc.Text,right,Color.white);
            float pad=10,gap=6,cell=(w-pad*2-gap*3)/4f,gy=y+78;
            var center=new GUIStyle(menuCard){alignment=TextAnchor.MiddleCenter};
            for(int i=0;i<PhoneCalculator.Keys.Length;i++)
            {
                int r=i/4,c=i%4;float bx=x+pad+c*(cell+gap),by=gy+r*(cell+gap);
                bool op=c==3,top=r==0&&c<3,sel=i==calc.Pick;
                Color bg=sel?Color.white:op?new Color(.95f,.58f,.08f):top?new Color(.56f,.58f,.62f):new Color(.20f,.21f,.24f);
                UiBox(bx,by,cell,cell,bg,cell*.5f);
                UiLabel(Scaled(bx,by,cell,cell),PhoneCalculator.Keys[i],center,sel?Color.black:Color.white);
                if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&Scaled(bx,by,cell,cell).Contains(Event.current.mousePosition)){Event.current.Use();calc.Pick=i;calc.Press(PhoneCalculator.Keys[i]);PlayPhoneClip(phoneTap,.14f);}
            }
        }

        private void DrawAppBlocks(float x,float y,float w,float h)
        {
            var b=phone.Blocks;
            UiLabel(Scaled(x+14,y+4,w-28,22),Say("점수 ","Score ")+b.Score+"  ·  "+Say("최고 ","Best ")+b.Best,menuSmall,UiText);
            float pad=12,gap=6,board=w-pad*2,cell=(board-gap*5)/4f,by=y+34;
            UiBox(x+pad,by,board,board,new Color(.18f,.16f,.15f),12);
            var center=new GUIStyle(menuSmall){alignment=TextAnchor.MiddleCenter};
            for(int i=0;i<16;i++)
            {
                int r=i/4,c=i%4,v=b.Cells[i];
                float cx=x+pad+gap+c*(cell+gap),cy=by+gap+r*(cell+gap);
                Color bg=v==0?new Color(1,1,1,.08f):v==2?new Color(.82f,.76f,.68f):v==4?new Color(.84f,.72f,.56f):v==8?new Color(.92f,.58f,.34f):v==16?new Color(.94f,.46f,.26f):v==32?new Color(.94f,.36f,.24f):new Color(.92f,.76f,.24f);
                UiBox(cx,cy,cell,cell,bg,8);
                if(v>0)UiLabel(Scaled(cx,cy,cell,cell),v.ToString(),center,v<=4?new Color(.15f,.14f,.12f):Color.white);
            }
            UiLabel(Scaled(x+12,by+board+12,w-24,22),b.Over?Say("게임 오버 · A/Enter로 재시작","Game over · Select to restart"):Say("방향키로 숫자 블록을 합치세요","Slide tiles with D-pad / Arrows"),unitLeft,b.Over?UiCaution:UiMuted);
        }

        private void DrawAppSettings(float x,float y,float w,float h)
        {
            float cy=y+6;
            if(DrawPhoneRow(x,cy,w,44,Say("무음 모드","Silent mode"),phone.Silent?Say("켜짐 (벨소리·알림 끔)","ON"):Say("꺼짐","OFF"),phone.Focus==0)){phone.Aim(0);HandleAppKey(PhoneKey.Select);}
            cy+=50;
            if(DrawPhoneRow(x,cy,w,44,Say("배경화면 변경","Wallpaper"),Say("테마 #","Theme #")+(phone.Wallpaper%4+1),phone.Focus==1)){phone.Aim(1);HandleAppKey(PhoneKey.Select);}
            cy+=50;
            int active=cityLife!=null?cityLife.Cases.Count:0;
            if(DrawPhoneRow(x,cy,w,44,Say("출동 요청 모두 취소","Cancel active dispatch"),Say("진행 중: ","Active: ")+active,phone.Focus==2)){phone.Aim(2);HandleAppKey(PhoneKey.Select);}
            cy+=56;
            UiBox(x+10,cy,w-20,66,new Color(1,1,1,.06f),12);
            UiLabel(Scaled(x+18,cy+10,w-36,20),"VectorOS 1.0",menuSmall,UiText);
            UiLabel(Scaled(x+18,cy+34,w-36,20),Say("VECTOR LAB 모바일 시스템","VECTOR LAB Mobile System"),unitLeft,UiMuted);
        }
    }
}
#endif
