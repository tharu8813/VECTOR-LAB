#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The small map, the large one where a destination is chosen, and the way there.
    public sealed partial class RefinedSkinPreview
    {
        private const float MapWide=200,MapTall=168;
        private static readonly Color MapWay=new Color(.30f,.62f,1),MapRim=new Color(1,1,1,.16f);
        private TownGuide guide;
        private CityLife guideLife;
        private Texture2D townMap,mapArrow;
        private Task<byte[]> townPaint;
        private RenderTexture mapPicture,bigPicture;
        private bool CityMap=>CityActive&&townMap!=null&&cityLife!=null;
        private bool Guiding=>guide!=null&&guide.Active;
        private TrafficVector MapPlace{get{if(OnFoot)return FootMap;var c=DrivingCenter;return new TrafficVector(c.x,c.z);}}
        private Vector2 MapForward{get{var f=OnFoot?footCamera.Forward:DriveForward();return new Vector2(f.x,f.z).normalized;}}

        // ---- Once a frame ----

        // Lays out the other town. What was known about the one before goes with it.
        private void ChooseTown(SpatialCity.Plan plan)
        {
            if(SpatialCity.Current==plan)return;
            // Its picture is painted beside the game and asks the same streets.
            if(townPaint!=null){try{townPaint.Wait();}catch(AggregateException){}townPaint=null;}
            if(townMap!=null)Destroy(townMap);townMap=null;guide?.Stop();guide=null;guideLife=null;guideWish=null;townBins=null;placeNear=placeUsed=null;
            SpatialCity.Use(plan);
        }
        private void UpdateGuide(float dt)
        {
            if(!CityActive||cityLife==null||spatialSession==null)return;
            if(townMap==null)
            {
                if(townPaint==null)townPaint=Task.Run(TownPicture.Paint);
                else if(townPaint.IsCompleted)
                {
                    if(townPaint.IsFaulted){Debug.LogError("VECTOR LAB MAP | "+townPaint.Exception);townPaint=Task.FromResult(new byte[TownPicture.Width*TownPicture.Height*4]);return;}
                    townMap=new Texture2D(TownPicture.Width,TownPicture.Height,TextureFormat.RGBA32,true){name="Town from above",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
                    townMap.LoadRawTextureData(Mips(townPaint.Result,TownPicture.Width,TownPicture.Height,townMap));townMap.Apply(false,true);townPaint=null;
                }
            }
            if(guideLife!=cityLife)
            {
                // A new car or map: the way goes on from where it stands now.
                bool on=Guiding;var goal=guide!=null?guide.Goal:default;guideLife=cityLife;guide=new TownGuide(cityLife.World.Network);if(on)GuideTo(goal);
            }
            if(!Guiding){WorkGuideVoice();return;}
            var v=OnFoot?foot.Velocity:footWorldVelocity();guide.Step(MapPlace,MapHeading,v.Length,OnFoot,dt);
            if(guide.Arrived)Toast(UiIcon.Mark,PlayerText("Guide.There"));WorkGuideVoice();
        }
        private TrafficVector footWorldVelocity(){var v=solver.Momentum()/SprungMass;return new TrafficVector(v.x,v.z);}
        private double MapHeading{get{if(OnFoot)return foot.Heading;var f=DriveForward();return Math.Atan2(f.z,f.x);}}
        // Smaller pictures of the whole, each a quarter of the one before.
        private static byte[] Mips(byte[] full,int w,int h,Texture2D of)
        {
            var all=new List<byte>(full.Length*4/3+64);all.AddRange(full);var last=full;
            for(int m=1;m<of.mipmapCount;m++)
            {
                int a=Math.Max(1,w/2),b=Math.Max(1,h/2);var next=new byte[a*b*4];
                for(int y=0;y<b;y++)for(int x=0;x<a;x++)for(int c=0;c<4;c++)
                {int x1=Math.Min(w-1,x*2+1),y1=Math.Min(h-1,y*2+1),x0=Math.Min(w-1,x*2),y0=Math.Min(h-1,y*2);next[(y*a+x)*4+c]=(byte)((last[(y0*w+x0)*4+c]+last[(y0*w+x1)*4+c]+last[(y1*w+x0)*4+c]+last[(y1*w+x1)*4+c]+2)/4);}
                all.AddRange(next);last=next;w=a;h=b;
            }
            return all.ToArray();
        }
        private void ReleaseMap()
        {
            foreach(var item in new UnityEngine.Object[]{townMap,mapArrow,mapPicture,bigPicture})if(item!=null)Destroy(item);
            townMap=mapArrow=null;mapPicture=bigPicture=null;
        }

        // For pictures: the way to a kind of place as soon as there is a map.
        private string guideWish;
        private void WishGuide(){if(guideWish==null||!CityMap||guide==null)return;if(TownGoal(guideWish,out var at))GuideTo(at);guideWish=null;}

        // ---- Destinations ----

        private bool GuideTo(TrafficVector goal)
        {
            if(guide==null)return false;bool found=guide.Start(goal,MapPlace,MapHeading,OnFoot);
            if(!found)Toast(UiIcon.Mark,PlayerText("Guide.None"));return found;
        }
        private static readonly (string Id,int Goods)[] TownShops={("Store",0),("Cafe",1),("Food",3),("Clothes",5),("Medicine",7),("Books",2),("Flowers",6)};
        // Every place of a kind.
        private void TownSpots(string id,Action<double,double> Try)
        {
            if(id=="Fuel")foreach(var s in SpatialCityStation.Sites)Try(s.Edge-10,s.Middle-9);
            else if(id=="Parking")foreach(var s in SpatialCityParking.Sites)Try(s.Edge-3,s.Middle+s.Way);
            else if(id=="Workshop")foreach(var s in SpatialCityStation.Sites)Try(s.Edge-9,s.Middle+12);
            else if(id=="Car"){if(OnFoot&&footWorld!=null)Try(footWorld.Car.At.X,footWorld.Car.At.Z);}
            else if(id!="Cafe"&&id!="Books"&&Enum.TryParse(id,out SpatialCityVenues.Sort sort)){foreach(var s in SpatialCityVenues.All)if(s.Sort==sort)if(s.Lot)Try(s.Kerb+3,s.OnLot(0,SpatialCityVenues.LaneSide).z);else{var p=s.At(s.HallWide*.5f,-s.Design.Setback-2);Try(p.x,p.z);}}
            else if(id=="Tower"){if(SpatialCityHill.Here){SpatialCityHill.At(SpatialCityHill.Length-2,-1.6,out double hx,out double hz,out _,out _,out _);Try(hx,hz);}}
            else if(id=="Machine")foreach(var p in SpatialCityPlaces.All){if(p.Kind==SpatialCityPlaces.Kind.Vending)Try(p.At.x,p.At.z);}
            else foreach(var shop in TownShops)if(shop.Id==id)foreach(var p in SpatialCityPlaces.All)if(p.Kind==SpatialCityPlaces.Kind.Shop&&p.Goods==shop.Goods)Try(p.At.x,p.At.z);
        }
        private bool TownGoal(string id,out TrafficVector at)
        {
            at=default;var from=MapPlace;double best=double.MaxValue;var found=default(TrafficVector);
            void Try(double x,double z){var p=new TrafficVector(x,z);double d=(p-from).Length;if(d<best){best=d;found=p;}}
            TownSpots(id,Try);
            at=found;return best<double.MaxValue;
        }
        private static List<string> TownIds()
        {
            var ids=new List<string>{"Car","Tower","Fuel","Parking","Workshop"};foreach(var s in TownShops)ids.Add(s.Id);ids.Add("Machine");foreach(var d in SpatialCityVenues.Designs)if(d.Sort!=SpatialCityVenues.Sort.Cafe&&d.Sort!=SpatialCityVenues.Sort.Books)ids.Add(d.Sort.ToString());return ids;
        }
        // For the menu: every kind of place with the way to the nearest one.
        public bool HasTown=>CityActive&&cityLife!=null&&CanResume;
        public IReadOnlyList<(string Id,string Value)> TownGoals
        {
            get
            {
                var list=new List<(string,string)>();if(!HasTown)return list;if(Guiding)list.Add(("Stop",Far(guide.Left)));
                foreach(string id in TownIds())if(TownGoal(id,out var at))list.Add((id,Far((at-MapPlace).Length)));
                return list;
            }
        }
        public void GuideTo(string id)
        {
            if(id=="Stop")guide?.Stop();else if(TownGoal(id,out var at)&&GuideTo(at))Toast(UiIcon.Mark,PlayerText("Town."+id)+"  ·  "+Far(guide.Left));
            Resume();
        }
        private string Far(double metres)
        {
            if(gameSettings.Mph){double yards=metres*1.09361;return yards<800?Math.Max(10,Math.Round(yards/10)*10).ToString("0",CultureInfo.InvariantCulture)+" yd":(metres/1609.344).ToString("0.0",CultureInfo.InvariantCulture)+" mi";}
            return metres<950?Math.Max(10,Math.Round(metres/10)*10).ToString("0",CultureInfo.InvariantCulture)+" m":(metres/1000).ToString("0.0",CultureInfo.InvariantCulture)+" km";
        }

        // ---- Drawing ----

        // The town around a place, that way up; everything outside the picture is cut off by it.
        private void PaintTown(float x,float y,float wide,float tall,Vector2 centre,Vector2 up,float metres,bool names)
        {
            if(mapArrow==null)mapArrow=PaintArrow();
            float px=menuScale/metres;var middle=new Vector2(x+wide*.5f,y+tall*.5f)*menuScale;var right=new Vector2(up.y,-up.x);
            float reach=new Vector2(wide,tall).magnitude*.5f*metres+4;float across=(float)(TownPicture.Width/TownPicture.Metre),high=(float)(TownPicture.Height/TownPicture.Metre);
            Vector2 At(double mx,double mz){var d=new Vector2((float)mx-centre.x,(float)mz-centre.y);return middle+new Vector2(Vector2.Dot(d,right),-Vector2.Dot(d,up))*px;}
            var matrix=GUI.matrix;GUIUtility.RotateAroundPivot(-Mathf.Atan2(up.x,up.y)*Mathf.Rad2Deg,middle);
            GUI.DrawTextureWithTexCoords(new Rect(middle.x-reach*px,middle.y-reach*px,reach*2*px,reach*2*px),townMap,
                new Rect((centre.x-reach-(float)TownPicture.X0)/across,(centre.y-reach-(float)TownPicture.Z0)/high,reach*2/across,reach*2/high));GUI.matrix=matrix;
            if(Guiding)
            {
                for(int pass=0;pass<2;pass++)
                {
                    var last=At(guide.Here.X,guide.Here.Z);
                    for(int i=guide.Segment+1;i<guide.Line.Count;i++)
                    {
                        var p=At(guide.Line[i].X,guide.Line[i].Z);
                        if(Math.Min((p-middle).magnitude,(last-middle).magnitude)<reach*px+400*px)Stroke(last,p,(pass==0?7.5f:4.8f)*menuScale,pass==0?new Color(.03f,.08f,.18f,.9f):MapWay);last=p;
                    }
                }
                Pin(At(guide.Goal.X,guide.Goal.Z),x,y,wide,tall);
            }
            foreach(var s in SpatialCityStation.Sites)
            {
                Sign(At(s.Edge-14,s.Middle),UiIcon.Fuel,UiCaution);if(metres<.75f||names)Sign(At(s.DX+SpatialCityStation.ShopX,s.Middle+12),UiIcon.Engine,UiGood);
            }
            foreach(var s in SpatialCityParking.Sites)Sign(At(s.X1-13,s.Middle),UiIcon.Parking,UiMark);
            void Sign(Vector2 p,UiIcon icon,Color color)
            {
                float a=p.x/menuScale,b=p.y/menuScale;if(a<x-8||b<y-8||a>x+wide+8||b>y+tall+8)return;UiBox(a-9,b-9,18,18,new Color(.05f,.06f,.08f,.92f),9);UiPicture(icon,a-6.5f,b-6.5f,13,color);
            }
            // The car, when its driver is out, and the player on top of all.
            if(OnFoot&&footWorld!=null){var c=footWorld.Car;Arrow(At(c.At.X,c.At.Z),new Vector2((float)Math.Cos(c.Heading),(float)Math.Sin(c.Heading)),13,UiMark);}
            var me=MapPlace;double h=MapHeading;Arrow(At(me.X,me.Z),new Vector2((float)Math.Cos(h),(float)Math.Sin(h)),19,Color.white);
            void Arrow(Vector2 p,Vector2 way,float size,Color color)
            {
                float turned=Mathf.Atan2(Vector2.Dot(way,right),Vector2.Dot(way,up))*Mathf.Rad2Deg;var old=GUI.matrix;var ink=GUI.color;GUIUtility.RotateAroundPivot(turned,p);float s=size*menuScale;
                GUI.color=new Color(.03f,.05f,.09f,.9f);GUI.DrawTexture(new Rect(p.x-s*.62f,p.y-s*.62f,s*1.24f,s*1.24f),mapArrow);GUI.color=color;GUI.DrawTexture(new Rect(p.x-s*.5f,p.y-s*.5f,s,s),mapArrow);GUI.color=ink;GUI.matrix=old;
            }
        }
        // Outside the picture it stays at the edge.
        private void Pin(Vector2 p,float x,float y,float wide,float tall)
        {
            float a=Mathf.Clamp(p.x/menuScale,x+9,x+wide-9),b=Mathf.Clamp(p.y/menuScale,y+9,y+tall-9);
            UiBox(a-8,b-8,16,16,new Color(.03f,.08f,.18f,.95f),8);UiBox(a-6,b-6,12,12,UiSerious,6);UiBox(a-2.5f,b-2.5f,5,5,Color.white,2.5f);
        }
        private static void Stroke(Vector2 a,Vector2 b,float thick,Color color)
        {
            var d=b-a;float l=d.magnitude;if(l<.01f)return;var old=GUI.matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
            UiRound(new Rect(a.x-thick*.5f,a.y-thick*.5f,l+thick,thick),color,thick*.5f);GUI.matrix=old;
        }
        private static Texture2D PaintArrow()
        {
            const int n=64;var t=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Arrow",wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                // A pointed shape with a notch behind, its tip up.
                float u=Math.Abs((x+.5f)/n*2-1),v=(y+.5f)/n,side=(.97f-v)*.80f-u,foot=v-(.06f+.24f*(1-Math.Min(1,u/.7f)));t.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(Math.Min(side*.7f,foot)*n*.5f+.5f)));
            }
            t.Apply(true,true);return t;
        }
        // Bent arrows, drawn from strokes; x and y are the upper left corner.
        private void DrawTurn(TownGuide.Turn turn,float x,float y,float size,Color color)
        {
            Vector2 P(float a,float b)=>new Vector2(x+a*size,y+b*size)*menuScale;float t=size*.13f*menuScale;
            void Head(Vector2 tip,Vector2 way){var back=tip-way*size*.27f*menuScale;var side=new Vector2(-way.y,way.x)*size*.23f*menuScale;Stroke(tip,back+side,t,color);Stroke(tip,back-side,t,color);}
            switch(turn)
            {
                case TownGuide.Turn.Left:Stroke(P(.66f,.92f),P(.66f,.36f),t,color);Stroke(P(.66f,.36f),P(.12f,.36f),t,color);Head(P(.12f,.36f),Vector2.left);break;
                case TownGuide.Turn.Right:Stroke(P(.34f,.92f),P(.34f,.36f),t,color);Stroke(P(.34f,.36f),P(.88f,.36f),t,color);Head(P(.88f,.36f),Vector2.right);break;
                case TownGuide.Turn.Around:Stroke(P(.76f,.92f),P(.76f,.2f),t,color);Stroke(P(.76f,.2f),P(.3f,.2f),t,color);Stroke(P(.3f,.2f),P(.3f,.78f),t,color);Head(P(.3f,.78f),Vector2.up);break;
                case TownGuide.Turn.Arrive:UiBox(x+size*.2f,y+size*.2f,size*.6f,size*.6f,color,size*.3f);UiBox(x+size*.38f,y+size*.38f,size*.24f,size*.24f,UiInk,size*.12f);break;
                default:Stroke(P(.5f,.92f),P(.5f,.1f),t,color);Head(P(.5f,.1f),Vector2.down);break;
            }
        }
        // Turning towards where the way goes; that far at a glance for the speed.
        private float MapMetres(float speed)=>Mathf.Lerp(.62f,1.15f,Mathf.Clamp01(speed/22));
        private bool DrawSmallMap(float h)
        {
            if(!CityMap)return false;const float x=28;float y=h-28-MapTall;
            mapPicture=Sized(mapPicture,"Small map",MapWide,MapTall);
            var me=MapPlace;var up=MapForward;float metres=MapMetres(OnFoot?0:Mathf.Abs(DrivingForwardSpeed));var centre=new Vector2((float)me.X,(float)me.Z)+up*(MapTall*.2f*metres);
            Onto(mapPicture,()=>PaintTown(0,0,MapWide,MapTall,centre,up,metres,false));
            GUI.DrawTexture(Scaled(x,y,MapWide,MapTall),mapPicture,ScaleMode.StretchToFill,false,0,new Color(1,1,1,uiAlpha),0,3*menuScale);UiOutline(x,y,MapWide,MapTall,MapRim,12,1.5f);
            // North on the rim.
            var n=new Vector2(up.x==0&&up.y==0?0:-up.x,up.y);float k=Mathf.Min((MapWide*.5f-12)/Mathf.Max(.01f,Mathf.Abs(n.x)),(MapTall*.5f-12)/Mathf.Max(.01f,Mathf.Abs(n.y)));
            float nx=x+MapWide*.5f+n.x*k,ny=y+MapTall*.5f-n.y*k;UiBox(nx-9,ny-9,18,18,new Color(.05f,.06f,.08f,.85f),9);UiLabel(Scaled(nx-9,ny-9,18,17),"N",unitStyle,UiText);
            if(Guiding)DrawNextTurn(x,y-66,MapWide,58);return true;
        }
        private void DrawNextTurn(float x,float y,float wide,float tall)
        {
            bool soon=guide.NextIn<Math.Max(45,Math.Abs(DrivingForwardSpeed)*5)&&!OnFoot;UiBox(x,y,wide,tall,soon?new Color(.10f,.30f,.62f,.95f):UiPanel,12);
            DrawTurn(guide.Next,x+10,y+9,tall-18,UiText);UiLabel(Scaled(x+tall,y+4,wide-tall-8,28),Far(guide.NextIn),menuCard,UiText);
            UiLabel(Scaled(x+tall,y+31,wide-tall-8,20),Far(guide.Left)+"  ·  "+Minutes(guide.Seconds),unitLeft,soon?UiText:UiMuted);
        }
        private GUIStyle unitLeftStyle;private float unitLeftSize;
        private GUIStyle unitLeft{get{if(unitLeftStyle==null||unitLeftSize!=menuScale){unitLeftSize=menuScale;unitLeftStyle=new GUIStyle(menuLabel){fontSize=Mathf.Max(8,Mathf.RoundToInt(13*menuScale))};}return unitLeftStyle;}}
        private string Minutes(double seconds)=>Math.Max(1,(int)Math.Ceiling((OnFoot?guide.Left/FootPlayer.Walk:seconds)/60)).ToString(CultureInfo.InvariantCulture)+" "+PlayerText("Minutes");

        // ---- The large map, a page of the menu ----

        private Vector2 bigCentre,bigGrab;
        private float bigMetres=1.1f;
        private bool bigReady,bigHeld,bigMoved;
        private void OpenTownMap()
        {
            if(!HasTown)return;
            // In the car the map is on the car's own screen; the large page is for somebody on foot.
            if(TouchCan)OpenTouch(CarApp.Map);else OpenMenu(MenuPage.Town);
        }
        private void DrawTownPage(float w,float h)
        {
            bool two=menu.Rows.Count>12;int half=two?(menu.Rows.Count+1)/2:99;float column=two?236:330,list=two?column*2+8:column,top=96,pitch=two?Mathf.Min(43,(h-top-60)/half):43,cell=pitch-5;float x=MenuLeft+list+30,wide=w-x-MenuLeft,tall=h-top-70;
            if(!bigReady){bigReady=true;var me=MapPlace;bigCentre=new Vector2((float)me.X,(float)me.Z);bigMetres=1.1f;}
            if(Painting)
            {
                Dim(.93f);UiLabel(Scaled(MenuLeft,30,500,44),menu.Text("Town"),menuHeading,UiText);
                UiLabel(Scaled(x,34,wide,40),menu.Text("TownHint"),menuLabel,UiMuted);
            }
            float y=top;
            for(int i=0;i<menu.Rows.Count;i++)
            {
                if(i==half)y=top;float left=i<half?MenuLeft:MenuLeft+column+8;var row=menu.Rows[i];bool focus=i==menu.Focus;if(RowMouse(i,Scaled(left,y,column,cell),default,default))return;
                if(Painting)
                {
                    float a=Entered(i%Mathf.Max(1,half)),lit=motion.To("lit",i,focus?1:0,18,0);UiGlow(left,y,column,cell,new Color(1,1,1,.11f*lit*a));UiBox(left,y+cell*.5f*(1-lit),3,cell*lit,new Color(UiMark.r,UiMark.g,UiMark.b,a),0);Line(left,y+cell+2,column,a);
                    UiLabel(Scaled(left+12,y,column-90,cell-1),row.Label,menuLabel,new Color(UiText.r,UiText.g,UiText.b,a*Mathf.Lerp(.78f,1,lit)));
                    if(row.Value!="")UiLabel(Scaled(left+column-80,y,76,cell-1),row.Value,menuRight,new Color(UiMuted.r,UiMuted.g,UiMuted.b,a));
                }
                y+=pitch;
            }
            var area=Scaled(x,top,wide,tall);BigMouse(area);
            if(!Painting)return;
            if(CityMap)
            {
                bigPicture=Sized(bigPicture,"Large map",wide,tall);var up=Vector2.up;Onto(bigPicture,()=>PaintTown(0,0,wide,tall,bigCentre,up,bigMetres,true));
                GUI.DrawTexture(area,bigPicture,ScaleMode.StretchToFill,false,0,new Color(1,1,1,uiAlpha),0,3*menuScale);
            }
            UiOutline(x,top,wide,tall,MapRim,14,1.5f);DrawMenuKeys(h,false);
        }
        // Drag to move, wheel to come nearer, a click to go there.
        private void BigMouse(Rect area)
        {
            var e=Event.current;if(menuCheck||menu.Capture!=GameMenu.CaptureKind.None)return;float unit=bigMetres/menuScale;
            Vector2 There(Vector2 p)=>bigCentre+new Vector2(p.x-area.center.x,area.center.y-p.y)*unit;
            if(e.type==EventType.ScrollWheel&&area.Contains(e.mousePosition))
            {
                var fix=There(e.mousePosition);bigMetres=Mathf.Clamp(bigMetres*Mathf.Pow(1.12f,Mathf.Clamp(e.delta.y,-3,3)),.35f,2.6f);unit=bigMetres/menuScale;bigCentre+=fix-There(e.mousePosition);e.Use();
            }
            else if(e.type==EventType.MouseDown&&e.button==0&&area.Contains(e.mousePosition)){bigHeld=true;bigMoved=false;bigGrab=e.mousePosition;e.Use();}
            else if(bigHeld&&e.type==EventType.MouseDrag)
            {
                if((e.mousePosition-bigGrab).sqrMagnitude>36||bigMoved){bigMoved=true;var d=(e.mousePosition-bigGrab)*unit;bigCentre+=new Vector2(-d.x,d.y);bigGrab=e.mousePosition;}e.Use();
            }
            else if(bigHeld&&e.rawType==EventType.MouseUp)
            {
                bigHeld=false;if(bigMoved||!area.Contains(e.mousePosition))return;var p=There(e.mousePosition);e.Use();
                if(GuideTo(OnRoad(new TrafficVector(p.x,p.y)))){Toast(UiIcon.Mark,PlayerText("Guide.Start")+"  ·  "+Far(guide.Left));menu.Refresh();}
            }
            bigCentre=new Vector2(Mathf.Clamp(bigCentre.x,(float)SpatialCity.EdgeMinX,(float)SpatialCity.EdgeMaxX),Mathf.Clamp(bigCentre.y,(float)SpatialCity.EdgeMinZ,(float)SpatialCity.EdgeMaxZ));
        }
        // A place somewhere inside a block becomes the street beside it.
        private TrafficVector OnRoad(TrafficVector p)
        {
            double best=double.MaxValue;var found=p;foreach(var l in cityLife.World.Network.Lanes){if(l.IsConnector)continue;var q=l.PointAt(l.Project(p,out _));double d=(q-p).Length;if(d<best){best=d;found=q;}}
            return best<9?p:found;
        }
    }
}
#endif
