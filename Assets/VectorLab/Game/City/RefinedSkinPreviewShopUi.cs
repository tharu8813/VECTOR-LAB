#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // RPG-style clerk dialog (Talk / Buy / Leave), reworked two-column purchase window,
    // and zoomed-in Kiosk UI with 3 distinct kiosk brands (K-ORDER, EasyPay, SmartTouch).
    public sealed partial class RefinedSkinPreview
    {
        private enum ShopUiMode { None, Counter, Kiosk }
        private ShopUiMode shopUiMode;
        private int shopUiBrand; // 0: K-ORDER (Dark/Orange), 1: EasyPay (White/Blue), 2: SmartTouch (Green/Cream)
        private string shopUiTitle;
        private TownItem[] shopUiItems;
        private int[] shopUiCounts;
        private int shopUiCursor;
        private bool shopUiIsOrder,shopUiToGo,shopUiIsPhoto;
        private Indoor.Thing shopUiThing;
        private int clerkTalkStep;
        private string clerkLine;
        private float clerkLineUntil;

        // Smooth camera zoom onto the kiosk screen.
        private float kioskZoom;
        private Vector3 kioskEye,kioskAim;
        private bool ShopUiOpen=>shopUiMode!=ShopUiMode.None;

        private static readonly TownItem[] PhotoKioskItems=
        {
            new TownItem("네컷 사진 (컬러)","Four-cut (Color)",4000,TownItem.Look.Box),
            new TownItem("네컷 사진 (흑백)","Four-cut (B&W)",4000,TownItem.Look.Box),
            new TownItem("포토 스티커","Photo stickers",3000,TownItem.Look.Box),
            new TownItem("네컷 앨범","Photo album",8000,TownItem.Look.Book),
        };

        private string CurrentShopTitle()
        {
            if(indoor?.Shop!=null)return SpatialCityNames.Shop(indoor.Shop.Sign,PlayerKorean);
            int stall=StallHere;if(stall>=0)return new[]{Say("오늘편의점","Today Convenience"),Say("역전빵집","Station Bakery"),Say("환승커피","Transfer Coffee"),Say("출구분식","Exit Snacks")}[stall];
            if(indoor?.Site!=null)return SpatialCityNames.Of(indoor.Site,PlayerKorean);
            return Say("상점","Shop");
        }
        private int CurrentShopBrand()
        {
            if(StallHere>=0)return StallHere%3;int key=indoor?.Shop!=null?indoor.Shop.Sign:indoor?.Site!=null?indoor.Site.Id:0;
            return Math.Abs(key)%3;
        }
        private TownItem[] GoodsForClerk()
        {
            if(MenuHere!=null)return MenuHere;
            if(Here==null)return null;
            switch(FitHere.Value)
            {
                case ShopRooms.Fit.Lobby:case ShopRooms.Fit.Vacant:case ShopRooms.Fit.Desk:case ShopRooms.Fit.Metro:return null;
                default:return TownMenus.Shelf(16,FitHere.Value);
            }
        }
        private string ClerkGreeting(ShopRooms.Fit fit)
        {
            switch(fit)
            {
                case ShopRooms.Fit.Cafe:case ShopRooms.Fit.Coffee:case ShopRooms.Fit.CoffeeUp:case ShopRooms.Fit.Roof:
                    return Say("어서오세요! 오늘 갓 볶은 원두 향이 아주 좋습니다.","Welcome! Our freshly roasted beans smell great today.");
                case ShopRooms.Fit.Sushi:
                    return Say("어서오십시오! 오늘 회와 라멘 육수가 기가 막힙니다.","Welcome! Today's sashimi and ramen broth are at their best.");
                case ShopRooms.Fit.Food:case ShopRooms.Fit.Korean:case ShopRooms.Fit.Snacks:
                    return Say("어서오세요! 따끈한 식사 준비되어 있습니다.","Welcome in! Hot meals are ready for you.");
                case ShopRooms.Fit.Bakery:
                    return Say("어서오세요! 방금 오븐에서 빵이 나왔어요.","Welcome! Fresh bread just came out of the oven.");
                case ShopRooms.Fit.Pub:
                    return Say("환영합니다! 시원한 생맥주 한 잔 어떠세요?","Welcome! Care for a cold draft beer?");
                case ShopRooms.Fit.Pharmacy:
                    return Say("어서오세요. 어디가 불편하신가요? 필요한 약이 있으면 말씀하세요.","Welcome. How are you feeling? Let me know what you need.");
                case ShopRooms.Fit.Flowers:
                    return Say("어서오세요! 오늘 싱싱한 꽃들이 많이 들어왔어요.","Welcome! Fresh flowers just arrived this morning.");
                case ShopRooms.Fit.Pet:
                    return Say("반갑습니다! 우리 아이 간식이나 용품 찾으시나요?","Hello! Looking for treats or supplies for your pet?");
                case ShopRooms.Fit.Music:
                    return Say("어서오세요! 악기나 바이닐 천천히 구경해 보세요.","Welcome! Feel free to browse our instruments and vinyls.");
                case ShopRooms.Fit.Hardware:
                    return Say("어서오세요! 필요한 공구나 자재 있으시면 찾아드릴게요.","Welcome! Tell me what tools or materials you need.");
                case ShopRooms.Fit.Electronics:
                    return Say("안녕하세요! 최신 기기 체험이나 수리 상담 도와드릴게요.","Hello! Looking to try new gear or need a repair?");
                default:
                    return Say("어서오세요! 무엇을 도와드릴까요?","Welcome! How can I help you today?");
            }
        }
        private string ClerkChatter(ShopRooms.Fit fit,int step)
        {
            if(step%3==0&&Raining)return Say("비가 꽤 오네요. 우산 잘 챙기시고 천천히 쉬다 가세요.","Quite rainy outside. Keep your umbrella handy and take your time.");
            if(step%3==1&&HeadlightsDue)return Say("벌써 저녁이네요. 오늘 하루도 고생 많으셨습니다!","Evening already. Hope you had a good day!");
            switch(fit)
            {
                case ShopRooms.Fit.Cafe:case ShopRooms.Fit.Coffee:return step%2==0?Say("창가 자리가 햇빛이 잘 들어서 제일 인기예요.","The window seats are the most popular for the light."):Say("시그니처 라떼에 치즈케이크 조합을 많이 찾으세요.","People love pairing our latte with cheesecake.");
                case ShopRooms.Fit.Sushi:return step%2==0?Say("다찌 자리에 앉으시면 바로 만든 초밥을 드실 수 있어요.","Sit at the counter for sushi made right in front of you."):Say("점심에는 라멘, 저녁에는 사케랑 초밥이 잘 나갑니다.","Ramen is popular at lunch, sushi and sake at dinner.");
                case ShopRooms.Fit.Music:return step%2==0?Say("요즘 젊은 손님들도 LP 레코드를 많이 찾으시더라고요.","Even younger folks come in looking for vinyl records lately."):Say("뒤쪽 피아노와 기타도 소리 한 번 들어보세요.","Feel free to check out the guitars and piano in the back.");
                case ShopRooms.Fit.Pet:return step%2==0?Say("동네 강아지들이 산책하다가 여기 냄새 맡고 꼭 들러요.","Neighborhood dogs always pull their owners in here on walks."):Say("미용 예약은 주말 오전에 제일 빨리 찹니다.","Weekend morning grooming slots fill up the fastest.");
                case ShopRooms.Fit.Hardware:return step%2==0?Say("열쇠 복사도 3분이면 바로 해드립니다.","We can copy keys in three minutes flat."):Say("집 수리할 때 필요한 공구는 웬만한 건 다 있어요.","We carry just about every tool you need for home repairs.");
                case ShopRooms.Fit.Bakery:return step%2==0?Say("오후 3시에 소금빵이 한 번 더 구워져 나옵니다.","Another batch of salt bread comes out at 3 PM."):Say("선물용 케이크 상자 포장도 무료로 해드려요.","Gift wrapping for cake boxes is complimentary.");
                default:return step%2==0?Say("요즘 이 거리에 새 가게도 많이 생겨서 분위기가 좋아요.","So many new shops opened on this street lately—it's lively!"):Say("필요한 게 있으면 언제든 편하게 말씀해 주세요.","Let me know anytime if you need anything.");
            }
        }

        // ---- RPG-style Clerk Dialog (Talk / Buy / Leave) ----

        private void OpenClerkRpg(Indoor.Thing t)
        {
            var fit=FitHere??ShopRooms.Fit.Convenience;
            clerkTalkStep=0;
            ShowClerkLine(ClerkGreeting(fit));
            bool canFood=MenuHere!=null;
            bool canGoods=basket.Count>0||GoodsForClerk()!=null;
            bool special=fit==ShopRooms.Fit.Hair||fit==ShopRooms.Fit.Laundry;
            string shopName=CurrentShopTitle();
            Panel(shopName+"  ·  "+Say("직원","Clerk"),()=>
            {
                Line(Say("직원","Clerk"),clerkLine??ClerkGreeting(fit));
                Button(Say("대화하기","Talk"),"",()=>
                {
                    clerkTalkStep++;
                    ShowClerkLine(ClerkChatter(fit,clerkTalkStep));
                    FootNoise(FootSound.Kind.Soft,.14f);
                });
                if(canFood||canGoods||special)
                {
                    string buyLabel=canFood?Say("구매하기 (주문)","Order / Buy"):basket.Count>0?Say("구매하기 (장바구니 결제)","Pay basket"):fit==ShopRooms.Fit.Hair?Say("구매하기 (스타일 변경)","Change style"):fit==ShopRooms.Fit.Laundry?Say("구매하기 (세탁 맡기기)","Laundry service"):Say("구매하기","Buy");
                    Button(buyLabel,basket.Count>0?Won(BasketSum):"",()=>
                    {
                        if(fit==ShopRooms.Fit.Laundry&&basket.Count==0&&wallet.Account<6000&&wallet.Cash<6000){Toast(UiIcon.Warning,Say("잔액이 부족합니다","Not enough money"));return;}
                        ClosePanel();
                        if(basket.Count>0){PayBasket(false);return;}
                        if(fit==ShopRooms.Fit.Hair){WardrobePanel(true);return;}
                        if(fit==ShopRooms.Fit.Laundry){StartCoroutine(Fade(Say("옷을 깨끗이 세탁했습니다","Your clothes are clean"),2,()=>Afford(6000,Say("세탁","Laundry")),FootSound.Kind.Hiss));return;}
                        OpenShopUi(ShopUiMode.Counter,t,canFood?MenuHere:GoodsForClerk(),canFood,false);
                    });
                }
                Close(Say("그만두기","Leave"));
            });
        }
        private void ShowClerkLine(string line){clerkLine=line;clerkLineUntil=Time.unscaledTime+6f;}

        // ---- Kiosk Zoom & Reworked Shop UI ----

        private void OpenKioskUi(Indoor.Thing t)
        {
            bool isPhoto=FitHere==ShopRooms.Fit.Photo;
            var items=isPhoto?PhotoKioskItems:MenuHere??GoodsForClerk();
            if(items==null||items.Length==0){Toast(UiIcon.Mark,Say("현재 이용 가능한 메뉴가 없습니다","No items available"));return;}
            // Compute zoomed-in camera pose directly in front of the kiosk screen.
            var screenPos=t.At+t.Way*.68f+Vector3.up*1.36f;
            kioskAim=screenPos;
            kioskEye=screenPos-t.Way*.72f+Vector3.up*.04f;
            OpenShopUi(ShopUiMode.Kiosk,t,items,!isPhoto&&MenuHere!=null,isPhoto);
        }
        private void OpenShopUi(ShopUiMode mode,Indoor.Thing t,TownItem[] items,bool isOrder,bool isPhoto)
        {
            if(items==null||items.Length==0)return;
            shopUiMode=mode;
            shopUiBrand=CurrentShopBrand();
            shopUiTitle=CurrentShopTitle();
            shopUiItems=items;
            shopUiCounts=new int[items.Length];
            shopUiCursor=0;
            shopUiIsOrder=isOrder;
            shopUiToGo=false;
            shopUiIsPhoto=isPhoto;
            shopUiThing=t;RestUiMouse();
            FootNoise(FootSound.Kind.Click,.18f);
        }
        private void CloseShopUi()
        {
            shopUiMode=ShopUiMode.None;
            shopUiItems=null;
            shopUiCounts=null;
            shopUiThing=null;
        }
        private int ShopUiTotal()
        {
            if(shopUiItems==null)return 0;int sum=0;for(int i=0;i<shopUiItems.Length;i++)sum+=shopUiItems[i].Won*shopUiCounts[i];return sum;
        }
        private int ShopUiCount()
        {
            if(shopUiCounts==null)return 0;int n=0;for(int i=0;i<shopUiCounts.Length;i++)n+=shopUiCounts[i];return n;
        }
        private void ShopUiAdd(int idx,int delta)
        {
            if(shopUiCounts==null||idx<0||idx>=shopUiCounts.Length)return;
            int total=ShopUiCount();
            if(delta>0&&total>=(shopUiIsOrder?TownOrder.Most:BasketMost)){Toast(UiIcon.Mark,Say("더 담을 수 없습니다","Limit reached"));return;}
            int next=Mathf.Max(0,shopUiCounts[idx]+delta);
            if(next==shopUiCounts[idx])return;
            shopUiCounts[idx]=next;
            FootNoise(FootSound.Kind.Click,.16f);
        }
        private void ShopUiCheckout(bool cash)
        {
            int sum=ShopUiTotal(),cnt=ShopUiCount();
            if(cnt==0){Toast(UiIcon.Mark,Say("먼저 상품을 선택해 주세요","Select items first"));return;}
            if(shopUiIsOrder)
            {
                if(order!=null&&order.Now!=TownOrder.State.Choosing&&trayAt!=TrayAt.None||order!=null&&order.Now==TownOrder.State.Cooking)
                {Toast(UiIcon.Mark,Say("먼저 주문한 음식이 있습니다","You already have an order"));return;}
                var mine=new TownOrder{AtTable=false,ToGo=shopUiToGo};
                for(int i=0;i<shopUiItems.Length;i++)for(int k=0;k<shopUiCounts[i];k++)mine.Add(shopUiItems[i]);
                if(cash?wallet.Cash<sum:wallet.Account<sum&&wallet.Cash<sum){Toast(UiIcon.Warning,cash?Say("현금이 부족합니다","Not enough cash"):Say("잔액이 부족합니다","Not enough money"));return;}
                var atThing=shopUiThing;
                CloseShopUi();
                PlaceOrder(mine,atThing,cash);
                return;
            }
            if(cash)
            {
                if(!wallet.PayCash(sum)){Toast(UiIcon.Warning,Say("현금이 부족합니다","Not enough cash"));return;}
                FootNoise(FootSound.Kind.Paid,.28f);
            }
            else if(!Afford(sum,shopUiTitle))return;
            var bought=new List<TownItem>();
            for(int i=0;i<shopUiItems.Length;i++)for(int k=0;k<shopUiCounts[i];k++)bought.Add(shopUiItems[i]);
            bool wasPhoto=shopUiIsPhoto;
            CloseShopUi();
            if(wasPhoto)
            {
                StartCoroutine(Fade(Say("네컷 사진을 촬영하고 출력했습니다","You took and printed photo strips"),2.0f,()=>{bag.AddRange(bought);},FootSound.Kind.Click));
            }
            else
            {
                bag.AddRange(bought);
                Toast(UiIcon.Mark,Say("구매 완료: ","Purchased: ")+bought.Count+Say("개"," items"));
            }
        }

        private float shopUiSide,shopUiRise;
        private void StepShopUi(bool pressed)
        {
            footWish=default;footRun=false;ReadUiMouse();
            bool pad=gamepadEnabled&&gamepadArmed&&!padProfile.ExplicitDevices&&PadFocus;
            if(Input.GetKeyDown(KeyCode.Escape)||pad&&PadButtonDown(0,1))
            {
                CloseShopUi();FootNoise(FootSound.Kind.Soft,.14f);return;
            }
            int cols=shopUiMode==ShopUiMode.Kiosk?(shopUiBrand==2?3:shopUiBrand==1?1:2):2;
            int n=shopUiItems?.Length??0;
            if(n>0)
            {
                float side=pad?PadAxis(0,0)+DPad(5):0,rise=pad?PadAxis(0,1)-DPad(6):0;
                int dx=(Input.GetKeyDown(KeyCode.RightArrow)||KeyPressed(DriveKey.Right)||side>.6f&&shopUiSide<=.6f?1:0)-(Input.GetKeyDown(KeyCode.LeftArrow)||KeyPressed(DriveKey.Left)||side<-.6f&&shopUiSide>=-.6f?1:0);
                int dy=(Input.GetKeyDown(KeyCode.DownArrow)||KeyPressed(DriveKey.Reverse)||rise>.6f&&shopUiRise<=.6f?1:0)-(Input.GetKeyDown(KeyCode.UpArrow)||KeyPressed(DriveKey.Forward)||rise<-.6f&&shopUiRise>=-.6f?1:0);
                shopUiSide=side;shopUiRise=rise;
                if(dx!=0||dy!=0){shopUiCursor=(shopUiCursor+dx+dy*cols+n*4)%n;FootNoise(FootSound.Kind.Soft,.1f);}
                if(pressed||pad&&PadButtonDown(0,0))ShopUiAdd(shopUiCursor,1);
                if(Input.GetKeyDown(KeyCode.Backspace)||Input.GetKeyDown(KeyCode.Minus)||Input.GetKeyDown(KeyCode.KeypadMinus)||pad&&PadButtonDown(0,2))ShopUiAdd(shopUiCursor,-1);
                if((Input.GetKeyDown(KeyCode.T)||pad&&PadButtonDown(0,3))&&shopUiIsOrder){shopUiToGo=!shopUiToGo;FootNoise(FootSound.Kind.Soft,.12f);}
                if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space)||pad&&PadButtonDown(0,5))ShopUiCheckout(false);
                else if(shopUiMode==ShopUiMode.Counter&&pad&&PadButtonDown(0,4))ShopUiCheckout(true);
            }
        }
        private void StepKioskZoom(float dt)
        {
            float target=shopUiMode==ShopUiMode.Kiosk?1f:0f;
            kioskZoom=Mathf.MoveTowards(kioskZoom,target,dt*3.8f);
        }

        // ---- Rendering Reworked Shop Window & 3 Kiosk Brands ----

        // The mouse as it was when the frame began: where it points, whether it moved, and which button went down.
        private Vector2 uiMouseAt;private Vector3 uiMouseBefore;private bool uiMouseMoved;private int uiMouseButton=-1;
        private void ReadUiMouse()
        {
            if(menuCheck)return;var at=Input.mousePosition;if((at-uiMouseBefore).sqrMagnitude>4)uiMouseMoved=true;uiMouseBefore=at;uiMouseAt=new Vector2(at.x,Screen.height-at.y);
            if(Input.GetMouseButtonDown(0))uiMouseButton=0;else if(Input.GetMouseButtonDown(1))uiMouseButton=1;
        }
        // What was open before is not clicked on any more.
        private void RestUiMouse(){uiMouseButton=-1;uiMouseMoved=false;uiMouseBefore=Input.mousePosition;}
        private void UiPlaced(Rect r,string text,GUIStyle style,Color colour,TextAnchor at){var was=style.alignment;style.alignment=at;UiLabel(r,text,style,colour);style.alignment=was;}
        private void UiMiddle(Rect r,string text,GUIStyle style,Color colour)=>UiPlaced(r,text,style,colour,TextAnchor.MiddleCenter);
        private void UiLeft(Rect r,string text,GUIStyle style,Color colour)=>UiPlaced(r,text,style,colour,TextAnchor.MiddleLeft);
        private bool UiPoints(float x,float y,float w,float h)=>uiMouseMoved&&Painting&&Scaled(x,y,w,h).Contains(uiMouseAt);
        private bool UiClick(float x,float y,float w,float h,out bool right)
        {
            right=false;if(uiMouseButton<0||!Painting||!Scaled(x,y,w,h).Contains(uiMouseAt))return false;
            right=uiMouseButton==1;uiMouseButton=-1;return !right;
        }
        private void DrawShopUi(float w,float h)
        {
            if(!ShopUiOpen||shopUiItems==null)return;
            if(shopUiMode==ShopUiMode.Kiosk)DrawKioskBrandUi(w,h);
            else DrawReworkedCounterUi(w,h);
            // A click beside everything does nothing.
            if(Painting){uiMouseButton=-1;uiMouseMoved=false;}
        }

        // Reworked two-column purchase window for clerk counter shopping/ordering.
        private void DrawReworkedCounterUi(float w,float h)
        {
            float pw=Mathf.Min(820,w-80),ph=Mathf.Min(470,h-90),x=w*.5f-pw*.5f,y=h*.5f-ph*.5f+20;
            // Outer sleek panel.
            UiBox(x,y,pw,ph,new Color(.08f,.09f,.11f,.96f),16);
            UiBox(x,y,pw,56,new Color(.13f,.15f,.19f,1),16);
            UiLabel(Scaled(x+22,y+12,pw*.55f,32),shopUiTitle+"  ·  "+(shopUiIsOrder?Say("주문하기","Order"):Say("구매하기","Purchase")),menuCard,UiText);
            UiLabel(Scaled(x+pw*.55f,y+16,pw*.45f-22,26),Say("카드 ","Card ")+Won(wallet.Account)+"  |  "+Say("현금 ","Cash ")+Won(wallet.Cash),menuRight,UiMuted);
            // Left column: scrollable 2-column item cards (never silently drops overflowing items).
            float lx=x+20,ly=y+72,lw=pw*.59f-24,lh=ph-120;
            float cw=(lw-12)*.5f,ch=74;
            int visRows=Math.Max(1,Mathf.FloorToInt((lh+10)/(ch+10)));
            int totalRows=(shopUiItems.Length+1)/2;
            int curRow=shopUiCursor/2;
            int firstRow=Math.Max(0,Math.Min(Math.Max(0,totalRows-visRows),curRow-visRows+1));
            for(int i=firstRow*2;i<shopUiItems.Length;i++)
            {
                int col=i%2,row=i/2-firstRow;if(row>=visRows)break;
                float cx=lx+col*(cw+12),cy=ly+row*(ch+10);
                bool sel=i==shopUiCursor;int cnt=shopUiCounts[i];
                Color bg=sel?new Color(.24f,.30f,.40f,1):new Color(1,1,1,.06f);
                UiBox(cx,cy,cw,ch,bg,10);
                if(cnt>0)UiBox(cx+cw-42,cy+8,34,24,UiMark,6);
                UiLeft(Scaled(cx+12,cy+10,cw-58,28),Fit(shopUiItems[i].Name(PlayerKorean),menuValue,cw-60),menuValue,UiText);
                UiLabel(Scaled(cx+12,cy+40,cw-24,24),Won(shopUiItems[i].Won),menuLabel,sel?UiMark:UiMuted);
                if(cnt>0)UiLabel(Scaled(cx+cw-42,cy+10,34,20),"×"+cnt,menuValue,UiInk);
                if(UiPoints(cx,cy,cw,ch))shopUiCursor=i;if(UiClick(cx,cy,cw,ch,out bool rclick)){shopUiCursor=i;ShopUiAdd(i,1);}
                else if(rclick){shopUiCursor=i;ShopUiAdd(i,-1);}
            }
            if(totalRows>visRows)
            {
                string pageText=$"{firstRow+1}–{Math.Min(totalRows,firstRow+visRows)} / {totalRows}"+(firstRow>0?" ▲":"")+(firstRow+visRows<totalRows?" ▼":"");
                UiLabel(Scaled(lx,ly+lh+12,lw,20),pageText,stateStyle,UiMuted);
            }
            // Right column: live cart & payment panel.
            float rx=x+pw*.61f,ry=y+72,rw=pw*.39f-20,rh=ph-92;
            UiBox(rx,ry,rw,rh,new Color(.12f,.13f,.16f,1),12);
            UiLabel(Scaled(rx+14,ry+10,rw-28,26),Say("주문 내역","Order summary")+" ("+ShopUiCount()+")",menuCard,UiText);
            float iy=ry+44;
            for(int i=0;i<shopUiItems.Length;i++)
            {
                if(shopUiCounts[i]<=0)continue;if(iy>ry+rh-150)break;
                UiLabel(Scaled(rx+14,iy,rw-110,24),Fit(shopUiItems[i].Name(PlayerKorean)+" ×"+shopUiCounts[i],menuLabel,rw-112),menuLabel,UiText);
                UiLabel(Scaled(rx+rw-96,iy,82,24),Won(shopUiItems[i].Won*shopUiCounts[i]),menuRight,UiMuted);
                iy+=24;
            }
            if(ShopUiCount()==0)UiLabel(Scaled(rx+14,ry+64,rw-28,28),Say("왼쪽에서 상품을 클릭해 담으세요","Click items on the left to add"),menuLabel,UiMuted);
            // Dine-in / Take-out toggle for food/drink orders.
            float by=ry+rh-136;
            if(shopUiIsOrder)
            {
                UiBox(rx+14,by,rw-28,32,new Color(1,1,1,.08f),8);
                UiLabel(Scaled(rx+22,by+4,rw-44,24),Say("이용 방식: ","Option: ")+(shopUiToGo?Say("포장 (T)","Take-out (T)"):Say("매장 식사 (T)","Dine-in (T)")),menuValue,UiText);
                if(UiClick(rx+14,by,rw-28,32,out _)){shopUiToGo=!shopUiToGo;FootNoise(FootSound.Kind.Soft,.12f);}
            }
            UiLabel(Scaled(rx+14,ry+rh-96,rw-28,28),Say("합계","Total"),menuLabel,UiMuted);
            UiLabel(Scaled(rx+14,ry+rh-96,rw-28,28),Won(ShopUiTotal()),menuRight,UiMark);
            // Card & Cash buttons + Close.
            float bw=(rw-36)*.5f;
            UiBox(rx+14,ry+rh-56,bw,42,UiMark,9);UiLabel(Scaled(rx+14,ry+rh-56,bw,42),Say("카드 결제","Card"),menuValue,UiInk);
            if(UiClick(rx+14,ry+rh-56,bw,42,out _))ShopUiCheckout(false);
            UiBox(rx+22+bw,ry+rh-56,bw,42,new Color(.24f,.58f,.38f,1),9);UiLabel(Scaled(rx+22+bw,ry+rh-56,bw,42),Say("현금 결제","Cash"),menuValue,UiText);
            if(UiClick(rx+22+bw,ry+rh-56,bw,42,out _))ShopUiCheckout(true);
            // Bottom key hints & close button.
            UiBox(x+20,y+ph-42,108,30,new Color(1,1,1,.10f),7);UiLabel(Scaled(x+20,y+ph-42,108,30),menuPadUsed?Say("닫기 (B)","Close (B)"):Say("닫기 (Esc)","Close (Esc)"),menuLabel,UiText);
            if(UiClick(x+20,y+ph-42,108,30,out _)){CloseShopUi();FootNoise(FootSound.Kind.Soft,.14f);}
            string hint=menuPadUsed
                ?(shopUiIsOrder?Say("A 담기 · X 빼기 · Y 매장/포장 · RB 카드 · LB 현금","A Add · X Remove · Y Option · RB Card · LB Cash"):Say("A 담기 · X 빼기 · RB 카드 · LB 현금","A Add · X Remove · RB Card · LB Cash"))
                :Say("좌클릭/F 담기 · 우클릭/- 빼기 · Enter 결제","L-Click/F Add · R-Click/- Remove · Enter Pay");
            UiLabel(Scaled(x+140,y+ph-39,pw*.55f,24),hint,menuLabel,UiMuted);
        }

        // 3 distinct Kiosk Brand UIs shown inside a kiosk bezel while camera is zoomed in.
        private void DrawKioskBrandUi(float w,float h)
        {
            // Dark kiosk monitor bezel framing the screen.
            float kw=Mathf.Min(700,w-100),kh=Mathf.Min(560,h-64),x=w*.5f-kw*.5f,y=h*.5f-kh*.5f;
            UiBox(x-14,y-14,kw+28,kh+28,new Color(.07f,.075f,.085f,.98f),20);
            if(shopUiBrand==0)DrawKioskKOrder(x,y,kw,kh);
            else if(shopUiBrand==1)DrawKioskEasyPay(x,y,kw,kh);
            else DrawKioskSmartTouch(x,y,kw,kh);
            // The keys, under the frame where there is room; the gamepad has them on the screen of the kiosk.
            if(menuPadUsed||h-(y+kh+14)<30)return;
            string Key(DriveKey k)=>MenuText.KeyLabel(gameSettings.Key(k),PlayerKorean);string moves=Key(DriveKey.Forward)+Key(DriveKey.Left)+Key(DriveKey.Reverse)+Key(DriveKey.Right),takes=Key(DriveKey.Foot);
            string keys=Say("마우스 클릭 담기, 우클릭 빼기  ·  "+moves+" 고르기  ·  "+takes+" 담기  ·  - 빼기"+(shopUiIsOrder?"  ·  T 매장/포장":"")+"  ·  Enter 결제  ·  Esc 닫기","Click adds, right click removes  ·  "+moves+" pick  ·  "+takes+" add  ·  - remove"+(shopUiIsOrder?"  ·  T option":"")+"  ·  Enter pay  ·  Esc close");
            float wide=Mathf.Min(w-24,UiCalcWidth(stateStyle,keys)/menuScale+28);UiBox(w*.5f-wide*.5f,y+kh+19,wide,24,UiPanel,8);UiLabel(Scaled(w*.5f-wide*.5f,y+kh+19,wide,23),keys,stateStyle,UiText);
        }

        // Brand 0: K-ORDER (Dark charcoal + bold orange/yellow fast-food tile kiosk)
        private void DrawKioskKOrder(float x,float y,float kw,float kh)
        {
            Color bg=new Color(.11f,.11f,.13f,1),accent=new Color(.95f,.42f,.12f,1),gold=new Color(.98f,.78f,.18f,1);
            UiBox(x,y,kw,kh,bg,12);
            UiBox(x,y,kw,58,accent,12);
            UiLabel(Scaled(x+20,y+12,kw-140,34),Say("케이오더","K-ORDER")+"  ·  "+shopUiTitle,menuCard,Color.white);
            UiBox(x+kw-102,y+13,86,32,new Color(0,0,0,.32f),8);UiMiddle(Scaled(x+kw-102,y+13,86,32),Say("취소","Cancel"),menuLabel,Color.white);
            if(UiClick(x+kw-102,y+13,86,32,out _)){CloseShopUi();FootNoise(FootSound.Kind.Soft,.14f);return;}
            // Large Dine-in / Take-out tabs.
            float ty=y+70;
            if(shopUiIsOrder)
            {
                float tw=(kw-52)*.5f;
                UiBox(x+20,ty,tw,38,!shopUiToGo?gold:new Color(1,1,1,.08f),9);UiLabel(Scaled(x+20,ty,tw,38),Say("매장 식사","Dine In"),menuValue,!shopUiToGo?UiInk:UiText);
                if(UiClick(x+20,ty,tw,38,out _)){shopUiToGo=false;FootNoise(FootSound.Kind.Soft,.1f);}
                UiBox(x+32+tw,ty,tw,38,shopUiToGo?gold:new Color(1,1,1,.08f),9);UiLabel(Scaled(x+32+tw,ty,tw,38),Say("포장 주문","Take Out"),menuValue,shopUiToGo?UiInk:UiText);
                if(UiClick(x+32+tw,ty,tw,38,out _)){shopUiToGo=true;FootNoise(FootSound.Kind.Soft,.1f);}
                ty+=50;
            }
            // 2-column bold tiles, scrolled to keep the selected item in view.
            float cw=(kw-54)*.5f,area=y+kh-88-ty;const float ch=76f;
            int visRows=Math.Max(1,Mathf.FloorToInt((area+12)/(ch+12)));
            int totalRows=(shopUiItems.Length+1)/2;
            int firstRow=Math.Max(0,Math.Min(Math.Max(0,totalRows-visRows),shopUiCursor/2-visRows+1));
            for(int i=firstRow*2;i<shopUiItems.Length;i++)
            {
                int row=i/2-firstRow;if(row>=visRows)break;
                float cx=x+20+(i%2)*(cw+14),cy=ty+row*(ch+12);
                bool sel=i==shopUiCursor;int cnt=shopUiCounts[i];
                UiBox(cx,cy,cw,ch,sel?new Color(.24f,.18f,.14f,1):new Color(.17f,.17f,.20f,1),10);
                if(sel)UiBox(cx,cy,6,ch,accent,3);
                UiLabel(Scaled(cx+16,cy+12,cw-70,28),Fit(shopUiItems[i].Name(PlayerKorean),menuCard,cw-72),menuCard,Color.white);
                UiLeft(Scaled(cx+16,cy+44,cw-70,24),Won(shopUiItems[i].Won),menuValue,gold);
                if(cnt>0){UiBox(cx+cw-46,cy+22,36,32,accent,8);UiLabel(Scaled(cx+cw-46,cy+22,36,32),"×"+cnt,menuValue,Color.white);}
                if(UiPoints(cx,cy,cw,ch))shopUiCursor=i;if(UiClick(cx,cy,cw,ch,out bool rc)){shopUiCursor=i;ShopUiAdd(i,1);}else if(rc){shopUiCursor=i;ShopUiAdd(i,-1);}
            }
            string page=totalRows>visRows?$"  ·  {firstRow+1}–{Math.Min(totalRows,firstRow+visRows)}/{totalRows}"+(firstRow>0?" ▲":"")+(firstRow+visRows<totalRows?" ▼":""):"";
            // Bottom yellow/orange payment bar.
            UiBox(x,y+kh-84,kw,84,new Color(.16f,.16f,.19f,1),12);
            UiLabel(Scaled(x+22,y+kh-68,360,24),(menuPadUsed?Say("A 담기 · X 빼기 · Y 매장/포장 · B 닫기","A Add · X Remove · Y Option · B Close"):Say("선택 수량: ","Items: ")+ShopUiCount()+Say("개",""))+page,menuLabel,UiMuted);
            UiLabel(Scaled(x+22,y+kh-40,260,30),Won(ShopUiTotal()),menuCard,gold);
            UiBox(x+kw-210,y+kh-66,190,48,accent,10);UiMiddle(Scaled(x+kw-210,y+kh-66,190,48),menuPadUsed?Say("결제하기 (RB)","PAY (RB)"):Say("결제하기","PAY NOW"),menuCard,Color.white);
            if(UiClick(x+kw-210,y+kh-66,190,48,out _))ShopUiCheckout(false);
        }

        // Brand 1: EasyPay (Clean White + Sky Blue split receipt kiosk)
        private void DrawKioskEasyPay(float x,float y,float kw,float kh)
        {
            Color bg=new Color(.95f,.97f,.99f,1),blue=new Color(.12f,.45f,.86f,1),ink=new Color(.10f,.14f,.20f,1),muted=new Color(.42f,.48f,.56f,1);
            UiBox(x,y,kw,kh,bg,12);
            UiBox(x,y,kw,54,Color.white,12);
            UiBox(x+18,y+12,110,30,blue,7);UiLabel(Scaled(x+18,y+12,110,30),Say("이지페이","EasyPay"),menuValue,Color.white);
            UiLabel(Scaled(x+140,y+13,kw-260,28),shopUiTitle,menuCard,ink);
            UiBox(x+kw-96,y+12,80,30,new Color(.88f,.90f,.93f,1),7);UiMiddle(Scaled(x+kw-96,y+12,80,30),Say("닫기","Close"),menuLabel,ink);
            if(UiClick(x+kw-96,y+12,80,30,out _)){CloseShopUi();FootNoise(FootSound.Kind.Soft,.14f);return;}
            // Left: scrollable vertical menu list.
            float lx=x+18,ly=y+68,lw=kw*.57f-18;
            int vis=Math.Max(1,Mathf.FloorToInt((y+kh-24-ly)/58f));
            int first=Math.Max(0,Math.Min(Math.Max(0,shopUiItems.Length-vis),shopUiCursor-vis+1));
            for(int i=first;i<shopUiItems.Length&&i<first+vis;i++)
            {
                float cy=ly+(i-first)*58;
                bool sel=i==shopUiCursor;int cnt=shopUiCounts[i];
                UiBox(lx,cy,lw,50,sel?new Color(.86f,.93f,1f,1):Color.white,9);
                UiBox(lx+8,cy+10,8,30,cnt>0?blue:new Color(.78f,.84f,.90f,1),4);
                UiLeft(Scaled(lx+24,cy+12,lw-160,26),Fit(shopUiItems[i].Name(PlayerKorean),menuValue,lw-164),menuValue,ink);
                UiLabel(Scaled(lx+lw-130,cy+13,78,24),Won(shopUiItems[i].Won),menuRight,muted);
                UiBox(lx+lw-42,cy+10,32,30,blue,7);UiLabel(Scaled(lx+lw-42,cy+10,32,30),cnt>0?"×"+cnt:"+",menuValue,Color.white);
                if(UiPoints(lx,cy,lw,50))shopUiCursor=i;if(UiClick(lx,cy,lw,50,out bool rc)){shopUiCursor=i;ShopUiAdd(i,1);}else if(rc){shopUiCursor=i;ShopUiAdd(i,-1);}
            }
            if(shopUiItems.Length>vis)
            {
                string pageText=$"{first+1}–{Math.Min(shopUiItems.Length,first+vis)} / {shopUiItems.Length}"+(first>0?" ▲":"")+(first+vis<shopUiItems.Length?" ▼":"");
                UiLabel(Scaled(lx,y+kh-22,lw,18),pageText,stateStyle,muted);
            }
            // Right: white paper receipt panel.
            float rx=x+kw*.59f,ry=y+68,rw=kw*.41f-18,rh=kh-86;
            UiBox(rx,ry,rw,rh,Color.white,10);
            UiLabel(Scaled(rx+14,ry+12,rw-28,24),Say("전자 영수증 · 주문서","RECEIPT"),menuCard,blue);
            UiBox(rx+14,ry+42,rw-28,1.5f,new Color(.82f,.86f,.90f,1),1);
            float iy=ry+52;
            for(int i=0;i<shopUiItems.Length;i++)
            {
                if(shopUiCounts[i]<=0)continue;if(iy>ry+rh-150)break;
                UiLabel(Scaled(rx+14,iy,rw-100,22),Fit(shopUiItems[i].Name(PlayerKorean)+" ×"+shopUiCounts[i],menuLabel,rw-102),menuLabel,ink);
                UiLabel(Scaled(rx+rw-86,iy,72,22),Won(shopUiItems[i].Won*shopUiCounts[i]),menuRight,muted);
                iy+=24;
            }
            if(shopUiIsOrder)
            {
                UiBox(rx+14,ry+rh-136,rw-28,30,new Color(.90f,.94f,.98f,1),7);
                UiMiddle(Scaled(rx+14,ry+rh-136,rw-28,30),shopUiToGo?Say("포장 선택됨 (클릭 변경)","Take-out (Click)"):Say("매장 선택됨 (클릭 변경)","Dine-in (Click)"),menuLabel,blue);
                if(UiClick(rx+14,ry+rh-136,rw-28,30,out _)){shopUiToGo=!shopUiToGo;FootNoise(FootSound.Kind.Soft,.1f);}
            }
            UiLabel(Scaled(rx+14,ry+rh-96,rw-28,28),Say("결제 금액","Total"),menuLabel,muted);
            UiLabel(Scaled(rx+14,ry+rh-96,rw-28,28),Won(ShopUiTotal()),menuRight,ink);
            UiBox(rx+14,ry+rh-56,rw-28,42,blue,9);UiLabel(Scaled(rx+14,ry+rh-56,rw-28,42),menuPadUsed?Say("이지페이 결제 (RB)","EasyPay (RB)"):Say("이지페이 카드 결제","Pay with EasyPay"),menuValue,Color.white);
            if(UiClick(rx+14,ry+rh-56,rw-28,42,out _))ShopUiCheckout(false);
        }

        // Brand 2: SmartTouch (Deep forest green + warm cream 3-step premium kiosk)
        private void DrawKioskSmartTouch(float x,float y,float kw,float kh)
        {
            Color bg=new Color(.95f,.93f,.88f,1),green=new Color(.11f,.32f,.23f,1),gold=new Color(.76f,.58f,.24f,1),ink=new Color(.14f,.17f,.15f,1);
            UiBox(x,y,kw,kh,bg,12);
            UiBox(x,y,kw,56,green,12);
            UiLabel(Scaled(x+20,y+12,kw-160,32),Say("스마트터치","SmartTouch")+"  |  "+shopUiTitle,menuCard,new Color(.96f,.94f,.88f,1));
            UiBox(x+kw-98,y+12,82,32,new Color(1,1,1,.14f),8);UiMiddle(Scaled(x+kw-98,y+12,82,32),Say("종료","Exit"),menuLabel,Color.white);
            if(UiClick(x+kw-98,y+12,82,32,out _)){CloseShopUi();FootNoise(FootSound.Kind.Soft,.14f);return;}
            // 3-step progress indicator bar.
            float sy=y+68,sw=(kw-56)/3f;
            string[] steps={shopUiIsOrder?(shopUiToGo?Say("01 포장","01 Take-out"):Say("01 매장","01 Dine-in")):Say("01 상품","01 Browse"),Say("02 메뉴 선택","02 Select"),Say("03 결제","03 Pay")};
            for(int s=0;s<3;s++)
            {
                bool active=(s==1&&ShopUiCount()==0)||(s==2&&ShopUiCount()>0)||(s==0&&shopUiIsOrder);
                UiBox(x+20+s*(sw+8),sy,sw,28,active?green:new Color(.85f,.82f,.76f,1),6);
                UiMiddle(Scaled(x+20+s*(sw+8),sy,sw,28),steps[s],menuLabel,active?Color.white:ink);
                if(s==0&&shopUiIsOrder&&UiClick(x+20,sy,sw,28,out _)){shopUiToGo=!shopUiToGo;FootNoise(FootSound.Kind.Soft,.1f);}
            }
            // 3-column scrollable warm cream cards.
            float cw=(kw-60)/3f,ch=96,gy=sy+40;
            int visRows=Math.Max(1,Mathf.FloorToInt((y+kh-96-gy)/(ch+10)));
            int totalRows=(shopUiItems.Length+2)/3;
            int firstRow=Math.Max(0,Math.Min(Math.Max(0,totalRows-visRows),shopUiCursor/3-visRows+1));
            for(int i=firstRow*3;i<shopUiItems.Length;i++)
            {
                int row=i/3-firstRow;if(row>=visRows)break;
                float cx=x+20+(i%3)*(cw+10),cy=gy+row*(ch+10);
                bool sel=i==shopUiCursor;int cnt=shopUiCounts[i];
                UiBox(cx,cy,cw,ch,sel?Color.white:new Color(.99f,.98f,.95f,1),10);
                if(sel)UiBox(cx,cy,cw,5,gold,2);
                UiLeft(Scaled(cx+10,cy+14,cw-20,30),Fit(shopUiItems[i].Name(PlayerKorean),menuValue,cw-22),menuValue,ink);
                UiLabel(Scaled(cx+10,cy+46,cw-20,24),Won(shopUiItems[i].Won),menuLabel,green);
                if(cnt>0){UiBox(cx+cw-40,cy+ch-30,32,22,green,6);UiMiddle(Scaled(cx+cw-40,cy+ch-30,32,22),"×"+cnt,menuLabel,Color.white);}
                if(UiPoints(cx,cy,cw,ch))shopUiCursor=i;if(UiClick(cx,cy,cw,ch,out bool rc)){shopUiCursor=i;ShopUiAdd(i,1);}else if(rc){shopUiCursor=i;ShopUiAdd(i,-1);}
            }
            // Bottom drawer summary + green confirm button.
            UiBox(x,y+kh-82,kw,82,new Color(.90f,.87f,.80f,1),12);
            UiLabel(Scaled(x+22,y+kh-64,380,24),menuPadUsed?Say("A 담기 · X 빼기 · Y 매장/포장 · B 종료","A Add · X Remove · Y Option · B Exit"):Say("장바구니 ","Basket ")+ShopUiCount()+Say("개 · 우클릭으로 빼기"," items · R-Click remove"),menuLabel,ink);
            UiLabel(Scaled(x+22,y+kh-38,300,28),Won(ShopUiTotal()),menuCard,green);
            UiBox(x+kw-216,y+kh-64,196,46,green,10);UiLabel(Scaled(x+kw-216,y+kh-64,196,46),menuPadUsed?Say("주문 완료 (RB)","Complete (RB)"):Say("주문 완료하기","Complete Order"),menuValue,Color.white);
            if(UiClick(x+kw-216,y+kh-64,196,46,out _))ShopUiCheckout(false);
        }
    }
}
#endif
