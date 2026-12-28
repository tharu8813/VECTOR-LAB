#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The iPhone-style smartphone in the player's hand: pulled out with D-pad Up (or UpArrow on keyboard) on foot,
    // navigated with D-pad / Arrows, A / Enter to select, B / Backspace / Esc to go back or put away.
    // All visuals, icons, wallpapers and sounds are drawn and synthesized procedurally.
    public sealed partial class RefinedSkinPreview
    {
        private readonly PhoneOs phone=new PhoneOs();
        private bool phoneRadio,phoneMusic;
        private readonly MenuRepeat phoneRepUp=new MenuRepeat(),phoneRepSide=new MenuRepeat();
        private AudioSource phoneVoice;
        private AudioClip phoneTap,phoneLock,phoneUnlock,phoneBanner,phoneRing,phoneHang,phoneShutter;
        private float phoneRingAt=-99;
        private bool phoneWelcomed;

        // Logical dimensions of the phone body on screen.
        private const float PhoneW=264,PhoneH=540,PhonePad=10,PhoneRadius=38,PhoneInnerR=30;

        private bool PhoneActive=>phone.Out||phone.Shown.At>.01;
        private bool PhoneHoldsPad=>phone.Out;

        private string ContactName(PhoneContact c)
        {
            switch(c)
            {
                case PhoneContact.Police:return Say("112 경찰서","112 Police");
                case PhoneContact.Rescue:return Say("119 구급·소방","119 Rescue & Fire");
                case PhoneContact.Tow:return Say("긴급 견인","Tow Service");
                case PhoneContact.Valet:return Say("차량 호출 (대리)","Car Valet");
                case PhoneContact.Taxi:return Say("콜택시","Call Taxi");
                case PhoneContact.Bank:return Say("벡터은행","Vector Bank");
                case PhoneContact.Witness:return Say("목격자 알림","Witness");
                case PhoneContact.Driver:return Say("상대 운전자","Other Driver");
                default:return "";
            }
        }

        private string AppName(PhoneApp a)
        {
            switch(a)
            {
                case PhoneApp.Phone:return Say("전화","Phone");
                case PhoneApp.Messages:return Say("메시지","Messages");
                case PhoneApp.Maps:return Say("지도","Maps");
                case PhoneApp.Music:return Say("음악","Music");
                case PhoneApp.Camera:return Say("카메라","Camera");
                case PhoneApp.Photos:return Say("사진","Photos");
                case PhoneApp.Bank:return Say("금융","Bank");
                case PhoneApp.Transit:return Say("대중교통","Transit");
                case PhoneApp.Taxi:return Say("택시","Taxi");
                case PhoneApp.Radio:return Say("라디오","Radio");
                case PhoneApp.Car:return Say("내 차","My Car");
                case PhoneApp.Weather:return Say("날씨","Weather");
                case PhoneApp.Clock:return Say("시계","Clock");
                case PhoneApp.Health:return Say("건강","Health");
                case PhoneApp.Calculator:return Say("계산기","Calc");
                case PhoneApp.Blocks:return Say("2048","2048");
                case PhoneApp.Settings:return Say("설정","Settings");
                default:return a.ToString();
            }
        }

        private static Color AppTint(PhoneApp a)
        {
            switch(a)
            {
                case PhoneApp.Phone:return new Color(.18f,.78f,.35f);
                case PhoneApp.Messages:return new Color(.22f,.82f,.38f);
                case PhoneApp.Maps:return new Color(.18f,.62f,.95f);
                case PhoneApp.Music:return new Color(.95f,.24f,.36f);
                case PhoneApp.Camera:return new Color(.36f,.38f,.42f);
                case PhoneApp.Photos:return new Color(.96f,.68f,.20f);
                case PhoneApp.Bank:return new Color(.12f,.42f,.86f);
                case PhoneApp.Transit:return new Color(.14f,.66f,.56f);
                case PhoneApp.Taxi:return new Color(.96f,.76f,.10f);
                case PhoneApp.Radio:return new Color(.84f,.34f,.18f);
                case PhoneApp.Car:return new Color(.24f,.30f,.42f);
                case PhoneApp.Weather:return new Color(.20f,.58f,.94f);
                case PhoneApp.Clock:return new Color(.14f,.15f,.18f);
                case PhoneApp.Health:return new Color(.92f,.22f,.38f);
                case PhoneApp.Calculator:return new Color(.22f,.22f,.24f);
                case PhoneApp.Blocks:return new Color(.90f,.54f,.18f);
                case PhoneApp.Settings:return new Color(.44f,.46f,.50f);
                default:return new Color(.3f,.3f,.35f);
            }
        }

        private void TogglePhone(bool open)
        {
            if(open)
            {
                if(!OnFoot||RidingCar||mending||InShop||ShopUiOpen||BagOpen||boardWay!=0)return;
                if(!phoneWelcomed)
                {
                    phoneWelcomed=true;
                    phone.Message(PhoneContact.Bank,ContactName(PhoneContact.Bank),Say("벡터은행 모바일 뱅킹에 오신 것을 환영합니다. 현재 잔액 "+Won(wallet.Account),"Welcome to Vector Bank mobile. Balance: "+Won(wallet.Account)));
                }
                phone.TakeOut();
            }
            else if(phone.Out)
            {
                phone.PutAway();
            }
        }

        // Called every frame while running in driving/foot mode. Returns true if phone consumed Escape/Back.
        private bool UpdatePhone()
        {
            float dt=running?Mathf.Min(Time.unscaledDeltaTime,.1f):0;
            if(!OnFoot&&phone.Out)phone.PutAway();
            if(phone.Watch.Rang)
            {
                phone.Watch.Rang=false;
                phone.Notify(PhoneApp.Clock,Say("타이머 종료","Timer finished"),Say("설정한 시간이 모두 지났습니다.","Your timer is up."));
            }
            phone.Step(dt);
            StepPhoneCall(dt);
            PlayPhoneNoises();

            if(!OnFoot||menu!=null&&menu.Open||mending||InShop||ShopUiOpen||BagOpen||boardWay!=0||RidingCar||TouchTyping)return false;

            // Keyboard shortcut: UpArrow opens phone when closed.
            if(!phone.Out)
            {
                if(!menuCheck&&Input.GetKeyDown(KeyCode.UpArrow))TogglePhone(true);
                return false;
            }

            // While phone is out: keyboard & gamepad navigation.
            bool consumedEsc=false;
            if(!menuCheck)
            {
                if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.Backspace)){HandlePhoneKey(PhoneKey.Back);consumedEsc=true;}
                else if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))HandlePhoneKey(PhoneKey.Select);
                else if(Input.GetKeyDown(KeyCode.UpArrow))HandlePhoneKey(PhoneKey.Up);
                else if(Input.GetKeyDown(KeyCode.DownArrow))HandlePhoneKey(PhoneKey.Down);
                else if(Input.GetKeyDown(KeyCode.LeftArrow))HandlePhoneKey(PhoneKey.Left);
                else if(Input.GetKeyDown(KeyCode.RightArrow))HandlePhoneKey(PhoneKey.Right);
                else if(Input.GetKeyDown(KeyCode.X))HandlePhoneKey(PhoneKey.Other);

                if(gamepadEnabled&&gamepadArmed&&!padProfile.ExplicitDevices&&PadFocus)
                {
                    float side=DPad(5),up=DPad(6);
                    int v=phoneRepUp.Step(up>.5f?-1:up<-.5f?1:0,Time.unscaledDeltaTime);
                    int h=phoneRepSide.Step(side<-.5f?-1:side>.5f?1:0,Time.unscaledDeltaTime);
                    if(v<0)HandlePhoneKey(PhoneKey.Up);else if(v>0)HandlePhoneKey(PhoneKey.Down);
                    if(h<0)HandlePhoneKey(PhoneKey.Left);else if(h>0)HandlePhoneKey(PhoneKey.Right);
                    if(PadButtonDown(0,0))HandlePhoneKey(PhoneKey.Select);
                    else if(PadButtonDown(0,1))HandlePhoneKey(PhoneKey.Back);
                    else if(PadButtonDown(0,2))HandlePhoneKey(PhoneKey.Other);
                }
            }
            return consumedEsc;
        }

        private void HandlePhoneKey(PhoneKey key)
        {
            var ask=phone.Press(key);
            switch(ask)
            {
                case PhoneOs.Asks.PutAway:phone.PutAway();break;
                case PhoneOs.Asks.Launch:OnAppLaunched(phone.App);break;
                case PhoneOs.Asks.Answer:phone.Answer();break;
                case PhoneOs.Asks.Hang:phone.Hang();break;
                case PhoneOs.Asks.Option:HandleCallOption(phone.Call);break;
                case PhoneOs.Asks.App:HandleAppKey(key);break;
            }
        }

        // ---- Calls & Emergency Dispatch ----

        private void StartPhoneCall(PhoneContact who)
        {
            var c=phone.Dial(who,ContactName(who));
            if(c==null)return;
            c.Says=Say("연결 중...","Connecting...");
        }

        private void StepPhoneCall(float dt)
        {
            var c=phone.Call;
            if(c==null)return;
            if(c.Now==PhoneCall.State.Rings||c.Now==PhoneCall.State.Comes)
            {
                if(Time.unscaledTime-phoneRingAt>2.1f&&!phone.Silent){phoneRingAt=Time.unscaledTime;PlayPhoneClip(phoneRing,.20f);}
            }
            if(c.Now==PhoneCall.State.Rings&&phone.Clock-c.Since>1.6)
            {
                phone.Answer();
                c.Options.Clear();c.Pick=0;
                switch(c.With)
                {
                    case PhoneContact.Police:
                        c.Says=Say("112 경찰청 상황실입니다. 어떤 도움이 필요하십니까?","112 Police Dispatch. What is your emergency?");
                        c.Options.Add(Say("교통사고 신고","Report traffic accident"));
                        c.Options.Add(Say("상해·폭행 신고","Report assault / injury"));
                        c.Options.Add(Say("순찰 요청","Request police patrol"));
                        c.Options.Add(Say("통화 종료","Hang up"));
                        break;
                    case PhoneContact.Rescue:
                        c.Says=Say("119 소방·구급 상황실입니다. 상황을 말씀해 주세요.","119 Fire & Rescue. How can we help?");
                        c.Options.Add(Say("구급차 요청 (부상자)","Request ambulance"));
                        c.Options.Add(Say("소방차 요청 (화재·구조)","Request fire engine"));
                        c.Options.Add(Say("통화 종료","Hang up"));
                        break;
                    case PhoneContact.Tow:
                        c.Says=Say("긴급 견인 서비스입니다. 무엇을 도와드릴까요?","Emergency Tow Service. How can we help?");
                        c.Options.Add(Say("내 차 정비소 견인","Tow my car to workshop"));
                        c.Options.Add(Say("주변 사고 차량 견인","Tow nearby wrecked car"));
                        c.Options.Add(Say("통화 종료","Hang up"));
                        break;
                    case PhoneContact.Valet:
                        c.Says=Say("차량 호출 서비스입니다. 내 차를 현재 위치로 가져다 드릴까요?","Car Valet Service. Bring your car to your location?");
                        c.Options.Add(Say("내 차 여기로 부르기","Bring my car here"));
                        c.Options.Add(Say("통화 종료","Hang up"));
                        break;
                    case PhoneContact.Taxi:
                        c.Says=Say("콜택시 배차실입니다. 현재 위치로 택시를 보내드릴까요?","Call Taxi Dispatch. Send a taxi to your location?");
                        c.Options.Add(Say("택시 호출하기","Call a taxi here"));
                        c.Options.Add(Say("호출 취소","Cancel taxi"));
                        c.Options.Add(Say("통화 종료","Hang up"));
                        break;
                    default:
                        c.Says=Say("자동 안내입니다. 통화를 종료합니다.","Automated line. Ending call.");
                        c.Ends=phone.Clock+2.5;
                        break;
                }
            }
        }

        private void HandleCallOption(PhoneCall c)
        {
            if(c==null||c.Pick<0||c.Pick>=c.Options.Count)return;
            int pick=c.Pick;
            if(pick==c.Options.Count-1){phone.Hang();return;}
            if(cityLife==null||!HasTown)
            {
                c.Says=Say("이 지역에서는 출동 서비스를 이용할 수 없습니다.","Dispatch is only available in the city.");
                c.Options.Clear();c.Ends=phone.Clock+2.5;return;
            }
            var at=FootMap;
            switch(c.With)
            {
                case PhoneContact.Police:
                    cityLife.Call(CityLife.Service.Police,at);
                    c.Says=pick==0?Say("교통사고 신고 접수했습니다. 순찰차가 지금 출동합니다.","Accident logged. A patrol car is on the way.")
                        :pick==1?Say("상해 사건 접수했습니다. 경찰관이 현장으로 출동합니다.","Assault logged. Officers are heading to you.")
                        :Say("현재 위치로 순찰차를 배차했습니다.","Dispatching a patrol unit to your location.");
                    break;
                case PhoneContact.Rescue:
                    if(pick==0)
                    {
                        cityLife.Call(CityLife.Service.Ambulance,at,ownHurt:wounds.Health<98);
                        c.Says=Say("119 구급대가 지금 출발했습니다. 잠시만 기다려 주세요.","An ambulance is on the way. Please wait.");
                    }
                    else
                    {
                        cityLife.Call(CityLife.Service.Fire,at);
                        c.Says=Say("소방차를 출동시켰습니다. 안전 거리를 유지해 주세요.","Fire engine dispatched. Please stay clear.");
                    }
                    break;
                case PhoneContact.Tow:
                    if(pick==0)
                    {
                        if(footWorld==null||ownCarAway){c.Says=Say("현재 견인할 수 있는 차량이 없습니다.","Your car cannot be towed right now.");}
                        else{cityLife.Call(CityLife.Service.Tow,footWorld.Car.At,ownCar:true);c.Says=Say("고객님 차량 위치로 견인차를 보냈습니다.","A tow truck is heading to your car.");}
                    }
                    else
                    {
                        cityLife.Call(CityLife.Service.Tow,at,ownCar:false);
                        c.Says=Say("현장 주변 사고 차량 정리를 위해 견인차를 보냈습니다.","A tow truck is heading to clear the scene.");
                    }
                    break;
                case PhoneContact.Valet:
                    if(footWorld==null||ownCarAway)c.Says=Say("차량이 이미 이동 중이거나 호출할 수 없습니다.","Your car is already on the way or unavailable.");
                    else if(cityLife.Fetches_(cityLife.PlayerModel,footWorld.Car.At,footWorld.Car.Heading,at))
                    {
                        ownCarAway=true;if(carView!=null)carView.Visible=false;
                        c.Says=Say("대리 기사가 차량을 운전해 현재 위치로 이동 중입니다.","A valet driver is bringing your car to you now.");
                        phone.Message(PhoneContact.Valet,ContactName(PhoneContact.Valet),Say("차량 호출이 접수되었습니다. 도로를 따라 이동 중입니다.","Valet request accepted. Driving your car to you."));
                    }
                    else c.Says=Say("차량 주변 도로에 진입할 수 없어 호출이 어렵습니다.","Cannot drive your car out from its current spot.");
                    break;
                case PhoneContact.Taxi:
                    if(pick==0)
                    {
                        var cab=cityLife.CallCab(at);
                        if(cab!=null)
                        {
                            c.Says=Say("가장 가까운 택시를 배차했습니다. 도로변에서 기다려 주세요.","Nearest taxi dispatched. Please wait by the kerb.");
                            phone.Message(PhoneContact.Taxi,ContactName(PhoneContact.Taxi),Say("택시가 출발했습니다. 도착하면 안내해 드리겠습니다.","Your taxi is on the way."));
                        }
                        else c.Says=Say("주변에 빈 택시가 없습니다. 잠시 후 다시 시도해 주세요.","No free taxis nearby. Please try again shortly.");
                    }
                    else
                    {
                        cityLife.LeaveCab();
                        c.Says=Say("택시 호출을 취소했습니다.","Taxi request cancelled.");
                    }
                    break;
            }
            c.Options.Clear();
            c.Ends=phone.Clock+2.6;
        }

        // ---- Sounds ----

        private void PlayPhoneNoises()
        {
            while(phone.Noises.Count>0)
            {
                var n=phone.Noises.Dequeue();
                EnsurePhoneClips();
                switch(n)
                {
                    case PhoneOs.Noise.Tap:PlayPhoneClip(phoneTap,.14f);break;
                    case PhoneOs.Noise.Lock:PlayPhoneClip(phoneLock,.16f);break;
                    case PhoneOs.Noise.Unlock:PlayPhoneClip(phoneUnlock,.16f);break;
                    case PhoneOs.Noise.Banner:if(!phone.Silent)PlayPhoneClip(phoneBanner,.22f);break;
                    case PhoneOs.Noise.Hang:PlayPhoneClip(phoneHang,.16f);break;
                }
            }
        }

        private void EnsurePhoneClips()
        {
            if(phoneTap!=null||Application.isBatchMode)return;
            AudioClip Mk(string name,double sec,Func<double,double> wave)
            {
                int n=(int)(FootSound.Rate*sec);var d=new float[n];
                for(int i=0;i<n;i++)d[i]=Mathf.Clamp((float)wave(i/(double)FootSound.Rate),-1,1);
                var c=AudioClip.Create(name,n,1,FootSound.Rate,false);c.SetData(d,0);return c;
            }
            phoneTap=Mk("Phone tap",.035,t=>Math.Sin(t*2*Math.PI*1400)*Math.Exp(-t*120)*.5);
            phoneLock=Mk("Phone lock",.06,t=>Math.Sin(t*2*Math.PI*920)*Math.Exp(-t*85)*.6);
            phoneUnlock=Mk("Phone unlock",.14,t=>(t<.06?Math.Sin(t*2*Math.PI*660):Math.Sin(t*2*Math.PI*990))*Math.Exp(-t*24)*.5);
            phoneBanner=Mk("Phone chime",.32,t=>(Math.Sin(t*2*Math.PI*880)*Math.Exp(-t*14)+(t>.09?Math.Sin((t-.09)*2*Math.PI*1318)*Math.Exp(-(t-.09)*12):0))*.45);
            phoneRing=Mk("Phone ring",.75,t=>((t<.32?1:0)+(t>.40&&t<.72?1:0))*(Math.Sin(t*2*Math.PI*523)+Math.Sin(t*2*Math.PI*659)*.7)*.22);
            phoneHang=Mk("Phone hang",.22,t=>Math.Sin(t*2*Math.PI*(520-t*900))*Math.Exp(-t*14)*.45);
            phoneShutter=Mk("Phone shutter",.09,t=>(t<.02?Math.Sin(t*2*Math.PI*2200)*.4:0)+(t>.035&&t<.06?Math.Sin((t-.035)*2*Math.PI*1600)*.3:0));
        }

        private void PlayPhoneClip(AudioClip clip,float gain)
        {
            if(clip==null||soundMuted||Application.isBatchMode)return;
            if(phoneVoice==null){phoneVoice=gameObject.AddComponent<AudioSource>();phoneVoice.playOnAwake=false;phoneVoice.spatialBlend=0;phoneVoice.dopplerLevel=0;}
            phoneVoice.PlayOneShot(clip,gain);
        }

        // ---- Drawing the iPhone ----

        private void DrawPhoneOverlay(float w,float h)
        {
            // Floating banner when phone is pocketed.
            if(!PhoneActive&&phone.Banners.Count>0)
            {
                var b=phone.Banners[phone.Banners.Count-1];
                float bw=310,bh=62,bx=w-bw-24,by=22;
                float age=(float)(phone.Clock-b.Since),left=(float)(b.Until-phone.Clock);
                float k=Mathf.Clamp01(Mathf.Min(age*5,left*4));
                by=Mathf.Lerp(-70,22,UiMotion.Out(k));
                UiShadow(bx,by,bw,bh,.45f);
                UiBox(bx,by,bw,bh,new Color(.08f,.09f,.12f,.94f),18);
                UiOutline(bx,by,bw,bh,new Color(1,1,1,.14f),18,1);
                UiBox(bx+12,by+13,36,36,AppTint(b.App),10);
                DrawPhoneAppGlyph(b.App,bx+12,by+13,36);
                UiLabel(Scaled(bx+56,by+10,bw-68,20),Fit(b.Title,menuSmall,bw-68),menuSmall,UiText);
                UiLabel(Scaled(bx+56,by+30,bw-68,22),Fit(b.Text,unitLeft,bw-68),unitLeft,UiMuted);
                return;
            }
            if(!PhoneActive)return;

            float shown=Mathf.Clamp01((float)phone.Shown.At);
            float px=w-PhoneW-28;
            float py=Mathf.Lerp(h+36,h-PhoneH-22,shown);

            // Outer titanium frame & shadow.
            UiShadow(px,py,PhoneW,PhoneH,.55f);
            UiBox(px-2,py-2,PhoneW+4,PhoneH+4,new Color(.34f,.36f,.40f,.96f),PhoneRadius+2);
            UiBox(px,py,PhoneW,PhoneH,new Color(.04f,.045f,.055f,.99f),PhoneRadius);
            UiOutline(px,py,PhoneW,PhoneH,new Color(1,1,1,.16f),PhoneRadius,1.2f);

            // Inner screen rect.
            float sx=px+PhonePad,sy=py+PhonePad,sw=PhoneW-PhonePad*2,sh=PhoneH-PhonePad*2;
            DrawPhoneWallpaper(sx,sy,sw,sh);

            // Home screen underneath (visible when unlocking or app opening).
            float unlocked=Mathf.Clamp01((float)phone.Unlocked.At);
            float opened=Mathf.Clamp01((float)phone.Opened.At);
            if(unlocked>.02f&&opened<.99f)
            {
                float keep=uiAlpha;uiAlpha*=unlocked*(1-opened*.5f);
                DrawPhoneHome(sx,sy,sw,sh);
                uiAlpha=keep;
            }
            // Lock screen sliding upward as it unlocks.
            if(unlocked<.99f)
            {
                float keep=uiAlpha;uiAlpha*=(1-unlocked);
                DrawPhoneLock(sx,sy-unlocked*sh*.45f,sw,sh);
                uiAlpha=keep;
            }
            // App screen unfolding from its icon!
            if(opened>.01f)
            {
                var ir=PhoneIconRect(phone.App,sx,sy,sw,sh);
                float ax=Mathf.Lerp(ir.x,sx,opened),ay=Mathf.Lerp(ir.y,sy,opened);
                float aw=Mathf.Lerp(ir.width,sw,opened),ah=Mathf.Lerp(ir.height,sh,opened);
                float rad=Mathf.Lerp(12,PhoneInnerR,opened);
                UiBox(ax,ay,aw,ah,new Color(.06f,.07f,.095f,.98f),rad);
                if(opened>.65f)
                {
                    float keep=uiAlpha;uiAlpha*=Mathf.InverseLerp(.65f,1f,opened);
                    DrawPhoneApp(sx,sy,sw,sh);
                    uiAlpha=keep;
                }
            }

            // Call screen over everything.
            float calling=Mathf.Clamp01((float)phone.Calling.At);
            if(calling>.02f&&phone.Call!=null)
            {
                float keep=uiAlpha;uiAlpha*=calling;
                DrawPhoneCall(sx,sy,sw,sh);
                uiAlpha=keep;
            }

            // Notification banner inside the phone.
            if(phone.Banners.Count>0&&calling<.5f)
            {
                var b=phone.Banners[phone.Banners.Count-1];
                float age=(float)(phone.Clock-b.Since),left=(float)(b.Until-phone.Clock);
                float k=Mathf.Clamp01(Mathf.Min(age*6,left*4));
                float bx=sx+8,bw=sw-16,bh=50,by=Mathf.Lerp(sy-12,sy+34,UiMotion.Out(k));
                UiBox(bx,by,bw,bh,new Color(.10f,.11f,.15f,.96f),14);
                UiOutline(bx,by,bw,bh,new Color(1,1,1,.18f),14,1);
                UiBox(bx+8,by+9,30,30,AppTint(b.App),8);
                DrawPhoneAppGlyph(b.App,bx+8,by+9,30);
                UiLabel(Scaled(bx+44,by+6,bw-52,18),Fit(b.Title,unitLeft,bw-52),unitLeft,UiText);
                UiLabel(Scaled(bx+44,by+24,bw-52,18),Fit(b.Text,unitLeft,bw-52),unitLeft,UiMuted);
            }

            // Status bar & Dynamic Island on top.
            DrawPhoneStatusBar(sx,sy,sw);

            // Bottom home indicator bar.
            UiBox(sx+sw*.5f-42,sy+sh-10,84,4,new Color(1,1,1,.78f),2);

            // Subtle control hint pill above bezel.
            if(shown>.9f)
            {
                string hint=menuPadUsed?Say("방향키 이동 · A 선택 · B 뒤로/닫기","D-pad Move · A Select · B Back/Close"):Say("방향키 이동 · Enter 선택 · Esc/BS 뒤로","Arrows Move · Enter Select · Esc/BS Back");
                UiBox(px-6,py-25,PhoneW+12,20,new Color(.04f,.05f,.07f,.76f),8);
                var hst=new GUIStyle(unitLeft){alignment=TextAnchor.MiddleCenter};
                UiLabel(Scaled(px-6,py-25,PhoneW+12,20),hint,hst,new Color(1,1,1,.92f));
            }
        }

        private string PhoneClockText()
        {
            int hour=TimeOfDay==SpatialDaytime.Time.Night?22:TimeOfDay==SpatialDaytime.Time.Evening?18:14;
            int min=(int)((phone.Clock*2)%60);
            return $"{hour:00}:{min:00}";
        }

        private void DrawPhoneWallpaper(float x,float y,float w,float h)
        {
            Color top,mid,bot;
            switch(phone.Wallpaper%4)
            {
                case 1:top=new Color(.10f,.24f,.48f);mid=new Color(.24f,.14f,.40f);bot=new Color(.08f,.09f,.18f);break;
                case 2:top=new Color(.08f,.32f,.30f);mid=new Color(.12f,.20f,.34f);bot=new Color(.05f,.08f,.14f);break;
                case 3:top=new Color(.42f,.18f,.14f);mid=new Color(.26f,.12f,.24f);bot=new Color(.08f,.06f,.12f);break;
                default:top=new Color(.08f,.18f,.38f);mid=new Color(.14f,.34f,.58f);bot=new Color(.06f,.10f,.20f);break;
            }
            UiBox(x,y,w,h,bot,PhoneInnerR);
            UiBox(x,y,w,h*.62f,mid,PhoneInnerR);
            UiBox(x,y,w,h*.34f,top,PhoneInnerR);
            // Soft ambient glow orbs.
            UiBox(x+w*.12f,y+h*.18f,w*.76f,w*.76f,new Color(1,1,1,.06f),w*.38f);
            UiBox(x+w*.24f,y+h*.44f,w*.56f,w*.56f,new Color(.4f,.75f,1,.07f),w*.28f);
        }

        private void DrawPhoneStatusBar(float sx,float sy,float sw)
        {
            // Dynamic Island pill.
            float iw=phone.Busy?96:72,ih=20;
            UiBox(sx+sw*.5f-iw*.5f,sy+8,iw,ih,new Color(.02f,.02f,.03f,1),10);
            if(phone.Busy)UiBox(sx+sw*.5f-iw*.5f+9,sy+14,8,8,new Color(.20f,.86f,.38f),4);
            // Clock on left.
            UiLabel(Scaled(sx+12,sy+8,54,20),PhoneClockText(),menuSmall,UiText);
            // Signal bars & battery on right.
            float rx=sx+sw-56,ry=sy+13;
            for(int i=0;i<4;i++){float bh=3+i*2.2f;UiBox(rx+i*4,ry+10-bh,2.5f,bh,UiText,1);}
            if(phone.Silent)UiBox(rx-11,ry+2,7,7,UiCaution,3.5f);
            UiOutline(rx+20,ry+1,22,10,new Color(1,1,1,.8f),3,1);
            UiBox(rx+22,ry+3,15,6,new Color(.26f,.86f,.42f),1.5f);
            UiBox(rx+42.5f,ry+4,2,4,new Color(1,1,1,.75f),1);
        }

        private void DrawPhoneLock(float sx,float sy,float sw,float sh)
        {
            var cSmall=new GUIStyle(menuSmall){alignment=TextAnchor.MiddleCenter};
            var cTitle=new GUIStyle(menuTitle){alignment=TextAnchor.MiddleCenter};
            var cHint=new GUIStyle(unitLeft){alignment=TextAnchor.MiddleCenter};
            UiLabel(Scaled(sx,sy+58,sw,20),Say("12월 28일 월요일","Mon, Dec 28"),cSmall,new Color(1,1,1,.86f));
            UiLabel(Scaled(sx,sy+78,sw,54),PhoneClockText(),cTitle,UiText);
            float ny=sy+164;
            for(int i=0;i<Math.Min(3,phone.Missed.Count);i++)
            {
                var b=phone.Missed[i];
                UiBox(sx+12,ny,sw-24,52,new Color(.08f,.10f,.14f,.82f),14);
                UiBox(sx+20,ny+11,30,30,AppTint(b.App),8);
                DrawPhoneAppGlyph(b.App,sx+20,ny+11,30);
                UiLabel(Scaled(sx+56,ny+8,sw-76,18),Fit(b.Title,unitLeft,sw-76),unitLeft,UiText);
                UiLabel(Scaled(sx+56,ny+26,sw-76,18),Fit(b.Text,unitLeft,sw-76),unitLeft,UiMuted);
                ny+=58;
            }
            UiLabel(Scaled(sx+12,sy+sh-48,sw-24,22),menuPadUsed?Say("A 또는 위로 눌러 잠금 해제","Press A or Up to unlock"):Say("Enter 또는 위로 눌러 잠금 해제","Press Enter or Up to unlock"),cHint,new Color(1,1,1,.84f));
        }

        private Rect PhoneIconRect(PhoneApp app,float sx,float sy,float sw,float sh)
        {
            float pad=14,gap=10,cell=(sw-pad*2-gap*3)/4f;
            int dock=Array.IndexOf(PhoneOs.InDock,app);
            if(dock>=0)return new Rect(sx+pad+dock*(cell+gap),sy+sh-82,cell,cell);
            int idx=Array.IndexOf(PhoneOs.OnHome,app);if(idx<0)idx=0;
            int r=idx/4,c=idx%4;
            return new Rect(sx+pad+c*(cell+gap),sy+44+r*(cell+24),cell,cell);
        }

        private void DrawPhoneHome(float sx,float sy,float sw,float sh)
        {
            // Grid icons.
            for(int i=0;i<PhoneOs.OnHome.Length;i++)
            {
                var app=PhoneOs.OnHome[i];
                bool sel=phone.Now==PhoneOs.Screen.Home&&phone.Focused==app;
                DrawPhoneIcon(app,PhoneIconRect(app,sx,sy,sw,sh),sel,true);
            }
            // Frosted Dock at bottom.
            UiBox(sx+8,sy+sh-92,sw-16,74,new Color(1,1,1,.14f),22);
            UiOutline(sx+8,sy+sh-92,sw-16,74,new Color(1,1,1,.14f),22,1);
            for(int i=0;i<PhoneOs.InDock.Length;i++)
            {
                var app=PhoneOs.InDock[i];
                bool sel=phone.Now==PhoneOs.Screen.Home&&phone.Focused==app;
                DrawPhoneIcon(app,PhoneIconRect(app,sx,sy,sw,sh),sel,false);
            }
        }

        private void DrawPhoneIcon(PhoneApp app,Rect r,bool selected,bool showName)
        {
            if(selected)
            {
                UiBox(r.x-3,r.y-3,r.width+6,r.height+6,new Color(1,1,1,.92f),15);
            }
            UiBox(r.x,r.y,r.width,r.height,AppTint(app),12);
            UiBox(r.x,r.y,r.width,r.height*.46f,new Color(1,1,1,.12f),12);
            DrawPhoneAppGlyph(app,r.x,r.y,r.width);
            int badge=phone.Badge(app);
            if(badge>0)
            {
                UiBox(r.x+r.width-12,r.y-4,18,18,new Color(.96f,.22f,.22f),9);
                UiLabel(Scaled(r.x+r.width-12,r.y-4,18,18),badge>9?"9+":badge.ToString(),unitLeft,UiText);
            }
            if(showName)
            {
                var st=new GUIStyle(unitLeft){alignment=TextAnchor.MiddleCenter};
                UiLabel(Scaled(r.x-6,r.y+r.height+2,r.width+12,16),Fit(AppName(app),st,r.width+12),st,UiText);
            }
            // Mouse click support on icons.
            if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&Scaled(r.x,r.y,r.width,r.height).Contains(Event.current.mousePosition))
            {
                Event.current.Use();phone.Open(app);OnAppLaunched(app);
            }
        }

        private void DrawPhoneAppGlyph(PhoneApp app,float x,float y,float s)
        {
            float cx=x+s*.5f,cy=y+s*.5f;
            var st=new GUIStyle(menuCard){alignment=TextAnchor.MiddleCenter};
            string sym=app switch
            {
                PhoneApp.Phone=>"☎",PhoneApp.Messages=>"✉",PhoneApp.Maps=>"◎",PhoneApp.Music=>"♪",
                PhoneApp.Camera=>"◉",PhoneApp.Photos=>"❖",PhoneApp.Bank=>"₩",PhoneApp.Transit=>"B",
                PhoneApp.Taxi=>"T",PhoneApp.Radio=>"≈",PhoneApp.Car=>"◈",PhoneApp.Weather=>"☀",
                PhoneApp.Clock=>"12",PhoneApp.Health=>"♥",PhoneApp.Calculator=>"±",PhoneApp.Blocks=>"20",
                PhoneApp.Settings=>"≡",_=>"•"
            };
            UiLabel(Scaled(x,y,s,s),sym,st,Color.white);
        }

        private void DrawPhoneCall(float sx,float sy,float sw,float sh)
        {
            var c=phone.Call;
            UiBox(sx,sy,sw,sh,new Color(.05f,.07f,.11f,.97f),PhoneInnerR);
            // Avatar circle.
            UiBox(sx+sw*.5f-34,sy+62,68,68,new Color(.18f,.26f,.40f),34);
            var st=new GUIStyle(menuTitle){alignment=TextAnchor.MiddleCenter};
            UiLabel(Scaled(sx+sw*.5f-34,sy+62,68,68),"☎",st,UiText);
            var center=new GUIStyle(menuCard){alignment=TextAnchor.MiddleCenter};
            UiLabel(Scaled(sx+12,sy+140,sw-24,26),c.Name,center,UiText);
            string sub=c.Now==PhoneCall.State.Rings?Say("연결 중...","Calling...")
                :c.Now==PhoneCall.State.Comes?Say("수신 전화...","Incoming call...")
                :c.Now==PhoneCall.State.Ended?Say("통화 종료","Call ended")
                :Clock(phone.Clock-c.Talked);
            var subSt=new GUIStyle(menuSmall){alignment=TextAnchor.MiddleCenter};
            UiLabel(Scaled(sx+12,sy+168,sw-24,20),sub,subSt,UiMuted);

            // Speech bubble.
            if(!string.IsNullOrEmpty(c.Says))
            {
                UiBox(sx+14,sy+202,sw-28,68,new Color(1,1,1,.08f),14);
                var wrap=new GUIStyle(unitLeft){wordWrap=true,alignment=TextAnchor.UpperLeft};
                UiLabel(Scaled(sx+22,sy+210,sw-44,54),c.Says,wrap,UiText);
            }

            // Interactive call options.
            float oy=sy+286;
            for(int i=0;i<c.Options.Count;i++)
            {
                bool sel=i==c.Pick;
                bool hang=i==c.Options.Count-1;
                Color bg=hang?(sel?new Color(.90f,.20f,.22f):new Color(.55f,.14f,.16f)):(sel?UiMark:new Color(1,1,1,.12f));
                UiBox(sx+16,oy,sw-32,34,bg,12);
                var optSt=new GUIStyle(menuSmall){alignment=TextAnchor.MiddleCenter};
                UiLabel(Scaled(sx+20,oy,sw-40,34),c.Options[i],optSt,UiText);
                if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&Scaled(sx+16,oy,sw-32,34).Contains(Event.current.mousePosition))
                {Event.current.Use();c.Pick=i;HandleCallOption(c);}
                oy+=40;
            }
            if(c.Options.Count==0&&c.Now!=PhoneCall.State.Ended)
            {
                UiBox(sx+sw*.5f-28,sy+sh-92,56,56,new Color(.90f,.20f,.22f),28);
                UiLabel(Scaled(sx+sw*.5f-28,sy+sh-92,56,56),"✕",center,UiText);
            }
        }

        private void ReleasePhone()
        {
            if(phoneVoice!=null){Destroy(phoneVoice);phoneVoice=null;}
            foreach(var clip in new[]{phoneTap,phoneLock,phoneUnlock,phoneBanner,phoneRing,phoneHang,phoneShutter})if(clip!=null)Destroy(clip);
            phoneTap=phoneLock=phoneUnlock=phoneBanner=phoneRing=phoneHang=phoneShutter=null;
            ReleasePhoneCamera();
        }
    }
}
#endif
