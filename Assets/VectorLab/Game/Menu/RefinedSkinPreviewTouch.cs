#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The screen in the middle of the car, worked by the driver: the eyes go to it, and what is drawn there can be touched
    // with the mouse or picked with the pad. The car drives on meanwhile, as it does when somebody looks away from the road.
    public sealed partial class RefinedSkinPreview
    {
        private enum CarApp { Map, Search, Music, Radio, Tv, Car }
        private sealed class TouchZone{public string Id;public Rect Area;public Action<Vector2> Act;public bool Pick;}
        private readonly List<TouchZone> touchZones=new List<TouchZone>();
        private CarApp touchApp;
        private bool touchHeld,touchTyping;
        private float touchNear,touchPressedAt=-9;
        private string touchPick,touchPressed;
        private RefinedDrivingHandling.CameraMode touchBack;
        private Vector2 touchAt=new Vector2(-1,-1),touchDown,touchLast,mapPan;
        private bool touchDragging,touchMoved;
        private float mapZoom=1;
        private string findKeys="";private bool findLatin,findStrong;private int findFrom;
        private readonly List<string> findRecent=new List<string>();
        private float touchRepeat;private Vector2 touchPush;
        // What the hand is at; the keys of the keyboard are letters there, not pedals.
        private bool TouchTyping=>touchHeld&&touchTyping;
        private bool TouchCan=>carView!=null&&carView.ScreenFace!=null&&!OnFoot&&boardWay==0&&spatialSession!=null&&!mending;
        // In its own units: large letters while it is only glanced at, more room when the eyes are before it.
        private Vector2 TouchSize
        {
            get
            {
                if(carView.Style.Original)return touchHeld?new Vector2(720,360):new Vector2(440,220);
                return new Vector2(Mathf.Round(carView.Style.ScreenWide*4800),Mathf.Round(carView.Style.ScreenHigh*4800));
            }
        }

        // ---- Opening and closing ----

        private void OpenTouch(CarApp? app=null)
        {
            if(!TouchCan)return;if(!ScreenPower){Toast(UiIcon.Silent,PlayerText("Touch")+"  ·  "+PlayerText("NoPower"));return;}
            if(app.HasValue)touchApp=app.Value;if(touchHeld)return;
            touchBack=cameraMode;if(cameraMode!=RefinedDrivingHandling.CameraMode.Driver){cameraMode=RefinedDrivingHandling.CameraMode.Driver;cameraSnap=true;}
            touchHeld=true;touchPick=null;touchTyping=touchApp==CarApp.Search;mapPan=Vector2.zero;cameraOrbit.Center();CloseWheels();KeepDPad();
        }
        private void CloseTouch()
        {
            if(!touchHeld)return;touchHeld=touchTyping=touchDragging=false;touchAt=new Vector2(-1,-1);
            if(touchBack!=RefinedDrivingHandling.CameraMode.Driver)touchNear=0;
            if(touchBack!=RefinedDrivingHandling.CameraMode.Driver&&cameraMode==RefinedDrivingHandling.CameraMode.Driver)ShowView(touchBack);
            CloseWheels();KeepDPad();
        }
        private void GoApp(CarApp app){touchApp=app;touchTyping=app==CarApp.Search;touchPick=null;findFrom=0;}

        // ---- Once a frame: true while the hand is at the screen ----

        private bool UpdateTouch()
        {
            if(touchHeld&&(!TouchCan||!ScreenPower||!running||cameraMode!=RefinedDrivingHandling.CameraMode.Driver)){CloseTouch();return false;}
            if(HandsOff)return touchHeld;
            if(!touchHeld){if(!KeyPressed(DriveKey.Screen)||!TouchCan)return false;OpenTouch();return touchHeld;}
            bool pad=gamepadEnabled&&gamepadArmed&&!padProfile.ExplicitDevices&&PadFocus;
            if(pad&&PadButtonDown(0,gameSettings.PadButton(PadAction.Pause))){CloseTouch();return false;}
            if(Input.GetKeyDown(KeyCode.Escape)||!touchTyping&&KeyPressed(DriveKey.Screen)||pad&&PadButtonDown(0,1)){CloseTouch();return true;}
            if(KeyPressed(DriveKey.Navigation)){if(touchApp==CarApp.Map)CloseTouch();else GoApp(CarApp.Map);return true;}
            if(touchTyping)ReadTouchKeys();
            ReadTouchMouse();if(pad)ReadTouchPad();
            return true;
        }
        private void ReadTouchKeys()
        {
            foreach(char c in Input.inputString)
            {
                if(c=='\b'){FindBack();continue;}
                if(c=='\n'||c=='\r'){var first=FindPlaces();if(first.Count>0)GoFound(first[0]);return;}
                if(!char.IsControl(c)&&findKeys.Length<24){findKeys+=c>='가'&&c<='힣'?HangulKeys.Split(c.ToString()):(findLatin?c:HangulKeys.FromLatin(c)).ToString();findFrom=0;}
            }
        }
        private void FindBack(){if(findKeys.Length>0)findKeys=findKeys.Substring(0,findKeys.Length-1);findFrom=0;}
        // Where on the screen, in its units, something in the window lies.
        private bool TouchPoint(Vector2 at,out Vector2 point)
        {
            point=default;var face=carView?.ScreenFace;if(face==null||drivingCamera==null)return false;
            carView.Cabin(out var origin,out var turn);var ray=drivingCamera.ScreenPointToRay(at);var back=Quaternion.Inverse(turn);
            var from=back*(transform.InverseTransformPoint(ray.origin)-origin);var way=back*(Quaternion.Inverse(transform.rotation)*ray.direction);
            float facing=Vector3.Dot(way,face.Normal);if(Mathf.Abs(facing)<1e-4f)return false;float far=Vector3.Dot(face.Centre-from,face.Normal)/facing;if(far<=0)return false;
            var hit=from+way*far-face.Centre;var size=TouchSize;
            point=new Vector2((.5f+Vector3.Dot(hit,face.Right)/(2*face.HalfWidth))*size.x,(.5f-Vector3.Dot(hit,face.Up)/(2*face.HalfHeight))*size.y);
            return point.x>=0&&point.y>=0&&point.x<=size.x&&point.y<=size.y;
        }
        // The other way round, for the checks: where in the window something on the screen is seen.
        private Vector2 TouchSeen(Vector2 point)
        {
            var face=carView.ScreenFace;carView.Cabin(out var origin,out var turn);var size=TouchSize;
            return drivingCamera.WorldToScreenPoint(transform.TransformPoint(origin+turn*(face.Centre+face.Right*((point.x/size.x-.5f)*2*face.HalfWidth)+face.Up*((.5f-point.y/size.y)*2*face.HalfHeight))));
        }
        private bool TouchFinger(string id)
        {
            var zone=touchZones.Find(z=>z.Id==id);if(zone==null||!TouchPoint(TouchSeen(zone.Area.center),out var at))return false;var found=ZoneAt(at);if(found!=zone)return false;PressZone(zone,at);return true;
        }
        // For pictures: -vector-controls touch=Search,find=ㅈㅇ,channel=0
        private string touchWish;private int touchChannel=-1;
        private void WishTouch(){if(touchWish==null||!TouchCan||!ScreenPower)return;OpenTouch((CarApp)Enum.Parse(typeof(CarApp),touchWish,true));touchWish=null;if(touchChannel>=0)PlayTv(touchChannel);}
        private TouchZone ZoneAt(Vector2 point){for(int i=touchZones.Count-1;i>=0;i--)if(touchZones[i].Area.Contains(point))return touchZones[i];return null;}
        private void PressZone(TouchZone zone,Vector2 at)
        {
            if(zone==null)return;touchPressed=zone.Id;touchPressedAt=Time.unscaledTime;screenTouched=Time.unscaledTime;zone.Act?.Invoke(at);
        }
        private void ReadTouchMouse()
        {
            if(menuPadUsed||!TouchPoint(Input.mousePosition,out var at)){touchAt=new Vector2(-1,-1);if(!Input.GetMouseButton(0))touchDragging=false;if(!menuPadUsed&&Input.GetMouseButtonDown(1))CloseTouch();return;}
            touchAt=at;if(Input.GetMouseButtonDown(1)){CloseTouch();return;}
            float wheel=Mathf.Clamp(Input.mouseScrollDelta.y,-3,3);
            if(wheel!=0){if(touchApp==CarApp.Map)ZoomMap(wheel*.8f);else findFrom=Mathf.Max(0,findFrom-(int)Mathf.Sign(wheel));}
            if(Input.GetMouseButtonDown(0))
            {
                var zone=ZoneAt(at);touchDown=touchLast=at;touchMoved=false;
                // The map moves under the finger; it is only touched when that is lifted without having moved.
                if(zone!=null&&zone.Id=="map")touchDragging=true;else PressZone(zone,at);
            }
            if(!touchDragging)return;
            if((at-touchDown).sqrMagnitude>40)touchMoved=true;
            if(touchMoved){var d=at-touchLast;mapPan+=d;touchLast=at;}
            if(Input.GetMouseButtonUp(0)){touchDragging=false;if(!touchMoved)PressZone(ZoneAt(at),at);}
        }
        private void ReadTouchPad()
        {
            int turn=(PadButtonDown(0,5)?1:0)-(PadButtonDown(0,4)?1:0);if(turn!=0){GoApp((CarApp)(((int)touchApp+turn+6)%6));rumble.Tap(.4);return;}
            var push=new Vector2(DPad(5),-DPad(6));var stick=new Vector2(PadAxis(0,LookX),PadAxis(0,LookY));if(push.sqrMagnitude<.25f&&stick.sqrMagnitude>.3f)push=stick;
            push=push.sqrMagnitude<.25f?Vector2.zero:Mathf.Abs(push.x)>=Mathf.Abs(push.y)?new Vector2(Mathf.Sign(push.x),0):new Vector2(0,Mathf.Sign(push.y));
            touchRepeat-=Time.unscaledDeltaTime;
            if(push!=Vector2.zero&&(push!=touchPush||touchRepeat<=0)){MoveTouch(push);touchRepeat=push!=touchPush?.38f:.12f;}touchPush=push;
            if(PadButtonDown(0,0)){var zone=touchZones.Find(z=>z.Id==touchPick&&z.Pick);if(zone==null)MoveTouch(Vector2.zero);else{PressZone(zone,zone.Area.center);rumble.Tap(.6);}}
            if(touchTyping&&PadButtonDown(0,2))FindBack();
        }
        // The nearest thing that way.
        private void MoveTouch(Vector2 way)
        {
            var now=touchZones.Find(z=>z.Id==touchPick&&z.Pick);TouchZone best=null;float least=float.MaxValue;
            if(now==null){best=touchZones.Find(z=>z.Pick&&!z.Id.StartsWith("app"))??touchZones.Find(z=>z.Pick);touchPick=best?.Id;return;}
            foreach(var z in touchZones)
            {
                if(!z.Pick||z==now)continue;var d=z.Area.center-now.Area.center;float ahead=Vector2.Dot(d,way),beside=Mathf.Abs(way.x!=0?d.y:d.x);if(ahead<4)continue;
                // What overlaps in the other direction counts as straight ahead.
                float half=way.x!=0?(z.Area.height+now.Area.height)*.5f:(z.Area.width+now.Area.width)*.5f;float cost=ahead+Mathf.Max(0,beside-half*.6f)*3+beside*.2f;if(cost<least){least=cost;best=z;}
            }
            if(best!=null){touchPick=best.Id;rumble.Tap(.2);}
        }

        // ---- The eyes before the screen ----

        // Only from the seat; outside nothing of it is left over.
        private bool LookingAtScreen=>touchNear>0&&InDriverSeat;
        private void ApproachScreen(Vector3 origin,Quaternion turn,Vector3 sway,ref Vector3 eye,ref Quaternion look)
        {
            float to=touchHeld?1:0;touchNear=motion.Still||Calm?to:Mathf.MoveTowards(touchNear,to,Time.unscaledDeltaTime/.6f);var face=carView.ScreenFace;if(touchNear<=0||face==null)return;
            // The driver leans over: from the side of the seat and with the dashboard round it, so that it stays a thing in the car and no window of the game.
            float t=UiMotion.Smooth(touchNear);drivingCamera.fieldOfView=Mathf.Lerp(drivingCamera.fieldOfView,Mathf.Min(drivingCamera.fieldOfView,46),t);
            float half=Mathf.Tan(drivingCamera.fieldOfView*.5f*Mathf.Deg2Rad),shape=(float)Screen.width/Mathf.Max(1,Screen.height);
            float away=Mathf.Max(.2f,Mathf.Max(face.HalfHeight/(half*.70f),face.HalfWidth/(half*shape*.57f)));
            var seat=(carView.Eyes(0)-face.Centre).normalized;var from=(face.Normal*.55f+seat*.45f).normalized;
            var before=face.Centre+from*away+sway*.5f;var at=face.Centre+face.Up*(away*half*.10f)-face.Right*(away*half*.10f);
            eye=Vector3.Lerp(eye,origin+turn*before,t);look=Quaternion.Slerp(look,turn*Quaternion.LookRotation(at-before,Vector3.up),t);
        }

        // ---- What is on it ----

        private bool TouchLit(string id)=>touchHeld&&(menuPadUsed?touchPick==id:touchAt.x>=0&&ZoneAt(touchAt)?.Id==id);
        private float TouchFlash(string id)=>touchPressed==id?Mathf.Clamp01(1-(Time.unscaledTime-touchPressedAt)*4):0;
        private readonly List<TouchZone> nextZones=new List<TouchZone>();
        private void Zone(string id,float x,float y,float w,float h,Action<Vector2> act,bool pick=true)=>nextZones.Add(new TouchZone{Id=id,Area=new Rect(x,y,w,h),Act=act,Pick=pick});
        // A key with a drawing, a text or both.
        private void Key(string id,float x,float y,float w,float h,string glyph,string text,bool on,in Paint5 c,Action act,int size=15,float round=9)
        {
            bool lit=TouchLit(id);float flash=TouchFlash(id);var back=on?c.Mark:Color.Lerp(c.Card,c.Ink,lit?.13f:0);back=Color.Lerp(back,c.Mark,flash*.7f);UiBox(x,y,w,h,back,round);
            if(lit&&menuPadUsed)UiOutline(x-1.5f,y-1.5f,w+3,h+3,c.Ink,round+1.5f,2);
            var ink=on?ReadableOn(c.Mark):c.Ink;
            if(glyph!=null&&text!=null){WheelGlyph(glyph,x+h*.5f+1,y+h*.5f,h*.52f,ink);Write(x+h*.92f,y,w-h*1.0f,h,text,size,ink);}
            else if(glyph!=null)WheelGlyph(glyph,x+w*.5f,y+h*.5f,Mathf.Min(w,h)*.56f,ink);
            else Write(x+3,y,w-6,h,text,size,ink,TextAnchor.MiddleCenter);
            Zone(id,x,y,w,h,_=>act());
        }
        private static Color ReadableOn(Color back)=>back.r*.3f+back.g*.59f+back.b*.11f>.55f?new Color(.04f,.05f,.07f):Color.white;
        private Paint5 TouchPaint()=>carView.Style.Original?new Paint5(Rgb(0x0D1014),Rgb(0x1E242C),Rgb(0xF3F6F9),Rgb(0x97A3B1),Rgb(0x3E8EFF)):Palette(carView.Style.Page);
        private const float DockTall=52;
        // The whole screen; false leaves it to the page of that car.
        private bool DrawTouch(float w,float h)
        {
            var c=TouchPaint();
            if(!touchHeld){if(tv.Speaking){UiBox(0,0,w,h,Color.black,0);TvPicture(0,0,w,h,c);touchZones.Clear();return true;}touchZones.Clear();if(!carView.Style.Original)return false;Glance(w,h,c);return true;}
            nextZones.Clear();UiBox(0,0,w,h,c.Back,0);float room=h-DockTall;
            switch(touchApp){case CarApp.Map:MapApp(w,room,h,c);break;case CarApp.Search:SearchApp(w,room,c);break;case CarApp.Music:MusicApp(w,room,c);break;case CarApp.Radio:RadioApp(w,room,c);break;case CarApp.Tv:TvApp(w,room,c);break;default:CarPage(w,room,c);break;}
            Dock(w,room,c);touchZones.Clear();touchZones.AddRange(nextZones);return true;
        }
        private static readonly string[] AppGlyphs={"Map","Search","Music","Radio","Tv","Car"};
        private void Dock(float w,float y,in Paint5 c)
        {
            UiBox(0,y,w,DockTall,Color.Lerp(c.Back,Color.black,.35f),0);UiBox(0,y,w,1,new Color(c.Dim.r,c.Dim.g,c.Dim.b,.28f),0);
            bool wide=w>640;float side=wide?148:0,cell=Mathf.Min(74,(w-side*2-8)/7),x=(w-cell*7)*.5f;
            for(int i=0;i<7;i++)
            {
                string id=i<6?"app"+i:"close";bool on=i==(int)touchApp,lit=TouchLit(id);float cx=x+cell*(i+.5f),at=y+DockTall*.5f;int which=i;
                if(on||lit)UiBox(cx-cell*.5f+4,y+6,cell-8,DockTall-12,on?new Color(c.Ink.r,c.Ink.g,c.Ink.b,.16f):new Color(c.Ink.r,c.Ink.g,c.Ink.b,.08f),10);if(lit&&menuPadUsed)UiOutline(cx-cell*.5f+4,y+6,cell-8,DockTall-12,c.Ink,10,2);
                WheelGlyph(i<6?AppGlyphs[i]:"Close",cx,at-(on?2:0),25,on?c.Ink:c.Dim);if(on)UiBox(cx-9,y+DockTall-9,18,3,c.Mark,1.5f);
                Zone(id,cx-cell*.5f,y,cell,DockTall,_=>{if(which<6)GoApp((CarApp)which);else CloseTouch();});
            }
            if(!wide)return;
            Write(16,y,70,DockTall,ClockNow,19,c.Ink,TextAnchor.MiddleLeft,true);Write(84,y,60,DockTall,AirNow,14,c.Dim,TextAnchor.MiddleLeft,true);
            // Loudness of the radio and the television.
            float v=w-144;Key("quiet",v,y+10,34,32,"Minus",null,false,c,()=>Louder(-1));Key("loud",w-46,y+10,34,32,"Plus",null,false,c,()=>Louder(1));
            Write(v+34,y,64,DockTall,Mathf.RoundToInt(gameSettings.RadioVolume*100)+"",16,c.Ink,TextAnchor.MiddleCenter,true);
        }
        private void Louder(int way){gameSettings.RadioVolume=Mathf.Clamp01(Mathf.Round((gameSettings.RadioVolume+way*.05f)*20)/20);MarkMenuDirty();}

        // At a glance while driving: the way, what plays, the time.
        private void Glance(float w,float h,in Paint5 c)
        {
            float map=Mathf.Round(w*.56f);touchMap=default;ScreenMap(0,0,map,h,w,h,c);if(CityMap)UiShade(Scaled(0,0,1,1),0);
            float x=map+14,cw=w-x-14;Write(x,8,cw*.6f,28,ClockNow,24,c.Ink,TextAnchor.MiddleLeft,true);Write(x+cw*.5f,8,cw*.5f,28,AirNow,17,c.Dim,TextAnchor.MiddleRight,true);
            float top=44,tall=(h-top-20)*.5f;UiBox(map+8,top,w-map-16,tall,c.Card,11);
            if(!Next(x+2,top+8,cw-4,tall-16,c)){Write(x+2,top+8,cw,22,PlayerText("Trip"),14,c.Mark);Write(x+2,top+tall*.42f,cw,tall*.5f,TripNow+"  ·  "+TripClock,18,c.Ink,TextAnchor.MiddleLeft,true);}
            float y=top+tall+8;UiBox(map+8,y,w-map-16,tall,c.Card,11);
            if(DefrosterState>0&&!musicOn&&!radio.Speaking){UiPicture(UiIcon.Heat,x+2,y+tall*.5f-12,24,c.Mark);Write(x+34,y,cw-34,tall,PlayerText("Defroster."+DefrosterNames[DefrosterState]),17,controls.Ignition?c.Ink:c.Dim);}else Song(x+2,y+9,cw-4,tall-18,c);
        }

        // ---- Map and directions ----

        private (Vector2 Centre,Vector2 Up,float Metres,Vector2 Middle) touchMap;
        private void ZoomMap(float steps)=>mapZoom=Mathf.Clamp(mapZoom*Mathf.Pow(.8f,steps),.45f,5);
        private void MapApp(float w,float h,float all,in Paint5 c)
        {
            if(!CityMap)
            {
                float r=Mathf.Min(h*.38f,w*.22f);Rose(w*.27f,h*.5f,r,c);float tx=w*.52f;Write(tx,h*.5f-52,w-tx-16,30,Say("이 맵에는 길 안내가 없습니다","No directions on this map"),19,c.Ink,TextAnchor.MiddleLeft,false,true);
                Write(tx,h*.5f-18,w-tx-16,24,Say("도시 맵에서 목적지를 찾을 수 있습니다","Places can be found on the town maps"),14,c.Dim);Write(tx,h*.5f+16,w-tx-16,30,TripNow+"  ·  "+TripClock,20,c.Ink,TextAnchor.MiddleLeft,true);return;
            }
            var me=DrawnPlace;var up=MapForward;float metres=MapMetres(Mathf.Abs(DrivingForwardSpeed))*.62f*mapZoom;var right=new Vector2(up.y,-up.x);
            var centre=new Vector2((float)me.X,(float)me.Z)+up*(h*.20f*metres)+(up*mapPan.y-right*mapPan.x)*metres;touchMap=(centre,up,metres,new Vector2(w*.5f,h*.5f));
            PaintTown(0,0,w,h,centre,up,metres,true);UiBox(0,h,w,all-h,c.Back,0);Zone("map",0,0,w,h,TouchMap,false);
            float card=Mathf.Clamp(w*.40f,170,270),y=12;
            if(Guiding)
            {
                UiBox(12,y,card,74,new Color(c.Card.r,c.Card.g,c.Card.b,.96f),12);Next(20,y+7,card-20,60,c);y+=80;
                var arrive=DateTime.Today.AddHours((hour%24+24)%24).AddSeconds(guide.Seconds);UiBox(12,y,card,32,new Color(c.Card.r,c.Card.g,c.Card.b,.96f),10);Write(24,y,card-110,32,arrive.ToString("HH:mm")+Say(" 도착"," arrival"),14,c.Dim);
                Key("stop",12+card-84,y+3,80,26,null,Say("안내 종료","End"),false,c,()=>guide.Stop(),13,8);y+=40;
            }
            else
            {
                Key("find",12,y,card,42,"Search",Say("어디로 갈까요?","Where to?"),false,c,()=>GoApp(CarApp.Search),17,12);y+=50;
                if(h>200){float q=(card-12)/3;int k=0;foreach(string id in new[]{"Fuel","Parking","Store"}){string goal=id;Key("quick"+id,12+k++*(q+6),y,q,32,null,PlayerText("Town."+id),false,c,()=>GoPlace(goal),12,9);}}
            }
            float s=38,right0=w-s-12;Key("in",right0,12,s,s,"Plus",null,false,c,()=>ZoomMap(1));Key("out",right0,12+s+5,s,s,"Minus",null,false,c,()=>ZoomMap(-1));
            if(mapPan!=Vector2.zero||mapZoom!=1)Key("here",right0,12+2*(s+5),s,s,"Here",null,false,c,()=>{mapPan=Vector2.zero;mapZoom=1;});
            if(!Playing(out _,out _,out bool song))return;float mw=Mathf.Clamp(w*.36f,150,250),mx=w-mw-12;UiBox(mx,h-58,mw,46,new Color(c.Card.r,c.Card.g,c.Card.b,TouchLit("now")?1:.94f),11);Song(mx+8,h-52,mw-16,34,c);Zone("now",mx,h-58,mw,46,_=>GoApp(song?CarApp.Music:CarApp.Radio));
        }
        private void TouchMap(Vector2 at)
        {
            if(!CityMap)return;var d=at-touchMap.Middle;var right=new Vector2(touchMap.Up.y,-touchMap.Up.x);var p=touchMap.Centre+(right*d.x-touchMap.Up*d.y)*touchMap.Metres;
            if(GuideTo(OnRoad(new TrafficVector(p.x,p.y))))mapPan=Vector2.zero;
        }

        // ---- Search ----

        private readonly struct Found{public readonly string Id,Name;public readonly TrafficVector At;public readonly double Far;public Found(string id,string name,TrafficVector at,double far){Id=id;Name=name;At=at;Far=far;}}
        private readonly List<Found> foundList=new List<Found>();private string foundFor;private float foundAt=-9;
        private void GoPlace(string id){if(TownGoal(id,out var at))GoFound(new Found(id,PlaceName(id,at),at,0));}
        private void GoFound(Found to)
        {
            if(!GuideTo(to.At))return;findRecent.Remove(to.Id);findRecent.Insert(0,to.Id);if(findRecent.Count>4)findRecent.RemoveAt(4);findKeys="";mapPan=Vector2.zero;GoApp(CarApp.Map);
        }
        // Without a word the nearest of every kind, what was chosen lately first; with one all of them that fit.
        private List<Found> FindPlaces()
        {
            if(foundFor==findKeys&&Time.unscaledTime-foundAt<1.5f)return foundList;foundFor=findKeys;foundAt=Time.unscaledTime;foundList.Clear();if(!CityMap)return foundList;var me=MapPlace;
            foreach(string id in TownIds())
            {
                if(id=="Car")continue;bool kind=findKeys==""||HangulKeys.Found(MenuText.Get("Town."+id,true),findKeys)||HangulKeys.Found(MenuText.Get("Town."+id,false),findKeys);
                if(findKeys==""){if(TownGoal(id,out var at))foundList.Add(new Found(id,PlaceName(id,at),at,(at-me).Length));continue;}
                // By its own name too.
                TownSpots(id,(x,z)=>{var p=new TrafficVector(x,z);var spot=SpotAt(id,p);if(kind||spot!=null&&(HangulKeys.Found(spot.Korean,findKeys)||HangulKeys.Found(spot.English,findKeys)))foundList.Add(new Found(id,PlaceName(id,p),p,(p-me).Length));});
            }
            int Lately(Found f){int at=findKeys==""?findRecent.IndexOf(f.Id):-1;return at<0?99:at;}
            foundList.Sort((a,b)=>{int l=Lately(a).CompareTo(Lately(b));return l!=0?l:a.Far.CompareTo(b.Far);});if(foundList.Count>40)foundList.RemoveRange(40,foundList.Count-40);return foundList;
        }
        private void SearchApp(float w,float h,in Paint5 c)
        {
            if(!CityMap){Write(16,0,w-32,h,Say("이 맵에는 찾을 곳이 없습니다","Nothing to find on this map"),18,c.Dim,TextAnchor.MiddleCenter);return;}
            bool beside=w>h*1.45f;float list=beside?w*.46f:w,keysTall=beside?h-20:Mathf.Min(h*.42f,210),ky=beside?10:h-keysTall-8,listTall=beside?h:ky;
            UiBox(12,10,list-18,38,c.Card,11);WheelGlyph("Search",31,29,19,c.Dim);string typed=HangulKeys.Join(findKeys);bool blink=Time.unscaledTime%1<.55f;
            Write(48,10,list-110,38,typed==""?Say("장소 검색 (초성도 됩니다)","Search places"):typed+(blink?"|":""),typed==""?14:17,typed==""?c.Dim:c.Ink);if(findKeys!="")Key("clear",list-44,14,30,30,"Close",null,false,c,()=>{findKeys="";findFrom=0;});
            var all=FindPlaces();const float row=37;int rows=Mathf.Max(1,(int)((listTall-56)/row));findFrom=Mathf.Clamp(findFrom,0,Mathf.Max(0,all.Count-rows));
            for(int i=0;i<rows&&findFrom+i<all.Count;i++)
            {
                var f=all[findFrom+i];float y=54+i*row,wide=list-18-(all.Count>rows?36:0);string id="place"+i;bool lit=TouchLit(id);UiBox(12,y,wide,row-4,Color.Lerp(c.Card,c.Ink,lit?.14f:0),8);if(lit&&menuPadUsed)UiOutline(12,y,wide,row-4,c.Ink,8,2);
                Write(24,y,wide-92,row-4,f.Name,15,c.Ink);Write(12+wide-84,y,74,row-4,Far(f.Far),14,c.Mark,TextAnchor.MiddleRight,true);Zone(id,12,y,wide,row-4,_=>GoFound(f));
            }
            if(all.Count==0)Write(24,58,list-40,30,Say("찾은 곳이 없습니다","Nothing found"),15,c.Dim);
            if(all.Count>rows){float x=list-38,mid=54+(rows*row-4)*.5f;Key("up",x,54,30,mid-56,"Up",null,false,c,()=>findFrom=Mathf.Max(0,findFrom-rows));Key("down",x,mid+2,30,mid-56,"Down",null,false,c,()=>findFrom+=rows);}
            // The keys.
            float left=beside?list+6:8,room=w-left-10,gap=4,kh=(keysTall-gap*3)/4,kw=(room-gap*9)/10;var rowsOf=findLatin?HangulKeys.LatinRows:HangulKeys.Rows;
            for(int r=0;r<3;r++)
            {
                string line=rowsOf[r];float x=left+(room-line.Length*(kw+gap)+gap)*.5f;
                for(int k=0;k<line.Length;k++){char key=findStrong?findLatin?char.ToUpperInvariant(line[k]):HangulKeys.Shifted(line[k]):line[k];Key("key"+r+"-"+k,x+k*(kw+gap),ky+r*(kh+gap),kw,kh,null,key.ToString(),false,c,()=>{if(findKeys.Length<24)findKeys+=char.ToLowerInvariant(key);findStrong=false;findFrom=0;},Mathf.RoundToInt(Mathf.Clamp(kw*.55f,12,19)),7);}
                if(r!=2)continue;float s=x-gap-left;if(s>20){Key("shift",left,ky+2*(kh+gap),s,kh,"Shift",null,findStrong,c,()=>findStrong=!findStrong,14,7);Key("back",left+room-s,ky+2*(kh+gap),s,kh,"Erase",null,false,c,FindBack,14,7);}
            }
            float by=ky+3*(kh+gap),b=room*.2f;Key("language",left,by,b-gap,kh,null,findLatin?"한글":"ABC",false,c,()=>findLatin=!findLatin,14,7);Key("space",left+b,by,room-b*2-gap,kh,null,Say("띄어쓰기","Space"),false,c,()=>{if(findKeys!=""&&findKeys.Length<24)findKeys+=" ";},14,7);
            Key("go",left+room-b,by,b,kh,null,Say("안내","Go"),true,c,()=>{var some=FindPlaces();if(some.Count>0)GoFound(some[0]);},14,7);
        }

        // ---- Music, radio, television ----

        private void Transport(float cx,float cy,float s,bool playing,bool can,Paint5 c,Action back,Action middle,Action next)
        {
            void Round(string id,float x,float r,string glyph,Action act){bool lit=TouchLit(id);UiBox(x-r,cy-r,r*2,r*2,Color.Lerp(id=="play"?c.Mark:c.Card,c.Ink,Mathf.Max(lit?.14f:0,TouchFlash(id)*.5f)),r);if(lit&&menuPadUsed)UiOutline(x-r-2,cy-r-2,r*2+4,r*2+4,c.Ink,r+2,2);WheelGlyph(glyph,x,cy,r*1.05f,id=="play"?ReadableOn(c.Mark):can?c.Ink:c.Dim);Zone(id,x-r,cy-r,r*2,r*2,_=>act());}
            Round("previous",cx-s*2.5f,s*.82f,"Previous",back);Round("play",cx,s,playing?"Pause":"Play",middle);Round("next",cx+s*2.5f,s*.82f,"Next",next);
        }
        private void MusicApp(float w,float h,in Paint5 c)
        {
            var now=musicOn?Music.Now:null;bool tall=h>w;float art=tall?Mathf.Min(w*.62f,h*.42f):Mathf.Min(h-44,w*.36f),ax=tall?(w-art)*.5f:22,ay=tall?18:(h-art)*.5f,x=tall?20:ax+art+24,cw=w-x-20,y=tall?ay+art+14:Mathf.Max(18,h*.5f-92);
            if(musicArt!=null&&musicOn)Album(ax,ay,art);else{UiBox(ax,ay,art,art,c.Card,14);WheelGlyph("Music",ax+art*.5f,ay+art*.5f,art*.4f,c.Dim);}
            if(!musicOn){Write(x,y,cw,34,Say("음악","Music"),25,c.Ink,TextAnchor.MiddleLeft,false,true);Write(x,y+36,cw,24,Say("이 컴퓨터에서 트는 음악을 조작합니다","Works the music of this computer"),14,c.Dim);Key("musicOn",x,y+76,Mathf.Min(cw,180),44,"Play",Say("음악 켜기","Music on"),true,c,PlayMusic,16,12);return;}
            bool some=now!=null&&now.Title!="";Write(x,y,cw,36,some?now.Title:PlayerText("Music.None"),25,c.Ink,TextAnchor.MiddleLeft,false,true);Write(x,y+36,cw,24,some?now.Artist+(now.Album!=""?"  ·  "+now.Album:""):Say("음악 프로그램이나 브라우저에서 곡을 틀면 여기에 나옵니다","Start a song in a music program or a browser"),15,c.Dim);
            if(some&&now.Length>0){float t=Mathf.Clamp01((float)(now.Now/now.Length));UiBox(x,y+76,cw,5,new Color(c.Dim.r,c.Dim.g,c.Dim.b,.3f),2.5f);UiBox(x,y+76,Mathf.Max(5,cw*t),5,c.Mark,2.5f);UiBox(x+cw*t-6,y+72.5f,12,12,c.Ink,6);Write(x,y+86,80,18,Clock(now.Now),13,c.Dim,TextAnchor.MiddleLeft,true);Write(x+cw-80,y+86,80,18,Clock(now.Length),13,c.Dim,TextAnchor.MiddleRight,true);}
            Transport(x+cw*.5f,y+136,Mathf.Min(28,cw*.12f),now!=null&&now.Playing,some,c,()=>Music.Do(MusicCommand.Back),()=>Music.Do(MusicCommand.Toggle),()=>Music.Do(MusicCommand.Next));
            Key("musicOff",w-84,12,72,28,null,Say("끄기","Off"),false,c,MusicOff,13,9);
        }
        private void PlayMusic(){tvOff();if(radio.On)radio.Press();if(musicOn)return;musicOn=true;musicTold="";Music.Awake=true;var now=Music.Now;if(now!=null&&!now.Playing)Music.Do(MusicCommand.Toggle);}
        private void PlayRadio(int index)
        {
            PrepareRadio();MusicOff();tvOff();if(index>=0&&index!=radio.Index)radio.Turn(index-radio.Index);if(!radio.On)radio.Press();gameSettings.LastStation=radio.Station.Address;MarkMenuDirty();
        }
        private void RadioApp(float w,float h,in Paint5 c)
        {
            PrepareRadio();bool tall=h>w,on=radio.Speaking;float cw=tall?w-24:w*.40f,ch=tall?h*.36f:h-24;UiBox(12,12,cw,ch,c.Card,14);var state=radio.Now;
            Write(26,20,cw-28,22,on?PlayerText("Radio."+state):Say("라디오","Radio"),14,state==RadioStream.Condition.Failed?UiCaution:c.Mark);
            Write(26,Mathf.Min(48,ch*.22f),cw-28,34,radio.Station.Name(RadioKorean),23,c.Ink,TextAnchor.MiddleLeft,false,true);if(radio.Station.Frequency!=""){Write(26,ch*.36f,cw-28,ch*.24f,radio.Station.Frequency,Mathf.RoundToInt(Mathf.Clamp(ch*.17f,22,46)),on?c.Ink:c.Dim,TextAnchor.MiddleLeft,true);}
            Transport(12+cw*.5f,12+ch-Mathf.Min(48,ch*.2f),Mathf.Min(26,cw*.1f),on,true,c,()=>PlayRadio((radio.Index+radio.Stations.Count-1)%radio.Stations.Count),()=>{if(radio.On)radio.Press();else PlayRadio(-1);},()=>PlayRadio((radio.Index+1)%radio.Stations.Count));
            float lx=tall?12:cw+22,ly=tall?ch+22:12,lw=w-lx-12,lh=h-ly-10;int columns=lw>300?2:1,rows=Mathf.Max(1,(int)(lh/44)),most=columns*rows,from=0;
            // The page the station is on.
            if(radio.Stations.Count>most){int pages=(radio.Stations.Count+most-1)/most;findFrom=Mathf.Clamp(findFrom,0,pages-1);from=findFrom*most;}
            float bw=(lw-(columns-1)*6)/columns,bh=(lh-(rows-1)*5)/rows;
            for(int i=0;i<most&&from+i<radio.Stations.Count;i++)
            {
                int which=from+i;var s=radio.Stations[which];float x=lx+i%columns*(bw+6),y=ly+i/columns*(bh+5);string id="station"+i;bool here=which==radio.Index&&on,lit=TouchLit(id);
                UiBox(x,y,bw,bh,Color.Lerp(here?c.Mark:c.Card,c.Ink,Mathf.Max(lit?.13f:0,TouchFlash(id)*.4f)),9);if(lit&&menuPadUsed)UiOutline(x,y,bw,bh,c.Ink,9,2);var ink=here?ReadableOn(c.Mark):c.Ink;
                Write(x+12,y,bw-70,bh,s.Name(RadioKorean),14,ink);Write(x+bw-60,y,50,bh,s.Frequency,14,here?ink:c.Dim,TextAnchor.MiddleRight,true);Zone(id,x,y,bw,bh,_=>PlayRadio(which));
            }
            if(radio.Stations.Count>most)Key("more",12+cw-62,18,50,28,null,(findFrom+1)+" / "+(radio.Stations.Count+most-1)/most,false,c,()=>{int pages=(radio.Stations.Count+most-1)/most;findFrom=(findFrom+1)%pages;},12,8);
        }

        private readonly CarRadio tv=MakeTv();
        private static CarRadio MakeTv(){var made=new CarRadio(address=>new TvStream(address));made.Stations.Clear();made.Stations.AddRange(CarTv.Known);return made;}
        private Texture2D tvLight,tvColour;private RenderTexture tvPicture;private Material tvLook;private int tvNumber=-1;private bool tvWide;private RadioStream.Condition tvBefore;
        private void tvOff(){if(tv.On)tv.Press();}
        private void PlayTv(int index){MusicOff();if(radio.On)radio.Press();if(index!=tv.Index)tv.Turn(index-tv.Index);if(!tv.On)tv.Press();}
        private void WorkTv()
        {
            WishTouch();
            // A song or a station chosen elsewhere takes the loudspeakers.
            if(tv.On&&(radio.On||musicOn))tvOff();
            tv.Step(Time.unscaledDeltaTime,ScreenPower&&spatialSession!=null&&!OnFoot);
            var state=tv.Now;if(state!=tvBefore){tvBefore=state;Debug.Log("VECTOR LAB TV | "+tv.Station.English+" "+state);}
            var stream=tv.Source as TvStream;if(stream==null){if(tvNumber>=0){tvNumber=-1;tvShown=false;}return;}
            stream.Watched=InDriverSeat;if(!InDriverSeat)return;var frame=stream.Picture(out int number);if(frame==null||number==tvNumber)return;tvNumber=number;
            int a=frame.Stride,b=frame.Rows;if(a<=0||b<=0||frame.Data.Length<frame.Bytes)return;
            if(tvLight==null||tvLight.width!=a||tvLight.height!=b)
            {
                DropTv();tvLight=new Texture2D(a,b,TextureFormat.R8,false,true){name="Television",wrapMode=TextureWrapMode.Clamp};tvColour=new Texture2D(a/2,b/2,TextureFormat.RG16,false,true){name="Television colours",wrapMode=TextureWrapMode.Clamp};
                tvPicture=new RenderTexture(Mathf.Min(1280,frame.Width),Mathf.Min(720,frame.Height),0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name="Television",useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear};
            }
            if(tvLook==null){var shader=Resources.Load<Shader>("VectorLabTv");if(shader==null)return;tvLook=new Material(shader);}
            Unity.Collections.NativeArray<byte>.Copy(frame.Data,0,tvLight.GetRawTextureData<byte>(),0,a*b);tvLight.Apply(false);Unity.Collections.NativeArray<byte>.Copy(frame.Data,a*b,tvColour.GetRawTextureData<byte>(),0,a*b/2);tvColour.Apply(false);
            tvLook.SetTexture("_Colour",tvColour);tvLook.SetVector("_Part",new Vector4((frame.Width-1f)/a,(frame.Height-1f)/b,0,0));var old=RenderTexture.active;Graphics.Blit(tvLight,tvPicture,tvLook);RenderTexture.active=old;tvShown=true;
        }
        private bool tvShown;
        private void DropTv(){foreach(var x in new UnityEngine.Object[]{tvLight,tvColour,tvPicture})if(x!=null)Destroy(x);tvLight=tvColour=null;tvPicture=null;tvShown=false;}
        private void ReleaseTv(){tv.Dispose();DropTv();if(tvLook!=null)Destroy(tvLook);tvLook=null;}
        private void TvPicture(float x,float y,float w,float h,in Paint5 c)
        {
            float pw=Mathf.Min(w,h*16/9f),ph=pw*9/16f,px=x+(w-pw)*.5f,py=y+(h-ph)*.5f;UiBox(x,y,w,h,Color.black,0);
            if(tv.Speaking&&tvShown&&tvPicture!=null)GUI.DrawTexture(Scaled(px,py,pw,ph),tvPicture,ScaleMode.StretchToFill,false);
            if(!tv.Speaking||tv.Now!=RadioStream.Condition.Playing||!tvShown)
            {var white=new Color(1,1,1,.92f);if(!tvShown||!tv.Speaking)WheelGlyph("Tv",x+w*.5f,y+h*.5f-20,42,new Color(1,1,1,.5f));Write(x,y+h*.5f+10,w,24,!tv.Speaking?Say("채널을 고르세요","Pick a channel"):tv.Station.Name(RadioKorean)+"  ·  "+PlayerText("Radio."+tv.Now),15,white,TextAnchor.MiddleCenter);}
        }
        private void TvApp(float w,float h,in Paint5 c)
        {
            if(tvWide&&tv.Speaking){TvPicture(0,0,w,h,c);Zone("picture",0,0,w,h,_=>tvWide=false);return;}
            bool tall=h>w;float list=tall?w-24:Mathf.Clamp(w*.27f,120,190),pw=tall?w-24:w-list-34,ph=tall?pw*9/16f:h-24;TvPicture(12,12,pw,ph,c);if(TouchLit("picture")&&menuPadUsed)UiOutline(12,12,pw,ph,c.Ink,3,2);Zone("picture",12,12,pw,ph,_=>{if(tv.Speaking)tvWide=true;});
            float lx=tall?12:w-list-12,ly=tall?ph+22:12,lh=h-ly-10;int n=tv.Stations.Count;float bh=Mathf.Min(46,(lh-n*5)/(n+1));
            for(int i=0;i<n;i++){int which=i;Key("channel"+i,lx,ly+i*(bh+5),list,bh,null,tv.Stations[i].Name(RadioKorean),tv.Speaking&&tv.Index==i,c,()=>PlayTv(which),14,9);}
            if(tv.On)Key("tvOff",lx,ly+n*(bh+5),list,bh,null,Say("TV 끄기","TV off"),false,c,tvOff,14,9);
        }

        // ---- The car ----

        private void CarPage(float w,float h,in Paint5 c)
        {
            bool tall=h>w;int columns=tall?2:4;var keys=new (string Id,string Glyph,string Title,string State,bool On,Action Do)[]
            {
                ("lamps","Lamps",Say("전조등","Headlights"),PlayerText(controls.Lamps==CarControls.Beam.Off?"Off":"On"),controls.Lamps!=CarControls.Beam.Off,SwitchLights),
                ("wipers","Wipers",PlayerText("Key.Wipers"),PlayerText("Wipers."+controls.Wiping),controls.Wiping!=CarControls.Wipers.Off,SwitchWipers),
                ("defrost","Heat",PlayerText("Key.Defroster"),PlayerText("Defroster."+DefrosterNames[DefrosterState]),DefrosterState!=0,SwitchDefroster),
                ("hazard","Hazard",PlayerText("Key.Hazards"),PlayerText(controls.Hazards?"On":"Off"),controls.Hazards,()=>controls.ToggleHazards()),
                ("windows","Windows",PlayerText("Window.4"),PlayerText(controls.Opening>.05?"Wheel.Open":"Wheel.Closed"),controls.Opening>.05,ToggleWindows),
                ("window","Window",PlayerText("Window.0"),PlayerText(controls.Window(0)>.05?"Wheel.Open":"Wheel.Closed"),controls.Window(0)>.05,()=>ToggleWindow(0)),
                ("washer","Washer",PlayerText("Key.Washer"),"",false,SprayGlass),
                ("time","Sun",PlayerText("Key.TimeOfDay"),PlayerText("Time."+TimeOfDay),false,()=>SetTimeOfDay(SpatialDaytime.Next(TimeOfDay))),
            };
            float info=tall?h*.24f:h*.30f;string[] names={PlayerText("Trip.Distance"),PlayerText("Trip.Time"),PlayerText("Trip.Mean"),Say("연료","Fuel")},values={TripNow,TripClock,MeanNow,Mathf.RoundToInt((float)fuel.Share*100)+"%"};
            for(int i=0;i<4;i++){float q=(w-24)/4;Write(12+i*q,8,q-6,info*.4f,names[i],13,c.Dim);Write(12+i*q,8+info*.36f,q-6,info*.5f,values[i],Mathf.RoundToInt(Mathf.Clamp(w*.032f,15,24)),i==3&&fuel.Litres<FuelTank.Low?UiCaution:c.Ink,TextAnchor.MiddleLeft,true);}
            int rows=(keys.Length+columns-1)/columns;float kw=(w-24-(columns-1)*8)/columns,kh=(h-info-18-(rows-1)*8)/rows;
            for(int i=0;i<keys.Length;i++)
            {
                var k=keys[i];float x=12+i%columns*(kw+8),y=info+10+i/columns*(kh+8);bool lit=TouchLit(k.Id);UiBox(x,y,kw,kh,Color.Lerp(k.On?c.Mark:c.Card,c.Ink,Mathf.Max(lit?.13f:0,TouchFlash(k.Id)*.4f)),12);if(lit&&menuPadUsed)UiOutline(x-1,y-1,kw+2,kh+2,c.Ink,13,2);
                var ink=k.On?ReadableOn(c.Mark):c.Ink;var soft=new Color(ink.r,ink.g,ink.b,.68f);bool flat=kh<74;if(flat)WheelGlyph(k.Glyph,x+kh*.45f,y+kh*.5f,kh*.46f,ink);else WheelGlyph(k.Glyph,x+26,y+26,26,ink);
                float tx=flat?x+kh*.86f:x+12;Write(tx,flat?y+kh*.12f:y+kh-48,x+kw-tx-6,22,k.Title,14,ink,TextAnchor.MiddleLeft,false,true);Write(tx,flat?y+kh*.50f:y+kh-28,x+kw-tx-6,20,k.State,12,soft);Zone(k.Id,x,y,kw,kh,_=>k.Do());
            }
        }
    }
}
#endif
