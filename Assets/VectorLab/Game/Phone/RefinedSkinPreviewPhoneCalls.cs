#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Whom one can ring up and what comes of it. Every answer of the player starts something in the town; what is said is what
    // is true there.
    public sealed partial class RefinedSkinPreview
    {
        private const int ValetWon=20000,TowWon=80000;
        private readonly List<Action> callDoes=new List<Action>();
        // Those the player called for; only from them come messages. The last one is shown.
        private readonly List<CityLife.Case> phoneCases=new List<CityLife.Case>();
        private CityLife.Case phoneCase{get{for(int i=phoneCases.Count-1;i>=0;i--)if(phoneCases[i].Open)return phoneCases[i];return null;}}
        private bool OwnGoes=>ownCarAway||phoneTow;private bool phoneTow;

        private void StartPhoneCall(PhoneContact who){callDoes.Clear();phone.Dial(who,ContactName(who));}
        private void HangUp(){callDoes.Clear();phone.Hang();}
        private void AnswerCall(){phone.Answer();if(phone.Call?.With==PhoneContact.Taxi)CallSays(Say("택시 기사입니다. 말씀하신 곳에 도착해서 기다리고 있습니다.","This is your taxi. I am waiting where you asked me to."),(Say("지금 갈게요","I am coming"),()=>CallSays(Say("네, 천천히 오세요.","Fine, take your time."))),(Say("취소할게요","I do not need it"),()=>{DropCab();CallSays(Say("네, 알겠습니다.","All right."));}));}
        private void ChooseInCall(){var c=phone.Call;if(c==null||c.Pick>=callDoes.Count)return;var does=callDoes[c.Pick];c.Options.Clear();callDoes.Clear();c.Pick=0;does();}
        // With nothing to choose it ends once it has been read.
        private void CallSays(string says,params (string Text,Action Does)[] options)
        {
            var c=phone.Call;if(c==null)return;c.Says=says;c.Options.Clear();callDoes.Clear();c.Pick=0;foreach(var o in options){c.Options.Add(o.Text);callDoes.Add(o.Does);}c.Ends=options.Length==0?phone.Clock+2.2+says.Length*.045:double.PositiveInfinity;
        }
        private void StepCall()
        {
            var c=phone.Call;if(c==null||c.Now!=PhoneCall.State.Rings||phone.Clock<c.Since+2.1)return;phone.Answer();
            if((c.With<=PhoneContact.Taxi)&&(!HasTown||cityLife==null)){CallSays(Say("죄송합니다. 지금 계신 지역에는 보내 드릴 수 없습니다.","Sorry, there is nobody we could send to where you are."));return;}
            switch(c.With)
            {
                case PhoneContact.Tow:AskTowTruck();break;case PhoneContact.Valet:AskDriver();break;case PhoneContact.Taxi:AskTaxi();break;case PhoneContact.Bank:AskBank();break;
                default:CallSays(Say("고객님께서 전화를 받지 않아 통화를 종료합니다.","There is no answer. The call will end now."));break;
            }
        }
        private (string,Action) Never(string text=null)=>(text??Say("잘못 걸었습니다","Wrong number"),HangUp);
        private void CallsTruck(){var at=cityLife.Call(FootMap);if(at!=null&&!phoneCases.Contains(at))phoneCases.Add(at);if(phoneCases.Count>8)phoneCases.RemoveAt(0);}
        // On its way already: when it is there, and a way to say that it is no longer needed.
        private void AskTowTruck()
        {
            var options=new List<(string,Action)>{(Say("내 차를 정비소로","Mine, to the garage")+"  "+Won(TowWon),()=>CallSays(TowOwn(out _))),(Say("앞에 있는 사고 차","A wreck near me"),()=>{CallsTruck();CallSays(Say("견인차를 보냅니다. 사고 차가 있으면 치우겠습니다.","A truck is on the way and will clear what lies there."));})};string says=null;
            if(NextUnit(out var u,out double eta)){says=u.Now==CityLife.Unit.Part.Out?Say("견인차가 가고 있습니다. 도착까지 ","A truck is on the way: ")+PhoneDue(Math.Max(1,eta))+".":Say("견인차가 이미 현장에 있습니다.","A truck is already there.");if(u.Now==CityLife.Unit.Part.Out)options.Add((Say("오지 않아도 돼요","You need not come"),()=>{cityLife.CallOff(phoneCase);CallSays(Say("알겠습니다. 출동을 취소합니다.","All right, we call them off."));}));}
            options.Add(Never(Say("아니에요","Never mind")));CallSays(says??Say("24시간 견인입니다. 어떤 차를 옮겨 드릴까요?","Towing, day and night. Which car is it?"),options.ToArray());
        }
        private void AskDriver()=>CallSays(Say("대리 운전입니다. 차를 계신 곳으로 가져다 드릴까요?","Valet drivers. Shall we bring your car to you?"),(Say("네, 가져다주세요","Yes, please")+"  "+Won(ValetWon),()=>CallSays(FetchOwn(out _))),Never(Say("아니에요","Never mind")));
        private void AskTaxi()
        {
            if(cityLife.Cab!=null){CallSays(cityLife.Cab.Now==CityLife.Ride.Waits?Say("택시가 도착해서 기다리고 있습니다.","Your taxi is there and waits."):Say("택시가 가고 있습니다. 도착까지 ","Your taxi is on the way: ")+CabMinutes(cityLife.Cab)+Say("입니다.","."),(Say("알겠습니다","All right"),HangUp),(Say("취소할게요","Cancel it"),()=>{DropCab();CallSays(Say("호출을 취소했습니다.","It is cancelled."));}));return;}
            CallSays(Say("콜택시입니다. 지금 계신 곳으로 보내 드릴까요?","Taxis. Shall we send one to where you are?"),(Say("네, 보내 주세요","Yes, please"),()=>CallSays(OrderCab(null,default,out _))),Never(Say("아니에요","Never mind")));
        }
        private void AskBank()=>CallSays(Say("벡터은행 자동 응답입니다. 계좌 잔액은 ","Vector Bank. Your balance is ")+Won(wallet.Account)+Say("입니다.","."),(Say("대출 잔액 듣기","My loan"),()=>CallSays(Say("대출 잔액은 ","Your loan is ")+Won(wallet.Loan)+Say("입니다. 상환은 금융 앱에서 하실 수 있습니다.",". You can repay it in the bank app."))),(Say("통화 끝내기","Hang up"),HangUp));

        // ---- What the car of the player is fetched and towed for ----

        private string OwnBroken()
        {
            if(spatialSession==null)return null;if(spatialSession.Rig.DetachedWheelCount>0||spatialSession.Rig.BrokenGuideCount>1||new SpatialPowertrainHudData(spatialSession).Has(SpatialPowertrainHudData.Warning.EngineFailed))return Say("차가 고장 나서 운전할 수 없습니다. 견인을 불러 주세요.","The car is too damaged to be driven. Call a tow truck.");
            return fuel.Litres<.5?Say("차에 연료가 없습니다. 견인을 불러 주세요.","There is no petrol in it. Call a tow truck."):null;
        }
        private string FetchOwn(out bool done)
        {
            done=false;if(!HasTown||cityLife==null)return Say("죄송합니다. 지금 계신 지역에는 보내 드릴 수 없습니다.","Sorry, there is nobody we could send to where you are.");if(OwnGoes)return Say("차가 이미 이동 중입니다.","Your car is already on its way.");if(footWorld==null)return Say("차를 찾을 수 없습니다.","We cannot find your car.");if(CarDistance<35)return Say("차가 바로 근처에 있습니다.","Your car is right beside you.");
            string bad=OwnBroken();if(bad!=null)return bad;if(wallet.Account<ValetWon&&wallet.Cash<ValetWon)return Say("잔액이 부족합니다.","There is not enough money.");
            if(!cityLife.Fetches_(cityLife.PlayerModel,footWorld.Car.At,footWorld.Car.Heading,FootMap))return Say("지금은 기사가 차를 뺄 수 없습니다. 잠시 뒤에 다시 불러 주세요.","The driver cannot get it out right now. Try again in a while.");
            phonePaidAt=ContactName(PhoneContact.Valet);wallet.Pay(ValetWon);spent+=ValetWon;SendOwnAway();done=true;return Say("기사가 차를 몰고 출발했습니다. 도착하면 알려 드리겠습니다.","A driver is bringing it. We will tell you when it is there.");
        }
        private string TowOwn(out bool done)
        {
            done=false;if(!HasTown||cityLife==null)return Say("죄송합니다. 지금 계신 지역에는 보내 드릴 수 없습니다.","Sorry, there is nobody we could send to where you are.");if(OwnGoes)return Say("차가 이미 이동 중입니다.","Your car is already on its way.");if(footWorld==null)return Say("차를 찾을 수 없습니다.","We cannot find your car.");if(wallet.Account<TowWon&&wallet.Cash<TowWon)return Say("잔액이 부족합니다.","There is not enough money.");
            var c=cityLife.Call(footWorld.Car.At,ownCar:true);if(c==null)return Say("지금은 보낼 차가 없습니다.","There is no truck to be had.");if(!phoneCases.Contains(c))phoneCases.Add(c);phoneTow=done=true;return Say("견인차가 차를 가지러 갑니다. 정비소 앞에 내려놓겠습니다.","A truck is going to fetch it and will set it down at the garage.");
        }
        private void AskValet(){string says=FetchOwn(out bool done);phone.Message(PhoneContact.Valet,ContactName(PhoneContact.Valet),says);if(!done)PhoneSound("Hang",.10f);}
        private void AskTow(){string says=TowOwn(out bool done);phone.Message(PhoneContact.Tow,ContactName(PhoneContact.Tow),says);if(!done)PhoneSound("Hang",.10f);}

        // ---- The taxi ----

        private TrafficVector? cabGoal;private string cabName;private bool cabTold;
        private static int CabFare(double metres)=>4800+(int)Math.Round(Math.Max(0,metres-1600)*.76/100)*100;
        private string CabMinutes(CityLife.Trip_ cab)=>PhoneDue(Math.Max(1,cityLife.Arrives(cab)));
        private string OrderCab(string name,TrafficVector at,out bool done)
        {
            done=false;if(!HasTown||cityLife==null)return Say("죄송합니다. 지금 계신 지역에는 보내 드릴 수 없습니다.","Sorry, there is nobody we could send to where you are.");if(cityLife.Cab!=null)return Say("택시가 이미 가고 있습니다.","A taxi is already on the way.");if(cityLife.CallCab(FootMap)==null)return Say("가까운 곳에 빈 택시가 없습니다. 잠시 뒤에 다시 불러 주세요.","There is no free taxi nearby. Try again in a while.");
            cabTold=false;cabName=name;cabGoal=name==null?(TrafficVector?)null:at;cabWay=null;cabSeen=Guiding?(TrafficVector?)guide.Goal:null;done=true;return Say("택시가 출발했습니다. 도착까지 ","A taxi is on the way: ")+CabMinutes(cityLife.Cab)+Say("입니다. 길가에서 기다려 주세요.",". Wait at the kerb.");
        }
        private void CallTaxi(string name,TrafficVector at){string says=OrderCab(name,at,out bool done);phone.Message(PhoneContact.Taxi,ContactName(PhoneContact.Taxi),says);if(done)phone.Pop();}
        private void DropCab(){cityLife?.LeaveCab();cabGoal=null;cabName=null;cabTold=false;if(GuidesToCab)guide.Stop();cabWay=null;}

        // ---- Who comes next ----

        private float unitLooked=-9;private CityLife.Unit unitNext;private double unitEta;
        private bool NextUnit(out CityLife.Unit unit,out double eta)
        {
            var c=phoneCase;if(Time.unscaledTime-unitLooked>.7f||unitNext!=null&&(c==null||!c.Units.Contains(unitNext)))
            {
                unitLooked=Time.unscaledTime;unitNext=null;unitEta=1e9;if(c!=null)foreach(var u in c.Units){double t=cityLife.Arrives(u);if(u.Now==CityLife.Unit.Part.Out?t<unitEta&&unitEta>0:unitNext==null){unitNext=u;unitEta=t;}}
            }
            unit=unitNext;eta=unitEta;return unit!=null;
        }
    }
}
#endif
