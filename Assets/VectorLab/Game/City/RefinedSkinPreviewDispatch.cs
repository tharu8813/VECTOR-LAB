#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The town's emergency services, taxis, valet and post-collision claims in the game: reads CityLife.Notes into phone
    // banners/messages, drives passenger rides (taxi and police arrest), hands over the player's car for towing/valet,
    // shows minor-accident settlement prompts, and plays spatialized sirens.
    public sealed partial class RefinedSkinPreview
    {
        private bool cabAboard,arrestedRide,ownCarAway;
        private CityLife.Incident shownClaim;
        private CityLife.Car rideCar_;
        private float rideYaw,ridePitch=14,rideDist=7.2f;
        private AudioSource sirenVoice;
        private AudioClip sirenPolice,sirenRescue,sirenTow;
        private CityLife.Service sirenKind;

        private bool RidingCar=>cabAboard||arrestedRide;

        private void StepDispatch()
        {
            if(cityLife==null)return;
            if(cityView!=null&&carView?.Paint!=null)cityView.OwnPaint=carView.Paint.color;

            // Drain simulation reports into phone notifications, messages and gameplay reactions.
            while(cityLife.Notes.Count>0)HandleDispatchReport(cityLife.Notes.Dequeue());

            // Valet delivered the player's car: hand it back to the physics session.
            if(cityLife.OwnThere&&ownCarAway)
            {
                cityLife.OwnThere=false;
                var at=cityLife.Own.Body.Position;double heading=cityLife.Own.Body.Heading;
                RestoreOwnCar(at,heading,false);
                phone.Message(PhoneContact.Valet,ContactName(PhoneContact.Valet),Say("차량을 현재 위치 근처에 안전하게 주차해 두었습니다.","Your car has been delivered and parked nearby."));
                Toast(UiIcon.Wheel,Say("차량이 도착했습니다","Your car has arrived"));
            }

            // Arrested ride completion check.
            if(arrestedRide)
            {
                var held=cityLife.PlayerHeld;
                if(held==null||held.Now==CityLife.Unit.Part.Base)FinishArrest(held);
                else rideCar_=held.Car;
            }
            else if(cityLife.PlayerHeld!=null&&!arrestedRide&&OnFoot)
            {
                BeginArrestRide(cityLife.PlayerHeld);
            }

            // Taxi ride state check.
            if(cabAboard)
            {
                var cab=cityLife.Cab;
                if(cab==null||cab.Now==CityLife.Ride.Gone)LeaveCabRide(false);
                else if(cab.Now==CityLife.Ride.There)LeaveCabRide(true);
                else rideCar_=cab.Car;
            }

            // Minor-collision settlement prompt from the other driver.
            var claim=cityLife.Claim;
            if(claim!=null&&shownClaim!=claim&&!InShop&&!ShopUiOpen&&!mending&&!RidingCar)
            {
                shownClaim=claim;
                if(phone.Out)phone.PutAway();
                int fee=claim.Won;
                Ask(Say("접촉 사고 · 상대 운전자 합의 요구","Minor collision · Settlement request"),k=>
                {
                    onChoice=null;onChoiceEnd=null;
                    if(k==0)
                    {
                        if(wallet.Pay(fee))
                        {
                            cityLife.Answers(claim,true);
                            Toast(UiIcon.Mark,Say("합의금 ","Paid settlement ")+Won(fee)+Say("을 지급했습니다",""));
                            phone.Message(PhoneContact.Driver,ContactName(PhoneContact.Driver),Say("합의금 "+Won(fee)+" 확인했습니다. 안전운전하세요.","Received "+Won(fee)+". Drive safely."));
                            phone.Message(PhoneContact.Bank,ContactName(PhoneContact.Bank),Say("출금 "+Won(fee)+" (사고 합의금) · 잔액 "+Won(wallet.Account),"Paid "+Won(fee)+" (Settlement) · Balance "+Won(wallet.Account)));
                        }
                        else
                        {
                            cityLife.Answers(claim,false);
                            Toast(UiIcon.Warning,Say("잔액이 부족해 합의하지 못했습니다 · 경찰에 신고됩니다","Not enough money · Police are being called"));
                        }
                    }
                    else
                    {
                        cityLife.Answers(claim,false);
                        Toast(UiIcon.Warning,Say("합의를 거절했습니다 · 상대방이 경찰에 신고합니다","Settlement refused · The driver is calling police"));
                        phone.Message(PhoneContact.Driver,ContactName(PhoneContact.Driver),Say("합의를 거절하셔서 112에 신고했습니다.","You refused to settle. I have called the police."));
                    }
                    shownClaim=null;
                },()=>
                {
                    if(claim.Waiting)cityLife.Answers(claim,false);
                    shownClaim=null;
                });
                choices.Add((Say("합의금 지급","Pay settlement"),Won(fee),false));
                choices.Add((Say("거절 (경찰 신고)","Refuse (Call police)"),"",false));
            }
            else if(claim==null)shownClaim=null;

            DispatchSounds();
        }

        private void HandleDispatchReport(CityLife.Report r)
        {
            var who=r.From==CityLife.Service.Police?PhoneContact.Police:r.From==CityLife.Service.Tow?PhoneContact.Tow:PhoneContact.Rescue;
            string name=ContactName(who);
            string text=null;
            switch(r.Word)
            {
                case CityLife.Word.Sent:text=Say("신고 접수되었습니다. 가장 가까운 차량이 출동 중입니다.","Report received. The nearest unit is on the way.");break;
                case CityLife.Word.Busy:text=Say("현재 가용 차량이 모두 출동 중입니다. 잠시 후 배차됩니다.","All units are currently busy. One will be dispatched shortly.");break;
                case CityLife.Word.Arrived:text=Say("현장에 도착했습니다. 상황을 확인 중입니다.","Arrived on scene. Assessing the situation.");break;
                case CityLife.Word.Nothing:text=Say("현장에 특이사항이 없어 복귀합니다.","Nothing unusual found on scene. Returning to base.");break;
                case CityLife.Word.Arrested:text=Say("가해자를 검거해 경찰서로 인계 중입니다.","Suspect arrested and being escorted to the station.");break;
                case CityLife.Word.Fled:text=Say("용의자가 현장을 벗어났습니다. 주변을 수색합니다.","Suspect fled the scene. Searching the area.");break;
                case CityLife.Word.Chases:text=Say("도주 중인 용의자를 추적하고 있습니다.","Pursuing the fleeing suspect.");break;
                case CityLife.Word.HoldsPlayer:
                    text=Say("현행범으로 체포되었습니다. 경찰서로 이동합니다.","You have been arrested. Escorting you to the police station.");
                    if(OnFoot&&!arrestedRide&&r.Unit!=null)BeginArrestRide(r.Unit);
                    break;
                case CityLife.Word.StepOut:text=Say("경찰입니다. 차에서 내려 주십시오.","Police. Please step out of the vehicle.");break;
                case CityLife.Word.Doctor:text=Say("부상자가 확인되어 119 구급대를 추가 요청했습니다.","Injuries reported. Requesting an ambulance.");break;
                case CityLife.Word.Truck:text=Say("사고 차량 정리를 위해 견인차를 호출했습니다.","Requesting a tow truck to clear the wreck.");break;
                case CityLife.Word.Directs:text=Say("사고 현장 주변 교통을 정리하고 있습니다.","Directing traffic around the accident scene.");break;
                case CityLife.Word.Treated:text=Say("현장 응급 처치를 마쳤습니다.","First aid completed on scene.");break;
                case CityLife.Word.TreatsPlayer:
                    wounds.Treat(100);
                    if(wallet.Pay(15000))phone.Message(PhoneContact.Bank,ContactName(PhoneContact.Bank),Say("출금 15,000원 (응급 처치) · 잔액 "+Won(wallet.Account),"Paid 15,000 KRW (First aid) · Balance "+Won(wallet.Account)));
                    text=Say("응급 처치를 완료했습니다. 상태가 안정되었습니다.","Emergency treatment complete. You are patched up.");
                    Toast(UiIcon.Mark,Say("구급대원이 응급 처치를 마쳤습니다","Paramedics treated your injuries"));
                    break;
                case CityLife.Word.Carries:text=Say("피해자를 들것으로 이송하여 병원으로 출발합니다.","Loading the patient onto the stretcher for hospital transport.");break;
                case CityLife.Word.Secured:text=Say("화재 및 2차 사고 위험을 차단했습니다.","Scene secured against fire and secondary hazards.");break;
                case CityLife.Word.TakesOwn:
                    if(r.Unit!=null&&spatialSession!=null&&footWorld!=null&&!ownCarAway)
                    {
                        var at=footWorld.Car.At;double hd=footWorld.Car.Heading;
                        if(cityLife.Hands(r.Unit,cityLife.PlayerModel,at,hd))
                        {
                            ownCarAway=true;if(carView!=null)carView.Visible=false;
                            text=Say("고객님 차량을 견인차에 적재하고 있습니다.","Loading your vehicle onto the tow truck.");
                        }
                    }
                    break;
                case CityLife.Word.Loaded:text=Say("사고 차량을 견인차에 적재해 이동합니다.","Vehicle loaded onto the tow truck.");break;
                case CityLife.Word.TooFar:text=Say("차량까지 진입이 어려워 가까운 도로로 이동이 필요합니다.","Cannot reach the vehicle from the road.");break;
                case CityLife.Word.OwnReady:
                    if(ownCarAway)
                    {
                        var shop=NearestWorkshop();
                        RestoreOwnCar(shop.At,shop.Heading,true);
                        text=Say("차량을 정비소 앞까지 견인해 두었습니다.","Your vehicle has been towed to the repair shop.");
                        Toast(UiIcon.Wheel,Say("차량이 정비소로 견인되었습니다","Your car was towed to the workshop"));
                    }
                    break;
                case CityLife.Word.Delivered:
                    if(arrestedRide&&r.Unit==cityLife.PlayerHeld)FinishArrest(r.Unit);
                    else text=r.From==CityLife.Service.Police?Say("용의자를 경찰서에 인계했습니다.","Suspect handed over at the police station."):Say("환자를 병원에 안전하게 이송했습니다.","Patient safely delivered to the hospital.");
                    break;
                case CityLife.Word.Over:text=Say("현장 처리를 모두 마치고 철수합니다.","Scene cleared. Returning to base.");break;
                case CityLife.Word.Calling:
                    who=PhoneContact.Witness;name=ContactName(who);
                    text=Say("주변 시민이 사고를 목격하고 112/119에 신고했습니다.","A bystander witnessed the incident and called emergency services.");
                    break;
                case CityLife.Word.Witness:
                    who=PhoneContact.Witness;name=ContactName(who);
                    text=Say("목격자가 경찰에 현장 상황을 진술했습니다.","A witness gave a statement to the police.");
                    break;
                case CityLife.Word.Protests:
                    who=PhoneContact.Driver;name=ContactName(who);
                    text=Say("상대 운전자가 차에서 내려 항의하고 있습니다.","The other driver stepped out to protest.");
                    break;
                case CityLife.Word.Settled:
                    who=PhoneContact.Driver;name=ContactName(who);
                    text=Say("현장 합의가 완료되었습니다.","The collision has been settled.");
                    break;
            }
            if(text!=null)phone.Message(who,name,text);
        }

        private (TrafficVector At,double Heading) NearestWorkshop()
        {
            var me=OnFoot?FootMap:new TrafficVector(DrivingCenter.x,DrivingCenter.z);
            TrafficVector best=new TrafficVector(180,340);double bestD=1e9,heading=Math.PI*.5;
            foreach(var g in SpatialCityVenues.All)
            {
                if(g.Sort!=SpatialCityVenues.Sort.Garage)continue;
                var p=new TrafficVector(g.Door.x+g.Out.x*5.5,g.Door.z+g.Out.z*5.5);
                double d=(p-me).Length;if(d<bestD){bestD=d;best=p;heading=Math.Atan2(g.Out.z,g.Out.x);}
            }
            return (best,heading);
        }

        private void RestoreOwnCar(TrafficVector at,double heading,bool mend)
        {
            cityLife?.Returned();ownCarAway=false;
            if(carView!=null)carView.Visible=true;
            if(spatialSession==null)return;
            int quarters=(int)Math.Round(Math.Atan2(-Math.Cos(heading),Math.Sin(heading))/(Math.PI/2))&3;
            if(mend&&OnFoot)
            {
                var place=foot.Position;double fhd=foot.Heading;float yaw=footCamera.Yaw;
                double litres=fuel.Litres;float metres=tripMetres,seconds=tripSeconds;
                ResetPreview();if(failed||spatialSession==null)return;
                spatialSession.Face(quarters);spatialSession.Relocate((float)at.X,(float)at.Z);driveHeading=spatialSession.Heading;
                fuel.Set(litres);spatialSnapshots?.Invalidate();tripMetres=metres;tripSeconds=seconds;
                controls.SwitchOff();spatialParkingBrake=true;if(powertrain.Lever.HasValue)powertrain.Select(RefinedDrivingPowertrain.GearLever.Park,0);
                LeaveCar(true);if(foot!=null){foot=new FootPlayer(place,fhd);footCamera.Behind(fhd);footCamera.Turn(yaw-footCamera.Yaw,0);}
            }
            else
            {
                spatialSession.Face(quarters);spatialSession.Relocate((float)at.X,(float)at.Z);driveHeading=spatialSession.Heading;
                controls.SwitchOff();spatialParkingBrake=true;if(powertrain.Lever.HasValue)powertrain.Select(RefinedDrivingPowertrain.GearLever.Park,0);
                spatialSnapshots?.Invalidate();
            }
        }

        // ---- Riding in a taxi or police car ----

        private void BeginArrestRide(CityLife.Unit u)
        {
            if(u==null)return;
            if(phone.Out)phone.PutAway();
            if(BusAboard)LeaveBus();
            if(cabAboard)LeaveCabRide(false);
            arrestedRide=true;rideCar_=u.Car;cityLife.PlayerSeated=true;
            rideYaw=(float)(90-u.Car.Body.Heading*180/Math.PI);ridePitch=16;
            footView?.Hide();FootNoise(FootSound.Kind.Door,.4f);
            Toast(UiIcon.Warning,Say("경찰차에 탑승했습니다 · 경찰서로 연행 중","In the police car · Heading to the station"));
        }

        private void FinishArrest(CityLife.Unit u)
        {
            arrestedRide=false;rideCar_=null;
            cityLife?.PlayerFrees();
            const int fine=200000;
            bool paid=wallet.Pay(fine);
            var station=new TrafficVector(-215,-200);
            foreach(var s in SpatialCityVenues.All)if(s.Sort==SpatialCityVenues.Sort.Police){station=new TrafficVector(s.Door.x+s.Out.x*3,s.Door.z+s.Out.z*3);break;}
            if(foot!=null)
            {
                float y=(float)OpenLevel(station.X,station.Z);
                Appear(new Vector3((float)station.X,y,(float)station.Z),Vector3.forward);
            }
            FootNoise(FootSound.Kind.Door,.4f);
            string msg=paid?Say("경찰서에서 조사 후 석방되었습니다. 범칙금 200,000원이 부과되었습니다.","Released from the police station. Fine: 200,000 KRW."):Say("경찰서에서 훈방 조치되었습니다.","Released from the police station with a warning.");
            Toast(UiIcon.Warning,msg);
            phone.Message(PhoneContact.Police,ContactName(PhoneContact.Police),msg);
            if(paid)phone.Message(PhoneContact.Bank,ContactName(PhoneContact.Bank),Say("출금 200,000원 (범칙금) · 잔액 "+Won(wallet.Account),"Paid 200,000 KRW (Fine) · Balance "+Won(wallet.Account)));
        }

        private bool CanBoardCab()
        {
            var cab=cityLife?.Cab;
            return OnFoot&&!RidingCar&&!BusAboard&&!Riding&&!Below&&cab!=null&&cab.Now==CityLife.Ride.Waits&&(cab.Car.Body.Position-foot.Position).Length<4.8;
        }

        private void BeginCabRide(TrafficVector goal)
        {
            if(cityLife==null||!cityLife.BoardCab(goal))return;
            if(phone.Out)phone.PutAway();
            cabAboard=true;rideCar_=cityLife.Cab.Car;
            rideYaw=(float)(90-rideCar_.Body.Heading*180/Math.PI);ridePitch=14;
            footView?.Hide();FootNoise(FootSound.Kind.Door,.4f);
            Toast(UiIcon.Mark,Say("택시에 탑승했습니다 · 목적지로 출발합니다","Boarded the taxi · Heading to your destination"));
        }

        private void LeaveCabRide(bool arrived)
        {
            var cab=cityLife?.Cab;
            double metres=cab!=null?cab.Metres:0;
            TrafficVector exitAt=rideCar_!=null?CityLife.At(rideCar_,rideCar_.Body.Width*.5+1.1,0):foot!=null?foot.Position:default;
            double hd=rideCar_!=null?rideCar_.Body.Heading:0;
            cabAboard=false;rideCar_=null;
            if(cityLife?.Cab!=null)cityLife.LeaveCab();
            if(foot!=null)
            {
                var p=new Vector3((float)exitAt.X,(float)OpenLevel(exitAt.X,exitAt.Z),(float)exitAt.Z);
                Appear(p,new Vector3((float)Math.Cos(hd),0,(float)Math.Sin(hd)));
            }
            FootNoise(FootSound.Kind.Door,.4f);
            if(arrived||metres>10)
            {
                int fare=4800+(int)Math.Round(metres*1.3/100)*100;
                wallet.Pay(fare);
                string txt=Say("택시 하차 · 요금 ","Exited taxi · Fare ")+Won(fare);
                Toast(UiIcon.Mark,txt);
                phone.Message(PhoneContact.Taxi,ContactName(PhoneContact.Taxi),txt);
                phone.Message(PhoneContact.Bank,ContactName(PhoneContact.Bank),Say("출금 "+Won(fare)+" (택시) · 잔액 "+Won(wallet.Account),"Paid "+Won(fare)+" (Taxi) · Balance "+Won(wallet.Account)));
            }
        }

        private bool UpdateDispatchFoot(bool pressed)
        {
            if(RidingCar)
            {
                footWish=default;footRun=false;
                if(cabAboard)
                {
                    if(pressed)
                    {
                        cityLife?.StopCab();
                        Toast(UiIcon.Mark,Say("잠시 후 세워드립니다","Stopping at the next spot"));
                    }
                    else if((KeyPressed(DriveKey.Brake)||menu!=null&&gamepadEnabled&&PadPressed(PadAction.ParkingBrake))&&!mending)
                    {
                        StartCoroutine(Fade(Say("목적지로 빠르게 이동 중...","Fast-forwarding taxi ride..."),.4f,()=>cityLife?.HurryCab()));
                    }
                }
                else if(arrestedRide)
                {
                    if((pressed||KeyPressed(DriveKey.Brake)||menu!=null&&gamepadEnabled&&PadPressed(PadAction.ParkingBrake))&&!mending)
                    {
                        var held=cityLife?.PlayerHeld;
                        if(held!=null)StartCoroutine(Fade(Say("경찰서로 이동 중...","Heading to the police station..."),.4f,()=>cityLife?.Hurry(held)));
                    }
                }
                return true;
            }
            if(pressed&&CanBoardCab())
            {
                // If map guidance is active, go there; otherwise pick a taxi destination menu.
                if(Guiding&&guide!=null)
                {
                    BeginCabRide(guide.Goal);
                    return true;
                }
                Ask(Say("택시 목적지 선택","Choose taxi destination"),k=>
                {
                    onChoice=null;onChoiceEnd=null;
                    if(k>=0&&k<taxiGoals.Count)BeginCabRide(taxiGoals[k].At);
                },()=>{});
                taxiGoals.Clear();
                if(TownGoal("Car",out var carAt))taxiGoals.Add((Say("내 차 위치","My car"),carAt));
                if(TownGoal("Home",out var homeAt))taxiGoals.Add((Say("우리 집","Home"),homeAt));
                foreach(var s in SpatialCityVenues.All)
                {
                    if(s.Sort==SpatialCityVenues.Sort.Hospital&&taxiGoals.Count<5)taxiGoals.Add((Say("병원","Hospital"),new TrafficVector(s.Door.x,s.Door.z)));
                    else if(s.Sort==SpatialCityVenues.Sort.Police&&taxiGoals.Count<6)taxiGoals.Add((Say("경찰서","Police station"),new TrafficVector(s.Door.x,s.Door.z)));
                    else if(s.Sort==SpatialCityVenues.Sort.Garage&&taxiGoals.Count<7)taxiGoals.Add((Say("정비소","Workshop"),new TrafficVector(s.Door.x,s.Door.z)));
                }
                foreach(var g in taxiGoals)choices.Add((g.Name,Far((g.At-foot.Position).Length),false));
                return true;
            }
            return false;
        }
        private readonly List<(string Name,TrafficVector At)> taxiGoals=new List<(string,TrafficVector)>();

        private void StepRidingCar()
        {
            if(!RidingCar||rideCar_==null||foot==null)return;
            var p=rideCar_.Body.Position;
            foot.Before=foot.Position=p;foot.Velocity=default;foot.Speed=foot.SpeedBefore=0;
            foot.Heading=foot.HeadingBefore=rideCar_.Body.Heading;
            footY=SpatialCity.Height(p.X,rideCar_.Ground,p.Z,out _,out _);
            cityLife?.InBus(p);
        }

        private bool PlaceRidingCarCamera()
        {
            if(!RidingCar||rideCar_==null||drivingCamera==null)return false;
            float share=spatialPoseInterpolated?spatialRenderAlpha:1;
            CityLife.Pose(rideCar_,(cityLife.Tick-1+share)/CityLife.TicksPerStep,out var p,out double heading,out _);
            float y=(float)SpatialCity.Height(p.X,rideCar_.Ground,p.Z,out _,out _);
            var target=new Vector3((float)p.X,y+1.25f,(float)p.Z);
            float goalYaw=(float)(90-heading*180/Math.PI);
            rideYaw=Mathf.LerpAngle(rideYaw,goalYaw,Mathf.Min(1,Time.unscaledDeltaTime*3.5f));
            var rot=Quaternion.Euler(ridePitch,rideYaw,0);
            var eye=target-rot*Vector3.forward*rideDist+Vector3.up*.55f;
            drivingCamera.transform.position=transform.TransformPoint(eye);
            drivingCamera.transform.LookAt(transform.TransformPoint(target),transform.up);
            drivingCamera.fieldOfView=54;cameraSnap=true;BlendView();
            return true;
        }

        private bool DrawDispatchPrompt(float w,float h)
        {
            if(cabAboard)
            {
                var cab=cityLife?.Cab;
                string fare=cab!=null?Won(4800+(int)Math.Round(cab.Metres*1.3/100)*100):"";
                Prompt(w,h,Say("택시 탑승 중 · 하차 요청  |  점프: 빠르게 이동  ·  ","In taxi · Request stop  |  Jump: Skip  ·  ")+fare);
                return true;
            }
            if(arrestedRide)
            {
                Prompt(w,h,Say("경찰서로 연행 중 · 건너뛰기","Escorting to police station · Skip"));
                return true;
            }
            if(CanBoardCab())
            {
                Prompt(w,h,Say("택시 타기","Board taxi"));
                return true;
            }
            return false;
        }

        // ---- Sirens ----

        private void DispatchSounds()
        {
            if(Application.isBatchMode||cityLife==null||drivingCamera==null)return;
            if(soundMuted||!running||Time.timeScale<=0)
            {
                if(sirenVoice!=null&&sirenVoice.isPlaying)sirenVoice.Pause();
                return;
            }
            var ear=transform.InverseTransformPoint(drivingCamera.transform.position);
            CityLife.Unit nearest=null;double best=110*110;
            foreach(var u in cityLife.Units)
            {
                if(!u.Lights||u.Car.Hidden)continue;
                var at=u.Car.Body.Position;double dx=at.X-ear.x,dz=at.Z-ear.z,d2=dx*dx+dz*dz;
                if(d2<best){best=d2;nearest=u;}
            }
            if(nearest==null)
            {
                if(sirenVoice!=null&&sirenVoice.isPlaying)sirenVoice.Stop();
                return;
            }
            if(sirenVoice==null)
            {
                var item=new GameObject("Dispatch siren");item.transform.SetParent(transform,false);
                sirenVoice=item.AddComponent<AudioSource>();sirenVoice.playOnAwake=false;sirenVoice.loop=true;
                sirenVoice.spatialBlend=1;sirenVoice.dopplerLevel=.25f;sirenVoice.rolloffMode=AudioRolloffMode.Logarithmic;
                sirenVoice.minDistance=6;sirenVoice.maxDistance=110;
                sirenPolice=MakeSiren("Siren police",1.2,t=>t<.6?720:960,.16f);
                sirenRescue=MakeSiren("Siren rescue",1.4,t=>640+340*Math.Sin(t/1.4*2*Math.PI),.18f);
                sirenTow=MakeSiren("Siren tow",1.0,t=>t<.18?520:0,.06f);
            }
            var need=nearest.Service==CityLife.Service.Police?sirenPolice:nearest.Service==CityLife.Service.Tow?sirenTow:sirenRescue;
            if(sirenVoice.clip!=need||sirenKind!=nearest.Service)
            {
                sirenKind=nearest.Service;sirenVoice.clip=need;sirenVoice.Play();
            }
            else if(!sirenVoice.isPlaying)sirenVoice.Play();
            var pos=nearest.Car.Body.Position;
            sirenVoice.transform.localPosition=new Vector3((float)pos.X,2.2f,(float)pos.Z);
            sirenVoice.volume=.24f;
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
            if(sirenVoice!=null){Destroy(sirenVoice.gameObject);sirenVoice=null;}
            if(sirenPolice!=null){Destroy(sirenPolice);sirenPolice=null;}
            if(sirenRescue!=null){Destroy(sirenRescue);sirenRescue=null;}
            if(sirenTow!=null){Destroy(sirenTow);sirenTow=null;}
            cabAboard=arrestedRide=ownCarAway=false;rideCar_=null;shownClaim=null;
        }
    }
}
#endif
