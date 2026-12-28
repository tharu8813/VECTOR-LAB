#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // What the crews in the town mean for the player: the messages of those they called, the way to the police station, a
    // taxi, their own car on a truck or with somebody else at the wheel, the driver who wants money, and the sirens.
    public sealed partial class RefinedSkinPreview
    {
        private bool cabAboard,arrestedRide,ownCarAway;private CityLife.Incident shownClaim;private bool claimAsked;
        private CityLife.Car rideCar_;private double rideTurned;
        private bool RidingCar=>cabAboard||arrestedRide;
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
            StepArrest();StepCabRide();StepClaim();DispatchSounds();
        }

        // ---- What one is told ----

        private void HandleDispatchReport(CityLife.Report r)
        {
            var from=r.From==CityLife.Service.Police?PhoneContact.Police:r.From==CityLife.Service.Tow?PhoneContact.Tow:PhoneContact.Rescue;string text=null;
            // Matters of the player, whoever called.
            switch(r.Word)
            {
                case CityLife.Word.StepOut:Toast(UiIcon.Warning,Say("경찰: 차에서 내려 주세요","Police: step out of the car"));return;
                case CityLife.Word.TreatsPlayer:
                    wounds.Treat(100);phonePaidAt=Say("응급 처치","First aid");bool paid=wallet.Pay(15000);if(paid)spent+=15000;else phonePaidAt=null;Toast(UiIcon.Mark,Say("구급대원이 치료해 주었습니다","The paramedic has treated you")+(paid?"  "+Won(15000):""));return;
                case CityLife.Word.TakesOwn:
                    if(r.Unit==null||footWorld==null||ownCarAway||OnFoot&&foot.State!=FootPlayer.Doing.Upright&&CarDistance<3||!OnFoot)return;
                    if(cityLife.Hands(r.Unit,cityLife.PlayerModel,footWorld.Car.At,footWorld.Car.Heading)){SendOwnAway();phonePaidAt=ContactName(PhoneContact.Tow);if(wallet.Pay(TowWon))spent+=TowWon;else phonePaidAt=null;phone.Message(from,ContactName(from),Say("차를 견인차에 싣고 정비소로 갑니다.","We are taking your car to the garage."));}return;
                case CityLife.Word.OwnReady:
                    if(!ownCarAway)return;bool there=(cityLife.Own.Body.Position-FootMap).Length<1e9&&r.Unit!=null&&r.Unit.Hitched==false&&r.Unit.Lift<=0;TakeOwnBack();phoneTow=false;Damage(out bool shop);
                    phone.Message(from,ContactName(from),shop?Say("차를 정비소 앞에 내려놓았습니다. 수리는 '내 차' 앱에서 맡기실 수 있습니다.","Your car stands in front of the garage. You can order the repair in the My Car app."):there?Say("차를 정비소 가까이에 내려놓았습니다.","Your car stands near the garage."):Say("차까지 들어갈 수 없어 견인하지 못했습니다.","We could not get at the car."));return;
                case CityLife.Word.Protests:if(phone.Threads.Count<0)return;return;
            }
            if(r.Case==null||!phoneCases.Contains(r.Case))return;
            switch(r.Word)
            {
                case CityLife.Word.Sent:text=ServiceName(r.From)+Say("가 출발했습니다. 도착까지 "," is on the way: ")+(r.Unit!=null?PhoneDue(Math.Max(1,cityLife.Arrives(r.Unit))):"")+".";break;
                case CityLife.Word.Busy:text=Say("모두 출동 중입니다. 자리가 나는 대로 보내 드리겠습니다.","Everybody is out. We will send somebody as soon as we can.");break;
                case CityLife.Word.Arrived:text=ServiceName(r.From)+Say("가 현장에 도착했습니다."," has arrived.");break;
                case CityLife.Word.Nothing:text=Say("현장을 확인했으나 이상이 없어 돌아갑니다.","There is nothing to be found here. We are going back.");break;
                case CityLife.Word.Arrested:text=Say("가해자를 체포해 경찰서로 데려갑니다.","We have arrested the attacker and take them to the station.");break;
                case CityLife.Word.Fled:text=Say("가해자를 놓쳤습니다. 계속 찾겠습니다.","The attacker got away. We go on looking.");break;
                case CityLife.Word.Chases:text=Say("달아나는 가해자를 쫓고 있습니다.","We are after the attacker.");break;
                case CityLife.Word.Doctor:text=Say("다친 사람이 있어 구급차를 불렀습니다.","Somebody is hurt. We have called an ambulance.");break;
                case CityLife.Word.Truck:text=Say("사고 차를 치울 견인차를 불렀습니다.","We have called a truck for the wrecks.");break;
                case CityLife.Word.Directs:text=Say("현장에서 교통을 정리하고 있습니다.","We are directing the traffic.");break;
                case CityLife.Word.Treated:text=Say("현장에서 치료를 마쳤습니다.","We have treated them on the spot.");break;
                case CityLife.Word.Carries:text=Say("다친 분을 병원으로 모시고 갑니다.","We are taking them to hospital.");break;
                case CityLife.Word.Secured:text=Say("불이 날 위험을 막았습니다.","There is no danger of fire any more.");break;
                case CityLife.Word.Loaded:text=Say("사고 차를 싣고 정비소로 갑니다.","We are taking the wreck to the garage.");break;
                case CityLife.Word.TooFar:text=Say("길에서 차까지 닿지 않습니다.","We cannot reach the car from the street.");break;
                case CityLife.Word.Delivered:text=r.From==CityLife.Service.Police?Say("체포한 사람을 경찰서에 인계했습니다.","The person we arrested is at the station."):Say("환자가 병원에 도착했습니다.","The patient is in hospital.");break;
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
        private void ForgetServices(){cabAboard=arrestedRide=ownCarAway=phoneTow=claimAsked=false;rideCar_=null;shownClaim=null;phoneCases.Clear();unitNext=null;cabGoal=null;cabName=null;cabTold=false;if(carView!=null)carView.Visible=true;foreach(var v in sirens)if(v!=null)v.Stop();}

        // ---- Somebody wants money for the damage ----

        private void StepClaim()
        {
            var claim=cityLife.Claim;
            if(claimAsked&&(shownClaim==null||!shownClaim.Waiting)){claimAsked=false;if(InShop)ClosePanel();if(shownClaim!=null&&!shownClaim.Settled&&!shownClaim.Ignored)Toast(UiIcon.Warning,Say("상대가 경찰에 신고합니다","They are calling the police"));}
            if(claim==null||shownClaim==claim||InShop||ShopUiOpen||mending||RidingCar)return;shownClaim=claim;claimAsked=true;if(PhoneOut)PutPhone();int won=claim.Won;
            // Face to face with whoever it is.
            if(OnFoot&&claim.Claims!=null&&foot!=null){double to=(claim.Claims.Position-foot.Position).Angle;foot.Heading=foot.HeadingBefore=to;footCamera.Behind(to);}
            Ask(claim.Struck.Count>0?Say("상대 운전자: 제 차를 어떻게 하실 겁니까?","The other driver: look at my car! What now?"):Say("부딪힌 사람: 사람을 치고 그냥 가려고요?","The person you hit: you cannot just run into people!"),k=>
            {
                claimAsked=false;if(k==0){phonePaidAt=Say("사고 합의금","Accident settlement");if(wallet.Pay(won)){spent+=won;cityLife.Answers(claim,true);FootNoise(FootSound.Kind.Paid,.3f);Toast(UiIcon.Mark,Say("합의했습니다  ","Settled  ")+Won(won));}else{phonePaidAt=null;cityLife.Answers(claim,false);Toast(UiIcon.Warning,Say("잔액이 부족합니다 · 상대가 경찰에 신고합니다","Not enough money · they are calling the police"));}}
                else{cityLife.Answers(claim,false);if(k==1){Calls(CityLife.Service.Police);Toast(UiIcon.Mark,Say("경찰을 불렀습니다","The police are on their way"));}else Toast(UiIcon.Warning,Say("상대가 경찰에 신고합니다","They are calling the police"));}
                ClosePanel();
            },()=>{if(claimAsked){claimAsked=false;if(claim.Waiting)cityLife.Answers(claim,false);}});
            choices.Add((Say("합의금 내기","Pay them"),Won(won),false));choices.Add((Say("경찰 부르기","Call the police"),"",false));choices.Add((Say("무시하기","Ignore them"),"",false));
        }

        // ---- To the station ----

        private void StepArrest()
        {
            var held=cityLife.PlayerHeld;if(arrestedRide){if(mending)return;if(held==null||held.Now==CityLife.Unit.Part.Base)FinishArrest();else rideCar_=held.Car;return;}
            if(held==null||!OnFoot||mending||Below||Riding||(FootMap-held.Crew.Position).Length>3.2)return;if(PhoneOut)PutPhone();if(InShop||ShopUiOpen||BagOpen)ClosePanel();
            Toast(UiIcon.Warning,Say("경찰: 당신을 현행범으로 체포합니다","Police: you are under arrest"));StartCoroutine(Fade("",.35f,()=>
            {
                if(cityLife?.PlayerHeld==null||foot==null)return;if(BusAboard)LeaveBus();if(cabAboard){cabAboard=false;DropCab();}arrestedRide=true;cityLife.PlayerSeated=true;BeginsRide(cityLife.PlayerHeld.Car);
            },FootSound.Kind.Door));
        }
        private void BeginsRide(CityLife.Car car){rideCar_=car;rideTurned=car.Body.Heading;footCamera.Behind(car.Body.Heading);StepRidingCar();}
        private const int Fine=200000;
        private void FinishArrest()=>StartCoroutine(Fade(Say("경찰서에서 조사를 받았습니다","Questioned at the station"),1.6f,()=>
        {
            arrestedRide=false;rideCar_=null;cityLife?.PlayerFrees();if(foot==null)return;var at=foot.Position;var way=Vector3.forward;double best=1e9;foreach(var s in SpatialCityVenues.All)if(s.Sort==SpatialCityVenues.Sort.Police){var p=new TrafficVector(s.Door.x+s.Out.x*2.4,s.Door.z+s.Out.z*2.4);double d=(p-foot.Position).Length;if(d<best){best=d;at=p;way=s.Out;}}
            Appear(new Vector3((float)at.X,(float)OpenLevel(at.X,at.Z),(float)at.Z),way);phonePaidAt=Say("벌금","Fine");bool paid=wallet.Pay(Fine);if(paid)spent+=Fine;else phonePaidAt=null;
            phone.Message(PhoneContact.Police,ContactName(PhoneContact.Police),paid?Say("조사를 마치고 석방되었습니다. 벌금 ","You have been released. The fine of ")+Won(Fine)+Say("이 결제되었습니다."," has been paid."):Say("조사를 마치고 훈방되었습니다.","You have been released with a warning."));
        },FootSound.Kind.Door));

        // ---- A ride in a taxi ----

        private bool CanBoardCab(){var cab=cityLife?.Cab;return OnFoot&&!RidingCar&&!BusAboard&&!Riding&&!Below&&!mending&&cab!=null&&cab.Now==CityLife.Ride.Waits&&(cab.Car.Body.Position-foot.Position).Length<4.8;}
        private void BoardCab()
        {
            if(cabGoal.HasValue){Boards(cabName,cabGoal.Value);return;}if(Guiding){Boards(Say("지도에서 고른 곳","The place on the map"),guide.Goal);return;}
            var goals=CabGoals();goals.Sort((a,b)=>(a.At-FootMap).SquareLength.CompareTo((b.At-FootMap).SquareLength));Ask(Say("택시 기사: 어디로 모실까요?","The driver: where to?"),k=>{ClosePanel();if(k<goals.Count)Boards(goals[k].Name,goals[k].At);},()=>{});
            foreach(var g in goals)choices.Add((g.Name,"≈ "+Won(CabFare((g.At-FootMap).Length*1.35)),false));choices.Add((Say("그만두기","Never mind"),"",false));
        }
        private void Boards(string name,TrafficVector goal)
        {
            if(PhoneOut)PutPhone();StartCoroutine(Fade("",.3f,()=>{if(foot==null||cityLife==null||!cityLife.BoardCab(goal))return;cabName=name;cabGoal=goal;cabAboard=true;BeginsRide(cityLife.Cab.Car);Toast(UiIcon.Mark,name+Say("(으)로 출발합니다"," it is"));},FootSound.Kind.Door));
        }
        private void StepCabRide()
        {
            var cab=cityLife.Cab;
            if(!cabAboard)
            {
                if(cab==null){if(cabTold||cabGoal.HasValue){bool came=cabTold;cabTold=false;cabGoal=null;cabName=null;if(came&&!mending)phone.Message(PhoneContact.Taxi,ContactName(PhoneContact.Taxi),Say("오래 기다려도 오지 않으셔서 다른 손님께 갑니다.","We waited, but you did not come. The taxi has left."));}return;}
                if(cab.Now==CityLife.Ride.Waits&&!cabTold){cabTold=true;if(!phone.Busy&&(cab.Car.Body.Position-FootMap).Length>14&&!InShop)phone.Rings(PhoneContact.Taxi,ContactName(PhoneContact.Taxi));else phone.Message(PhoneContact.Taxi,ContactName(PhoneContact.Taxi),Say("택시가 도착했습니다.","Your taxi is here."));}return;
            }
            if(mending)return;if(cab==null||cab.Now==CityLife.Ride.Gone){LeaveCab(false);return;}rideCar_=cab.Car;if(cab.Now==CityLife.Ride.There)LeaveCab(true);
        }
        private void LeaveCab(bool there)
        {
            double metres=cityLife.Cab?.Metres??0;if(PhoneOut)PutPhone();StartCoroutine(Fade("",.3f,()=>
            {
                var car=rideCar_;string name=cabName;cabAboard=false;rideCar_=null;DropCab();if(foot==null||car==null)return;double h=car.Body.Heading;var side=CityLife.At(car,-(car.Body.Width*.5+1.0),0);if(SpatialCity.Curb(side.X,side.Z,out _,out _)>SpatialCity.Curb(CityLife.At(car,car.Body.Width*.5+1.0,0).X,CityLife.At(car,car.Body.Width*.5+1.0,0).Z,out _,out _))side=CityLife.At(car,car.Body.Width*.5+1.0,0);
                Appear(new Vector3((float)side.X,(float)OpenLevel(side.X,side.Z),(float)side.Z),new Vector3((float)Math.Cos(h),0,(float)Math.Sin(h)));if(!there&&metres<20)return;int fare=CabFare(metres);phonePaidAt=Say("택시","Taxi")+(name!=null?"  "+name:"");if(wallet.Pay(fare)){spent+=fare;Toast(UiIcon.Mark,Say("택시 요금 ","Taxi fare ")+Won(fare));}else{phonePaidAt=null;Toast(UiIcon.Warning,Say("잔액이 부족해 요금을 내지 못했습니다","You could not pay the fare"));}
            },FootSound.Kind.Door));
        }

        // Of the walk with the keys; true when nothing else is to be done.
        private bool UpdateDispatchFoot(bool pressed)
        {
            if(RidingCar)
            {
                footWish=default;footRun=false;if(mending)return true;bool hurry=KeyPressed(DriveKey.Brake)||menu!=null&&gamepadEnabled&&PadPressed(PadAction.ParkingBrake);
                if(arrestedRide){if(hurry||pressed){var held=cityLife.PlayerHeld;StartCoroutine(Fade(Say("경찰서로 가는 중","On the way to the station"),.7f,()=>cityLife?.Hurry(held)));}return true;}
                if(pressed){cityLife.StopCab();Toast(UiIcon.Mark,Say("기사: 세울 수 있는 곳에서 세워 드릴게요","The driver: I will stop where I can"));}else if(hurry)StartCoroutine(Fade(Say("목적지로 가는 중","On the way"),.7f,()=>cityLife?.HurryCab()));return true;
            }
            if(pressed&&CanBoardCab()){BoardCab();return true;}return false;
        }
        // The player goes where the car goes.
        private void StepRidingCar()
        {
            if(!RidingCar||rideCar_==null||foot==null)return;var p=rideCar_.Body.Position;foot.Before=foot.Position=p;foot.Velocity=default;foot.Speed=foot.SpeedBefore=0;foot.Heading=foot.HeadingBefore=rideCar_.Body.Heading;footY=SpatialCity.Height(p.X,rideCar_.Ground,p.Z,out _,out _);cityLife?.InBus(p);
        }
        // Behind the car, turned by the player as they like, and before whatever would be in the way.
        private bool PlaceRidingCarCamera()
        {
            if(!RidingCar||rideCar_==null||drivingCamera==null)return false;if(outsideNear<0)outsideNear=drivingCamera.nearClipPlane;float share=spatialPoseInterpolated?spatialRenderAlpha:1;CityLife.Pose(rideCar_,(cityLife.Tick-1+share)/CityLife.TicksPerStep,out var p,out double heading,out _);
            float turned=(float)(Math.IEEERemainder(rideTurned-heading,2*Math.PI)*180/Math.PI);rideTurned=heading;footCamera.Turn(turned,0);var target=new Vector3((float)p.X,(float)SpatialCity.Height(p.X,rideCar_.Ground,p.Z,out _,out _)+1.45f,(float)p.Z);
            var way=Quaternion.Euler(Mathf.Clamp(footCamera.Pitch+2,-4,60),footCamera.Yaw,0)*Vector3.back;const float far=7.2f;float free=footSight!=null?footSight(target,target+way*far):1;var eye=target+way*Mathf.Max(3.2f,far*Mathf.Clamp01(free)-.3f);
            drivingCamera.transform.position=transform.TransformPoint(eye);drivingCamera.transform.LookAt(transform.TransformPoint(target+Vector3.up*.25f),transform.up);drivingCamera.fieldOfView=54;cameraSnap=true;BlendView();return true;
        }
        private string KeyFor(DriveKey key,PadAction pad)=>menuPadUsed?MenuText.PadButton(gameSettings.PadButton(pad),PlayerKorean):MenuText.KeyLabel(gameSettings.Key(key),PlayerKorean);
        private bool DrawDispatchPrompt(float w,float h)
        {
            if(cabAboard){var cab=cityLife?.Cab;Prompt(w,h,Say("내려 달라고 하기","Ask to stop")+"   ·   "+KeyFor(DriveKey.Brake,PadAction.ParkingBrake)+Say(" 건너뛰기"," skip")+"   ·   "+Won(CabFare(cab?.Metres??0)));return true;}
            if(arrestedRide){Prompt(w,h,Say("경찰서까지 건너뛰기","Skip the way to the station"));return true;}if(CanBoardCab()){Prompt(w,h,Say("택시 타기","Get into the taxi")+(cabName!=null?"  ·  "+cabName:""));return true;}return false;
        }

        // ---- Sirens ----

        private readonly AudioSource[] sirens=new AudioSource[3];private readonly AudioClip[] sirenClips=new AudioClip[4];private readonly CityLife.Unit[] sirenOf=new CityLife.Unit[3];private readonly List<(double D,CityLife.Unit Unit)> sirenNear=new List<(double,CityLife.Unit)>();
        // Those of the nearest three, from where they are.
        private void DispatchSounds()
        {
            if(Application.isBatchMode||cityLife==null||drivingCamera==null)return;bool silent=soundMuted||!running||Time.timeScale<=0;var ear=transform.InverseTransformPoint(drivingCamera.transform.position);sirenNear.Clear();
            if(!silent)foreach(var u in cityLife.Units){if(!u.Lights||u.Car.Hidden||u.Now==CityLife.Unit.Part.Works||u.Service==CityLife.Service.Tow&&u.Now!=CityLife.Unit.Part.Out)continue;var at=u.Car.Body.Position;double d=(at.X-ear.x)*(at.X-ear.x)+(at.Z-ear.z)*(at.Z-ear.z);if(d<170*170)sirenNear.Add((d,u));}sirenNear.Sort((a,b)=>a.D.CompareTo(b.D));
            for(int i=0;i<sirens.Length;i++)
            {
                CityLife.Unit u=null;for(int k=0;k<sirenNear.Count&&k<sirens.Length;k++)if(sirenOf[i]==sirenNear[k].Unit)u=sirenOf[i];if(u==null){sirenOf[i]=null;for(int k=0;k<sirenNear.Count&&k<sirens.Length&&u==null;k++)if(Array.IndexOf(sirenOf,sirenNear[k].Unit)<0)u=sirenNear[k].Unit;}
                if(u==null){if(sirens[i]!=null&&sirens[i].isPlaying)sirens[i].Stop();continue;}int kind=(int)u.Service;
                if(sirens[i]==null){var item=new GameObject("Siren "+i);item.transform.SetParent(transform,false);var v=sirens[i]=item.AddComponent<AudioSource>();v.playOnAwake=false;v.loop=true;v.spatialBlend=1;v.dopplerLevel=.3f;v.rolloffMode=AudioRolloffMode.Logarithmic;v.minDistance=7;v.maxDistance=170;}
                if(sirenClips[kind]==null)sirenClips[kind]=kind==0?MakeSiren("Siren police",1.2,t=>t<.6?720:960,.16f):kind==1?MakeSiren("Siren ambulance",1.4,t=>640+340*Math.Sin(t/1.4*2*Math.PI),.18f):kind==2?MakeSiren("Siren fire",3.2,t=>520+300*Math.Sin(t/3.2*2*Math.PI),.18f):MakeSiren("Signal tow",1.0,t=>t<.18?520:0,.05f);
                sirenOf[i]=u;var pos=u.Car.Body.Position;sirens[i].transform.localPosition=new Vector3((float)pos.X,2.2f,(float)pos.Z);sirens[i].volume=.24f;if(sirens[i].clip!=sirenClips[kind]){sirens[i].clip=sirenClips[kind];sirens[i].Play();}else if(!sirens[i].isPlaying)sirens[i].Play();
            }
        }

        private static AudioClip MakeSiren(string name,double seconds,Func<double,double> freq,float gain)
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
            ForgetServices();for(int i=0;i<sirens.Length;i++)if(sirens[i]!=null){Destroy(sirens[i].gameObject);sirens[i]=null;}for(int i=0;i<sirenClips.Length;i++)if(sirenClips[i]!=null){Destroy(sirenClips[i]);sirenClips[i]=null;}
        }
    }
}
#endif
