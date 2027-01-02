#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // The telephone of the player: taking it out and away, what the cross, the buttons and the keys do meanwhile, what one
    // hears of it, and how it lies in the hand.
    public sealed partial class RefinedSkinPreview
    {
        private readonly PhoneOs phone=new PhoneOs();
        private readonly Queue<PhoneKey> phoneKeys=new Queue<PhoneKey>();
        private PhoneKey? phoneHeld;private float phoneRepeat,phoneUpSince=-1;private int phoneUpFrames;private bool phoneRadio,phoneMusic,phoneWelcomed;
        private bool PhoneOut=>phone.Out;
        // Held up for longer than this the cross opens the large map instead, which it did before there was a telephone.
        private const float PhoneHoldsMap=.45f;
        private const KeyCode PhoneTakes=KeyCode.Q;
        private bool PhoneMay=>foot!=null&&boardWay==0&&approach<=0&&!InShop&&!ShopUiOpen&&!BigOpenNow&&!mending&&!fuelVisit.Choosing&&(cabAboard||foot.State==FootPlayer.Doing.Upright)&&!footCamera.Scope.HasValue&&trayAt!=TrayAt.Hands&&!cartOut;
        private bool PhoneKeyClashesWithShift=>!OnFoot&&powertrain!=null&&powertrain.ManualTransmission&&(keyCodes[(int)DriveKey.GearDown]==PhoneTakes||secondKeyCodes[(int)DriveKey.GearDown]==PhoneTakes);
        // Keys and buttons that belong to the telephone as long as it is out.
        private bool PhoneOwns(KeyCode key)=>PhoneOut&&(key==KeyCode.UpArrow||key==KeyCode.DownArrow||key==KeyCode.LeftArrow||key==KeyCode.RightArrow||key==KeyCode.Return||key==KeyCode.KeypadEnter||key==KeyCode.Backspace||key==KeyCode.Escape||key==KeyCode.E&&!CanBoardCab()||key==PhoneTakes);
        private bool PhoneOwnsPad(int button)=>PhoneOut&&button>=0&&button<=2;

        private void TakePhone()
        {
            if(!PhoneMay||PhoneOut)return;phoneKeys.Clear();phoneHeld=null;phoneUpSince=-1;phoneUpFrames=0;if(!phoneWelcomed){phoneWelcomed=true;phone.Message(PhoneContact.Bank,ContactName(PhoneContact.Bank),Say("벡터은행 모바일 뱅킹이 연결되었습니다. 현재 잔액은 ","Your account is linked. The balance is ")+Won(wallet.Account)+Say("입니다.","."));}phone.TakeOut();
        }
        private void PutPhone(){if(!PhoneOut)return;if(phoneShoots)EndShoot();if(phone.Busy)HangUp();phone.PutAway();phoneHeld=null;KeepDPad();}
        // Once a frame while nothing else is open. True when the telephone has the hands.
        private bool UpdatePhone()
        {
            StepPhone(Mathf.Min(Time.unscaledDeltaTime,.1f));
            if(!PhoneOut){if(!HandsOff&&!TouchTyping&&PhoneMay&&!PhoneKeyClashesWithShift&&Input.GetKeyDown(PhoneTakes)){TakePhone();return true;}return false;}
            if(!PhoneMay){PutPhone();return false;}
            if(!HandsOff)
            {
                // The menu comes over it, and whoever gets into a car or a shop puts it away.
                if(PadPressed(PadAction.Pause))return false;if(KeyPressed(DriveKey.Navigation)){PutPhone();return false;}
                if(PadPressed(PadAction.Foot)||KeyPressed(DriveKey.Foot)){PutPhone();return false;}
                ReadPhoneKeys();
            }
            while(phoneKeys.Count>0&&PhoneOut)WorkPhone(phoneKeys.Dequeue());
            return true;
        }
        private void ReadPhoneKeys()
        {
            PhoneKey? now=null;
            void Key(KeyCode code,PhoneKey key,bool holds){if(Input.GetKeyDown(code))phoneKeys.Enqueue(key);if(holds&&Input.GetKey(code))now=key;}
            Key(KeyCode.UpArrow,PhoneKey.Up,true);Key(KeyCode.DownArrow,PhoneKey.Down,true);Key(KeyCode.LeftArrow,PhoneKey.Left,true);Key(KeyCode.RightArrow,PhoneKey.Right,true);
            Key(KeyCode.Return,PhoneKey.Select,false);Key(KeyCode.KeypadEnter,PhoneKey.Select,false);Key(KeyCode.Backspace,PhoneKey.Back,false);Key(KeyCode.Escape,PhoneKey.Back,false);Key(KeyCode.E,PhoneKey.Other,false);
            if(Input.GetKeyDown(PhoneTakes)){phoneKeys.Clear();PutPhone();return;}
            if(phoneShoots&&Input.GetMouseButtonDown(0))phoneKeys.Enqueue(PhoneKey.Select);
            if(gamepadEnabled&&gamepadArmed&&!padProfile.ExplicitDevices&&PadFocus)
            {
                float side=DPad(5),up=DPad(6);
                // The press that took it out, still held: the map was meant.
                if(phoneUpSince>=0){if(up<=.5f)phoneUpSince=-1;else{phoneUpFrames++;if(Time.unscaledTime-phoneUpSince>PhoneHoldsMap&&phoneUpFrames>8){phoneUpSince=-1;PutPhone();if(HasTown)OpenTownMap();else Toast(UiIcon.Mark,PlayerText("Wheel.NoMap"));}return;}}
                if(Mathf.Abs(up)>.5f){now=up>0?PhoneKey.Up:PhoneKey.Down;if(Mathf.Abs(padUpBefore)<=.5f)phoneKeys.Enqueue(now.Value);}else if(Mathf.Abs(side)>.5f){now=side>0?PhoneKey.Right:PhoneKey.Left;if(Mathf.Abs(padSideBefore)<=.5f)phoneKeys.Enqueue(now.Value);}
                if(PadButtonDown(0,0))phoneKeys.Enqueue(PhoneKey.Select);if(PadButtonDown(0,1))phoneKeys.Enqueue(PhoneKey.Back);if(PadButtonDown(0,2))phoneKeys.Enqueue(PhoneKey.Other);
            }
            // Held, it goes on by itself.
            if(now!=phoneHeld||now==null){phoneHeld=now;phoneRepeat=.42f;}else if((phoneRepeat-=Time.unscaledDeltaTime)<=0){phoneRepeat=.10f;phoneKeys.Enqueue(now.Value);}
            KeepDPad();
        }
        private void WorkPhone(PhoneKey key)
        {
            if(phoneShoots){ShootKey(key);return;}
            // The news that has just come in, from anywhere but an app that needs the button.
            if(key==PhoneKey.Other&&phone.Call==null&&phone.Now!=PhoneOs.Screen.App){var news=phone.Banners.Count>0?phone.Banners[phone.Banners.Count-1]:phone.Missed.Count>0?phone.Missed[0]:null;if(news==null)return;if(news.App==PhoneApp.Messages)phone.Open(PhoneApp.Messages,1,(int)news.With);else{phone.Open(news.App);OnAppLaunched(news.App);}phone.Banners.Clear();phone.Missed.Clear();return;}
            switch(phone.Press(key))
            {
                case PhoneOs.Asks.PutAway:PutPhone();break;case PhoneOs.Asks.Option:ChooseInCall();break;case PhoneOs.Asks.Answer:AnswerCall();break;case PhoneOs.Asks.Hang:HangUp();break;
                case PhoneOs.Asks.Launch:OnAppLaunched(phone.App);break;case PhoneOs.Asks.App:HandleAppKey(key);break;
            }
        }
        // Time goes on in it, wherever it is.
        private float phonePower=.93f;private bool phoneRang;
        private void StepPhone(float dt)
        {
            if(!running){if(phoneLoop!=null&&phoneLoop.isPlaying)phoneLoop.Stop();return;}
            phone.Step(dt);if(foot!=null&&!RidingCar&&!BusAboard&&!Riding)phoneWalked+=foot.Speed*dt;phonePower=Mathf.Clamp(phonePower+(foot==null?dt/240:PhoneOut?-dt/2400:-dt/9000),.05f,1);
            if(phone.Watch.Rang){phone.Watch.Rang=false;phone.Notify(PhoneApp.Clock,Say("타이머","Timer"),Say("시간이 다 되었습니다","Time is up"));phoneRang=true;}
            StepCall();StepBank();PhoneNoises();
        }

        private string ContactName(PhoneContact c)
        {
            switch(c)
            {
                case PhoneContact.Tow:return Say("긴급 견인","Tow Service");
                case PhoneContact.Valet:return Say("대리 운전","Valet driver");
                case PhoneContact.Taxi:return Say("콜택시","Call Taxi");
                case PhoneContact.Bank:return Say("벡터은행","Vector Bank");
                case PhoneContact.Witness:return Say("목격자","Witness");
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


        // ---- What one hears of it ----

        private AudioSource phoneVoice,phoneLoop;private readonly Dictionary<string,AudioClip> phoneClips=new Dictionary<string,AudioClip>();
        private AudioClip PhoneClip(string name)
        {
            if(phoneClips.TryGetValue(name,out var had)&&had!=null)return had;const int rate=24000;double long_=name=="Ring"?2.4:name=="Back"?3:name=="Alarm"?1.6:name=="News"?.8:name=="Hang"?.9:name=="Shutter"?.22:.09;
            var data=new float[(int)(rate*long_)];uint seed=11;double low=0;
            double Bell(double t,double at,double f,double fade=9)=>t<at?0:(Math.Sin(2*Math.PI*f*(t-at))+.28*Math.Sin(2*Math.PI*f*3.93*(t-at))*Math.Exp(-(t-at)*24))*Math.Exp(-(t-at)*fade)*Math.Min(1,(t-at)*400);
            for(int i=0;i<data.Length;i++)
            {
                double t=i/(double)rate,v=0;unchecked{seed=1664525u*seed+1013904223u;}double n=(seed>>8)/8388607.5-1;low+=(n-low)*.3;
                switch(name)
                {
                    // A small tune of its own on wooden bars.
                    case "Ring":{double[] at={0,.18,.36,.60,.78,1.02,1.20,1.44},f={523.3,784,659.3,880,784,587.3,698.5,523.3};for(int k=0;k<at.Length;k++)v+=.5*Bell(t,at[k],f[k]*1.5,7);break;}
                    // What one hears while it rings at the other end.
                    case "Back":v=t<1?.35*(Math.Sin(2*Math.PI*440*t)+Math.Sin(2*Math.PI*480*t))*Math.Min(1,Math.Min(t,1-t)*60):0;break;
                    case "Alarm":for(int k=0;k<6;k++)v+=.5*Bell(t,k%3*.14+k/3*.8,1046.5,12);break;
                    case "News":v=.5*Bell(t,0,1174.7,9)+.5*Bell(t,.13,1568,7);break;case "Hang":v=t%.3<.16?.4*Math.Sin(2*Math.PI*425*t):0;break;
                    case "Shutter":v=(n-low)*(Math.Exp(-t*90)+.9*Math.Exp(-Math.Abs(t-.10)*140))*.8;break;case "Lock":v=(n-low)*Math.Exp(-t*160)*.6+.3*Math.Sin(2*Math.PI*620*t)*Math.Exp(-t*70);break;
                    case "Unlock":v=(n-low)*Math.Exp(-t*200)*.4+.3*Math.Sin(2*Math.PI*980*t)*Math.Exp(-t*60);break;default:v=.5*Math.Sin(2*Math.PI*1350*t)*Math.Exp(-t*170)+(n-low)*.25*Math.Exp(-t*300);break;
                }
                data[i]=Mathf.Clamp((float)v*.8f,-1,1);
            }
            var clip=AudioClip.Create("Phone "+name,data.Length,1,rate,false);clip.SetData(data,0);phoneClips[name]=clip;return clip;
        }
        private AudioSource PhoneSource(ref AudioSource voice){if(voice==null){voice=gameObject.AddComponent<AudioSource>();voice.playOnAwake=false;voice.spatialBlend=0;voice.dopplerLevel=0;}return voice;}
        private void PhoneSound(string name,float gain){if(soundMuted||Application.isBatchMode)return;PhoneSource(ref phoneVoice).PlayOneShot(PhoneClip(name),gain);}
        private void PhoneNoises()
        {
            while(phone.Noises.Count>0)switch(phone.Noises.Dequeue()){case PhoneOs.Noise.Tap:PhoneSound("Tap",.10f);break;case PhoneOs.Noise.Lock:PhoneSound("Lock",.22f);break;case PhoneOs.Noise.Unlock:PhoneSound("Unlock",.20f);break;case PhoneOs.Noise.Banner:PhoneSound("News",.24f);break;case PhoneOs.Noise.Hang:PhoneSound("Hang",.16f);break;}
            if(phoneRang){phoneRang=false;if(!phone.Silent)PhoneSound("Alarm",.34f);}
            string loop=phone.Call?.Now==PhoneCall.State.Rings?"Back":phone.Call?.Now==PhoneCall.State.Comes&&!phone.Silent?"Ring":null;if(soundMuted||Application.isBatchMode)loop=null;
            if(loop==null){if(phoneLoop!=null&&phoneLoop.isPlaying)phoneLoop.Stop();return;}var clip=PhoneClip(loop);PhoneSource(ref phoneLoop);if(phoneLoop.isPlaying&&phoneLoop.clip==clip)return;phoneLoop.clip=clip;phoneLoop.loop=true;phoneLoop.volume=loop=="Ring"?.30f:.14f;phoneLoop.Play();
        }

        // ---- In the hand ----

        private GameObject phoneThing;private bool phoneHeldUp;
        private readonly List<Material> phoneThingMaterials=new List<Material>();
        // Before the figure is drawn: the right hand comes up with it, unless it has something else to do.
        private void HoldPhone()
        {
            bool shows=PhoneOut&&!RidingCar&&!phoneShoots&&footView!=null&&heldThing==null&&!UmbrellaOut;if(!shows){if(phoneHeldUp){phoneHeldUp=false;footView?.Hand(PlaceHand);}if(phoneThing!=null&&phoneThing.activeSelf)phoneThing.SetActive(false);return;}
            phoneHeldUp=true;bool call=phone.Busy;footView.Hand(footView.InFront(phoneShoots?new Vector3(.06f,1.46f,.42f):call?new Vector3(.12f,1.50f,.07f):new Vector3(.10f,1.22f,.31f)));
        }
        // After it: where the palm came to lie.
        private void CarryPhone()
        {
            if(!phoneHeldUp||footView==null)return;if(phoneThing==null)
            {
                phoneThing=new GameObject("Telephone");phoneThing.transform.SetParent(transform,false);
                GameObject Part(string name,Vector3 at,Vector3 size,Color color,float glow){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;var c=g.GetComponent<Collider>();if(c!=null)Destroy(c);g.transform.SetParent(phoneThing.transform,false);g.transform.localPosition=at;g.transform.localScale=size;var r=g.GetComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;var m=new Material(PlaceMaterial("Telephone "+name,color,.75f,.3f));if(glow>0)RenderMaterials.SetGlow(m,color*glow);r.sharedMaterial=m;phoneThingMaterials.Add(m);return g;}
                Part("body",Vector3.zero,new Vector3(.074f,.152f,.009f),new Color(.10f,.11f,.13f),0);Part("screen",new Vector3(0,0,-.0047f),new Vector3(.068f,.146f,.001f),new Color(.35f,.50f,.72f),1.1f);Part("lenses",new Vector3(-.018f,.052f,.0055f),new Vector3(.030f,.032f,.003f),new Color(.03f,.03f,.035f),0);
            }
            if(!phoneThing.activeSelf)phoneThing.SetActive(true);var by=Riding||BusAboard?carrier:transform;if(phoneThing.transform.parent!=by)phoneThing.transform.SetParent(by,false);
            footView.Palm(out var palm,out var ahead);phoneThing.transform.localPosition=palm+Vector3.up*(phone.Busy?.02f:.045f)+ahead*.012f;phoneThing.transform.localRotation=phone.Busy?Quaternion.LookRotation(Quaternion.Euler(0,90,0)*ahead)*Quaternion.Euler(0,0,24):Quaternion.LookRotation(ahead)*(phoneShoots?Quaternion.Euler(0,0,90):Quaternion.Euler(38,0,0));
        }
        private void ReleasePhone()
        {
            if(phoneLoop!=null&&phoneLoop.isPlaying)phoneLoop.Stop();
            if(phoneShoots)EndShoot();phone.PutAway();phoneKeys.Clear();foreach(var c in phoneClips.Values)if(c!=null)Destroy(c);phoneClips.Clear();
            foreach(var t in new UnityEngine.Object[]{phonePicture,phoneApp,phoneMap,phoneSquare,phoneSheen,phoneThing,phoneFigures})if(t!=null)Destroy(t);phonePicture=phoneApp=phoneMap=null;phoneSquare=phoneSheen=null;phoneFigures=null;for(int i=0;i<phoneWalls.Length;i++){if(phoneWalls[i]!=null)Destroy(phoneWalls[i]);phoneWalls[i]=null;}phoneThing=null;foreach(var m in phoneThingMaterials)if(m!=null)Destroy(m);phoneThingMaterials.Clear();phoneStyles.Clear();ReleasePhotos();
        }
    }
}
#endif
