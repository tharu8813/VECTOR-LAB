#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // In the houses of the town: shelves and tills, kiosks and clerks, tables to eat at, and what else there is to do in each of them.
    public sealed partial class RefinedSkinPreview
    {
        private readonly TownWallet wallet=new TownWallet();
        private readonly Dictionary<object,Indoor> houses=new Dictionary<object,Indoor>();
        private Indoor indoor;
        // The room the player stands in, -1 in the open.
        private int inRoom=-1;
        private Indoor.Thing thingNear;
        private string Say(string korean,string english)=>PlayerKorean?korean:english;
        private Indoor.Room Here=>indoor!=null&&inRoom>=0&&inRoom<indoor.Rooms.Count?indoor.Rooms[inRoom]:null;
        // Which of the shops of a station somebody is at; the hall itself has none of them.
        private int StallHere=>StallOf(Here,(float)foot.Position.X,(float)foot.Position.Z);
        private static int StallOf(Indoor.Room r,float x,float z){if(r==null||r.Fit!=ShopRooms.Fit.Metro)return -1;r.Local(x,z,out float a,out float b);return ShopRooms.StallAt(a,b);}
        private ShopRooms.Fit? FitHere{get{int k=StallHere;return k>=0?ShopRooms.Stalls[k].Fit:Here?.Fit;}}
        private bool InTunnelNow=>CityActive&&spatialSession!=null&&SpatialCityScenery.InTunnel(OnFoot?foot.Position.X:DrivingCenter.x,OnFoot?footY:DrivingCenter.y,OnFoot?foot.Position.Z:DrivingCenter.z);
        private bool UnderRoof=>BusAboard||Here!=null&&Here.Fit!=ShopRooms.Fit.Roof||InTower||WayDown>.25f||InTunnelNow;
        // The drops one sees: none far below the streets, none inside tunnels, and none under a roof near the camera.
        private float RainSeen=>InTunnelNow?0:!OnFoot?weather.Rain:Below?0:weather.Rain*(1-Mathf.Clamp01((float)WayDown*1.6f));
        private float RainHeard=>InTunnelNow?weather.Rain*.12f:!OnFoot?weather.Rain:Below?0:UnderRoof?weather.Rain*.22f:weather.Rain;
        private void ShelterFromRain()
        {if(!CityActive||drivingCamera==null)RainShelter.Clear();else RainShelter.Look(transform.InverseTransformPoint(drivingCamera.transform.position),OnFoot?indoor:null);}
        private Vector3 FootStands=>new Vector3((float)foot.Position.X,(float)footY,(float)foot.Position.Z);
        private double VenueNow=>cityLife.World.Time;

        // ---- The house around the player ----

        private Indoor HouseOf(object key){if(!houses.TryGetValue(key,out var h)){h=key is SpatialCityVenues.Site s?new Indoor(s):new Indoor((SpatialCityPlaces.Place)key);houses.Add(key,h);}return h;}
        private void FindHouse()
        {
            if(Riding)return;var at=FootStands;Indoor next=null;
            // The platform reaches beyond its house.
            bool inStation=at.y<-1.5;
            if(inStation)
            {
                var station=StationAt(at.x,at.y,at.z);if(station!=null)next=HouseOf(station);
                else if(indoor?.Site?.Sunk==true&&indoor.RoomAt(at.x,at.y,at.z)>=0)next=indoor;
                else foreach(var s in SpatialCityVenues.All)if(s.Sunk&&HouseOf(s).RoomAt(at.x,at.y,at.z)>=0){next=HouseOf(s);break;}
            }
            else
            {
                foreach(var s in SpatialCityVenues.All)if(!s.Sunk&&at.x>s.GX0-3&&at.x<s.GX1+3&&at.z>s.GZ0-3&&at.z<s.GZ1+3){next=HouseOf(s);break;}
                if(next==null&&indoor?.Shop!=null&&indoor.Rooms[0].Holds(at.x,at.z,.4f))next=indoor;
                else if(next==null){var shop=SpatialCityPlaces.Near(at.x,at.z,5,p=>p.Kind==SpatialCityPlaces.Kind.Shop);if(shop!=null)next=HouseOf(shop);}
            }
            if(next!=indoor){indoor=next;footWorld.House=next;if(next?.Site?.Sort==SpatialCityVenues.Sort.Metro)CloseGates();}
            int room=indoor?.RoomAt(at.x,at.y,at.z)??-1;if(room!=inRoom){int was=inRoom;inRoom=room;if(room<0&&was>=0)LeftHouse();}
            cityView.Walker=at;if(walkTo==null)cityView.PlayersDoor=indoor?.Shop!=null&&(new Vector3(indoor.Shop.Door.x-at.x,0,indoor.Shop.Door.z-at.z)).magnitude<2.0f?indoor.Shop.Id:-1;
            float down=WayDown;if(down>0)footView.Indoors(cityView.ShopGlow*down,Mathf.Lerp(1,CityView.DayBelow,down));else footView.Indoors(UnderRoof?cityView.ShopGlow:-1,Below?CityView.DayBelow:1);
        }
        // At a door that does not open by itself they lay a hand on it and push, without any key.
        private int doorHeard=-1;
        private void PushDoor()
        {
            bool near=cityView.DoorPalm(foot.Position,out var palm,out var into,out bool left,out float ahead);if(ahead>DoorPush.From+.3f)doorHeard=-1;if(!near||Riding||cartOut||trayAt==TrayAt.Hands){footView.Press(null);return;}
            var push=new TrafficVector(into.x,into.z);bool goes=walkTo!=null||TrafficVector.Dot(TrafficVector.FromAngle(foot.Heading),push)>.3&&(footWish.Length>.1||foot.Speed>.2||footView.PressShare>0&&ahead<.75f);
            if(!goes){footView.Press(null);return;}
            footView.Press(palm,into,left||footView.RightBusy);if(ahead>0){footRun=false;if(ahead<.9f&&footWish.Length>DoorPush.Pace)footWish*=DoorPush.Pace/footWish.Length;}
            int id=cityView.PlayersDoor;if(walkTo!=null||doorHeard==id||ahead>DoorPush.Palm)return;doorHeard=id;int goods=indoor?.Shop?.Goods??-1;FootNoise(FootSound.Kind.Click,.14f);if(goods>=0&&(goods<=1||goods==5||goods==7))FootNoise(FootSound.Kind.Bell,.22f);
        }
        private void LeftHouse()
        {
            if(basket.Count>0){basket.Clear();FootNoise(FootSound.Kind.Bell,.4f);Toast(UiIcon.Warning,Say("계산하지 않은 상품은 돌려놓았습니다","Unpaid goods were put back"));}
            if(tried>=0){Dress(worn);tried=-1;Toast(UiIcon.Mark,Say("입어 본 옷을 돌려주었습니다","You gave back what you tried on"));}cartOut=false;
        }

        // ---- A panel of buttons ----

        private struct Row{public string Name,Value;public bool Plain;public Action Do;}
        private readonly List<Row> rows=new List<Row>();
        private Action panelFill;
        private bool panelStays;
        private void Panel(string title,Action fill,Action end=null)
        {
            Ask(title,k=>{if(k>=rows.Count)return;var kept=panelFill;panelStays=true;rows[k].Do?.Invoke();if(panelStays&&panelFill==kept&&InShop)Refill();},()=>{panelFill=null;end?.Invoke();});
            panelFill=fill;Refill();
        }
        private void Refill()
        {rows.Clear();panelFill();choices.Clear();foreach(var r in rows)choices.Add((r.Name,r.Value??"",r.Plain));if(choice>=choices.Count||choices[choice].Plain)choice=0;}
        private void Button(string name,string value,Action what)=>rows.Add(new Row{Name=name,Value=value,Do=what});
        private void Line(string name,string value="")=>rows.Add(new Row{Name=name,Value=value,Plain=true});
        private void ClosePanel(){panelStays=false;EndAsk();}
        private void Close(string word=null)=>Button(word??PlayerText("Place.Leave"),"",null);

        // ---- Once a frame ----

        private void VenueTick(float dt)
        {
            FindHouse();PushDoor();if(clerksOf!=null)FreeWindows();StepOrder(dt);StepClerk(dt);StepBites(dt);StepQueue();FrameMarkers.Took("house");StepTrain();FrameMarkers.Took("metro step");StepWayDown();StepTelevision();ShowCart();
            if(!InShop&&!ShopUiOpen&&!BigOpenNow&&!PhoneOut&&!DevelopmentKeys&&!mending&&Input.GetKeyDown(KeyCode.B)&&!menuCheck)OpenBag();
        }
        private static bool ExcludedNoveltyUse(ShopRooms.Use u)=>u==ShopRooms.Use.Table||u==ShopRooms.Use.Cpr||u==ShopRooms.Use.Piano||u==ShopRooms.Use.Donate||u==ShopRooms.Use.Board||u==ShopRooms.Use.Shower||u==ShopRooms.Use.Toilet||u==ShopRooms.Use.Sink;
        private Indoor.Thing FindThing()
        {
            if(indoor==null)return null;var at=FootStands;var face=new Vector3((float)Math.Cos(foot.Heading),0,(float)Math.Sin(foot.Heading));Indoor.Thing best=null;float least=float.MaxValue;
            foreach(var t in indoor.Things)
            {
                if(t.Taken||ExcludedNoveltyUse(t.What)||Math.Abs(t.At.y-at.y)>1.1f||t.Room!=inRoom&&t.Room>=0)continue;var d=t.At-at;d.y=0;float far=d.magnitude,reach=t.What==ShopRooms.Use.Staff?2.3f:t.What==ShopRooms.Use.Truck?1.4f:t.What==ShopRooms.Use.Rack?.9f:1.0f;if(far>reach)continue;
                // Asked last: it looks at everybody who eats somewhere, and a station has some hundred seats.
                if(t.What==ShopRooms.Use.Seat&&cityLife!=null&&cityLife.SeatTaken(t.At))continue;
                if(t.What==ShopRooms.Use.Staff){if(Vector3.Dot(d*-1,t.Way)<.3f||!Serves(t))continue;}if(t.What==ShopRooms.Use.Pickup&&(order==null||order.Now!=TownOrder.State.Ready))continue;if(t.What==ShopRooms.Use.Return&&trayAt!=TrayAt.Hands)continue;
                var to=t.What==ShopRooms.Use.Seat||far<.35f?t.Way*(t.What==ShopRooms.Use.Seat?0:1):d/far;float score=far-(t.What==ShopRooms.Use.Staff?1.2f:0)+(t.What==ShopRooms.Use.Seat?.25f:0)-.35f*Vector3.Dot(face,to);if(score<least){least=score;best=t;}
            }
            return best;
        }
        // Clerks who take orders: in shops all of them, in halls those by the place where food comes out.
        private bool Serves(Indoor.Thing clerk)
        {
            if(indoor.Shop!=null||indoor.Rooms[clerk.Room].Fit==ShopRooms.Fit.Metro)return true;if(TownMenus.Of(indoor.Rooms[clerk.Room].Fit)==null)return false;
            foreach(var t in indoor.Things)if(t.What==ShopRooms.Use.Pickup&&t.Room==clerk.Room&&Flat(t.At-clerk.At)<16)return true;return false;
        }
        private static float Flat(Vector3 d)=>d.x*d.x+d.z*d.z;
        private string ThingText(Indoor.Thing t)
        {
            switch(t.What)
            {
                case ShopRooms.Use.Staff:return order!=null&&order.Now==TownOrder.State.Ready&&trayAt==TrayAt.Counter?Say("음식 받기","Take your food"):MenuHere!=null?Say("직원에게 주문하기","Order from the clerk"):basket.Count>0?Say("계산하기","Pay"):Say("직원에게 말하기","Talk to the clerk");
                case ShopRooms.Use.Seat:return Say("앉기","Sit down");case ShopRooms.Use.Rack:return Say("상품 고르기","Look at the goods");case ShopRooms.Use.Kiosk:return FitHere==ShopRooms.Fit.Photo?Say("네컷 사진 찍기","Take photo strips"):Say("키오스크로 주문하기","Order at the kiosk");case ShopRooms.Use.Pickup:return Say("음식 받기","Take your food");
                case ShopRooms.Use.Return:return Say("식판 반납하기","Return the tray");case ShopRooms.Use.Checkout:return Say("계산대에서 계산하기","Pay at the till");case ShopRooms.Use.SelfCheckout:return Say("셀프 계산하기","Pay by yourself");case ShopRooms.Use.Ticket:return Say("번호표 뽑기","Take a number");
                case ShopRooms.Use.Teller:return Say("창구에서 상담하기","Go to the counter");case ShopRooms.Use.Atm:return Say("현금인출기 쓰기","Use the cash machine");case ShopRooms.Use.Desk:return Say("문의하기","Ask at the desk");case ShopRooms.Use.Reception:return Say("접수하기","Register");
                case ShopRooms.Use.Doctor:return Say("진료받기","See the doctor");case ShopRooms.Use.Medicine:return Say("약 받기","Get medicine");case ShopRooms.Use.Cpr:return Say("심폐소생술 연습하기","Practise CPR");case ShopRooms.Use.Truck:return Say("소방차 살펴보기","Look at the fire engine");
                case ShopRooms.Use.Mender:return Say("차 수리 맡기기","Have the car repaired");case ShopRooms.Use.Elevator:return Say("엘리베이터 타기","Take the lift");case ShopRooms.Use.Bed:return t.Arg==1?Say("누워서 쉬기","Lie down"):Say("잠자기","Sleep");case ShopRooms.Use.Wardrobe:return Say("옷 갈아입기","Change clothes");
                case ShopRooms.Use.Fridge:return Say("냉장고 열기","Open the fridge");case ShopRooms.Use.Tv:return Say(tvOn?"텔레비전 끄기":"텔레비전 켜기",tvOn?"Turn the television off":"Turn the television on");case ShopRooms.Use.Shower:return Say("샤워하기","Take a shower");case ShopRooms.Use.Toilet:return Say("화장실 쓰기","Use the toilet");case ShopRooms.Use.Sink:return Say("손 씻기","Wash your hands");
                case ShopRooms.Use.TopUp:return Say("교통카드 충전하기","Top up a transit card");case ShopRooms.Use.Locker:return lockerBag.Count>0?Say("보관함에서 짐 찾기","Fetch your things from the locker"):Say("물품보관함 쓰기","Use the lockers");case ShopRooms.Use.TicketMachine:return Say("승차권 사기","Buy a ticket");case ShopRooms.Use.GateIn:return Say("개찰구 들어가기","Go through the gate");case ShopRooms.Use.GateOut:return Say("개찰구 나가기","Leave through the gate");case ShopRooms.Use.Train:return TrainStands?Say("열차 타는 곳","Board here"):Say("열차 시간 보기","See when the train comes");
                case ShopRooms.Use.Piano:return Say("피아노 치기","Play the piano");case ShopRooms.Use.Donate:return Say("헌금하기","Give money");case ShopRooms.Use.Board:return Say("칠판 문제 풀기","Solve what is on the board");case ShopRooms.Use.Fitting:return Say("옷 입어 보기","Try something on");case ShopRooms.Use.Cart:return Say(cartOut?"카트 돌려놓기":"카트 꺼내기",cartOut?"Put the trolley back":"Take a trolley");
                default:return Say("살펴보기","Look");
            }
        }
        private TownItem[] MenuHere=>Here==null?null:TownMenus.Of(FitHere.Value);
        private void UseThing(Indoor.Thing t)
        {
            if(t.What!=ShopRooms.Use.Seat&&t.What!=ShopRooms.Use.Staff)Turn(t.Way);
            if(trayAt==TrayAt.Hands&&t.What!=ShopRooms.Use.Seat&&t.What!=ShopRooms.Use.Return){Toast(UiIcon.Mark,Say("먼저 식판을 내려놓으세요","Put the tray down first"));return;}
            switch(t.What)
            {
                case ShopRooms.Use.Seat:SitOn(t);break;case ShopRooms.Use.Kiosk:if(!menuCheck)OpenKioskUi(t);else if(FitHere==ShopRooms.Fit.Photo){StartCoroutine(Fade(Say("네컷 사진을 찍어 출력했습니다","You took and printed photo strips"),2.2f,()=>{if(Afford(4000,Say("네컷 사진","Photo strips")))bag.Add(TownMenus.Shelf(42,ShopRooms.Fit.Photo)[2]);},FootSound.Kind.Click));}else OrderPanel(MenuHere,Say("키오스크 주문","Kiosk"),t,false);break;case ShopRooms.Use.Staff:Clerk(t);break;case ShopRooms.Use.Pickup:TakeTray();break;case ShopRooms.Use.Return:ReturnTray();break;
                case ShopRooms.Use.Rack:ShelfPanel(t);break;case ShopRooms.Use.Checkout:PayBasket(false);break;case ShopRooms.Use.SelfCheckout:PayBasket(true);break;case ShopRooms.Use.Ticket:TakeNumber();break;case ShopRooms.Use.Teller:Teller(t);break;case ShopRooms.Use.Atm:CashMachine();break;
                case ShopRooms.Use.Reception:Reception();break;case ShopRooms.Use.Doctor:Doctor(t);break;case ShopRooms.Use.Medicine:Medicine();break;case ShopRooms.Use.Desk:DeskPanel();break;case ShopRooms.Use.Cpr:cprSince=0;cprBeats.Clear();cprOn=true;break;case ShopRooms.Use.Truck:TruckPanel();break;
                case ShopRooms.Use.Mender:GarageDesk();break;case ShopRooms.Use.Elevator:Lift();break;case ShopRooms.Use.Bed:Sleep(t);break;case ShopRooms.Use.Wardrobe:WardrobePanel(false);break;case ShopRooms.Use.Fitting:WardrobePanel(true);break;case ShopRooms.Use.Fridge:FridgePanel();break;
                case ShopRooms.Use.Tv:tvOn=!tvOn;FootNoise(FootSound.Kind.Click,.25f);break;case ShopRooms.Use.Shower:StartCoroutine(Fade(Say("따뜻한 물로 씻었습니다","A warm shower"),2.2f,null,FootSound.Kind.Hiss));break;
                case ShopRooms.Use.Toilet:StartCoroutine(Fade(Say("개운합니다","That is better"),1.4f,null,FootSound.Kind.Hiss));break;case ShopRooms.Use.Sink:reachFor=1.6f;FootNoise(FootSound.Kind.Hiss,.3f);Toast(UiIcon.Mark,Say("손을 씻었습니다","Clean hands"));break;
                case ShopRooms.Use.TopUp:CardPanel();break;case ShopRooms.Use.Locker:LockerPanel();break;case ShopRooms.Use.TicketMachine:TicketPanel();break;case ShopRooms.Use.GateIn:Gate(t,true);break;case ShopRooms.Use.GateOut:Gate(t,false);break;case ShopRooms.Use.Train:TrainPanel(t);break;case ShopRooms.Use.Piano:PianoPanel();break;case ShopRooms.Use.Donate:DonatePanel();break;case ShopRooms.Use.Board:BoardPanel();break;
                case ShopRooms.Use.Cart:cartOut=!cartOut;FootNoise(FootSound.Kind.Tin,.3f);break;
            }
        }

        // ---- Money ----

        private bool Afford(int won,string at)
        {
            if(!wallet.Pay(won)){Toast(UiIcon.Warning,Say("잔액이 부족합니다","Not enough money"));return false;}
            if(won==0)return true;spent+=won;FootNoise(FootSound.Kind.Paid,.30f);Toast(UiIcon.Mark,PlayerText("Place.Card")+"  "+at+"  "+Won(won)+"  ·  "+Say("잔액","balance")+" "+Won(wallet.Account));return true;
        }

        // ---- Orders and food ----

        private enum TrayAt { None, Counter, Clerk, Hands, Table }
        private TownOrder order;
        private TrayAt trayAt;
        private Vector3 orderAt,orderWay;
        private Indoor orderHouse;
        private GameObject tray;
        private readonly List<Transform> dishes=new List<Transform>();
        private readonly Dictionary<TownItem.Look,Mesh> foodMeshes=new Dictionary<TownItem.Look,Mesh>();
        private Mesh trayMesh,spoonMesh,cartMesh,bagMesh;
        private readonly Mesh[] televisionMeshes=new Mesh[4];
        private bool OrderOpen=>order!=null&&order.Now!=TownOrder.State.Eaten;
        private void OrderPanel(TownItem[] menu,string title,Indoor.Thing at,bool table,Action end=null)
        {
            if(menu==null)return;if(order!=null&&order.Now!=TownOrder.State.Choosing&&trayAt!=TrayAt.None||order!=null&&order.Now==TownOrder.State.Cooking){Toast(UiIcon.Mark,Say("먼저 주문한 음식이 있습니다","You already have an order"));end?.Invoke();return;}
            var mine=new TownOrder{AtTable=table};Panel(title,()=>
            {
                foreach(var item in menu){int n=mine.Count(item);var it=item;Button(item.Name(PlayerKorean)+(n>0?" ×"+n:""),Won(item.Won),()=>{if(!mine.Add(it))Toast(UiIcon.Mark,Say("한 번에 여섯 가지까지 됩니다","Six at a time"));else FootNoise(FootSound.Kind.Click,.2f);});}
                if(!table)Button(Say("먹는 곳","Where"),mine.ToGo?Say("포장","To go"):Say("매장","Here"),()=>mine.ToGo=!mine.ToGo);if(mine.Items.Count>0){Button(Say("하나 빼기","One less"),"",()=>mine.Remove());Button(Say("결제하기","Pay"),Won(mine.Sum),()=>PlaceOrder(mine,at));}
                if(mine.Items.Count>0)Line(Say("담은 음식 ","Dishes ")+mine.Items.Count,Won(mine.Sum));Close();
            },end);
        }
        private void PlaceOrder(TownOrder mine,Indoor.Thing at,bool cash=false)
        {
            if(!mine.Place(wallet,VenueNow,cash)){Toast(UiIcon.Warning,cash?Say("현금이 부족합니다","Not enough cash"):Say("잔액이 부족합니다","Not enough money"));return;}spent+=mine.Sum;FootNoise(FootSound.Kind.Paid,.3f);DropTray();order=mine;orderHouse=indoor;
            // Where it will stand: at the counter for food, or before the clerk who took the order.
            Indoor.Thing where=null;float best=float.MaxValue;foreach(var t in indoor.Things)if((t.What==ShopRooms.Use.Pickup||t.What==ShopRooms.Use.Staff)&&indoor.Rooms[t.Room].Fit!=ShopRooms.Fit.Home){float d=Flat(t.At-at.At)+(t.Room==at.Room&&(StallHere<0||StallOf(indoor.Rooms[t.Room],t.At.x,t.At.z)==StallHere)?0:2000)+(t.What==ShopRooms.Use.Staff?1000:0);if(d<best){best=d;where=t;}}
            orderAt=where==null?at.At+Vector3.up*1.05f:where.What==ShopRooms.Use.Pickup?where.At+where.Way*.82f+Vector3.up*1.06f:where.At+where.Way*.62f+Vector3.up*1.02f;orderWay=where?.Way??at.Way;
            Toast(UiIcon.Mark,Say("주문번호 ","Order ")+mine.Number+"  ·  "+(mine.AtTable?Say("자리로 가져다드립니다","It will be brought to you"):Say("음식이 나오면 불러 드립니다","You will be called")));ClosePanel();
        }
        private void StepOrder(float dt)
        {
            if(order==null)return;if(trayAt!=TrayAt.Hands&&orderHouse!=null&&indoor!=orderHouse&&Flat(orderAt-FootStands)>40*40){DropTray();order=null;return;}
            if(order.Step(VenueNow))
            {
                if(order.ToGo||order.AtTable&&clerkBusy==false&&seatOn!=null&&SendFood()){}
                FootNoise(FootSound.Kind.Bell,.32f);if(trayAt==TrayAt.None){LayTray();trayAt=TrayAt.Counter;order.AtTable=false;Toast(UiIcon.Mark,order.Number+Say("번 손님, 음식 나왔습니다",": your food is ready"));}
            }
            if(tray==null)return;if(trayAt==TrayAt.Counter){tray.transform.localPosition=orderAt;tray.transform.localRotation=Quaternion.LookRotation(new Vector3(orderWay.x,0,orderWay.z));}
            else if(trayAt==TrayAt.Hands){tray.transform.localPosition=footView.InFront(new Vector3(0,1.0f,.40f));tray.transform.localRotation=Quaternion.LookRotation(new Vector3((float)Math.Cos(foot.Heading),0,(float)Math.Sin(foot.Heading)));}
        }
        private void LayTray()
        {
            if(tray!=null)Destroy(tray);dishes.Clear();tray=RoomThing("Tray",order.ToGo?BagMesh():TrayMesh());if(order.ToGo)return;int n=order.Items.Count;
            for(int i=0;i<n;i++){var d=RoomThing("Dish",FoodMesh(order.Items[i].Shape)).transform;d.SetParent(tray.transform,false);d.localPosition=DishAt(i,n);dishes.Add(d);}
        }
        private static Vector3 DishAt(int i,int n)=>n==1?new Vector3(0,.012f,0):n==2?new Vector3(-.09f+.18f*i,.012f,0):new Vector3((i%3-1)*.135f,.012f,n<=3?0:i<3?.065f:-.075f);
        private void DropTray(){if(tray!=null)Destroy(tray);tray=null;dishes.Clear();trayAt=TrayAt.None;held=null;if(heldThing!=null)Destroy(heldThing);heldThing=null;}
        private void TakeTray()
        {
            if(order==null||trayAt!=TrayAt.Counter)return;reachFor=.7f;FootNoise(FootSound.Kind.Tin,.2f);
            if(order.ToGo){foreach(var i in order.Items)bag.Add(i);DropTray();order=null;Toast(UiIcon.Mark,Say("포장한 음식을 가방에 넣었습니다 · B 키로 꺼내 먹기","In your bag · B to eat it"));return;}
            order.Serve();trayAt=TrayAt.Hands;Toast(UiIcon.Mark,Say("식판을 들고 빈자리에 앉으세요","Take a seat with your tray"));
        }
        private void ReturnTray(){if(trayAt!=TrayAt.Hands)return;DropTray();order=null;FootNoise(FootSound.Kind.Tin,.34f);Toast(UiIcon.Mark,Say("식판을 반납했습니다","Tray returned"));}
        private void Clerk(Indoor.Thing t)
        {
            var stations=SpatialCityScenery.Guests;
            for(int i=0;i<stations.Count;i++)
            {
                if(!stations[i].Staff || (stations[i].Position-t.At).sqrMagnitude>.36f)continue;
                var worker=cityLife.FindStaffByGuest(i);
                if(!cityLife.CanServe(worker)||worker.Staff.Scripted)
                {
                    Toast(UiIcon.Mark,Say("현재 응대 가능한 직원이 없습니다","No clerk is available right now"));
                    return;
                }
                break;
            }
            var to=t.At-FootStands;Turn(new Vector3(to.x,0,to.z));if(FitHere==ShopRooms.Fit.Metro){TicketOffice();return;}if(order!=null&&order.Now==TownOrder.State.Ready&&trayAt==TrayAt.Counter){TakeTray();return;}
            if(!menuCheck){OpenClerkRpg(t);return;}
            if(MenuHere!=null){Toast(UiIcon.Mark,Say("직원: 주문하시겠어요?","Clerk: what would you like?"));OrderPanel(MenuHere,Say("점원에게 주문","Order"),t,false);return;}
            if(basket.Count>0){PayBasket(false);return;}
            switch(FitHere){case ShopRooms.Fit.Hair:WardrobePanel(true);return;case ShopRooms.Fit.Lobby:Toast(UiIcon.Mark,Say("위층은 입주자만 올라갈 수 있습니다","Only for those who work upstairs"));return;case ShopRooms.Fit.Laundry:StartCoroutine(Fade(Say("옷을 깨끗이 세탁했습니다","Your clothes are clean"),2,()=>Afford(6000,Say("세탁","Laundry")),FootSound.Kind.Hiss));return;}
            Toast(UiIcon.Mark,FitHere==ShopRooms.Fit.Desk||FitHere==ShopRooms.Fit.Optician?Say("직원: 예약하시면 자세히 상담해 드릴게요","Clerk: make an appointment and we will help you"):Say("직원: 천천히 둘러보세요","Clerk: have a look around"));
        }

        // ---- On a chair, and eating ----

        private Indoor.Thing seatOn;
        private float seatShare;
        private bool seatDown,eats,prays;
        private TrafficVector seatFrom;
        private double seatTurned;
        private void SitOn(Indoor.Thing t){seatOn=t;seatDown=true;seatShare=0;seatFrom=foot.Position;seatTurned=foot.Heading;eats=false;prays=false;}
        private bool SeatStep(float dt,bool pressed)
        {
            if(seatOn==null)return false;float want=(float)footWish.Length;footWish=default;footRun=false;
            if(seatDown&&seatShare>=1)
            {
                if(want>.4f){seatDown=false;eats=false;}
                else if(pressed)
                {
                    if(trayAt==TrayAt.Table&&order!=null&&order.Now==TownOrder.State.Served)eats=!eats;
                    else if(seatOn.Arg==1&&indoor?.Site?.Sort==SpatialCityVenues.Sort.Church)prays=!prays;
                    else if(CanCall)CallClerk();else seatDown=false;
                }
            }
            seatShare=Mathf.MoveTowards(seatShare,seatDown?1:0,dt/1.05f);float k=seatShare*seatShare*(3-2*seatShare);var way=new TrafficVector(seatOn.Way.x,seatOn.Way.z).Normalized;var place=new TrafficVector(seatOn.At.x,seatOn.At.z)+way*.05;
            foot.Position=foot.Before=seatFrom+(place-seatFrom)*k;foot.Heading=foot.HeadingBefore=seatTurned+Math.IEEERemainder(way.Angle-seatTurned,2*Math.PI)*Math.Min(1,k*1.6);foot.Velocity=default;foot.Speed=foot.SpeedBefore=0;footView.Seat=seatShare;footView.Stoop=prays?24:0;
            if(seatDown&&seatShare>=1&&trayAt==TrayAt.Hands)PutTray();
            if(!seatDown&&seatShare<=0)
            {
                // Whoever has eaten takes the tray along; a meal that is not finished as well.
                if(trayAt==TrayAt.Table&&order!=null){trayAt=TrayAt.Hands;Toast(UiIcon.Mark,Say("식판은 반납하는 곳에 돌려주세요","Please return the tray"));}
                seatOn=null;footView.Seat=0;prays=false;
            }
            return true;
        }
        private void PutTray()
        {
            Indoor.Thing table=null;float best=1.5f*1.5f;foreach(var t in indoor.Things)if(t.What==ShopRooms.Use.Table&&t.Room==seatOn.Room&&Math.Abs(t.At.y-seatOn.At.y)<1.2f){float d=Flat(t.At-seatOn.At);if(d<best&&Vector3.Dot(t.At-seatOn.At,seatOn.Way)>0){best=d;table=t;}}
            var p=table!=null?Vector3.Lerp(new Vector3(seatOn.At.x,0,seatOn.At.z),new Vector3(table.At.x,0,table.At.z),.80f)+Vector3.up*(table.At.y+.012f):new Vector3(seatOn.At.x,seatOn.At.y+.60f,seatOn.At.z)+seatOn.Way*.34f;
            if(order.Now==TownOrder.State.Ready)order.Serve();trayAt=TrayAt.Table;tray.transform.localPosition=p;tray.transform.localRotation=Quaternion.LookRotation(new Vector3(seatOn.Way.x,0,seatOn.Way.z));FootNoise(FootSound.Kind.Tin,.18f);eats=false;
        }
        // One bite: down to the dish, up to the mouth, and back. The same for a snack out of the bag, standing or at the wheel.
        private const float BiteLong=1.75f;
        private float biteTime=-1;
        private int biteTurn,biteOf=-1;
        private TownOrder snack;
        private TownItem held;
        private GameObject heldThing;
        private int mealsEaten;
        private void Hold(TownItem item,bool spoon)
        {
            if(held==item&&heldThing!=null)return;if(heldThing!=null)Destroy(heldThing);held=item;heldThing=item==null?null:RoomThing("In the hand",spoon?SpoonMesh():FoodMesh(item.Shape));
        }
        private void StepBites(float dt)
        {
            var meal=snack??(eats&&trayAt==TrayAt.Table?order:null);
            if(meal==null){if(biteTime>=0&&snack==null){biteTime=-1;Hold(null,false);if(OnFoot)placeAim=null;}return;}
            if(biteTime<0){biteOf=meal.Next(biteTurn++);if(biteOf<0){eats=false;return;}biteTime=0;}
            var item=meal.Items[biteOf];float was=biteTime;biteTime+=dt;if(biteHeld)biteTime=Mathf.Min(biteTime,BiteLong*.6f);float t=biteTime/BiteLong;bool sits=OnFoot&&seatOn!=null;Hold(item,item.Bowl&&snack==null);
            var mouth=sits?new Vector3(.05f,1.10f,.20f):new Vector3(.055f,1.475f,.165f);var rest=snack!=null?new Vector3(.19f,1.08f,.29f):new Vector3(.12f,.86f,.42f);
            if(snack==null&&tray!=null){var d=dishes[biteOf].position;var l=transform.InverseTransformPoint(d);var from=footView.InFront(Vector3.zero);var turn=Quaternion.Inverse(Quaternion.LookRotation(seatOn.Way));rest=turn*(l-from)+Vector3.up*.05f;}
            float up=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.22f)/.25f))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.68f)/.26f)));if(OnFoot)placeAim=Vector3.Lerp(rest,mouth,up);carBite=up;
            if(was/BiteLong<.56f&&t>=.56f){meal.Bite(biteOf);if(item.Shape==TownItem.Look.Cola||item.Shape==TownItem.Look.Beer)FootNoise(FootSound.Kind.Hiss,.10f);else FootNoise(FootSound.Kind.Soft,.12f);}
            // It gets smaller in the hand and on the tray.
            float left=meal.Left(biteOf);Vector3 Size(float k)=>item.Drunk?Vector3.one:item.Bowl?new Vector3(1,Mathf.Max(.45f,k),1):Vector3.one*(.35f+.65f*k);
            if(snack==null&&biteOf<dishes.Count){bool lifted=!item.Bowl&&t>.18f&&t<.94f&&(left>0||item.Drunk);dishes[biteOf].localScale=Size(left);if(dishes[biteOf].gameObject.activeSelf==(lifted||left<=0&&!item.Bowl&&!item.Drunk))dishes[biteOf].gameObject.SetActive(!(lifted||left<=0&&!item.Bowl&&!item.Drunk));if(heldThing!=null)heldThing.SetActive(item.Bowl?t>.05f&&t<.97f:lifted);}
            if(heldThing!=null&&footView!=null){footView.Palm(out var palm,out var ahead);heldThing.transform.localPosition=palm+(OnFoot?Vector3.down*.02f:Vector3.zero);heldThing.transform.localRotation=Quaternion.LookRotation(ahead);if(snack!=null||!item.Bowl){heldThing.transform.localScale=Size(left);if(left<=0&&!item.Drunk&&heldThing.activeSelf)heldThing.SetActive(false);}}
            if(biteTime<BiteLong)return;biteTime=-1;
            if(meal.Now==TownOrder.State.Eaten)
            {
                mealsEaten++;eats=false;Hold(null,false);if(OnFoot)placeAim=null;carBite=0;Toast(UiIcon.Mark,Nourish(item));
                if(snack!=null)snack=null;
            }
        }
        private float carBite;
        // For pictures: stays at the mouth.
        private bool biteHeld;
        // The hand of the driver goes to the mouth with what is eaten at the wheel.
        private void EatAtWheel(ref DriverBody body)
        {
            if(snack==null)return;body.Touch=1;var eye=DriverSeat.Middle;var mouth=eye+new Vector3(.05f,-.17f,.24f);var rest=eye+new Vector3(.24f,-.30f,.34f);body.Screen=Vector3.Lerp(rest,mouth,carBite)-new Vector3(-.055f,-.045f,-.165f);
        }

        // ---- The clerk comes to the table ----

        private int clerkGuest=-1,clerkRoom,clerkStep;
        private Vector3 clerkHome,clerkAt;
        private double clerkFacing,clerkStride;
        private List<Vector3> clerkWay;
        private Action clerkThere;
        private bool clerkBusy,clerkCarries;
        private const float ClerkPace=1.35f;
        private bool CanCall=>order==null&&seatOn!=null&&seatOn.Room>=0&&MenuHere!=null&&TableBy(seatOn)&&indoor.Site!=null&&indoor.Site.Design.Food&&!clerkBusy;
        private bool TableBy(Indoor.Thing seat){foreach(var t in indoor.Things)if(t.What==ShopRooms.Use.Table&&t.Room==seat.Room&&Flat(t.At-seat.At)<1.7f)return true;return false;}
        private bool FindClerk(out Indoor.Thing clerk)
        {
            clerk=null;float best=float.MaxValue;foreach(var t in indoor.Things)if(t.What==ShopRooms.Use.Staff&&t.Room==seatOn.Room&&Flat(t.At-seatOn.At)<best){best=Flat(t.At-seatOn.At);clerk=t;}if(clerk==null)return false;
            clerkGuest=-1;var all=SpatialCityScenery.Guests;float near=.6f;for(int i=0;i<all.Count;i++)if(all[i].Staff){float d=(all[i].Position-clerk.At).magnitude;if(d<near){near=d;clerkGuest=i;clerkHome=all[i].Position;clerkFacing=all[i].Heading;}}
            if(clerkGuest>=0){var live=cityLife?.FindStaffByGuest(clerkGuest);if(live==null||!cityLife.CanServe(live)||live.Staff.Scripted)return false;
                clerkHome=new Vector3((float)live.Position.X,(float)live.High,(float)live.Position.Z);clerkFacing=live.Heading;}
            return clerkGuest>=0;
        }
        private bool SendClerk(Action there)
        {
            if(!FindClerk(out _))return false;var way=indoor.Route(seatOn.Room,clerkHome,seatOn.At+Vector3.Cross(Vector3.up,seatOn.Way)*.55f);if(way==null||way.Count==0)return false;
            clerkRoom=seatOn.Room;clerkWay=way;clerkStep=0;clerkAt=clerkHome;clerkStride=0;clerkThere=there;clerkBusy=true;return true;
        }
        private void CallClerk()
        {
            FootNoise(FootSound.Kind.Bell,.22f);var seat=seatOn;Toast(UiIcon.Mark,Say("직원을 불렀습니다","The clerk is coming"));
            void Open()=>OrderPanel(MenuHere,Say("직원: 주문하시겠어요?","Clerk: what would you like?"),seat,true,SendHome);if(!SendClerk(Open))return;
        }
        private bool SendFood()
        {
            if(!SendClerk(()=>{clerkCarries=false;if(order!=null&&trayAt==TrayAt.Clerk&&seatOn!=null){PutTray();Toast(UiIcon.Mark,Say("직원: 맛있게 드세요","Clerk: enjoy your meal"));}else if(trayAt==TrayAt.Clerk){trayAt=TrayAt.Counter;}SendHome();}))return false;
            LayTray();trayAt=TrayAt.Clerk;clerkCarries=true;return true;
        }
        private void SendHome()
        {
            if(!clerkBusy)return;var way=indoor?.Route(clerkRoom,clerkAt,clerkHome);clerkThere=()=>{cityView.FreeGuest(clerkGuest);clerkBusy=false;};if(way==null||way.Count==0){clerkThere();clerkThere=null;return;}clerkWay=way;clerkWay.Add(clerkHome);clerkStep=0;
        }
        private void StepClerk(float dt)
        {
            if(!clerkBusy)return;if(orderHouse!=null&&indoor==null){FreeClerk();return;}
            if(clerkWay!=null&&clerkStep<clerkWay.Count)
            {
                var d=clerkWay[clerkStep]-clerkAt;d.y=0;float far=d.magnitude,step=ClerkPace*dt;if(far>.02f){double to=Math.Atan2(d.z,d.x);clerkFacing+=Math.IEEERemainder(to-clerkFacing,2*Math.PI)*Math.Min(1,dt*8);}
                if(far<=step){clerkAt=new Vector3(clerkWay[clerkStep].x,clerkAt.y,clerkWay[clerkStep].z);clerkStep++;}else clerkAt+=d*(step/far);clerkStride+=step/FootPose.Cycle(ClerkPace);
                cityView.SendGuest(clerkGuest,new CityView.Errand{At=clerkAt,Heading=clerkFacing,Stride=clerkStride,Speed=ClerkPace});
                if(clerkStep>=clerkWay.Count){var there=clerkThere;clerkWay=null;var me=FootStands-clerkAt;clerkFacing=Math.Atan2(me.z,me.x);cityView.SendGuest(clerkGuest,new CityView.Errand{At=clerkAt,Heading=clerkFacing});clerkThere=null;there?.Invoke();}
            }
            if(clerkCarries&&tray!=null){var ahead=new Vector3((float)Math.Cos(clerkFacing),0,(float)Math.Sin(clerkFacing));tray.transform.localPosition=clerkAt+ahead*.40f+Vector3.up*1.02f;tray.transform.localRotation=Quaternion.LookRotation(ahead);}
        }
        private void FreeClerk(){if(clerkGuest>=0)cityView?.FreeGuest(clerkGuest);clerkBusy=clerkCarries=false;clerkWay=null;clerkThere=null;if(trayAt==TrayAt.Clerk)trayAt=TrayAt.Counter;}

        // ---- Shelves, basket and bag ----

        private readonly List<TownItem> basket=new List<TownItem>(),bag=new List<TownItem>();
        private bool cartOut;
        private GameObject cart;
        private int BasketMost=>cartOut?30:10;
        private int BasketSum{get{int won=0;foreach(var i in basket)won+=i.Won;return won;}}
        private bool HasTill{get{foreach(var t in indoor.Things)if(t.What==ShopRooms.Use.Checkout||t.What==ShopRooms.Use.SelfCheckout||t.What==ShopRooms.Use.Staff&&indoor.Shop!=null)return true;return false;}}
        private void ShelfPanel(Indoor.Thing t)
        {
            var goods=TownMenus.Shelf(t.Arg,FitHere.Value);if(indoor.Site!=null&&(indoor.Site.Sort==SpatialCityVenues.Sort.School||indoor.Site.Sort==SpatialCityVenues.Sort.Middle||indoor.Site.Sort==SpatialCityVenues.Sort.High||indoor.Site.Sort==SpatialCityVenues.Sort.University)){Toast(UiIcon.Mark,Say("책을 꺼내 읽었습니다","You read for a while"));reachFor=1.2f;return;}
            Panel(Say("진열대","Shelf"),()=>
            {
                foreach(var g in goods){var item=g;int n=0;foreach(var b in basket)if(b==item)n++;Button(g.Name(PlayerKorean)+(n>0?" ×"+n:""),Won(g.Won),()=>{if(basket.Count>=BasketMost){Toast(UiIcon.Mark,Say("더 담을 수 없습니다","The basket is full"));return;}basket.Add(item);reachFor=.6f;FootNoise(FootSound.Kind.Soft,.16f);});}
                if(basket.Count>0){Button(Say("마지막 상품 빼기","Put the last back"),"",()=>basket.RemoveAt(basket.Count-1));if(!HasTill)Button(Say("계산하기","Pay"),Won(BasketSum),()=>PayBasket(false));Line(Say("장바구니 ","Basket ")+basket.Count,Won(BasketSum));}Close(Say("그만 보기","Done"));
            });
        }
        private void PayBasket(bool self)
        {
            if(tried>=0){Panel(Say("입어 본 옷","What you are wearing"),()=>{Button(Say("구입하기","Buy it"),Won(59000),()=>{if(Afford(59000,Say("옷","Clothes"))){worn=tried;tried=-1;ClosePanel();}});Close();});return;}
            if(basket.Count==0){Toast(UiIcon.Mark,Say("계산할 상품이 없습니다","Nothing to pay for"));return;}
            Panel(self?Say("셀프 계산대","Self checkout"):Say("계산대","Till"),()=>
            {
                Button(Say("카드로 결제","Pay by card"),Won(BasketSum),()=>{int n=basket.Count;if(!Afford(BasketSum,Say("상품 ","Goods ")+n))return;bag.AddRange(basket);basket.Clear();ClosePanel();});
                Button(Say("현금으로 결제","Pay in cash"),Won(wallet.Cash),()=>{if(!wallet.PayCash(BasketSum)){Toast(UiIcon.Warning,Say("현금이 부족합니다","Not enough cash"));return;}FootNoise(FootSound.Kind.Paid,.3f);bag.AddRange(basket);basket.Clear();ClosePanel();});
                var seen=new List<TownItem>();foreach(var i in basket)if(!seen.Contains(i)&&seen.Count<7){seen.Add(i);int n=0;foreach(var q in basket)if(q==i)n++;Line(i.Name(PlayerKorean)+" ×"+n,Won(i.Won*n));}Line(Say("합계","Sum"),Won(BasketSum));Close();
            });
        }
        private void ShowCart()
        {
            if(cartOut&&cart==null){if(cartMesh==null)cartMesh=CartShape();cart=RoomThing("Trolley",cartMesh);}if(cart==null)return;if(cart.activeSelf!=cartOut)cart.SetActive(cartOut);if(!cartOut)return;
            cart.transform.localPosition=footView.InFront(new Vector3(0,0,.78f));cart.transform.localRotation=Quaternion.LookRotation(new Vector3((float)Math.Cos(foot.Heading),0,(float)Math.Sin(foot.Heading)));if(reachFor<=0&&!InShop)placeAim=new Vector3(.18f,1.02f,.34f);
        }

        // ---- Bank, hospital, police ----

        private int queueNumber,queueDesk=-1;
        private double queueAt;
        private Indoor queueHouse;
        private bool prescribed,insured;
        private void TakeNumber()
        {
            if(queueHouse==indoor&&queueNumber>0){Toast(UiIcon.Mark,Say("대기번호 ","Number ")+queueNumber);return;}
            queueNumber=20+(int)(VenueNow*7)%70;queueDesk=-1;queueHouse=indoor;queueAt=VenueNow+6+queueNumber%5;reachFor=.8f;FootNoise(FootSound.Kind.Click,.25f);Toast(UiIcon.Mark,Say("대기번호 ","Number ")+queueNumber+Say(" · 잠시 앉아 기다리세요"," · please take a seat"));
        }
        private void StepQueue()
        {
            if(queueNumber==0||queueDesk>=0||VenueNow<queueAt)return;if(queueHouse!=indoor){if(VenueNow>queueAt+120)queueNumber=0;return;}
            bool sick=indoor.Site?.Sort==SpatialCityVenues.Sort.Hospital;queueDesk=queueNumber%(sick?2:3);FootNoise(FootSound.Kind.Bell,.32f);Toast(UiIcon.Mark,queueNumber+Say("번 손님, ",": ")+(sick?Say("진료실 ","room "):Say("창구 ","counter "))+(queueDesk+1)+Say("번으로 오세요"," please"));
        }
        private bool Called(int desk)
        {
            if(queueHouse!=indoor||queueNumber==0){Toast(UiIcon.Mark,indoor.Site?.Sort==SpatialCityVenues.Sort.Hospital?Say("먼저 접수해 주세요","Please register first"):Say("먼저 번호표를 뽑아 주세요","Please take a number first"));return false;}
            if(queueDesk<0){Toast(UiIcon.Mark,Say("아직 차례가 아닙니다 · ","Not your turn yet · ")+queueNumber+Say("번","")) ;return false;}
            if(desk!=queueDesk){Toast(UiIcon.Mark,(queueDesk+1)+Say("번으로 가 주세요"," is yours"));return false;}return true;
        }
        private void Teller(Indoor.Thing t)
        {
            if(!Called(t.Arg))return;Panel(Say("벡터은행 창구","Vector Bank counter"),()=>
            {
                foreach(int won in new[]{100000,500000}){int w=won;Button(Say("현금 찾기","Withdraw"),Won(w),()=>Money(wallet.Withdraw(w)));}Button(Say("현금 모두 맡기기","Pay in all cash"),Won(wallet.Cash),()=>Money(wallet.Deposit(wallet.Cash)));
                Button(Say("대출받기","Borrow"),Won(1000000),()=>Money(wallet.Borrow(1000000)));if(wallet.Loan>0)Button(Say("대출 갚기","Pay back"),Won(wallet.Loan),()=>Money(wallet.Repay()>0));MoneyLines();Close();
            },()=>{queueNumber=0;queueDesk=-1;});
        }
        private void CashMachine()=>Panel("ATM",()=>{foreach(int won in new[]{10000,50000,100000,300000}){int w=won;Button(Say("찾기","Withdraw"),Won(w),()=>Money(wallet.Withdraw(w)));}Button(Say("입금","Pay in"),Won(wallet.Cash),()=>Money(wallet.Deposit(wallet.Cash)));MoneyLines();Close();});
        private void Money(bool done){if(done)FootNoise(FootSound.Kind.Paid,.28f);else Toast(UiIcon.Warning,Say("처리할 수 없습니다","That is not possible"));}
        private void MoneyLines(){Line(Say("계좌","Account"),Won(wallet.Account));Line(Say("현금","Cash"),Won(wallet.Cash));if(wallet.Loan>0)Line(Say("대출","Loan"),Won(wallet.Loan));}
        private void Reception()
        {
            if(queueHouse==indoor&&queueNumber>0){Toast(UiIcon.Mark,Say("접수되었습니다 · 대기번호 ","Registered · number ")+queueNumber);return;}
            Panel(Say("접수·수납","Reception"),()=>{Button(Say("진료 접수","Register"),Won(5000),()=>{if(!Afford(5000,Say("진료비","Consultation")))return;ClosePanel();TakeNumber();});Close();});
        }
        private void Medicine(){if(!prescribed){Toast(UiIcon.Mark,Say("처방전이 필요합니다","You need a prescription"));return;}if(!Afford(4500,Say("처방약","Medicine")))return;prescribed=false;bag.Add(Prescription);reachFor=.8f;}
        private void DeskPanel()
        {
            var sort=indoor.Site?.Sort;if(sort==SpatialCityVenues.Sort.Metro){TicketOffice();return;}
            if(sort==SpatialCityVenues.Sort.Police)
            {
                Panel(Say("경찰서 민원실","Police desk"),()=>
                {
                    int broken=0;foreach(var w in Damage(out _))if(w.Id!="Check")broken++;Button(Say("교통사고 접수","Report an accident"),insured?Say("접수됨","Done"):"",()=>{if(broken==0){Toast(UiIcon.Mark,Say("경찰: 차에 이상이 없습니다","Officer: your car is fine"));return;}insured=true;Toast(UiIcon.Mark,Say("사고 확인서를 받았습니다 · 수리비의 절반을 보험이 냅니다","Accident report · insurance pays half of the repair"));ClosePanel();});
                    Button(Say("분실물 찾기","Lost property"),"",()=>{if(lostTaken){Toast(UiIcon.Mark,Say("맡겨진 물건이 없습니다","Nothing of yours"));return;}lostTaken=true;wallet.Deposit(0);bag.Add(FoundUmbrella);Toast(UiIcon.Mark,Say("우산을 찾아 가방에 넣었습니다","Your lost umbrella is in the bag"));ClosePanel();});
                    Button(Say("병원 가는 길","Way to the hospital"),"",()=>{ClosePanel();if(TownGoal("Hospital",out var at))GuideTo(at);});Button(Say("역 가는 길","Way to the station"),"",()=>{ClosePanel();if(TownGoal("Metro",out var at))GuideTo(at);});Close();
                });return;
            }
            if(sort==SpatialCityVenues.Sort.Bank){Panel(Say("대출 상담","Loans"),()=>{Button(Say("대출받기","Borrow"),Won(1000000),()=>Money(wallet.Borrow(1000000)));Button(Say("갚기","Pay back"),Won(wallet.Loan),()=>Money(wallet.Repay()>0));MoneyLines();Close();});return;}
            Toast(UiIcon.Mark,sort==SpatialCityVenues.Sort.Fire?Say("소방관: 긴급 출동 대기 중입니다","Fire fighter: standing by for emergency dispatch"):Say("관리실: 엘리베이터는 안쪽에 있습니다","Porter: the lift is at the back"));
        }
        private bool lostTaken;

        // ---- Fire station: thirty presses at the right pace, here ten ----

        private bool cprOn;
        private float cprSince;
        private readonly List<float> cprBeats=new List<float>();
        private bool CprStep(float dt,bool pressed)
        {
            if(!cprOn)return false;float want=(float)footWish.Length;footWish=default;footRun=false;cprSince+=dt;footView.Stoop=52;float push=cprBeats.Count==0?1:Mathf.Clamp01(cprSince/.25f);placeAim=new Vector3(.02f,.30f+.10f*push,.55f);
            if(want>.4f||cprSince>6){cprOn=false;placeAim=null;return true;}if(!pressed)return true;FootNoise(FootSound.Kind.Click,.3f);if(cprBeats.Count>0||cprSince>0)cprBeats.Add(cprSince);cprSince=0;
            if(cprBeats.Count<11)return true;float sum=0;for(int i=1;i<cprBeats.Count;i++)sum+=cprBeats[i];float pace=60*(cprBeats.Count-1)/Mathf.Max(.1f,sum);cprOn=false;placeAim=null;
            Toast(UiIcon.Mark,Say("1분에 ","")+pace.ToString("0")+Say("회 · "," a minute · ")+(pace<95?Say("조금 더 빠르게","a little faster"):pace>125?Say("조금 더 천천히","a little slower"):Say("정확한 속도입니다","just right")));return true;
        }
        private void TruckPanel()=>Panel(Say("소방차","Fire engine"),()=>{Button(Say("사이렌 울려 보기","Sound the siren"),"",()=>StartCoroutine(Siren()));Button(Say("장비 보기","Equipment"),"",()=>Toast(UiIcon.Mark,Say("호스 200 m · 사다리 8 m · 물 3,000 L","Hose 200 m · ladder 8 m · water 3,000 L")));Close();});
        private System.Collections.IEnumerator Siren(){for(int i=0;i<8;i++){Note(i%2==0?9:5,.5f);yield return new WaitForSeconds(.42f);}}

        // ---- Garage ----

        private void GarageDesk(){Damage(out bool here);if(here)Estimate();else Toast(UiIcon.Engine,Say("정비소 앞마당에 차를 세워 주세요","Park your car in front of the garage"));}

        // ---- Lifts, homes ----

        private string fadeText;
        private System.Collections.IEnumerator Fade(string text,float wait,Action middle,FootSound.Kind? sound=null)
        {
            mending=true;fadeText=text;for(float t=0;t<.45f;t+=Time.unscaledDeltaTime){mendDark=t/.45f;yield return null;}mendDark=1;middle?.Invoke();if(sound.HasValue)FootNoise(sound.Value,.35f);for(float t=0;t<wait;t+=Mathf.Min(.1f,Time.unscaledDeltaTime))yield return null;
            for(float t=0;t<.5f;t+=Time.unscaledDeltaTime){mendDark=1-t/.5f;yield return null;}mendDark=0;mending=false;fadeText=null;
        }
        private void Appear(Vector3 at,Vector3 way)
        {
            if(foot==null)return;
            foot.Position=foot.Before=new TrafficVector(at.x,at.z);footY=at.y;foot.Heading=foot.HeadingBefore=Math.Atan2(way.z,way.x);foot.Velocity=default;foot.Speed=foot.SpeedBefore=0;footCamera.Behind(foot.Heading);footView?.Settle();FindHouse();
        }
        private void Lift()
        {
            var stops=new List<(string Name,int Floor,Indoor.Thing At)>();
            foreach(var t in indoor.Things)if(t.What==ShopRooms.Use.Elevator&&!stops.Exists(q=>q.At.Room==t.Room))
            {
                var r=indoor.Rooms[t.Room];
                stops.Add((r.Fit==ShopRooms.Fit.Home?Say("우리 집","Home"):Say("1층","Ground floor"),r.Fit==ShopRooms.Fit.Home?6:1,t));
            }
            int upper=indoor.Rooms.Count>1&&indoor.Rooms[1].Down?1:-1;
            int hereFloor=inRoom>=0&&inRoom<indoor.Rooms.Count?(indoor.Rooms[inRoom].Fit==ShopRooms.Fit.Home?6:inRoom==1&&upper>0?2:1):1;
            FootNoise(FootSound.Kind.Click,.22f);
            Panel(Say("엘리베이터","Lift"),()=>
            {
                foreach(var s in stops)
                {
                    var stop=s;
                    if(stop.At.Room==inRoom)Line(Say("지금 있는 층","Current floor"),stop.Name+$" ({stop.Floor}F)");
                    else Button(stop.Name,stop.Floor+"F",()=>Ride(hereFloor,stop.Floor,stop.At.At,stop.At.Way*-1));
                }
                if(upper>0&&inRoom==0){var r=indoor.Rooms[1];Button(Say("2층 푸드코트","Food court"),"2F",()=>Ride(hereFloor,2,r.At(ShopRooms.StairWide+1.2f,r.D-4.4f),r.Turn(Vector3.back)));}
                Close();
            });
            void Ride(int from,int to,Vector3 at,Vector3 way){ClosePanel();StartCoroutine(RideIndoorLift(from,to,at,way));}
        }
        private System.Collections.IEnumerator RideIndoorLift(int from,int to,Vector3 at,Vector3 way)
        {
            mending=true;
            try
            {
                FootNoise(FootSound.Kind.Click,.25f);
                string dir=to>from?Say("올라가는 중","Going up"):Say("내려가는 중","Going down");
                fadeText=Say("문이 닫힙니다","Doors closing");
                for(float t=0;t<.35f;t+=Time.unscaledDeltaTime){mendDark=t/.35f;yield return null;}
                mendDark=1;
                if(foot==null)yield break;
                int step=to>from?1:-1,floors=Math.Abs(to-from);
                float perFloor=Mathf.Clamp(1.6f/Math.Max(1,floors),.26f,.65f);
                HumLift(.65f,new Vector3((float)foot.Position.X,(float)footY+1.5f,(float)foot.Position.Z));
                for(int f=from;;f+=step)
                {
                    fadeText=$"{dir}  ·  {f}F";
                    if(f==to)break;
                    for(float t=0;t<perFloor;t+=Mathf.Min(.1f,Time.unscaledDeltaTime))yield return null;
                    if(foot==null)yield break;
                }
                HumLift(0);if(foot==null)yield break;
                Appear(at,way);FootNoise(FootSound.Kind.Bell,.38f);
                fadeText=Say($"{to}층에 도착했습니다",$"Arrived at {to}F");
                for(float t=0;t<.35f;t+=Mathf.Min(.1f,Time.unscaledDeltaTime))yield return null;
                for(float t=0;t<.45f;t+=Time.unscaledDeltaTime){mendDark=1-t/.45f;yield return null;}
            }
            finally
            {
                HumLift(0);mendDark=0;mending=false;fadeText=null;
            }
        }
        private void Sleep(Indoor.Thing t)
        {
            if(t.Arg==1){StartCoroutine(Fade(Say("잠시 누워 쉬었습니다","A short rest"),1.8f,()=>wounds.Rest(15)));return;}
            Panel(Say("침대","Bed"),()=>{Button(Say("아침까지 자기","Sleep till morning"),"07:00",()=>{ClosePanel();StartCoroutine(Fade(Say("푹 자고 아침이 되었습니다","Good morning"),2.4f,()=>{wounds.Rest(Wounds.Night);SetHour(7);}));});Button(Say("저녁까지 낮잠","Nap till evening"),"18:30",()=>{ClosePanel();StartCoroutine(Fade(Say("저녁이 되었습니다","It is evening"),2,()=>{wounds.Rest(Wounds.Night*.5);SetHour(18.5);}));});Close();});
        }
        private int worn=CityView.PlayersOwn,tried=-1;
        private static readonly int[] Looks={10,4,17,2,8,13,21,6};
        private void WardrobePanel(bool shop)
        {
            if(tried<0)worn=footFigure;var people=CityView.Figures();if(people==null)return;Panel(shop?Say("입어 보기","Try on"):Say("옷장","Wardrobe"),()=>
            {
                for(int i=0;i<Looks.Length;i++){int look=Looks[i]%people.People.Length;Button(Say("옷차림 ","Look ")+(i+1),look==footFigure?Say("입고 있음","On"):"",()=>{if(look==footFigure)return;Dress(look);if(shop)tried=look==worn?-1:look;else worn=look;FootNoise(FootSound.Kind.Soft,.2f);});}
                if(shop&&tried>=0)Line(Say("계산대에서 구입할 수 있습니다","Buy it at the till"),Won(59000));Close();
            });
        }
        private void FridgePanel()=>Panel(Say("냉장고","Fridge"),()=>{foreach(var i in TownMenus.Fridge){var item=i;Button(i.Name(PlayerKorean),Say("꺼내기","Take"),()=>{if(bag.Count>=24)return;bag.Add(item);reachFor=.6f;Toast(UiIcon.Mark,item.Name(PlayerKorean)+Say(" · B 키로 먹기"," · B to eat"));});}Close();});
        private bool tvOn;
        private readonly GameObject[] televisions=new GameObject[4];
        private void StepTelevision()
        {
            bool on=tvOn&&FitHere==ShopRooms.Fit.Home;int show=on?(int)(VenueNow/2.4)%4:-1;
            for(int i=0;i<4;i++)
            {
                if(show==i&&televisions[i]==null){if(televisionMeshes[i]==null){var b=new Inks();b.Picture(new Vector3(-.72f,.58f,0),new Vector3(-.72f,1.37f,0),new Vector3(.72f,1.37f,0),new Vector3(.72f,.58f,0),Vector3.forward,42,i,2,2.1f);televisionMeshes[i]=b.Make("Television");}televisions[i]=RoomThing("Television",televisionMeshes[i]);}
                if(televisions[i]==null)continue;if(televisions[i].activeSelf!=(show==i))televisions[i].SetActive(show==i);if(show!=i)continue;var r=Here;televisions[i].transform.localPosition=r.At(r.W-.3f-.03f,3.4f);televisions[i].transform.localRotation=Quaternion.LookRotation(r.Turn(Vector3.left));
            }
        }

        // ---- Station ----

        private bool ticket;
        private bool ticketUsed;
        // A card one fills with money and holds to the gate; below zero for those who have none.
        private const int Fare=1500,CardPrice=3000,CardMost=200000;
        private int transitCard=-1;
        private readonly List<TownItem> lockerBag=new List<TownItem>();
        private void CardChoices()
        {
            if(transitCard<0){Button(Say("교통카드 구입","Buy a transit card"),Won(CardPrice),()=>{if(!Afford(CardPrice,Say("교통카드","Transit card")))return;transitCard=0;reachFor=.7f;});return;}
            foreach(int won in new[]{5000,10000,30000,50000}){int w=won;Button(Say("충전","Top up"),Won(w),()=>{if(transitCard+w>CardMost){Toast(UiIcon.Mark,Say("더 충전할 수 없습니다","The card is full"));return;}if(!Afford(w,Say("교통카드 충전","Card top-up")))return;transitCard+=w;reachFor=.7f;});}
            Line(Say("교통카드 잔액","On the card"),Won(transitCard));
        }
        private void CardPanel()=>Panel(Say("교통카드 충전기","Transit cards"),()=>{CardChoices();Close();});
        private void TicketOffice()=>Panel(Say("역무원: 무엇을 도와드릴까요?","Staff: how can I help you?"),()=>
        {
            Button(Say("1회용 승차권","Single ticket"),Won(Fare),()=>{if(ticket){Toast(UiIcon.Mark,Say("승차권이 있습니다","You have a ticket"));return;}if(!Afford(Fare,Say("승차권","Ticket")))return;ticket=true;ticketUsed=false;reachFor=.8f;});CardChoices();
            Button(Say("출구 안내","Which exit?"),"",()=>{ClosePanel();Toast(UiIcon.Mark,Say("역무원: 출구는 모두 ","Staff: there are ")+(SpatialCityEntrances.Of(indoor.Site)?.Exits.Count??2)+Say("곳입니다. 노란 표지판을 따라가세요"," exits. Follow the yellow signs"));});Close();
        });
        private void LockerPanel()=>Panel(Say("물품보관함","Lockers"),()=>
        {
            if(lockerBag.Count>0)Button(Say("짐 찾기","Fetch your things"),lockerBag.Count.ToString(),()=>{bag.AddRange(lockerBag);lockerBag.Clear();reachFor=.8f;FootNoise(FootSound.Kind.Tin,.3f);Toast(UiIcon.Mark,Say("짐을 가방에 넣었습니다","Your things are back in the bag"));ClosePanel();});
            else Button(Say("가방의 물건 맡기기","Leave what is in your bag"),Won(2000),()=>{if(bag.Count==0){Toast(UiIcon.Mark,Say("가방이 비어 있습니다","Your bag is empty"));return;}if(!Afford(2000,Say("보관함","Locker")))return;lockerBag.AddRange(bag);bag.Clear();if(umbrellaUsed!=null&&umbrellaUsed!=OwnUmbrella)umbrellaUsed=null;reachFor=.8f;FootNoise(FootSound.Kind.Tin,.3f);ClosePanel();});Close();
        });
        private void TicketPanel()=>Panel(Say("승차권 발매기","Ticket machine"),()=>{Button(Say("1회용 승차권","Single ticket"),Won(1500),()=>{if(ticket){Toast(UiIcon.Mark,Say("승차권이 있습니다","You have a ticket"));return;}if(!Afford(1500,Say("승차권","Ticket")))return;ticket=true;ticketUsed=false;reachFor=.8f;ClosePanel();});Close();});

        // ---- Church and school ----

        private readonly Dictionary<int,AudioClip> notes=new Dictionary<int,AudioClip>();
        private void Note(int step,float gain)
        {
            if(soundMuted||Application.isBatchMode)return;FootNoise(FootSound.Kind.Soft,.001f);if(footVoice==null)return;if(!notes.TryGetValue(step,out var clip)||clip==null)
            {const int rate=24000;var data=new float[(int)(rate*1.1f)];double f=261.63*Math.Pow(2,new[]{0,2,4,5,7,9,11,12,14,16}[step]/12.0);for(int i=0;i<data.Length;i++){double t=i/(double)rate;data[i]=(float)((Math.Sin(2*Math.PI*f*t)+.4*Math.Sin(4*Math.PI*f*t)*Math.Exp(-2*t)+.2*Math.Sin(6*Math.PI*f*t)*Math.Exp(-4*t))*.3*Math.Exp(-3.2*t)*Math.Min(1,t*200));}clip=AudioClip.Create("Note",data.Length,1,rate,false);clip.SetData(data,0);notes[step]=clip;}
            footVoice.PlayOneShot(clip,gain);
        }
        private void PianoPanel()=>Panel(Say("피아노","Piano"),()=>{string[] k={"도","레","미","파","솔","라","시","도"},e={"C","D","E","F","G","A","B","C"};for(int i=0;i<8;i++){int n=i;Button(Say(k[i],e[i]),i==7?"↑":"",()=>{Note(n,.6f);reachFor=.35f;});}Close();});
        private void DonatePanel()=>Panel(Say("헌금함","Offertory box"),()=>{foreach(int won in new[]{1000,5000,10000}){int w=won;Button(Say("현금","Cash"),Won(w),()=>{if(!wallet.PayCash(w)){Toast(UiIcon.Warning,Say("현금이 부족합니다","Not enough cash"));return;}reachFor=.7f;Toast(UiIcon.Mark,Say("감사합니다","Thank you"));});}Line(Say("가진 현금","Cash"),Won(wallet.Cash));Close();});
        private int solved;
        private void BoardPanel()
        {
            var d=new System.Random(Environment.TickCount);bool hard=indoor.Site?.Sort==SpatialCityVenues.Sort.University||indoor.Site?.Sort==SpatialCityVenues.Sort.High;int a=d.Next(hard?12:3,hard?25:13),b=d.Next(hard?6:3,hard?16:13),right=hard?a*b:a+b,at=d.Next(4);var answers=new int[4];for(int i=0;i<4;i++)answers[i]=right+(i-at)*(hard?b:1+d.Next(1,3));
            for(int i=0;i<4;i++)if(i!=at&&answers[i]==right)answers[i]+=17;
            Panel(a+(hard?" × ":" + ")+b+" = ?",()=>{for(int i=0;i<4;i++){int n=i;Button(answers[i].ToString(),"",()=>{bool good=answers[n]==right;if(good)solved++;reachFor=.8f;FootNoise(good?FootSound.Kind.Bell:FootSound.Kind.Tin,.25f);Toast(good?UiIcon.Mark:UiIcon.Warning,good?Say("정답입니다 · 맞힌 문제 ","Right · solved ")+solved:Say("다시 생각해 보세요","Think again"));if(good)ClosePanel();});}Close();});
        }

        // ---- By car: order, pay, fetch ----

        private DriveThru drive;
        private DriveThru.Stop driveAt;
        private SpatialCityVenues.Site driveSite;
        private GameObject driveBag;
        // True when the key was for the lane.
        private bool UpdateDriveThru(bool pressed)
        {
            driveAt=DriveThru.Stop.None;if((!CityActive||cityLife==null)&&spatialSession!=null&&!OnFoot&&BagAlone(pressed))return true;if(!CityActive||cityLife==null||spatialSession==null||OnFoot)return false;float dt=Mathf.Min(Time.deltaTime,.1f);StepBites(dt);StepWindows(dt);ShowBag();
            var center=spatialSession.Center;driveSite=null;foreach(var s in SpatialCityVenues.All)if(s.Lot&&center.x>s.GX0-1&&center.x<s.Kerb+.5f&&center.z>s.GZ0-1&&center.z<s.GZ1+1)driveSite=s;
            if(drive!=null&&(driveSite!=drive.Site)&&Flat(drive.Site.OnLot(12,0)-center)>60*60)drive=null;
            if(InShop){Choose(pressed);return true;}
            if(Input.GetKeyDown(KeyCode.B)&&!menuCheck&&SpatialSpeed<25){OpenBag();return true;}
            if(driveSite==null)return false;if(drive==null||drive.Site!=driveSite)drive=new DriveThru{Site=driveSite};drive.Order?.Step(VenueNow);
            if(SpatialSpeed>.35f)return false;driveAt=DriveThru.Where(driveSite,center,spatialSession.Heading);if(!pressed||driveAt==DriveThru.Stop.None)return false;FootNoise(FootSound.Kind.Bell,.2f);
            switch(driveAt)
            {
                case DriveThru.Stop.Order:
                    if(drive.Order!=null&&drive.Order.Items.Count>0){Toast(UiIcon.Mark,Say("주문했습니다. 앞으로 이동해 주세요","You have ordered. Please drive on"));return true;}
                    var mine=new TownOrder{ToGo=true};Panel(Say("드라이브스루: 주문 도와드리겠습니다","Drive-thru: your order, please"),()=>
                    {
                        foreach(var item in TownMenus.Burger){var it=item;int n=mine.Count(item);Button(item.Name(PlayerKorean)+(n>0?" ×"+n:""),Won(item.Won),()=>{if(mine.Add(it))FootNoise(FootSound.Kind.Click,.2f);});}
                        if(mine.Items.Count>0){Button(Say("하나 빼기","One less"),"",()=>mine.Remove());Button(Say("주문 끝내기","That is all"),Won(mine.Sum),()=>{drive.Order=mine;drive.Next=DriveThru.Stop.Pay;Toast(UiIcon.Mark,Say("다음 창구에서 계산해 주세요","Please pay at the next window"));ClosePanel();});Line(Say("담은 음식 ","Dishes ")+mine.Items.Count,Won(mine.Sum));}Close();
                    });break;
                case DriveThru.Stop.Pay:
                    if(drive.Order==null){Toast(UiIcon.Mark,Say("먼저 메뉴판 앞에서 주문해 주세요","Please order at the board first"));break;}if(drive.Order.Now!=TownOrder.State.Choosing){Toast(UiIcon.Mark,Say("계산했습니다. 다음 창구에서 받아 주세요","Paid. Fetch it at the next window"));break;}
                    Panel(Say("계산 창구","Pay here"),()=>{Button(Say("카드 결제","Pay by card"),Won(drive.Order.Sum),()=>{int won=drive.Order.Sum;if(!drive.Order.Place(wallet,VenueNow)){Toast(UiIcon.Warning,Say("잔액이 부족합니다","Not enough money"));return;}spent+=won;FootNoise(FootSound.Kind.Paid,.3f);drive.Next=DriveThru.Stop.Fetch;habits.Touch();Toast(UiIcon.Mark,Say("감사합니다. 다음 창구에서 받아 주세요","Thank you. Fetch it at the next window"));ClosePanel();});Button(Say("주문 취소","Cancel"),"",()=>{drive.Order=null;drive.Next=DriveThru.Stop.Order;ClosePanel();});Line(Say("합계","Sum"),Won(drive.Order.Sum));Close();});break;
                default:
                    if(drive.Order==null||drive.Order.Now==TownOrder.State.Choosing){Toast(UiIcon.Mark,Say("먼저 주문과 계산을 해 주세요","Please order and pay first"));break;}
                    if(drive.Order.Now==TownOrder.State.Cooking){Toast(UiIcon.Mark,Say("거의 다 됐습니다 · ","Almost ready · ")+Math.Ceiling(drive.Order.ReadyAt-VenueNow).ToString("0")+Say("초"," s"));break;}
                    foreach(var i in drive.Order.Items)bag.Add(i);habits.Touch();driveMeals++;drive=null;handing=carBag?0:1.1f;carBag=true;Toast(UiIcon.Mark,Say("주문하신 음식입니다 · B 키로 차에서 먹을 수 있습니다","Here you are · B to eat in the car"));break;
            }
            return true;
        }
        // The clerks at the windows look at the driver, hold out the reader for the card and then the bag.
        private sealed class WindowClerk{public int Guest=-1;public double Facing;public float Reach,Talks;public bool Here;public GameObject Thing;}
        private readonly WindowClerk[] windowClerks={new WindowClerk(),new WindowClerk()};
        private SpatialCityVenues.Site clerksOf;
        private float handing;
        private Mesh readerMesh;
        private Mesh ReaderMesh(){if(readerMesh==null){var b=new Inks();b.Box(43,-.042f,.042f,-.03f,.012f,-.085f,.085f);b.Box(28,-.034f,.034f,.012f,.015f,.015f,.075f);readerMesh=b.Make("Card reader");}return readerMesh;}
        private void StepWindows(float dt)
        {
            handing=Mathf.Max(0,handing-dt);if(clerksOf!=driveSite){FreeWindows();clerksOf=driveSite;}if(driveSite==null||cityView==null)return;var car=spatialSession.Center;var stands=SpatialSpeed>.35f?DriveThru.Stop.None:DriveThru.Where(driveSite,car,spatialSession.Heading);
            for(int k=0;k<2;k++)
            {
                bool pay=k==0;var c=windowClerks[k];var at=driveSite.Booth(pay);var outward=SpatialCityVenues.Site.BoothOut(pay);
                if(c.Guest<0){var all=SpatialCityScenery.Guests;for(int i=0;i<all.Count;i++)if(all[i].Staff&&Flat(all[i].Position-at)<.01f){c.Guest=i;c.Facing=all[i].Heading;}if(c.Guest<0)continue;}
                var guest=SpatialCityScenery.Guests[c.Guest];var to=car-at;bool here=stands==(pay?DriveThru.Stop.Pay:DriveThru.Stop.Fetch),near=Flat(to)<49;if(here&&!c.Here)c.Talks=3.2f;c.Here=here;c.Talks=Mathf.Max(0,c.Talks-dt);
                double look=near?Math.Atan2(to.z,to.x):guest.Heading;look=guest.Heading+Math.Max(-.6,Math.Min(.6,Math.IEEERemainder(look-guest.Heading,2*Math.PI)));c.Facing+=Math.IEEERemainder(look-c.Facing,2*Math.PI)*Math.Min(1,dt*4);
                bool gives=pay?here&&drive?.Order!=null&&drive.Order.Now==TownOrder.State.Choosing&&drive.Order.Items.Count>0:handing>.6f||here&&drive?.Order!=null&&drive.Order.Now==TownOrder.State.Ready;
                c.Reach=Mathf.MoveTowards(c.Reach,gives?1:0,dt*1.8f);float share=c.Reach*c.Reach*(3-2*c.Reach);var right=Vector3.Cross(Vector3.up,outward);
                if(!here && c.Reach<=0 && c.Talks<=0 && !gives)
                {
                    cityView.FreeGuest(c.Guest);
                    if(c.Thing!=null)c.Thing.SetActive(false);
                    continue;
                }
                cityView.SendGuest(c.Guest,new CityView.Errand{At=guest.Position,Heading=c.Facing,Kind=c.Talks>0?TownPeople.Kind.Talk:TownPeople.Kind.Idle,Hand=guest.Position+outward*.66f+right*.12f+Vector3.up*1.38f,Reach=share});
                bool shown=(gives||pay&&c.Reach>.25f||!pay&&handing>0)&&cityView.GuestPalm(c.Guest,out _);if(shown&&c.Thing==null)c.Thing=RoomThing(pay?"Card reader":"Paper bag",pay?ReaderMesh():BagMesh());if(c.Thing==null)continue;if(c.Thing.activeSelf!=shown)c.Thing.SetActive(shown);if(!shown)continue;
                cityView.GuestPalm(c.Guest,out var palm);var turn=Quaternion.LookRotation(outward);if(pay){c.Thing.transform.localPosition=palm+Vector3.up*.04f;c.Thing.transform.localRotation=turn;continue;}
                var place=palm-Vector3.up*.29f;
                // The driver takes it in through the window.
                if(handing>0&&handing<.6f&&carView!=null){SeatBag(out var seat,out var seated);float t=1-handing/.6f;t=t*t*(3-2*t);place=Vector3.Lerp(place,seat,t)+Vector3.up*(.22f*Mathf.Sin(t*Mathf.PI));turn=Quaternion.Slerp(turn,seated,t);}
                c.Thing.transform.localPosition=place;c.Thing.transform.localRotation=turn;
            }
        }
        private void FreeWindows()
        {
            foreach(var c in windowClerks){if(c.Guest>=0)cityView?.FreeGuest(c.Guest);c.Guest=-1;c.Reach=c.Talks=0;c.Here=false;if(c.Thing!=null)c.Thing.SetActive(false);}clerksOf=null;handing=0;
        }
        private void SeatBag(out Vector3 at,out Quaternion turn){carView.Cabin(out at,out turn);at+=turn*new Vector3(.38f,.53f,.10f);}
        private int driveMeals;
        private bool carBag;
        // The bag stands on the seat beside the driver.
        private void ShowBag()
        {
            bool shown=carBag&&bag.Count>0&&carView!=null&&handing<=0;if(bag.Count==0)carBag=false;if(!shown){if(driveBag!=null&&driveBag.activeSelf)driveBag.SetActive(false);return;}
            if(driveBag==null)driveBag=RoomThing("Paper bag",BagMesh());if(!driveBag.activeSelf)driveBag.SetActive(true);SeatBag(out var at,out var turn);driveBag.transform.localPosition=at;driveBag.transform.localRotation=turn;
        }

        // ---- Shapes: small things out of the colours of Goods.png, lit like the rooms ----

        private sealed class Inks
        {
            private readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>(),u=new List<Vector3>();private readonly List<int> t=new List<int>();
            private static Vector3 Ink(int i)=>new Vector3(7/8f+(i%8+.5f)/64,1-7/8f-(i/8+.5f)/64,0);
            public void Add(int ink,MapBuilder b){var m=b.ToMesh();int first=v.Count;var at=Ink(ink);for(int i=0;i<m.Vertices.Length;i++){v.Add(m.Vertices[i]);n.Add(m.Normals[i]);u.Add(new Vector3(at.x,at.y,.95f+.30f*m.Normals[i].y+.08f*m.Normals[i].x));}foreach(int i in m.High)t.Add(first+i);}
            public void Box(int ink,float x0,float x1,float y0,float y1,float z0,float z1){var b=new MapBuilder();b.Box(x0,x1,y0,y1,z0,z1,true);Add(ink,b);}
            // Something that gives light by itself.
            public void Glow(int ink,float x0,float x1,float y0,float y1,float z0,float z1,float light){int first=u.Count;Box(ink,x0,x1,y0,y1,z0,z1);for(int i=first;i<u.Count;i++)u[i]=new Vector3(u[i].x,u[i].y,light);}
            public void Rod(int ink,Vector3 a,Vector3 c,float ra,float rb,int sides=14){var b=new MapBuilder();b.Rod(a,c,ra,rb,sides);Add(ink,b);}
            // Part i of n by n of a cell; the corners from the lower left upwards and round.
            public void Picture(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 way,int cell,int i,int parts,float light)
            {
                float s=1f/(8*parts),u0=cell%8/8f+i%parts*s+.001f,v0=1-cell/8/8f-(i/parts+1)*s+.001f,u1=u0+s-.002f,v1=v0+s-.002f;var m=new MapBuilder();m.Quad(a,b,c,d,way,new Vector3(u0,v0,light),new Vector3(u0,v1,light),new Vector3(u1,v1,light),new Vector3(u1,v0,light));
                var q=m.ToMesh();int first=v.Count;v.AddRange(q.Vertices);n.AddRange(q.Normals);u.AddRange(q.Uv);foreach(int k in q.High)t.Add(first+k);
            }
            public Mesh Make(string name){var m=new Mesh{name=name};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,u);m.SetTriangles(t,0);m.RecalculateBounds();return m;}
        }
        private GameObject RoomThing(string name,Mesh mesh)
        {
            var g=new GameObject(name);g.transform.SetParent(transform,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=cityView?.RoomLook!=null?cityView.RoomLook:PlaceMaterial("Plain food",new Color(.8f,.6f,.4f),.3f,0);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;venueThings.Add(g);return g;
        }
        private readonly List<GameObject> venueThings=new List<GameObject>();
        private Mesh TrayMesh(){if(trayMesh==null){var b=new Inks();b.Box(9,-.21f,.21f,0,.010f,-.15f,.15f);foreach(float s in new[]{-1f,1f}){b.Box(8,s*.21f-.006f,s*.21f+.006f,0,.026f,-.156f,.156f);b.Box(8,-.21f,.21f,0,.026f,s*.15f-.006f,s*.15f+.006f);}b.Box(0,-.19f,-.08f,.010f,.012f,-.13f,-.02f);trayMesh=b.Make("Tray");}return trayMesh;}
        private Mesh SpoonMesh(){if(spoonMesh==null){var b=new Inks();b.Rod(43,new Vector3(0,0,-.05f),new Vector3(-.02f,.02f,.09f),.004f,.004f,6);b.Rod(43,new Vector3(-.02f,.016f,.105f),new Vector3(-.02f,.026f,.105f),.012f,.018f,10);spoonMesh=b.Make("Spoon");}return spoonMesh;}
        private Mesh BagMesh(){if(bagMesh==null){var b=new Inks();b.Box(10,-.11f,.11f,0,.27f,-.07f,.07f);b.Box(16,-.112f,.112f,.10f,.17f,-.072f,.072f);b.Box(9,-.105f,.105f,.27f,.30f,-.03f,.03f);bagMesh=b.Make("Paper bag");}return bagMesh;}
        private Mesh CartShape(){var b=new Inks();b.Box(44,-.25f,.25f,.16f,.20f,-.42f,.42f);b.Box(43,-.25f,.25f,.45f,.47f,-.42f,.42f);foreach(float s in new[]{-1f,1f}){for(int i=0;i<4;i++)b.Box(43,s*.25f-.006f,s*.25f+.006f,.52f+i*.12f,.535f+i*.12f,-.42f,.42f);for(int i=0;i<4;i++)b.Box(43,-.25f,.25f,.52f+i*.12f,.535f+i*.12f,s*.42f-.006f,s*.42f+.006f);foreach(float z in new[]{-.4f,.4f}){b.Rod(43,new Vector3(s*.25f,.2f,z),new Vector3(s*.25f,.92f,z),.009f,.009f,6);b.Rod(7,new Vector3(s*.21f-.014f,.055f,z*.9f),new Vector3(s*.21f+.014f,.055f,z*.9f),.055f,.055f,12);}}b.Box(16,-.26f,.26f,.99f,1.03f,-.47f,-.43f);return b.Make("Trolley");}
        private Mesh FoodMesh(TownItem.Look look)
        {
            if(foodMeshes.TryGetValue(look,out var known)&&known!=null)return known;var b=new Inks();Vector3 V(float y,float x=0,float z=0)=>new Vector3(x,y,z);
            void Bowl(int outside,int rim,int picture){b.Rod(outside,V(0),V(.045f),.040f,.066f,20);b.Rod(rim,V(.045f),V(.050f),.068f,.068f,20);b.Picture(new Vector3(-.058f,.0515f,-.058f),new Vector3(-.058f,.0515f,.058f),new Vector3(.058f,.0515f,.058f),new Vector3(.058f,.0515f,-.058f),Vector3.up,54,picture,2,1.15f);}
            switch(look)
            {
                case TownItem.Look.Burger:b.Rod(17,V(0),V(.018f),.046f,.050f,18);b.Rod(8,V(.018f),V(.034f),.050f,.050f,18);b.Rod(19,V(.034f),V(.038f),.051f,.051f,4);b.Rod(21,V(.038f),V(.045f),.054f,.052f,14);b.Rod(16,V(.045f),V(.051f),.046f,.046f,18);b.Rod(17,V(.051f),V(.070f),.051f,.046f,18);b.Rod(17,V(.070f),V(.083f),.046f,.022f,18);break;
                case TownItem.Look.Fries:b.Box(16,-.035f,.035f,0,.07f,-.018f,.018f);for(int i=0;i<12;i++)b.Box(19,-.031f+i%6*.0105f,-.024f+i%6*.0105f,.03f,.095f+(i*7%5)*.007f,-.012f+i/6*.014f,-.005f+i/6*.014f);break;
                case TownItem.Look.Cola:b.Rod(16,V(0),V(.115f),.028f,.038f,18);b.Rod(0,V(.115f),V(.121f),.040f,.040f,18);b.Rod(0,V(.121f),V(.165f,.012f),.0035f,.0035f,6);break;
                case TownItem.Look.Coffee:b.Rod(0,V(0),V(.10f),.027f,.038f,18);b.Rod(8,V(.03f),V(.075f),.0315f,.0365f,18);b.Rod(7,V(.10f),V(.109f),.040f,.037f,18);break;
                case TownItem.Look.Beer:b.Rod(40,V(0),V(.12f),.036f,.038f,18);b.Rod(1,V(.12f),V(.145f),.039f,.036f,18);b.Rod(43,V(.035f,.06f),V(.10f,.06f),.008f,.008f,8);break;
                case TownItem.Look.Water:b.Rod(52,V(0),V(.13f),.030f,.030f,16);b.Rod(28,V(.05f),V(.09f),.0305f,.0305f,16);b.Rod(52,V(.13f),V(.155f),.030f,.013f,16);b.Rod(0,V(.155f),V(.17f),.014f,.014f,12);break;
                case TownItem.Look.Ice:b.Rod(9,V(0),V(.075f),.006f,.027f,14);b.Rod(1,V(.075f),V(.10f),.032f,.028f,14);b.Rod(1,V(.10f),V(.125f),.026f,.004f,14);break;
                case TownItem.Look.Cake:b.Rod(0,V(0),V(.006f),.062f,.065f,20);b.Box(10,-.035f,.035f,.006f,.022f,-.028f,.028f);b.Box(1,-.035f,.035f,.022f,.030f,-.028f,.028f);b.Box(10,-.035f,.035f,.030f,.044f,-.028f,.028f);b.Box(0,-.036f,.036f,.044f,.054f,-.029f,.029f);b.Rod(16,V(.054f),V(.069f),.009f,.005f,10);break;
                case TownItem.Look.Bread:for(int i=-3;i<=3;i++){float r=.026f-.0045f*Math.Abs(i);b.Rod(i%2==0?17:9,new Vector3(i*.017f-.009f,.026f,.0014f*i*i),new Vector3(i*.017f+.009f,.026f,.0014f*i*i),r,r,10);}break;
                case TownItem.Look.Stew:Bowl(7,47,0);break;case TownItem.Look.Rice:Bowl(43,43,1);break;case TownItem.Look.Noodles:Bowl(0,28,2);break;
                case TownItem.Look.Gimbap:for(int i=0;i<5;i++){float x=(i-2)*.024f;b.Rod(7,new Vector3(x-.010f,.022f,0),new Vector3(x+.010f,.022f,0),.022f,.022f,14);b.Rod(0,new Vector3(x-.0106f,.022f,0),new Vector3(x+.0106f,.022f,0),.018f,.018f,14);b.Rod(17,new Vector3(x-.0112f,.022f,0),new Vector3(x+.0112f,.022f,0),.008f,.008f,10);}break;
                case TownItem.Look.Chicken:b.Rod(0,V(0),V(.008f),.068f,.072f,20);for(int i=0;i<6;i++){double a=i*1.05;var p=new Vector3((float)Math.Cos(a)*.034f,.010f+(i%2)*.012f,(float)Math.Sin(a)*.034f);b.Rod(i%2==0?17:9,p,p+new Vector3(.012f,.026f,.004f),.019f,.013f,9);}break;
                case TownItem.Look.Fruit:b.Rod(16,V(0),V(.022f),.018f,.036f,14);b.Rod(16,V(.022f),V(.045f),.036f,.036f,14);b.Rod(16,V(.045f),V(.066f),.036f,.016f,14);b.Rod(8,V(.060f),V(.082f,.004f),.003f,.002f,5);break;
                case TownItem.Look.Snack:b.Box(17,-.055f,.055f,0,.15f,-.018f,.018f);b.Box(19,-.05f,.05f,.05f,.11f,-.0195f,.0195f);break;
                case TownItem.Look.Medicine:b.Box(0,-.03f,.03f,0,.045f,-.012f,.012f);b.Box(21,-.031f,.031f,.012f,.028f,-.013f,.013f);break;
                case TownItem.Look.Book:b.Box(27,-.055f,.055f,0,.005f,-.078f,.078f);b.Box(1,-.050f,.052f,.005f,.024f,-.074f,.074f);b.Box(27,-.055f,.055f,.024f,.029f,-.078f,.078f);b.Box(27,-.057f,-.050f,0,.029f,-.078f,.078f);b.Box(18,-.034f,.034f,.029f,.0302f,.016f,.046f);break;
                case TownItem.Look.Cloth:b.Box(25,-.10f,.10f,0,.018f,-.12f,.12f);b.Box(26,-.098f,.098f,.018f,.036f,-.118f,.118f);b.Box(25,-.096f,.096f,.036f,.052f,-.116f,.116f);b.Box(0,-.040f,.040f,.052f,.057f,.070f,.112f);break;
                case TownItem.Look.Flowers:b.Rod(12,V(0),V(.17f),.012f,.058f,14);b.Rod(16,V(.050f),V(.066f),.029f,.033f,14);for(int i=0;i<9;i++){double a=i*2.4;float r=i==0?0:i<4?.026f:.052f,y=.17f+(i<4?.034f:.010f);var p=new Vector3((float)Math.Cos(a)*r,y,(float)Math.Sin(a)*r);b.Rod(22,p-Vector3.up*.03f,p,.004f,.006f,5);b.Rod(i%3==0?31:i%3==1?16:32,p,p+Vector3.up*.016f,.009f,.021f,9);b.Rod(i%3==0?31:i%3==1?16:32,p+Vector3.up*.016f,p+Vector3.up*.030f,.021f,.010f,9);}break;
                // Rolled up and lying on its side.
                case TownItem.Look.Umbrella:case TownItem.Look.GreenUmbrella:
                    int cloth=look==TownItem.Look.Umbrella?27:22;Vector3 L(float x,float y=.034f)=>new Vector3(x,y,0);b.Rod(43,L(-.27f),L(-.22f),.004f,.005f,8);b.Rod(cloth,L(-.22f),L(.10f),.010f,.034f,14);b.Rod(cloth,L(.10f),L(.135f),.034f,.014f,14);b.Rod(7,L(-.02f),L(0),.030f,.031f,14);b.Rod(43,L(.135f),L(.20f),.006f,.006f,8);
                    for(int i=0;i<8;i++){double a=-Math.PI*.5+i*Math.PI/7,c=a+Math.PI/7;var from=new Vector3(.24f+(float)Math.Cos(a)*.030f,.034f,.030f+(float)Math.Sin(a)*.030f);b.Rod(9,from,new Vector3(.24f+(float)Math.Cos(c)*.030f,.034f,.030f+(float)Math.Sin(c)*.030f),.010f,.010f,8);}b.Rod(9,L(.19f),L(.245f),.010f,.010f,8);break;
                default:b.Box(9,-.06f,.06f,0,.10f,-.04f,.04f);b.Box(1,-.046f,.046f,.022f,.078f,-.0412f,.0412f);b.Box(30,-.046f,.046f,.052f,.064f,-.0418f,.0418f);break;
            }
            return foodMeshes[look]=b.Make(look.ToString());
        }

        // ---- The display ----

        private string VenuePrompt()
        {
            if(cprOn)return Say("박자에 맞춰 누르기 ","Press in time ")+cprBeats.Count+" / 11";
            if(seatOn!=null){if(seatShare<1)return null;if(trayAt==TrayAt.Table&&order?.Now==TownOrder.State.Served)return eats?Say("잠시 멈추기","Pause"):Say("먹기","Eat");if(seatOn.Arg==1&&indoor?.Site?.Sort==SpatialCityVenues.Sort.Church)return prays?Say("기도 마치기","Finish"):Say("기도하기","Pray");return CanCall?Say("직원 불러 주문하기","Call the clerk"):Say("일어나기","Stand up");}
            return thingNear!=null?ThingText(thingNear):null;
        }
        private void DrawVenueNote(float w)
        {
            if(menuLabel==null)return;var lines=new List<(string Left,string Right)>();
            if(OnFoot&&(inRoom>=0||InShop)||drive!=null&&driveSite!=null)lines.Add((Say("계좌","Account"),Won(wallet.Account)));if(lines.Count>0)lines.Add((Say("현금","Cash"),Won(wallet.Cash)));if(basket.Count>0)lines.Add((Say("장바구니 ","Basket ")+basket.Count,Won(BasketSum)));
            if(queueNumber>0&&queueHouse==indoor&&OnFoot)lines.Add((Say("대기번호 ","Number ")+queueNumber,queueDesk<0?Say("대기 중","waiting"):(queueDesk+1)+Say("번 호출"," calls")));var o=drive?.Order??order;
            if(o!=null&&o.Number>0&&(o.Now==TownOrder.State.Cooking||o.Now==TownOrder.State.Ready))lines.Add((Say("주문 ","Order ")+o.Number,o.Now==TownOrder.State.Ready?Say("나왔습니다","ready"):Say("조리 중 ","cooking ")+Math.Ceiling(Math.Max(0,o.ReadyAt-VenueNow)).ToString("0")+Say("초"," s")));if(ticket)lines.Add((Say("승차권","Ticket"),ticketUsed?Say("사용 중","in use"):"1"));
            if(lines.Count==0)return;float x=w-246,y=22;UiBox(x,y,224,14+lines.Count*26,UiPanel,10);y+=7;foreach(var l in lines){UiLabel(Scaled(x+14,y,120,26),l.Left,menuLabel,UiMuted);UiLabel(Scaled(x+90,y,120,26),l.Right,menuRight,UiText);y+=26;}
        }
        private void DrawDriveThru(float w,float h)
        {
            if(OnFoot||!CityActive)return;if(driveSite!=null)DrawVenueNote(w);if(InShop){DrawChoices(w,h);return;}if(driveSite==null)return;
            if(driveAt!=DriveThru.Stop.None){Prompt(w,h-110,driveAt==DriveThru.Stop.Order?Say("드라이브스루 주문하기","Order here"):driveAt==DriveThru.Stop.Pay?Say("계산하기","Pay here"):Say("음식 받기","Fetch your food"));return;}
            if(drive==null)return;string next=drive.Next==DriveThru.Stop.Order?Say("메뉴판 옆에 차를 세우세요","Stop beside the board"):drive.Next==DriveThru.Stop.Pay?Say("다음: 계산 창구","Next: the window to pay"):Say("다음: 음식 받는 창구","Next: the window for the food");float wide=menuLabel.CalcSize(UiContent(next)).x/menuScale+36;UiBox(w*.5f-wide*.5f,24,wide,36,UiPanel,10);UiLabel(Scaled(w*.5f-wide*.5f,24,wide,35),next,menuValue,UiText);
        }

        // ---- The end ----

        private void ReleaseVenues()
        {
            EndRide();ShowMetro(false);FreeClerk();FreeWindows();if(footWorld!=null){footWorld.House=null;footWorld.Below=false;}indoor=null;inRoom=-1;seatOn=null;seatShare=0;eats=prays=cprOn=false;basket.Clear();if(trayAt!=TrayAt.None){DropTray();order=null;}cartOut=false;if(cart!=null)cart.SetActive(false);thingNear=null;panelFill=null;if(cityView!=null)cityView.Walker=null;biteTime=-1;Hold(null,false);snack=null;footView?.Indoors(-1);
        }
        private void ForgetVenues()
        {
            houses.Clear();indoor=null;drive=null;order=null;foreach(var g in venueThings)if(g!=null)Destroy(g);venueThings.Clear();tray=heldThing=cart=driveBag=null;ForgetMetro();for(int i=0;i<4;i++)televisions[i]=null;ForgetGates();trayAt=TrayAt.None;queueNumber=0;queueHouse=orderHouse=null;
        }
    }
}
#endif
