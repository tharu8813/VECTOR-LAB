#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The map over the whole screen, worked as in open worlds on a console: the left stick moves a large ring, the triggers bring
    // the map nearer or take it further away, a second mark lies on the road nearest to the ring, and one press leads there.
    // Whatever the ring lies on grows. With a mouse the ring is under the pointer.
    public sealed partial class RefinedSkinPreview
    {
        private sealed class MapSpot
        {
            public string Id,Korean,English;public Vector2 At;public TrafficVector Goal;
            // Up to how many metres a unit of the screen it is shown, and how large it has grown under the ring, 0 to 1.
            public float Until,Grown;
        }
        private readonly List<MapSpot> mapSpots=new List<MapSpot>();
        private object mapSpotsOf;
        private const float RingWide=62,BigNear=.16f;
        private Vector2 bigCentre,bigGrab,bigRing,bigRoad,bigRoadWay=Vector2.right;
        private float bigMetres=1.1f,bigWanted=1.1f,bigPulse;
        private bool bigReady,bigHeld,bigMoved,bigList,bigRoadThere;
        private MapSpot bigOn;private TrafficVector bigGoalFor;private string bigGoalName;
        // Far enough to see the whole city.
        private float BigFar=>OuterLand.Here?(float)(OuterLand.East-OuterLand.West)/(Screen.width/menuScale):Mathf.Max((float)(SpatialCity.EdgeMaxX-SpatialCity.EdgeMinX+160)/(Screen.width/menuScale),(float)(TownPicture.Height/TownPicture.Metre)/(Screen.height/menuScale-150));

        private void OpenTownMap(){if(!HasTown)return;CloseTouch();OpenMenu(MenuPage.Town);}
        private bool BigOpenNow=>menu!=null&&menu.Open&&menu.Page==MenuPage.Town;

        // ---- While it is open ----

        // The city, the car and whoever walks go on under the map.
        private bool MapRuns=>BigOpenNow&&running;
        private void RunUnderMap()
        {
            Time.timeScale=1;if(running||journey!=null||!CanResume||!Application.isFocused&&!menuCheck)return;RunPreview();
        }
        // Nobody holds the wheel or walks on with the map before their eyes; what has been begun goes on by itself.
        private bool handsRest;
        private void RestHands()
        {
            controls.LetGo();shoulder=0;gearRequest.Clear();ClearGamepad();steeringInput.Reset();approach=0;footStride=false;
            handsRest=true;try{UpdateFoot();}finally{handsRest=false;}footWish=default;footRun=false;
        }

        // ---- Opening and closing ----

        // 0 the small map in its corner, 1 the large one. It grows out of it, turns north up and goes back into it.
        private const float MapOpens=.42f,MapShuts=.30f;
        private float mapMove,moveMetres=1.1f;private Vector2 moveCentre,moveUp=Vector2.up;private float moveFrom=.6f;
        private RenderTexture movePicture;
        private void StepMapMove()
        {
            bool open=BigOpenNow;if(motion.Still||!CityMap||menu!=null&&menu.Open&&!open){mapMove=open?1:0;return;}
            if(open){if(mapMove<=0){var me=MapPlace;moveCentre=new Vector2((float)me.X,(float)me.Z);moveUp=MapForward;moveFrom=smallMetres>0?smallMetres:.6f;}mapMove=Mathf.Min(1,mapMove+motion.Dt/MapOpens);}
            else mapMove=Mathf.Max(0,mapMove-motion.Dt/MapShuts);
        }
        // Where the large map stood when it was closed.
        private void LeaveBigMap(){if(BigOpenNow){moveMetres=bigMetres;leaveCentre=bigCentre;}}
        private Vector2 leaveCentre;
        private void DrawMapMove(float h)
        {
            if(!Painting||!CityMap)return;float w=UiWidth,k=UiMotion.Smooth(mapMove);bool open=BigOpenNow;
            var me=MapPlace;var here=new Vector2((float)me.X,(float)me.Z);if(!open){moveUp=MapForward;moveFrom=smallMetres>0?smallMetres:moveFrom;}else{moveMetres=bigMetres;leaveCentre=bigCentre;}
            if(moveUp.sqrMagnitude<.01f)moveUp=Vector2.up;
            float x=Mathf.Lerp(28,0,k),y=Mathf.Lerp(h-28-MapTall,0,k),wide=Mathf.Lerp(MapWide,w,k),tall=Mathf.Lerp(MapTall,h,k),round=12*(1-k);
            // The same factor every moment for the scale, so that it does not rush at one end.
            float metres=moveFrom*Mathf.Pow(Mathf.Max(.01f,moveMetres)/Mathf.Max(.01f,moveFrom),k);var small=(open?moveCentre:here)+moveUp*(MapTall*.2f*moveFrom);var centre=Vector2.Lerp(small,leaveCentre,k);
            float turn=Mathf.Atan2(moveUp.x,moveUp.y)*(1-k);var up=new Vector2(Mathf.Sin(turn),Mathf.Cos(turn));
            movePicture=Sized(movePicture,"Map on its way",w,h);var whole=new Vector2(movePicture.width,movePicture.height)/menuScale;
            float keep=uiAlpha;uiAlpha=1;try{Onto(movePicture,()=>{HudFill(new Rect(0,0,movePicture.width,movePicture.height),MapLand);PaintTown(0,0,wide,tall,centre,up,metres,false);});}finally{uiAlpha=keep;}
            // Darker around it, the further it has come.
            HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(UiInk.r,UiInk.g,UiInk.b,.55f*k));
            GUI.DrawTextureWithTexCoords(Scaled(x,y,wide,tall),movePicture,new Rect(0,1-tall/whole.y,wide/whole.x,tall/whole.y),false);UiOutline(x-1,y-1,wide+2,tall+2,new Color(1,1,1,.22f*(1-k)),round,1.5f);
        }

        // ---- What there is on the map ----

        private List<MapSpot> Spots()
        {
            if(ReferenceEquals(mapSpotsOf,SpatialCityVenues.All)&&mapSpots.Count>0)return mapSpots;mapSpotsOf=SpatialCityVenues.All;mapSpots.Clear();bigOn=null;
            spotNames.Clear();void Put(string id,double x,double z,double gx,double gz,float until,string korean,string english)
            {var s=new MapSpot{Id=id,Korean=korean,English=english,At=new Vector2((float)x,(float)z),Goal=new TrafficVector(gx,gz),Until=until};mapSpots.Add(s);spotNames[SpotKey(id,s.Goal)]=s;}
            // The small shops first, so that the larger things lie over them.
            foreach(var shop in TownShops)foreach(var p in SpatialCityPlaces.All)if(p.Kind==SpatialCityPlaces.Kind.Shop&&p.Goods==shop.Goods)Put(shop.Id,p.At.x,p.At.z,p.At.x,p.At.z,.42f,SpatialCityNames.Shop(p.Sign,true),SpatialCityNames.Shop(p.Sign,false));
            foreach(var p in SpatialCityPlaces.All)if(p.Kind==SpatialCityPlaces.Kind.Vending)Put("Machine",p.At.x,p.At.z,p.At.x,p.At.z,.27f,MenuText.Get("Town.Machine",true),MenuText.Get("Town.Machine",false));
            foreach(var s in SpatialCityVenues.All)
            {
                string id=s.Sort.ToString();var door=s.At(s.HallWide*.5f,-s.Design.Setback-2);var goal=s.Lot?new TrafficVector(s.Kerb+3,s.OnLot(0,SpatialCityVenues.LaneSide).z):new TrafficVector(door.x,door.z);bool large=s.Sort==SpatialCityVenues.Sort.Metro||s.Sort==SpatialCityVenues.Sort.Hospital||s.Sort==SpatialCityVenues.Sort.Flats;
                Put(id,s.Middle.x,s.Middle.z,goal.X,goal.Z,large?99:1.5f,SpatialCityNames.Of(s,true),SpatialCityNames.Of(s,false));
            }
            for(int k=0;k<SpatialCityStation.Sites.Length;k++){var s=SpatialCityStation.Sites[k];Put("Workshop",s.DX+SpatialCityStation.ShopX,s.Middle+12,s.Edge-9,s.Middle+12,.7f,SpatialCityNames.Workshop(k,true),SpatialCityNames.Workshop(k,false));Put("Fuel",s.Edge-14,s.Middle,s.Edge-10,s.Middle-9,99,SpatialCityNames.Fuel(k,true),SpatialCityNames.Fuel(k,false));}
            for(int k=0;k<SpatialCityParking.Sites.Length;k++){var s=SpatialCityParking.Sites[k];Put("Parking",s.X1-13,s.Middle,s.Edge-3,s.Middle+s.Way,2,SpatialCityNames.Parking(k,true),SpatialCityNames.Parking(k,false));}
            if(SpatialCityHill.Here){SpatialCityHill.At(SpatialCityHill.Length-2,-1.6,out double hx,out double hz,out _,out _,out _);Put("Tower",SpatialCityHill.PeakX,SpatialCityHill.PeakZ,hx,hz,99,MenuText.Get("Town.Tower",true),MenuText.Get("Town.Tower",false));}
            foreach(var s in TaxiStands.All)Put("TaxiStand",s.Row[1].X,s.Row[1].Z,s.Wait.X,s.Wait.Z,1.5f,s.Korean,s.English);
            foreach(var s in SpatialCitySights.All)Put(s.Id,s.X,s.Z,s.GoalX,s.GoalZ,99,s.Korean,s.English);
            if(OuterLand.Here)foreach(var s in OuterLand.Sights)Put(s.Id,s.X,s.Z,s.GoalX,s.GoalZ,99,s.Korean,s.English);
            return mapSpots;
        }
        // By what it is and where one is led: the place with its name, or nothing.
        private readonly Dictionary<(string,int,int),MapSpot> spotNames=new Dictionary<(string,int,int),MapSpot>();
        private static (string,int,int) SpotKey(string id,TrafficVector at)=>(id,(int)Math.Round(at.X*4),(int)Math.Round(at.Z*4));
        private MapSpot SpotAt(string id,TrafficVector at){Spots();return spotNames.TryGetValue(SpotKey(id,at),out var s)?s:null;}
        private string PlaceName(string id,TrafficVector at){var s=SpotAt(id,at);return s!=null?SpotName(s):PlayerText("Town."+id);}
        private string SpotName(MapSpot s)=>PlayerKorean?s.Korean:s.English;
        // Where one is being led, by name if it has one.
        private string GoalName{get{foreach(var s in Spots())if((s.Goal-guide.Goal).Length<.3)return SpotName(s);return Say("목적지","Destination");}}
        private static readonly Color MapFood=new Color(.96f,.56f,.20f),MapShop=new Color(.35f,.62f,.98f),MapHealth=new Color(.93f,.27f,.30f),MapCivic=new Color(.62f,.55f,.93f),MapHome=new Color(.35f,.78f,.55f),MapFun=new Color(.93f,.42f,.72f),MapMetro=new Color(.08f,.34f,.80f),MapSight=new Color(.98f,.80f,.28f);
        private static Color SpotColour(string id)
        {
            switch(id)
            {
                case "Hospital":return MapHealth;case "Medicine":return new Color(.20f,.70f,.42f);case "Metro":return MapMetro;case "Tower":case "Terminal":case "CityHall":case "Square":case "Palace":case "Airport":case "Circuit":case "Proving":case "Village":return MapSight;case "Fuel":return UiCaution;case "TaxiStand":return new Color(1,.78f,.14f);case "Workshop":case "Garage":return UiGood;case "Parking":return new Color(.16f,.42f,.88f);
                case "Food":case "Cafe":case "Burger":case "Terrace":case "Korean":case "Rooftop":case "Machine":return MapFood;case "Flats":case "Officetel":return MapHome;
                case "Bank":case "School":case "Middle":case "High":case "University":case "Church":return MapCivic;case "Police":return new Color(.20f,.36f,.72f);case "Fire":return new Color(.86f,.30f,.16f);case "Clothes":case "Fashion":return MapFun;default:return MapShop;
            }
        }
        // One of them in a round field; drawn from plain shapes, so that it stays sharp at every size.
        private void SpotSign(string id,float x,float y,float size,float alpha)
        {
            var c=SpotColour(id);c.a=alpha;UiBox(x-size*.5f-1.5f,y-size*.5f-1.5f,size+3,size+3,new Color(.02f,.03f,.05f,.85f*alpha),size*.5f+1.5f);UiBox(x-size*.5f,y-size*.5f,size,size,c,size*.5f);
            var ink=new Color(1,1,1,alpha);if(id=="Tower"||id=="Terminal"||id=="CityHall"||id=="Square"||id=="Palace"||id=="Airport"||id=="Circuit"||id=="Proving"||id=="Village"||id=="Fuel"||id=="Workshop"||id=="Garage"||id=="TaxiStand")ink=new Color(.06f,.07f,.10f,alpha);
            void B(float a,float b,float w,float h,float round=0)=>UiBox(x+a*size,y+b*size,w*size,h*size,ink,round*size);
            void L(float a,float b,float e,float f,float thick=.09f)=>Stroke(new Vector2(x+a*size,y+b*size)*menuScale,new Vector2(x+e*size,y+f*size)*menuScale,thick*size*menuScale,ink);
            switch(id)
            {
                case "Hospital":case "Medicine":B(-.09f,-.29f,.18f,.58f);B(-.29f,-.09f,.58f,.18f);break;
                case "Metro":B(-.23f,-.30f,.46f,.44f,.09f);UiBox(x-size*.16f,y-size*.21f,size*.32f,size*.16f,c,size*.03f);UiBox(x-size*.15f,y+size*.02f,size*.07f,size*.07f,c,size*.035f);UiBox(x+size*.08f,y+size*.02f,size*.07f,size*.07f,c,size*.035f);L(-.12f,.18f,-.22f,.31f,.06f);L(.12f,.18f,.22f,.31f,.06f);break;
                case "Tower":B(-.045f,-.34f,.09f,.66f);B(-.16f,-.14f,.32f,.09f,.04f);B(-.11f,-.05f,.22f,.05f);B(-.22f,.27f,.44f,.08f);break;
                case "Palace":B(-.31f,-.13f,.62f,.09f,.03f);B(-.20f,-.27f,.40f,.09f,.03f);B(-.14f,-.19f,.28f,.07f);foreach(float q in new[]{-.23f,-.045f,.14f})B(q,-.04f,.09f,.28f);B(-.30f,.23f,.60f,.07f);break;
                case "Airport":L(0,-.30f,0,.28f,.10f);L(0,-.06f,-.30f,.10f,.09f);L(0,-.06f,.30f,.10f,.09f);L(0,.22f,-.13f,.30f,.06f);L(0,.22f,.13f,.30f,.06f);break;
                case "Circuit":L(-.22f,-.30f,-.22f,.31f,.07f);for(int a=0;a<4;a++)for(int b=0;b<3;b++)if((a+b)%2==0)B(-.18f+a*.115f,-.29f+b*.115f,.115f,.115f);break;
                case "Proving":L(-.30f,.24f,.30f,.24f,.08f);L(-.12f,.22f,0,-.26f,.10f);L(.12f,.22f,0,-.26f,.10f);L(-.07f,.05f,.07f,.05f,.10f);break;
                case "Village":L(-.30f,-.02f,0,-.27f,.08f);L(0,-.27f,.30f,-.02f,.08f);B(-.20f,-.02f,.40f,.28f);UiBox(x-size*.05f,y+size*.08f,size*.10f,size*.18f,c,0);break;
                case "Terminal":B(-.30f,-.02f,.60f,.28f,.02f);B(-.09f,-.16f,.18f,.15f);UiBox(x-size*.10f,y-size*.30f,size*.20f,size*.20f,ink,size*.10f);UiBox(x-size*.06f,y+size*.09f,size*.12f,size*.17f,c,size*.05f);break;
                case "CityHall":B(-.28f,-.12f,.56f,.08f);foreach(float q in new[]{-.25f,-.09f,.07f,.19f})B(q,-.03f,.07f,.24f);B(-.30f,.22f,.60f,.07f);B(-.02f,-.32f,.04f,.20f);B(.02f,-.32f,.15f,.09f);break;
                case "Square":B(-.28f,.18f,.56f,.09f);B(-.12f,.02f,.24f,.16f);B(-.06f,-.18f,.12f,.21f,.03f);UiBox(x-size*.055f,y-size*.31f,size*.11f,size*.11f,ink,size*.055f);break;
                case "Fuel":UiPicture(UiIcon.Fuel,x-size*.33f,y-size*.33f,size*.66f,ink);break;case "Parking":B(-.17f,-.28f,.11f,.56f);B(-.17f,-.28f,.36f,.36f,.16f);UiBox(x-size*.07f,y-size*.18f,size*.15f,size*.16f,c,size*.07f);break;
                case "TaxiStand":B(-.09f,-.33f,.18f,.10f,.02f);L(-.16f,-.17f,.16f,-.17f,.07f);L(-.16f,-.17f,-.23f,0,.07f);L(.16f,-.17f,.23f,0,.07f);B(-.29f,-.01f,.58f,.21f,.05f);B(-.26f,.18f,.12f,.12f,.03f);B(.14f,.18f,.12f,.12f,.03f);UiBox(x-size*.23f,y+size*.05f,size*.09f,size*.08f,c,size*.03f);UiBox(x+size*.14f,y+size*.05f,size*.09f,size*.08f,c,size*.03f);break;
                case "Workshop":case "Garage":L(-.20f,.22f,.10f,-.08f,.13f);L(.10f,-.08f,.05f,-.24f,.10f);L(.10f,-.08f,.26f,-.03f,.10f);break;
                case "Food":case "Korean":case "Terrace":L(-.16f,-.24f,-.16f,.27f,.07f);L(-.25f,-.26f,-.25f,-.08f,.045f);L(-.07f,-.26f,-.07f,-.08f,.045f);L(-.25f,-.07f,-.07f,-.07f,.05f);L(.15f,-.02f,.15f,.27f,.07f);B(.07f,-.29f,.17f,.30f,.08f);break;
                case "Burger":B(-.27f,-.23f,.54f,.20f,.10f);B(-.29f,.00f,.58f,.08f,.03f);B(-.27f,.11f,.54f,.13f,.05f);break;
                case "Cafe":case "Rooftop":case "Machine":B(-.21f,-.12f,.34f,.34f,.07f);L(.16f,-.04f,.24f,.04f,.05f);L(.24f,.04f,.15f,.13f,.05f);L(-.11f,-.29f,-.11f,-.19f,.045f);L(.03f,-.29f,.03f,-.19f,.045f);break;
                case "Flats":case "Officetel":L(-.27f,-.02f,0,-.27f,.07f);L(0,-.27f,.27f,-.02f,.07f);B(-.18f,-.04f,.36f,.30f);UiBox(x-size*.05f,y+size*.08f,size*.10f,size*.18f,c,0);break;
                case "Bank":L(-.27f,-.12f,0,-.29f,.06f);L(0,-.29f,.27f,-.12f,.06f);B(-.27f,-.13f,.54f,.06f);foreach(float a in new[]{-.21f,-.04f,.13f})B(a,-.04f,.08f,.22f);B(-.27f,.20f,.54f,.08f);break;
                case "School":case "Middle":case "High":case "University":L(-.02f,-.30f,-.02f,-.06f,.05f);B(0,-.30f,.20f,.13f);B(-.28f,-.06f,.56f,.32f);foreach(float a in new[]{-.20f,.10f})UiBox(x+a*size,y+size*.03f,size*.10f,size*.09f,c,0);break;
                case "Church":B(-.05f,-.31f,.10f,.62f);B(-.19f,-.17f,.38f,.10f);break;
                case "Police":L(-.24f,-.18f,0,-.29f,.07f);L(0,-.29f,.24f,-.18f,.07f);B(-.24f,-.16f,.48f,.18f);L(-.21f,.02f,0,.28f,.10f);L(.21f,.02f,0,.28f,.10f);B(-.08f,-.02f,.16f,.2f);break;
                case "Fire":B(-.13f,-.02f,.26f,.30f,.12f);L(-.09f,.04f,.02f,-.30f,.10f);L(.10f,.06f,.12f,-.12f,.08f);break;
                case "Books":B(-.27f,-.20f,.25f,.40f,.03f);B(.02f,-.20f,.25f,.40f,.03f);break;
                case "Clothes":case "Fashion":B(-.15f,-.20f,.30f,.46f,.03f);L(-.13f,-.17f,-.28f,-.02f,.10f);L(.13f,-.17f,.28f,-.02f,.10f);break;
                case "Flowers":foreach(var p in new[]{new Vector2(-.13f,-.13f),new Vector2(.13f,-.13f),new Vector2(-.13f,.13f),new Vector2(.13f,.13f)})B(p.x-.12f,p.y-.12f,.24f,.24f,.12f);UiBox(x-size*.07f,y-size*.07f,size*.14f,size*.14f,c,size*.07f);break;
                default:B(-.24f,-.08f,.48f,.35f,.05f);L(-.12f,-.08f,-.12f,-.19f,.055f);L(.12f,-.08f,.12f,-.19f,.055f);L(-.12f,-.21f,.12f,-.21f,.055f);break;
            }
        }
        // On a map of any kind: those that belong to this distance, the ones under the ring last and larger.
        private void PaintSpots(Func<double,double,Vector2> at,float x,float y,float wide,float tall,float metres,bool large,bool below)
        {
            float size=large?Mathf.Lerp(27,19,Mathf.InverseLerp(.4f,2.2f,metres)):17,near=1;MapSpot over=null;
            foreach(var s in Spots())
            {
                if(!OnThisSide(s,below))continue;float shown=Mathf.Clamp01((s.Until*near-metres)/(s.Until*.12f));if(s==bigOn&&large)shown=1;if(shown<=0)continue;var p=at(s.At.x,s.At.y);float a=p.x/menuScale,b=p.y/menuScale;if(a<x-14||b<y-14||a>x+wide+14||b>y+tall+14)continue;
                if(large&&s.Grown>0){if(s==bigOn){over=s;continue;}SpotSign(s.Id,a,b,size*(1+.75f*s.Grown),shown);}else SpotSign(s.Id,a,b,size,shown);
            }
            if(over==null)return;{var p=at(over.At.x,over.At.y);SpotSign(over.Id,p.x/menuScale,p.y/menuScale,size*(1+.75f*over.Grown),1);}
        }

        // ---- The ring ----

        private Vector2 BigSize=>new Vector2(Screen.width,Screen.height)/menuScale;
        private Vector2 BigAt(Vector2 screen){var d=screen-BigSize*.5f;return bigCentre+new Vector2(d.x,-d.y)*bigMetres;}
        private Vector2 BigSeen(Vector2 map){var d=(map-bigCentre)/bigMetres;return BigSize*.5f+new Vector2(d.x,-d.y);}
        private void BigOpen()
        {
            bigReady=true;bigBelow=MapBelow;bigDeep=bigBelow?1:0;bigGoalName=null;bigHeld=bigList=false;var me=MapPlace;bigCentre=new Vector2((float)me.X,(float)me.Z);bigMetres=bigWanted=Mathf.Min(1.1f,BigFar);bigRing=BigSize*.5f;bigOn=null;bigPulse=0;foreach(var s in Spots())s.Grown=0;FindBigRoad();
        }
        // Nearer or further, so that what lies under the ring stays there.
        private void BigZoom(float times){bigWanted=Mathf.Clamp(bigWanted*times,BigNear,BigFar);}
        private void MoveRing(Vector2 by)
        {
            var size=BigSize;bigRing+=by;
            // Near the edge of the screen the map moves instead.
            float ex=size.x*.24f,ey=size.y*.24f;var held=new Vector2(Mathf.Clamp(bigRing.x,ex,size.x-ex),Mathf.Clamp(bigRing.y,ey,size.y-ey));var over=bigRing-held;bigRing=held;bigCentre+=new Vector2(over.x,-over.y)*bigMetres;
        }
        private void ReadBigMap(float dt,int pressed)
        {
            if(!bigReady)BigOpen();dt=Mathf.Min(dt,.05f);bigPulse+=dt;
            float Curve(float v){float m=Mathf.InverseLerp(.16f,1,Mathf.Abs(v));return Mathf.Sign(v)*m*m;}
            bool K(KeyCode a,KeyCode b)=>Input.GetKey(a)||Input.GetKey(b);float keyX=(K(KeyCode.D,KeyCode.RightArrow)?1:0)-(K(KeyCode.A,KeyCode.LeftArrow)?1:0),keyY=(K(KeyCode.S,KeyCode.DownArrow)?1:0)-(K(KeyCode.W,KeyCode.UpArrow)?1:0);
            // X or F opens a list of the nearest of every kind.
            if(pressed==2||Input.GetKeyDown(KeyCode.F)){bigList=!bigList;if(bigList)menu.Refresh();}
            if(bigList)
            {
                int down=menuUp.Step(keyY,dt)-menuPadUp.Step(PadAxis(0,6),dt)+menuStickUp.Step(PadAxis(0,1),dt);if(down!=0)menu.Move(down);
                if(pressed==0||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space)){MenuSubmit();return;}
                if(pressed==1||Input.GetKeyDown(KeyCode.Escape)){bigList=false;return;}
            }
            else
            {
                var push=new Vector2(Curve(PadAxis(0,0))+keyX+DPad(5),Curve(PadAxis(0,1))+keyY-DPad(6));push=Vector2.ClampMagnitude(push,1);
                // It lingers a little over whatever it lies on.
                if(push!=Vector2.zero)MoveRing(push*(BigSize.y*.85f*dt*(bigOn!=null&&push.magnitude<.95f?.55f:1)));
                if(pressed==0||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space)){GoBig();}
                if(pressed==3||Input.GetKeyDown(KeyCode.Delete)||Input.GetKeyDown(KeyCode.Backspace))StopBig();
                if(pressed==8||Input.GetKeyDown(KeyCode.T))TurnBig();
                if(OnFoot&&(pressed==4||pressed==5||Input.GetKeyDown(KeyCode.R))){SwitchGuide();FootNoise(FootSound.Kind.Soft,.12f);}
                if(!bigBelow){var stop=PlayerBusStop();if(stop!=null&&stop.Lines.Count>1){SyncBusStopSelection(stop);int step=(Input.GetKeyDown(KeyCode.Tab)&&!(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift))||Input.GetKeyDown(KeyCode.RightBracket)?1:0)-(Input.GetKeyDown(KeyCode.Tab)&&(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift))||Input.GetKeyDown(KeyCode.LeftBracket)?1:0);if(step!=0){busStopPick=(busStopPick+step+stop.Lines.Count)%stop.Lines.Count;FootNoise(FootSound.Kind.Click,.10f);}for(int k=0;k<stop.Lines.Count&&k<9;k++)if(Input.GetKeyDown(KeyCode.Alpha1+k)){busStopPick=k;FootNoise(FootSound.Kind.Click,.10f);}}}
                if(pressed==9||Input.GetKeyDown(KeyCode.Home)){var me=MapPlace;bigCentre=new Vector2((float)me.X,(float)me.Z);bigRing=BigSize*.5f;}
                if(pressed==1||Input.GetKeyDown(KeyCode.Escape)||KeyPressed(DriveKey.Navigation)){menu.Cancel();return;}
            }
            var pan=new Vector2(Curve(PadAxis(0,3)),Curve(PadAxis(0,4)));if(pan!=Vector2.zero)bigCentre+=new Vector2(pan.x,-pan.y)*(BigSize.y*.9f*dt*bigMetres);
            float zoom=(padDirect?PadAxis(0,9)-PadAxis(0,8):-PadAxis(0,2))+(K(KeyCode.Equals,KeyCode.KeypadPlus)||Input.GetKey(KeyCode.E)?1:0)-(K(KeyCode.Minus,KeyCode.KeypadMinus)||Input.GetKey(KeyCode.Q)?1:0);if(Mathf.Abs(zoom)>.06f)BigZoom(Mathf.Exp(-zoom*1.9f*dt));
            SettleBig(dt);
        }
        // Everything that follows from where the ring is.
        private void SettleBig(float dt)
        {
            bigDeep=Deepen(bigDeep,bigBelow,motion.Still);var under=BigAt(bigRing);bigMetres=Mathf.Lerp(bigMetres,bigWanted,1-Mathf.Exp(-14*dt));if(Mathf.Abs(bigMetres-bigWanted)<1e-4f)bigMetres=bigWanted;bigCentre+=under-BigAt(bigRing);
            double north=SpatialCityHill.Here?SpatialCityHill.North:SpatialCity.EdgeMaxZ;bigCentre=new Vector2(Mathf.Clamp(bigCentre.x,(float)(OuterLand.Here?OuterLand.West:SpatialCity.EdgeMinX),(float)(OuterLand.Here?OuterLand.East:SpatialCity.EdgeMaxX)),Mathf.Clamp(bigCentre.y,(float)(OuterLand.Here?OuterLand.South:SpatialCity.EdgeMinZ),(float)(OuterLand.Here?OuterLand.North:north)));
            // The nearest within it; hospitals, stations and the like come before a small shop.
            MapSpot best=null;float far=RingWide*.5f;foreach(var s in Spots()){if(s.Until<bigMetres||!OnThisSide(s,bigBelow))continue;float d=(BigSeen(s.At)-bigRing).magnitude;if(d>RingWide*.5f)continue;if(s.Until>=99)d*=.6f;if(d<far){far=d;best=s;}}
            if(best!=bigOn){bigOn=best;bigPulse=0;}foreach(var s in Spots())if(s.Grown>0||s==bigOn)s.Grown=motion.Still?s==bigOn?1:0:Mathf.MoveTowards(s.Grown,s==bigOn?1:0,dt*7);
            FindBigRoad();
        }
        // The road nearest to the ring, and the way it runs there.
        private void FindBigRoad()
        {
            bigRoadThere=false;if(cityLife==null||bigBelow)return;var p=BigAt(bigRing);var at=new TrafficVector(p.x,p.y);double best=double.MaxValue;
            for(double reach=40;reach<1100&&best>reach;reach*=3)foreach(var l in cityLife.World.Network.Lanes)
            {
                if(l.IsConnector||!l.Near(at,reach))continue;double s=TrafficMath.Clamp(l.Project(at,out _),0,l.Length);var q=l.PointAt(s);double d=(q-at).Length;if(d>=best)continue;best=d;bigRoadThere=true;bigRoad=new Vector2((float)q.X,(float)q.Z);var way=l.DirectionAt(s);bigRoadWay=new Vector2((float)way.X,(float)way.Z);
            }
        }
        private bool OverGoal=>Guiding&&(BigSeen(new Vector2((float)guide.Goal.X,(float)guide.Goal.Z))-bigRing).magnitude<RingWide*.4f;
        private void StopBig(){if(!Guiding)return;guide.Stop();Toast(UiIcon.Mark,Say("길 안내를 껐습니다","Directions off"));menu.Refresh();}
        // Once on the goal again takes it away, as people know it from other games.
        private void GoBig()
        {
            if(bigOn==null&&OverGoal){StopBig();return;}
            if(bigOn!=null){if(GuideTo(bigOn.Goal))Toast(UiIcon.Mark,SpotName(bigOn)+"  ·  "+Far(guide.Left));}
            else if(bigRoadThere){if(GuideTo(new TrafficVector(bigRoad.x,bigRoad.y)))Toast(UiIcon.Mark,PlayerText("Guide.Start")+"  ·  "+Far(guide.Left));}
            FootNoise(FootSound.Kind.Soft,.12f);menu.Refresh();
        }

        // ---- Drawing ----

        private void DrawTownPage(float w,float h)
        {
            if(!bigReady)BigOpen();var all=Scaled(0,0,w,h);
            bool mouseUp=Event.current.rawType==EventType.MouseUp;
            if(OnFoot&&GuideKindMouse(BelowWide(162))){if(mouseUp)bigHeld=false;return;}
            if(!bigList&&!bigBelow&&BusStopBigMouse(h)){if(mouseUp)bigHeld=false;return;}
            if(bigList&&BigListMouse(h)){if(mouseUp)bigHeld=false;}else BigMouse(all);
            if(!Painting)return;
            // On its way from the small map: only the picture, then what lies over it.
            float keep=uiAlpha;if(mapMove<1&&CityMap){DrawMapMove(h);uiAlpha=keep*Mathf.Clamp01((mapMove-.72f)/.28f);if(uiAlpha<=.01f){uiAlpha=keep;return;}}
            try{
            if(mapMove>=1||!CityMap)HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(MapLand.r,MapLand.g,MapLand.b,uiAlpha));
            if(CityMap)
            {
                if(mapMove>=1)PaintTown(0,0,w,h,bigCentre,Vector2.up,bigMetres,true);
                Vector2 Px(Vector2 v)=>v*menuScale;float a=uiAlpha;
                // From the ring to the road that is meant.
                if(bigRoadThere)
                {
                    var road=BigSeen(bigRoad);var way=new Vector2(bigRoadWay.x,-bigRoadWay.y);var to=road-bigRing;float d=to.magnitude;if(d>RingWide*.5f+4&&bigOn==null)Stroke(Px(bigRing+to/d*(RingWide*.5f)),Px(road-to/d*8),2*menuScale,new Color(1,1,1,.55f*a));
                    if(bigOn==null)
                    {
                        float pulse=1+.12f*Mathf.Sin(bigPulse*5);UiBox(road.x-10*pulse,road.y-10*pulse,20*pulse,20*pulse,new Color(.03f,.08f,.18f,.9f),10*pulse);UiBox(road.x-7.5f,road.y-7.5f,15,15,MapWay,7.5f);UiBox(road.x-3,road.y-3,6,6,Color.white,3);
                        foreach(int s in new[]{-1,1}){var tip=road+way*(s*19);var side=new Vector2(-way.y,way.x);foreach(int e in new[]{-1,1})Stroke(Px(tip),Px(tip-way*(s*6)+side*(e*5)),2.4f*menuScale,new Color(1,1,1,.85f*a));}
                    }
                }
                // The ring itself, closing round what it holds.
                float r=RingWide*.5f*(bigOn!=null?Mathf.Lerp(1,.86f,bigOn.Grown):1);UiOutline(bigRing.x-r-1.5f,bigRing.y-r-1.5f,2*r+3,2*r+3,new Color(.02f,.04f,.08f,.75f),r+1.5f,6.4f);UiOutline(bigRing.x-r,bigRing.y-r,2*r,2*r,bigOn!=null?UiMark:new Color(1,1,1,.96f),r,3.4f);
                if(bigOn==null)UiBox(bigRing.x-2.5f,bigRing.y-2.5f,5,5,Color.white,2.5f);BigCard(w,h);
            }
            // Names and keys over the map.
            UiBox(24,20,130,46,UiPanel,12);UiLabel(Scaled(40,20,270,46),menu.Text("Town"),menuCard,UiText);BelowTag(162,32,54,bigDeep);
            if(SpatialCity.Seoul&&!bigBelow)
            {
                var ringWorld=BigAt(bigRing);var dist=WorldDistricts.At(ringWorld.x,ringWorld.y);
                string dLabel=dist.FullName(PlayerKorean);
                float dx=OnFoot?BelowWide(162)+202:BelowWide(162)+8;
                float dw=Mathf.Max(136,menuLabel.CalcSize(UiContent(dLabel)).x/menuScale+34);
                UiBox(dx,20,dw,46,UiPanel,12);
                UiBox(dx+12,38,9,9,new Color(dist.R,dist.G,dist.B,.95f),4.5f);
                UiLabel(Scaled(dx+27,20,dw-34,46),dLabel,menuLabel,UiText);
            }
            if(OnFoot)DrawGuideKind(BelowWide(162));
            if(Guiding){if(bigGoalFor.X!=guide.Goal.X||bigGoalFor.Z!=guide.Goal.Z||bigGoalName==null){bigGoalFor=guide.Goal;bigGoalName=GoalName;}UiBox(w-324,20,300,58,new Color(.10f,.30f,.62f,.95f),12);DrawTurn(guide.Next,w-314,30,38,UiText);var name_=menuCard.CalcSize(UiContent(bigGoalName)).x<=232*menuScale?menuCard:menuLabel;UiLabel(Scaled(w-262,24,236,28),Fit(bigGoalName,name_,234),name_,UiText);UiLabel(Scaled(w-262,50,230,22),Far(guide.Left)+"  ·  "+Minutes(guide.Seconds),unitLeft,UiText);if(OnFoot)DrawLegs(w-324,84,300);}
            if(bigList)DrawBigList(h);else if(!bigBelow)DrawBigBusStopMenu(h);BigKeys(w,h);
            }finally{uiAlpha=keep;}
        }
        private const float BigBusWide=292,BigBusHead=36,BigBusRow=36,BigBusPad=8;
        private Rect BigBusStopRect(float h,int lines){float tall=BigBusHead+lines*BigBusRow+BigBusPad;return new Rect(24,h-76-tall,BigBusWide,tall);}
        private bool BusStopBigMouse(float h)
        {
            var e=Event.current;if(menuCheck||!CityMap)return false;
            var stop=PlayerBusStop();if(stop==null||stop.Lines.Count==0)return false;
            SyncBusStopSelection(stop);int n=stop.Lines.Count;
            var box=BigBusStopRect(h,n);
            if(!Scaled(box.x,box.y,box.width,box.height).Contains(e.mousePosition))return false;
            if(e.type==EventType.ScrollWheel&&n>1){busStopPick=(busStopPick+(e.delta.y>0?1:-1)+n)%n;FootNoise(FootSound.Kind.Click,.10f);e.Use();return true;}
            if(e.type==EventType.MouseDown&&e.button==0)
            {
                int i=Mathf.FloorToInt((e.mousePosition.y/menuScale-(box.y+BigBusHead))/BigBusRow);
                if(i>=0&&i<n){busStopPick=i;FootNoise(FootSound.Kind.Click,.10f);}
                menuPadUsed=false;e.Use();return true;
            }
            return e.type==EventType.MouseDrag||e.type==EventType.MouseUp;
        }
        private void DrawBigBusStopMenu(float h)
        {
            if(!CityMap)return;
            var stop=PlayerBusStop();if(stop==null||stop.Lines.Count==0)return;
            SyncBusStopSelection(stop);int n=stop.Lines.Count,pick=Mathf.Clamp(busStopPick,0,n-1);
            var box=BigBusStopRect(h,n);float x=box.x,y=box.y,wide=box.width,tall=box.height;
            UiBox(x,y,wide,tall,UiPanel,12);UiOutline(x,y,wide,tall,MapRim,12,1.2f);
            UiLabel(Scaled(x+14,y+6,wide-104,24),Fit(BusStopName(stop),menuCard,wide-108),menuCard,UiText);
            if(n>1)UiLabel(Scaled(x+wide-98,y+7,86,22),Say("클릭 · Tab","Click · Tab"),menuRight,UiMuted);
            for(int i=0;i<n;i++)
            {
                int id=stop.Lines[i];if(id<0||id>=BusStops.Lines.Length)continue;
                var l=BusStops.Lines[id];int stopIdx=l.Index(stop);
                double due=cityLife.Due(l,stopIdx,out _);
                string eta=due<0?Say("정차 중","Here"):due>1e8?"-":due<50?Say("곧 도착","Soon"):Math.Ceiling(due/60)+Say("분"," min");
                var nextStop=l.Stops[(stopIdx+1)%l.Stops.Count];
                float ry=y+BigBusHead+i*BigBusRow;bool on=i==pick;var col=BusColour(l.Id);
                if(on){UiBox(x+6,ry+1,wide-12,BigBusRow-2,new Color(1,1,1,.14f),8);UiBox(x+6,ry+5,3.5f,BigBusRow-10,col,2);}
                UiBox(x+16,ry+7,44,22,col,5);UiLabel(Scaled(x+16,ry+6,44,23),l.Number,unitStyle,Color.white);
                UiLabel(Scaled(x+68,ry+7,wide-140,22),Fit("→ "+BusStopName(nextStop),unitLeft,wide-142),unitLeft,on?UiText:UiMuted);
                UiLabel(Scaled(x+wide-72,ry+7,58,22),eta,menuRight,due<50?UiMark:(on?UiText:UiMuted));
            }
        }
        // What the ring holds, or the road it would lead to.
        private void BigCard(float w,float h)
        {
            bool goal=bigOn==null&&OverGoal;if(bigOn==null&&!goal)return;string name=goal?Say("목적지","Destination"):SpotName(bigOn);string far=goal?Say("한 번 더 누르면 안내를 끕니다","Press again to stop"):(bigOn.Id=="Tower"||bigOn.Id=="Terminal"||bigOn.Id=="CityHall"||bigOn.Id=="Square"||bigOn.Id=="Palace"||bigOn.Id=="Machine"?"":PlayerText("Town."+bigOn.Id)+"  ·  ")+Far((bigOn.Goal-MapPlace).Length);
            float wide=Mathf.Max(170,menuCard.CalcSize(UiContent(name)).x/menuScale+40),x=bigRing.x+RingWide*.5f+14,y=bigRing.y-29;if(goal)wide=Mathf.Max(wide,270);if(x+wide>w-20)x=bigRing.x-RingWide*.5f-14-wide;
            UiBox(x,y,wide,58,UiPanel,12);UiBox(x,y+10,3,38,goal?UiSerious:SpotColour(bigOn.Id),1.5f);UiLabel(Scaled(x+16,y+5,wide-24,28),name,menuCard,UiText);UiLabel(Scaled(x+16,y+31,wide-24,20),far,unitLeft,UiMuted);
        }
        private void BigKeys(float w,float h)
        {
            bool pad=menuPadUsed,kr=menu.Korean;float y=h-46;UiBox(0,h-60,w,60,new Color(.03f,.04f,.06f,.82f),0);float x=30;
            if(bigList){x=UiKey(x,y,pad?MenuText.PadAxis(6,kr):"↑ ↓",menu.Text("MoveRows"));x=UiKey(x,y,pad?MenuText.PadButton(0,kr):"Enter",Say("길 안내","Go there"));UiKey(x,y,pad?MenuText.PadButton(1,kr):"Esc",menu.Text("Back"));return;}
            x=UiKey(x,y,pad?MenuText.PadButton(0,kr):Say("클릭","Click"),bigOn==null&&OverGoal?Say("안내 끄기","Stop"):Say("길 안내","Go there"));x=UiKey(x,y,pad?Say("왼쪽 스틱","Left stick"):Say("끌기","Drag"),Say("이동","Move"));x=UiKey(x,y,pad?"LT  RT":Say("휠","Wheel"),Say("축소 / 확대","Zoom"));
            x=UiKey(x,y,pad?MenuText.PadButton(2,kr):"F",Say("가까운 곳","Nearby"));if(Guiding)x=UiKey(x,y,pad?MenuText.PadButton(3,kr):"Del",Say("안내 끄기","Stop"));x=UiKey(x,y,pad?MenuText.PadButton(9,kr):"Home",Say("내 위치","Where I am"));if(MetroTrack.Current!=null)x=UiKey(x,y,pad?MenuText.PadButton(8,kr):"T",bigBelow?Say("지상 보기","Streets"):Say("지하 보기","Below"));if(OnFoot)x=UiKey(x,y,pad?MenuText.PadButton(4,kr)+" "+MenuText.PadButton(5,kr):"R",Say("도보 / 대중교통","Walk / transit"));UiKey(x,y,pad?MenuText.PadButton(1,kr):"Esc",menu.Text("Back"));
        }
        private float BelowWide(float x)=>MetroTrack.Current!=null?x+66:x;
        // Which of the two one is led by.
        private void DrawGuideKind(float x)
        {
            const float wide=92;UiBox(x,20,wide*2+8,46,UiPanel,12);float at=motion.To("guidekind",0,GuideTransit?1:0,16,GuideTransit?1:0);UiBox(x+4+wide*at,24,wide,38,GuideTransit?new Color(.13f,.36f,.66f,.95f):new Color(.36f,.39f,.44f,.95f),9);
            UiLabel(Scaled(x+4,24,wide,38),Say("도보","Walk"),unitStyle,GuideTransit?UiMuted:UiText);UiLabel(Scaled(x+4+wide,24,wide,38),Say("대중교통","Transit"),unitStyle,GuideTransit?UiText:UiMuted);
        }
        private bool GuideKindMouse(float x)
        {var e=Event.current;if(menuCheck||e.type!=EventType.MouseDown||e.button!=0||!Scaled(x,20,192,46).Contains(e.mousePosition))return false;e.Use();menuPadUsed=false;SwitchGuide();return true;}
        // The parts of the way, one under the other in their colours.
        private void DrawLegs(float x,float y,float wide)
        {
            if(guide.Legs.Count==0)return;int n=Mathf.Min(7,guide.Legs.Count);UiBox(x,y,wide,n*30+12,UiPanel,12);
            for(int i=0;i<n;i++)
            {
                var l=guide.Legs[i];float at=y+6+i*30;UiBox(x+12,at+4,5,22,GuideColour(l.Kind),2.5f);string text=l.Kind==FootWays.Kind.Walk?Say("걷기  ","Walk  ")+Far(l.To-l.From):l.Kind==FootWays.Kind.Bus?BusStops.Lines[l.Line].Number+Say("번  ","  ")+BusStopName(BusStops.Lines[l.Line].Stops[l.Board])+" → "+BusStopName(BusStops.Lines[l.Line].Stops[l.Off]):MetroLine.Title(l.Track.Line,PlayerKorean)+"  "+MetroLine.Name(l.Track.Calls[l.Board].Station,PlayerKorean)+" → "+MetroLine.Name(l.Track.Calls[l.Off].Station,PlayerKorean)+" ("+MetroLine.Name(l.Track.Calls[l.Board].Next,PlayerKorean)+Say(" 방면)"," side)");
                UiLabel(Scaled(x+26,at,wide-90,30),text,unitLeft,UiText);UiLabel(Scaled(x+wide-64,at,54,30),Math.Max(1,Math.Ceiling(l.Seconds/60))+Say("분"," min"),unitLeft,UiMuted);
            }
        }
        private const float ListTop=84,ListWide=300;
        private float ListPitch(float h)=>Mathf.Min(34,(h-ListTop-90)/Mathf.Max(1,Mathf.Min(menu.Rows.Count,16)));
        private int ListFrom=>Mathf.Clamp(menu.Focus-8,0,Mathf.Max(0,menu.Rows.Count-16));
        private void DrawBigList(float h)
        {
            float pitch=ListPitch(h);int from=ListFrom,n=Mathf.Min(16,menu.Rows.Count-from);UiBox(24,ListTop-8,ListWide,pitch*n+16,UiPanel,12);
            for(int i=0;i<n;i++)
            {
                var row=menu.Rows[from+i];float y=ListTop+i*pitch;bool on=from+i==menu.Focus;if(on)UiBox(30,y,ListWide-12,pitch-2,new Color(1,1,1,.13f),8);string id=row.Id.StartsWith("Town.",StringComparison.Ordinal)?row.Id.Substring(5):"";
                if(id!=""&&id!="Stop"&&id!="Car")SpotSign(id,48,y+pitch*.5f-1,20,1);UiLabel(Scaled(68,y,ListWide-140,pitch-2),row.Label,menuLabel,on?UiText:UiMuted);if(row.Value!="")UiLabel(Scaled(24+ListWide-92,y,80,pitch-2),row.Value,menuRight,UiMuted);
            }
        }
        // True while the pointer is over the list.
        private bool BigListMouse(float h)
        {
            var e=Event.current;float pitch=ListPitch(h);int from=ListFrom,n=Mathf.Min(16,menu.Rows.Count-from);if(menuCheck||!Scaled(24,ListTop-8,ListWide,pitch*n+16).Contains(e.mousePosition))return false;
            if(e.type==EventType.ScrollWheel){menu.Move(e.delta.y>0?1:-1);e.Use();return true;}
            int i=Mathf.FloorToInt((e.mousePosition.y/menuScale-ListTop)/pitch);if(i<0||i>=n)return true;if(menuMouseMoved)menu.Point(from+i);if(e.type==EventType.MouseDown&&e.button==0){menu.Point(from+i);e.Use();menuPadUsed=false;MenuSubmit();}return true;
        }
        // Drag to move, wheel to come nearer, a click to go there; the ring is where the pointer is.
        private void BigMouse(Rect area)
        {
            var e=Event.current;if(menuCheck||menu.Capture!=GameMenu.CaptureKind.None)return;if(!menuPadUsed&&menuMouseMoved)bigRing=e.mousePosition/menuScale;
            if(e.type==EventType.ScrollWheel){bigRing=e.mousePosition/menuScale;menuPadUsed=false;BigZoom(Mathf.Pow(1.14f,Mathf.Clamp(e.delta.y,-3,3)));e.Use();}
            else if(e.type==EventType.MouseDown&&e.button==0){bigHeld=true;bigMoved=false;bigGrab=e.mousePosition;menuPadUsed=false;e.Use();}
            else if(bigHeld&&e.type==EventType.MouseDrag)
            {if((e.mousePosition-bigGrab).sqrMagnitude>36||bigMoved){bigMoved=true;var d=(e.mousePosition-bigGrab)*(bigMetres/menuScale);bigCentre+=new Vector2(-d.x,d.y);bigGrab=e.mousePosition;}e.Use();}
            else if(bigHeld&&e.rawType==EventType.MouseUp){bigHeld=false;if(bigMoved)return;bigRing=e.mousePosition/menuScale;SettleBig(0);e.Use();GoBig();}
        }
        // Chosen from the list: the map goes there and shows the way.
        private void ShowBig(TrafficVector at){bigList=false;bigCentre=new Vector2((float)at.X,(float)at.Z);bigRing=BigSize*.5f;SettleBig(0);menu.Refresh();}
    }
}
#endif
