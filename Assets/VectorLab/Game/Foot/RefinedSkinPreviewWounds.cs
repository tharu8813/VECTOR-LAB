#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The player hurt: struck on foot, limping, getting better by rest, food and medicine, and waking up in the hospital.
    public sealed partial class RefinedSkinPreview
    {
        private readonly Wounds wounds=new Wounds();
        private static readonly TownItem Prescription=new TownItem("처방약","Prescribed medicine",4500,TownItem.Look.Medicine);
        private const int DressingWon=20000,WardWon=60000,FoundWon=80000;
        // Whose falls were counted, and how many.
        private FootPlayer fallsOf;
        private int fallsKnown;
        private bool fainting;
        private float struckAt=-9;
        // With every tick of the drive, in the car as well.
        private void StepWounds()
        {
            if(wounds.Health<100)wounds.Step(Dt,foot==null||sitShare>0||seatOn!=null);if(foot==null)return;
            if(fallsOf!=foot){fallsOf=foot;fallsKnown=0;}
            if(foot.Falls!=fallsKnown)
            {
                fallsKnown=foot.Falls;struckAt=Time.unscaledTime;FootNoise(FootSound.Kind.Fall,Mathf.Clamp((float)foot.Blow*.08f,.35f,1));
                var grade=wounds.Strike(Wounds.Loss(foot.Blow,foot.BlowMass),0,!CityActive);foot.Stays=Wounds.Lies(grade,FootPlayer.Lies);
                Blames(grade);if(grade==Wounds.Grade.Out){foot.Out=true;if(!fainting)StartCoroutine(Faint());}
                else if(grade>=Wounds.Grade.Middle)Toast(UiIcon.Warning,CityActive?Say("다쳤습니다 · 병원에서 치료받으세요","You are hurt · see a doctor"):Say("다쳤습니다 · 쉬면 낫습니다","You are hurt · rest a while"));
            }
            foot.Limp=wounds.Limp;foot.Lame=!wounds.Runs;if(footView!=null)footView.Limp=wounds.Limp;
        }
        // Passed out: it goes dark, and they come to in a bed of the nearest hospital, or where they lay when there is none.
        private System.Collections.IEnumerator Faint()
        {
            fainting=true;var who=foot;for(int end=completed+260;completed<end&&foot==who;)yield return null;while(mending&&foot==who)yield return null;
            if(foot==who)
            {
                if(InShop)ClosePanel();CloseShopUi();kioskZoom=0;EndTrunk();SpatialCityVenues.Site ward=null;
                if(CityActive){float near=float.MaxValue;foreach(var s in SpatialCityVenues.All)if(s.Sort==SpatialCityVenues.Sort.Hospital){float d=new Vector2(s.Door.x-(float)foot.Position.X,s.Door.z-(float)foot.Position.Z).magnitude;if(d<near){near=d;ward=s;}}}
                bool others=OthersPay;int won=others?0:Math.Min(FoundWon,wallet.Account);
                yield return Fade(ward!=null?Say("정신을 잃었습니다 · 병원으로 옮겨집니다","You passed out · on the way to the hospital"):Say("정신을 잃었습니다","You passed out"),2.8f,()=>
                {
                    if(foot!=who)return;foot.Wake();wounds.Treat(50);if(ward==null)return;
                    Indoor.Thing bed=null;foreach(var t in HouseOf(ward).Things)if(t.What==ShopRooms.Use.Bed&&t.Arg==1){bed=t;break;}
                    if(bed!=null)Appear(bed.At,bed.Way*-1);else Appear(ward.Door+ward.Out*1.5f,ward.Out);if(won>0){wallet.Pay(won);spent+=won;}
                });
                if(ward!=null&&foot==who)Toast(UiIcon.Mark,others?Say("병원에서 깨어났습니다 · 치료비는 운전자가 냈습니다","You wake up in the hospital · the driver paid for it"):Say("병원에서 깨어났습니다 · 치료비 ","You wake up in the hospital · ")+Won(won));
            }
            // Another place or another car meanwhile.
            if(wounds.Now==Wounds.Grade.Out)wounds.Treat(50);fainting=false;
        }
        // Something eaten up, by what it was.
        private string Nourish(TownItem item)
        {
            if(item!=Prescription){wounds.Rest(Wounds.Meal);return item.Shape==TownItem.Look.Medicine?Say("약을 먹었습니다","You took the medicine"):Say("잘 먹었습니다","That was good");}
            bool hurt=wounds.Health<100;wounds.Medicine();return hurt?Say("약을 먹었습니다 · 몸이 점점 나아집니다","You took the medicine · it will get better"):Say("약을 먹었습니다","You took the medicine");
        }
        // Things out of the bag that are not eaten. True when it was of use.
        private bool Dress(TownItem item)
        {
            if(item.Korean!="반창고"||wounds.Now!=Wounds.Grade.Light)return false;bag.Remove(item);wounds.Rest(12);reachFor=.8f;FootNoise(FootSound.Kind.Soft,.2f);Toast(UiIcon.Mark,Say("반창고를 붙였습니다","You put on a plaster"));ClosePanel();return true;
        }
        private string WoundName()=>wounds.Now==Wounds.Grade.Light?Say("가벼운 부상","Lightly hurt"):wounds.Now==Wounds.Grade.Middle?Say("부상","Hurt"):wounds.Now==Wounds.Grade.None?Say("건강함","Healthy"):Say("심한 부상","Badly hurt");
        private void Doctor(Indoor.Thing t)
        {
            if(!Called(t.Arg))return;var grade=wounds.Now;
            Panel(Say("의사: 어디가 불편하세요?","Doctor: what is wrong?"),()=>
            {
                Line(Say("상태","Condition"),WoundName());
                if(grade<=Wounds.Grade.Light)Button(Say("진찰받기","Be examined"),"",()=>
                {
                    prescribed=true;ClosePanel();Toast(UiIcon.Mark,Say("의사: ","Doctor: ")+(wounds.Health<100?Say("가벼운 타박상입니다. 약을 드시고 무리하지 마세요","Only bruises. Take the medicine and rest"):Say("건강합니다. 가벼운 피로에는 비타민이 좋습니다","You are healthy. Vitamins help when you are tired")));
                });
                else if(grade==Wounds.Grade.Middle)Button(Say("상처 치료받기","Have the leg dressed"),Won(DressingWon),()=>Care(DressingWon,85,Say("상처를 치료하고 있습니다","The leg is being dressed")));
                else Button(Say("입원 치료받기","Stay for treatment"),Won(WardWon),()=>Care(WardWon,75,Say("입원해서 치료를 받고 있습니다","You stay for treatment")));
                Close();
            },()=>{queueNumber=0;queueDesk=-1;});
            void Care(int won,double to,string text)
            {
                if(!Afford(won,Say("치료비","Treatment")))return;prescribed=true;ClosePanel();
                StartCoroutine(Mends(to,text));
            }
        }

        private System.Collections.IEnumerator Mends(double to,string text)
        {yield return Fade(text,2.4f,()=>wounds.Treat(to));if(OnFoot)Toast(UiIcon.Mark,Say("치료를 마쳤습니다 · 약국 창구에서 처방약을 받으세요","All done · fetch your medicine at the counter"));}

        // ---- The display ----

        private Texture2D woundEdge;
        private void ReleaseWounds(){if(woundEdge!=null){Destroy(woundEdge);woundEdge=null;}}
        // Darker towards the edges the worse it is, and for a moment after a blow. A line about it only while there is something to say.
        private void DrawWounds(float w,float h)
        {
            if(wounds.Health>=100)return;float flash=1-Mathf.Clamp01((Time.unscaledTime-struckAt)/.9f),bad=Mathf.Clamp01((float)(LightEnds-wounds.Health)/45);
            if(woundEdge==null)
            {
                woundEdge=new Texture2D(64,64,TextureFormat.RGBA32,false,true){name="Hurt",wrapMode=TextureWrapMode.Clamp};
                for(int y=0;y<64;y++)for(int x=0;x<64;x++){float u=(x+.5f)/32-1,v=(y+.5f)/32-1,t=Mathf.Clamp01((Mathf.Sqrt(u*u+v*v)-.62f)/.75f);woundEdge.SetPixel(x,y,new Color(1,1,1,t*t*(3-2*t)));}woundEdge.Apply();
            }
            float dark=Mathf.Max(flash*.75f,bad*.72f);if(dark>.01f){var old=GUI.color;GUI.color=new Color(.10f*flash+.02f,.012f,.014f,dark*uiAlpha);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),woundEdge);GUI.color=old;}
            if(wounds.Now==Wounds.Grade.None||InShop||mendDark>.3f)return;
            string todo=wounds.Now==Wounds.Grade.Out?"":wounds.Working>0?Say("약이 듣고 있습니다","The medicine works"):wounds.Most>=100?Say("쉬면 낫습니다","Rest makes it better"):Say("병원에서 치료받으세요","See a doctor");
            const float wide=236;float left=w*.5f-wide*.5f,top=22;var tint=wounds.Now==Wounds.Grade.Light?UiMark:UiCaution;
            UiBox(left,top,wide,62,UiPanel,10);UiLabel(Scaled(left+14,top+6,wide-28,24),WoundName(),menuLabel,UiText);UiLabel(Scaled(left+14,top+6,wide-28,24),Mathf.CeilToInt((float)wounds.Health)+"%",menuRight,UiText);
            UiBox(left+14,top+33,wide-28,4,new Color(1,1,1,.16f),2);UiBox(left+14,top+33,(wide-28)*Mathf.Max(.01f,(float)wounds.Health/100),4,tint,2);
            UiLabel(Scaled(left+14,top+40,wide-28,18),todo,stateLeft,UiMuted);
        }
        private const float LightEnds=(float)Wounds.LightFrom+5;

        // ---- For checks and pictures ----

        // Struck three times: limps, passes out and wakes in the hospital, is treated there and takes the medicine.
        private System.Collections.IEnumerator WoundCheck(string folder)
        {
            System.Collections.IEnumerator Until(Func<bool> done,float seconds,string what){for(float end=Time.unscaledTime+seconds;!done()&&Time.unscaledTime<end;)yield return null;MenuCheckRequire(done(),what);}
            System.Collections.IEnumerator Pick(string name){int at=-1;for(int i=0;i<choices.Count;i++)if(!choices[i].Plain&&choices[i].Name.Contains(name))at=i;MenuCheckRequire(InShop&&at>=0,"A button "+name+" in "+choiceTitle);if(at>=0){choice=at;placeScript=true;yield return null;yield return null;yield return null;}}
            System.Collections.IEnumerator To(Indoor house,ShopRooms.Use what,int arg)
            {
                Indoor.Thing t=null;foreach(var q in house.Things)if(q.What==what&&!q.Taken&&(arg<0||q.Arg==arg)){t=q;break;}MenuCheckRequire(t!=null,"Has "+what);if(t==null)yield break;Appear(t.At,t.Way);footCamera.Turn(35,6);footCamera.Hold=1e6f;yield return Until(()=>placeNow==PlaceAct.Thing&&thingNear?.What==what,4,"At "+what);placeScript=true;yield return null;yield return null;yield return null;
            }
            var ahead=TrafficVector.FromAngle(foot.Heading);double Pace(){double from=0;return from+foot.Speed;}
            foot.Knock(ahead*3,7.4,1400);yield return Until(()=>foot.State==FootPlayer.Doing.Down&&foot.Lying>.95,4,"Lies");yield return MenuCheckPicture(folder,"wounds-1-down");
            MenuCheckRequire(wounds.Now==Wounds.Grade.Middle,"Hurt: "+wounds.Health);yield return Until(()=>foot.State==FootPlayer.Doing.Upright,12,"Up again");yield return Until(()=>Time.unscaledTime>struckAt+8,9,"A moment");footCamera.Behind(foot.Heading);footCamera.Turn(150,4);footCamera.Hold=1e6f;yield return MenuCheckPicture(folder,"wounds-2-stands");
            footScript=(TrafficVector.FromAngle(foot.Heading),true);double fastest=0;for(int i=0;i<4;i++){for(int end=completed+(i==0?200:33);completed<end;)yield return null;fastest=Math.Max(fastest,Pace());yield return MenuCheckPicture(folder,"wounds-3-limps-"+i);}
            MenuCheckRequire(fastest>.5&&fastest<2.2,"Cannot run: "+fastest);footScript=(default,false);
            int before=wallet.Account;foot.Knock(TrafficVector.FromAngle(foot.Heading)*4,15,1600);yield return Until(()=>wounds.Now==Wounds.Grade.Out&&foot.Out,3,"Passes out");yield return Until(()=>mending&&mendDark>=1,8,"Dark");yield return MenuCheckPicture(folder,"wounds-4-dark");yield return Until(()=>!mending,12,"Awake");
            MenuCheckRequire(foot!=null&&foot.State==FootPlayer.Doing.Upright&&indoor?.Site?.Sort==SpatialCityVenues.Sort.Hospital&&wallet.Account==before-FoundWon&&wounds.Now==Wounds.Grade.Middle,"In the hospital: "+indoor?.Site?.Sort+" "+wounds.Health);footCamera.Turn(140,4);yield return new WaitForSecondsRealtime(.6f);yield return MenuCheckPicture(folder,"wounds-5-ward");
            var house=indoor;if(house==null)yield break;yield return To(house,ShopRooms.Use.Reception,-1);yield return Pick(Say("진료 접수","Register"));yield return Until(()=>queueHouse==indoor&&queueDesk>=0,60,"The doctor calls");
            yield return To(house,ShopRooms.Use.Doctor,queueDesk);yield return MenuCheckPicture(folder,"wounds-6-doctor");yield return Pick(Say("상처 치료받기","Have the leg dressed"));yield return Until(()=>!mending&&wounds.Health>=85,12,"Treated");MenuCheckRequire(prescribed&&wounds.Runs,"May run again");
            bag.Clear();yield return To(house,ShopRooms.Use.Medicine,-1);MenuCheckRequire(bag.Count==1,"The medicine");OpenBag();yield return null;yield return Pick("처방약");yield return Until(()=>snack==null&&wounds.Working>0,30,"Takes it");yield return Until(()=>wounds.Health>=100,40,"Well again");yield return MenuCheckPicture(folder,"wounds-7-well");
            MenuCheckRequire(foot.Limp==0&&!foot.Lame,"No limp left");Debug.Log("VECTOR LAB WOUNDS | limped at "+fastest.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+" m/s, well again");
        }
        // Bodies that fall by themselves, as a row of pictures: bumped, struck by a car, and the player struck.
        private System.Collections.IEnumerator FallsCheck(string folder)
        {
            Func<TrafficVector> middle=null;float turned=1.2f;void See(){var m=middle();var at=new Vector3((float)m.X,0,(float)m.Z);at.y=(float)FootGround(at.x,at.z);cityEye=at+new Vector3(Mathf.Cos(turned)*3.6f,1.5f,Mathf.Sin(turned)*3.6f);cityAim=at+Vector3.up*.7f;cityFixed=true;cameraSnap=true;}
            System.Collections.IEnumerator Film(string name,int[] ticks){int from=completed;foreach(int t in ticks){while(completed<from+t){See();yield return null;}See();yield return new WaitForEndOfFrame();var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);frame.Apply();RenderCapture.Save(frame,System.IO.Path.Combine(folder,name+"-"+t.ToString("000")+".png"));Destroy(frame);}}
            var used=new System.Collections.Generic.HashSet<CityLife.Person>();
            // Nothing between them and the road that would stop a car, and not the player either.
            var met=new int[4];bool Open(CityLife.Person p){SpatialCity.Curb(p.Position.X,p.Position.Z,out double ox,out double oz);var side=TrafficVector.FromAngle(p.Heading)*.5;for(double s=0;s<10;s+=.5){var at=new TrafficVector(p.Position.X+side.X+ox*s,p.Position.Z+side.Z+oz*s);if((at-foot.Position).Length<2.5||footWorld.Field!=null&&footWorld.Field.Select(at.X,at.Z,1.2f,met)>0)return false;}
                // On a straight stretch: at a corner the way across the kerb turns under them, and the car goes by.
                foreach(double s in new[]{-2.5,2.5}){var at=p.Position+TrafficVector.FromAngle(p.Heading)*s;SpatialCity.Curb(at.X,at.Z,out double x,out double z);if(x*ox+z*oz<.97)return false;}return true;}
            CityLife.Person Next(bool open=false){CityLife.Person who=null;float best=70;foreach(var p in cityLife.People){float d=(float)(p.Position-foot.Position).Length;if(!used.Contains(p)&&p.Embodied&&p.Doing==CityLife.Doing.Walk&&p.Act==CityLife.Act.None&&!p.Within&&!p.Tours&&p.Friend==null&&p.With==null&&p.Ride==null&&p.Cab==null&&p.Bike==null&&d<best&&(!open||Open(p))){best=d;who=p;}}if(who!=null)used.Add(who);return who;}
            CityLife.Car Any(){foreach(var c in cityLife.Cars)if(!c.Parked&&!c.Loose&&c.Rig==null&&c.Out==null&&c.Body.Length<5&&(c.Body.Position-foot.Position).Length>60)return c;return null;}
            void Send(TrafficVector to,double heading,double speed){int k=cityLife.Cars.IndexOf(Any());if(k<0)return;var f=TrafficVector.FromAngle(heading);var at=to-f*(cityLife.Cars[k].Body.Length*.5+speed*.14+.4);cityLife.Stand(k,at.X,at.Z,heading);cityLife.Cars[k].Velocity=f*speed;}
            var steps=new[]{1,20,30,40,50,60,75,95,130,240,480,640,720,800};
            // The street fills in the first moments.
            var one=Next();for(int end=completed+120*150;completed<end&&one==null;){yield return null;one=Next();}MenuCheckRequire(one!=null,"Somebody in the street");if(one!=null){middle=()=>one.Body?.Middle??one.Position;turned=(float)one.Heading+1.4f;See();for(int i=0;i<40;i++)yield return null;cityLife.Bump(one,TrafficVector.FromAngle(one.Heading)*2.4,one.Position-TrafficVector.FromAngle(one.Heading));yield return Film("falls-1-bumped",new[]{1,12,24,36,50,70,100,150});}
            foreach(double speed in new[]{6.0,11}){CityLife.Person p=null;for(int end=completed+120*120;completed<end&&p==null;){p=Next(true);if(p==null)yield return null;}MenuCheckRequire(p!=null,"Somebody with a free way to them at "+speed);if(p==null)continue;middle=()=>p.Body?.Middle??p.Position;SpatialCity.Curb(p.Position.X,p.Position.Z,out double ox,out double oz);double way=Math.Atan2(-oz,-ox);turned=(float)way+2.2f;See();for(int i=0;i<40;i++)yield return null;
                // They walked on meanwhile: wait until the way to them is free again.
                for(int end=completed+120*20;completed<end&&!Open(p);){See();yield return null;}SpatialCity.Curb(p.Position.X,p.Position.Z,out ox,out oz);way=Math.Atan2(-oz,-ox);int before=cityLife.Fallen;Send(p.Position+TrafficVector.FromAngle(p.Heading)*.5,way,speed);yield return Film("falls-2-car-"+speed.ToString("00"),steps);MenuCheckRequire(cityLife.Fallen>before&&p.Hurt!=null,"The car struck somebody at "+speed);}
            // Another car may have come by meanwhile: well and on their feet first.
            for(int end=completed+120*25;completed<end&&(foot.State!=FootPlayer.Doing.Upright||fainting);)yield return null;wounds.Treat(100);
            // Away from the own car, into the road.
            foot.Position=foot.Before=foot.Position+footWorld.Car.Forward.Left*5;middle=()=>foot.Body?.Middle??foot.Position;turned=(float)foot.Heading+2.6f;See();for(int i=0;i<30;i++)yield return null;int falls=foot.Falls;Send(foot.Position,foot.Heading+1.1,8);yield return Film("falls-3-player",steps);MenuCheckRequire(foot.Falls>falls,"The car struck the player");
            // As it is seen in play.
            for(int end=completed+120*12;completed<end&&foot.State!=FootPlayer.Doing.Upright;)yield return null;MenuCheckRequire(foot.State==FootPlayer.Doing.Upright,"The player is up again");cityFixed=false;footCamera.Behind(foot.Heading);for(int i=0;i<30;i++)yield return null;foot.Knock(TrafficVector.FromAngle(foot.Heading)*4,5);yield return Own();
            System.Collections.IEnumerator Own(){int from=completed;foreach(int t in new[]{12,40,90,240}){while(completed<from+t)yield return null;yield return MenuCheckPicture(folder,"falls-4-own-"+t);}}
            Debug.Log("VECTOR LAB FALLS | "+cityLife.Bumps+" bumped, "+cityLife.Staggers+" kept their feet, the player "+foot.Staggers);
        }
        // Somebody of the town after a blow, from the side.
        private System.Collections.IEnumerator WoundedCheck(string folder)
        {
            CityLife.Person who=null;var at=new Vector3();float best=999;foreach(var p in cityLife.People){float d=(float)(p.Position-foot.Position).Length;if(p.Doing==CityLife.Doing.Walk&&p.Act==CityLife.Act.None&&p.Friend==null&&p.With==null&&p.Ride==null&&d<best){best=d;who=p;}}
            MenuCheckRequire(who!=null,"Somebody in the street");if(who==null)yield break;cityLife.Strike(who,7.4,1500);
            void See(float far){at=new Vector3((float)who.Position.X,0,(float)who.Position.Z);at.y=(float)FootGround(at.x,at.z);float a=(float)who.Heading+1.2f;cityEye=at+new Vector3(Mathf.Cos(a)*far,1.5f,Mathf.Sin(a)*far);cityAim=at+Vector3.up*.85f;cityFixed=true;cameraSnap=true;}
            System.Collections.IEnumerator Ticks(int n){for(int end=completed+n;completed<end;)yield return null;}
            yield return Ticks(180);See(3.2f);yield return MenuCheckPicture(folder,"wounded-1-down");
            for(int end=completed+120*25;completed<end&&(who.Doing==CityLife.Doing.Down||who.Doing==CityLife.Doing.Rise);)yield return null;MenuCheckRequire(who.Hurt!=null&&who.Hurt.Limp>.2&&who.Doing!=CityLife.Doing.Down,"Up and lame");yield return Ticks(420);
            for(int i=0;i<4;i++){yield return Ticks(38);See(3.2f);yield return MenuCheckPicture(folder,"wounded-2-limps-"+i);}cityFixed=false;Debug.Log("VECTOR LAB WOUNDED | "+who.Hurt?.Health.ToString("F0")+", "+who.Velocity.Length.ToString("F2")+" m/s");
        }
    }
}
#endif
