#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // How the telephone looks: painted into a picture of its own, 390 x 844 points like the ones people carry, and laid on the
    // screen with its frame. The icons, the wallpapers and every movement are made here.
    public sealed partial class RefinedSkinPreview
    {
        private const float PhoneWide=390,PhoneTall=844,PhoneRim=11,PhoneOnScreen=640;
        private RenderTexture phonePicture,phoneApp;private Texture2D phoneSquare,phoneSheen;private readonly Texture2D[] phoneWalls=new Texture2D[4];
        // Pixels per point, and where the origin of what is being painted lies.
        private float ps=1,pox,poy;
        private Font phoneFigures;
        private readonly Dictionary<(int Size,bool Bold,TextAnchor At,bool Wrap,bool Figures),GUIStyle> phoneStyles=new Dictionary<(int,bool,TextAnchor,bool,bool),GUIStyle>();
        private static readonly Color PhoneBlue=new Color(.04f,.48f,1),PhoneGreen=new Color(.20f,.78f,.35f),PhoneRed=new Color(1,.23f,.19f),PhoneOrange=new Color(1,.58f,0),PhoneGrey=new Color(.56f,.56f,.58f);
        // Of the page that is painted: dark ones are those one looks at rather than reads.
        private bool phoneDark;
        private Color PhoneInk=>phoneDark?Color.white:new Color(.05f,.05f,.06f);
        private Color PhoneSoft=>phoneDark?new Color(1,1,1,.58f):new Color(.24f,.24f,.26f,.62f);
        private Color PhonePaper=>phoneDark?new Color(0,0,0):new Color(.95f,.95f,.97f);
        private Color PhoneCard=>phoneDark?new Color(.11f,.11f,.118f):Color.white;

        // ---- Tools ----

        private Rect PR(float x,float y,float w,float h)=>new Rect((x+pox)*ps,(y+poy)*ps,w*ps,h*ps);
        private void PB(float x,float y,float w,float h,Color c,float radius=0)=>UiRound(PR(x,y,w,h),c,Mathf.Min(radius,Mathf.Min(w,h)*.5f)*ps);
        private void PRing(float x,float y,float w,float h,Color c,float radius,float line){c.a*=uiAlpha;if(c.a>.004f)GUI.DrawTexture(PR(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,Mathf.Max(1,line*ps),Mathf.Min(radius,Mathf.Min(w,h)*.5f)*ps);}
        private void PL(float x0,float y0,float x1,float y1,float thick,Color c)=>Stroke(new Vector2((x0+pox)*ps,(y0+poy)*ps),new Vector2((x1+pox)*ps,(y1+poy)*ps),thick*ps,c);
        private void PTint(Rect at,Texture2D picture,Color c){var old=GUI.color;c.a*=uiAlpha;GUI.color=c;GUI.DrawTexture(at,picture);GUI.color=old;}
        private GUIStyle PhoneStyle(float size,bool bold,TextAnchor at,bool wrap,bool figures)
        {
            var key=(Mathf.Max(6,Mathf.RoundToInt(size*ps)),bold,at,wrap,figures);if(phoneStyles.TryGetValue(key,out var had))return had;
            if(phoneFigures==null)phoneFigures=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Malgun Gothic","Arial"},20);if(phoneStyles.Count>160)phoneStyles.Clear();
            var s=new GUIStyle(GUI.skin.label){font=figures?phoneFigures:menuFont,fontSize=key.Item1,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,alignment=at,wordWrap=wrap,clipping=TextClipping.Overflow,padding=new RectOffset()};s.normal.textColor=s.hover.textColor=Color.white;phoneStyles[key]=s;return s;
        }
        private float PWidth(string text,float size,bool bold=false,bool figures=false)=>PhoneStyle(size,bold,TextAnchor.MiddleLeft,false,figures).CalcSize(new GUIContent(text)).x/ps;
        private float PHeight(string text,float size,float wide)=>PhoneStyle(size,false,TextAnchor.UpperLeft,true,false).CalcHeight(new GUIContent(text),wide*ps)/ps;
        private void PT(float x,float y,float w,float h,string text,float size,Color c,TextAnchor at=TextAnchor.MiddleLeft,bool bold=false,bool figures=false)
        {
            if(string.IsNullOrEmpty(text))return;var s=PhoneStyle(size,bold,at,false,figures);
            // Too long for its place: cut, with dots.
            if(s.CalcSize(new GUIContent(text)).x>w*ps+1){int n=text.Length;while(n>1&&s.CalcSize(new GUIContent(text.Substring(0,n).TrimEnd()+"…")).x>w*ps)n--;text=text.Substring(0,n).TrimEnd()+"…";}
            UiLabel(PR(x,y,w,h),text,s,c);
        }
        private void PWrap(float x,float y,float w,float h,string text,float size,Color c,TextAnchor at=TextAnchor.UpperLeft)=>UiLabel(PR(x,y,w,h),text,PhoneStyle(size,false,at,true,false),c);
        private static readonly TextAnchor PMid=TextAnchor.MiddleCenter,PEnd=TextAnchor.MiddleRight;
        private void PreparePhonePictures()
        {
            if(phoneSquare==null)
            {
                const int n=160;Texture2D New(string name)=>new Texture2D(n,n,TextureFormat.RGBA32,true){name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};phoneSquare=New("Phone icon");phoneSheen=New("Phone icon light");
                var a=new Color[n*n];var b=new Color[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                {
                    // Sides that run into round corners without a seam.
                    double u=Math.Abs((x+.5)/n*2-1),v=Math.Abs((y+.5)/n*2-1),r=Math.Pow(Math.Pow(u,5)+Math.Pow(v,5),.2);float cover=Mathf.Clamp01((float)((1-r)*n*.5+.5)),up=(y+.5f)/n;a[y*n+x]=new Color(1,1,1,cover);b[y*n+x]=up>.5f?new Color(1,1,1,cover*(up-.5f)*.46f):new Color(0,0,0,cover*(.5f-up)*.30f);
                }
                phoneSquare.SetPixels(a);phoneSquare.Apply(true,true);phoneSheen.SetPixels(b);phoneSheen.Apply(true,true);
            }
            int which=((phone.Wallpaper%4)+4)%4;if(phoneWalls[which]!=null)return;
            const int wide=96,tall=208;var wall=new Texture2D(wide,tall,TextureFormat.RGBA32,false){name="Phone wallpaper",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};var into=new Color[wide*tall];
            // Lights that run into one another: x and y of each, how far it reaches, its colour.
            var ground=new[]{new Color(.05f,.07f,.20f),new Color(.02f,.10f,.13f),new Color(.16f,.05f,.13f),new Color(.07f,.07f,.09f)}[which];
            var lights=new[]
            {
                new[]{(.10f,.92f,.55f,new Color(.18f,.42f,.95f)),(.95f,.62f,.50f,new Color(.62f,.30f,.92f)),(.25f,.30f,.45f,new Color(.98f,.42f,.52f)),(.85f,.06f,.42f,new Color(1,.68f,.36f))},
                new[]{(.80f,.95f,.55f,new Color(.10f,.62f,.66f)),(.08f,.60f,.48f,new Color(.12f,.42f,.72f)),(.75f,.28f,.45f,new Color(.40f,.82f,.52f)),(.10f,.04f,.40f,new Color(.05f,.30f,.44f))},
                new[]{(.15f,.88f,.50f,new Color(.98f,.46f,.32f)),(.90f,.70f,.50f,new Color(.86f,.20f,.42f)),(.30f,.36f,.44f,new Color(.52f,.14f,.52f)),(.95f,.10f,.44f,new Color(.24f,.12f,.44f))},
                new[]{(.50f,1.02f,.55f,new Color(.42f,.45f,.52f)),(.05f,.55f,.40f,new Color(.20f,.22f,.28f)),(.95f,.40f,.42f,new Color(.30f,.31f,.36f)),(.50f,-.05f,.40f,new Color(.16f,.17f,.21f))}
            }[which];
            for(int y=0;y<tall;y++)for(int x=0;x<wide;x++)
            {
                float u=(x+.5f)/wide,v=(y+.5f)/tall;u+=.10f*Mathf.Sin(v*7.1f+which);v+=.035f*Mathf.Sin(u*6.3f+which*2);var c=ground;foreach(var (lx,ly,reach,tone) in lights){float dx=u-lx,dy=(v-ly)*1.6f,k=Mathf.Exp(-(dx*dx+dy*dy)/(reach*reach));c=Color.Lerp(c,tone,k*.86f);}
                // A grain so fine that no steps are left between the tones.
                float grain=((x*73+y*151)%17-8)/8f*.004f;into[y*wide+x]=new Color(c.r+grain,c.g+grain,c.b+grain,1);
            }
            wall.SetPixels(into);wall.Apply(false,true);phoneWalls[which]=wall;
        }

        // ---- The telephone on the screen ----

        // Over everything else of the display, or only its news while it is in the pocket.
        private void DrawPhoneOverlay(float w,float h)
        {
            if(!Painting||menuFont==null)return;PreparePhonePictures();float shown=(float)phone.Shown.At;if(motion.Still)shown=phone.Out?1:0;
            if(phoneShoots){DrawFinder(w,h);return;}
            if(shown<.004f){DrawPocketNews(w,h);return;}
            float k=PhoneOnScreen/(PhoneTall+2*PhoneRim),bodyWide=(PhoneWide+2*PhoneRim)*k,bodyTall=PhoneOnScreen,x=w-bodyWide-46,y=h-(bodyTall+26)*shown;
            ps=k*menuScale;PaintPhone();
            // Shadow, steel, black glass, and the picture in it.
            float keep=menuScale;UiShadow(x-34,y-20,bodyWide+68,bodyTall+80,.62f);float r=58*k;
            foreach(var (off,high) in new[]{(118f,58f),(190f,96f)})UiRound(Scaled(x-2.2f,y+off*k*1.35f,5,high*k),new Color(.30f,.31f,.34f),1.6f*keep);UiRound(Scaled(x+bodyWide-2.8f,y+230*k,5,118*k),new Color(.30f,.31f,.34f),1.6f*keep);
            UiRound(Scaled(x-2,y-2,bodyWide+4,bodyTall+4),new Color(.44f,.45f,.48f),(r+2)*keep);UiRound(Scaled(x-1,y-1,bodyWide+2,bodyTall+2),new Color(.24f,.245f,.265f),(r+1)*keep);UiRound(Scaled(x,y,bodyWide,bodyTall),new Color(.008f,.008f,.01f),r*keep);
            var glass=new Rect(Mathf.Round((x+PhoneRim*k)*keep),Mathf.Round((y+PhoneRim*k)*keep),phonePicture.width,phonePicture.height);GUI.DrawTexture(glass,phonePicture,ScaleMode.StretchToFill,true,0,new Color(1,1,1,uiAlpha),0,47*ps);
            if(shown>.9f)DrawPhoneHints(x,h,Mathf.InverseLerp(.9f,1,shown));
        }
        private void DrawPhoneHints(float right,float h,float share)
        {
            float old=uiAlpha;uiAlpha*=share*.95f;bool pad=menuPadUsed;string back=phone.Busy?Say("끊기","Hang up"):phone.Now==PhoneOs.Screen.App?Say("뒤로","Back"):Say("넣기","Put away"),select=phone.Now==PhoneOs.Screen.Locked?Say("열기","Unlock"):Say("선택","Select");
            string other=PhoneOther();var rows=new List<(PadIcon Icon,string Key,string Text)>{(PadIcon.DPad,"← ↑ ↓ →",Say("이동","Move")),(PadIcon.A,"Enter",select),(PadIcon.B,"Backspace",back)};if(other!=null)rows.Add((PadIcon.X,"E",other));
            float y=h-34-rows.Count*30;for(int i=0;i<rows.Count;i++)
            {
                var r=rows[i];float text=menuSmall.CalcSize(new GUIContent(r.Text)).x/menuScale,cap=pad?26:Mathf.Max(26,menuKey.CalcSize(new GUIContent(r.Key)).x/menuScale+14),wide=text+cap+26,x=right-20-wide;UiBox(x,y,wide,27,new Color(.03f,.035f,.045f,.62f),13.5f);
                if(pad)DrawPadIconAt(x+6,y+1,r.Icon,25);else{UiOutline(x+7,y+3,cap,21,new Color(1,1,1,.36f),3,1);UiLabel(Scaled(x+7,y+2,cap,22),r.Key,menuKey,UiText);}
                var was=menuSmall.alignment;menuSmall.alignment=TextAnchor.MiddleLeft;UiLabel(Scaled(x+cap+14,y,text+20,26),r.Text,menuSmall,UiText);menuSmall.alignment=was;y+=30;
            }
            uiAlpha=old;
        }
        // In the pocket: the news come in at the upper right.
        private void DrawPocketNews(float w,float h)
        {
            if(phone.Banners.Count==0&&!(phone.Call?.Now==PhoneCall.State.Comes)||InShop)return;const float k=.80f;ps=k*menuScale;
            var b=phone.Banners.Count>0?phone.Banners[phone.Banners.Count-1]:null;bool rings=phone.Call?.Now==PhoneCall.State.Comes;double since=rings?phone.Call.Since:b.Since,until=rings?1e9:b.Until;float come=motion.Still?1:UiMotion.Out((float)((phone.Clock-since)*3.4))*UiMotion.Smooth((float)((until-phone.Clock)*3.2));
            float wide=366,x=w/k-wide-34;pox=0;poy=(come-1)*110;PhoneNews(x,22,wide,rings?PhoneApp.Phone:b.App,rings?phone.Call.Name:b.Title,rings?Say("전화가 왔습니다","Incoming call"):b.Text,true,come);
            if(OnFoot){string hint=menuPadUsed?Say("십자키 ↑ 휴대폰","D-pad up: phone"):Say("Q 휴대폰","Q: phone");PT(x,98,wide-6,20,hint,12.5f,new Color(1,1,1,.8f*come),PEnd);}pox=poy=0;
        }
        private void PhoneNews(float x,float y,float wide,PhoneApp app,string title,string text,bool dark,float alpha)
        {
            float old=uiAlpha;uiAlpha*=alpha;PB(x,y,wide,74,dark?new Color(.13f,.135f,.155f,.94f):new Color(.96f,.96f,.98f,.95f),24);PRing(x,y,wide,74,new Color(1,1,1,.12f),24,1);PhoneIcon(app,x+14,y+16,42);var ink=dark?Color.white:new Color(.05f,.05f,.06f);
            PT(x+68,y+11,wide-128,20,title,15.5f,ink,TextAnchor.MiddleLeft,true);PT(x+wide-60,y+11,46,20,Say("지금","now"),12.5f,new Color(ink.r,ink.g,ink.b,.55f),PEnd);
            var s=PhoneStyle(14.5f,false,TextAnchor.UpperLeft,true,false);string cut=text;while(cut.Length>4&&s.CalcHeight(new GUIContent(cut==text?cut:cut+"…"),(wide-84)*ps)>40*ps)cut=cut.Substring(0,cut.Length-3).TrimEnd();PWrap(x+68,y+31,wide-84,40,cut==text?cut:cut+"…",14.5f,new Color(ink.r,ink.g,ink.b,.88f));uiAlpha=old;
        }

        // ---- What is on the glass ----

        private RenderTexture PhoneSheet(RenderTexture had,string name)
        {
            int w=Mathf.RoundToInt(PhoneWide*ps),h=Mathf.RoundToInt(PhoneTall*ps);if(had!=null&&had.width==w&&had.height==h)return had;if(had!=null)Destroy(had);
            return new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name=name,filterMode=FilterMode.Bilinear};
        }
        private static float Clamp1(double v)=>Mathf.Clamp01((float)v);
        private void PaintPhone()
        {
            phonePicture=PhoneSheet(phonePicture,"Phone");phoneApp=PhoneSheet(phoneApp,"Phone app");bool still=motion.Still;pox=poy=0;float alpha=uiAlpha;uiAlpha=1;
            float open=still?phone.Now==PhoneOs.Screen.App?1:0:Clamp1(phone.Opened.At),unlocked=still?phone.Now==PhoneOs.Screen.Locked?0:1:Clamp1(phone.Unlocked.At),call=still?phone.Busy?1:0:Clamp1(phone.Calling.At);
            try
            {
                if(open>.004f){PrepareAppPictures();Onto(phoneApp,()=>PaintApp());pox=poy=0;}
                Onto(phonePicture,()=>
                {
                    GUI.DrawTexture(PR(0,0,PhoneWide,PhoneTall),phoneWalls[((phone.Wallpaper%4)+4)%4],ScaleMode.ScaleAndCrop,false);if(open<.996f)PaintHome(open,unlocked);
                    if(open>.004f)
                    {
                        // Out of its icon, and back into it.
                        var from=PhoneIconPlace(phone.App);float e=open,x=Mathf.Lerp(from.x,0,e),y=Mathf.Lerp(from.y,0,e),w=Mathf.Lerp(from.width,PhoneWide,e),h=Mathf.Lerp(from.height,PhoneTall,e),r=Mathf.Lerp(15,47,e),seen=UiMotion.Smooth(e*3.2f);
                        if(seen<1)PhoneIcon(phone.App,x,y+(h-w)*.5f*(1-seen),w);GUI.DrawTexture(PR(x,y,w,h),phoneApp,ScaleMode.ScaleAndCrop,true,0,new Color(1,1,1,seen),0,r*ps);
                    }
                    if(unlocked<.996f)PaintLock(unlocked);if(call>.004f&&phone.Call!=null)PaintCall(call);PaintIsland(open,call);PaintStatus(open,call);
                    // What came in just now, over whatever is open.
                    if(phone.Banners.Count>0&&unlocked>.5f&&!phone.Busy){var b=phone.Banners[phone.Banners.Count-1];float come=still?1:UiMotion.Out((float)((phone.Clock-b.Since)*3.4))*UiMotion.Smooth((float)((b.Until-phone.Clock)*3.2));poy=(come-1)*130;PhoneNews(10,54,PhoneWide-20,b.App,b.Title,b.Text,phoneDark||open<.5f,1);poy=0;}
                    // The bar at the foot, by which one knows that there is a way home.
                    var bar=call>.5f||open<.5f||phoneDark?new Color(1,1,1,.85f):new Color(0,0,0,.82f);PB(PhoneWide*.5f-68,830,136,5,bar,2.5f);
                });
            }
            finally{uiAlpha=alpha;pox=poy=0;}
        }
        private string PhoneTime=>((int)Hour).ToString("00")+":"+((int)(Hour*60)%60).ToString("00");
        private static readonly string[] PhoneDays={"일요일","월요일","화요일","수요일","목요일","금요일","토요일"};
        private string PhoneDate{get{var d=DateTime.Now;return PlayerKorean?d.Month+"월 "+d.Day+"일 "+PhoneDays[(int)d.DayOfWeek]:d.ToString("dddd, MMMM d",System.Globalization.CultureInfo.InvariantCulture);}}
        private void PaintStatus(float open,float call)
        {
            var ink=call>.5f||open<.5f||phoneDark?Color.white:new Color(.03f,.03f,.04f);if(phone.Now!=PhoneOs.Screen.Locked||call>.5f)PT(22,15,80,24,PhoneTime,17,ink,PMid,false,true);
            float x=292;for(int i=0;i<4;i++)PB(x+i*5.2f,33-(4+i*2.6f),3.4f,4+i*2.6f,Below&&i>1?new Color(ink.r,ink.g,ink.b,.3f):ink,1);PT(313,15,24,24,"5G",13,ink,PMid,true);
            PRing(338,21,25,12.5f,new Color(ink.r,ink.g,ink.b,.45f),4,1);PB(364,25,2,4.5f,new Color(ink.r,ink.g,ink.b,.45f),1);PB(340,23,21*phonePower,8.5f,phonePower<.2f?PhoneRed:foot==null?PhoneGreen:ink,2.4f);
            // The bell with a line through it.
            if(phone.Silent&&phone.Now!=PhoneOs.Screen.Locked){float bx=112,by=20;PB(bx+3,by+2,8,9,ink,4);PB(bx+1,by+10,12,2.4f,ink,1);PB(bx+5.5f,by+13,3,2,ink,1);PL(bx,by,bx+14,by+15,1.8f,PhoneRed);}
        }
        // The black pill round the lenses; it grows for what goes on meanwhile.
        private void PaintIsland(float open,float call)
        {
            string left=null,right=null;var tone=Color.white;PhoneApp of=PhoneApp.Phone;var cab=cityLife?.Cab;var c=phone.Call;
            if(c!=null&&call>.4f){}else if(cab!=null&&cab.Now<=CityLife.Ride.Waits){of=PhoneApp.Taxi;left=Say("택시","Taxi");right=cab.Now==CityLife.Ride.Waits?Say("도착","Here"):CabMinutes(cab);tone=new Color(1,.80f,.2f);}
            else if(phoneCase!=null&&NextUnit(out var unit,out double eta)){of=PhoneApp.Phone;left=ServiceName(unit.Service);right=eta<=0?Say("도착","Here"):eta<60?Say("곧","soon"):Math.Ceiling(eta/60)+Say("분"," min");tone=unit.Service==CityLife.Service.Police?new Color(.45f,.70f,1):new Color(1,.42f,.36f);}
            else if(phone.Watch.Counts){of=PhoneApp.Clock;left=Clock(phone.Watch.Left);tone=PhoneOrange;right=" ";}
            else if(musicOn&&phoneMusic&&Music.Now?.Playing==true||phoneRadio&&radio.Speaking){of=phoneRadio&&radio.Speaking?PhoneApp.Radio:PhoneApp.Music;left="";right="~";tone=new Color(1,.45f,.55f);}
            if(phone.Now==PhoneOs.Screen.App&&phone.App==of)left=right=null;float grown=motion.To("phoneIsland",0,left!=null?1:0,9),w=Mathf.Lerp(126,left==""?172:190,grown);PB(PhoneWide*.5f-w*.5f,11,w,37,Color.black,18.5f);
            PB(PhoneWide*.5f+36,24,11,11,new Color(.05f,.06f,.11f),5.5f);if(grown<.6f||left==null)return;float old=uiAlpha;uiAlpha*=Mathf.InverseLerp(.6f,1,grown);float a=PhoneWide*.5f-w*.5f;PhoneIcon(of,a+9,18,23);PT(a+38,11,66,37,left,14,tone,TextAnchor.MiddleLeft,true);
            if(right=="~")for(int i=0;i<4;i++){float t=5+8*Mathf.Abs(Mathf.Sin(motion.Now*(4.4f+i*1.3f)+i*1.7f));PB(a+w-34+i*5.5f,29.5f-t*.5f-2,3.2f,t+4,tone,1.6f);}else PT(a+w-82,11,68,37,right,14,tone,PEnd,true);uiAlpha=old;
        }

        // ---- Locked, and the home screen ----

        private void PaintLock(float gone)
        {
            float old=uiAlpha;uiAlpha=1-UiMotion.Smooth(gone*1.4f);poy=-gone*320;float cx=PhoneWide*.5f;
            // A lock that opens.
            PB(cx-9,68,18,14,Color.white,3.5f);PRing(cx-6+gone*7,57,12,18,Color.white,6,2.6f);
            PT(0,92,PhoneWide,26,PhoneDate,19,new Color(1,1,1,.92f),PMid,true);PT(0,112,PhoneWide,104,PhoneTime,88,new Color(1,1,1,.96f),PMid,false,true);float y=560;
            for(int i=Math.Min(3,phone.Missed.Count)-1;i>=0;i--){var m=phone.Missed[i];PhoneNews(12,y,PhoneWide-24,m.App,m.Title,m.Text,true,1);y-=82;}
            if(phone.Missed.Count==0)PT(0,660,PhoneWide,22,Say("새로운 알림이 없습니다","No new notifications"),14,new Color(1,1,1,.55f),PMid);
            foreach(float side in new[]{52f,PhoneWide-52})PB(side-25,744,50,50,new Color(0,0,0,.34f),25);float l=52;PL(l-5,776,l-5,766,4.5f,Color.white);PL(l+4,776,l+4,766,4.5f,Color.white);PB(l-8.5f,757,16,10,Color.white,4);float q=PhoneWide-52;PB(q-13,763,26,18,Color.white,5);PB(q-5,759,10,6,Color.white,2);PB(q-6,766,12,12,new Color(.2f,.2f,.24f),6);
            float breath=motion.Still?1:.72f+.28f*Mathf.Sin(motion.Now*2.4f);PT(0,800,PhoneWide,24,menuPadUsed?Say("A를 눌러 열기","Press A to open"):Say("Enter를 눌러 열기","Press Enter to open"),14.5f,new Color(1,1,1,.8f*breath),PMid);uiAlpha=old;poy=0;
        }
        private Rect PhoneIconPlace(PhoneApp app)
        {
            const float size=64,left=27,step=(PhoneWide-2*left-size)/3;int dock=Array.IndexOf(PhoneOs.InDock,app);if(dock>=0)return new Rect(left+dock*step,744,size,size);
            int at=Math.Max(0,Array.IndexOf(PhoneOs.OnHome,app));return new Rect(left+at%PhoneOs.Columns*step,82+at/PhoneOs.Columns*102,size,size);
        }
        private void PaintHome(float open,float unlocked)
        {
            float old=uiAlpha;uiAlpha=UiMotion.Smooth(unlocked*1.2f);
            // Towards one when it is unlocked, a little away when something opens over it.
            float zoom=1+(1-unlocked)*.32f-open*.10f;Rect Out(Rect r){var c=new Vector2(PhoneWide*.5f,PhoneTall*.46f);return new Rect(c.x+(r.x-c.x)*zoom,c.y+(r.y-c.y)*zoom,r.width*zoom,r.height*zoom);}
            PB(12,730,PhoneWide-24,92,new Color(1,1,1,.24f),32);PRing(12,730,PhoneWide-24,92,new Color(1,1,1,.16f),32,1);
            void One(PhoneApp app,bool named)
            {
                var r=Out(PhoneIconPlace(app));int id=(int)app;float lit=motion.To("phoneIcon",id,phone.Now==PhoneOs.Screen.Home&&phone.Focused==app?1:0,16);if(open>.02f&&app==phone.App)return;
                float grow=1+lit*.10f;r=new Rect(r.center.x-r.width*grow*.5f,r.center.y-r.height*grow*.5f,r.width*grow,r.height*grow);if(lit>.02f){PRing(r.x-5,r.y-5,r.width+10,r.height+10,new Color(1,1,1,.95f*lit),20,3);}
                PhoneIcon(app,r.x,r.y,r.width);int n=phone.Badge(app);if(n>0){float w=n>9?28:23;PB(r.xMax-w*.62f,r.y-8,w,23,PhoneRed,11.5f);PT(r.xMax-w*.62f,r.y-8,w,22,n>99?"99":n.ToString(),14,Color.white,PMid,true);}
                if(named)PT(r.center.x-46,r.yMax+4+lit*2,92,18,AppName(app),13,new Color(1,1,1,(1-open*2)*.98f),PMid,lit>.5f);
            }
            foreach(var a in PhoneOs.OnHome)One(a,true);foreach(var a in PhoneOs.InDock)One(a,false);
            // The page one is on, of one.
            PB(PhoneWide*.5f-28,694,56,24,new Color(1,1,1,.18f),12);PRing(PhoneWide*.5f-18,699.5f,9,9,Color.white,4.5f,1.8f);PL(PhoneWide*.5f-10,707.5f,PhoneWide*.5f-7,710.5f,1.8f,Color.white);PT(PhoneWide*.5f-4,694,30,23,Say("검색","Find"),12,Color.white);uiAlpha=old;
        }

        // ---- Icons ----

        private static (Color Top,Color Foot) PhoneTone(PhoneApp a)
        {
            Color C(int hex)=>new Color((hex>>16&255)/255f,(hex>>8&255)/255f,(hex&255)/255f);
            switch(a)
            {
                case PhoneApp.Phone:return(C(0x3FD863),C(0));case PhoneApp.Messages:return(C(0x34C759),C(0));case PhoneApp.Maps:return(C(0xE9F0E2),C(0));case PhoneApp.Music:return(C(0xF43D5E),C(0));case PhoneApp.Camera:return(C(0xC9CBD1),C(0));case PhoneApp.Photos:return(C(0xF7F7FA),C(0));
                case PhoneApp.Bank:return(C(0x2458E6),C(0));case PhoneApp.Transit:return(C(0x12A06E),C(0));case PhoneApp.Taxi:return(C(0xFFC421),C(0));case PhoneApp.Car:return(C(0x2B313C),C(0));case PhoneApp.Radio:return(C(0x8A45E0),C(0));case PhoneApp.Weather:return(C(0x2F8FEF),C(0));
                case PhoneApp.Clock:return(C(0x101114),C(0));case PhoneApp.Health:return(C(0xFDFDFE),C(0));case PhoneApp.Calculator:return(C(0x2A2A2D),C(0));case PhoneApp.Blocks:return(C(0xE9DFCF),C(0));default:return(C(0x8B8F98),C(0));
            }
        }
        // Drawn on a field of 60 x 60.
        private void PhoneIcon(PhoneApp a,float x,float y,float size)
        {
            float u=size/60;var at=PR(x,y,size,size);PTint(at,phoneSquare,PhoneTone(a).Top);PTint(at,phoneSheen,Color.white);var white=Color.white;
            void L(float x0,float y0,float x1,float y1,float t,Color c)=>PL(x+x0*u,y+y0*u,x+x1*u,y+y1*u,t*u,c);void B(float bx,float by,float w,float h,Color c,float r=0)=>PB(x+bx*u,y+by*u,w*u,h*u,c,r*u);void O(float cx,float cy,float r,Color c,float line)=>PRing(x+(cx-r)*u,y+(cy-r)*u,2*r*u,2*r*u,c,r*u,line*u);void D(float cx,float cy,float r,Color c)=>B(cx-r,cy-r,2*r,2*r,c,r);
            switch(a)
            {
                case PhoneApp.Phone:L(20,17,22.5f,24,7.5f,white);L(43,40,36,37.5f,7.5f,white);for(int i=0;i<8;i++){float p=i/8f,q=(i+1)/8f;Vector2 P(float t)=>new Vector2(Mathf.Lerp(Mathf.Lerp(19,22,t),Mathf.Lerp(22,42,t),t),Mathf.Lerp(Mathf.Lerp(18,38,t),Mathf.Lerp(38,41,t),t));var m=P(p);var n=P(q);L(m.x,m.y,n.x,n.y,5.6f,white);}break;
                case PhoneApp.Messages:B(11,13,38,29,white,14.5f);L(19,38,14.5f,45.5f,4,white);L(23,40,15,45.5f,4,white);foreach(float d in new[]{21.5f,30f,38.5f})D(d,27.5f,2.5f,PhoneTone(a).Top);break;
                case PhoneApp.Maps:{var road=new Color(1,1,1);var park=new Color(.62f,.84f,.56f);B(8,8,18,15,park,4);B(36,38,16,14,new Color(.62f,.80f,.96f),4);L(9,31,51,31,7,road);L(31,9,31,51,7,road);L(12,50,50,13,5.5f,new Color(1,.80f,.28f));D(31,27,11.5f,PhoneBlue);L(31,35,31,43,4.5f,PhoneBlue);L(26,34,31,42.5f,4,PhoneBlue);L(36,34,31,42.5f,4,PhoneBlue);D(31,27,4.4f,white);break;}
                case PhoneApp.Music:L(23.5f,20,23.5f,41,3.6f,white);L(42,15.5f,42,36.5f,3.6f,white);L(23.5f,20.5f,42,16,6,white);B(13.5f,36,12,9.5f,white,5);B(32,31.5f,12,9.5f,white,5);break;
                case PhoneApp.Camera:{var ink=new Color(.10f,.105f,.12f);B(9,19,42,28,ink,7);B(20,13.5f,20,9,ink,3.5f);D(30,32.5f,10.5f,new Color(.78f,.80f,.84f));D(30,32.5f,8.2f,new Color(.13f,.16f,.25f));D(30,32.5f,4.2f,new Color(.25f,.42f,.78f));D(27.5f,30,1.8f,white);D(45,25,1.9f,new Color(1,.8f,.2f));break;}
                case PhoneApp.Photos:{var sky=new Color(.50f,.79f,1);B(10,13,40,34,sky,6);D(40,22,5,new Color(1,.82f,.24f));var hill=new Color(.20f,.62f,.42f);for(int i=0;i<13;i++)L(24-i*1.05f,27+i*1.45f,24+i*1.05f,27+i*1.45f,2,hill);var near=new Color(.12f,.46f,.36f);for(int i=0;i<10;i++)L(38-i*1.05f,32+i*1.38f,38+i*.98f,32+i*1.38f,2,near);PRing(x+8*u,y+11*u,44*u,38*u,white,7*u,3*u);PRing(x+8*u,y+11*u,44*u,38*u,new Color(0,0,0,.10f),7*u,.8f*u);break;}
                case PhoneApp.Bank:L(15,18,22,43,4.4f,white);L(22,43,30,20,4.4f,white);L(30,20,38,43,4.4f,white);L(38,43,45,18,4.4f,white);L(11.5f,27.5f,48.5f,27.5f,3.2f,white);L(12.5f,34.5f,47.5f,34.5f,3.2f,white);break;
                case PhoneApp.Transit:B(14,11,32,34,white,8);B(18,16,24,13,new Color(.10f,.42f,.32f),3);D(21,37,2.8f,new Color(1,.72f,.15f));D(39,37,2.8f,new Color(1,.72f,.15f));B(18,44,6,6,white,2);B(36,44,6,6,white,2);B(9.5f,20,3,9,white,1.5f);B(47.5f,20,3,9,white,1.5f);break;
                case PhoneApp.Taxi:case PhoneApp.Car:
                {
                    bool cab=a==PhoneApp.Taxi;var ink=cab?new Color(.12f,.10f,.05f):white;var pane=cab?new Color(1,.92f,.62f):new Color(.36f,.62f,.92f);if(cab){B(23,10.5f,14,7,ink,2.5f);}
                    L(19,20.5f,41,20.5f,5,ink);L(19,20.5f,14,31,5,ink);L(41,20.5f,46,31,5,ink);B(19,20,22,11,ink,2);B(10.5f,29,39,14,ink,5);B(20.5f,22.5f,19,7,pane,2);D(17,36,3,cab?new Color(1,.92f,.62f):new Color(1,.9f,.6f));D(43,36,3,cab?new Color(1,.92f,.62f):new Color(1,.9f,.6f));B(13,41,6.5f,7,ink,2);B(40.5f,41,6.5f,7,ink,2);if(!cab)B(24,35,12,3,new Color(.17f,.19f,.24f),1.5f);break;
                }
                case PhoneApp.Radio:D(30,30,4.6f,white);foreach(float r in new[]{11f,18f})for(int s=-1;s<=1;s+=2)for(int i=0;i<8;i++){float p=(-42+i*10.5f)*Mathf.Deg2Rad,q=(-42+(i+1)*10.5f)*Mathf.Deg2Rad;L(30+s*r*Mathf.Cos(p),30+r*Mathf.Sin(p),30+s*r*Mathf.Cos(q),30+r*Mathf.Sin(q),3.2f,white);}L(30,34,30,49,3.2f,white);break;
                case PhoneApp.Weather:D(23,23,9.5f,new Color(1,.83f,.22f));B(16,29,33,15,white,7.5f);D(28,29,8.5f,white);D(38,31,7,white);break;
                case PhoneApp.Clock:
                {
                    D(30,30,21.5f,white);var ink=new Color(.08f,.08f,.09f);for(int i=0;i<12;i++){float t=i*30*Mathf.Deg2Rad;L(30+18.3f*Mathf.Sin(t),30-18.3f*Mathf.Cos(t),30+(i%3==0?15.4f:16.8f)*Mathf.Sin(t),30-(i%3==0?15.4f:16.8f)*Mathf.Cos(t),1.5f,ink);}
                    float hh=(float)(Hour/12*2*Math.PI),mm=(float)(Hour%1*2*Math.PI),ss=(float)(phone.Clock%60/60*2*Math.PI);L(30,30,30+9.5f*Mathf.Sin(hh),30-9.5f*Mathf.Cos(hh),3,ink);L(30,30,30+14.5f*Mathf.Sin(mm),30-14.5f*Mathf.Cos(mm),2.2f,ink);L(30,30,30+16*Mathf.Sin(ss),30-16*Mathf.Cos(ss),1,PhoneOrange);D(30,30,2.2f,ink);break;
                }
                case PhoneApp.Health:{var c=new Color(1,.20f,.38f);D(23.3f,24.5f,8.6f,c);D(36.7f,24.5f,8.6f,c);for(int i=0;i<12;i++){float t=i/11f;L(Mathf.Lerp(17,29.4f,t),Mathf.Lerp(28.5f,43.5f,t),Mathf.Lerp(43,30.6f,t),Mathf.Lerp(28.5f,43.5f,t),3,c);}L(18,29,25,29,1.8f,white);L(25,29,28,23,1.8f,white);L(28,23,32,36,1.8f,white);L(32,36,35,29,1.8f,white);L(35,29,42,29,1.8f,white);break;}
                case PhoneApp.Calculator:for(int r=0;r<4;r++)for(int c=0;c<4;c++){if(r==0){if(c==0)B(12,10.5f,36,8.5f,new Color(.62f,.63f,.66f),2.5f);continue;}B(12+c*9.4f,12.5f+r*9.4f,7.6f,7.6f,c==3?PhoneOrange:new Color(.86f,.87f,.89f),3.8f);}break;
                case PhoneApp.Blocks:{var tones=new[]{new Color(.95f,.69f,.47f),new Color(.96f,.49f,.37f),new Color(.93f,.80f,.45f),new Color(.93f,.76f,.25f)};var n=new[]{"2","0","4","8"};for(int i=0;i<4;i++){float bx=11.5f+i%2*19.5f,by=11.5f+i/2*19.5f;B(bx,by,17.5f,17.5f,tones[i],4);PT(x+bx*u,y+by*u-.5f*u,17.5f*u,17.5f*u,n[i],12.5f*u,white,PMid,true);}break;}
                case PhoneApp.Settings:{var c=new Color(.93f,.94f,.96f);for(int i=0;i<8;i++){float t=i*45*Mathf.Deg2Rad;L(30+13*Mathf.Cos(t),30+13*Mathf.Sin(t),30+18.5f*Mathf.Cos(t),30+18.5f*Mathf.Sin(t),7,c);}D(30,30,15.5f,c);D(30,30,6.6f,new Color(.40f,.42f,.47f));break;}
            }
        }

        // ---- A call ----

        private static readonly Color[] PhoneFaces={new Color(.16f,.36f,.78f),new Color(.90f,.27f,.22f),new Color(.92f,.62f,.08f),new Color(.24f,.55f,.42f),new Color(.88f,.66f,.05f),new Color(.14f,.34f,.88f),new Color(.45f,.48f,.55f),new Color(.55f,.40f,.72f)};
        private void PhoneFace(PhoneContact who,float cx,float cy,float r)
        {
            PB(cx-r,cy-r,2*r,2*r,PhoneFaces[(int)who%PhoneFaces.Length],r);string sign=who==PhoneContact.Police?"112":who==PhoneContact.Rescue?"119":null;if(sign!=null){PT(cx-r,cy-r,2*r,2*r,sign,r*.74f,Color.white,PMid,true,true);return;}
            if(who==PhoneContact.Bank){PT(cx-r,cy-r,2*r,2*r,"₩",r*1.0f,Color.white,PMid,true);return;}
            if(who==PhoneContact.Witness||who==PhoneContact.Driver){PB(cx-r*.30f,cy-r*.52f,r*.60f,r*.60f,Color.white,r*.3f);PB(cx-r*.54f,cy+r*.14f,r*1.08f,r*.50f,Color.white,r*.26f);return;}
            // A car, with a hook behind it, or a key over it.
            float u=r/30;PB(cx-17*u,cy-2*u,34*u,12*u,Color.white,4*u);PB(cx-11*u,cy-10*u,20*u,11*u,Color.white,4*u);PB(cx-8*u,cy-7*u,14*u,6*u,PhoneFaces[(int)who%PhoneFaces.Length],1.5f*u);foreach(float s in new[]{-9f,9f}){PB(cx+(s-4.4f)*u,cy+6*u,8.8f*u,8.8f*u,Color.white,4.4f*u);PB(cx+(s-2)*u,cy+8.4f*u,4*u,4*u,PhoneFaces[(int)who%PhoneFaces.Length],2*u);}if(who==PhoneContact.Tow){PL(cx+15*u,cy-1*u,cx+21*u,cy-13*u,2.6f*u,Color.white);PL(cx+21*u,cy-13*u,cx+21*u,cy-6*u,1.8f*u,Color.white);}if(who==PhoneContact.Taxi)PB(cx-5*u,cy-15*u,9*u,4.5f*u,Color.white,1.5f*u);
        }
        private void PaintCall(float share)
        {
            var c=phone.Call;float old=uiAlpha;uiAlpha=UiMotion.Smooth(share*1.3f);poy=(1-share)*60;PB(0,-60,PhoneWide,PhoneTall+120,new Color(.055f,.065f,.09f));var tone=PhoneFaces[(int)c.With%PhoneFaces.Length];
            // A little of its colour behind the name.
            for(int i=0;i<7;i++){float r=250-i*30;PB(PhoneWide*.5f-r,150-r,2*r,2*r,new Color(tone.r,tone.g,tone.b,.045f),r);}
            bool rings=c.Now==PhoneCall.State.Rings||c.Now==PhoneCall.State.Comes;float beat=rings&&!motion.Still?Mathf.Repeat(motion.Now*.8f,1):0;if(rings)PRing(PhoneWide*.5f-46-beat*34,158-46-beat*34,92+beat*68,92+beat*68,new Color(1,1,1,.35f*(1-beat)),80,2);
            PhoneFace(c.With,PhoneWide*.5f,158,46);PT(20,214,PhoneWide-40,40,c.Name,30,Color.white,PMid,true);
            string state=c.Now==PhoneCall.State.Rings?Say("전화 거는 중…","calling…"):c.Now==PhoneCall.State.Comes?Say("휴대전화","mobile"):c.Now==PhoneCall.State.Ended?Say("통화 종료","call ended"):Clock(phone.Clock-c.Talked);PT(20,254,PhoneWide-40,24,state,17,new Color(1,1,1,.62f),PMid,false,c.Now==PhoneCall.State.Talks);
            if(c.Says!=""&&c.Now!=PhoneCall.State.Rings){float h=PHeight(c.Says,17,PhoneWide-84);PB(24,296,PhoneWide-48,h+30,new Color(1,1,1,.10f),20);PWrap(42,311,PhoneWide-84,h+8,c.Says,17,Color.white);}
            float y=704-c.Options.Count*58;for(int i=0;i<c.Options.Count;i++)
            {
                float lit=motion.To("phoneOption",i,i==c.Pick?1:0,18),grow=lit*4;PB(26-grow,y,PhoneWide-52+2*grow,50,Color.Lerp(new Color(1,1,1,.14f),Color.white,lit),25);PT(44,y,PhoneWide-88,49,c.Options[i],17.5f,Color.Lerp(Color.white,new Color(.05f,.05f,.07f),lit),PMid,lit>.5f);y+=58;
            }
            if(c.Now!=PhoneCall.State.Ended)
            {
                bool comes=c.Now==PhoneCall.State.Comes;float hx=comes?100:PhoneWide*.5f;Round(hx,PhoneRed,true);PT(hx-60,810,120,18,Say("끊기","End"),12.5f,new Color(1,1,1,.7f),PMid);if(comes){Round(PhoneWide-100,PhoneGreen,false);PT(PhoneWide-160,810,120,18,Say("받기","Answer"),12.5f,new Color(1,1,1,.7f),PMid);}
                void Round(float cx,Color k,bool down){PB(cx-33,738,66,66,k,33);if(down){PL(cx-13,772,cx+13,772,7,Color.white);PL(cx-14,772,cx-15,777,8,Color.white);PL(cx+14,772,cx+15,777,8,Color.white);}else{PL(cx-11,759,cx-8,768,8,Color.white);PL(cx-9,768,cx+3,780,6.5f,Color.white);PL(cx+3,780,cx+12,782,8,Color.white);}}
            }
            uiAlpha=old;poy=0;
        }
    }
}
#endif
