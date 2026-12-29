#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // A visit to every larger place of the town, with pictures into a folder: what a player does there, done by itself.
    public sealed partial class RefinedSkinPreview
    {
        // -vector-render-city 5 -vector-render-city-venues <folder> look|look2|eat|serve|shop|market|town|civic|metro|home|car|wheel
        // The page on the middle screen by itself.
        private void SaveScreen(string folder,string name)
        {
            MenuCheckRequire(middlePicture!=null,"A screen in "+name);if(middlePicture==null)return;var old=RenderTexture.active;RenderTexture.active=middlePicture;var t=new Texture2D(middlePicture.width,middlePicture.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,t.width,t.height),0,0);t.Apply();RenderTexture.active=old;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"screen-"+name+".png"),t.EncodeToPNG());Destroy(t);
        }
        private static SpatialCityVenues.Site SunkSite(int stop){int n=0;foreach(var s in SpatialCityVenues.All)if(s.Sunk&&n++==stop)return s;return null;}
        private System.Collections.IEnumerator VenuesCheck(string folder,string part)
        {
            System.Collections.IEnumerator Wait(float seconds){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(completed<end&&Time.unscaledTime<late)yield return null;}
            System.Collections.IEnumerator Until(Func<bool> done,float seconds,string what){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(!done()&&completed<end&&Time.unscaledTime<late)yield return null;MenuCheckRequire(done(),what);}
            System.Collections.IEnumerator Picture(string name){yield return PlacePicture(folder,"venues-"+part+"-"+name);}
            System.Collections.IEnumerator Press(){placeScript=true;yield return null;yield return null;yield return Wait(.12f);}
            System.Collections.IEnumerator Pick(string name)
            {
                int at=-1;for(int i=0;i<choices.Count;i++)if(!choices[i].Plain&&(choices[i].Name+" "+choices[i].Value).Contains(name)){at=i;break;}
                MenuCheckRequire(InShop&&at>=0,"A button "+name+" in "+choiceTitle);if(at>=0){choice=at;yield return Press();}
            }
            SpatialCityVenues.Site Place(SpatialCityVenues.Sort sort){foreach(var s in SpatialCityVenues.All)if(s.Sort==sort)return s;return null;}
            // Stands before a thing in one of the places, as if one had walked there.
            System.Collections.IEnumerator To(SpatialCityVenues.Site s,ShopRooms.Use what,int arg=-1,float yaw=35,ShopRooms.Fit? fit=null)
            {
                var h=HouseOf(s);Indoor.Thing t=null;foreach(var q in h.Things)if(q.What==what&&!q.Taken&&(arg<0||q.Arg==arg)&&(fit==null||q.Room>=0&&h.Rooms[q.Room].Fit==fit)){t=q;break;}
                MenuCheckRequire(t!=null,s.Sort+" has "+what);if(t==null)yield break;var at=t.At;var way=t.Way;if(what==ShopRooms.Use.Staff){at+=t.Way*1.7f;way=t.Way*-1;}else if(what==ShopRooms.Use.Seat){at+=Vector3.Cross(Vector3.up,t.Way)*.5f;}
                Appear(new Vector3(at.x,t.At.y,at.z),way);footCamera.Turn(yaw,6);footCamera.Hold=1e6f;yield return Wait(.9f);MenuCheckRequire(placeNow==PlaceAct.Thing&&thingNear?.What==what,s.Sort+": at "+what+" but "+placeNow+" "+thingNear?.What);
            }
            Application.runInBackground=true;System.IO.Directory.CreateDirectory(folder);menuCheckError=null;showDrivingHud=true;cameraMode=RefinedDrivingHandling.CameraMode.Chase;scriptedDrive=true;scriptedThrottle=0;scriptedBrake=1;footOutSince=-99;
            for(float late=Time.unscaledTime+90;!CityMap&&Time.unscaledTime<late;)yield return null;MenuCheckRequire(CityMap,"A map");
            if(part.StartsWith("look",StringComparison.Ordinal))
            {
                showDrivingHud=false;var seen=new HashSet<SpatialCityVenues.Sort>();
                foreach(var s in SpatialCityVenues.All)
                {
                    if(!seen.Add(s.Sort)||(seen.Count>11)!=(part=="look2"))continue;float wide=s.HallWide,back=Mathf.Clamp(wide*.75f+4,13,26);var from=s.At(wide*.5f+wide*.42f,-s.Design.Setback-back*.8f);var to=s.At(wide*.5f,0);cityEye=new Vector3(from.x,3.4f,from.z);cityAim=new Vector3(to.x,Mathf.Min(6,s.Design.Floors*1.7f+1.5f),to.z);cityFixed=true;cameraSnap=true;yield return Wait(1.6f);yield return Picture(s.Id.ToString("00")+"-"+s.Sort);
                }
            }
            else if(part.StartsWith("kinds",StringComparison.Ordinal)||part.StartsWith("kdrive",StringComparison.Ordinal)||part.StartsWith("klids",StringComparison.Ordinal)||part.StartsWith("ktrunk",StringComparison.Ordinal))
            {
                // Every car of the list in turn: kinds looks from outside and from the seat, kdrive drives for a while and gets out. A name or 0 to 3 behind it takes only that car or a quarter of them.
                // klids gets out and opens bonnet and boot by hand.
                bool drives=part.StartsWith("kdrive",StringComparison.Ordinal),opens=part.StartsWith("klids",StringComparison.Ordinal),loads=part.StartsWith("ktrunk",StringComparison.Ordinal);string which=part.Substring(drives||loads?6:5);int share=which.Length==1?which[0]-'0':-1;showDrivingHud=false;
                for(int i=0;i<CarCatalog.Names.Length;i++)
                {
                    string name=CarCatalog.Names[i];if(share>=0?i%4!=share:which!=""&&which!=name)continue;cityFixed=false;carName=name;ResetPreview();for(float late=Time.unscaledTime+60;(spatialSession==null||carView==null||carView.Model.Name!=name)&&Time.unscaledTime<late;)yield return null;
                    MenuCheckRequire(carView!=null&&carView.Model.Name==name&&spatialSession.Car==CarSpec.For(name),"Loads "+name);if(carView==null)continue;scriptedThrottle=0;scriptedBrake=1;yield return Wait(1);
                    void Eye(float x,float y,float z,float ax,float ay,float az){carView.Cabin(out var at,out var turn);Vector3 g=new Vector3(0,-carView.Model.Shift.y,0);cityEye=transform.TransformPoint(at+turn*(new Vector3(x,y,z)-carView.Model.Shift));cityAim=transform.TransformPoint(at+turn*(new Vector3(ax,ay,az)-carView.Model.Shift));cityFixed=true;cameraSnap=true;}
                    if(opens||loads)
                    {
                        for(int end=completed+120*4;completed<end&&Mathf.Abs(DrivingForwardSpeed)>.1f;)yield return null;AskFoot();for(int end=completed+120*9;completed<end&&(boardWay!=0||!OnFoot);)yield return null;MenuCheckRequire(OnFoot,"Out of "+name);if(OnFoot)yield return loads?TrunkCheck(folder,name):LidCheck(folder,name);cityFixed=false;continue;
                    }
                    if(!drives)
                    {
                    Eye(-3.6f,1.7f,4.4f,0,.6f,.1f);yield return Wait(.4f);yield return Picture(name+"-1-front");Eye(-6.2f,1.1f,0,0,.75f,0);yield return Wait(.3f);yield return Picture(name+"-2-side");Eye(3.4f,1.8f,-4.6f,0,.6f,-.1f);yield return Wait(.3f);yield return Picture(name+"-3-back");
                    cityFixed=false;cameraMode=RefinedDrivingHandling.CameraMode.Driver;cameraSnap=true;yield return Wait(1);if(!Guiding){guideWish="Workshop";yield return Wait(.5f);}if(!musicOn){PressMusic();yield return Wait(8);}yield return Picture(name+"-4-seat");SaveScreen(folder,name);
                    cameraOrbit.Turn(22,18);yield return Wait(.5f);yield return Picture(name+"-5-console");cameraOrbit.Turn(-95,4);yield return Wait(.5f);yield return Picture(name+"-6-door");cameraOrbit.Center();continue;
                    }
                    cameraMode=RefinedDrivingHandling.CameraMode.Chase;var from=DrivingCenter;scriptedBrake=0;scriptedThrottle=.6f;yield return Wait(3);scriptedThrottle=0;scriptedBrake=1;float gone=(DrivingCenter-from).magnitude;MenuCheckRequire(gone>4&&spatialSession.Rig.DetachedWheelCount==0,name+" drives off: "+gone);yield return Wait(3);
                    AskFoot();bool free=boardWay>0;if(free){for(int end=completed+120*8;completed<end&&boardTime<1.2;)yield return null;carView.Cabin(out var a,out var q);Eye(-3.2f,1.5f,2.2f,-.6f,.8f,.1f);yield return Wait(.05f);yield return Picture(name+"-7-out");}
                    for(int end=completed+120*8;completed<end&&(boardWay!=0||!OnFoot);)yield return null;MenuCheckRequire(OnFoot,"Out of "+name);Debug.Log(FormattableString.Invariant($"VECTOR LAB CAR KINDS | {name}: drove {gone:F0} m, by the door {free}"));
                }
                cityFixed=false;
            }
            else if(part=="townlids")
            {
                // Drivers of the town at the boot and under the bonnet of their own cars.
                var done=new System.Collections.Generic.HashSet<CityLife.Car>();
                for(int shot=0;shot<6;shot++)
                {
                    CityLife.Car car=null;bool boot=shot%3!=2;yield return Until(()=>{foreach(var c in cityLife.Cars)if(c.Out!=null&&!done.Contains(c)&&cityLife.Send(c.Out,boot)){car=c;return true;}return false;},70,"Somebody is out of the car");if(car==null)break;done.Add(car);
                    var f=new Vector3((float)Math.Cos(car.Body.Heading),0,(float)Math.Sin(car.Body.Heading));var side=new Vector3(-f.z,0,f.x);var at=new Vector3((float)car.Body.Position.X,0,(float)car.Body.Position.Z)+f*(float)(car.Body.Length*(boot?-.5:.5));
                    cityEye=at+side*2.6f+f*(boot?-2.4f:2.4f)+Vector3.up*1.8f;cityAim=at+Vector3.up*.9f;cityFixed=true;cameraSnap=true;int lid=boot?1:0;string name=shot+"-"+TownFleet.Models[car.Model].Name;
                    yield return Until(()=>car.Lid[lid]>.5,8,"Opens "+name);yield return Picture(name+"-1");yield return Until(()=>car.Lid[lid]>=1,4,"Open "+name);yield return Wait(1.4f);yield return Picture(name+"-2");yield return Until(()=>car.Lid[lid]<=0,14,"Shut "+name);if(boot)MenuCheckRequire(car.Load,"Put into the boot of "+name);
                }
                cityFixed=false;
            }
            else if(part=="car"||part=="wheel")
            {
                MenuCheckRequire(carView!=null,"Needs -vector-car");
                var s=Place(SpatialCityVenues.Sort.Burger);var line=DriveThru.Line(s);ResetPreview();for(float late=Time.unscaledTime+30;spatialSession==null&&Time.unscaledTime<late;)yield return null;bool eats=part=="wheel";spatialSession.Face(eats?3:1);var start=eats?DriveThru.At(s,DriveThru.Stop.Fetch):s.OnLot(-1,SpatialCityVenues.LaneSide);spatialSession.Relocate(start.x,start.z);driveHeading=spatialSession.Heading;cameraSnap=true;yield return Wait(.6f);yield return Picture("01-street");
                System.Collections.IEnumerator Follow(Vector3 stop,string what)
                {
                    int end=completed+120*45;bool there=false;while(!there&&completed<end)
                    {
                        // Towards the middle line of the lane some metres on, slower the nearer the stop is.
                        var me=DrivingCenter;me.y=0;float best=float.MaxValue,along=0,sum=0,goal=0,bestGoal=float.MaxValue;stop.y=0;
                        for(int i=0;i+1<line.Length;i++){var a=line[i];a.y=0;var b=line[i+1];b.y=0;var d=b-a;float l=d.magnitude;d/=l;float t=Mathf.Clamp(Vector3.Dot(me-a,d),0,l),u=Mathf.Clamp(Vector3.Dot(stop-a,d),0,l),g=(a+d*t-me).magnitude,v=(a+d*u-stop).magnitude;if(g<best){best=g;along=sum+t;}if(v<bestGoal){bestGoal=v;goal=sum+u;}sum+=l;}
                        float want=along+4.6f;var to=line[line.Length-1]+(line[line.Length-1]-line[line.Length-2]).normalized*4;for(int i=0;i+1<line.Length;i++){var d=line[i+1]-line[i];float l=d.magnitude;if(want<=l){to=line[i]+d/l*want;break;}want-=l;}
                        to-=me;to.y=0;var h=spatialSession.Heading;scriptedSteer=Mathf.Clamp(Mathf.Atan2(h.z*to.x-h.x*to.z,h.x*to.x+h.z*to.z)*2.4f,-1,1);float left=goal-along,speed=DrivingForwardSpeed,pace=Mathf.Min(2.6f,Mathf.Sqrt(Mathf.Max(0,left)*1.6f));
                        there=left<.3f&&Mathf.Abs(speed)<.08f;scriptedThrottle=speed<pace-.3f?.3f:0;scriptedBrake=left<.3f?.7f:speed>pace+.15f?.25f:0;yield return null;
                    }
                    scriptedThrottle=scriptedSteer=0;scriptedBrake=1;MenuCheckRequire(there,"Drives to "+what+": "+DrivingCenter);yield return Wait(.5f);
                }
                // Close to the window of the car, as the driver sees the clerk.
                void FromSeat(bool pay){var way=spatialSession.Heading;way.y=0;way.Normalize();var left=new Vector3(-way.z,0,way.x);cityEye=DrivingCenter+left*.98f-way*.45f;cityEye.y=1.40f;cityAim=s.Booth(pay)+Vector3.up*1.42f;cityFixed=true;cameraSnap=true;}
                if(!eats)
                {
                yield return Follow(DriveThru.At(s,DriveThru.Stop.Order),"the board");MenuCheckRequire(driveAt==DriveThru.Stop.Order,"At the board: "+driveAt);yield return Picture("02-board");cameraMode=RefinedDrivingHandling.CameraMode.Driver;yield return Wait(.6f);yield return Picture("03-board-inside");
                yield return Press();yield return Pick(TownMenus.Burger[0].Name(PlayerKorean));yield return Pick(TownMenus.Burger[TownMenus.Burger.Length-1].Name(PlayerKorean));yield return Picture("04-order");MenuCheckRequire(controls!=null&&Mathf.Abs(DrivingForwardSpeed)<.2f,"Stands while ordering");yield return Pick(Say("주문 끝내기","That is all"));MenuCheckRequire(!InShop&&drive?.Order!=null,"Ordered");
                cameraMode=RefinedDrivingHandling.CameraMode.Chase;yield return Follow(DriveThru.At(s,DriveThru.Stop.Pay),"the window to pay");int before=wallet.Account;yield return Until(()=>windowClerks[0].Reach>.98f,8,"The clerk holds out the reader");yield return Picture("05-pay");FromSeat(true);yield return Wait(.4f);yield return Picture("05-pay-seat");cityFixed=false;cameraSnap=true;yield return Press();yield return Pick(Say("카드 결제","Pay by card"));MenuCheckRequire(wallet.Account<before,"Paid");
                yield return Follow(DriveThru.At(s,DriveThru.Stop.Fetch),"the window for the food");yield return Until(()=>drive?.Order?.Now==TownOrder.State.Ready,40,"Cooked");yield return Until(()=>windowClerks[1].Reach>.98f,8,"The clerk holds out the bag");yield return Picture("06-fetch");FromSeat(false);yield return Wait(.4f);yield return Picture("06-fetch-seat");yield return Press();MenuCheckRequire(bag.Count==2&&carBag,"Has the bag: "+bag.Count);yield return Until(()=>handing<.3f,4,"Hands it over");yield return Picture("06-hands-over");cityFixed=false;cameraSnap=true;yield return Until(()=>driveBag!=null&&driveBag.activeSelf&&windowClerks[1].Reach<.02f,6,"The bag is on the seat");
                }
                else
                {
                bag.Add(TownMenus.Burger[0]);carBag=true;
                cameraMode=RefinedDrivingHandling.CameraMode.Driver;yield return Wait(.6f);yield return Picture("07-bag");OpenBag();yield return Wait(.2f);yield return Picture("08-bag-open");yield return Pick(TownMenus.Burger[0].Name(PlayerKorean));MenuCheckRequire(snack!=null,"Eats");biteHeld=true;yield return Until(()=>carBite>.95f,6,"To the mouth");yield return Wait(.4f);yield return Picture("09-eats");biteHeld=false;yield return Until(()=>snack==null,30,"Eaten up");
                cameraMode=RefinedDrivingHandling.CameraMode.Chase;yield return Follow(line[line.Length-1],"the street");yield return Picture("10-street");
                }
            }
            else
            {
                AskFoot();yield return Until(()=>OnFoot&&boardWay==0,8,"Out");if(!OnFoot)yield break;footScript=(default,false);
                if(part=="wounds"){showDrivingHud=true;yield return WoundCheck(folder);}
                else if(part=="map")yield return MapCheck(folder);
                else if(part=="tower"||part=="deck")yield return TowerCheck(folder,part=="deck");
                else if(part=="wounded")yield return WoundedCheck(folder);
                else if(part=="falls")yield return FallsCheck(folder);
                else if(part=="eat")
                {
                    var s=Place(SpatialCityVenues.Sort.Burger);yield return To(s,ShopRooms.Use.Kiosk);yield return Picture("01-kiosk");yield return Press();yield return Wait(.5f);MenuCheckRequire(ShopUiOpen&&shopUiIsOrder,"The kiosk takes orders");if(ShopUiOpen){ShopUiAdd(0,1);ShopUiAdd(1,1);ShopUiAdd(shopUiItems.Length-1,1);}yield return Wait(.4f);yield return Picture("02-order");
                    int before=wallet.Account;if(ShopUiOpen)ShopUiCheckout(false);yield return null;MenuCheckRequire(wallet.Account<before&&order?.Now==TownOrder.State.Cooking,"Paid and cooking");yield return Until(()=>trayAt==TrayAt.Counter,40,"Food comes out");yield return To(s,ShopRooms.Use.Pickup);yield return Picture("03-counter");yield return Press();MenuCheckRequire(trayAt==TrayAt.Hands,"Tray in the hands");
                    footCamera.Turn(120,0);yield return Wait(.8f);yield return Picture("04-carries");yield return To(s,ShopRooms.Use.Seat,-1,60,ShopRooms.Fit.Burger);yield return Press();yield return Until(()=>seatOn!=null&&seatShare>=1&&trayAt==TrayAt.Table,6,"Sits with the tray");footCamera.Turn(85,4);yield return Wait(.6f);yield return Picture("05-table");
                    yield return Press();MenuCheckRequire(eats,"Eats");biteHeld=true;yield return Until(()=>biteTime/BiteLong>.55f,6,"A bite");yield return Wait(.4f);yield return Picture("06-bite");biteHeld=false;yield return Wait(9);yield return Picture("07-half");yield return Until(()=>order?.Now==TownOrder.State.Eaten,60,"Eaten up");yield return Picture("08-empty");footScript=(new TrafficVector(1,0),false);yield return Wait(.2f);footScript=(default,false);yield return Until(()=>seatOn==null,5,"Stands up");
                    yield return To(s,ShopRooms.Use.Return);yield return Press();MenuCheckRequire(trayAt==TrayAt.None&&order==null,"Tray back");
                }
                else if(part=="serve")
                {
                    // A clerk comes to the table.
                    var r=Place(SpatialCityVenues.Sort.Korean);yield return To(r,ShopRooms.Use.Seat);yield return Press();yield return Until(()=>seatShare>=1,5,"Sits");MenuCheckRequire(CanCall,"May call");yield return Press();yield return Wait(1.6f);MenuCheckRequire(clerkBusy,"The clerk comes");yield return Picture("09-clerk-comes");yield return Until(()=>InShop,20,"Takes the order");footCamera.Turn(60,4);yield return Wait(.5f);yield return Picture("10-clerk-asks");
                    yield return Pick(TownMenus.Korean[0].Name(PlayerKorean));yield return Pick(Say("결제하기","Pay"));yield return Until(()=>trayAt==TrayAt.Clerk,60,"Clerk brings it");yield return Wait(1);yield return Picture("11-clerk-brings");yield return Until(()=>trayAt==TrayAt.Table,25,"On the table");yield return Picture("12-served");yield return Press();biteHeld=true;yield return Until(()=>biteTime/BiteLong>.55f,6,"A spoon");yield return Wait(.4f);yield return Picture("13-spoon");biteHeld=false;yield return Until(()=>!clerkBusy,25,"The clerk goes back");
                }
                else if(part=="shop")
                {
                    // In by the door on foot, not carried through it.
                    SpatialCityPlaces.Place p=null;float near=float.MaxValue;foreach(var q in SpatialCityPlaces.All)if(q.Kind==SpatialCityPlaces.Kind.Shop&&(ShopRooms.Fit)q.Room.Fit==ShopRooms.Fit.Convenience&&(q.At-DrivingCenter).magnitude<near){near=(q.At-DrivingCenter).magnitude;p=q;}
                    foot.Position=foot.Before=new TrafficVector(p.At.x-p.Way.x*.5f,p.At.z-p.Way.z*.5f);foot.Heading=foot.HeadingBefore=Math.Atan2(p.Way.z,p.Way.x);footCamera.Behind(foot.Heading);footCamera.Turn(20,4);footCamera.Hold=1e6f;yield return Wait(.6f);yield return Picture("01-door");
                    footScript=(new TrafficVector(p.Way.x,p.Way.z).Normalized,false);yield return Until(()=>inRoom>=0&&indoor.Rooms[0].Holds(foot.Position.X,foot.Position.Z,-.5f),8,"Walks in");footScript=(default,false);yield return Wait(.6f);yield return Picture("02-inside");
                    Indoor.Thing rack=null;foreach(var t in indoor.Things)if(t.What==ShopRooms.Use.Rack&&footWorld.Free(new TrafficVector(t.At.x,t.At.z))){rack=t;break;}MenuCheckRequire(rack!=null,"A shelf");if(rack!=null){Appear(rack.At,rack.Way);footCamera.Turn(40,4);yield return Wait(.8f);yield return Press();yield return Picture("03-shelf");MenuCheckRequire(InShop,"Goods to choose");choice=0;yield return Press();MenuCheckRequire(basket.Count==1,"In the basket");yield return Pick(Say("그만 보기","Done"));}
                    Indoor.Thing clerk=null;foreach(var t in indoor.Things)if(t.What==ShopRooms.Use.Staff)clerk=t;if(clerk!=null){var at=clerk.At+clerk.Way*1.6f;Appear(new Vector3(at.x,clerk.At.y,at.z),clerk.Way*-1);yield return Wait(.6f);yield return Press();yield return Pick(Say("구매하기","Pay basket"));yield return Picture("04-till");yield return Pick(Say("카드로 결제","Pay by card"));MenuCheckRequire(bag.Count==1&&basket.Count==0,"Bought");}
                }
                else if(part=="rooms")
                {
                    // Out through the window of shops and of a house of its own: the street must be as bright as from outside.
                    // Only the way in counts: most doors are close to a side wall.
                    float Deep(){indoor.Rooms[0].Local(foot.Position.X,foot.Position.Z,out _,out float into);return into;}
                    foreach(var fit in new[]{ShopRooms.Fit.Vacant,ShopRooms.Fit.Convenience,ShopRooms.Fit.Cafe})
                    {
                        SpatialCityPlaces.Place p=null;float near=float.MaxValue;foreach(var q in SpatialCityPlaces.All)if(q.Kind==SpatialCityPlaces.Kind.Shop&&(ShopRooms.Fit)q.Room.Fit==fit&&(q.At-DrivingCenter).magnitude<near){near=(q.At-DrivingCenter).magnitude;p=q;}
                        if(p==null){MenuCheckRequire(false,"No shop: "+fit);continue;}var back=p.Way*-1;
                        Appear(p.At-p.Way*2.5f,back);footCamera.Turn(0,8);footCamera.Hold=1e6f;yield return Wait(1.2f);yield return Picture(fit+"-1-street");
                        foot.Position=foot.Before=new TrafficVector(p.At.x+p.Way.x*.5f,p.At.z+p.Way.z*.5f);foot.Heading=foot.HeadingBefore=Math.Atan2(p.Way.z,p.Way.x);footScript=(new TrafficVector(p.Way.x,p.Way.z).Normalized,false);yield return Until(()=>inRoom>=0&&Deep()>1.2f,8,"Walks in");footScript=(default,false);
                        foot.Heading=foot.HeadingBefore=Math.Atan2(back.z,back.x);footCamera.Behind(foot.Heading);footCamera.Turn(0,8);footCamera.Hold=1e6f;yield return Wait(1.2f);yield return Picture(fit+"-2-out");footCamera.Turn(180,6);footCamera.Hold=1e6f;yield return Wait(.6f);yield return Picture(fit+"-3-in");
                    }
                }
                else if(part.StartsWith("insides",StringComparison.Ordinal))
                {
                    // From the door into one shop of each kind, or only those named behind it.
                    string which=part.Substring(7);foreach(ShopRooms.Fit fit in Enum.GetValues(typeof(ShopRooms.Fit)))
                    {
                        if(which!=""&&!which.Contains(fit.ToString()))continue;SpatialCityPlaces.Place p=null;float near=float.MaxValue;foreach(var q in SpatialCityPlaces.All)if(q.Kind==SpatialCityPlaces.Kind.Shop&&(ShopRooms.Fit)q.Room.Fit==fit&&(q.At-DrivingCenter).magnitude<near){near=(q.At-DrivingCenter).magnitude;p=q;}
                        if(p==null)continue;Appear(p.At+p.Way*2.6f,p.Way);footCamera.Turn(28,14);footCamera.Hold=1e6f;yield return Wait(1.6f);yield return Picture(fit.ToString());
                    }
                }
                else if(part=="market")
                {
                    foreach(var sort in new[]{SpatialCityVenues.Sort.Market,SpatialCityVenues.Sort.Hyper})
                    {
                        var s=Place(sort);if(sort==SpatialCityVenues.Sort.Hyper){yield return To(s,ShopRooms.Use.Cart);yield return Press();MenuCheckRequire(cartOut,"A trolley");yield return Wait(.5f);yield return Picture("06-trolley");}
                        yield return To(s,ShopRooms.Use.Rack);yield return Press();choice=1;yield return Press();choice=2;yield return Press();MenuCheckRequire(basket.Count==2,"Two in the basket: "+basket.Count);yield return Picture("07-"+sort);yield return Pick(Say("그만 보기","Done"));yield return To(s,sort==SpatialCityVenues.Sort.Hyper?ShopRooms.Use.SelfCheckout:ShopRooms.Use.Checkout);yield return Press();yield return Picture("08-"+sort+"-till");yield return Pick(Say("현금으로 결제","Pay in cash"));MenuCheckRequire(basket.Count==0,"Paid at "+sort);
                    }
                    var f=Place(SpatialCityVenues.Sort.Fashion);yield return To(f,ShopRooms.Use.Fitting);yield return Press();yield return Pick(Say("옷차림 3","Look 3"));yield return Wait(.5f);footCamera.Turn(150,0);yield return Picture("09-fitting");MenuCheckRequire(tried>=0,"Wears it");ClosePanel();
                    // Upstairs on foot.
                    Appear(indoor.Rooms[0].At(.8f,.8f),indoor.Rooms[0].Into);yield return Wait(.3f);footCamera.Turn(0,10);var goes=indoor.Rooms[0].Into;footScript=(new TrafficVector(goes.x,goes.z).Normalized,false);yield return Wait(3);yield return Picture("10-stairs");float upper=indoor.Rooms[1].Corner.y;yield return Until(()=>Math.Abs(footY-upper)<.06,14,"Upstairs: "+footY);footScript=(default,false);footCamera.Turn(120,0);yield return Wait(.7f);yield return Picture("11-upstairs");
                }
                else if(part=="town")
                {
                    var b=Place(SpatialCityVenues.Sort.Bank);yield return To(b,ShopRooms.Use.Ticket);yield return Press();MenuCheckRequire(queueNumber>0,"A number");yield return Picture("01-number");yield return Until(()=>queueDesk>=0,20,"Called");yield return To(b,ShopRooms.Use.Teller,queueDesk);yield return Press();int cash=wallet.Cash;yield return Pick(Won(100000));MenuCheckRequire(wallet.Cash==cash+100000,"Cash in hand");yield return Picture("02-teller");ClosePanel();
                    yield return To(b,ShopRooms.Use.Atm);yield return Press();yield return Pick(Won(50000));MenuCheckRequire(wallet.Cash==cash+150000,"From the machine");yield return Picture("03-atm");ClosePanel();
                    var h=Place(SpatialCityVenues.Sort.Hospital);yield return To(h,ShopRooms.Use.Reception);yield return Press();yield return Pick(Say("진료 접수","Register"));yield return Picture("04-reception");yield return Until(()=>queueHouse==indoor&&queueDesk>=0,20,"The doctor calls");yield return To(h,ShopRooms.Use.Doctor,queueDesk);yield return Press();yield return Picture("05-doctor");yield return Pick(Say("진찰받기","Be examined"));MenuCheckRequire(prescribed,"A prescription");yield return To(h,ShopRooms.Use.Medicine);yield return Press();MenuCheckRequire(bag.Count==1,"Medicine");
                }
                else if(part=="civic")
                {
                    var p=Place(SpatialCityVenues.Sort.Police);yield return To(p,ShopRooms.Use.Desk);yield return Press();yield return Picture("06-police");yield return Pick(Say("분실물","Lost"));MenuCheckRequire(bag.Count==1,"The umbrella");
                    var f=Place(SpatialCityVenues.Sort.Fire);yield return To(f,ShopRooms.Use.Truck,-1,70);yield return Picture("07-truck");yield return To(f,ShopRooms.Use.Cpr);yield return Press();yield return Picture("08-cpr");for(int i=0;i<12&&cprOn;i++){placeScript=true;yield return Wait(.55f);}MenuCheckRequire(!cprOn,"CPR done");
                    var g=Place(SpatialCityVenues.Sort.Garage);yield return To(g,ShopRooms.Use.Mender);spatialSession.Relocate(g.Door.x+g.Out.x*2,g.Door.z+g.Out.z*2);yield return Wait(.6f);yield return Press();MenuCheckRequire(InShop,"An estimate");yield return Picture("09-garage");EndAsk();
                    foreach(var sort in new[]{SpatialCityVenues.Sort.School,SpatialCityVenues.Sort.University}){yield return To(Place(sort),ShopRooms.Use.Board);yield return Press();yield return Picture("10-"+sort);MenuCheckRequire(InShop,"A question");ClosePanel();}
                    var c=Place(SpatialCityVenues.Sort.Church);yield return To(c,ShopRooms.Use.Seat);yield return Press();yield return Until(()=>seatShare>=1,5,"Sits down");yield return Press();yield return Wait(.4f);MenuCheckRequire(prays,"Prays");yield return Picture("11-church");
                }
                else if(part=="metro")
                {
                    var m=MetroTrack.Current.Stops[0];yield return To(m,ShopRooms.Use.TicketMachine);yield return Picture("01-machines");yield return Press();yield return Pick(Say("1회용","Single"));MenuCheckRequire(ticket,"A ticket");yield return To(m,ShopRooms.Use.GateIn);yield return Picture("02-gate");yield return Press();yield return Until(()=>walkTo==null&&ticketUsed,8,"Through the gate");
                    var hall=indoor.Rooms[0];Appear(hall.At(.8f,9.4f),hall.Into*-1);footCamera.Turn(0,12);yield return Wait(.6f);yield return Picture("03-stairs");var down=hall.Into*-1;footScript=(new TrafficVector(down.x,down.z).Normalized,false);yield return Until(()=>inRoom==1&&Math.Abs(footY-indoor.Rooms[1].Corner.y)<.1,14,"Down to the platform");footScript=(default,false);yield return Wait(.3f);
                    var low=indoor.Rooms[1];SetTrain(0,MetroLine.Called(metro.Round)-1);foreach(var look in new[]{(X:4.2f,Z:2.6f,Way:new Vector3(.8f,0,.6f)),(X:20.5f,Z:9.5f,Way:new Vector3(-.97f,0,-.2f))}){Appear(low.At(look.X,look.Z),low.Turn(look.Way));footCamera.Turn(0,6);yield return Wait(.5f);yield return Picture("04-platform-"+(int)look.X);}
                    yield return To(m,ShopRooms.Use.Train,3);yield return Until(()=>metro.Since(0,MetroNow)>metro.Round-3.2,40,"A train comes");yield return Picture("05-train-comes");yield return Until(()=>TrainStands,20,"It stands");yield return Wait(.6f);yield return Picture("06-train");yield return Wait(3.2f);yield return Picture("07-people-get-on");
                    // On foot through the open door, and a seat.
                    var into=low.Into;footScript=(new TrafficVector(into.x,into.z).Normalized,false);yield return Until(()=>Riding,8,"On the train");var began=FootMap;yield return Wait(.7f);footScript=(default,false);footCamera.Turn(70,4);yield return Wait(.6f);yield return Picture("08-inside");
                    Indoor.Thing free=null;foreach(var q in indoor.Things)if(!q.Taken&&(free==null||(q.At-FootStands).sqrMagnitude<(free.At-FootStands).sqrMagnitude))free=q;MenuCheckRequire(free!=null,"A free seat");foot.Position=foot.Before=new TrafficVector(free.At.x+free.Way.x*.7f,free.At.z+free.Way.z*.7f);foot.Heading=foot.HeadingBefore=Math.Atan2(-free.Way.z,-free.Way.x);yield return Wait(.3f);MenuCheckRequire(placeNow==PlaceAct.Thing&&thingNear?.What==ShopRooms.Use.Seat,"At a seat: "+placeNow+" "+thingNear?.What);yield return Press();yield return Until(()=>seatShare>=1,4,"Sits");footCamera.Behind(Math.Atan2(free.Way.z,free.Way.x));footCamera.Turn(150,4);
                    yield return Until(()=>metro.Since(0,MetroNow)>MetroLine.Stands+9,40,"It goes");MenuCheckRequire((FootMap-began).Length>20,"It carries the player along: "+(FootMap-began).Length.ToString("F0")+" m");MenuCheckRequire(cityView.PassengersShown>0,"Others ride along");yield return Picture("09-seated");footCamera.Turn(-150,0);yield return Wait(.2f);yield return Picture("10-window");
                    placeScript=true;yield return Wait(1.6f);MenuCheckRequire(seatOn==null&&Riding,"Stands up in the moving train");var side=indoor.Rooms[0].Right;footCamera.Behind(Math.Atan2(side.z,side.x));int began_=rideCar;bool taken=false;yield return Wait(.3f);yield return Picture("11-aisle");
                    // Down the aisle and through the folds into the next car, while the train runs.
                    for(int end=completed+120*24;completed<end&&rideCar==began_;){var aisle=indoor.Rooms[0];aisle.Local(foot.Position.X,foot.Position.Z,out float along,out float across);var way=aisle.Right*1f+aisle.Into*Mathf.Clamp((aisle.D*.5f-across)*2,-1,1);footScript=(new TrafficVector(way.x,way.z).Normalized,false);if(along>aisle.W-1.6f&&!taken){taken=true;yield return Picture("11-folds");}yield return null;}
                    MenuCheckRequire(rideCar==began_+1&&Riding,"In the next car: "+rideCar+" after "+began_);MenuCheckRequire(changeJump>=0&&changeJump<.02f,"Nobody jumps between the cars: "+changeJump.ToString("F3")+" m");yield return Wait(1.2f);footScript=(default,false);yield return Picture("11-next-car");footCamera.Behind(Math.Atan2(-side.z,-side.x));yield return Wait(.3f);yield return Picture("11-looks-back");MenuCheckRequire(cityView.Shades>0,"People throw shadows: "+cityView.Shades);
                    double before_=0;yield return Until(()=>{metro.Train(rideTrain,MetroNow,out int s,out double since,out before_);return s==1&&MetroLine.Boards(since);},60,"At the next stop");yield return Wait(.3f);yield return Picture("12-arrived");
                    // To the nearest door and out.
                    var car=indoor.Rooms[0];car.Local(foot.Position.X,foot.Position.Z,out float ca,out _);float door=99;for(int k=0;k<MetroLine.CarDoors;k++)if(MetroLine.AtPlatform(rideCar,k)&&Math.Abs(MetroLine.DoorAt(k)+car.W*.5f-ca)<Math.Abs(door-ca))door=MetroLine.DoorAt(k)+car.W*.5f;foreach(var goal in new[]{car.At(door,car.D*.5f),car.At(door,-2.2f)})for(int end=completed+120*6;completed<end&&Riding;){var gap=new TrafficVector(goal.x,goal.z)-foot.Position;if(gap.Length<.15)break;footScript=(gap.Normalized,false);yield return null;}
                    footScript=(default,false);yield return null;yield return null;MenuCheckRequire(!Riding&&indoor?.Site==metro.Stops[1]&&inRoom==1&&Math.Abs(footY-indoor.Rooms[1].Corner.y)<.1,"Out at the next station");yield return Wait(.4f);yield return Picture("13-other-station");yield return Until(()=>metro.Since(1,MetroNow)>MetroLine.Stands+3.5,40,"It leaves");yield return Picture("14-leaves");
                    var street=SpatialCityEntrances.Of(m).Exits[0].At(0,-7);Appear(new Vector3(street.x,SpatialCityScenery.Base,street.z),m.Into);footCamera.Turn(0,4);yield return Wait(1.2f);yield return Picture("15-street");
                    // The maps down there, and both sides of the large one.
                    MenuCheckRequire(!MapBelow&&mapDeep==0,"In the street the map shows the streets");Appear(hall.At(hall.W*.5f,1.2f),hall.Into);footCamera.Turn(0,4);yield return Wait(.8f);yield return Picture("16-hall");
                    Appear(low.At(low.W*.6f,3.2f),low.Into);yield return Wait(1.2f);MenuCheckRequire(MapBelow&&mapDeep==1,"On the platform the map lies below: "+mapDeep);yield return Picture("17-map-small");
                    menuReady=true;menu=new GameMenu(gameSettings,this);menuCheck=true;xinputPads.Pretend=new XInputPads.State();yield return null;OpenTownMap();System.Collections.IEnumerator Hold(float seconds){float end=Time.unscaledTime+seconds;do{yield return null;if(BigOpenNow)ReadBigMap(Time.unscaledDeltaTime,-1);}while(Time.unscaledTime<end);}
                    yield return Hold(.5f);MenuCheckRequire(BigOpenNow&&bigBelow&&bigDeep==1&&!bigRoadThere,"The large map opens below");yield return Picture("18-map-large");bigWanted=.2f;yield return Hold(.7f);yield return Picture("19-map-near");bigWanted=BigFar;yield return Hold(.9f);yield return Picture("20-map-line");TurnBig();bigWanted=1.1f;yield return Hold(.9f);MenuCheckRequire(!bigBelow&&bigDeep==0,"Turned over to the streets");yield return Picture("21-map-streets");
                    menu.Cancel();yield return null;MenuCheckRequire(!menu.Open,"Closed again");xinputPads.Pretend=null;menuCheck=false;menuPadUsed=false;
                }
                else if(part=="stations")
                {
                    // Every stop: the square with its stairs, the stairs on the other side of the street, the hall, and the platform from both ends.
                    showDrivingHud=false;foreach(var w in SpatialCityEntrances.Ways)
                    {
                        var s=w.Station;int stop=MetroLine.Stop(s);string tag=stop+"-";
                        foreach(var e in w.Exits)
                        {
                            if(e.Number>2)break;bool own=!s.Loose&&!e.Across;var from=own?s.Plot(24,-9):e.Across?e.At(0,-6)-s.Out*9:e.At(7,-9);var to=own?s.Plot(10,7):e.At(0,2);cityEye=new Vector3(from.x,own?7:4,from.z);cityAim=new Vector3(to.x,1,to.z);cityFixed=true;cameraSnap=true;yield return Wait(1.6f);yield return Picture(tag+"1-street-"+e.Number);
                        }
                        cityFixed=false;var hall=HouseOf(s).Rooms[0];Appear(hall.At(20,3),(hall.At(6,14)-hall.At(20,3)).normalized);footCamera.Turn(0,3);footCamera.Hold=1e6f;yield return Wait(2.2f);yield return Picture(tag+"2-hall");
                        for(int storey=1;storey<HouseOf(s).Rooms.Count;storey++)
                        {
                            var low=HouseOf(s).Rooms[storey];foreach(var (x,z,way) in new[]{(5f,9.4f,new Vector3(1,0,-.22f)),(low.W-4,9f,new Vector3(-1,0,-.22f)),(33f,7f,MetroLine.Tracked(stop,storey,false)?new Vector3(-.35f,0,1):new Vector3(-.35f,0,-1))}){Appear(low.At(x,z),low.Turn(way.normalized));footCamera.Turn(0,4);yield return Wait(.7f);yield return Picture(tag+"3-platform-"+storey+"-"+(int)x);}
                        }
                    }
                    // Out of the first door of the first car and out of the last door of the last one.
                    foreach(bool last in new[]{false,true})
                    {
                        int car=last?MetroLine.Cars-1:0,door=last?MetroLine.CarDoors-1:0,stop=1;var low=HouseOf(metro.Stops[stop]).Rooms[1];int k=car*MetroLine.CarDoors+door;Appear(low.At(low.W*.5f+MetroLine.Door(k),low.D-MetroLine.Edge-1.2f),low.Into);yield return Wait(.5f);SetTrain(stop,metro.Round-3);yield return Until(()=>TrainStands,12,"A train at door "+k);yield return Wait(4.5f);
                        var into=low.Into;footScript=(new TrafficVector(into.x,into.z).Normalized,false);yield return Until(()=>Riding,8,"In by door "+k);yield return Wait(.5f);MenuCheckRequire(rideCar==car,"In car "+rideCar+", not "+car);footScript=(new TrafficVector(-into.x,-into.z).Normalized,false);yield return Until(()=>!Riding,8,"Out by door "+k);yield return Wait(.5f);footScript=(default,false);yield return Picture("7-door-"+k);
                    }
                }
                else if(part=="rides")
                {
                    // From every edge of every station with the next train to the next station: both ways on both lines. Between
                    // the stops the clock of the trains is put forward; in and out it goes on foot through the doors.
                    showDrivingHud=true;footCamera.Hold=1e6f;MenuCheckRequire(metros==null||metros.Length==6,"Six tracks");var words=Environment.GetCommandLineArgs();int only=Array.IndexOf(words,"-vector-ride-track");only=only>=0?int.Parse(words[only+1]):-1;int rides=0,planned=0;for(int n=0;n<MetroTrack.All.Length;n++)if(only<0||only==n)foreach(var call in MetroTrack.All[n].Calls)
                    {
                        var track=MetroTrack.All[n];planned++;string tag=(track.Line+1)+(track.Way==0?"up":"down")+"-"+call.Index;var room=HouseOf(call.Site).Rooms[call.Level];int k=1+call.Index%(MetroLine.Doors-2);var stand=call.At(call.W*.5f+MetroLine.Door(k),call.Edge-1.3f);
                        Appear(stand,call.Into);footCamera.Turn(0,4);yield return null;yield return Until(()=>metroLife!=null&&wagons!=null,30,"The trains are there");SetTrain(call,track.Round-2.4);yield return Wait(.4f);if(call.Index<2)yield return Picture(tag+"-1-comes");
                        yield return Until(()=>TrainStands,14,"A train at "+MetroLine.Name(call.Station,false));if(call.Index<2)yield return Picture(tag+"-2-stands");
                        // Those who get off have the way first.
                        yield return Wait(2.2f);footScript=(new TrafficVector(call.Into.x,call.Into.z).Normalized,false);for(float end=Time.unscaledTime+7;!Riding&&Time.unscaledTime<end;)yield return null;
                        // Somebody stood in the door: round them, as a player would.
                        if(!Riding&&TrainStands)
                        {
                            var into=new TrafficVector(call.Into.x,call.Into.z).Normalized;Debug.Log(FormattableString.Invariant($"VECTOR LAB RIDE BLOCKED | {MetroLine.Name(call.Station,false)}, {(FootMap-new TrafficVector(stand.x,stand.z)).Length:F2} m from the start"));yield return Picture(tag+"-blocked");
                            for(int turn=0;turn<6&&!Riding&&TrainStands;turn++){footScript=(turn%3==0?into*-1:turn%3==1?into.Left*(turn<3?1:-1):into,false);for(float end=Time.unscaledTime+(turn%3==2?1.6f:.35f);!Riding&&Time.unscaledTime<end;)yield return null;}
                        }
                        MenuCheckRequire(Riding,"On the train at "+MetroLine.Name(call.Station,false));if(!Riding){footScript=(default,false);continue;}
                        yield return Wait(.5f);footScript=(default,false);MenuCheckRequire(rideTrack==track&&rideStop==call.Index,"In the train of this side");yield return Until(()=>{rideTrack.Train(rideTrain-rideTrack.First,MetroNow,out int _,out double u,out double _);return u>MetroLine.Stands+3.5;},25,"It goes");
                        var there=track.Calls[(call.Index+1)%track.Calls.Length];double left;rideTrack.Train(rideTrain-rideTrack.First,MetroNow,out int gone,out double since,out _);MenuCheckRequire(gone==call.Index,"From this stop");left=track.Run[gone]+MetroLine.Stands-since;var began=FootMap;if(call.Index<2){footCamera.Behind(foot.Heading+1.2);yield return Wait(.3f);yield return Picture(tag+"-3-rides");}
                        // On until shortly before the next one.
                        rideTrack.Train(rideTrain-rideTrack.First,MetroNow,out _,out since,out _);left=track.Run[gone]+MetroLine.Stands-since;metroHeld-=left-3;yield return Until(()=>{rideTrack.Train(rideTrain-rideTrack.First,MetroNow,out int at,out double u,out _);return at==there.Index&&MetroLine.Boards(u);},14,"It comes to "+MetroLine.Name(there.Station,false));MenuCheckRequire((FootMap-began).Length>40,"It carries the player along");
                        var car=indoor.Rooms[0];foreach(float depth in new[]{car.D*.5f,-2.4f}){float door=99;car.Local(foot.Position.X,foot.Position.Z,out float a,out _);for(int i=0;i<MetroLine.CarDoors;i++)if(MetroLine.AtPlatform(rideCar,i)&&Math.Abs(MetroLine.DoorAt(i)+car.W*.5f-a)<Math.Abs(door-a))door=MetroLine.DoorAt(i)+car.W*.5f;var goal=car.At(door,depth);for(int end=completed+120*6;completed<end&&Riding;){var gap=new TrafficVector(goal.x,goal.z)-foot.Position;if(gap.Length<.15)break;footScript=(gap.Normalized,false);yield return null;}}
                        footScript=(default,false);yield return null;yield return null;bool right=!Riding&&indoor?.Site==there.Site&&inRoom==there.Level&&Math.Abs(footY-indoor.Rooms[there.Level].Corner.y)<.1;MenuCheckRequire(right,"Out at "+MetroLine.Name(there.Station,false)+" on storey "+there.Level+": "+(Riding?"riding":indoor?.Site==null?"nowhere":MetroLine.Name(indoor.Site.Number,false)+" "+inRoom));
                        if(right){var d=new Vector3((float)foot.Position.X,0,(float)foot.Position.Z)-there.At(0,0);float b=Vector3.Dot(d,there.Into);MenuCheckRequire(b>there.Edge-4&&b<there.Edge+.1f,"Beside the track it came on: "+b.ToString("F1"));rides++;}if(call.Index<2){yield return Wait(.3f);yield return Picture(tag+"-4-there");}
                        Debug.Log("VECTOR LAB RIDE | "+MetroLine.Title(track.Line,false)+" "+MetroLine.Way(track.Line,track.Way,false)+": "+MetroLine.Name(call.Station,false)+" to "+MetroLine.Name(there.Station,false)+(right?" ok":" FAIL"));if(Riding){EndRide();}
                    }
                    MenuCheckRequire(SpatialCity.Seoul&&planned>0&&rides==planned,"Rides that worked: "+rides+" of "+planned);Debug.Log("VECTOR LAB RIDES | "+rides+" of "+planned);
                }
                else if(part=="kiosk")
                {
                    // Ordering with the mouse alone. The clicks are given to the screen as the mouse would give them.
                    System.Collections.IEnumerator Click(float x,float y,int button=0){uiMouseAt=new Vector2(x*menuScale,y*menuScale);uiMouseMoved=true;uiMouseButton=button;for(int i=0;i<90&&uiMouseButton>=0;i++)yield return null;yield return null;yield return null;}
                    var s=Place(SpatialCityVenues.Sort.Burger);yield return To(s,ShopRooms.Use.Kiosk);yield return Press();yield return Wait(.6f);MenuCheckRequire(ShopUiOpen&&shopUiMode==ShopUiMode.Kiosk,"The kiosk is open");
                    for(int brand=0;brand<3&&ShopUiOpen;brand++)
                    {
                        shopUiBrand=brand;yield return Wait(.2f);int items=0,takes=0;float w=UiWidth,h=UiHeight,kw=Mathf.Min(700,w-100),kh=Mathf.Min(560,h-64),x=w*.5f-kw*.5f,y=h*.5f-kh*.5f;var had=new HashSet<int>();for(int i=0;i<shopUiCounts.Length;i++)shopUiCounts[i]=0;
                        // All over the screen but for the row with the way out and the one where it is paid.
                        for(float b=y+66;b<y+kh-90;b+=22)for(float a=x+30;a<x+kw-20;a+=60){int n=ShopUiCount();bool away=shopUiToGo;yield return Click(a,b);if(!ShopUiOpen)break;if(ShopUiCount()>n){MenuCheckRequire(shopUiCounts[shopUiCursor]>0,"What is pointed at is taken");had.Add(shopUiCursor);n=ShopUiCount();yield return Click(a,b,1);MenuCheckRequire(ShopUiCount()==n-1,"The right button puts it back");items++;}else if(shopUiToGo!=away)takes++;}
                        MenuCheckRequire(ShopUiOpen&&had.Count==shopUiItems.Length&&items>0&&takes>0,"Brand "+brand+": "+had.Count+" of "+shopUiItems.Length+" things, "+takes+" times the way to eat");yield return Picture("brand-"+brand);Debug.Log("VECTOR LAB KIOSK | brand "+brand+": "+had.Count+" of "+shopUiItems.Length+" things by mouse, way to eat "+takes);
                        if(brand==2){yield return Wait(.3f);ShopUiAdd(0,1);int before=wallet.Account;Debug.Log("VECTOR LAB KIOSK | in the basket "+ShopUiCount());yield return Click(x+kw-110,y+kh-40);MenuCheckRequire(!ShopUiOpen&&wallet.Account<before&&order!=null&&order.Now!=TownOrder.State.Choosing,"Paid with the mouse: open "+ShopUiOpen+", "+before+" to "+wallet.Account+", order "+order?.Now+", basket "+ShopUiCount()+", click "+uiMouseButton+", notice "+toastText);if(ShopUiOpen){yield return Picture("not-paid");CloseShopUi();}}
                    }
                    // A question with buttons.
                    int picked=-1;Ask("?",i=>{picked=i;EndAsk();},null);foreach(string name in new[]{"A","B","C"})choices.Add((name,"",false));yield return Wait(.2f);for(float b=UiHeight-230;b<UiHeight-40&&InShop;b+=20)yield return Click(UiWidth*.5f,b);yield return Wait(.2f);MenuCheckRequire(picked==1,"The middle button is clicked: "+picked+", still asked "+InShop+", choice "+choice);if(InShop)EndAsk();
                }
                else if(part=="brink")
                {
                    // With the back to the tracks and all round: the view stays on the platform and under its ceiling.
                    showDrivingHud=true;footCamera.Hold=1e6f;int seen=0;float highest=-99,past=-99;
                    for(int stop=0;stop<11;stop++)
                    {
                        var site=SunkSite(stop);if(site==null)break;var house=HouseOf(site);
                        for(int storey=1;storey<house.Rooms.Count;storey++)foreach(bool back in new[]{false,true})
                        {
                            if(!MetroLine.Tracked(stop,storey,back))continue;var low=house.Rooms[storey];float edge=back?0:low.D-MetroLine.Edge,inside=back?1:-1;Appear(low.At(low.W*.5f+3,edge+inside*.9f),low.Into*inside);footCamera.Turn(0,4);yield return Wait(.3f);
                            for(int zoom=0;zoom<2;zoom++){footCamera.Magnify(zoom==0?0:-6);for(int k=0;k<24;k++){footCamera.Turn(15,k%6==0?-8:k%6==3?8:0);yield return null;yield return null;var eye=transform.InverseTransformPoint(drivingCamera.transform.position);low.Local(eye.x,eye.z,out float _,out float b);highest=Mathf.Max(highest,eye.y-low.Corner.y);past=Mathf.Max(past,(b-edge)*-inside);seen++;}}
                            footCamera.Magnify(6);if(stop<2){footCamera.Behind(foot.Heading);yield return Wait(.5f);yield return Picture(stop+"-"+storey+(back?"-back":"-front"));}
                        }
                    }
                    MenuCheckRequire(seen>300&&highest<3.6f&&past<0,FormattableString.Invariant($"{seen} looks, highest {highest:F2} m over the platform, {past:F2} m past the edge"));Debug.Log(FormattableString.Invariant($"VECTOR LAB BRINK | {seen} looks, highest {highest:F2} m, {-past:F2} m short of the glass"));
                }
                else if(part=="glide")
                {
                    // The small map against the street around it, walking: how evenly it moves, and pictures one after the other.
                    showDrivingHud=true;footCamera.Hold=1e6f;foot.Position=foot.Before=new TrafficVector(9.6,40);footY=FootGround(9.6,40);foot.Heading=foot.HeadingBefore=Math.PI*.5;footView.Settle();FindHouse();footCamera.Behind(foot.Heading);yield return Wait(1.5f);
                    footScript=(new TrafficVector(0,1),false);yield return Wait(1);var drawn=new List<double>();var stepped=new List<double>();var was=DrawnPlace;var old=MapPlace;for(int i=0;i<240;i++){yield return new WaitForEndOfFrame();double dt=Math.Max(1e-4,Time.unscaledDeltaTime);var a=DrawnPlace;var b=MapPlace;drawn.Add((a-was).Length/dt);stepped.Add((b-old).Length/dt);was=a;old=b;}
                    double Rough(List<double> v){double m=0,q=0;foreach(double d in v)m+=d/v.Count;foreach(double d in v)q+=(d-m)*(d-m)/v.Count;return Math.Sqrt(q)/Math.Max(.01,m);}
                    Debug.Log(FormattableString.Invariant($"VECTOR LAB GLIDE | drawn {Rough(drawn):F3}, by steps {Rough(stepped):F3}, at {1/Time.smoothDeltaTime:F0} pictures a second"));MenuCheckRequire(Rough(drawn)<Rough(stepped)*.7,"The map glides: "+Rough(drawn).ToString("F3")+" against "+Rough(stepped).ToString("F3"));
                    var sharp=new List<double>();for(int i=0;i<10;i++){footCamera.Turn(1.2f,0);yield return new WaitForEndOfFrame();var shot=new Texture2D(Screen.width/2,Screen.height,TextureFormat.RGB24,false);shot.ReadPixels(new Rect(0,0,Screen.width/2,Screen.height),0,0);shot.Apply();
                        // How sharp the ground is between the small map and the figure, in its softest part against the whole.
                        int wide=shot.width,x0=(int)(wide*.44f),x1=(int)(wide*.62f),y1=(int)(shot.height*.26f);var all=shot.GetPixels32();var parts=new List<double>();for(int by=8;by+48<y1;by+=48)for(int bx=x0;bx+48<x1;bx+=48){double e=0;for(int py=by;py<by+48;py++)for(int px=bx;px<bx+48;px++)e+=Math.Abs(all[py*wide+px].g-all[py*wide+px+1].g)+Math.Abs(all[py*wide+px].g-all[(py+1)*wide+px].g);parts.Add(e/(48*48));}
                        double whole=0;foreach(double e in parts)whole+=e/parts.Count;sharp.Add(whole);RenderCapture.Save(shot,System.IO.Path.Combine(folder,"glide-"+i+".png"));Destroy(shot);yield return null;}footScript=(default,false);
                    sharp.Sort();Debug.Log(FormattableString.Invariant($"VECTOR LAB GLIDE | ground sharpness from {sharp[0]:F2} to {sharp[sharp.Count-1]:F2}"));MenuCheckRequire(sharp[0]>sharp[sharp.Count-1]*.7,"The ground beside the map is as sharp in every picture: "+sharp[0].ToString("F2")+" to "+sharp[sharp.Count-1].ToString("F2"));
                }
                else if(part=="below")
                {
                    // The town rests while the eye is on a platform, and all of it is back before the eye is in the hall again.
                    showDrivingHud=false;footCamera.Hold=1e6f;int Off(){int n=0;foreach(var r in cityView.Town)if(r.forceRenderingOff)n++;return n;}
                    foreach(int stop in new[]{1,6})
                    {
                        var rooms=HouseOf(SunkSite(stop)).Rooms;var hall=rooms[0];var low=rooms[1];Appear(hall.At(20,3),hall.Into);footCamera.Turn(0,4);yield return Wait(2);MenuCheckRequire(!cityView.Deep&&Off()==0,"In the hall the town is there: "+Off());yield return Picture(stop+"-1-hall");
                        Appear(low.At(20,9),low.Right);footCamera.Turn(0,4);yield return Wait(2);int rest=Off();MenuCheckRequire(cityView.Deep&&rest>500,"On the platform it rests: "+rest);MenuCheckRequire(cityView.PassengersShown>0&&cityView.PassengersVeiled==0,"People wait: "+cityView.PassengersShown+", hidden "+cityView.PassengersVeiled);yield return Picture(stop+"-2-platform");
                        // Up and down as on the stairs, faster than anybody walks, and what the longest picture took.
                        var at=low.At(20,9);cityEye=new Vector3(at.x,low.Corner.y+1.6f,at.z);cityAim=cityEye+low.Right;cityFixed=true;float most=0,spent=0;int shown=0;for(int trip=0;trip<4;trip++)
                        {
                            float from=trip%2==0?low.Corner.y+1.6f:hall.Corner.y+1.6f,to=trip%2==0?hall.Corner.y+1.6f:low.Corner.y+1.6f;/* Without the time that the picture before and the counting below took. */yield return Wait(trip==0?1:.1f);string slow="";for(float s=0;s<1;s+=Time.unscaledDeltaTime/1.2f){float y=Mathf.Lerp(from,to,s);cityEye=new Vector3(at.x,y,at.z);cityAim=cityEye+low.Right;yield return null;most=Mathf.Max(most,Time.unscaledDeltaTime*1000);spent+=Time.unscaledDeltaTime*1000;shown++;if(Time.unscaledDeltaTime>.03f)slow+=FormattableString.Invariant($" {Time.unscaledDeltaTime*1000:F0} at {y:F1}");if(y>hall.Corner.y+.8f)MenuCheckRequire(trip%2!=0||cityView.Veiled==0,"All back at eye height "+y.ToString("F1")+": "+cityView.Veiled);}
                            if(slow!="")Debug.Log("VECTOR LAB BELOW | trip "+trip+":"+slow);yield return Wait(.4f);MenuCheckRequire(trip%2==0?!cityView.Deep&&Off()==0:cityView.Deep&&Off()>rest*.98f&&cityView.PassengersVeiled==0,"After trip "+trip+": "+Off()+" of "+rest);
                        }
                        Debug.Log(FormattableString.Invariant($"VECTOR LAB BELOW | station {stop}: {rest} things rest, longest picture on the stairs {most:F1} ms, mean {spent/shown:F1}"));/* A computer that is busy with something else is slow all the way. */MenuCheckRequire(most<35+spent/shown*2,"The stairs are felt: "+most.ToString("F0")+" ms");cityFixed=false;var way=SpatialCityEntrances.Of(HouseOf(SunkSite(stop)).Site).Exits[0].At(0,-7);Appear(new Vector3(way.x,SpatialCityScenery.Base,way.z),low.Into);yield return Wait(1);MenuCheckRequire(!cityView.Deep&&Off()==0,"In the street all is there: "+Off());yield return Picture(stop+"-3-street");
                    }
                }
                else if(part=="landmarks")
                {
                    // Through the great gate up to the throne, over the bridge to the pavilion, into the hall of the city and into the station, all on foot.
                    footCamera.Hold=1e6f;double highest=0;float jump=0;System.Collections.IEnumerator March(string name,double low,double high,params (float X,float Z)[] way)
                    {
                        Appear(new Vector3(way[0].X,SpatialCityScenery.Base,way[0].Z),new Vector3(way[1].X-way[0].X,0,way[1].Z-way[0].Z).normalized);yield return Wait(1.2f);double before=footY;highest=footY;jump=0;for(int i=1;i<way.Length;i++)
                        {
                            int end=completed+120*60;while(completed<end){var gap=new TrafficVector(way[i].X,way[i].Z)-foot.Position;if(gap.Length<.35)break;footScript=(gap.Normalized,gap.Length>5);footCamera.Behind(gap.Angle);jump=Mathf.Max(jump,Mathf.Abs((float)(footY-before)));before=footY;highest=Math.Max(highest,footY);yield return null;}
                            MenuCheckRequire((new TrafficVector(way[i].X,way[i].Z)-foot.Position).Length<.6,name+": stuck before "+i+" at "+foot.Position.X.ToString("F1")+" "+foot.Position.Z.ToString("F1"));footScript=(default,false);yield return Wait(.3f);yield return Picture(name+"-"+i);
                        }
                        MenuCheckRequire(highest>low&&highest<high,name+": as high as "+highest.ToString("F2"));MenuCheckRequire(jump<.45f,name+": a jump of "+jump.ToString("F2")+" m");
                    }
                    yield return March("1-throne",3.2,3.8,(1880,128),(1880,160),(1880,212),(1880,250),(1880,273.4f));yield return March("2-pavilion",.8,1.4,(1827,291),(1811.5f,291.6f),(1811.8f,304));yield return March("3-lobby",0,.5,(1821,96),(1821,82),(1828,81.6f));yield return March("4-station",0,.5,(1822,-198.4f),(1804,-198.4f),(1803,-207.5f),(1783,-207.5f));yield return March("5-lawn",0,.5,(1822,-52),(1822,-15),(1800,2));
                }
                else if(part=="entrance")
                {
                    // From the street to the gates and up again by another exit, all of it on foot. First the station under the crossing, then one of the others.
                    var ways=SpatialCityEntrances.Ways;MenuCheckRequire(ways.Length>1,"Stations: "+ways.Length);if(ways.Length<2)yield break;bool black=false;float drop=0;double high=footY;footCamera.Hold=1e6f;
                    System.Collections.IEnumerator Legs(System.Collections.Generic.List<Vector3> way,string name,int[] shots)
                    {
                        for(int i=0;i<way.Count;i++)
                        {
                            for(int end=completed+120*45;completed<end;){var gap=new TrafficVector(way[i].x,way[i].z)-foot.Position;if(gap.Length<.3)break;footScript=(gap.Normalized,gap.Length>5);footCamera.Behind(gap.Angle);black|=FootSwapping;drop=Mathf.Max(drop,Mathf.Abs((float)(footY-high)));high=footY;yield return null;if(completed>=end-2)MenuCheckRequire(false,name+": stuck before "+i+" at "+foot.Position.X.ToString("F1")+" "+foot.Position.Z.ToString("F1"));}
                            if(Array.IndexOf(shots,i)>=0)yield return Picture(name+"-"+i);
                        }
                        footScript=(default,false);
                    }
                    foreach(int pick in new[]{0,1})
                    {
                        var w=ways[pick];var s=w.Station;var e=w.Exits[pick==0?1:0];string tag=(pick==0?"a":"b");Appear(e.At(.4f,-6),e.Into);high=footY;yield return Wait(2.5f);yield return Picture(tag+"-0-street");
                        var way=new System.Collections.Generic.List<Vector3>();var bends=w.WayIn(e,.3f);foreach(var p in bends)way.Add(s.At(p.x,p.z));way.Insert(2,e.At(.3f,4.6f));way.Add(s.At(11f,2.4f));yield return Legs(way,tag+"-1-down",new[]{1,2,3,4,5,6,7});
                        yield return Wait(.6f);MenuCheckRequire(indoor?.Site==s&&inRoom==0,"In the hall on foot");MenuCheckRequire(cityView.HallShown(s),"The hall is there");yield return Picture(tag+"-2-hall");footCamera.Turn(70,0);yield return Wait(.3f);yield return Picture(tag+"-2-shops");
                        var up=w.Exits[w.Exits.Count-1];way.Clear();bends=w.WayIn(up,-.3f);for(int i=bends.Count-1;i>=0;i--)way.Add(s.At(bends[i].x,bends[i].z));yield return Legs(way,tag+"-3-up",new[]{0,1,2,3,4});yield return Wait(.5f);MenuCheckRequire(footY>-.1&&WayDown==0&&indoor?.Site!=s,"In the street again: "+footY.ToString("F2"));yield return Picture(tag+"-4-street");
                    }
                    MenuCheckRequire(!black,"It never turns black on the way");MenuCheckRequire(drop<.45f,"No jump on the way: "+drop.ToString("F2")+" m");
                    var o=ways[1].Exits[0];var side_=o.At(9,-6);cityEye=transform.TransformPoint(new Vector3(side_.x,7,side_.z));cityAim=transform.TransformPoint(o.At(0,3));cityFixed=true;cameraSnap=true;yield return Wait(.6f);yield return Picture("9-from-above");cityFixed=false;
                }
                else if(part=="passengers")
                {
                    // The gates from both sides, and people at whatever they do in a station, seen from a few steps away.
                    var s=SpatialCityEntrances.Ways[0].Station;var home=HouseOf(s);var hall=home.Rooms[0];void Stand(Indoor.Room r,float x,float z,float tx,float tz,float down){Appear(r.At(x,z),(r.At(tx,tz)-r.At(x,z)).normalized);footCamera.Turn(0,down);}
                    Stand(hall,12,3.4f,7,5,4);yield return Wait(4);yield return Picture("01-gates");Stand(hall,3.2f,10.5f,7,4.6f,6);yield return Wait(1);yield return Picture("02-gates-behind");Stand(hall,8.9f,4.0f,7,4.9f,20);yield return Wait(.6f);yield return Picture("03-gate-near");Stand(hall,15,5.5f,24,12,4);yield return Wait(1.5f);yield return Picture("04-hall");
                    for(float end=Time.unscaledTime+12;Time.unscaledTime<end&&!Array.Exists(gateOpen,o=>o>.9f);)yield return null;Stand(hall,9.6f,7.0f,7,4.4f,12);yield return Wait(.3f);for(float end=Time.unscaledTime+20;Time.unscaledTime<end&&!Array.Exists(gateOpen,o=>o>.9f);)yield return null;yield return Picture("05-gate-open");
                    // Whatever they are at, as it comes along, seen from a few steps away.
                    var open=new List<MetroLife.Does>{MetroLife.Does.Ticket,MetroLife.Does.TopUp,MetroLife.Does.Ask,MetroLife.Does.Order,MetroLife.Does.Meal,MetroLife.Does.Coffee,MetroLife.Does.Wash,MetroLife.Does.Browse,MetroLife.Does.Pay,MetroLife.Does.Bench};int stop=metro.Stop(s);
                    // The town may run slowly while pictures are taken: they get on with it a little faster until somebody is worth one.
                    void Hurry(){for(int i=0;i<5;i++)metroLife.Step(1/50.0,metroStepped);}
                    void From(Indoor.Room r,Vector3 eye,Vector3 aim){cityEye=transform.TransformPoint(eye+Vector3.up*1.6f);cityAim=transform.TransformPoint(aim+Vector3.up*1.0f);cityFixed=true;cameraSnap=true;}
                    bool Look(MetroLife.Rider who,Indoor.Room r)
                    {
                        float best=-1;Vector3 eye=default;var at=r.At((float)who.X,(float)who.Z);for(int i=0;i<16;i++)foreach(float far in new[]{2.6f,2.0f,1.5f})
                        {
                            double a=who.Heading+(i-8)*Math.PI/8;var q=r.At((float)(who.X+Math.Cos(a)*far),(float)(who.Z+Math.Sin(a)*far));if(!r.Holds(q.x,q.z,-.4f)||!home.Free(q.x,q.z,r.Corner.y,.25))continue;bool clear=true;foreach(var p in metroLife.People)if(p!=who&&!p.Aboard&&p.Stop==stop){var o=r.At((float)p.X,(float)p.Z);if((o-q).magnitude<.9f)clear=false;}for(float u=.2f;u<far-.75f;u+=.2f){var o=Vector3.Lerp(q,at,u/far);if(!home.Free(o.x,o.z,r.Corner.y+.9f,.04))clear=false;}if(!clear)continue;
                            float score=1-Math.Abs(Math.Abs(i-8)-4)*.1f+far*.1f;if(score>best){best=score;eye=q;}
                        }
                        if(best<0)return false;From(r,eye,at);return true;
                    }
                    Stand(hall,13,5.0f,30,9,4);for(float end=Time.unscaledTime+150;Time.unscaledTime<end&&open.Count>0;)
                    {
                        MetroLife.Rider who=null;foreach(var p in metroLife.People)if(!p.Aboard&&p.Now!=MetroLife.State.Gone&&p.Stop==stop&&p.Level==0&&open.Contains(p.At)&&(p.Seat>=1||p.At!=MetroLife.Does.Meal&&p.At!=MetroLife.Does.Coffee&&p.At!=MetroLife.Does.Bench)&&Look(p,hall)){who=p;break;}
                        if(who==null){Hurry();yield return null;continue;}var what=who.At;yield return Wait(1.1f);if(who.At!=what)continue;open.Remove(what);yield return Picture("1-"+what);
                    }
                    cityFixed=false;MenuCheckRequire(open.Count==0,"Nobody at "+string.Join(", ",open));
                    From(hall,hall.At(20,9.5f),hall.At(30,8));yield return Wait(.6f);yield return Picture("20-hall");
                    // What the people cost: frames with them and without.
                    var pace=new float[2];int seen=0;for(int k=0;k<4;k++){seen=Math.Max(seen,cityView.VeilPassengers(k%2==1));for(int i=0;i<5;i++)yield return null;float from=Time.unscaledTime;int n=0;while(Time.unscaledTime<from+2){n++;yield return null;}pace[k%2]+=(Time.unscaledTime-from)/n*500;}cityView.VeilPassengers(false);Debug.Log(FormattableString.Invariant($"VECTOR LAB PASSENGERS | {seen} drawn | a frame takes {pace[0]:F1} ms with them, {pace[1]:F1} ms without"));From(hall,hall.At(39.6f,6.2f),hall.At(30,9.4f));yield return Wait(.6f);yield return Picture("21-tables");for(float end=Time.unscaledTime+60;Time.unscaledTime<end&&!closets.Exists(c=>c.Open<=0);){if(!closets.Exists(c=>c.Open<1))Hurry();yield return null;}var closet=closets.Find(c=>c.Open<=0);MenuCheckRequire(closet!=null,"A closet is taken");if(closet!=null){From(hall,closet.At+hall.Into*2.4f+hall.Right*.9f,closet.At+hall.Right*.3f);yield return Wait(.5f);yield return Picture("22-closet");}cityFixed=false;
                    var low=home.Rooms[1];Stand(low,5,6.5f,30,6,5);SetTrain(metro.Stop(s),metro.Round-22);yield return Wait(4);yield return Picture("30-platform");Stand(low,low.W*.5f,2.4f,low.W*.5f+12,8,5);yield return Wait(.6f);yield return Picture("31-platform");Stand(low,9,3,2,10,5);yield return Wait(3);yield return Picture("32-waiting");
                }
                else if(part=="concourse")
                {
                    // The hall with its shops and offices, from places where one stands, and what they do.
                    var s=SpatialCityEntrances.Ways[0].Station;var hall=HouseOf(s).Rooms[0];void Stand(float x,float z,float tx,float tz){Appear(hall.At(x,z),(hall.At(tx,tz)-hall.At(x,z)).normalized);footCamera.Turn(0,3);}
                    Stand(14,2,14,9);yield return Wait(3);yield return Picture("01-front");Stand(21,5.5f,33,13);yield return Wait(1);yield return Picture("02-row");Stand(26.5f,9.6f,26.7f,14);yield return Wait(.6f);yield return Picture("03-convenience");Stand(31.5f,9.6f,31.5f,14);yield return Wait(.6f);yield return Picture("04-bakery");
                    Stand(33.9f,8.9f,36,14);yield return Wait(.6f);yield return Picture("05-cafe");Stand(38.6f,8.9f,40,14);yield return Wait(.6f);yield return Picture("06-snacks");Stand(21.2f,9.9f,21.2f,14);yield return Wait(.6f);yield return Picture("07-tickets");Stand(14.2f,11.5f,14.2f,16);yield return Wait(.6f);yield return Picture("08-machines");
                    Stand(33.4f,9.6f,34.6f,5);yield return Wait(.6f);yield return Picture("09-toilets");Stand(35,4.4f,32,1);yield return Wait(.6f);yield return Picture("10-inside");Stand(37,4.4f,40,1);yield return Wait(.6f);yield return Picture("11-inside");Stand(37,7.4f,42,7.6f);yield return Wait(.6f);yield return Picture("12-lockers");Stand(13,9,13,0);yield return Wait(.6f);yield return Picture("13-exits");
                    yield return To(s,ShopRooms.Use.TopUp);yield return Press();yield return Pick(Say("교통카드 구입","Buy a transit card"));MenuCheckRequire(transitCard==0,"A card");yield return Press();yield return Pick(Say("충전","Top up"));MenuCheckRequire(transitCard>0,"Filled: "+transitCard);yield return Wait(.3f);yield return Picture("14-card");if(InShop)ClosePanel();
                    ticket=false;int had=transitCard;yield return To(s,ShopRooms.Use.GateIn);yield return Press();yield return Wait(2.5f);MenuCheckRequire(transitCard==had-Fare,"Paid at the gate: "+transitCard);
                    foreach(int k in new[]{0,1,2,3}){var stall=ShopRooms.Stalls[k];Stand((stall.X0+stall.X1)*.5f,10.9f,(stall.X0+stall.X1)*.5f,14);yield return Wait(.3f);MenuCheckRequire(FitHere==stall.Fit,"At the shop: "+FitHere);}Stand(12,6,12,9);yield return Wait(.3f);MenuCheckRequire(FitHere==ShopRooms.Fit.Metro,"In the hall: "+FitHere);
                    // Each shop has its own clerk; what is ordered comes out in the same shop.
                    var home=HouseOf(s);foreach(int k in new[]{0,1,2,3})
                    {
                        Indoor.Thing clerk=null;foreach(var q in home.Things)if(q.What==ShopRooms.Use.Staff&&StallOf(home.Rooms[q.Room],q.At.x,q.At.z)==k)clerk=q;MenuCheckRequire(clerk!=null,"A clerk in shop "+k);if(clerk==null)continue;
                        var before=clerk.At+clerk.Way*1.7f;Appear(new Vector3(before.x,clerk.At.y,before.z),clerk.Way*-1);footCamera.Turn(35,6);yield return Wait(.9f);MenuCheckRequire(StallHere==k&&placeNow==PlaceAct.Thing,"Before the clerk of "+k+": "+StallHere+" "+placeNow+" "+thingNear?.What);
                        if(TownMenus.Of(ShopRooms.Stalls[k].Fit)==null||thingNear==null)continue;MenuCheckRequire(thingNear.What==ShopRooms.Use.Staff,"The clerk of "+k+" but "+thingNear.What);if(thingNear.What!=ShopRooms.Use.Staff)continue;
                        yield return Press();yield return Pick(Say("구매하기","Order"));yield return Wait(.3f);MenuCheckRequire(ShopUiOpen&&shopUiIsOrder,"The clerk takes orders in "+k);if(ShopUiOpen){ShopUiAdd(0,1);ShopUiCheckout(false);}yield return null;MenuCheckRequire(order!=null&&order.Now==TownOrder.State.Cooking,"Cooking in "+k);MenuCheckRequire(StallOf(home.Rooms[0],orderAt.x,orderAt.z)==k,"Comes out in shop "+k+", not "+StallOf(home.Rooms[0],orderAt.x,orderAt.z));
                        yield return Until(()=>trayAt==TrayAt.Counter,40,"Food in "+k);yield return Wait(.3f);yield return Picture("15-order-"+k);DropTray();order=null;if(InShop)ClosePanel();
                    }
                }
                else if(part=="home")
                {
                    var s=Place(SpatialCityVenues.Sort.Flats);yield return To(s,ShopRooms.Use.Elevator,-1,35,ShopRooms.Fit.Flats);yield return Picture("06-lift");yield return Press();yield return Pick(Say("우리 집","Home"));yield return Until(()=>!mending&&Here?.Fit==ShopRooms.Fit.Home,12,"At home");yield return Wait(.5f);yield return Picture("07-home");
                    yield return To(s,ShopRooms.Use.Tv);yield return Press();MenuCheckRequire(tvOn,"Television");yield return Wait(.6f);yield return Picture("08-television");yield return To(s,ShopRooms.Use.Fridge);yield return Press();choice=0;yield return Press();MenuCheckRequire(bag.Count==1,"Out of the fridge");yield return Picture("09-fridge");ClosePanel();
                    OpenBag();yield return Wait(.1f);yield return Pick(bag[0].Name(PlayerKorean));MenuCheckRequire(snack!=null,"Eats standing");footCamera.Turn(140,2);biteHeld=true;yield return Until(()=>biteTime/BiteLong>.55f,6,"A bite");yield return Wait(.4f);yield return Picture("10-snack");biteHeld=false;yield return Until(()=>snack==null,30,"Eaten");
                    yield return To(s,ShopRooms.Use.Bed,0);yield return Press();yield return Picture("11-bed");yield return Pick("07:00");yield return Until(()=>!mending,15,"Awake");yield return Wait(.5f);yield return Picture("12-morning");
                }
                footScript=(default,false);
            }
            if(menuCheckError==null)Debug.Log("VECTOR LAB VENUES CHECK PASS | "+part);else Debug.LogError("VECTOR LAB VENUES CHECK FAIL | "+part+" | "+menuCheckError);
        }
    }
}
#endif
