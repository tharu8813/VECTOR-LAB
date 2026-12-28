#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The telephone and those one calls with it, worked in the built game with a pretended pad and with pictures. In three
    // parts, which can run at the same time: what is on the glass, the rides and the car, the police and an accident.
    // -vector-render-city 1 -vector-render-seoul -vector-render-city-phone <folder> [apps|rides|law]
    public sealed partial class RefinedSkinPreview
    {
        private System.Collections.IEnumerator PhoneCheck(string folder)
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-vector-render-city-phone");string part=at+2<args.Length&&!args[at+2].StartsWith("-",StringComparison.Ordinal)?args[at+2]:"apps";
            Application.runInBackground=true;System.IO.Directory.CreateDirectory(folder);menuCheckError=null;showDrivingHud=true;scriptedDrive=true;scriptedThrottle=0;scriptedBrake=1;footOutSince=-99;for(float late=Time.unscaledTime+30;(!CityActive||cityLife==null)&&Time.unscaledTime<late;)yield return null;
            MenuCheckRequire(CityActive&&cityLife!=null,"City");if(cityLife==null)yield break;menuReady=true;menu=new GameMenu(gameSettings,this);menuCheck=true;xinputPads.Pretend=new XInputPads.State();gamepadEnabled=menuPadUsed=true;yield return null;yield return Hold(1);
            double townFrom=cityLife.World.Time;float realFrom=Time.unscaledTime;AskFoot();yield return Until(()=>OnFoot&&boardWay==0,14,"On foot");if(!OnFoot)yield break;yield return Hold(.5f);if(part=="rides")yield return PhoneRides(folder);else if(part=="claim")yield return PhoneClaim(folder);else yield return PhoneApps(folder);
            xinputPads.Pretend=null;menuPadUsed=false;Debug.Log("VECTOR LAB PHONE CHECK PACE | "+((cityLife.World.Time-townFrom)/(Time.unscaledTime-realFrom)).ToString("0.00"));Debug.Log(menuCheckError==null?"VECTOR LAB PHONE CHECK PASS | "+part:"VECTOR LAB PHONE CHECK FAIL | "+part+" | "+menuCheckError);
        }
        private System.Collections.IEnumerator Hold(float seconds,int buttons=0,float lx=0,float ly=0){xinputPads.Pretend=new XInputPads.State{Buttons=(ushort)buttons,Lx=(short)(lx*32767),Ly=(short)(-ly*32767)};float end=Time.unscaledTime+seconds;int frames=0;do{yield return null;frames++;}while(Time.unscaledTime<end||frames<3);}
        private System.Collections.IEnumerator Push(params int[] buttons){foreach(int b in buttons){yield return Hold(.05f,b);yield return Hold(.05f);}}
        private System.Collections.IEnumerator Until(Func<bool> done,float seconds,string what){
            // Counted by the clock of the town, which is slow when several checks run at once.
            float late=Time.unscaledTime+seconds*3+5;double end=cityLife.World.Time+seconds;while(!done()&&Time.unscaledTime<late&&cityLife.World.Time<end)yield return null;MenuCheckRequire(done(),what+(done()?"":" after "+(seconds-(end-cityLife.World.Time)).ToString("0")+" s"));
        }
        private System.Collections.IEnumerator PhonePicture(string folder,string name){yield return MenuCheckPicture(folder,"phone-"+name);}
        // By the cross to an app and into it, as a player would.
        private System.Collections.IEnumerator OpensApp(PhoneApp app)
        {
            if(!PhoneOut)yield return Push(PadUp);yield return Hold(.45f);if(phone.Now==PhoneOs.Screen.Locked){yield return Push(PadA);yield return Hold(.4f);}for(int i=0;i<4&&phone.Now==PhoneOs.Screen.App;i++){yield return Push(PadB);yield return Hold(.15f);}yield return Hold(.3f);
            int dock=Array.IndexOf(PhoneOs.InDock,app),home=Array.IndexOf(PhoneOs.OnHome,app),row=dock>=0?PhoneOs.HomeRows:home/PhoneOs.Columns,column=dock>=0?dock:home%PhoneOs.Columns;
            for(int i=0;i<12&&phone.Row!=row;i++)yield return Push(phone.Row<row?PadDown:PadUp);for(int i=0;i<6&&phone.Column!=column;i++)yield return Push(phone.Column<column?PadRight:PadLeft);MenuCheckRequire(phone.Focused==app,"The cross gets to "+app+", not "+phone.Focused);yield return Push(PadA);yield return Hold(.55f);MenuCheckRequire(phone.Now==PhoneOs.Screen.App&&phone.App==app,"A opens "+app);
        }
        private System.Collections.IEnumerator PicksRow(string title)
        {
            FillApp();int want=-1,n=0;foreach(var r in phoneRows)if(r.Takes){if(r.Title.IndexOf(title,StringComparison.Ordinal)>=0&&want<0)want=n;n++;}MenuCheckRequire(want>=0,phone.App+" has "+title);if(want<0)yield break;for(int i=0;i<80&&phone.Focus!=want;i++)yield return Push(phone.Focus<want?PadDown:PadUp);MenuCheckRequire(phone.Focus==want,"In focus: "+title);
        }
        private System.Collections.IEnumerator ChoosesInCall(string option)
        {
            yield return Until(()=>phone.Call!=null&&phone.Call.Now==PhoneCall.State.Talks&&phone.Call.Options.Count>0,6,"They answer");var c=phone.Call;if(c==null)yield break;int at=c.Options.FindIndex(o=>o.StartsWith(option,StringComparison.Ordinal));MenuCheckRequire(at>=0,"One can say "+option+", not "+string.Join(", ",c.Options));if(at<0)yield break;yield return Hold(.4f);for(int i=0;i<9&&c.Pick!=at;i++)yield return Push(c.Pick<at?PadDown:PadUp);yield return Push(PadA);
        }

        private System.Collections.IEnumerator PhoneApps(string folder)
        {
            var stood=foot.Position;int jumps=foot.Landings;bool umbrella=umbrellaUsed!=null;int eaten=mealsEaten;
            yield return Push(PadUp);MenuCheckRequire(PhoneOut&&!menu.Open,"D-pad up takes it out");yield return Hold(.22f);yield return PhonePicture(folder,"01a-comes");yield return Hold(.7f);yield return PhonePicture(folder,"01-lock");yield return Push(PadA);yield return Hold(.10f);yield return PhonePicture(folder,"02a-unlocks");yield return Hold(5);MenuCheckRequire(phone.Now==PhoneOs.Screen.Home,"A unlocks it");yield return PhonePicture(folder,"02-home");
            foreach(var app in new[]{PhoneApp.Bank,PhoneApp.Transit,PhoneApp.Taxi,PhoneApp.Car,PhoneApp.Radio,PhoneApp.Weather,PhoneApp.Clock,PhoneApp.Health,PhoneApp.Calculator,PhoneApp.Blocks,PhoneApp.Settings,PhoneApp.Phone,PhoneApp.Messages,PhoneApp.Maps,PhoneApp.Music})
            {
                yield return OpensApp(app);
                switch(app)
                {
                    case PhoneApp.Transit:{transitCard=-1;int had=wallet.Account;yield return PicksRow(Say("모바일 카드","Get a mobile"));yield return Push(PadA);yield return Hold(.1f);yield return PicksRow(Say("충전","Top up"));yield return Push(PadRight,PadA);yield return Hold(.2f);MenuCheckRequire(transitCard==20000&&wallet.Account==had-CardPrice-20000,"The card is made and topped up: "+transitCard);MenuCheckRequire(phoneRows.FindAll(r=>r.Face==null&&r.Takes).Count>=10,"Buses and trains: "+phoneRows.Count);
                        foreach(var l in BusStops.Lines)MenuCheckRequire(phoneRows.Exists(r=>r.Title.StartsWith(l.Number+Say("번 버스"," bus"),StringComparison.Ordinal)),"Bus "+l.Number);int calls=0;foreach(var k in MetroTrack.All)calls+=k.Calls.Length;MenuCheckRequire(BusStops.Lines.Length==4&&MetroTrack.All.Length==4,"Four of each");
                        foreach(var k in MetroTrack.All){string line=MetroLine.Title(k.Line,PlayerKorean)+" "+MetroLine.Way(k.Way,PlayerKorean);int rows=phoneRows.FindAll(r=>r.Title==line).Count;MenuCheckRequire(rows==k.Calls.Length,line+": "+rows+" of "+k.Calls.Length);foreach(var c in k.Calls)MenuCheckRequire(phoneRows.Exists(r=>r.Title!=null&&r.Title.StartsWith(MetroLine.Name(c.Station,PlayerKorean),StringComparison.Ordinal)),"Station "+c.Station);}
                        yield return PhonePicture(folder,"app-Transit-top");yield return PicksRow(BusStops.Lines[3].Number+Say("번 버스"," bus"));yield return Hold(.3f);yield return PhonePicture(folder,"app-Transit-buses");yield return PicksRow(MetroLine.Title(1,PlayerKorean));yield return Hold(.3f);yield return PhonePicture(folder,"app-Transit-line2");yield return PicksRow(MetroLine.Title(0,PlayerKorean));yield return Hold(.3f);break;}
                    case PhoneApp.Car:{bool on=HeadlightsOn;yield return PicksRow(Say("전조등","Headlamps"));yield return Push(PadA);MenuCheckRequire(HeadlightsOn!=on,"The lamps of the car");yield return PicksRow(Say("비상등","Hazard"));yield return Push(PadA);MenuCheckRequire(controls.Hazards,"The hazard lights");break;}
                    case PhoneApp.Radio:yield return PicksRow(Say("라디오","Radio"));yield return Push(PadA);yield return Hold(.5f);MenuCheckRequire(radio.On&&phoneRadio,"The wireless in the hand");break;
                    case PhoneApp.Music:yield return PicksRow(Say("재생","Play"));yield return Push(PadA);yield return Hold(.5f);MenuCheckRequire(phoneMusic&&!phoneRadio&&!radio.On,"Music in place of the wireless");break;
                    case PhoneApp.Clock:yield return Push(PadA);yield return Hold(.6f);MenuCheckRequire(phone.Watch.Runs&&phone.Watch.Time>.3,"The stopwatch runs");yield return PicksRow(Say("타이머 시작","Start the timer"));yield return Push(PadA);MenuCheckRequire(phone.Watch.Counts,"The timer runs");break;
                    case PhoneApp.Calculator:phone.Calculator.Pick=4;yield return Push(PadA,PadRight,PadRight,PadRight,PadA,PadLeft,PadA);for(int i=0;i<4;i++)yield return Push(PadDown);for(int i=0;i<3;i++)yield return Push(PadRight);yield return Push(PadA);MenuCheckRequire(phone.Calculator.Text=="63","7 × 9 = "+phone.Calculator.Text);break;
                    case PhoneApp.Blocks:for(int i=0;i<14;i++)yield return Push(i%4==0?PadLeft:i%4==1?PadDown:i%4==2?PadRight:PadDown);MenuCheckRequire(phone.Blocks.Score>0,"2048 is played");break;
                    case PhoneApp.Settings:yield return PicksRow(Say("배경화면","Wallpaper"));break;
                    case PhoneApp.Maps:yield return PicksRow(PlaceName("Tower",default));yield return Push(PadA);for(float late=Time.unscaledTime+4;!Guiding&&Time.unscaledTime<late;)yield return null;MenuCheckRequire(Guiding,"The way to the tower");yield return Hold(.3f);break;
                }
                yield return PhonePicture(folder,"app-"+app);if(app==PhoneApp.Messages){yield return Push(PadA);yield return Hold(.5f);MenuCheckRequire(phone.Page==1,"A conversation");yield return PhonePicture(folder,"app-Messages-one");}
                if(app==PhoneApp.Taxi){yield return Push(PadA);yield return Hold(.5f);MenuCheckRequire(phone.Page==1,"A destination");yield return PhonePicture(folder,"app-Taxi-to");}if(app==PhoneApp.Settings){yield return Push(PadA);}
            }
            MenuCheckRequire(foot.Landings==jumps&&(foot.Position-stood).Length<.6&&umbrellaUsed!=null==umbrella&&mealsEaten==eaten&&!BagOpen&&!footStride,"The buttons did nothing else: "+(foot.Position-stood).Length);
            yield return OpensApp(PhoneApp.Camera);MenuCheckRequire(phoneShoots,"The camera");yield return Hold(.5f);yield return PhonePicture(folder,"camera");yield return Push(PadUp,PadUp,PadUp);MenuCheckRequire(phoneZoom>1.5f,"It comes nearer");yield return Push(PadA);yield return Hold(.4f);yield return Push(PadX);yield return Hold(.7f);yield return PhonePicture(folder,"camera-selfie");yield return Push(PadA);yield return Hold(.5f);MenuCheckRequire(phonePhotos.Count==2,"Two pictures: "+phonePhotos.Count);yield return Push(PadB);yield return Hold(.5f);MenuCheckRequire(!phoneShoots&&PhoneOut,"Out of the camera");
            yield return OpensApp(PhoneApp.Photos);yield return PhonePicture(folder,"app-Photos");yield return Push(PadA);yield return Hold(.5f);yield return PhonePicture(folder,"app-Photos-one");yield return Push(PadX);MenuCheckRequire(phonePhotos.Count==1,"One is thrown away");
            // Walking with it; then away, and the map by holding on.
            yield return Push(PadB);yield return Hold(.2f);if(phone.Now==PhoneOs.Screen.App)yield return Push(PadB);var from=foot.Position;for(float late=Time.unscaledTime+8;(foot.Position-from).Length<3&&Time.unscaledTime<late;)yield return Hold(.1f,0,0,1);MenuCheckRequire((foot.Position-from).Length>1.5&&PhoneOut,"One can walk with it: "+(foot.Position-from).Length);yield return PhonePicture(folder,"walks");yield return Hold(.2f);yield return Push(PadB);yield return Hold(.6f);MenuCheckRequire(!PhoneOut,"B puts it away");
            CycleDrivingCamera();for(int i=0;i<4&&!footCamera.First;i++)CycleDrivingCamera();yield return Push(PadUp);yield return Hold(.8f);yield return PhonePicture(folder,"first-person");yield return Push(PadB);yield return Hold(.5f);MenuCheckRequire(!PhoneOut,"B puts it away again");yield return Hold(1.2f,PadUp);MenuCheckRequire(menu.Open&&menu.Page==MenuPage.Town&&!PhoneOut,"Held, it is the large map: "+PhoneOut+menu.Open+boardWay);yield return Hold(.3f);yield return PhonePicture(folder,"map-held");menu.Cancel();yield return Hold(.2f);
        }

        // What the game shows of a car in the town, from beside it.
        private System.Collections.IEnumerator Watches(string folder,string name,TrafficVehicle b,double side=5,double ahead=7,double high=2.3)
        {
            var eye=b.Position+b.Forward*ahead+b.Forward.Left*side;cityEye=new Vector3((float)eye.X,(float)(OpenLevel(eye.X,eye.Z)+high),(float)eye.Z);cityAim=new Vector3((float)b.Position.X,(float)OpenLevel(b.Position.X,b.Position.Z)+1,(float)b.Position.Z);cityFixed=true;cameraSnap=true;yield return Hold(.35f);yield return PhonePicture(folder,name);cityFixed=false;cameraSnap=true;yield return Hold(.1f);
        }
        private System.Collections.IEnumerator PhoneRides(string folder)
        {
            // A taxi to the hospital, by the app.
            yield return OpensApp(PhoneApp.Taxi);yield return PicksRow(PlaceName("Hospital",default));yield return Push(PadA);yield return Hold(.3f);yield return Push(PadA);yield return Hold(.5f);MenuCheckRequire(cityLife.Cab!=null&&cabGoal.HasValue,"A taxi is on its way");yield return PhonePicture(folder,"taxi-comes");
            double told=-9;yield return Until(()=>{var t=cityLife.Cab;if(t!=null&&cityLife.World.Time>told+5){told=cityLife.World.Time;var w=t.Car.Body;Debug.Log(FormattableString.Invariant($"VECTOR LAB TAXI | me {FootMap.X:F0}:{FootMap.Z:F0} taxi {w.Position.X:F0}:{w.Position.Z:F0} lane {w.Lane} for {t.Place} missed {t.Misses} {w.Speed:F1} m/s {w.Wait} {w.Driver?.Errand?.Now} free {w.Driver?.Free}"));}return t==null||t.Now==CityLife.Ride.Waits;},230,"The taxi comes");var cab=cityLife.Cab;MenuCheckRequire(cab!=null&&cab.Now==CityLife.Ride.Waits,"It waits");if(cab==null)yield break;yield return Hold(1.2f);yield return PhonePicture(folder,"taxi-rings");if(phone.Call?.Now==PhoneCall.State.Comes){if(!PhoneOut){yield return Push(PadUp);yield return Hold(.5f);}yield return PhonePicture(folder,"taxi-call");yield return Push(PadA);yield return ChoosesInCall(Say("지금 갈게요","I am coming"));yield return Hold(.5f);}
            if(PhoneOut)PutPhone();var door=CityLife.At(cab.Car,cab.Car.Body.Width*.5+1.2,0);Appear(new Vector3((float)door.X,(float)OpenLevel(door.X,door.Z),(float)door.Z),Vector3.forward);yield return Hold(.5f);MenuCheckRequire(CanBoardCab(),"One can get in");yield return PhonePicture(folder,"taxi-waits");yield return Push(0x8000);yield return Until(()=>cabAboard&&!mending,4,"In the taxi");yield return Hold(7);yield return PhonePicture(folder,"taxi-rides");
            yield return OpensApp(PhoneApp.Taxi);yield return PhonePicture(folder,"taxi-app-rides");yield return Hold(.1f);PutPhone();yield return Hold(.6f);int had=wallet.Account;MenuCheckRequire(cab.Metres>10,"It drives: "+cab.Metres);
            for(int i=0;i<3&&cabAboard;i++){yield return Push(PadA);yield return Hold(2.2f);for(float late=Time.unscaledTime+22;cabAboard&&Time.unscaledTime<late;)yield return null;}yield return Until(()=>!cabAboard&&!mending,40,"There");yield return Hold(.5f);MenuCheckRequire(wallet.Account<had&&(FootMap-cabWas).Length<260,"Paid, and near the hospital: "+(FootMap-cabWas).Length);yield return PhonePicture(folder,"taxi-there");
            // By telephone, without a word of where to: the phone still in the hand, the driver asks, and one is chosen from the list. On the way it is changed on the map.
            yield return OpensApp(PhoneApp.Phone);yield return PicksRow(ContactName(PhoneContact.Taxi));yield return Push(PadA);yield return ChoosesInCall(Say("네, 보내 주세요","Yes, please"));yield return Hold(.5f);MenuCheckRequire(cityLife.Cab!=null&&!cabGoal.HasValue,"A taxi is on its way, nobody knows where to");yield return Until(()=>phone.Call==null,12,"The call ends");guide.Stop();
            yield return Until(()=>cityLife.Cab==null||cityLife.Cab.Now==CityLife.Ride.Waits,230,"It comes too");cab=cityLife.Cab;if(cab==null){MenuCheckRequire(false,"The second taxi is gone");yield break;}yield return Hold(1);if(phone.Call?.Now==PhoneCall.State.Comes){if(!PhoneOut){yield return Push(PadUp);yield return Hold(.5f);}yield return Push(PadA);yield return ChoosesInCall(Say("지금 갈게요","I am coming"));yield return Until(()=>phone.Call==null,12,"The call ends");}
            foreach(double side in new[]{-1.0,1}){var by_=CityLife.At(cab.Car,side*(cab.Car.Body.Width*.5+.9),.6);Appear(new Vector3((float)by_.X,(float)OpenLevel(by_.X,by_.Z),(float)by_.Z),Vector3.forward);yield return Hold(.4f);MenuCheckRequire(CanBoardCab(),"One can get in on side "+side);}
            if(!PhoneOut){yield return Push(PadUp);yield return Hold(.5f);}MenuCheckRequire(PhoneOut&&CanBoardCab()&&!PhoneOwns(KeyCode.E),"With the telephone in the hand too");yield return Push(0x8000);yield return Hold(.5f);MenuCheckRequire(InShop&&!PhoneOut&&choices.Count>3,"The driver asks where to");yield return PhonePicture(folder,"taxi-asks");
            // Pressed on and on, the list is not opened again but answered.
            yield return Push(PadRight);yield return Hold(.3f);yield return Push(0x8000);yield return Until(()=>cabAboard&&!mending,6,"In the taxi without a goal of before");if(!cabAboard)yield break;MenuCheckRequire(Guiding&&cabGoal.HasValue&&(guide.Goal-cabGoal.Value).Length<1,"The map shows its way");yield return Hold(5);
            TownGoal("Tower",out var tower);var was_=cabGoal.Value;GuideTo(tower);yield return Hold(.5f);MenuCheckRequire(cabGoal.HasValue&&(cabGoal.Value-tower).Length<1&&(cab.Goal-tower).Length<1&&(was_-tower).Length>5,"Another goal on the map, and the taxi goes there");yield return PhonePicture(folder,"taxi-changed");
            for(int i=0;i<3&&cabAboard;i++){yield return Push(PadA);yield return Hold(2.2f);for(float late=Time.unscaledTime+22;cabAboard&&Time.unscaledTime<late;)yield return null;}yield return Until(()=>!cabAboard&&!mending,40,"There");yield return Hold(.5f);MenuCheckRequire((FootMap-tower).Length<260,"Near the tower: "+(FootMap-tower).Length);
            // Their own car, brought to them, with the dent it had.
            double litres=fuel.Litres;yield return OpensApp(PhoneApp.Car);yield return PicksRow(Say("여기로 가져오기","Bring it here"));int account=wallet.Account;yield return Push(PadA);yield return Hold(.5f);MenuCheckRequire(ownCarAway&&wallet.Account==account-ValetWon,"A driver has it: "+cityLife.CannotFetch);if(!ownCarAway)yield break;yield return PhonePicture(folder,"valet-goes");PutPhone();MenuCheckRequire(!carView.Visible&&OwnFar>5,"Theirs is not where it was");var hidden=DrivingCenter;yield return Hold(1);MenuCheckRequire((DrivingCenter-hidden).magnitude<.5f,"It rests out of the way: "+(DrivingCenter-hidden).magnitude);
            yield return Until(()=>cityLife.Valet==null||cityLife.Valet.Now==CityLife.Ride.There,300,"The driver arrives");yield return Watches(folder,"valet-there",cityLife.Own.Body);yield return Until(()=>!ownCarAway,45,"The car is theirs again");yield return Hold(1);MenuCheckRequire(carView.Visible&&CarDistance<110&&Math.Abs(fuel.Litres-litres)<.5&&spatialSession.Rig.DetachedWheelCount==0,"It stands there: "+CarDistance);yield return Hold(1);
            var c=footWorld.Car;var by=FootPlayer.Door(c,1);Appear(new Vector3((float)by.X,(float)OpenLevel(by.X,by.Z),(float)by.Z),Vector3.forward);yield return Hold(.4f);yield return PhonePicture(folder,"valet-car");MenuCheckRequire(foot.CanEnter(footWorld),"One can get in again");
            // And to the garage on a truck.
            yield return OpensApp(PhoneApp.Phone);yield return PicksRow(ContactName(PhoneContact.Tow));yield return Push(PadA);yield return ChoosesInCall(Say("내 차를 정비소로","Mine, to the garage"));yield return Hold(.8f);yield return PhonePicture(folder,"tow-call");MenuCheckRequire(phoneTow,"A truck is called");yield return Until(()=>phone.Call==null,12,"The call ends");PutPhone();
            CityLife.Unit truck=null;yield return Until(()=>{foreach(var u in cityLife.Units)if(u.Case!=null&&u.Case.OwnCar)truck=u;return truck!=null&&truck.Car.Body.Backs;},260,"The truck backs up to it");if(truck==null)yield break;var stood_=footWorld.Car.At;yield return Hold(1.5f);yield return Watches(folder,"tow-backs",truck.Car.Body,6,-7,3);
            yield return Until(()=>ownCarAway&&truck.Load!=null,60,"The truck takes it");MenuCheckRequire(cityLife.Own!=null&&(cityLife.Own.Body.Position-stood_).Length<.3,"It is hooked on where it stands");yield return Until(()=>truck.Hook_>.55,20,"The hook comes down");yield return Watches(folder,"tow-hook",truck.Car.Body,4,-5.5,1.8);yield return Until(()=>truck.Lift>.3,25,"It is lifted");yield return Watches(folder,"tow-lifts",truck.Car.Body,-4.5,-5,1.7);
            yield return Until(()=>truck.Hitched,40,"On the hook");yield return Watches(folder,"tow-hitched",truck.Car.Body,7,-5,2.6);yield return Until(()=>truck.Now==CityLife.Unit.Part.Back&&truck.Car.Body.Speed>4,90,"It leaves with it");yield return Watches(folder,"tow-drives",truck.Car.Body,7,-5,2.6);yield return Watches(folder,"tow-behind",truck.Car.Body,1.5,-13,3);
            yield return Until(()=>!ownCarAway,420,"At the garage");yield return Hold(1);Damage(out bool shop);MenuCheckRequire(carView.Visible,"It is there: "+CarDistance+" garage "+shop);var own=footWorld.Car.At;cityEye=new Vector3((float)own.X+7,(float)OpenLevel(own.X,own.Z)+3,(float)own.Z+7);cityAim=new Vector3((float)own.X,(float)OpenLevel(own.X,own.Z)+.6f,(float)own.Z);cityFixed=true;yield return Hold(.5f);yield return PhonePicture(folder,"tow-garage");cityFixed=false;
        }
        private TrafficVector cabWas=>TownGoal("Hospital",out var at)?at:default;
        private System.Collections.IEnumerator PhoneClaim(string folder)
        {
            // Another driver, whose car they dented, wants money.
            CityLife.Car hit=null;yield return Until(()=>{double least=130;foreach(var c in cityLife.Cars)if(!c.Loose&&!c.Owned&&!c.Hidden&&c.Unit==null&&c.Bus==null&&c.Fare==null&&c.Body.Driver!=null&&c.Body.Driver.Errand==null&&c.Body.Lane>=0&&!cityLife.World.Network.Lanes[c.Body.Lane].IsConnector){double d=(c.Body.Position-FootMap).Length;if(d<least){least=d;hit=c;}}return hit!=null;},60,"A car");if(hit==null)yield break;
            var b=hit.Body;cityLife.Stand(cityLife.Cars.IndexOf(hit),b.Position.X,b.Position.Z,b.Heading);var way=b.Forward;MoveOwn(b.Position-way*6.4,b.Heading);var me=b.Position-way*4+way.Left*-3.4;Appear(new Vector3((float)me.X,(float)OpenLevel(me.X,me.Z),(float)me.Z),new Vector3((float)way.X,0,(float)way.Z));hit.Dents.Add((new Vector3(0,.6f,-2),new Vector3(0,0,1500)));hit.Trouble=CityLife.Trouble.Stopping;hit.Since=0;hit.Patience=6;
            yield return Until(()=>claimAsked&&InShop,70,"The driver gets out and complains");if(!InShop){MenuCheckRequire(false,"Rest "+hit.Rest+" trouble "+hit.Trouble+" loose "+hit.Loose+" out "+(hit.Out!=null)+" event "+(hit.Event!=null)+" of "+cityLife.Incidents.Count+(hit.Event==null?"":" mine "+hit.Event.ByPlayer+" faced "+hit.Event.Faced+" "+cityLife.Bystanders(hit.Event)));yield break;}yield return Hold(.5f);yield return PhonePicture(folder,"claim-claim");int had=wallet.Account,won=shownClaim.Won;yield return Push(0x8000);yield return Hold(.5f);MenuCheckRequire(wallet.Account==had-won&&!InShop,"Settled for "+won);yield return Hold(3);yield return PhonePicture(folder,"claim-settled");
        }
    }
}
#endif
