#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The player gets into a taxi and out of it like everybody else: round the car to the door at the kerb, in, the door shut, and
    // at the other end the same way back. And what somebody has to say who ran into them.
    public sealed partial class RefinedSkinPreview
    {
        // 0 neither, 1 on the way to the door, 2 getting in, 3 getting out.
        private int cabStep;
        private double cabSwing,cabBegan;
        private bool cabPaid,cabThere;
        // Getting into the car or out of it is seen; there is nothing to ask for meanwhile.
        private bool CabMoves=>cabStep!=0;
        private bool Beside(CityLife.Car car,out TrafficVector at){at=CityLife.Rear(car);footWorld?.Gather(at,FootWorld.Of(spatialSession));return footWorld!=null&&footWorld.Free(at);}
        // False when it cannot be done here.
        private bool WalksToCab(string name,TrafficVector goal)
        {
            var car=cityLife?.Cab?.Car;if(car==null||footView==null||!CityLife.Receives(car)||footWorld==null)return false;var from=foot.Position;if(!Beside(car,out var door))return false;
            Vector3 On(TrafficVector p)=>new Vector3((float)p.X,(float)OpenLevel(p.X,p.Z),(float)p.Z);var way=new System.Collections.Generic.List<Vector3>();var b=car.Body;var f=b.Forward;var to=from-b.Position;double side=-TrafficVector.Dot(to,f.Left),ahead=TrafficVector.Dot(to,f),wide=b.Width*.5+.55,end=b.Length*.5+.6;
            // From the other side round the nearer end of it, with a look at what comes.
            double seat=TrafficVector.Dot(door-b.Position,f);if(side<b.Width*.5+.2)
            {
                double turn=ahead>b.Length*.25?end:-end;if(side<-b.Width*.5+.2&&Math.Abs(ahead)<end-.1)way.Add(On(CityLife.At(car,Math.Min(side,-wide),turn)));way.Add(On(CityLife.At(car,Math.Min(0,side)<-wide?-wide:Math.Max(-wide,side),turn)));way.Add(On(CityLife.At(car,wide+.1,turn)));
                foreach(var p in way)if(!footWorld.Free(new TrafficVector(p.x,p.z)))return false;
            }
            else if(Math.Abs(side-(-1*TrafficVector.Dot(door-b.Position,f.Left)))<.25&&ahead<seat)way.Add(On(CityLife.At(car,Math.Max(side,wide+.2),(ahead+seat)*.5)));
            way.Add(On(door));if(PhoneOut)PutPhone();cabStep=1;cabGoal=goal;cabName=name;cabPicks=false;cabWay=null;
            WalkAlong(new Vector3((float)f.X,0,(float)f.Z),()=>
            {
                cabStep=0;if(foot==null||cityLife?.Cab==null||cityLife.Cab.Car!=car||cityLife.Cab.Now!=CityLife.Ride.Waits||!CityLife.Receives(car)){Toast(UiIcon.Warning,Say("택시를 탈 수 없습니다","You cannot get in now"));return;}
                KeepView(.9f);cityLife.GuestGetsIn(car,footFigure);cabSwing=CarBoarding.End;cabStep=2;cabAboard=true;BeginsRide(car);LooksOn(car);
            },way.ToArray());return true;
        }
        // From behind on the side of the pavement, where neither a post nor a tree stands before the door.
        private void LooksOn(CityLife.Car car)
        {
            var door=CityLife.Rear(car);var at=new Vector3((float)door.X,(float)OpenLevel(door.X,door.Z)+1.1f,(float)door.Z);double pick=.5;float best=-1;
            foreach(double turn in new[]{.5,.25,.8,1.1,0}){double h=car.Body.Heading+turn;var back=new Vector3(-(float)Math.Cos(h),.12f,-(float)Math.Sin(h));var side=new Vector3(back.z,0,-back.x)*.4f;float free=1;foreach(int s in new[]{-1,0,1})free=Mathf.Min(free,footWorld.Sight(at+side*s,at+back*6.6f+side*s,.1f));if(free>best+.15f){best=free;pick=turn;}}
            footCamera.Behind(car.Body.Heading+pick);
        }
        // Every tick of the telephone and the taxi; true while there is nothing else to do about it.
        private bool StepGuest()
        {
            if(cabStep<2)return cabStep==1;double was=cabSwing;cabSwing=cityLife.GuestTime;bool Over(double t)=>was<t!=cabSwing<t;if(Over(CarBoarding.Unlatch)||Over(CarBoarding.Latch))FootNoise(FootSound.Kind.Door,Over(CarBoarding.Unlatch)==(cabStep==3)?.2f:.42f);
            var car=rideCar_;bool lost=cityLife.Cab==null||car==null||car.Loose||cityLife.Cab.Car!=car;
            if(cabStep==2)
            {
                if(lost){cabStep=0;cityLife.GuestGone();LeavesAtOnce(false);return true;}if(!cityLife.GuestSeated)return true;cabStep=0;var goal=cabGoal??FootMap;
                if(!cityLife.BoardCab(goal)){cityLife.GuestGone();LeavesAtOnce(false);return true;}Toast(UiIcon.Mark,(cabName??Say("목적지","Destination"))+Say("(으)로 출발합니다"," it is"));if(GuideTo(goal))cabSeen=guide.Goal;return true;
            }
            if(!lost&&!cityLife.GuestOut)return true;Debug.Log(FormattableString.Invariant($"VECTOR LAB TAXI | out: lost {lost} time {was:F2} to {cabSwing:F2} guest {car?.Guest!=null} world {cityLife.World.Time:F1} began {cabBegan:F1}"));cabStep=0;if(lost){cityLife.GuestGone();LeavesAtOnce(cabThere);return true;}
            var out_=CityLife.Rear(car);cityLife.GuestGone();KeepView(.8f);Leaves_(cabThere,out_,car.Body.Heading,false);return true;
        }
        // Where somebody who gets out of a car that is not to be left by its door is put.
        private void LeavesAtOnce(bool there)
        {
            if(mending)return;cabStep=0;if(PhoneOut)PutPhone();StartCoroutine(Fade("",.3f,()=>
            {
                var car=rideCar_;if(foot==null||car==null){cabAboard=false;rideCar_=null;return;}double wide=car.Body.Width*.5+1.0;var side=CityLife.At(car,wide,0);var other=CityLife.At(car,-wide,0);if(SpatialCity.Curb(other.X,other.Z,out _,out _)<SpatialCity.Curb(side.X,side.Z,out _,out _)-.2)side=other;cityLife.GuestGone();Leaves_(there,side,car.Body.Heading,true);
            },FootSound.Kind.Door));
        }
        private void Leaves_(bool there,TrafficVector at,double heading,bool turns)
        {
            double metres=cityLife.Cab?.Metres??0;bool free=cityLife.Cab?.Free??false;string name=cabName;var goal=cabGoal;cabAboard=false;rideCar_=null;DropCab();if(foot==null)return;float yaw=footCamera.Yaw;var level=OpenLevel(at.X,at.Z);
            Appear(new Vector3((float)at.X,(float)level,(float)at.Z),new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading)));if(!turns)footCamera.Turn(Mathf.DeltaAngle(footCamera.Yaw,yaw),0);
            // The last steps on foot.
            if(Guiding){if(goal.HasValue&&(goal.Value-foot.Position).Length<25)guide.Stop();else GuideTo(guide.Goal);}if(free){Toast(UiIcon.Mark,Say("운전자: 정말 죄송했습니다. 몸조리 잘하세요","The driver: I am so sorry. Get well soon"));return;}
            if(!there&&metres<20)return;int fare=CabFare(metres);phonePaidAt=Say("택시","Taxi")+(name!=null?"  "+name:"");if(wallet.Pay(fare)){spent+=fare;Toast(UiIcon.Mark,Say("택시 요금 ","Taxi fare ")+Won(fare));}else{phonePaidAt=null;Toast(UiIcon.Warning,Say("잔액이 부족해 요금을 내지 못했습니다","You could not pay the fare"));}
        }
        private void LeaveCab(bool there)
        {
            if(cabStep==3||mending)return;var car=rideCar_;cabThere=there;if(there&&car!=null&&cityLife.Cab!=null&&CityLife.Receives(car)&&car.Guest!=null&&Beside(car,out _)&&!double.IsNaN(car.Body.Heading))
            {if(PhoneOut)PutPhone();cabSwing=0;cabBegan=cityLife.World.Time;cabStep=3;cityLife.GuestGetsOut();if(Math.Abs(Math.IEEERemainder((90-footCamera.Yaw)*Math.PI/180-car.Body.Heading,2*Math.PI))<.2){KeepView(1);LooksOn(car);}return;}
            if(there&&car!=null&&cityLife.Cab!=null)Debug.Log(FormattableString.Invariant($"VECTOR LAB TAXI | out at once: receives {CityLife.Receives(car)} speed {car.Body.Speed:F2} loose {car.Loose} guest {car.Guest!=null} free {Beside(car,out var at_)} at {at_.X:F1}:{at_.Z:F1} curb {SpatialCity.Curb(at_.X,at_.Z,out _,out _):F2}"));
            LeavesAtOnce(there);
        }

        // ---- Somebody ran into the player ----

        private CityLife.Blame shownSorry,lastBlame;
        private bool sorryAsked;private float blamedAt=-1e9f;
        // Told by the wounds: they fell. Was it a car of the town?
        private void Blames(Wounds.Grade grade)
        {
            if(!CityActive||cityLife==null||foot.BlowMass<300)return;int weight=grade==Wounds.Grade.None?0:grade==Wounds.Grade.Light?1:2;var b=cityLife.HitsPlayer(weight);if(b!=null){lastBlame=b;blamedAt=Time.unscaledTime;}
        }
        // Whoever did it pays the hospital, unless they made off.
        private bool OthersPay=>lastBlame!=null&&!lastBlame.Flees&&Time.unscaledTime-blamedAt<90;
        private void StepSorry()
        {
            cityLife.PlayerLies=foot!=null&&(foot.State!=FootPlayer.Doing.Upright||fainting||mending);var b=cityLife.Sorry;if(b!=null&&!b.OnFoot&&lastBlame!=b){lastBlame=b;blamedAt=Time.unscaledTime-1e6f;}
            if(sorryAsked&&(shownSorry==null||!shownSorry.Waiting)){sorryAsked=false;shownSorry=null;if(InShop)ClosePanel();}
            if(b==null||!b.Waiting||shownSorry==b||InShop||ShopUiOpen||mending||RidingCar||CabMoves||walkTo!=null)return;shownSorry=b;sorryAsked=true;toastUntil=0;if(PhoneOut)PutPhone();int won=b.Won;bool ward=b.Drives&&TownGoal("Hospital",out _);
            if(OnFoot&&b.Who!=null&&foot!=null){double to=(b.Who.Position-foot.Position).Angle;foot.Heading=foot.HeadingBefore=to;footCamera.Behind(to);}
            string who=b.Car.Bus!=null?Say("버스 기사: ","The bus driver: "):Say("운전자: ","The driver: ");string says=!b.OnFoot?Say("죄송합니다! 제가 앞을 못 봤습니다. 수리비를 드리겠습니다","I am so sorry! I did not look. Let me pay for the damage"):b.Weight>1?Say("많이 다치신 것 같아요! 병원으로 모실게요. 정말 죄송합니다","You look badly hurt! Let me take you to the hospital. I am so sorry"):b.Weight>0?Say("다치셨네요. 정말 죄송합니다! 치료비를 드릴게요","You are hurt. I am so sorry! Let me pay the doctor"):Say("괜찮으세요? 정말 죄송합니다! 제가 못 봤어요","Are you all right? I am so sorry! I did not see you");
            var pick=new System.Collections.Generic.List<CityLife.Reply>();void Add(string text,string value,CityLife.Reply r){choices.Add((text,value,false));pick.Add(r);}
            Ask(who+says,k=>
            {
                sorryAsked=false;var reply=k<pick.Count?pick[k]:CityLife.Reply.Forgiven;if(reply==CityLife.Reply.Paid){phonePaidAt=Say("사고 합의금","Accident settlement");wallet.Earn(won);FootNoise(FootSound.Kind.Paid,.3f);Toast(UiIcon.Mark,Say("합의금을 받았습니다  ","They paid you  ")+Won(won));}
                cityLife.Replies(reply);ClosePanel();
            },()=>{if(sorryAsked){sorryAsked=false;if(b.Waiting)cityLife.Replies(CityLife.Reply.Forgiven);}});
            if(ward&&b.Weight>1)Add(Say("병원까지 태워 주세요","Take me to the hospital"),"",CityLife.Reply.Ward);Add(b.OnFoot?Say("치료비 받기","Take the money"):Say("수리비 받기","Take the money"),Won(won),CityLife.Reply.Paid);if(ward&&b.Weight==1)Add(Say("병원까지 태워 주세요","Take me to the hospital"),"",CityLife.Reply.Ward);Add(Say("괜찮습니다","It is all right"),"",CityLife.Reply.Forgiven);
        }
        // True when it was a word of theirs.
        private bool HearsSorry(CityLife.Report r)
        {
            bool bus=lastBlame?.Car.Bus!=null;string who=bus?Say("버스 기사: ","The bus driver: "):Say("운전자: ","The driver: ");
            switch(r.Word)
            {
                case CityLife.Word.Cares:Toast(UiIcon.Warning,who+Say("괜찮으세요?!","Are you all right?!"));return true;
                case CityLife.Word.Sorry:return true;
                case CityLife.Word.Thanks:Toast(UiIcon.Mark,who+Say("정말 죄송합니다. 조심히 가세요","I am really sorry. Take care"));return true;
                case CityLife.Word.Escapes:Toast(UiIcon.Warning,Say("뺑소니! 사람들이 달아나는 차를 향해 소리칩니다","Hit and run! People shout after the car"));return true;
                case CityLife.Word.GetIn:if(TownGoal("Hospital",out var at)){cabGoal=at;cabName=PlaceName("Hospital",default);cabSeen=Guiding?(TrafficVector?)guide.Goal:null;cabTold=false;}Toast(UiIcon.Mark,Say("운전자: 뒷자리에 타세요","The driver: please get in behind"));return true;
                case CityLife.Word.Insured:int won=lastBlame?.Won??150000;phonePaidAt=Say("사고 합의금","Accident settlement");wallet.Earn(won);phone.Message(PhoneContact.Driver,ContactName(PhoneContact.Driver),Say("세워 두신 차를 제가 들이받았습니다. 정말 죄송합니다. 수리비를 보내 드렸습니다: ","I ran into your parked car. I am very sorry. I have sent you the money for the repair: ")+Won(won));return true;
            }
            return false;
        }
    }
}
#endif
