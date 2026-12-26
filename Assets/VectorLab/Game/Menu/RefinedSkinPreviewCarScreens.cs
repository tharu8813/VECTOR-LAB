#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // The middle screens of the cars: each kind has a page of its own, in its own colours, that puts first what its driver
    // needs. All of them show the way, the music and the time; the first car keeps the page in RefinedSkinPreviewMusic.
    public sealed partial class RefinedSkinPreview
    {
        private readonly struct Paint5
        {
            public readonly Color Back,Card,Ink,Dim,Mark;
            public Paint5(Color back,Color card,Color ink,Color dim,Color mark){Back=back;Card=card;Ink=ink;Dim=dim;Mark=mark;}
        }
        private static Color Rgb(int hex,float a=1)=>new Color((hex>>16&255)/255f,(hex>>8&255)/255f,(hex&255)/255f,a);
        private static Paint5 Palette(ScreenDesign page)
        {
            switch(page)
            {
                case ScreenDesign.Cards:return new Paint5(Rgb(0x11151B),Rgb(0x232B36),Rgb(0xF2F5F8),Rgb(0x9BA8B8),Rgb(0x5AB0FF));
                case ScreenDesign.Bubbles:return new Paint5(Rgb(0x15204A),Rgb(0x2B3C86),Rgb(0xFFFFFF),Rgb(0xB8C4F2),Rgb(0xFF5FA2));
                case ScreenDesign.Tiny:return new Paint5(Rgb(0x1E1204),Rgb(0x3A2409),Rgb(0xFFB43A),Rgb(0xA66D1C),Rgb(0xFFD27A));
                case ScreenDesign.Wide:return new Paint5(Rgb(0x09090B),Rgb(0x1B1416),Rgb(0xF4EDED),Rgb(0x9A8789),Rgb(0xFF2D3A));
                case ScreenDesign.Family:return new Paint5(Rgb(0xE9E3D8),Rgb(0xFFFDF8),Rgb(0x2C2A27),Rgb(0x857D70),Rgb(0xE07A2F));
                case ScreenDesign.Tower:return new Paint5(Rgb(0x0B0A09),Rgb(0x1F1B17),Rgb(0xF5EFE6),Rgb(0xA3988A),Rgb(0xD9B36C));
                case ScreenDesign.Trail:return new Paint5(Rgb(0x10160E),Rgb(0x222C1D),Rgb(0xE9F0DF),Rgb(0x90A080),Rgb(0xFF8A1E));
                case ScreenDesign.Work:return new Paint5(Rgb(0x1A1D21),Rgb(0x32383F),Rgb(0xFFFFFF),Rgb(0xA9B2BC),Rgb(0xF5B301));
                case ScreenDesign.Race:return new Paint5(Rgb(0x000000),Rgb(0x18181A),Rgb(0xFFFFFF),Rgb(0x87878D),Rgb(0xE8FF2A));
                case ScreenDesign.North:return new Paint5(Rgb(0xC9D3CE),Rgb(0xDDE5E1),Rgb(0x22312C),Rgb(0x63776F),Rgb(0x1F7A5C));
                case ScreenDesign.Cab:return new Paint5(Rgb(0x07100B),Rgb(0x10241A),Rgb(0xD8FFE6),Rgb(0x6FA386),Rgb(0x33FF88));
                case ScreenDesign.Round:return new Paint5(Rgb(0x0E2A4F),Rgb(0x17406F),Rgb(0xFFFFFF),Rgb(0xA3C1E3),Rgb(0x49D0FF));
                default:return new Paint5(UiInk,UiPanel,UiText,UiMuted,UiMark);
            }
        }
        // Needles and marks of the instruments take the colour of the screen beside them.
        private Color DialMark{get{if(carView==null||carView.Style.Original)return UiMark;var page=carView.Style.Page;return page==ScreenDesign.Family?UiMark:page==ScreenDesign.North?Rgb(0x6FE0B8):Palette(page).Mark;}}
        private const float PointsPerMetre=1060;
        private Vector2 ScreenSize=>carView.Style.Original?new Vector2(360,180):new Vector2(Mathf.Round(carView.Style.ScreenWide*2*PointsPerMetre),Mathf.Round(carView.Style.ScreenHigh*2*PointsPerMetre));

        private readonly Dictionary<int,GUIStyle> screenStyles=new Dictionary<int,GUIStyle>();private float screenStyleSize;
        private Vector2 screenPull;private Vector3 screenVelocity;private float screenPullTime;private double screenPullTick;
        private GUIStyle Letter(int size,TextAnchor anchor,bool number,bool bold)
        {
            if(screenStyleSize!=menuScale){screenStyles.Clear();screenStyleSize=menuScale;}int key=size*64+(int)anchor*4+(number?2:0)+(bold?1:0);
            if(!screenStyles.TryGetValue(key,out var s)||s.font==null)
            {s=new GUIStyle(menuLabel){font=number?numberFont:menuFont,fontSize=Mathf.Max(7,Mathf.RoundToInt(size*menuScale)),alignment=anchor,fontStyle=bold?FontStyle.Bold:FontStyle.Normal};screenStyles[key]=s;}
            return s;
        }
        // Text of any size, cut where it would not fit.
        private void Write(float x,float y,float w,float h,string text,int size,Color color,TextAnchor anchor=TextAnchor.MiddleLeft,bool number=false,bool bold=false)
        {var s=Letter(size,anchor,number,bold);UiLabel(Scaled(x,y,w,h),Fit(text,s,w),s,color);}
        private string ClockNow{get{double h=(hour%24+24)%24;int m=(int)Math.Floor(h*60);return (m/60).ToString("00")+":"+(m%60).ToString("00");}}
        private string AirNow=>Math.Round(gameSettings.Mph?AirOutside*1.8+32:AirOutside).ToString("0",CultureInfo.InvariantCulture)+(gameSettings.Mph?"°F":"°C");
        private string TripNow=>(tripMetres/(gameSettings.Mph?1609.344f:1000)).ToString("F1",CultureInfo.InvariantCulture)+(gameSettings.Mph?" mi":" km");
        private string TripClock=>((int)tripSeconds/60)+":"+((int)tripSeconds%60).ToString("00");
        private string MeanNow{get{float unit=gameSettings.Mph?1609.344f:1000;return Mathf.RoundToInt(tripSeconds>1?tripMetres/tripSeconds*3600/unit:0)+" "+SpeedUnit;}}
        // Degrees from north, clockwise.
        private float Bearing{get{var f=DriveForward();return (Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg+360)%360;}}
        private static string Quarter(float degrees,bool korean){int i=Mathf.RoundToInt(degrees/45)%8;return (korean?new[]{"북","북동","동","남동","남","남서","서","북서"}:new[]{"N","NE","E","SE","S","SW","W","NW"})[i];}
        // What plays: a song, or a station of the radio.
        private bool Playing(out string title,out string by,out bool song)
        {
            song=musicOn;title=by="";
            if(musicOn){var now=Music.Now;title=now==null||now.Title==""?PlayerText("Music.None"):now.Title;by=now==null?"":now.Artist;return true;}
            if(radio.Speaking){var state=radio.Now;title=radio.Station.Name(RadioKorean);by=radio.Station.Frequency!=""&&state==RadioStream.Condition.Playing?radio.Station.Frequency+" MHz":PlayerText("Radio."+state);return true;}
            return false;
        }
        // The map in a part of the screen: drawn over its edges, which the rest of the page then covers.
        private void ScreenMap(float x,float y,float w,float h,float wide,float tall,in Paint5 c,float closer=1)
        {
            if(CityMap){var me=MapPlace;var up=MapForward;float metres=MapMetres(Mathf.Abs(DrivingForwardSpeed))*.95f*closer;PaintTown(x,y,w,h,new Vector2((float)me.X,(float)me.Z)+up*(h*.20f*metres),up,metres,false);}
            if(x>0)UiBox(0,0,x,tall,c.Back,0);if(x+w<wide)UiBox(x+w,0,wide-x-w,tall,c.Back,0);if(y>0)UiBox(x,0,w,y,c.Back,0);if(y+h<tall)UiBox(x,y+h,w,tall-y-h,c.Back,0);
            if(!CityMap){UiBox(x,y,w,h,c.Card,6);Rose(x+w*.5f,y+h*.5f,Mathf.Min(w,h)*.36f,c);}
        }
        private void Rose(float cx,float cy,float r,in Paint5 c)
        {
            float turn=Bearing;for(int k=0;k<24;k++){float a=(k*15-turn)*Mathf.Deg2Rad,q=k%6==0?.80f:.90f;Stroke(new Vector2(cx+Mathf.Sin(a)*r*q,cy-Mathf.Cos(a)*r*q)*menuScale,new Vector2(cx+Mathf.Sin(a)*r,cy-Mathf.Cos(a)*r)*menuScale,(k%6==0?2:1)*menuScale,k==0?c.Mark:c.Dim);}
            Write(cx-r,cy-r*.42f,r*2,r*.5f,Mathf.RoundToInt(turn)+"°",Mathf.Max(9,(int)(r*.42f)),c.Ink,TextAnchor.MiddleCenter,true);Write(cx-r,cy+r*.06f,r*2,r*.4f,Quarter(turn,PlayerKorean),Mathf.Max(8,(int)(r*.26f)),c.Dim,TextAnchor.MiddleCenter);
        }
        // Next turn with its distance; false when nobody asked for a way.
        private bool Next(float x,float y,float w,float h,in Paint5 c,bool big=false)
        {
            if(!Guiding)return false;float s=Mathf.Min(h,big?h:h*.9f);DrawTurn(guide.Next,x,y+(h-s)*.5f,s,c.Ink);Write(x+s+6,y,w-s-6,h*.58f,Far(guide.NextIn),Mathf.RoundToInt(h*.46f),c.Ink,TextAnchor.MiddleLeft,true,true);
            Write(x+s+6,y+h*.56f,w-s-6,h*.40f,Far(guide.Left)+" · "+Minutes(guide.Seconds),Mathf.Max(8,Mathf.RoundToInt(h*.27f)),c.Dim);return true;
        }
        private void Song(float x,float y,float w,float h,in Paint5 c,bool art=true)
        {
            if(!Playing(out string title,out string by,out bool song)){UiPicture(UiIcon.Silent,x,y+(h-h*.5f)*.5f,h*.5f,c.Dim);Write(x+h*.62f,y,w-h*.62f,h,Say("재생 중인 곡 없음","Nothing playing"),Mathf.Max(8,Mathf.RoundToInt(h*.27f)),c.Dim);return;}
            float left=0;if(art){if(song)Album(x,y,h);else{UiBox(x,y,h,h,c.Mark,h*.18f);UiPicture(UiIcon.Sound,x+h*.24f,y+h*.24f,h*.52f,c.Back);}left=h+7;}
            Write(x+left,y,w-left,h*.52f,title,Mathf.Max(8,Mathf.RoundToInt(h*.34f)),c.Ink,TextAnchor.MiddleLeft,false,true);Write(x+left,y+h*.45f,w-left,h*.36f,by,Mathf.Max(8,Mathf.RoundToInt(h*.25f)),c.Dim);
            var now=song?Music.Now:null;if(now!=null&&now.Length>0){UiBox(x+left,y+h-1,w-left,2f,new Color(c.Dim.r,c.Dim.g,c.Dim.b,.35f),1);UiBox(x+left,y+h-1,Mathf.Max(3,(w-left)*Mathf.Clamp01((float)(now.Now/now.Length))),2f,c.Mark,1);}
        }
        // The keys for the music while the hand is there, over the foot of every page.
        private void Keys(float wide,float tall,in Paint5 c)
        {
            if(!musicOn||Time.unscaledTime-screenTouched>=6)return;float h=Mathf.Min(44,tall*.34f),y=tall-h;UiBox(0,y,wide,h,c.Back,0);var now=Music.Now;float lit=touchWait>=0?0:Mathf.Clamp01(1-(Time.unscaledTime-screenTouched-DriverHabits.TouchAfter)*2.2f);
            for(int i=-1;i<=1;i++)
            {
                float cx=wide*.5f+i*wide*.29f,cy=y+h*.5f,s=h*.24f;bool here=i==touched&&lit>0;UiBox(cx-wide*.13f,y+3,wide*.26f,h-6,here?Color.Lerp(c.Card,c.Mark,lit):c.Card,h*.22f);var ink=here&&lit>.5f?c.Back:c.Ink;
                if(i==0&&now!=null&&now.Playing){UiBox(cx-s*.8f,cy-s,s*.55f,s*2,ink,1);UiBox(cx+s*.25f,cy-s,s*.55f,s*2,ink,1);continue;}
                float way=i==0?1:i;for(float t=0;t<1;t+=.08f)UiBox(cx+way*(t*s*1.5f-s*.75f)-(way<0?1.3f:0),cy-s*(1-t),1.5f,s*2*(1-t),ink,0);if(i!=0)UiBox(cx+i*s*.9f-1,cy-s,2.4f,s*2,ink,1);
            }
        }
        // How the car pulls: metres per second squared to the right and ahead, in g.
        private void FeelPull()
        {
            double tick=completed;if(tick==screenPullTick)return;var v=solver.Momentum()/SprungMass;float dt=(float)((tick-screenPullTick)/120);
            if(dt>0&&dt<.5f){var a=(v-screenVelocity)/dt/9.81f;var f=DriveForward();f.y=0;f.Normalize();var pull=new Vector2(a.x*f.z-a.z*f.x,a.x*f.x+a.z*f.z);screenPull=Vector2.Lerp(screenPull,Vector2.ClampMagnitude(pull,1.6f),1-Mathf.Exp(-dt*7));}else screenPull=Vector2.zero;
            screenVelocity=v;screenPullTick=tick;
        }

        private void DrawCarScreen(float wide,float tall)
        {
            var page=carView.Style.Page;if(page==ScreenDesign.First){DrawScreen(wide,tall);return;}
            var c=Palette(page);UiBox(0,0,wide,tall,c.Back,0);FeelPull();
            switch(page)
            {
                case ScreenDesign.Cards:CardsPage(wide,tall,c);break;case ScreenDesign.Bubbles:BubblesPage(wide,tall,c);break;case ScreenDesign.Tiny:TinyPage(wide,tall,c);break;case ScreenDesign.Wide:WidePage(wide,tall,c);break;
                case ScreenDesign.Family:FamilyPage(wide,tall,c);break;case ScreenDesign.Tower:TowerPage(wide,tall,c);break;case ScreenDesign.Trail:TrailPage(wide,tall,c);break;case ScreenDesign.Work:WorkPage(wide,tall,c);break;
                case ScreenDesign.Race:RacePage(wide,tall,c);break;case ScreenDesign.North:NorthPage(wide,tall,c);break;case ScreenDesign.Cab:CabPage(wide,tall,c);break;default:RoundPage(wide,tall,c);break;
            }
            Keys(wide,tall,c);
        }
        // Three cards under a line with the time.
        private void CardsPage(float w,float h,in Paint5 c)
        {
            float half=w*.50f;ScreenMap(8,28,half-12,h-36,w,h,c);UiOutline(8,28,half-12,h-36,c.Card,8,2);
            Write(12,4,80,20,ClockNow,14,c.Ink,TextAnchor.MiddleLeft,true,true);Write(w-90,4,80,20,AirNow,13,c.Dim,TextAnchor.MiddleRight,true);if(DefrosterState>0)UiPicture(UiIcon.Heat,w*.5f-7,6,15,c.Mark);
            float x=half+2,cw=w-half-10,ch=(h-42)*.5f;UiBox(x,28,cw,ch,c.Card,9);UiBox(x,34+ch,cw,ch,c.Card,9);
            if(!Next(x+9,36,cw-16,ch-16,c)){Write(x+10,33,cw-18,ch*.4f,PlayerText("Trip"),11,c.Mark);Write(x+10,28+ch*.40f,cw-18,ch*.5f,TripNow,19,c.Ink,TextAnchor.MiddleLeft,true);}
            Song(x+9,34+ch+9,cw-18,ch-18,c);
        }
        // Everything is round.
        private void BubblesPage(float w,float h,in Paint5 c)
        {
            float r=Mathf.Min(h*.36f,w*.205f),cy=h*.45f;Color[] fill={Rgb(0xFF5FA2),Rgb(0x36C5F0),Rgb(0xFFC24B)};for(int i=0;i<3;i++)UiBox(w*(.18f+.32f*i)-r,cy-r,r*2,r*2,fill[i],r);
            for(int i=0;i<3;i++)UiBox(w*(.18f+.32f*i)-r+4,cy-r+4,r*2-8,r*2-8,c.Back,r-4);
            float x=w*.18f;if(Guiding){DrawTurn(guide.Next,x-r*.36f,cy-r*.62f,r*.72f,c.Ink);Write(x-r,cy+r*.16f,r*2,r*.5f,Far(guide.NextIn),12,c.Ink,TextAnchor.MiddleCenter,true,true);}else{Write(x-r,cy-r*.46f,r*2,r*.6f,Mathf.RoundToInt(Bearing)+"°",15,c.Ink,TextAnchor.MiddleCenter,true,true);Write(x-r,cy+r*.12f,r*2,r*.42f,Quarter(Bearing,PlayerKorean),11,c.Dim,TextAnchor.MiddleCenter);}
            x=w*.5f;bool on=Playing(out string title,out string by,out bool song);if(song)Album(x-r*.52f,cy-r*.52f,r*1.04f);else UiPicture(on?UiIcon.Sound:UiIcon.Silent,x-r*.42f,cy-r*.42f,r*.84f,on?fill[1]:c.Dim);
            x=w*.82f;Write(x-r,cy-r*.56f,r*2,r*.7f,Mathf.RoundToInt((float)fuel.Share*100)+"%",16,c.Ink,TextAnchor.MiddleCenter,true,true);UiPicture(UiIcon.Fuel,x-7,cy+r*.16f,14,fill[2]);
            Write(10,h-27,w*.70f,22,on?title+(by!=""?"  ·  "+by:""):Guiding?Far(guide.Left)+" · "+Minutes(guide.Seconds):TripNow+"  ·  "+TripClock,12,c.Ink);Write(w-70,h-27,60,22,ClockNow,14,c.Mark,TextAnchor.MiddleRight,true,true);
        }
        // Amber letters, two lines, as in the cheapest radio.
        private void TinyPage(float w,float h,in Paint5 c)
        {
            UiOutline(4,4,w-8,h-8,c.Card,5,2);bool on=Playing(out string title,out string by,out _);Write(12,8,w*.5f,20,ClockNow,15,c.Ink,TextAnchor.MiddleLeft,true);Write(w*.5f,8,w*.5f-12,20,AirNow,13,c.Dim,TextAnchor.MiddleRight,true);UiBox(10,30,w-20,1.5f,c.Card,0);
            if(Guiding){DrawTurn(guide.Next,14,38,32,c.Ink);Write(56,36,w-66,36,Far(guide.NextIn),25,c.Mark,TextAnchor.MiddleLeft,true);}else Write(12,36,w-24,36,on?title:TripNow,on?19:26,c.Mark,TextAnchor.MiddleLeft,!on);
            Write(12,71,w-24,16,Guiding&&on?title:on?by:Guiding?Far(guide.Left)+" · "+Minutes(guide.Seconds):Say("주행 ","Trip ")+TripClock,11,c.Dim);
            UiPicture(UiIcon.Fuel,11,h-26,14,c.Ink);int lit=Mathf.CeilToInt((float)fuel.Share*14);float step=(w-44)/14;for(int i=0;i<14;i++)UiBox(30+i*step,h-23,step-2.5f,9,i<lit?c.Ink:c.Card,0);
        }
        // A band: the engine on the left, the way in the middle, the music on the right.
        private void WidePage(float w,float h,in Paint5 c)
        {
            float a=w*.30f,b=w*.36f;ScreenMap(a,0,b,h,w,h,c,1.05f);UiBox(a-1,0,2,h,c.Mark,0);UiBox(a+b-1,0,2,h,c.Mark,0);
            float rpm=(float)powertrain.EngineRpm,torque=Mathf.Max(0,(float)spatialSession.Car.EngineTorque(rpm))*Mathf.Clamp01(Mathf.Max(lastThrottle,lastReverse)),power=torque*rpm*Mathf.PI/30/735.5f;
            void Bar(int row,string name,string value,float share,in Paint5 q){float y=10+row*(h-14)/3;Write(12,y,60,15,name,10,q.Dim);Write(a-92,y,80,15,value,13,q.Ink,TextAnchor.MiddleRight,true);UiBox(12,y+17,a-24,5,q.Card,0);UiBox(12,y+17,(a-24)*Mathf.Clamp01(share),5,q.Mark,0);}
            Bar(0,Say("출력","Power"),Mathf.RoundToInt(power)+" PS",power/(float)(spatialSession.Car.PeakPower/735.5),c);Bar(1,Say("토크","Torque"),Mathf.RoundToInt(torque)+" Nm",torque/(float)spatialSession.Car.PeakTorque,c);Bar(2,Say("회전","Revs"),Mathf.RoundToInt(rpm/50)*50+"",rpm/6500,c);
            float x=a+b+12,cw=w-x-10;Write(x,6,cw,18,ClockNow,14,c.Ink,TextAnchor.MiddleRight,true);if(Guiding){Next(x,24,cw,40,c);Song(x,h-44,cw,34,c);}else{Song(x,34,cw,44,c);Write(x,h-26,cw,18,TripNow+"  ·  "+TripClock,11,c.Dim);}
        }
        // Bright, with great tiles that children can read from the back.
        private void FamilyPage(float w,float h,in Paint5 c)
        {
            float map=w*.40f;ScreenMap(8,8,map-8,h-16,w,h,c);UiOutline(7,7,map-6,h-14,c.Card,12,3);float x=map+8,cw=(w-x-14)*.5f,ch=(h-22)*.5f;
            void Tile(int i,int j,float wideness=1){UiBox(x+i*(cw+6),8+j*(ch+6),cw*wideness+(wideness>1?6:0),ch,Rgb(0xFFFDF8),12);}
            Tile(0,0,2);if(!Next(x+12,18,cw*2-12,ch-20,c)){Write(x+14,12,cw*2-20,ch*.42f,Say("오늘의 나들이","Our trip today"),13,c.Mark,TextAnchor.MiddleLeft,false,true);Write(x+14,8+ch*.42f,cw*2-20,ch*.5f,TripNow+"   "+TripClock,20,c.Ink,TextAnchor.MiddleLeft,true);}
            Tile(0,1);Tile(1,1);float y=14+ch;if(Playing(out _,out _,out _))Song(x+8,y+10,cw-14,ch-20,c,cw>120);else{UiPicture(UiIcon.Sound,x+cw*.5f-11,y+10,22,c.Mark);Write(x,y+34,cw,20,Say("음악","Music"),13,c.Ink,TextAnchor.MiddleCenter);}
            float q=x+cw+6;Write(q,y+6,cw,ch*.52f,ClockNow,22,c.Ink,TextAnchor.MiddleCenter,true,true);Write(q,y+ch*.52f,cw,ch*.4f,Say("바깥 ","Outside ")+AirNow,12,c.Dim,TextAnchor.MiddleCenter);
        }
        // Tall: the map above, cards below, the heating at the foot.
        private void TowerPage(float w,float h,in Paint5 c)
        {
            float map=h*.52f;ScreenMap(0,24,w,map-24,w,h,c,1.1f);Write(12,3,80,19,ClockNow,13,c.Ink,TextAnchor.MiddleLeft,true);Write(w-90,3,78,19,AirNow,12,c.Dim,TextAnchor.MiddleRight,true);
            if(Guiding){UiBox(8,31,w-16,44,new Color(c.Card.r,c.Card.g,c.Card.b,.94f),10);Next(16,34,w-32,38,c);}
            UiBox(8,map+7,w-16,54,c.Card,10);Song(16,map+14,w-32,40,c);float y=map+68;
            UiBox(8,y,w-16,34,c.Card,10);Write(18,y,w*.5f,34,TripNow,15,c.Ink,TextAnchor.MiddleLeft,true);Write(w*.5f,y,w*.5f-18,34,MeanNow,12,c.Dim,TextAnchor.MiddleRight,true);
            y=h-38;UiBox(0,y-4,w,1,c.Mark,0);foreach(int s in new[]{-1,1})Write(w*.5f+s*w*.33f-30,y,60,34,(s<0?"21":"22")+".0",17,c.Ink,TextAnchor.MiddleCenter,true);UiPicture(UiIcon.Heat,w*.5f-9,y+8,18,DefrosterState>0?c.Mark:c.Dim);
        }
        // How the car leans, which way it looks, and how steep it is.
        private void TrailPage(float w,float h,in Paint5 c)
        {
            // Compass strip.
            float at=Bearing;UiBox(0,0,w,26,c.Card,0);for(int d=-60;d<=60;d+=5){float deg=Mathf.Round((at+d)/5)*5,x=w*.5f+(deg-at)*w/120;int k=Mathf.RoundToInt(deg+360)%360;if(x<2||x>w-2)continue;if(k%45==0)Write(x-20,2,40,16,Quarter(k,PlayerKorean),12,k==0?c.Mark:c.Ink,TextAnchor.MiddleCenter,false,true);UiBox(x-.7f,k%15==0?18:21,1.4f,k%15==0?7:4,c.Dim,0);}UiBox(w*.5f-1,0,2,26,c.Mark,0);
            var pose=spatialSession.Rig.Attitude();float roll=(float)pose.RollDegrees,pitch=Mathf.Asin(Mathf.Clamp(pose.Forward.y,-1,1))*Mathf.Rad2Deg,r=h*.27f,cy=26+(h-26)*.42f;
            void Lean(float cx,float angle,string name,bool side,in Paint5 q)
            {
                for(int k=-6;k<=6;k++)foreach(int s in new[]{-1,1}){float a=k*7.5f*Mathf.Deg2Rad;Vector2 P(float d)=>new Vector2(cx+s*Mathf.Cos(a)*d,cy-Mathf.Sin(a)*d)*menuScale;Stroke(P(r*(k%2==0?.88f:.94f)),P(r),(k==0?2:1)*menuScale,Mathf.Abs(k)>=4?UiSerious:q.Dim);}
                float t=-angle*Mathf.Deg2Rad;Vector2 L(float x,float y)=>new Vector2(cx+x*Mathf.Cos(t)-y*Mathf.Sin(t),cy+x*Mathf.Sin(t)+y*Mathf.Cos(t))*menuScale;var line=q.Mark;float u=r*.62f,g=2.2f*menuScale;
                Stroke(L(-r*.84f,0),L(r*.84f,0),1.4f*menuScale,q.Ink);
                // The car from behind, or from the side.
                if(!side){Stroke(L(-u*.7f,-3),L(u*.7f,-3),g,line);Stroke(L(-u*.7f,-3),L(-u*.7f,-u*.55f),g,line);Stroke(L(u*.7f,-3),L(u*.7f,-u*.55f),g,line);Stroke(L(-u*.7f,-u*.55f),L(u*.7f,-u*.55f),g,line);Stroke(L(-u*.55f,-u*.55f),L(-u*.45f,-u),g,line);Stroke(L(u*.55f,-u*.55f),L(u*.45f,-u),g,line);Stroke(L(-u*.45f,-u),L(u*.45f,-u),g,line);}
                else{Stroke(L(-u,-4),L(u,-4),g,line);Stroke(L(-u,-4),L(-u,-u*.85f),g,line);Stroke(L(-u,-u*.85f),L(u*.25f,-u*.85f),g,line);Stroke(L(u*.25f,-u*.85f),L(u*.42f,-u*.45f),g,line);Stroke(L(u*.42f,-u*.45f),L(u,-u*.42f),g,line);Stroke(L(u,-u*.42f),L(u,-4),g,line);}
                Write(cx-r,cy+r*.30f,r*2,20,Mathf.RoundToInt(Mathf.Abs(angle))+"°",17,q.Ink,TextAnchor.MiddleCenter,true,true);Write(cx-r,cy+r*.30f+18,r*2,14,name,10,q.Dim,TextAnchor.MiddleCenter);
            }
            Lean(w*.26f,roll,Say("좌우 기울기","Roll"),false,c);Lean(w*.74f,pitch,Say("앞뒤 기울기","Pitch"),true,c);
            float y=h-36;UiBox(6,y,w-12,31,c.Card,5);if(!Next(12,y+2,w*.46f,27,c))Write(14,y,w*.5f,31,TripNow+"  "+ClockNow,13,c.Ink,TextAnchor.MiddleLeft,true);Song(w*.52f,y+3,w*.48f-14,25,c,false);
        }
        // Six great keys that can be hit with gloves on.
        private void WorkPage(float w,float h,in Paint5 c)
        {
            float top=h*.40f;ScreenMap(6,26,w*.52f-6,top,w,h,c);Write(10,3,80,20,ClockNow,14,c.Ink,TextAnchor.MiddleLeft,true,true);Write(w-100,3,90,20,AirNow,13,c.Dim,TextAnchor.MiddleRight,true);
            float x=w*.52f+6,cw=w-x-8;if(!Next(x,30,cw,top*.5f,c)){Write(x,28,cw,16,Say("주행 거리","Distance"),11,c.Dim);Write(x,42,cw,26,TripNow,20,c.Ink,TextAnchor.MiddleLeft,true,true);}Song(x,26+top*.58f,cw,top*.40f,c,false);
            var keys=new (UiIcon Icon,string Text,bool On)[]{(UiIcon.Lights,Say("등화","Lights"),HeadlightsOn),(UiIcon.Wipers,Say("와이퍼","Wipers"),controls.Wiping!=CarControls.Wipers.Off),(UiIcon.Hazards,Say("비상등","Hazards"),controls.LeftLit&&controls.RightLit),(UiIcon.Heat,Say("서리 제거","Defrost"),DefrosterState>0),(UiIcon.Sound,Say("소리","Audio"),musicOn||radio.Speaking),(UiIcon.Fuel,Mathf.RoundToInt((float)fuel.Share*100)+"%",fuel.Litres<FuelTank.Low)};
            float y0=34+top,kw=(w-12-10)/3,kh=(h-y0-10)/2;for(int i=0;i<6;i++){float kx=6+i%3*(kw+5),ky=y0+i/3*(kh+5);var k=keys[i];UiBox(kx,ky,kw,kh,k.On?c.Mark:c.Card,4);var ink=k.On?c.Back:c.Ink;UiPicture(k.Icon,kx+7,ky+(kh-18)*.5f,18,ink);Write(kx+30,ky,kw-32,kh,k.Text,12,ink,TextAnchor.MiddleLeft,false,true);}
        }
        // Gear, revs, and how the car pulls.
        private void RacePage(float w,float h,in Paint5 c)
        {
            float rpm=(float)powertrain.EngineRpm;for(int i=0;i<14;i++){float t=(i+1)/14f;bool on=rpm/6400>t-.03f;UiBox(8+i*(w-16)/14,7,(w-16)/14-2,11,on?t>.86f?UiSerious:t>.62f?c.Mark:Rgb(0x35E07A):c.Card,0);}
            string gear=powertrain.Gear<0?"R":powertrain.Gear==0?"N":powertrain.Gear.ToString(CultureInfo.InvariantCulture);Write(8,22,w*.42f,56,gear,50,c.Ink,TextAnchor.MiddleCenter,true,true);var v=solver.Momentum()/SprungMass;Write(w*.42f,26,w*.55f,32,Mathf.RoundToInt(new Vector2(v.x,v.z).magnitude*(gameSettings.Mph?2.2369f:3.6f)).ToString(),30,c.Ink,TextAnchor.MiddleRight,true);Write(w*.42f,56,w*.55f,14,SpeedUnit,10,c.Dim,TextAnchor.MiddleRight);
            float r=w*.30f,cx=w*.5f,cy=86+r;for(int k=1;k<=3;k++)UiOutline(cx-r*k/3,cy-r*k/3,r*2*k/3,r*2*k/3,k==3?c.Dim:c.Card,r*k/3,1);UiBox(cx-r,cy-.5f,r*2,1,c.Card,0);UiBox(cx-.5f,cy-r,1,r*2,c.Card,0);
            var p=Vector2.ClampMagnitude(screenPull/1.2f,1)*r;UiBox(cx-p.x-5,cy+p.y-5,10,10,c.Mark,5);Write(cx+r*.35f,cy+r*.62f,r,14,screenPull.magnitude.ToString("F1",CultureInfo.InvariantCulture)+" g",12,c.Ink,TextAnchor.MiddleRight,true);
            float y=cy+r+10;UiBox(8,y-3,w-16,1,c.Dim,0);if(!Next(8,y,w-16,32,c)){Write(8,y,w*.5f,16,Say("주행","Run"),10,c.Dim);Write(8,y+13,w-16,20,TripClock+"   "+TripNow,14,c.Ink,TextAnchor.MiddleLeft,true);}
            if(h-y>62)Song(8,h-30,w-16,25,c,false);
        }
        // Little on it, and much room between.
        private void NorthPage(float w,float h,in Paint5 c)
        {
            bool way=Guiding;if(way)ScreenMap(12,h*.44f,w-24,h*.30f,w,h,c);
            Write(16,12,w-32,44,ClockNow,38,c.Ink,TextAnchor.MiddleLeft,true);Write(16,54,w-32,18,AirNow+"  ·  "+PlayerText("Time."+TimeOfDay),12,c.Dim);if(!way)UiBox(16,78,26,2,c.Mark,1);
            if(way)Next(16,h*.44f-34,w-32,30,c);else{Write(16,90,w-32,16,Say("오늘 달린 길","Driven today"),11,c.Dim);Write(16,105,w-32,28,TripNow,22,c.Ink,TextAnchor.MiddleLeft,true);Write(16,133,w-32,16,TripClock+"  ·  "+MeanNow,11,c.Dim);}
            float y=h-54;UiBox(12,y,w-24,42,c.Card,8);Song(20,y+7,w-40,28,c,false);
        }
        // The meter: what the trip costs so far, by the rates of Seoul.
        private void CabPage(float w,float h,in Paint5 c)
        {
            bool busy=jobKind==JobKind.Taxi||tripMetres>30;int fare=4800+(int)(Mathf.Max(0,tripMetres-1600)/131)*100;UiBox(6,6,w*.30f,24,busy?c.Mark:UiSerious,4);Write(6,6,w*.30f,24,busy?Say("주행","HIRED"):Say("빈차","FREE"),13,c.Back,TextAnchor.MiddleCenter,false,true);
            Write(w*.36f,6,w*.40f,24,ClockNow,14,c.Dim,TextAnchor.MiddleLeft,true);Write(w-70,6,62,24,AirNow,12,c.Dim,TextAnchor.MiddleRight,true);
            UiBox(6,35,w-12,50,c.Card,4);Write(12,35,w*.30f,50,Say("요금(원)","Fare (won)"),11,c.Dim);Write(w*.30f,35,w*.70f-16,50,fare.ToString("N0",CultureInfo.InvariantCulture),36,c.Mark,TextAnchor.MiddleRight,true,true);
            Write(8,88,w*.5f,16,Say("거리 ","Dist. ")+TripNow,11,c.Ink);Write(w*.5f,88,w*.5f-8,16,Say("시간 ","Time ")+TripClock,11,c.Ink,TextAnchor.MiddleRight);
            float y=107,q=h-y-6;if(Guiding){Next(8,y,w*.52f,q,c);Song(w*.56f,y,w*.44f-8,q,c,false);}else Song(8,y,w-16,q,c);
        }
        // The round of the day: where to next, and the list under it.
        private void RoundPage(float w,float h,in Paint5 c)
        {
            UiBox(0,0,w,22,c.Card,0);Write(8,0,w*.6f,22,Say("배송 업무","Deliveries"),12,c.Ink,TextAnchor.MiddleLeft,false,true);Write(w-70,0,62,22,ClockNow,13,c.Mark,TextAnchor.MiddleRight,true);
            string[] state={Say("적재함 잠김","Load locked"),Say("연료 ","Fuel ")+Mathf.RoundToInt((float)fuel.Share*100)+"%",Say("주행 ","Driven ")+TripNow};
            if(!Next(8,26,w-16,40,c)){Write(8,26,w-16,22,Say("다음 배송지 없음","No next stop"),15,c.Ink,TextAnchor.MiddleLeft,false,true);Write(8,47,w-16,16,Say("지도에서 목적지를 고르세요","Pick a goal on the map"),11,c.Dim);}
            for(int i=0;i<3;i++){float cw=(w-16)/3;UiBox(5+i*(cw+3),70,cw,22,c.Card,3);Write(8+i*(cw+3),70,cw-6,22,state[i],10,i==1&&fuel.Litres<FuelTank.Low?UiCaution:c.Ink,TextAnchor.MiddleCenter);}
            Song(8,h-33,w-16,28,c,false);
        }
    }
}
#endif
