#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // What somebody on foot can do in the town besides filling up: drinks from a machine, a bench, shops, people, and the workshop.
    public sealed partial class RefinedSkinPreview
    {
        private enum PlaceAct { None, Machine, Bench, Shop, Talk, Mend, MendCar }
        private int footFigure=CityView.PlayersOwn;
        private SpatialCityPlaces.Place placeNear,placeUsed;
        private CityLife.Person personNear,personSpeaks;
        private PlaceAct placeNow;
        // Seconds into the drink; the way onto the bench, 0 standing and 1 sitting.
        private Vector3 drinkAim;
        private float drinkTime=-1,sitShare,sitSide,speechUntil=-1;
        private bool drinkBought,sitting,mending;
        private float mendDark;
        private int shopChoice=-1,shopVisits,talks;
        private string speech="";
        private Mesh tinMesh;
        private bool InShop=>shopChoice>=0;
        private bool PlacesHold=>InShop||mending||sitShare>0||drinkTime>=0&&drinkTime<2.3f;
        private static readonly int[][] ShopPrices={new[]{1500,1800,1000},new[]{4500,5000,6500},new[]{15000,7000,12000},new[]{9000,10000,8500},null,new[]{0,0,0},new[]{5000,8000,6000},new[]{5000,2000,1500}};
        // d drink, e eat there, k keep.
        private static readonly string[] ShopKinds={"edd","dde","kkk","eee",null,"www","kkk","kkd"};
        private const int MachinePrice=1300;

        private static bool Usable(SpatialCityPlaces.Place p,TrafficVector at)
        {
            double away=(at-new TrafficVector(p.At.x,p.At.z)).Length;
            switch(p.Kind){case SpatialCityPlaces.Kind.Shop:return away<1.25&&ShopPrices[p.Goods]!=null;case SpatialCityPlaces.Kind.Workshop:return away<5;default:return away<1.15;}
        }
        private int MendPrice(out bool here)
        {
            here=false;if(placeNear==null||placeNear.Kind!=SpatialCityPlaces.Kind.Workshop||footWorld==null)return 0;
            float best=float.MaxValue;for(int i=0;i<SpatialCityStation.Sites.Length;i++){var p=SpatialCityStation.Workshop(i);best=Mathf.Min(best,(float)(footWorld.Car.At-new TrafficVector(p.x,p.z)).Length);}
            here=best<9&&footWorld.Car.Velocity.Length<.3;var rig=spatialSession.Rig;var power=new SpatialPowertrainHudData(spatialSession);
            return 40000+rig.DetachedWheelCount*210000+rig.BrokenGuideCount*85000+(power.Has(SpatialPowertrainHudData.Warning.EngineFailed)?1450000:0);
        }
        // Once a frame on foot; true when the key was for one of these.
        private bool UpdatePlaces(bool pressed)
        {
            float dt=Mathf.Min(Time.deltaTime,.1f);placeNow=PlaceAct.None;placeNear=null;personNear=null;
            if(!CityActive||cityLife==null||foot==null||footView==null||boardWay!=0)return false;
            if(foot.State!=FootPlayer.Doing.Upright){sitting=false;sitShare=0;footView.Seat=0;drinkTime=-1;footView.Tin(null,null,false);return false;}
            if(speechUntil>0&&cityLife.World.Time>speechUntil)speechUntil=-1;
            Drink(dt);if(InShop)return UseShop(pressed);if(mending){footWish=default;return true;}
            if(sitShare>0||sitting){Sit(dt,pressed);return true;}
            if(drinkTime>=0&&drinkTime<2.3f){footWish=default;footRun=false;return pressed;}
            if(fuelVisit.Busy||fuelVisit.Choosing||foot.CanEnter(footWorld))return false;
            var at=foot.Position;placeNear=SpatialCityPlaces.Near(at.X,at.Z,5,p=>Usable(p,at));personNear=cityLife.Nearest(at,1.7);
            if(placeNear!=null&&placeNear.Kind!=SpatialCityPlaces.Kind.Workshop)
            {
                placeNow=placeNear.Kind==SpatialCityPlaces.Kind.Shop?PlaceAct.Shop:placeNear.Kind==SpatialCityPlaces.Kind.Bench?PlaceAct.Bench:PlaceAct.Machine;
                if(placeNow==PlaceAct.Machine&&drinkTime>=0)placeNow=PlaceAct.None;
            }
            else if(personNear!=null&&speechUntil<0)placeNow=PlaceAct.Talk;
            else if(placeNear!=null){MendPrice(out bool here);placeNow=here?PlaceAct.Mend:PlaceAct.MendCar;}
            if(!pressed||placeNow==PlaceAct.None)return false;
            switch(placeNow)
            {
                case PlaceAct.Machine:Turn(placeNear.Way);placeUsed=placeNear;drinkTime=0;drinkBought=true;FootNoise(FootSound.Kind.Click,.25f);break;
                case PlaceAct.Bench:
                    placeUsed=placeNear;sitting=true;sitSide=0;break;
                case PlaceAct.Shop:placeUsed=placeNear;shopChoice=0;shopVisits++;FootNoise(FootSound.Kind.Door,.12f);break;
                case PlaceAct.Talk:Talk(personNear);break;
                case PlaceAct.Mend:StartCoroutine(Mend());break;
                default:Toast(UiIcon.Engine,PlayerText("Place.MendCar"));break;
            }
            return true;
        }
        private void Turn(Vector3 way){double h=Math.Atan2(way.z,way.x);foot.Heading=foot.HeadingBefore+Math.IEEERemainder(h-foot.HeadingBefore,2*Math.PI);}

        // ---- A drink ----

        private void Drink(float dt)
        {
            if(drinkTime<0)return;float before=drinkTime;drinkTime+=dt;bool Past(float t)=>before<t&&drinkTime>=t;
            // Money in, a button, the tin falls, down for it, then sips on the way.
            if(drinkBought)
            {
                if(Past(.55f)||Past(.95f))FootNoise(FootSound.Kind.Click,.28f);if(Past(1.3f)){FootNoise(FootSound.Kind.Fall,.16f);Toast(UiIcon.Mark,PlayerText("Place.Paid")+"  "+Won(MachinePrice));}
            }
            else if(drinkTime<1.9f)drinkTime=1.9f;
            if(Past(2.5f))FootNoise(FootSound.Kind.Click,.12f);
            float t=drinkTime;bool sip=t>3.2f&&t<4.5f||t>6.2f&&t<7.4f||t>9.4f&&t<10.5f;
            var aim=t<1.15f?new Vector3(.24f,1.22f,.52f):t<2.1f?new Vector3(.12f,.78f,.50f):sip?new Vector3(.06f,1.47f,.17f):new Vector3(.20f,1.12f,.27f);
            if(t>12){drinkTime=-1;footView.Hand(null);footView.Tin(null,null,false);return;}
            drinkAim=aim;
            if(tinMesh==null)
            {
                var b=new MapBuilder();b.Box(-.031f,.031f,-.058f,.058f,-.031f,.031f,true);b.Box(-.022f,.022f,-.060f,.060f,-.040f,.040f,true);b.Box(-.040f,.040f,-.060f,.060f,-.022f,.022f,true);tinMesh=BuildMesh(b);
            }
            footView.Tin(tinMesh,PlaceMaterial("Drink",new Color(.72f,.10f,.08f)),t>1.9f);
        }
        private readonly Dictionary<string,Material> placeMaterials=new Dictionary<string,Material>();
        private Material PlaceMaterial(string name,Color color)
        {if(!placeMaterials.TryGetValue(name,out var m)||m==null){placeMaterials[name]=m=MakeMaterial(name,color);foreach(string s in new[]{"_Smoothness","_Glossiness"})if(m.HasProperty(s))m.SetFloat(s,.7f);}return m;}
        private static Mesh BuildMesh(MapBuilder b){var from=b.ToMesh();var m=new Mesh{name="Drink",vertices=from.Vertices,normals=from.Normals,triangles=from.High};m.SetUVs(0,from.Uv);m.RecalculateBounds();return m;}

        // ---- A bench ----

        private void Sit(float dt,bool pressed)
        {
            var place=placeUsed;var stand=new TrafficVector(place.At.x,place.At.z);var way=new TrafficVector(place.Way.x,place.Way.z).Normalized;
            if(sitting&&(pressed||sitShare>=1&&footWish.Length>.4))sitting=false;
            footWish=default;footRun=false;
            double turn=Math.IEEERemainder(way.Angle-foot.Heading,2*Math.PI);var gap=stand-foot.Position;
            if(sitShare<=0&&sitting)
            {
                // Before it and round first.
                foot.HeadingBefore=foot.Heading;foot.Heading+=Math.Max(-dt*5,Math.Min(dt*5,turn));foot.Before=foot.Position;foot.Position+=gap*Math.Min(1,dt*6);
                foot.Speed=foot.SpeedBefore=0;foot.Velocity=default;if(Math.Abs(turn)>.05||gap.Length>.04)return;
            }
            sitShare=Mathf.MoveTowards(sitShare,sitting?1:0,dt/(sitting?1.1f:1f));float k=sitShare*sitShare*(3-2*sitShare);
            foot.Heading=foot.HeadingBefore=way.Angle;foot.Position=foot.Before=stand-way*(.58*k);foot.Velocity=default;foot.Speed=foot.SpeedBefore=0;footView.Seat=sitShare;
        }

        // ---- A shop ----

        private bool UseShop(bool pressed)
        {
            bool pad=gamepadEnabled&&gamepadArmed;float side=pad?PadAxis(0,0):0;int by=(KeyPressed(DriveKey.Right)||side>.6f&&fuelSide<=.6f?1:0)-(KeyPressed(DriveKey.Left)||side<-.6f&&fuelSide>=-.6f?1:0);fuelSide=side;
            footWish=default;footRun=false;if(by!=0){shopChoice=(shopChoice+by+4)%4;FootNoise(FootSound.Kind.Click,.15f);}
            if(KeyPressed(DriveKey.Reverse)){LeaveShop();return true;}if(!pressed)return true;
            if(shopChoice==3){LeaveShop();return true;}
            int goods=placeUsed.Goods,price=ShopPrices[goods][shopChoice];char kind=ShopKinds[goods][shopChoice];string name=PlayerText("Goods."+goods+"."+shopChoice);
            FootNoise(FootSound.Kind.Click,.3f);
            if(kind=='w'){Dress((new[]{4,10,17})[shopChoice]);Toast(UiIcon.Mark,PlayerText("Place.Dressed"));}
            else Toast(UiIcon.Mark,name+"  "+Won(price)+"  ·  "+PlayerText(kind=='e'?"Place.Ate":kind=='d'?"Place.Bought":"Place.Kept"));
            LeaveShop();if(kind=='d'){drinkTime=1.9f;drinkBought=false;}
            return true;
        }
        private void LeaveShop(){shopChoice=-1;FootNoise(FootSound.Kind.Door,.12f);Turn(placeUsed.Way*-1);foot.HeadingBefore=foot.Heading;footCamera.Behind(foot.Heading);}
        private void Dress(int figure)
        {
            var people=CityView.Figures();if(people==null)return;footFigure=figure%people.People.Length;footView.Release();foot.Steps=null;
            footView=new FootView(people,footFigure,transform,(name,color)=>MakeMaterial(name,color));
        }

        // ---- People ----

        private const int TalkLines=12;
        private void Talk(CityLife.Person p)
        {
            var who=p.Friend??p;personSpeaks=who;double until=cityLife.World.Time+4.5;cityLife.Address(p,foot.Position,4.5);speechUntil=(float)until;talks++;
            string id=talks%4==0&&Raining?"Talk.Rain":talks%4==2&&HeadlightsDue?"Talk.Night":"Talk."+(who.Look*7+talks*5)%TalkLines;speech=PlayerText(id);
            var way=who.Position-foot.Position;if(way.Length>.2)Turn(new Vector3((float)way.X,0,(float)way.Z));
        }
        private bool HeadlightsDue=>TimeOfDay==SpatialDaytime.Time.Night;

        // ---- The workshop ----

        private System.Collections.IEnumerator Mend()
        {
            mending=true;int price=MendPrice(out _);
            for(float t=0;t<.5f;t+=Time.unscaledDeltaTime){mendDark=t/.5f;yield return null;}mendDark=1;
            for(int i=0;i<4;i++){FootNoise(i%2==0?FootSound.Kind.Click:FootSound.Kind.Door,.3f);for(float t=0;t<.28f;t+=Time.unscaledDeltaTime)yield return null;}
            if(foot!=null&&spatialSession!=null)MendNow();
            yield return null;yield return null;
            for(float t=0;t<.6f;t+=Time.unscaledDeltaTime){mendDark=1-t/.6f;yield return null;}
            mendDark=0;mending=false;Toast(UiIcon.Engine,PlayerText("Place.Mended")+"  "+Won(price));
        }
        // A new car in the place of the old one, square to the walls, with its petrol and its radio.
        private void MendNow()
        {
            var at=DrivingCenter;var way=DriveForward();int quarters=(int)Math.Round(Math.Atan2(-way.x,way.z)/(Math.PI/2))&3;double litres=fuel.Litres;
            var place=foot.Position;double heading=foot.Heading;float yaw=footCamera.Yaw;float metres=tripMetres,seconds=tripSeconds;bool held=footScript.HasValue;
            ResetPreview();if(failed||spatialSession==null)return;
            spatialSession.Face(quarters);spatialSession.Relocate(at.x,at.z);driveHeading=spatialSession.Heading;fuel.Set(litres);spatialSnapshots?.Invalidate();tripMetres=metres;tripSeconds=seconds;
            controls.SwitchOff();spatialParkingBrake=true;if(powertrain.Lever.HasValue)powertrain.Select(RefinedDrivingPowertrain.GearLever.Park,0);
            LeaveCar(true);if(foot==null)return;
            foot=new FootPlayer(place,heading);footCamera.Behind(heading);footCamera.Turn(yaw-footCamera.Yaw,0);if(held)footScript=(default,false);cameraSnap=true;
        }

        // ---- The display ----

        private void DrawMending(){if(mendDark>0)HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,Mathf.Clamp01(mendDark)));}
        private void Prompt(float w,float h,string text)
        {
            float cap=Mathf.Max(26,menuKey.CalcSize(new GUIContent(FuelKeyName)).x/menuScale+14),width=cap+menuLabel.CalcSize(new GUIContent(text)).x/menuScale*.86f+40;
            UiBox(w*.5f-width*.5f,h-96,width,40,UiPanel,10);UiKey(w*.5f-width*.5f+14,h-88,FuelKeyName,text);
        }
        // True when it took the place of the other prompts.
        private bool DrawPlaces(float w,float h)
        {
            if(speechUntil>0&&personSpeaks!=null&&drivingCamera!=null)DrawSpeech(w,h);
            if(InShop){DrawShop(w,h);return true;}
            if(sitting&&sitShare>=1){Prompt(w,h,PlayerText("Place.Stand"));return true;}
            if(placeNow==PlaceAct.None||mending)return false;
            string text=PlayerText("Place."+placeNow);
            if(placeNow==PlaceAct.Shop)text=PlayerText("Town."+ShopName(placeNear.Goods))+"  ·  "+text;else if(placeNow==PlaceAct.Machine)text+="  "+Won(MachinePrice);else if(placeNow==PlaceAct.Mend)text+="  "+Won(MendPrice(out _));
            Prompt(w,h,text);return true;
        }
        private static string ShopName(int goods){foreach(var s in TownShops)if(s.Goods==goods)return s.Id;return "Store";}
        private void DrawShop(float w,float h)
        {
            HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(.02f,.025f,.035f,.72f));const float width=620;float x=w*.5f-width*.5f,y=h*.5f-130;int goods=placeUsed.Goods;
            UiBox(x,y,width,244,UiPanel,16);UiLabel(Scaled(x+26,y+16,width-52,36),PlayerText("Town."+ShopName(goods)),menuHeading,UiText);UiBox(x+26,y+60,width-52,1.5f,UiLine,1);
            for(int i=0;i<4;i++)
            {
                float cx=x+26+i*144;bool here=i==shopChoice;UiBox(cx,y+78,136,88,here?UiMark:new Color(1,1,1,.07f),10);
                if(i==3){UiLabel(Scaled(cx,y+78,136,87),PlayerText("Place.Leave"),menuValue,here?UiInk:UiMuted);continue;}
                UiLabel(Scaled(cx,y+90,136,28),PlayerText("Goods."+goods+"."+i),menuValue,here?UiInk:UiText);if(ShopPrices[goods][i]>0)UiLabel(Scaled(cx,y+124,136,24),Won(ShopPrices[goods][i]),menuValue,here?UiInk:UiMuted);
            }
            float kx=UiKey(x+26,y+196,menuPadUsed?PlayerText("FootStick"):MenuText.KeyLabel(gameSettings.Key(DriveKey.Left),PlayerKorean)+" "+MenuText.KeyLabel(gameSettings.Key(DriveKey.Right),PlayerKorean),PlayerText("FuelPick"));
            UiKey(kx,y+196,FuelKeyName,PlayerText("Select"));
        }
        private void DrawSpeech(float w,float h)
        {
            var q=personSpeaks;var top=new Vector3((float)q.Position.X,(float)SpatialCity.Height(q.Position.X,q.Position.Z,out _,out _)+(q.Seat>.5?1.45f:1.98f),(float)q.Position.Z);
            var p=drivingCamera.WorldToScreenPoint(transform.TransformPoint(top));if(p.z<=.2f||p.z>16)return;float width=menuLabel.CalcSize(new GUIContent(speech)).x/menuScale+36,x=Mathf.Clamp(p.x/menuScale,width*.5f+12,w-width*.5f-12),y=Mathf.Clamp(h-p.y/menuScale-46,16,h-160);
            UiBox(x-width*.5f,y,width,38,new Color(.96f,.96f,.94f,.95f),14);for(int i=0;i<7;i++)UiBox(x-7+i,y+37+i,14-i*2,1.6f,new Color(.96f,.96f,.94f,.95f),0);UiLabel(Scaled(x-width*.5f,y,width,37),speech,menuValue,UiInk);
        }
        private void ReleasePlaces()
        {
            shopChoice=-1;sitting=false;sitShare=0;drinkTime=-1;speechUntil=-1;personSpeaks=personNear=null;placeNow=PlaceAct.None;
            if(tinMesh!=null)Destroy(tinMesh);tinMesh=null;foreach(var m in placeMaterials.Values)if(m!=null)Destroy(m);placeMaterials.Clear();
        }

        // ---- For checks and pictures ----

        // Everything that has a corner right before the lens, with how near it is.
        private string BeforeLens()
        {
            var eye=drivingCamera.transform.position;var ahead=drivingCamera.transform.forward;string found="";var baked=new Mesh();
            float Nearest(Vector3[] all,Transform t){float best=9;foreach(var v in all){var p=(t==null?v:t.TransformPoint(v))-eye;float d=p.magnitude;if(d<best&&Vector3.Dot(p,ahead)>0)best=d;}return best;}
            foreach(var s in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {if(!s.enabled||(s.transform.position-eye).magnitude>4)continue;s.BakeMesh(baked,true);float d=Nearest(baked.vertices,s.transform);if(d<.7f)found+=FormattableString.Invariant($" {s.name}/{s.sharedMesh.name} {d:F2} m, foot {(s.transform.position-eye).magnitude:F2} m;");}
            foreach(var m in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {if(!m.enabled||m.bounds.size.magnitude>3||m.bounds.SqrDistance(eye)>.4f)continue;found+=FormattableString.Invariant($" {m.name} size {m.bounds.size.magnitude:F2} at {Mathf.Sqrt(m.bounds.SqrDistance(eye)):F2} m;");}
            Destroy(baked);return found;
        }
        private System.Collections.IEnumerator PlacePicture(string folder,string name){yield return MenuCheckPicture(folder,name);Debug.Log("VECTOR LAB PLACES | "+name+" before the lens:"+BeforeLens()+FormattableString.Invariant($" | drink {drinkTime:F1}"));}

        // -vector-render-city 5 -vector-render-city-places <folder>
        private System.Collections.IEnumerator PlacesCheck(string folder)
        {
            System.Collections.IEnumerator Wait(float seconds){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(completed<end&&Time.unscaledTime<late)yield return null;}
            Application.runInBackground=true;System.IO.Directory.CreateDirectory(folder);menuCheckError=null;showDrivingHud=true;cameraMode=RefinedDrivingHandling.CameraMode.Chase;scriptedDrive=true;scriptedThrottle=0;scriptedBrake=1;footOutSince=-99;
            for(float late=Time.unscaledTime+20;!CityMap&&Time.unscaledTime<late;)yield return null;MenuCheckRequire(CityMap,"A map");
            guideWish="Workshop";yield return Wait(1);MenuCheckRequire(Guiding&&guide.Left>50,"A way");Debug.Log(FormattableString.Invariant($"VECTOR LAB PLACES | way {guide.Left:F0} m, next {guide.Next} in {guide.NextIn:F0} m"));yield return PlacePicture(folder,"places-01-guide");
            cameraMode=RefinedDrivingHandling.CameraMode.Driver;yield return Wait(1);yield return PlacePicture(folder,"places-02-seat-map");
            PressMusic();yield return Wait(.3f);yield return PlacePicture(folder,"places-03-hand");yield return Wait(1);MenuCheckRequire(musicOn&&Music.Now!=null&&Music.Now.Playing,"Music plays");yield return PlacePicture(folder,"places-04-music");
            string song=Music.Now?.Title;TurnMusic(1);yield return Wait(1);MenuCheckRequire(Music.Now?.Title!=song,"The next song");yield return Wait(6);yield return PlacePicture(folder,"places-05-both");
            cameraMode=RefinedDrivingHandling.CameraMode.Chase;guide.Stop();AskFoot();for(int end=completed+120*8;completed<end&&(boardWay!=0||!OnFoot);)yield return null;MenuCheckRequire(OnFoot,"Out");if(!OnFoot)yield break;
            footScript=(default,false);
            SpatialCityPlaces.Place First(Predicate<SpatialCityPlaces.Place> which){SpatialCityPlaces.Place best=null;float far=float.MaxValue;foreach(var p in SpatialCityPlaces.All){float d=(p.At-DrivingCenter).magnitude;if(which(p)&&d<far){far=d;best=p;}}return best;}
            System.Collections.IEnumerator To(SpatialCityPlaces.Place p,float yaw)
            {foot.Position=foot.Before=new TrafficVector(p.At.x,p.At.z);foot.Heading=foot.HeadingBefore=Math.Atan2(p.Way.z,p.Way.x);footCamera.Behind(foot.Heading);footCamera.Turn(yaw,4);footCamera.Hold=1e6f;yield return Wait(1);}
            yield return To(First(p=>p.Kind==SpatialCityPlaces.Kind.Vending),70);MenuCheckRequire(placeNow==PlaceAct.Machine,"At a machine: "+placeNow);yield return PlacePicture(folder,"places-06-machine");
            placeScript=true;yield return Wait(1);yield return PlacePicture(folder,"places-07-buys");yield return Wait(1.6f);footCamera.Turn(40,0);for(int end=completed+600;completed<end&&drinkTime<3.8f;)yield return null;footView.Palm(out var palm,out _);MenuCheckRequire(palm.y-SpatialCity.Height(palm.x,palm.z,out _,out _)>1.3,"Drinks, hand at "+palm);yield return PlacePicture(folder,"places-08-drinks");yield return Wait(1.2f);
            foreach(int k in new[]{0,1})
            {
                var bench=First(p=>p.Kind==SpatialCityPlaces.Kind.Bench&&(k==0||p.Id%5==0));if(k==0)yield return To(bench,150);else break;MenuCheckRequire(placeNow==PlaceAct.Bench,"At a bench: "+placeNow);
                placeScript=true;yield return Wait(2.2f);MenuCheckRequire(sitShare>=1,"Sits");yield return PlacePicture(folder,"places-09-bench");placeScript=true;yield return Wait(1.6f);MenuCheckRequire(sitShare<=0&&!sitting,"Stands again");
            }
            yield return To(First(p=>p.Kind==SpatialCityPlaces.Kind.Shop&&p.Goods==1),25);MenuCheckRequire(placeNow==PlaceAct.Shop,"At a shop: "+placeNow);yield return PlacePicture(folder,"places-10-shop");
            placeScript=true;yield return Wait(.3f);MenuCheckRequire(InShop,"Inside");yield return PlacePicture(folder,"places-11-inside");placeScript=true;yield return Wait(.6f);MenuCheckRequire(!InShop&&drinkTime>0,"Out with a cup");
            yield return Wait(11);bool talked=false;
            for(int tries=0;tries<12&&!talked;tries++)
            {
                CityLife.Person somebody=null;int skip=tries;
                foreach(var p in cityLife.People)if(p.Doing==CityLife.Doing.Walk&&p.Act==CityLife.Act.None&&p.Friend==null&&p.With==null&&(p.Position-foot.Position).Length<120&&SpatialCityPlaces.Near(p.Position.X,p.Position.Z,5,q=>q.Kind!=SpatialCityPlaces.Kind.Workshop)==null&&skip--<=0){somebody=p;break;}
                if(somebody==null){yield return Wait(1);continue;}
                foot.Position=foot.Before=somebody.Position+TrafficVector.FromAngle(somebody.Heading)*1.2;foot.Heading=foot.HeadingBefore=somebody.Heading+Math.PI;footCamera.Behind(foot.Heading);footCamera.Turn(35,2);yield return Wait(.1f);
                if(placeNow!=PlaceAct.Talk)continue;placeScript=true;yield return Wait(1);talked=speechUntil>0;yield return PlacePicture(folder,"places-12-talk");
            }
            MenuCheckRequire(talked,"Somebody answers");
            // The car in the workshop, the wrong way round for a change.
            var bay=SpatialCityStation.Workshop(0);var shop=First(p=>p.Kind==SpatialCityPlaces.Kind.Workshop);foreach(var p in SpatialCityPlaces.All)if(p.Kind==SpatialCityPlaces.Kind.Workshop&&(p.At-bay).magnitude<(shop.At-bay).magnitude)shop=p;
            spatialSession.Relocate(bay.x+4,bay.z);cameraSnap=true;fuel.Set(21);yield return To(shop,40);MenuCheckRequire(placeNow==PlaceAct.Mend,"At the workshop: "+placeNow);yield return PlacePicture(folder,"places-13-workshop");
            var stood=DrivingCenter;var old=spatialSession;placeScript=true;yield return Wait(.2f);for(float late=Time.unscaledTime+40;mending&&Time.unscaledTime<late;)yield return null;yield return Wait(1);
            MenuCheckRequire(OnFoot&&!mending&&old!=spatialSession&&(DrivingCenter-stood).magnitude<.4f&&Math.Abs(fuel.Litres-21)<.1&&!controls.EngineOn,"Mended "+DrivingCenter+" from "+stood);yield return PlacePicture(folder,"places-14-mended");
            // The page with the large map, as a player opens it.
            menuReady=true;menu=new GameMenu(gameSettings,this);OpenMenu(MenuPage.Town);menuCheck=true;yield return null;yield return PlacePicture(folder,"places-15-town");MenuCheckRequire(menu.Page==MenuPage.Town&&menu.Rows.Count>9,"The town page");
            menu.Point(2);MenuSubmit();yield return null;MenuCheckRequire(Guiding&&!menu.Open,"Guided from the page");yield return Wait(1);yield return PlacePicture(folder,"places-16-foot-guide");
            if(menuCheckError==null)Debug.Log("VECTOR LAB PLACES CHECK PASS");else Debug.LogError("VECTOR LAB PLACES CHECK FAIL | "+menuCheckError);
        }

        // ---- Horns of the other cars ----

        private readonly AudioSource[] townHorns=new AudioSource[4];
        private readonly CityLife.Car[] hornCars=new CityLife.Car[4];
        private AudioClip hornClip;
        private void TownHorns()
        {
            if(Application.isBatchMode)return;bool on=running&&!soundMuted&&CityActive&&cityLife!=null&&drivingCamera!=null&&Time.timeScale>0;double now=on?cityLife.World.Time:0;
            if(on)
            {
                var ear=transform.InverseTransformPoint(drivingCamera.transform.position);
                foreach(var car in cityLife.Cars)
                {
                    if(car.Parked||car.Body.HornUntil<=now||Array.IndexOf(hornCars,car)>=0)continue;double dx=car.Body.Position.X-ear.x,dz=car.Body.Position.Z-ear.z;if(dx*dx+dz*dz>110*110)continue;
                    for(int i=0;i<hornCars.Length;i++)if(hornCars[i]==null){hornCars[i]=car;break;}
                }
            }
            for(int i=0;i<townHorns.Length;i++)
            {
                var car=hornCars[i];var voice=townHorns[i];if(car==null)continue;
                if(voice==null)
                {
                    if(hornClip==null){var data=FootSound.Horn();hornClip=AudioClip.Create("Town horn",data.Length,1,FootSound.Rate,false);hornClip.SetData(data,0);}
                    var item=new GameObject("Town horn");item.transform.SetParent(transform,false);voice=townHorns[i]=item.AddComponent<AudioSource>();voice.playOnAwake=false;voice.loop=true;voice.clip=hornClip;
                    voice.spatialBlend=1;voice.dopplerLevel=.6f;voice.rolloffMode=AudioRolloffMode.Logarithmic;voice.minDistance=5;voice.maxDistance=160;voice.volume=0;
                }
                bool sounds=on&&car.Body.HornUntil>now;voice.transform.localPosition=new Vector3((float)car.Body.Position.X,.8f,(float)car.Body.Position.Z);
                if(sounds&&!voice.isPlaying){voice.pitch=.90f+.23f*((car.Body.Id*37%100)/100f);voice.Play();}
                voice.volume=Mathf.MoveTowards(voice.volume,sounds?InDriverSeat?.34f:.6f:0,Time.unscaledDeltaTime*(sounds?22:12));
                if(!sounds&&voice.volume<=0){voice.Stop();hornCars[i]=null;}
            }
        }
        private void ReleaseTownHorns(){for(int i=0;i<townHorns.Length;i++){hornCars[i]=null;if(townHorns[i]!=null){townHorns[i].Stop();townHorns[i].volume=0;}}}
    }
}
#endif
