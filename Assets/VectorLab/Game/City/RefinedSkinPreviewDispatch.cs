#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // What those who come when they are called mean for the player: the messages of the tow truck, a ride in a taxi to wherever
    // the map says, their own car on the hook or with somebody else at the wheel, and the driver who wants money.
    public sealed partial class RefinedSkinPreview
    {
        private bool cabAboard,ownCarAway;private CityLife.Incident shownClaim;private bool claimAsked;
        private CityLife.Car rideCar_;private double rideTurned;
        private bool RidingCar=>cabAboard;
        // Where the car of the player is, also while somebody else has it.
        private TrafficVector OwnAt=>ownCarAway&&cityLife?.Own!=null?cityLife.Own.Body.Position:footWorld!=null?footWorld.Car.At:new TrafficVector(DrivingCenter.x,DrivingCenter.z);
        private double OwnFar=>OnFoot?(FootMap-OwnAt).Length:0;
        private Color OwnTone=>carView?.Paint!=null?carView.Paint.color:new Color(.7f,.72f,.75f);

        private void StepDispatch()
        {
            if(cityLife==null)return;if(cityView!=null)cityView.OwnPaint=OwnTone;while(cityLife.Notes.Count>0)HandleDispatchReport(cityLife.Notes.Dequeue());
            if(phoneTow){bool on=false;foreach(var c in phoneCases)on|=c.OwnCar&&c.Open;if(!on)phoneTow=false;}
            if(cityLife.OwnThere&&ownCarAway)
            {
                cityLife.OwnThere=false;TakeOwnBack();phone.Message(PhoneContact.Valet,ContactName(PhoneContact.Valet),Say("차를 가까운 길가에 세워 두었습니다. 이용해 주셔서 감사합니다.","Your car stands at the kerb nearby. Thank you."));Toast(UiIcon.Wheel,Say("차가 도착했습니다","Your car is here"));
            }
            StepCabGoal();StepCabRide();StepClaim();StepSorry();DispatchSounds();
        }

        // ---- What one is told ----

        private void HandleDispatchReport(CityLife.Report r)
        {
            if(HearsSorry(r))return;const PhoneContact from=PhoneContact.Tow;string text=null;
            // Matters of the player, whoever called.
            switch(r.Word)
            {
                case CityLife.Word.TakesOwn:
                    if(r.Unit==null||footWorld==null||ownCarAway)return;if(!OnFoot){Toast(UiIcon.Warning,Say("견인 기사: 차에서 내려 주세요","Tow driver: please step out of the car"));return;}if(foot.State!=FootPlayer.Doing.Upright&&CarDistance<3)return;
                    if(cityLife.Hands(r.Unit,cityLife.PlayerModel,footWorld.Car.At,footWorld.Car.Heading)){SendOwnAway();phonePaidAt=ContactName(PhoneContact.Tow);if(wallet.Pay(TowWon))spent+=TowWon;else phonePaidAt=null;phone.Message(from,ContactName(from),Say("차에 갈고리를 걸었습니다. 들어 올려서 정비소로 끌고 가겠습니다.","Your car is on the hook. We lift it and tow it to the garage."));}return;
                case CityLife.Word.OwnReady:
                    if(!ownCarAway)return;bool there=(cityLife.Own.Body.Position-FootMap).Length<1e9&&r.Unit!=null&&r.Unit.Hitched==false&&r.Unit.Lift<=0;TakeOwnBack();phoneTow=false;Damage(out bool shop);
                    phone.Message(from,ContactName(from),shop?Say("차를 정비소 앞에 내려놓았습니다. 수리는 '내 차' 앱에서 맡기실 수 있습니다.","Your car stands in front of the garage. You can order the repair in the My Car app."):there?Say("차를 정비소 가까이에 내려놓았습니다.","Your car stands near the garage."):Say("차까지 들어갈 수 없어 견인하지 못했습니다.","We could not get at the car."));return;
                case CityLife.Word.Protests:return;
                case CityLife.Word.StepBack:if(OnFoot)Toast(UiIcon.Warning,Say("견인 기사: 차에서 떨어져 인도로 비켜 주세요","Tow driver: please step away from the car, onto the pavement"));return;
            }
            if(r.Case==null||!phoneCases.Contains(r.Case))return;
            switch(r.Word)
            {
                case CityLife.Word.Sent:text=Say("견인차가 출발했습니다. 도착까지 ","The tow truck is on the way: ")+(r.Unit!=null?PhoneDue(Math.Max(1,cityLife.Arrives(r.Unit))):"")+".";break;
                case CityLife.Word.Busy:text=Say("모두 출동 중입니다. 자리가 나는 대로 보내 드리겠습니다.","Everybody is out. We will send somebody as soon as we can.");break;
                case CityLife.Word.Arrived:text=Say("견인차가 현장에 도착했습니다.","The tow truck has arrived.");break;
                case CityLife.Word.Nothing:text=Say("현장을 확인했으나 이상이 없어 돌아갑니다.","There is nothing to be found here. We are going back.");break;
                case CityLife.Word.Loaded:text=Say("사고 차를 매달아 정비소로 끌고 갑니다.","The wreck is on the hook. We tow it to the garage.");break;
                case CityLife.Word.TooFar:text=Say("길에서 차까지 닿지 않습니다.","We cannot reach the car from the street.");break;
                case CityLife.Word.Over:text=Say("현장을 모두 정리했습니다.","All is cleared.");break;
            }
            if(text!=null)phone.Message(from,ContactName(from),text);
        }

        // ---- The car of the player with somebody else ----

        // The real one waits out of the way while its double is driven about.
        private void SendOwnAway()
        {
            ownCarAway=true;phoneTow=false;if(carView!=null)carView.Visible=false;controls.SwitchOff();if(track!=null)MoveOwn(new TrafficVector(-track.BoundHalfWidth+9,track.BoundMinZ+9),0);
        }
        // Back as it was, where the double stands: with its dents, its petrol, and nobody in it.
        private void TakeOwnBack()
        {
            var at=cityLife.Own.Body.Position;double heading=cityLife.Own.Body.Heading;ownCarAway=false;cityLife.Returned();MoveOwn(at,heading);if(carView!=null)carView.Visible=true;
        }
        private void MoveOwn(TrafficVector to,double heading)
        {
            if(spatialSession==null)return;var c=spatialSession.Center;float up=spatialSession.Road==null?0:spatialSession.Road.At(new Vector3((float)to.X,0,(float)to.Z)).Point.y-spatialSession.Road.At(new Vector3(c.x,0,c.z)).Point.y;
            spatialSession.Put(new Vector3((float)to.X,up,(float)to.Z),heading,0);driveHeading=spatialSession.Heading;controls.SwitchOff();spatialParkingBrake=true;if(powertrain.Lever.HasValue)powertrain.Select(RefinedDrivingPowertrain.GearLever.Park,0);spatialSnapshots?.Invalidate();if(foot!=null)footWorld?.Gather(foot.Position,FootWorld.Of(spatialSession));
        }
        // With a new town or a new car all of that is over.
        private void ForgetServices(){cabStep=0;shownSorry=lastBlame=null;sorryAsked=false;cabAboard=ownCarAway=phoneTow=claimAsked=false;rideCar_=null;shownClaim=null;phoneCases.Clear();unitNext=null;cabGoal=null;cabName=null;cabWay=null;cabTold=cabPicks=false;if(carView!=null)carView.Visible=true;foreach(var v in signals)if(v!=null)v.Stop();}

        // ---- Somebody wants money for the damage ----

        private void StepClaim()
        {
            var claim=cityLife.Claim;
            if(claimAsked&&(shownClaim==null||!shownClaim.Waiting)){claimAsked=false;if(InShop)ClosePanel();}
            if(claim==null||shownClaim==claim||InShop||ShopUiOpen||mending||RidingCar)return;shownClaim=claim;claimAsked=true;if(PhoneOut)PutPhone();int won=claim.Won;
            // Face to face with whoever it is.
            if(OnFoot&&claim.Claims!=null&&foot!=null){double to=(claim.Claims.Position-foot.Position).Angle;foot.Heading=foot.HeadingBefore=to;footCamera.Behind(to);}
            Ask(claim.Struck.Count>0?Say("상대 운전자: 제 차를 어떻게 하실 겁니까?","The other driver: look at my car! What now?"):Say("부딪힌 사람: 사람을 치고 그냥 가려고요?","The person you hit: you cannot just run into people!"),k=>
            {
                claimAsked=false;if(k==0){phonePaidAt=Say("사고 합의금","Accident settlement");if(wallet.Pay(won)){spent+=won;cityLife.Answers(claim,true);FootNoise(FootSound.Kind.Paid,.3f);Toast(UiIcon.Mark,Say("합의했습니다  ","Settled  ")+Won(won));}else{phonePaidAt=null;cityLife.Answers(claim,false);Toast(UiIcon.Warning,Say("잔액이 부족합니다 · 상대가 화를 내며 돌아섭니다","Not enough money · they turn away angrily"));}}
                else{cityLife.Answers(claim,false);Toast(UiIcon.Warning,Say("상대가 화를 내며 돌아섭니다","They turn away angrily"));}
                ClosePanel();
            },()=>{if(claimAsked){claimAsked=false;if(claim.Waiting)cityLife.Answers(claim,false);}});
            choices.Add((Say("합의금 내기","Pay them"),Won(won),false));choices.Add((Say("무시하기","Ignore them"),"",false));
        }

        private void BeginsRide(CityLife.Car car){rideCar_=car;rideTurned=car.Body.Heading;footCamera.Behind(car.Body.Heading);StepRidingCar();}
        // ---- A ride in a taxi ----

        // Where the guide leads to the taxi itself, what it led to last, and whether they are choosing on the map for the driver.
        private TrafficVector? cabWay,cabSeen;private bool cabPicks;
        // They have asked the first taxi of a stand, not called one.
        private bool cabTook;
        // On their feet, with nothing else to do.
        private bool FreeOnFoot=>OnFoot&&!RidingCar&&!BusAboard&&!Riding&&!Below&&!PlacesHold&&foot!=null&&foot.State==FootPlayer.Doing.Upright;
        private CityLife.Car CabAtStand(){if(!FreeOnFoot||cityLife==null)return null;var car=cityLife.StandCab(foot.Position);return car!=null&&FromBody(car.Body,foot.Position)<2.4?car:null;}
        // Within an arm's length of the taxi that waits, on whichever side. While they are asked where to, the list has the keys.
        private bool CanBoardCab(){var cab=cityLife?.Cab;return FreeOnFoot&&cab!=null&&cab.Now==CityLife.Ride.Waits&&FromBody(cab.Car.Body,foot.Position)<2.4;}
        private static double FromBody(TrafficVehicle b,TrafficVector at){var to=at-b.Position;var f=b.Forward;double x=Math.Max(0,Math.Abs(TrafficVector.Dot(to,f))-b.Length*.5),y=Math.Max(0,Math.Abs(TrafficVector.Dot(to,f.Left))-b.Width*.5);return Math.Sqrt(x*x+y*y);}
        private bool GuidesToCab=>cabWay.HasValue&&Guiding&&(guide.Goal-cabWay.Value).Length<1;
        private void BoardCab()
        {
            if(PhoneOut)PutPhone();if(cabGoal.HasValue){Boards(cabName,cabGoal.Value);return;}if(Guiding&&!GuidesToCab&&(guide.Goal-FootMap).Length>40){Boards(Say("지도에서 고른 곳","The place on the map"),guide.Goal);return;}
            var goals=CabGoals();goals.Sort((a,b)=>(a.At-FootMap).SquareLength.CompareTo((b.At-FootMap).SquareLength));Ask(Say("택시 기사: 어디로 모실까요?","The driver: where to?"),k=>{ClosePanel();if(k==0){cabPicks=true;OpenTownMap();}else if(k<=goals.Count)Boards(goals[k-1].Name,goals[k-1].At);},()=>{});
            choices.Add((Say("지도에서 고르기","Choose on the map"),"",false));foreach(var g in goals)choices.Add((g.Name,"≈ "+Won(CabFare((g.At-FootMap).Length*1.35)),false));choices.Add((Say("그만두기","Never mind"),"",false));
        }
        private void Boards(string name,TrafficVector goal)
        {
            if(PhoneOut)PutPhone();if(WalksToCab(name,goal))return;
            // Something is in the way: from one moment to the next.
            StartCoroutine(Fade("",.3f,()=>
            {
                if(foot==null||cityLife==null||!cityLife.BoardCab(goal))return;if(CityLife.TakesGuests(cityLife.Cab.Car.Model))cityLife.GuestSits(cityLife.Cab.Car,footFigure);cabName=name;cabGoal=goal;cabAboard=true;cabPicks=false;cabWay=null;BeginsRide(cityLife.Cab.Car);Toast(UiIcon.Mark,name+Say("(으)로 출발합니다"," it is"));
                // The map shows the way the car takes.
                if(GuideTo(goal))cabSeen=guide.Goal;
            },FootSound.Kind.Door));
        }
        // Whatever is chosen on the map, in the telephone or in a car while a taxi is called or under way is where it goes.
        private void StepCabGoal()
        {
            var goal=Guiding?(TrafficVector?)guide.Goal:null;var cab=cityLife.Cab;if(cab==null){cabSeen=goal;cabWay=null;cabPicks=false;return;}
            if(goal.HasValue&&(!cabSeen.HasValue||(goal.Value-cabSeen.Value).Length>.5)&&!GuidesToCab&&cab.Now!=CityLife.Ride.There)
            {
                string name=CabPlace(goal.Value);bool other=!cabGoal.HasValue||(cabGoal.Value-goal.Value).Length>5;if(other&&(!cabAboard||cityLife.RedirectCab(goal.Value))){cabGoal=goal;cabName=name;if(!cabPicks)Toast(UiIcon.Mark,Say("택시 목적지: ","The taxi goes to: ")+name);if(cabAboard)GuideTo(goal.Value);}
            }
            cabSeen=goal;if(!cabPicks||BigOpenNow)return;cabPicks=false;if(cabGoal.HasValue&&CanBoardCab())Boards(cabName,cabGoal.Value);
        }
        private string CabPlace(TrafficVector at){foreach(var g in TownGoals)if(g.Id!="Stop"&&g.Id!="Car"&&TownGoal(g.Id,out var p)&&(p-at).Length<12)return g.Name;string there=GoalName;return there==Say("목적지","Destination")?Say("지도에서 고른 곳","The place on the map"):there;}
        private void StepCabRide()
        {
            var cab=cityLife.Cab;
            if(!cabAboard)
            {
                if(cabStep==1&&walkTo==null)cabStep=0;if(cab!=null&&cab.Free)return;
                if(cab==null){if(cabTold||cabGoal.HasValue){bool came=cabTold&&!cabTook;cabTold=cabTook=false;cabGoal=null;cabName=null;if(came&&!mending)phone.Message(PhoneContact.Taxi,ContactName(PhoneContact.Taxi),Say("오래 기다려도 오지 않으셔서 다른 손님께 갑니다.","We waited, but you did not come. The taxi has left."));}return;}
                if(cab.Now==CityLife.Ride.Waits&&!cabTold){cabTold=true;if(!phone.Busy&&(cab.Car.Body.Position-FootMap).Length>14&&!InShop)phone.Rings(PhoneContact.Taxi,ContactName(PhoneContact.Taxi));else phone.Message(PhoneContact.Taxi,ContactName(PhoneContact.Taxi),Say("택시가 도착했습니다.","Your taxi is here."));}return;
            }
            if(mending||StepGuest())return;if(cab==null||cab.Now==CityLife.Ride.Gone){LeaveCab(false);return;}rideCar_=cab.Car;if(cab.Now==CityLife.Ride.There)LeaveCab(true);
        }
        // Of the walk with the keys; true when nothing else is to be done.
        private bool UpdateDispatchFoot(bool pressed)
        {
            if(RidingCar)
            {
                footWish=default;footRun=false;if(mending||CabMoves)return true;bool hurry=KeyPressed(DriveKey.Brake)||menu!=null&&gamepadEnabled&&PadPressed(PadAction.ParkingBrake);
                if(pressed){cityLife.StopCab();Toast(UiIcon.Mark,Say("기사: 세울 수 있는 곳에서 세워 드릴게요","The driver: I will stop where I can"));}else if(hurry&&cityLife.NoRoomAtTop)Toast(UiIcon.Mark,Say("기사: 위 승강장이 꽉 찼네요. 잠시만요","The driver: The rank up there is full. One moment"));else if(hurry)StartCoroutine(Fade(Say("목적지로 가는 중","On the way"),.7f,()=>cityLife?.HurryCab()));return true;
            }
            if(!pressed)return false;var first=CabAtStand();if(first!=null){cityLife.TakeCab(first);cabTold=cabTook=cityLife.Cab!=null;}if(CanBoardCab()){BoardCab();return true;}return false;
        }
        // The player goes where the car goes.
        private void StepRidingCar()
        {
            if(!RidingCar||rideCar_==null||foot==null)return;var p=rideCar_.Body.Position;foot.Before=foot.Position=p;foot.Velocity=default;foot.Speed=foot.SpeedBefore=0;foot.Heading=foot.HeadingBefore=rideCar_.Body.Heading;footY=SpatialCity.TrafficHeight(p.X,rideCar_.Ground,p.Z,out _,out _);cityLife?.InBus(p);
        }
        // Behind the car, turned by the player as they like, and before whatever would be in the way.
        private bool PlaceRidingCarCamera()
        {
            if(!RidingCar||rideCar_==null||drivingCamera==null)return false;if(outsideNear<0)outsideNear=drivingCamera.nearClipPlane;float share=spatialPoseInterpolated?spatialRenderAlpha:1;CityLife.Pose(rideCar_,(cityLife.Tick-1+share)/CityLife.TicksPerStep,out var p,out double heading,out _);
            float turned=(float)(Math.IEEERemainder(rideTurned-heading,2*Math.PI)*180/Math.PI);rideTurned=heading;footCamera.Turn(turned,0);var target=new Vector3((float)p.X,(float)SpatialCity.TrafficHeight(p.X,rideCar_.Ground,p.Z,out _,out _)+1.45f,(float)p.Z);
            var way=Quaternion.Euler(Mathf.Clamp(footCamera.Pitch+2,-4,60),footCamera.Yaw,0)*Vector3.back;const float far=7.2f;float free=footSight!=null?footSight(target,target+way*far):1;var eye=target+way*Mathf.Max(3.2f,far*Mathf.Clamp01(free)-.3f);
            drivingCamera.transform.position=transform.TransformPoint(eye);drivingCamera.transform.LookAt(transform.TransformPoint(target+Vector3.up*.25f),transform.up);drivingCamera.fieldOfView=54;cameraSnap=true;BlendView();return true;
        }
        private string KeyFor(DriveKey key,PadAction pad)=>menuPadUsed?MenuText.PadButton(gameSettings.PadButton(pad),PlayerKorean):MenuText.KeyLabel(gameSettings.Key(key),PlayerKorean);
        private bool DrawDispatchPrompt(float w,float h)
        {
            if(CabMoves)return true;if(cabAboard){var cab=cityLife?.Cab;Prompt(w,h,Say("내려 달라고 하기","Ask to stop")+"   ·   "+KeyFor(DriveKey.Brake,PadAction.ParkingBrake)+Say(" 건너뛰기"," skip")+(cab!=null&&cab.Free?"":"   ·   "+Won(CabFare(cab?.Metres??0)))+(cabName!=null?"   ·   "+cabName:""));return true;}
            if(CanBoardCab()){Prompt(w,h,(cityLife.Cab.Free?Say("뒷자리에 타기","Get in behind"):Say("택시 타기","Get into the taxi"))+(cabName!=null?"  ·  "+cabName:""));return true;}
            if(CabAtStand()!=null){Prompt(w,h,Say("택시 타기","Get into the taxi")+(Guiding&&(guide.Goal-FootMap).Length>40?"  ·  "+GoalName:""));return true;}if(FreeOnFoot&&cityLife!=null&&cityLife.StandsBehind(foot.Position)){Remark(w,h,Say("맨 앞 택시부터 타 주세요","Please take the first taxi in the row"));return true;}return false;
        }

        // ---- The trucks are heard ----

        // The tone of a truck that backs up, and the winch at work; from where the nearest two are.
        private readonly AudioSource[] signals=new AudioSource[2];private readonly AudioClip[] signalClips=new AudioClip[2];
        private void DispatchSounds()
        {
            if(Application.isBatchMode||cityLife==null||drivingCamera==null)return;bool silent=soundMuted||!running||Time.timeScale<=0;var ear=transform.InverseTransformPoint(drivingCamera.transform.position);
            for(int i=0;i<signals.Length;i++)
            {
                var u=i<cityLife.Units.Count?cityLife.Units[i]:null;var pos=u?.Car.Body.Position??default;double far=u==null?1e9:(pos-new TrafficVector(ear.x,ear.z)).Length;int kind=u==null||silent||far>90||u.Car.Hidden?-1:u.Car.Body.Backs&&u.Car.Body.Speed>.05?0:u.Winds?1:-1;
                if(kind<0){if(signals[i]!=null&&signals[i].isPlaying)signals[i].Stop();continue;}
                if(signals[i]==null){var item=new GameObject("Truck signal "+i);item.transform.SetParent(transform,false);var v=signals[i]=item.AddComponent<AudioSource>();v.playOnAwake=false;v.loop=true;v.spatialBlend=1;v.dopplerLevel=.3f;v.rolloffMode=AudioRolloffMode.Logarithmic;v.minDistance=4;v.maxDistance=90;}
                if(signalClips[kind]==null)signalClips[kind]=kind==0?MakeSignal("Truck backs up",1.0,t=>t<.5?1050:0,.10f):MakeSignal("Winch",.5,t=>118+14*Math.Sin(t*2*Math.PI*12),.09f);
                signals[i].transform.localPosition=new Vector3((float)pos.X,(float)SpatialCity.Height(pos.X,pos.Z,out _,out _)+1,(float)pos.Z);signals[i].volume=.22f;if(signals[i].clip!=signalClips[kind]){signals[i].clip=signalClips[kind];signals[i].Play();}else if(!signals[i].isPlaying)signals[i].Play();
            }
        }

        private static AudioClip MakeSignal(string name,double seconds,Func<double,double> freq,float gain)
        {
            int n=(int)(FootSound.Rate*seconds);var data=new float[n];double phase=0;
            for(int i=0;i<n;i++)
            {
                double t=i/(double)FootSound.Rate,f=freq(t);
                if(f<=0){data[i]=0;continue;}
                phase+=2*Math.PI*f/FootSound.Rate;
                double s=Math.Sin(phase)*.75+Math.Sin(phase*2)*.18+Math.Sin(phase*3)*.07;
                data[i]=Mathf.Clamp((float)(s*gain),-1,1);
            }
            var c=AudioClip.Create(name,n,1,FootSound.Rate,false);c.SetData(data,0);return c;
        }

        private void ReleaseDispatch()
        {
            ForgetServices();for(int i=0;i<signals.Length;i++)if(signals[i]!=null){Destroy(signals[i].gameObject);signals[i]=null;}for(int i=0;i<signalClips.Length;i++)if(signalClips[i]!=null){Destroy(signalClips[i]);signalClips[i]=null;}
        }
    }
}
#endif
