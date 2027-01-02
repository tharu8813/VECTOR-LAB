#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The seventeen apps. Most of them are a list: what it shows is written anew for every frame and every press from what is
    // true in the town, the car, the account and the body of the player, so nothing in them can be out of date.
    public sealed partial class RefinedSkinPreview
    {
        private sealed class PhoneRow
        {
            public string Title="",Sub="",Value="";public Color? Tint;public PhoneApp? Icon;public PhoneContact? Face;public Action Do;public Action<int> Side;public bool Toggle,On,Head,Goes;public int Unread;
            public bool Takes=>!Head&&(Do!=null||Side!=null);public float Tall=>Head?Title==""?18:40:Sub!=""?66:54;
        }
        private readonly List<PhoneRow> phoneRows=new List<PhoneRow>();
        // What stands over the list: how tall it is and who paints it.
        private float phoneTopTall;private Action<float> phoneTop;private string phoneTitle;private float phoneScroll;
        private RenderTexture phoneMap;private float phoneMapTall;private int phoneTopUp=10000,phoneMoney=50000;
        private static readonly PhoneContact[] PhoneServices={PhoneContact.Tow,PhoneContact.Valet,PhoneContact.Taxi,PhoneContact.Bank};
        private static string PhoneNumber(PhoneContact c)=>c==PhoneContact.Tow?"1588-0911":c==PhoneContact.Valet?"1588-0114":c==PhoneContact.Taxi?"1588-8255":c==PhoneContact.Bank?"1599-3000":"010-0000-0000";
        private void PHead(string title)=>phoneRows.Add(new PhoneRow{Head=true,Title=title});
        private PhoneRow PRow(string title,Action act,string value="",string sub=""){var r=new PhoneRow{Title=title,Sub=sub,Value=value,Do=act};phoneRows.Add(r);return r;}
        private void PTop(float tall,Action<float> paint){phoneTopTall=tall;phoneTop=paint;}

        private void FillApp()
        {
            phoneRows.Clear();phoneTopTall=0;phoneTop=null;phoneMapTall=0;var app=phone.App;phoneTitle=AppName(app);
            phoneDark=app==PhoneApp.Music||app==PhoneApp.Radio||app==PhoneApp.Clock||app==PhoneApp.Calculator||app==PhoneApp.Weather||app==PhoneApp.Camera||app==PhoneApp.Photos&&phone.Page==1;
            switch(app)
            {
                case PhoneApp.Phone:FillCalls();break;case PhoneApp.Messages:FillMessages();break;case PhoneApp.Maps:FillMaps();break;case PhoneApp.Music:FillMusic();break;case PhoneApp.Bank:FillBank();break;case PhoneApp.Transit:FillTransit();break;
                case PhoneApp.Taxi:FillTaxi();break;case PhoneApp.Radio:FillRadio();break;case PhoneApp.Car:FillCar();break;case PhoneApp.Weather:FillWeather();break;case PhoneApp.Clock:FillClock();break;case PhoneApp.Health:FillHealth();break;case PhoneApp.Settings:FillSettings();break;
            }
        }
        private PhoneRow PhoneFocused(){int i=0;foreach(var r in phoneRows)if(r.Takes&&i++==phone.Focus)return r;return null;}
        private int PhoneTaking{get{int n=0;foreach(var r in phoneRows)if(r.Takes)n++;return n;}}
        // What the third button does where one is; null when nothing.
        private string PhoneOther()
        {
            if(phone.Busy)return null;if(phone.Now!=PhoneOs.Screen.App)return phone.Banners.Count>0||phone.Missed.Count>0?Say("알림 보기","Open the news"):null;
            switch(phone.App){case PhoneApp.Messages:return phone.Page==1?Say("전화 걸기","Call"):null;case PhoneApp.Photos:return phone.Page==1?Say("삭제","Delete"):null;case PhoneApp.Blocks:return Say("새 게임","New game");case PhoneApp.Maps:return Guiding?Say("안내 끝내기","End guidance"):null;default:return null;}
        }
        private void HandleAppKey(PhoneKey key)
        {
            var app=phone.App;if(key==PhoneKey.Back){phone.Backs();return;}
            if(app==PhoneApp.Calculator){if(key==PhoneKey.Select){phone.Calculator.Press(PhoneCalculator.Keys[phone.Calculator.Pick]);phonePressed=motion.Now;}else phone.Calculator.Move(key);PhoneSound("Tap",.10f);return;}
            if(app==PhoneApp.Blocks){if(key==PhoneKey.Other||key==PhoneKey.Select&&phone.Blocks.Over){phone.Blocks.Restart();PhoneSound("Tap",.12f);}else if(phone.Blocks.Slide(key)){phone.Blocks.Moved=motion.Now;PhoneSound("Tap",.12f);}return;}
            if(app==PhoneApp.Photos){KeyInPhotos(key);return;}
            if(key==PhoneKey.Other){if(app==PhoneApp.Messages&&phone.Page==1){var who=(PhoneContact)phone.Arg;if(who<=PhoneContact.Bank)StartPhoneCall(who);}if(app==PhoneApp.Maps&&Guiding)guide.Stop();return;}
            FillApp();if(phone.Moves(key,PhoneTaking))return;var r=PhoneFocused();if(r==null)return;
            if(key==PhoneKey.Select){if(r.Do!=null){PhoneSound("Tap",.12f);phonePressed=motion.Now;r.Do();}else r.Side?.Invoke(1);}else if((key==PhoneKey.Left||key==PhoneKey.Right)&&r.Side!=null){PhoneSound("Tap",.10f);r.Side(key==PhoneKey.Right?1:-1);}
            FillApp();if(phone.Focus>=PhoneTaking)phone.Aim(Math.Max(0,PhoneTaking-1));
        }
        private float phonePressed=-9,phoneAppNextFill=-9;
        private PhoneApp phoneFillApp=(PhoneApp)(-1);private int phoneFillPage=-1,phoneFillArg=-1;
        private readonly List<(double D,BusStops.Stop S)> phoneTransitStops=new List<(double,BusStops.Stop)>();
        private readonly List<(double D,SpatialCityVenues.Site Site,List<MetroCall> Calls)> phoneTransitStations=new List<(double,SpatialCityVenues.Site,List<MetroCall>)>();
        private readonly HashSet<SpatialCityVenues.Site> phoneTransitSites=new HashSet<SpatialCityVenues.Site>();
        private readonly List<string> phoneTransitBadges=new List<string>();
        private void InvalidatePhoneApp(){phoneAppNextFill=-9;}
        private void OnAppLaunched(PhoneApp app)
        {
            InvalidatePhoneApp();phoneScroll=0;phone.Missed.RemoveAll(m=>m.App==app);if(app==PhoneApp.Camera)BeginShoot();if(app==PhoneApp.Photos)LoadPhotos();if(app==PhoneApp.Radio)PrepareRadio();if(app==PhoneApp.Music)Music.Awake=true;
        }

        // ---- Painting a page ----

        private void PrepareAppPictures()
        {
            if(phoneFillApp!=phone.App||phoneFillPage!=phone.Page||phoneFillArg!=phone.Arg||Time.unscaledTime>=phoneAppNextFill)
            {
                FillApp();phoneFillApp=phone.App;phoneFillPage=phone.Page;phoneFillArg=phone.Arg;phoneAppNextFill=Time.unscaledTime+.25f;
            }
            if(phoneMapTall<=0||!CityMap)return;int w=Mathf.RoundToInt(PhoneWide*ps),h=Mathf.RoundToInt(phoneMapTall*ps);if(phoneMap==null||phoneMap.width!=w||phoneMap.height!=h){if(phoneMap!=null)Destroy(phoneMap);phoneMap=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name="Phone map"};}
            float keep=menuScale;menuScale=ps;try{var me=DrawnPlace;var at=new Vector2((float)me.X,(float)me.Z);float metres=Below?.5f:.62f;var cab=cityLife?.Cab;if(phone.App==PhoneApp.Taxi&&cab!=null&&!cabAboard){var c=cab.Car.Body.Position;var there=new Vector2((float)c.X,(float)c.Z);metres=Mathf.Clamp((there-at).magnitude/300,.45f,2.2f);at=(at+there)*.5f;}
                var up=phone.App==PhoneApp.Taxi?Vector2.up:MapForward;Onto(phoneMap,()=>{PaintTown(0,0,PhoneWide,phoneMapTall,at,up,metres,false);if(phone.App==PhoneApp.Taxi&&cab!=null){var c=cab.Car.Body.Position;float x=PhoneWide*.5f+((float)c.X-at.x)/metres,y=phoneMapTall*.5f-((float)c.Z-at.y)/metres;UiRound(Scaled(x-13,y-13,26,26),new Color(.08f,.08f,.1f),13*menuScale);UiRound(Scaled(x-10.5f,y-10.5f,21,21),new Color(1,.78f,.14f),10.5f*menuScale);}});}
            finally{menuScale=keep;}
        }
        private void PaintApp()
        {
            pox=poy=0;PB(0,0,PhoneWide,PhoneTall,PhonePaper);float push=motion.Still?0:(float)((1-phone.Pushed.At)*phone.PushFrom);pox=push*PhoneWide*.9f;var app=phone.App;
            if(app==PhoneApp.Calculator){PaintCalculator();pox=0;return;}if(app==PhoneApp.Blocks){PaintBlocks();pox=0;return;}if(app==PhoneApp.Photos){PaintPhotos();pox=0;return;}if(app==PhoneApp.Camera){pox=0;return;}if(app==PhoneApp.Messages&&phone.Page==1){PaintThread();pox=0;return;}
            bool sub=phone.Page>0;float head=sub?100:112,y=head+phoneTopTall;
            // The list goes along so that what is in focus can be seen, with its neighbours.
            float at=y,from=0,to=0,end=y;int n=0;foreach(var r in phoneRows){if(r.Takes&&n++==phone.Focus){from=at;to=at+r.Tall;}at+=r.Tall;end=at;}
            float most=Mathf.Max(0,end-(PhoneTall-46)),want=phoneScroll;if(phone.Focus==0)want=0;else{if(to-want>PhoneTall-120)want=to-(PhoneTall-120);if(from-want<head+70)want=from-head-70;}want=Mathf.Clamp(want,0,most);phoneScroll=motion.Still?want:Mathf.Lerp(phoneScroll,want,1-Mathf.Exp(-14*Mathf.Min(Time.unscaledDeltaTime,.05f)));
            poy=-phoneScroll;if(!sub)PT(20,62,PhoneWide-40,44,phoneTitle,34,PhoneInk,TextAnchor.MiddleLeft,true);phoneTop?.Invoke(head);
            int focus=0;for(int i=0;i<phoneRows.Count;i++)
            {
                var r=phoneRows[i];if(r.Head){if(r.Title!="")PT(32,y+14,PhoneWide-64,22,r.Title,13.5f,PhoneSoft);y+=r.Tall;continue;}
                bool first=i==0||phoneRows[i-1].Head,last=i==phoneRows.Count-1||phoneRows[i+1].Head,here=r.Takes&&focus++==phone.Focus;if(y-phoneScroll>PhoneTall||y+r.Tall-phoneScroll<0){y+=r.Tall;continue;}PaintRow(r,y,first,last,here);y+=r.Tall;
            }
            poy=0;
            // The head of the page, over what is pushed under it.
            float under=sub?1:Mathf.Clamp01((phoneScroll-34)/18);if(under>0){var bar=phoneDark?new Color(.07f,.07f,.075f,.97f*under):new Color(.97f,.97f,.98f,.97f*under);PB(0,0,PhoneWide,98,bar);PB(0,97.4f,PhoneWide,.7f,new Color(PhoneInk.r,PhoneInk.g,PhoneInk.b,.18f*under));PT(90,56,PhoneWide-180,34,phoneTitle,17,new Color(PhoneInk.r,PhoneInk.g,PhoneInk.b,under),PMid,true);}
            if(sub)PaintBack(AppName(app));pox=0;
        }
        private void PaintBack(string to){PL(18,73,26,64,3,PhoneBlue);PL(18,73,26,82,3,PhoneBlue);PT(33,56,84,34,to,17,PhoneBlue);}
        private void PaintRow(PhoneRow r,float y,bool first,bool last,bool here)
        {
            const float x=16,w=PhoneWide-32;float h=r.Tall;var card=PhoneCard;PB(x,y,w,h,card,first||last?14:0);if(first&&!last)PB(x,y+h-15,w,15,card);if(last&&!first)PB(x,y,w,15,card);if(!last)PB(x+(r.Icon.HasValue||r.Face.HasValue?64:16),y+h-.8f,w-(r.Icon.HasValue||r.Face.HasValue?64:16),.8f,new Color(PhoneInk.r,PhoneInk.g,PhoneInk.b,.12f));
            var ink=r.Tint??PhoneInk;if(here){float blink=motion.Still?0:Mathf.Clamp01(1-(motion.Now-phonePressed)*5);PB(x+4,y+4,w-8,h-8,Color.Lerp(PhoneBlue,new Color(.45f,.72f,1),blink),11);ink=Color.white;}
            var soft=here?new Color(1,1,1,.82f):PhoneSoft;float left=x+16;if(r.Icon.HasValue){PhoneIcon(r.Icon.Value,x+14,y+h*.5f-18,36);left=x+62;}else if(r.Face.HasValue){PhoneFace(r.Face.Value,x+33,y+h*.5f,20);left=x+64;}
            float right=x+w-16;if(r.Unread>0){PB(right-24,y+h*.5f-11,24,22,here?Color.white:PhoneBlue,11);PT(right-24,y+h*.5f-11,24,21,r.Unread.ToString(),13,here?PhoneBlue:Color.white,PMid,true);right-=32;}
            if(r.Toggle){float on=motion.To("phoneSwitch"+r.Title,0,r.On?1:0,14);PB(right-51,y+h*.5f-15.5f,51,31,Color.Lerp(here?new Color(1,1,1,.35f):new Color(.47f,.47f,.50f,.32f),PhoneGreen,on),15.5f);PB(right-49+on*20,y+h*.5f-13.5f,27,27,Color.white,13.5f);right-=62;}
            else if(r.Goes){PL(right-6,y+h*.5f-6,right,y+h*.5f,2.2f,soft);PL(right-6,y+h*.5f+6,right,y+h*.5f,2.2f,soft);right-=16;}
            if(r.Side!=null&&here&&!r.Toggle){PL(right-4,y+h*.5f-6,right+2,y+h*.5f,2.4f,Color.white);PL(right-4,y+h*.5f+6,right+2,y+h*.5f,2.4f,Color.white);right-=16;}
            float value=r.Value==""?0:Mathf.Min(170,PWidth(r.Value,16)+4);if(value>0){PT(right-value,y,value,h,r.Value,16,soft,PEnd);right-=value+10;if(r.Side!=null&&here){PL(right+2,y+h*.5f-6,right-4,y+h*.5f,2.4f,Color.white);PL(right+2,y+h*.5f+6,right-4,y+h*.5f,2.4f,Color.white);right-=12;}}
            if(r.Sub==""){PT(left,y,right-left,h,r.Title,17,ink);return;}PT(left,y+9,right-left,26,r.Title,17,ink,TextAnchor.MiddleLeft,r.Unread>0);PT(left,y+34,right-left,22,r.Sub,14,soft);
        }
        private void PhoneMapPicture(float y,float tall)
        {
            if(phoneMap!=null&&CityMap)GUI.DrawTexture(PR(16,y,PhoneWide-32,tall),phoneMap,ScaleMode.ScaleAndCrop,false,0,Color.white,0,18*ps);else{PB(16,y,PhoneWide-32,tall,new Color(.80f,.84f,.80f),18);PT(16,y,PhoneWide-32,tall,Say("이 지역은 지도가 없습니다","No map of this place"),15,new Color(0,0,0,.5f),PMid);}
        }

        // ---- Calls and messages ----

        private string PhoneAgo(double when){double s=phone.Clock-when;return s<60?Say("방금","now"):s<3600?(int)(s/60)+Say("분 전"," min ago"):(int)(s/3600)+Say("시간 전"," h ago");}
        private void FillCalls()
        {
            PHead(Say("연락처","Contacts"));foreach(var c in PhoneServices){var who=c;PRow(ContactName(c),()=>StartPhoneCall(who),PhoneNumber(c)).Face=c;}
            if(phone.Recents.Count==0)return;PHead(Say("최근 통화","Recent"));for(int i=0;i<Math.Min(8,phone.Recents.Count);i++){var r=phone.Recents[i];var row=PRow(r.Name,()=>StartPhoneCall(r.With),PhoneAgo(r.When),r.Missed?Say("부재중 전화","Missed"):(r.Incoming?Say("받은 전화","Incoming"):Say("건 전화","Outgoing"))+(r.Lasted>0?"  ·  "+Clock(r.Lasted):""));row.Face=r.With;if(r.Missed)row.Tint=PhoneRed;}
        }
        private void FillMessages()
        {
            if(phone.Threads.Count==0){PTop(300,y=>PT(20,y+200,PhoneWide-40,30,Say("메시지가 없습니다","No messages"),17,PhoneSoft,PMid));return;}
            foreach(var t in phone.Threads){var with=t;var row=PRow(t.Name,()=>{phone.Push(1,(int)with.With);with.Unread=0;},PhoneAgo(t.Last),t.Lines.Count>0?t.Lines[t.Lines.Count-1].Text:"");row.Face=t.With;row.Unread=t.Unread;}
        }
        private void PaintThread()
        {
            PhoneThread t=null;foreach(var o in phone.Threads)if((int)o.With==phone.Arg)t=o;if(t==null)return;float foot=778;
            // From the last one upwards, for as long as there is room.
            for(int i=t.Lines.Count-1;i>=0&&foot>130;i--)
            {
                var l=t.Lines[i];float wide=Mathf.Min(262,PWidth(l.Text,16.5f)+4),tall=PHeight(l.Text,16.5f,wide),w=wide+28,h=tall+20,x=l.Mine?PhoneWide-16-w:16;foot-=h;PB(x,foot,w,h,l.Mine?PhoneBlue:new Color(.90f,.90f,.92f),19);PWrap(x+14,foot+10,wide+4,tall+4,l.Text,16.5f,l.Mine?Color.white:new Color(.05f,.05f,.06f));
                bool talk=i>0&&l.When-t.Lines[i-1].When<90;if(!talk){foot-=24;PT(0,foot,PhoneWide,20,PhoneAgo(l.When),12,PhoneSoft,PMid);}foot-=talk?5:12;
            }
            PB(0,0,PhoneWide,118,new Color(.97f,.97f,.98f,.97f));PB(0,117,PhoneWide,.8f,new Color(0,0,0,.16f));PaintBack("");PhoneFace(t.With,PhoneWide*.5f,72,19);PT(60,93,PhoneWide-120,20,t.Name,13.5f,PhoneInk,PMid);
            PRing(16,786,PhoneWide-32,36,new Color(0,0,0,.18f),18,1);PT(32,786,PhoneWide-64,35,(PhoneContact)phone.Arg<=PhoneContact.Bank?Say("답장 대신 전화를 걸 수 있습니다","You can call instead of writing back"):Say("답장할 수 없는 번호입니다","This number takes no replies"),14,PhoneSoft);
        }

        // ---- Getting about ----

        private void FillMaps()
        {
            phoneMapTall=300;PTop(312,y=>
            {
                PhoneMapPicture(y,300);if(!Guiding)return;PB(26,y+10,PhoneWide-52,56,new Color(.03f,.34f,.24f,.95f),14);float old=menuScale;menuScale=ps;DrawTurn(guide.Next,26+12+pox,y+20+poy,36,Color.white);menuScale=old;PT(86,y+14,PhoneWide-130,26,Far(guide.NextIn),20,Color.white,TextAnchor.MiddleLeft,true);PT(86,y+38,PhoneWide-130,22,Say("남은 거리 ","left ")+Far(GuideLeft)+"  ·  "+Minutes(guide.Seconds),14,new Color(1,1,1,.85f));
            });
            if(!HasTown){PHead(Say("목적지는 도시에서 고를 수 있습니다","Destinations are to be had in the city"));return;}
            PHead("");PRow(Say("큰 지도 열기","Open the large map"),()=>{PutPhone();OpenTownMap();}).Goes=true;var how=PRow(Say("가는 방법","How to go"),SwitchGuide,GuideKindName);how.Side=_=>SwitchGuide();
            if(Guiding)PRow(Say("안내 끝내기","End guidance"),()=>guide.Stop(),Far(GuideLeft)).Tint=PhoneRed;
            PHead(Say("가까운 곳","Nearby"));foreach(var g in TownGoals){if(g.Id=="Stop"||g.Id=="Car"&&ownCarAway)continue;var id=g.Id;PRow(g.Name,()=>{if(TownGoal(id,out var at)&&GuideTo(at)){phone.Aim(0);PhoneSay(PhoneApp.Maps,g.Name,Far(GuideLeft)+"  ·  "+Minutes(guide.Seconds)+Say(" · 안내를 시작합니다"," · guidance started"));}},g.Value);}
        }
        // Said by the telephone itself, not by a message.
        private void PhoneSay(PhoneApp app,string title,string text)=>phone.Notify(app,title,text);
        private void FillTransit()
        {
            PTop(112,y=>
            {
                // The card.
                PB(16,y,PhoneWide-32,100,new Color(.06f,.36f,.28f),18);for(int i=0;i<5;i++)PB(PhoneWide-150+i*22,y+10,8,80,new Color(1,1,1,.05f),4);PT(34,y+12,200,22,Say("교통카드","Transit card"),15,new Color(1,1,1,.8f));PT(34,y+38,280,44,transitCard<0?Say("카드 없음","No card"):Won(transitCard),30,Color.white,TextAnchor.MiddleLeft,true);
            });
            PHead("");if(transitCard<0)PRow(Say("모바일 카드 만들기","Get a mobile card"),()=>{if(PhonePays(CardPrice,Say("교통카드","Transit card"))){transitCard=0;PhoneSay(PhoneApp.Transit,Say("교통카드","Transit card"),Say("카드를 만들었습니다. 충전하면 바로 쓸 수 있습니다","Your card is ready. Top it up to use it"));}},Won(CardPrice));
            else{var r=PRow(Say("충전","Top up"),TopUp,Won(phoneTopUp));r.Side=w=>phoneTopUp=Step(phoneTopUp,w,5000,10000,20000,30000,50000);}
            if(!HasTown||cityLife==null){PHead(Say("도착 정보는 도시에서 볼 수 있습니다","Times are to be had in the city"));return;}
            var me=MapPlace;phoneTransitStops.Clear();foreach(var s in BusStops.All)phoneTransitStops.Add(((s.Kerb-me).Length,s));phoneTransitStops.Sort((a,b)=>a.D.CompareTo(b.D));
            for(int i=0;i<Math.Min(3,phoneTransitStops.Count);i++)
            {
                var s=phoneTransitStops[i].S;PHead(BusStopName(s)+"  ·  "+Far(phoneTransitStops[i].D));foreach(int k in s.Lines){var l=BusStops.Lines[k];double due=cityLife.Due(l,l.Index(s),out _);var next=l.Stops[(l.Index(s)+1)%l.Stops.Count];var row=PRow(l.Number+Say("번 버스"," bus"),()=>{if(GuideTo(s.Kerb))PhoneSay(PhoneApp.Maps,BusStopName(s),Say("정류장까지 안내합니다","The way to the stop"));},PhoneDue(due),Say("다음 정류장 ","next stop ")+BusStopName(next));if(due<50)row.Tint=PhoneRed;}
            }
            // Every line at its own nearest stop, wherever one is.
            PHead(Say("버스 노선","Bus lines"));foreach(var l in BusStops.Lines)
            {
                BusStops.Stop s=null;double least=double.MaxValue;foreach(var q in l.Stops){double d=(q.Kerb-me).Length;if(d<least){least=d;s=q;}}if(s==null)continue;var to=s;PRow(l.Number+Say("번 버스"," bus"),()=>{if(GuideTo(to.Kerb))PhoneSay(PhoneApp.Maps,BusStopName(to),Say("정류장까지 안내합니다","The way to the stop"));},PhoneDue(cityLife.Due(l,l.Index(s),out _)),BusStopName(s)+"  ·  "+Far(least));
            }
            // Every station, the nearest first, with each line and direction that stops there.
            phoneTransitStations.Clear();phoneTransitSites.Clear();foreach(var track in MetroTrack.All)foreach(var c in track.Calls)if(phoneTransitSites.Add(c.Site)){var d=c.Site.Door;phoneTransitStations.Add(((new TrafficVector(d.x,d.z)-me).Length,c.Site,MetroTrack.At(c.Site)));}phoneTransitStations.Sort((a,b)=>a.D.CompareTo(b.D));
            foreach(var (d,site,calls) in phoneTransitStations)
            {
                var to=new TrafficVector(site.Door.x,site.Door.z);int stop=calls[0].Station;string name=MetroLine.Name(stop,PlayerKorean);
                calls.Sort((a,b)=>a.Track.Line!=b.Track.Line?a.Track.Line-b.Track.Line:a.Way-b.Way);
                string badges="";if(MetroLine.Changes(stop)){phoneTransitBadges.Clear();foreach(var c in calls){string m=MetroLine.Mark(c.Track.Line);if(!phoneTransitBadges.Contains(m))phoneTransitBadges.Add(m);}badges=" ["+string.Join("·",phoneTransitBadges)+"]";}
                PHead(name+badges+"  ·  "+Far(d));
                foreach(var c in calls){double since=c.Since(MetroNow),due=since<MetroLine.Stands?-1:c.Track.Round-since;var row=PRow(MetroLine.Title(c.Track.Line,PlayerKorean)+" "+MetroLine.Way(c.Track.Line,c.Way,PlayerKorean),()=>{if(GuideTo(to))PhoneSay(PhoneApp.Maps,name,Say("역까지 안내합니다","The way to the station"));},PhoneDue(due),PlayerKorean?MetroLine.Name(c.Next,true)+" 방면":"towards "+MetroLine.Name(c.Next,false));if(due>=0&&due<50)row.Tint=PhoneRed;}
            }
        }
        private string PhoneDue(double due)=>due<0?Say("지금 정차 중","here now"):due>1e8?Say("운행 정보 없음","no service"):due<50?Say("곧 도착","soon"):Math.Ceiling(due/60)+Say("분 뒤"," min");
        private static int Step(int now,int way,params int[] of){int at=Array.IndexOf(of,now);return of[Mathf.Clamp(at+way,0,of.Length-1)];}
        private void TopUp()
        {
            if(transitCard+phoneTopUp>CardMost){PhoneSay(PhoneApp.Transit,Say("교통카드","Transit card"),Say("더 충전할 수 없습니다. 최대 ","The card is full. At most ")+Won(CardMost));return;}
            if(!PhonePays(phoneTopUp,Say("교통카드 충전","Transit card")))return;transitCard+=phoneTopUp;PhoneSay(PhoneApp.Transit,Say("교통카드","Transit card"),Won(phoneTopUp)+Say(" 충전 · 잔액 "," added · balance ")+Won(transitCard));
        }
        private bool PhonePays(int won,string at)
        {
            if(wallet.Pay(won)){phonePaidAt=at;spent+=won;PhoneSound("Tap",.12f);FootNoise(FootSound.Kind.Paid,.24f);return true;}PhoneSay(PhoneApp.Bank,Say("벡터은행","Vector Bank"),Say("잔액이 부족합니다","Not enough money"));return false;
        }
        private void FillTaxi()
        {
            var cab=cityLife?.Cab;if(!HasTown){PHead(Say("택시는 도시에서 부를 수 있습니다","Taxis are to be had in the city"));return;}
            if(phone.Page==1&&cab==null){FillTaxiTo();return;}
            if(cab!=null)
            {
                phoneMapTall=270;PTop(376,y=>
                {
                    PhoneMapPicture(y,270);bool there=cab.Now==CityLife.Ride.Waits,rides=cabAboard;PT(24,y+282,PhoneWide-48,34,rides?Say("목적지로 가는 중","On the way"):there?Say("택시가 도착했습니다","Your taxi is here"):Say("택시가 오고 있습니다","Your taxi is coming"),24,PhoneInk,TextAnchor.MiddleLeft,true);
                    PT(24,y+318,PhoneWide-48,24,rides?(cabName??"")+"  ·  "+Say("요금 ","fare ")+Won(CabFare(cab.Metres)):there?Say("차 옆에서 탑승 버튼을 누르세요","Stand beside it and get in"):CabMinutes(cab)+"  ·  "+Far((cab.Car.Body.Position-MapPlace).Length),16,PhoneSoft);PT(24,y+342,PhoneWide-48,22,Say("목적지  ","to  ")+(cabName??Say("지도에서 고르거나 타서 말하기","choose on the map or tell the driver")),15,PhoneSoft);
                });
                PHead("");if(cabAboard){PRow(Say("여기서 내려 주세요","Let me out here"),()=>{cityLife.StopCab();PhoneSay(PhoneApp.Taxi,ContactName(PhoneContact.Taxi),Say("세울 수 있는 곳에서 세워 드리겠습니다","I will stop where I can"));});return;}
                PRow(Say("택시까지 길 안내","The way to the taxi"),()=>{if(GuideTo(cab.Car.Body.Position))cabWay=guide.Goal;});PRow(Say("호출 취소","Cancel"),()=>{DropCab();phone.Aim(0);phone.Message(PhoneContact.Taxi,ContactName(PhoneContact.Taxi),Say("호출이 취소되었습니다.","Your taxi was cancelled."));}).Tint=PhoneRed;return;
            }
            PTop(64,y=>{PT(24,y,PhoneWide-48,30,Say("어디로 갈까요?","Where to?"),21,PhoneInk,TextAnchor.MiddleLeft,true);PT(24,y+30,PhoneWide-48,22,Say("기본요금 ","from ")+Won(4800)+Say(" · 도착하면 계좌에서 결제됩니다"," · paid from your account"),14,PhoneSoft);});
            PHead(Say("목적지","Destinations"));int n=0;foreach(var (name,at) in CabGoals()){int which=n++;PRow(name,()=>phone.Push(1,which),"≈ "+Won(CabFare((at-MapPlace).Length*1.35)),Far((at-MapPlace).Length)).Goes=true;}
            // Whoever would rather walk to one that waits.
            if(TownGoal("TaxiStand",out var row)){int waits=0;foreach(var r in cityLife.TaxiRows)if((r.At.Wait-row).Length<1)waits=r.Waiting;PHead(Say("가까운 승강장","The nearest stand"));PRow(PlaceName("TaxiStand",row),()=>{if(GuideTo(row)){phone.Aim(0);PhoneSay(PhoneApp.Maps,PlaceName("TaxiStand",row),Say("길 안내를 시작합니다","Directions started"));}},Say("대기 택시 ","taxis waiting: ")+waits+Say("대",""),Far((row-MapPlace).Length));}
        }
        private List<(string Name,TrafficVector At)> CabGoals()
        {
            var list=new List<(string,TrafficVector)>();if(!HasTown)return list;if(Guiding&&!GuidesToCab)list.Add((Say("지도에서 고른 곳","The place on the map"),guide.Goal));foreach(var g in TownGoals)if(g.Id!="Stop"&&g.Id!="TaxiStand"&&!(g.Id=="Car"&&ownCarAway)&&TownGoal(g.Id,out var at)&&(at-MapPlace).Length>70)list.Add((g.Name,at));return list;
        }
        private void FillTaxiTo()
        {
            var goals=CabGoals();if(phone.Arg>=goals.Count){phone.Pop();FillApp();return;}var (name,at)=goals[phone.Arg];double way=(at-MapPlace).Length*1.35;
            phoneMapTall=250;PTop(350,y=>{PhoneMapPicture(y+8,250);PT(24,y+270,PhoneWide-48,32,name,23,PhoneInk,TextAnchor.MiddleLeft,true);PT(24,y+304,PhoneWide-48,24,Say("예상 요금 ","about ")+Won(CabFare(way))+"  ·  "+Far(way),16,PhoneSoft);});
            PHead("");PRow(Say("여기로 택시 부르기","Call a taxi here"),()=>CallTaxi(name,at)).Tint=PhoneBlue;
        }

        // ---- Listening ----

        private void PaintPlay(float cx,float cy,float r,bool plays,Color back,Color ink){PB(cx-r,cy-r,2*r,2*r,back,r);if(plays){PB(cx-r*.34f,cy-r*.38f,r*.24f,r*.76f,ink,2);PB(cx+r*.10f,cy-r*.38f,r*.24f,r*.76f,ink,2);return;}for(int i=0;i<=10;i++){float t=i/10f;PL(cx-r*.26f+t*r*.58f,cy-r*.40f*(1-t),cx-r*.26f+t*r*.58f,cy+r*.40f*(1-t),r*.08f,ink);}}
        private void FillMusic()
        {
            PTop(476,y=>
            {
                var now=Music.Now;bool sounds=now!=null&&now.Playing;float size=motion.To("phoneAlbum",0,sounds?252:216,10),x=PhoneWide*.5f-size*.5f,at=y+134-size*.5f;float old=menuScale;menuScale=ps;PB(x-3,at+12,size+6,size,new Color(0,0,0,.5f),24);Album(x+pox,at+poy,size);menuScale=old;
                PT(24,y+280,PhoneWide-48,32,now==null||now.Title==""?Say("재생 중인 음악이 없습니다","Nothing is playing"):now.Title,23,Color.white,TextAnchor.MiddleLeft,true);PT(24,y+312,PhoneWide-48,24,now==null||now.Title==""?Say("컴퓨터의 음악 앱을 켜면 여기서 조작할 수 있습니다","Open a music app on this computer"):now.Artist,16,PhoneSoft);
                float share=now!=null&&now.Length>0?Clamp1(now.Now/now.Length):0;PB(24,y+352,PhoneWide-48,5,new Color(1,1,1,.2f),2.5f);PB(24,y+352,Mathf.Max(5,(PhoneWide-48)*share),5,Color.white,2.5f);if(now!=null&&now.Length>0){PT(24,y+360,90,20,Clock(now.Now),12.5f,PhoneSoft);PT(PhoneWide-114,y+360,90,20,Clock(now.Length),12.5f,PhoneSoft,PEnd);}
                float cy=y+424;for(int s=-1;s<=1;s+=2)for(int k=0;k<2;k++)for(int i=0;i<=8;i++){float t=i/8f,ax=PhoneWide*.5f+s*(92+k*15+t*14);PL(ax,cy-11*(1-t),ax,cy+11*(1-t),2.2f,Color.white);}PaintPlay(PhoneWide*.5f,cy,34,sounds,Color.white,Color.black);
            });
            var row=PRow(Music.Now?.Playing==true?Say("멈추기","Pause"):Say("재생","Play"),()=>{PlayOnPhone();Music.Do(MusicCommand.Toggle);},"◂◂   ▸▸".Length>0?Say("좌우로 곡 이동","left, right: songs"):"");row.Side=w=>{PlayOnPhone();Music.Do(w>0?MusicCommand.Next:MusicCommand.Back);};
            var keep=PRow(Say("걸을 때도 듣기","Go on while walking"),()=>{phoneMusic=!phoneMusic;if(phoneMusic)PlayOnPhone();});keep.Toggle=true;keep.On=phoneMusic;
        }
        // From the telephone: it goes on wherever the player walks, and the wireless is quiet.
        private void PlayOnPhone(){phoneMusic=musicOn=true;musicHeld=false;Music.Awake=true;if(radio.On)radio.Press();phoneRadio=false;}
        private void FillRadio()
        {
            PrepareRadio();bool on=phoneRadio&&radio.On;PTop(232,y=>
            {
                PB(16,y,PhoneWide-32,216,new Color(.15f,.09f,.24f),20);var tone=new Color(.72f,.52f,1);var st=radio.Station;PT(34,y+22,PhoneWide-68,24,on?Say("지금 듣는 방송","On air"):Say("꺼져 있음","Off"),14,new Color(1,1,1,.6f));PT(34,y+46,PhoneWide-68,36,st.Name(RadioKorean),25,Color.white,TextAnchor.MiddleLeft,true);
                PT(34,y+82,PhoneWide-68,24,!on?"":radio.Now==RadioStream.Condition.Playing?st.Frequency!=""?"FM "+st.Frequency+" MHz":Say("인터넷 방송","Internet"):radio.Now==RadioStream.Condition.Failed?Say("연결할 수 없습니다","No connection"):Say("주파수를 맞추는 중…","Tuning…"),16,tone);
                bool heard=on&&radio.Now==RadioStream.Condition.Playing;for(int i=0;i<30;i++){float t=heard?.16f+.84f*Mathf.Abs(Mathf.Sin(motion.Now*(2.6f+i%5*.7f)+i*1.9f)*Mathf.Sin(i*.45f+motion.Now)):.07f;PB(34+i*10.8f,y+190-66*t,6,66*t,Color.Lerp(tone,new Color(1,.55f,.75f),i/30f),3);}
            });
            var power=PRow(Say("라디오","Radio"),()=>{if(phoneRadio&&radio.On){radio.Press();phoneRadio=false;}else RadioOnPhone(null);});power.Toggle=true;power.On=on;PHead(Say("방송국","Stations"));
            for(int i=0;i<radio.Stations.Count;i++){var s=radio.Stations[i];bool here=on&&radio.Index==i;var r=PRow(s.Name(RadioKorean),()=>RadioOnPhone(s.Address),here?Say("재생 중","playing"):s.Frequency);if(here)r.Tint=new Color(.76f,.58f,1);}
        }
        private void RadioOnPhone(string address)
        {
            PrepareRadio();if(musicOn)MusicOff();phoneMusic=false;phoneRadio=true;if(address!=null&&radio.Station.Address!=address){int at=radio.Stations.FindIndex(s=>s.Address==address);if(at>=0)radio.Turn(at-radio.Index);if(gameSettings!=null){gameSettings.LastStation=address;MarkMenuDirty();}}if(!radio.On)radio.Press();
        }

        // ---- Money ----

        private readonly BankStatementLedger bankLedger=new BankStatementLedger();
        private string phonePaidAt{set{if(value==null)bankLedger.ClearPending();else bankLedger.TagNext(value);}}
        // Whatever moves on the account, wherever it was paid.
        private void StepBank()=>bankLedger.Step(phone.Clock,wallet,Say("입금","Paid in"),Say("결제","Payment"));
        private void FillBank()
        {
            PTop(166,y=>
            {
                PB(16,y,PhoneWide-32,154,new Color(.10f,.27f,.80f),20);PB(PhoneWide-170,y-0,154,154,new Color(1,1,1,.05f),77);PT(36,y+16,240,22,Say("벡터 입출금 통장","Vector account"),15,new Color(1,1,1,.8f));PT(36,y+42,PhoneWide-72,44,Won(wallet.Account),32,Color.white,TextAnchor.MiddleLeft,true);
                PT(36,y+98,140,20,Say("현금","Cash"),13,new Color(1,1,1,.7f));PT(36,y+116,150,24,Won(wallet.Cash),16.5f,Color.white,TextAnchor.MiddleLeft,true);PT(200,y+98,140,20,Say("대출","Loan"),13,new Color(1,1,1,.7f));PT(200,y+116,150,24,Won(wallet.Loan),16.5f,Color.white,TextAnchor.MiddleLeft,true);
            });
            PHead(Say("금액은 좌우로 고릅니다","Left and right choose the sum"));Action<int> sum=w=>phoneMoney=Step(phoneMoney,w,10000,50000,100000,300000,500000,1000000);
            var top=PRow(Say("교통카드 충전","Top up the transit card"),()=>{if(transitCard<0)phone.Open(PhoneApp.Transit);else TopUp();},transitCard<0?Say("카드 없음","no card"):Won(phoneTopUp),transitCard<0?"":Say("잔액 ","on it ")+Won(transitCard));if(transitCard>=0)top.Side=w=>phoneTopUp=Step(phoneTopUp,w,5000,10000,20000,30000,50000);
            var borrow=PRow(Say("대출 받기","Borrow"),()=>{phonePaidAt=Say("대출","Loan");if(!wallet.Borrow(phoneMoney)){phonePaidAt=null;PhoneSay(PhoneApp.Bank,Say("벡터은행","Vector Bank"),Say("대출 한도를 넘습니다","That is over your limit"));}},Won(phoneMoney),Say("한도 ","limit ")+Won(TownWallet.MostLoan));borrow.Side=sum;
            if(wallet.Loan>0)PRow(Say("대출 갚기","Repay"),()=>{phonePaidAt=Say("대출 상환","Loan repaid");if(wallet.Repay()<=0)phonePaidAt=null;},Won(Math.Min(wallet.Loan,wallet.Account)));
            PRow(Say("가까운 현금인출기","The nearest cash machine"),()=>{if(TownGoal("Machine",out var at)||TownGoal("Bank",out at)){if(GuideTo(at))PhoneSay(PhoneApp.Maps,Say("현금인출기","Cash machine"),Far(GuideLeft));}else PhoneSay(PhoneApp.Bank,Say("벡터은행","Vector Bank"),Say("가까운 곳에 없습니다","There is none nearby"));},"",Say("현금은 인출기에서 찾고 넣습니다","Cash is drawn and paid in there")).Goes=true;
            PHead(Say("거래 내역","Statement"));if(bankLedger.Entries.Count==0)PHead(Say("아직 거래가 없습니다","Nothing yet"));foreach(var e in bankLedger.Entries){var r=new PhoneRow{Title=e.At,Sub=PhoneAgo(e.When)+"  ·  "+Say("잔액 ","balance ")+Won(e.After),Value=(e.Won>0?"+":"−")+Won(Math.Abs(e.Won))};if(e.Won>0)r.Tint=PhoneBlue;phoneRows.Add(r);}
        }

        // ---- The car ----

        private bool CarReach()
        {
            if(ownCarAway){PhoneSay(PhoneApp.Car,AppName(PhoneApp.Car),Say("차가 이동 중이라 지금은 조작할 수 없습니다","Your car is on its way somewhere"));return false;}return spatialSession!=null;
        }
        private void FillCar()
        {
            var work=Damage(out bool shop);int sum=0;foreach(var w in work)sum+=w.Won;if(insured&&work.Count>1)sum=(sum+40000)/2/1000*1000;bool broken=work.Count>1;string name=CarCatalog.Find(carName) is CarKind kind?PlayerKorean?kind.Korean:kind.English:carName;
            PTop(228,y=>
            {
                PB(16,y,PhoneWide-32,216,new Color(.13f,.15f,.19f),20);PT(34,y+16,PhoneWide-68,34,name,24,Color.white,TextAnchor.MiddleLeft,true);PT(34,y+48,PhoneWide-68,22,ownCarAway?Say("이동 중","On its way"):(controls.EngineOn?Say("시동 켜짐","Engine on"):Say("주차됨","Parked"))+"  ·  "+Far(OwnFar),15,new Color(1,1,1,.65f));
                // Seen from the side, in its own colour, with what is lit.
                float cx=PhoneWide*.5f,cy=y+128;var paint=OwnTone;PB(cx-118,cy+27,236,9,new Color(0,0,0,.35f),4.5f);PL(cx-46,cy-20,cx-76,cy+4,12,paint);PL(cx-46,cy-21,cx+30,cy-21,10,paint);PL(cx+30,cy-20,cx+66,cy+4,12,paint);PB(cx-64,cy-17,122,22,paint,4);PB(cx-110,cy-1,220,28,paint,12);var pane=new Color(.42f,.56f,.68f);PL(cx-42,cy-14,cx-60,cy+0,7,pane);PB(cx-46,cy-16,40,17,pane,2);PB(cx+1,cy-16,32,17,pane,2);PL(cx+31,cy-12,cx+48,cy+0,6,pane);
                foreach(float w in new[]{-66f,66f}){PB(cx+w-19,cy+9,38,38-9,new Color(.03f,.03f,.035f),16);PB(cx+w-9,cy+17,18,18,new Color(.55f,.57f,.6f),9);}if(HeadlightsOn){for(int i=0;i<5;i++)PB(cx+104,cy+2-i*2,16+i*12,9+i*4,new Color(1,.95f,.7f,.12f),6);PB(cx+100,cy+3,10,8,new Color(1,.97f,.8f),3);}else PB(cx+100,cy+3,9,8,new Color(.8f,.83f,.86f),3);bool blink=controls.Hazards&&Mathf.Repeat(motion.Now*1.5f,1)<.5f;PB(cx-109,cy+4,8,8,blink?PhoneOrange:new Color(.6f,.08f,.08f),3);if(blink)PB(cx+92,cy+12,8,5,PhoneOrange,2);
                float fuelled=Clamp1(fuel.Litres/Math.Max(1,FuelTank.Capacity));PT(34,y+180,60,20,Say("연료","Fuel"),13.5f,new Color(1,1,1,.65f));PB(80,y+187,150,7,new Color(1,1,1,.16f),3.5f);PB(80,y+187,Mathf.Max(7,150*fuelled),7,fuelled<.15f?PhoneRed:PhoneGreen,3.5f);PT(236,y+180,PhoneWide-270,20,broken?Say("수리 필요","needs repair"):Say("상태 양호","in good order"),13.5f,broken?PhoneOrange:PhoneGreen,PEnd,true);
            });
            PHead("");var start=PRow(Say("원격 시동","Remote start"),()=>{if(CarReach())TurnKey();});start.Toggle=true;start.On=controls.EngineOn||controls.Cranking;var lamps=PRow(Say("전조등","Headlamps"),()=>{if(CarReach())SwitchLights();});lamps.Toggle=true;lamps.On=HeadlightsOn;var blinks=PRow(Say("비상등","Hazard lights"),()=>{if(CarReach())controls.ToggleHazards();});blinks.Toggle=true;blinks.On=controls.Hazards;
            PRow(Say("경적 울리기","Sound the horn"),()=>{if(CarReach())StartCoroutine(RemoteHorn());});var window=PRow(Say("창문","Windows"),()=>{if(CarReach())PhoneWindows(controls.Opening>.05f?-1:1);},controls.Opening>.95f?Say("열림","open"):controls.Opening<.05f?Say("닫힘","closed"):Mathf.RoundToInt(controls.Opening*100)+"%");window.Side=w=>{if(CarReach())PhoneWindows(-w);};
            PHead(Say($"드라이빙 의뢰 · Lv.{jobs.Career.RankIndex+1} {jobs.Career.RankTitle(true)}",$"Driving jobs · Lv.{jobs.Career.RankIndex+1} {jobs.Career.RankTitle(false)}"));
            if(CityMap)
            {
                if(jobs.Active)
                {
                    var cancelRow=PRow(Say("진행 중인 의뢰 취소","Cancel active job"),()=>{ToggleCityJob();PutPhone();},JobKindLabel(jobs.Kind),Say("진행 중 · 선택하면 취소합니다","Active · select to cancel"));
                    cancelRow.Tint=PhoneOrange;
                }
                else
                {
                    jobs.RefreshOffers(MapPlace);
                    foreach(var offer in jobs.Offers)
                    {
                        var o=offer;
                        string route=VenueLabel(o.Pickup)+" → "+VenueLabel(o.Dropoff);
                        PRow(JobKindLabel(o.Kind)+" · "+Far(o.LegMetres),()=>{StartCityJobOffer(o);PutPhone();},Won(o.BasePay),route);
                    }
                    PRow(Say("의뢰 목록 새로고침","Refresh job board"),()=>jobs.RefreshOffers(MapPlace,true),Say($"완료 {jobs.Career.JobsDone}건",$"Done {jobs.Career.JobsDone}"),jobs.Career.BestStreak>1?Say($"최고 {jobs.Career.BestStreak}연속 · 무사고 {jobs.Career.CleanKm} km",$"Best x{jobs.Career.BestStreak} · {jobs.Career.CleanKm} clean km"):Say("새로운 배달·택시·특송 의뢰를 받습니다","Generate fresh delivery, taxi & express offers"));
                }
                PRow(Say("가까운 주유소 길 안내","Guide to nearest fuel station"),()=>{var st=NearestStation(DrivingCenter);if(GuideTo(new TrafficVector(st.x,st.z)))PhoneSay(PhoneApp.Maps,Say("주유소","Fuel station"),Far(GuideLeft));},Mathf.RoundToInt((float)fuel.Share*100)+"%").Goes=true;
            }
            PHead("");PRow(Say("내 차로 길 안내","The way to my car"),()=>{if(CarReach()&&TownGoal("Car",out var at)&&GuideTo(at))PhoneSay(PhoneApp.Maps,Say("내 차","My car"),Far(GuideLeft));},Far(OwnFar));PRow(Say("여기로 가져오기","Bring it here"),AskValet,Won(ValetWon),ContactName(PhoneContact.Valet)).Face=PhoneContact.Valet;PRow(Say("정비소로 견인","Tow it to the garage"),AskTow,Won(TowWon),ContactName(PhoneContact.Tow)).Face=PhoneContact.Tow;
            if(broken){PHead(Say("수리 견적","Estimate")+"  "+Won(sum));foreach(var w in work)phoneRows.Add(new PhoneRow{Title=PlayerText("Mend."+w.Id)+(w.Count>1?" ×"+w.Count:""),Value=Won(w.Won)});if(shop&&!ownCarAway){int price=sum;PRow(Say("수리 맡기기","Have it repaired"),()=>{if(wallet.Account<price){PhoneSay(PhoneApp.Bank,Say("벡터은행","Vector Bank"),Say("잔액이 부족합니다","Not enough money"));return;}PutPhone();StartCoroutine(Mend(price));},Won(price)).Tint=PhoneBlue;}}
        }
        private System.Collections.IEnumerator RemoteHorn(){for(int i=0;i<2;i++){controls.Horn=phoneHorn=true;yield return new WaitForSecondsRealtime(.22f);controls.Horn=phoneHorn=false;yield return new WaitForSecondsRealtime(.16f);}}
        private bool phoneHorn;private int phoneWindows;private float phoneWindowsUntil;
        private void PhoneWindows(int way){if(controls.Supply==CarControls.Power.Off){PhoneSay(PhoneApp.Car,AppName(PhoneApp.Car),Say("시동을 먼저 켜 주세요","Start the engine first"));return;}phoneWindows=way;phoneWindowsUntil=Time.unscaledTime+(float)CarControls.WindowSeconds+.4f;}
        // The switches of the car are let go while its driver walks: what the telephone holds down is held here.
        private void HoldFromPhone(){if(foot==null)return;if(phoneHorn)controls.Horn=true;if(Time.unscaledTime<phoneWindowsUntil)for(int i=0;i<CarControls.Windows;i++)controls.HoldWindow(i,phoneWindows);}

        // ---- Small things ----

        // Degrees by the hour: coldest before sunrise, warmest in the afternoon, less in the rain.
        private float TownDegrees(double hour)=>(float)(15+6.5*Math.Cos((hour-14.5)/24*2*Math.PI))-weather.Rain*3.5f-weather.Cover*1.2f;
        private void FillWeather()
        {
            PTop(560,y=>
            {
                bool wet=weather.Raining,night=Hour<6||Hour>=20;PB(0,0,PhoneWide,PhoneTall+400,wet?new Color(.23f,.29f,.38f):night?new Color(.05f,.07f,.19f):new Color(.20f,.50f,.86f));for(int i=0;i<9;i++)PB(PhoneWide-40-(210-i*20),120-(210-i*20),2*(210-i*20),2*(210-i*20),new Color(1,1,1,.022f),240);
                PT(0,y-20,PhoneWide,34,spatialMap==SpatialMap.Seoul?Say("서율","Seoyul"):Say("현재 위치","Here"),28,Color.white,PMid);PT(0,y+14,PhoneWide,112,Mathf.RoundToInt(TownDegrees(Hour))+"°",96,Color.white,PMid,false,true);string sky=weather.Rain>.5f?Say("비","Rain"):wet?Say("약한 비","Light rain"):weather.Cover>.5f?Say("흐림","Cloudy"):night?Say("맑은 밤","Clear night"):Say("맑음","Clear");PT(0,y+124,PhoneWide,28,sky,20,new Color(1,1,1,.9f),PMid,true);
                PT(0,y+152,PhoneWide,26,Say("최고 ","H ")+Mathf.RoundToInt(TownDegrees(14.5))+"°   "+Say("최저 ","L ")+Mathf.RoundToInt(TownDegrees(2.5))+"°",17,new Color(1,1,1,.85f),PMid);PB(16,y+200,PhoneWide-32,152,new Color(1,1,1,.13f),18);PT(34,y+208,200,24,Say("앞으로 여섯 시간","The next six hours"),13.5f,new Color(1,1,1,.7f));PB(32,y+234,PhoneWide-64,.8f,new Color(1,1,1,.2f));
                for(int i=0;i<6;i++){double h=(Math.Floor(Hour)+i)%24;float x=22+i*58;PT(x,y+240,58,24,i==0?Say("지금","Now"):(int)h+Say("시",""),14.5f,Color.white,PMid,i==0);bool dark=h<6||h>=20;float cx=x+29,cy=y+286;if(wet){PB(cx-13,cy-6,26,11,Color.white,5.5f);PB(cx-7,cy-13,15,15,Color.white,7.5f);foreach(float d in new[]{-7f,0f,7f})PL(cx+d+1,cy+9,cx+d-2,cy+16,2,new Color(.5f,.8f,1));}else if(dark){PB(cx-10,cy-10,20,20,new Color(.98f,.93f,.72f),10);PB(cx-4,cy-13,19,19,new Color(.17f,.19f,.30f),9.5f);}else{PB(cx-8,cy-8,16,16,new Color(1,.85f,.25f),8);for(int k=0;k<8;k++){float t=k*45*Mathf.Deg2Rad;PL(cx+11*Mathf.Cos(t),cy+11*Mathf.Sin(t),cx+14*Mathf.Cos(t),cy+14*Mathf.Sin(t),2,new Color(1,.85f,.25f));}}PT(x,y+312,58,28,Mathf.RoundToInt(TownDegrees(h))+"°",17,Color.white,PMid,true);}
                void Box(float x,float by,string name,string value,string about){PB(x,by,171,142,new Color(1,1,1,.13f),18);PT(x+16,by+10,140,22,name,13.5f,new Color(1,1,1,.7f));PT(x+16,by+34,140,42,value,29,Color.white);PWrap(x+16,by+84,142,46,about,14,new Color(1,1,1,.88f));}
                Box(16,y+366,Say("강수","Rain"),Mathf.RoundToInt(weather.Rain*100)+"%",wet?umbrellaUsed!=null?Say("우산을 쓰고 있습니다","Your umbrella is up"):Say("우산을 챙기세요","Take an umbrella"):Say("비 소식이 없습니다","No rain about"));Box(203,y+366,Say("노면","Road"),Mathf.RoundToInt(weather.Wetness*100)+"%",weather.Wetness>.4f?Say("젖어서 미끄럽습니다. 천천히 달리세요","Wet and slippery. Drive slowly"):Say("말라 있습니다","It is dry"));
            });
        }
        private void FillClock()
        {
            var w=phone.Watch;PTop(330,y=>
            {
                PT(0,y-8,PhoneWide,84,PhoneTime,70,Color.white,PMid,false,true);PT(0,y+68,PhoneWide,24,PhoneDate,16,PhoneSoft,PMid);PT(24,y+112,200,24,Say("스톱워치","Stopwatch"),15,PhoneSoft);PT(24,y+134,PhoneWide-48,56,((int)w.Time/60).ToString("00")+":"+((int)w.Time%60).ToString("00")+"."+((int)(w.Time*100)%100).ToString("00"),46,w.Runs?PhoneGreen:Color.white,TextAnchor.MiddleLeft,false,true);
                for(int i=0;i<Math.Min(3,w.Laps.Count);i++)PT(250,y+116+i*24,116,24,Say("랩 ","Lap ")+(w.Laps.Count-i)+"   "+Clock(w.Laps[i]),14,PhoneSoft,PEnd);float all=w.Minutes*60,left=w.Counts?Clamp1(w.Left/all):1;PT(24,y+212,200,24,Say("타이머","Timer"),15,PhoneSoft);PT(24,y+234,PhoneWide-48,56,w.Counts?Clock(w.Left):w.Minutes+":00",46,w.Counts?PhoneOrange:Color.white,TextAnchor.MiddleLeft,false,true);PB(24,y+302,PhoneWide-48,6,new Color(1,1,1,.14f),3);PB(24,y+302,Mathf.Max(6,(PhoneWide-48)*left),6,PhoneOrange,3);
            });
            PRow(w.Runs?Say("스톱워치 멈춤","Stop"):Say("스톱워치 시작","Start"),()=>w.Toggle()).Tint=w.Runs?PhoneRed:PhoneGreen;PRow(w.Runs?Say("랩","Lap"):Say("재설정","Reset"),()=>w.Lap());PHead("");var m=PRow(Say("타이머 시간","Minutes"),null,w.Minutes+Say("분"," min"));m.Side=d=>{if(!w.Counts)w.Minutes=Mathf.Clamp(w.Minutes+d,1,60);};PRow(w.Counts?Say("타이머 취소","Cancel the timer"):Say("타이머 시작","Start the timer"),()=>w.Count()).Tint=w.Counts?PhoneRed:PhoneOrange;
        }
        private double phoneWalked;
        private void FillHealth()
        {
            PTop(296,y=>
            {
                PB(16,y,PhoneWide-32,284,Color.white,20);float health=Clamp1(wounds.Health/100),walked=Clamp1(phoneWalked/2500),fed=Clamp1(mealsEaten/3.0);var rings=new[]{(health,new Color(1,.20f,.38f)),(walked,new Color(.45f,.80f,.10f)),(fed,new Color(.05f,.70f,.90f))};
                for(int k=0;k<3;k++){float r=78-k*20;Vector2 On(float t)=>new Vector2(114+r*Mathf.Sin(t*2*Mathf.PI),y+110-r*Mathf.Cos(t*2*Mathf.PI));var c=rings[k].Item2;PRing(114-r-8,y+110-r-8,2*r+16,2*r+16,new Color(c.r,c.g,c.b,.18f),r+8,16);float to=Mathf.Max(.002f,motion.To("phoneRing",k,rings[k].Item1,5,0));int n=Mathf.Max(1,Mathf.CeilToInt(to*48));for(int i=0;i<n;i++){var a=On(to*i/n);var b=On(to*(i+1)/n);PL(a.x,a.y,b.x,b.y,16,c);}}
                void Say_(float at,string name,string value,Color c){PT(212,y+at,150,20,name,13.5f,PhoneSoft);PT(212,y+at+18,150,28,value,19,c,TextAnchor.MiddleLeft,true);}Say_(26,Say("몸 상태","Health"),Mathf.RoundToInt((float)wounds.Health)+"%",rings[0].Item2);Say_(80,Say("걸은 거리","Walked"),Far(phoneWalked),new Color(.34f,.62f,.05f));Say_(134,Say("식사","Meals"),mealsEaten+Say("번",""),new Color(.02f,.55f,.74f));
                PB(32,y+206,PhoneWide-64,.8f,new Color(0,0,0,.12f));PT(34,y+214,PhoneWide-68,26,wounds.Now==Wounds.Grade.None?Say("다친 곳이 없습니다","You are not hurt"):WoundName(),17,PhoneInk,TextAnchor.MiddleLeft,true);PT(34,y+240,PhoneWide-68,24,Say("걸음 수 약 ","about ")+((int)(phoneWalked/.72)).ToString("#,0")+Say("보"," steps"),14.5f,PhoneSoft);
            });
            PRow(Say("간식 먹기","Have a bite"),QuickBite,bag.FindAll(i=>i.Eaten).Count+Say("개 있음"," in the bag"));PRow(Say("가까운 병원 안내","The nearest hospital"),()=>{if(TownGoal("Hospital",out var at)&&GuideTo(at))PhoneSay(PhoneApp.Maps,Say("병원","Hospital"),Far(GuideLeft));}).Goes=true;
        }
        private void FillSettings()
        {
            var s=PRow(Say("무음 모드","Silent"),()=>phone.Silent=!phone.Silent);s.Toggle=true;s.On=phone.Silent;var p=PRow(Say("배경화면","Wallpaper"),()=>phone.Wallpaper=(phone.Wallpaper+1)%4,(phone.Wallpaper%4+1)+" / 4");p.Side=w=>phone.Wallpaper=(phone.Wallpaper+w+4)%4;
            PHead(Say("부른 사람들","Who you called"));int n=0;if(phoneCase!=null&&phoneCase.Open)foreach(var u in phoneCase.Units){n++;PRow(ContactName(PhoneContact.Tow),()=>{cityLife.CallOff(phoneCase);PhoneSay(PhoneApp.Phone,ContactName(PhoneContact.Tow),Say("출동을 취소했습니다","They were called off"));},u.Now==CityLife.Unit.Part.Out?PhoneDue(Math.Max(1,cityLife.Arrives(u))):Say("현장","at work"),u.Now==CityLife.Unit.Part.Out?Say("누르면 취소합니다","Select to call them off"):"");}if(n==0)phoneRows.Add(new PhoneRow{Title=Say("없음","Nobody")});
            PHead(Say("휴대폰 정보","About"));phoneRows.Add(new PhoneRow{Title=Say("이름","Name"),Value=Say("벡터 폰","VECTOR phone")});phoneRows.Add(new PhoneRow{Title=Say("소프트웨어","Software"),Value=Say("벡터OS 1.0","VectorOS 1.0")});phoneRows.Add(new PhoneRow{Title=Say("배터리","Battery"),Value=Mathf.RoundToInt(phonePower*100)+"%"});
        }
        private void PaintCalculator()
        {
            var c=phone.Calculator;const float cell=78,gap=12.5f,left=20;string text=c.Text;float size=text.Length>11?34:text.Length>8?48:68;PT(20,190,PhoneWide-44,40,c.Pending,26,new Color(1,1,1,.5f),PEnd);PT(16,232,PhoneWide-40,90,text,size,Color.white,PEnd,false,text.Length<13);
            for(int i=0;i<PhoneCalculator.Keys.Length;i++){float x=left+i%4*(cell+gap),y=344+i/4*(cell+gap);var tone=i%4==3?PhoneOrange:i<4?new Color(.65f,.65f,.66f):new Color(.20f,.20f,.21f);bool here=i==c.Pick;float lit=here&&!motion.Still?Mathf.Clamp01(1-(motion.Now-phonePressed)*5):0;PB(x,y,cell,cell,Color.Lerp(tone,Color.white,lit*.6f),cell*.5f);if(here)PRing(x-5,y-5,cell+10,cell+10,Color.white,cell,3);PT(x,y-2,cell,cell,PhoneCalculator.Keys[i],i%4==3?38:32,i<4&&i%4!=3?Color.black:Color.white,PMid);}
        }
        private static readonly Color[] PhoneTiles={new Color(.93f,.89f,.85f),new Color(.93f,.88f,.78f),new Color(.95f,.69f,.47f),new Color(.96f,.58f,.39f),new Color(.96f,.49f,.37f),new Color(.96f,.37f,.23f),new Color(.93f,.81f,.45f),new Color(.93f,.80f,.38f),new Color(.93f,.78f,.31f),new Color(.93f,.77f,.25f),new Color(.93f,.76f,.18f),new Color(.24f,.23f,.20f)};
        private void PaintBlocks()
        {
            var b=phone.Blocks;PB(0,0,PhoneWide,PhoneTall,new Color(.98f,.97f,.94f));var ink=new Color(.47f,.43f,.40f);PT(20,62,190,60,"2048",48,ink,TextAnchor.MiddleLeft,true);void Box(float x,string n,int v){PB(x,70,80,52,new Color(.73f,.68f,.63f),8);PT(x,74,80,18,n,12,new Color(.93f,.89f,.85f),PMid,true);PT(x,91,80,26,v.ToString(),19,Color.white,PMid,true);}Box(202,Say("점수","SCORE"),b.Score);Box(290,Say("최고","BEST"),b.Best);
            PT(20,134,PhoneWide-40,24,Say("같은 숫자를 합쳐 2048을 만드세요","Join the numbers to get 2048"),15,ink);PB(16,186,358,358,new Color(.73f,.68f,.63f),12);const float cell=76,gap=10.8f;
            for(int i=0;i<16;i++){float x=16+gap+i%4*(cell+gap),y=186+gap+i/4*(cell+gap);PB(x,y,cell,cell,new Color(.93f,.89f,.85f,.35f),7);int v=b.Cells[i];if(v==0)continue;int k=0;for(int t=v;t>2;t>>=1)k++;float pop=i==b.Fresh&&!motion.Still?UiMotion.Out((float)(motion.Now-b.Moved)*6):1,s=cell*(.3f+.7f*pop);PB(x+(cell-s)*.5f,y+(cell-s)*.5f,s,s,PhoneTiles[Mathf.Min(k,PhoneTiles.Length-1)],7);PT(x,y-1,cell,cell,v.ToString(),v<100?36:v<1000?29:23,v<=4?ink:Color.white,PMid,true);}
            if(b.Over){PB(16,186,358,358,new Color(.98f,.97f,.94f,.78f),12);PT(16,310,358,50,Say("게임 끝","Game over"),38,ink,PMid,true);PT(16,364,358,28,Say("선택 버튼으로 다시 시작","Select to play again"),17,ink,PMid);}
        }
    }
}
#endif
