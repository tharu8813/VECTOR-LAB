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
        private const float MapWide=236,MapTall=196;
        private static readonly Color MapWay=new Color(.30f,.62f,1),MapRim=new Color(1,1,1,.16f),MapLand=new Color(34/255f,46/255f,42/255f);
        private TownGuide guide;
        private CityLife guideLife;
        private Texture2D townMap,mapArrow;
        private Task<byte[]> townPaint;
        private RenderTexture mapPicture;
        private bool CityMap=>CityActive&&townMap!=null&&cityLife!=null;
        private bool Guiding=>guide!=null&&guide.Active;
        private TrafficVector MapPlace{get{if(OnFoot)return FootMap;var c=DrivingCenter;return new TrafficVector(c.x,c.z);}}
        // Where they are in the picture that is just drawn, between two steps of the drive: only for drawing. The steps come 120 times
        // a second whatever the picture does, and a map drawn by them jerks against the street around it.
        private bool Between=>spatialPoseInterpolated&&running;
        private TrafficVector DrawnPlace
        {
            get
            {
                if(!Between)return MapPlace;if(!OnFoot){var c=spatialSnapshots.Center(spatialRenderAlpha);return new TrafficVector(c.x,c.z);}
                if(Riding||BusAboard||RidingCar||boardWay!=0)return FootMap;return foot.Before+(foot.Position-foot.Before)*spatialRenderAlpha;
            }
        }
        private Vector3 DrawnForward=>Between?spatialSnapshots.Heading(spatialRenderAlpha):DriveForward();
        private double DrawnHeading
        {
            get
            {
                if(!Between)return MapHeading;if(!OnFoot){var f=DrawnForward;return Math.Atan2(f.z,f.x);}
                if(Riding||BusAboard||RidingCar||boardWay!=0)return HeadingMap;return foot.HeadingBefore+Math.IEEERemainder(foot.Heading-foot.HeadingBefore,2*Math.PI)*spatialRenderAlpha;
            }
        }
        private Vector2 MapForward{get{var f=OnFoot?footCamera.Forward:DrawnForward;if((Riding||BusAboard)&&carrier!=null)f=carrier.localRotation*f;return new Vector2(f.x,f.z).normalized;}}

        // ---- Once a frame ----

        // Lays out the other town. What was known about the one before goes with it.
        private void ChooseTown(SpatialCity.Plan plan)
        {
            if(SpatialCity.Current==plan)return;
            // Its picture is painted beside the game and asks the same streets.
            if(townPaint!=null){try{townPaint.Wait();}catch(AggregateException){}townPaint=null;}
            if(townMap!=null)Destroy(townMap);townMap=null;guide?.Stop();guide=null;guideLife=null;guideWish=null;townBins=null;placeNear=placeUsed=null;
            ForgetWorldMap();SpatialCity.Use(plan);
        }
        private void UpdateGuide(float dt)
        {
            if(!CityActive||cityLife==null||spatialSession==null)return;
            if(townMap==null)
            {
                if(townPaint==null)townPaint=Task.Run(()=>{var clock=System.Diagnostics.Stopwatch.StartNew();int w=TownPicture.Width,h=TownPicture.Height;var p=Mips(TownPicture.Paint(),w,h);Debug.Log("VECTOR LAB MAP | painted in "+clock.ElapsedMilliseconds+" ms");return p;});
                else if(townPaint.IsCompleted)
                {
                    if(townPaint.IsFaulted){Debug.LogError("VECTOR LAB MAP | "+townPaint.Exception);townPaint=Task.FromResult(Mips(new byte[TownPicture.Width*TownPicture.Height*4],TownPicture.Width,TownPicture.Height));return;}
                    townMap=new Texture2D(TownPicture.Width,TownPicture.Height,TextureFormat.RGBA32,true){name="Town from above",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
                    townMap.LoadRawTextureData(townPaint.Result);townMap.Apply(false,true);townPaint=null;
                }
            }
            ReadyWorldMap();if(guideLife!=cityLife)
            {
                // A new car or map: the way goes on from where it stands now.
                bool on=Guiding;var goal=guide!=null?guide.Goal:default;guideLife=cityLife;guide=new TownGuide(cityLife.World.Network){Ways=new FootWays(cityLife){MetroTime=()=>MetroNow},Transit=GuideTransit};if(on)GuideTo(goal);
            }
            // Nobody is led through the streets while under them.
            if(guide!=null)guide.Carried=BusAboard?FootWays.Kind.Bus:OnFoot&&Below?FootWays.Kind.Metro:FootWays.Kind.Walk;
            if(!Guiding||MapBelow&&!(OnFoot&&guide.Legs.Count>0)){WorkGuideVoice();return;}
            var v=OnFoot?foot.Velocity:footWorldVelocity();guide.Step(MapPlace,MapHeading,v.Length,OnFoot&&!RidingCar,dt);
            if(guide.Arrived)Toast(UiIcon.Mark,PlayerText("Guide.There"));WorkGuideVoice();
        }
        private TrafficVector footWorldVelocity(){var v=solver.Momentum()/SprungMass;return new TrafficVector(v.x,v.z);}
        private double MapHeading{get{if(OnFoot)return HeadingMap;var f=DriveForward();return Math.Atan2(f.z,f.x);}}
        // Smaller pictures of the whole, each a quarter of the one before.
        private static byte[] Mips(byte[] full,int w,int h)
        {
            var all=new List<byte>(full.Length*4/3+64);all.AddRange(full);var last=full;
            while(w>1||h>1)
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
            foreach(var item in new UnityEngine.Object[]{townMap,mapArrow,mapPicture,movePicture})if(item!=null)Destroy(item);ForgetWorldMap();
            townMap=mapArrow=null;mapPicture=movePicture=null;
        }

        // For pictures: the way to a kind of place as soon as there is a map.
        private string guideWish;
        private void WishGuide(){if(guideWish==null||!CityMap||guide==null)return;if(TownGoal(guideWish,out var at))GuideTo(at);guideWish=null;}

        // ---- Destinations ----

        private bool GuideTo(TrafficVector goal)
        {
            if(guide==null)return false;guide.Transit=GuideTransit;bool found=guide.Start(goal,MapPlace,MapHeading,OnFoot&&!RidingCar);
            if(!found)Toast(UiIcon.Mark,PlayerText("Guide.None"));return found;
        }

        // ---- On foot: walking all the way, or with the bus and the underground ----

        private const string TransitKey="VectorLab.GuideTransit";
        private bool? guideTransit;
        private bool GuideTransit{get{guideTransit??=!menuCheck&&PlayerPrefs.GetInt(TransitKey,0)==1;return guideTransit.Value;}}
        private static readonly Color WayWalk=new Color(.72f,.75f,.79f),WayMetro=new Color(.20f,.76f,.40f),WayBus=new Color(.24f,.54f,1);
        // Grey on foot, green under the ground, blue in the bus. By car as before.
        private Color GuideColour(FootWays.Kind kind)=>!OnFoot||RidingCar?MapWay:kind==FootWays.Kind.Metro?WayMetro:kind==FootWays.Kind.Bus?WayBus:WayWalk;
        private double GuideLeft=>guide.Left;
        private string GuideKindName=>GuideTransit?Say("대중교통","Transit"):Say("도보","Walk");
        private void SwitchGuide()
        {
            guideTransit=!GuideTransit;if(!menuCheck)PlayerPrefs.SetInt(TransitKey,guideTransit.Value?1:0);if(guide==null)return;guide.Transit=guideTransit.Value;string more="";
            if(Guiding&&OnFoot&&guide.Carried==FootWays.Kind.Walk&&GuideTo(guide.Goal))more="  ·  "+Far(guide.Left)+"  ·  "+Minutes(guide.Seconds)+(GuideTransit&&!guide.Legs.Exists(l=>l.Kind!=FootWays.Kind.Walk)?Say("  ·  걷는 편이 빠릅니다","  ·  walking is quicker"):"");
            Toast(UiIcon.Mark,Say("길 안내: ","Directions: ")+GuideKindName+more);
        }
        private string BusStopName(BusStops.Stop s)=>s.Name(PlayerKorean);
        // What to do next, in words: which line, where it is taken and how far it goes.
        private string LegText(FootWays.Leg l,bool aboard)
        {
            if(l.Kind==FootWays.Kind.Bus)
            {
                var line=BusStops.Lines[l.Line];if(aboard)return BusStopName(line.Stops[l.Off])+Say("에서 내리기"," · get off");double due=cityLife.Due(line,l.Board,out _);
                return line.Number+Say("번 버스 · "," bus · ")+(due<0?Say("지금 정차 중","here now"):double.IsInfinity(due)||due>1e8?Say("곧 옴","soon"):due<50?Say("곧 도착","arriving"):Say("약 ","about ")+Math.Ceiling(due/60)+Say("분 뒤"," min"));
            }
            string name=MetroLine.Name(l.Track.Calls[aboard?l.Off:l.Board].Station,PlayerKorean);if(PlayerKorean&&!name.EndsWith("역",StringComparison.Ordinal))name+="역";return name+(aboard?Say("에서 내리기"," · get off"):Say("에서 "+MetroLine.Title(l.Track.Line,true)+" "+MetroLine.Way(l.Track.Line,l.Track.Way,true)+" 타기"," · "+MetroLine.Title(l.Track.Line,false)+", "+MetroLine.Way(l.Track.Line,l.Track.Way,false)));
        }
        private void DrawFootTurn(float x,float y,float wide,float tall)
        {
            var leg=guide.Leg;var kind=leg?.Kind??FootWays.Kind.Walk;var c=GuideColour(kind);UiBox(x,y,wide,tall,UiPanel,12);UiBox(x,y+9,4,tall-18,c,2);
            DrawTurn(guide.Next,x+12,y+10,tall-20,UiText);string big=Far(guide.NextIn),small=GuideKindName+"  ·  "+Far(guide.Left)+"  ·  "+Minutes(guide.Seconds);
            if(kind!=FootWays.Kind.Walk){bool aboard=guide.Carried!=FootWays.Kind.Walk&&guide.Next==TownGuide.Turn.Alight;big=LegText(leg,aboard);}
            else if(guide.Next==TownGuide.Turn.Bus||guide.Next==TownGuide.Turn.Metro){int i=guide.Legs.IndexOf(leg);if(i>=0&&i+1<guide.Legs.Count){c=GuideColour(guide.Legs[i+1].Kind);small=LegText(guide.Legs[i+1],false)+"  ·  "+Minutes(guide.Seconds);}}
            var style=menuCard.CalcSize(new GUIContent(big)).x>(wide-tall-8)*menuScale?menuLabel:menuCard;UiLabel(Scaled(x+tall,y+4,wide-tall-8,28),Fit(big,style,wide-tall-8),style,UiText);UiLabel(Scaled(x+tall,y+31,wide-tall-8,20),Fit(small,unitLeft,wide-tall-8),unitLeft,c==WayWalk?UiMuted:c);
        }
        // The front of a bus or a train, with an arrow down for getting off.
        private void DrawVehicle(TownGuide.Turn turn,float x,float y,float size,Color color)
        {
            void L(float a,float b,float c,float d,float t=.08f)=>Stroke(new Vector2(x+a*size,y+b*size)*menuScale,new Vector2(x+c*size,y+d*size)*menuScale,t*size*menuScale,color);
            if(turn==TownGuide.Turn.Alight){L(.18f,.14f,.18f,.86f);L(.18f,.14f,.52f,.14f);L(.18f,.86f,.52f,.86f);L(.42f,.5f,.88f,.5f);L(.88f,.5f,.70f,.32f);L(.88f,.5f,.70f,.68f);return;}
            UiBox(x+size*.16f,y+size*.08f,size*.68f,size*.68f,color,size*.14f);UiBox(x+size*.25f,y+size*.19f,size*.50f,size*.25f,UiInk,size*.05f);foreach(float a in new[]{.25f,.64f})UiBox(x+size*a,y+size*.54f,size*.11f,size*.11f,UiInk,size*.055f);
            if(turn==TownGuide.Turn.Bus){UiBox(x+size*.22f,y+size*.76f,size*.14f,size*.14f,color,size*.03f);UiBox(x+size*.64f,y+size*.76f,size*.14f,size*.14f,color,size*.03f);}else{L(.30f,.80f,.18f,.94f,.07f);L(.70f,.80f,.82f,.94f,.07f);}
        }
        // The stops, and the buses where they are now.
        private void PaintBuses(Func<double,double,Vector2> at,float x,float y,float wide,float tall,float metres)
        {
            if(cityLife==null||metres>2.4f)return;bool In(Vector2 p)=>p.x>x-10&&p.y>y-10&&p.x<x+wide+10&&p.y<y+tall+10;
            foreach(var s in BusStops.All){var p=at(s.Kerb.X,s.Kerb.Z)/menuScale;if(!In(p))continue;UiBox(p.x-6,p.y-6,12,12,new Color(.03f,.08f,.18f,.9f),4);UiBox(p.x-4.6f,p.y-4.6f,9.2f,9.2f,WayBus,3);UiBox(p.x-2.6f,p.y-2.4f,5.2f,2.6f,Color.white,1);}
            foreach(var r in cityLife.BusRuns)
            {
                CityLife.Pose(r.Car,Between?spatialRenderAlpha:1,out var v,out _,out _);var p=at(v.X,v.Z)/menuScale;if(!In(p))continue;UiBox(p.x-14,p.y-8,28,16,new Color(.02f,.03f,.05f,.9f),5);UiBox(p.x-13,p.y-7,26,14,BusColour(r.Line.Id),4);UiLabel(Scaled(p.x-13,p.y-8,26,15),r.Line.Number,unitStyle,Color.white);
            }
        }
        private static readonly Color[] busColours={new Color(.16f,.38f,.80f),new Color(.16f,.56f,.30f),new Color(.86f,.60f,.10f),new Color(.80f,.20f,.24f),new Color(.16f,.56f,.30f),new Color(.86f,.60f,.10f)};
        private static Color BusColour(int line)=>busColours[line%busColours.Length];
        private static readonly (string Id,int Goods)[] TownShops={("Store",0),("Cafe",1),("Food",3),("Clothes",5),("Medicine",7),("Books",2),("Flowers",6)};
        // Every place of a kind.
        private void TownSpots(string id,Action<double,double> Try)
        {
            if(id=="Car")
            {
                if(OnFoot&&footWorld!=null)Try(OwnAt.X,OwnAt.Z);
                return;
            }
            // Search the same entrances as the map, including both storefronts and standalone venues.
            foreach(var spot in Spots())if(spot.Id==id)Try(spot.Goal.X,spot.Goal.Z);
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
            var ids=new List<string>{"Car","Tower","Terminal","CityHall","Square","Palace","Airport","Circuit","Proving","Village","TaxiStand","Fuel","Parking","Workshop"};foreach(var s in TownShops)ids.Add(s.Id);ids.Add("Machine");foreach(var d in SpatialCityVenues.Designs)if(d.Sort!=SpatialCityVenues.Sort.Cafe&&d.Sort!=SpatialCityVenues.Sort.Books)ids.Add(d.Sort.ToString());return ids;
        }
        // For the menu: every kind of place with the way to the nearest one.
        public bool HasTown=>CityActive&&cityLife!=null&&CanResume;
        public IReadOnlyList<(string Id,string Name,string Value)> TownGoals
        {
            get
            {
                var list=new List<(string,string,string)>();if(!HasTown)return list;if(Guiding)list.Add(("Stop",null,Far(guide.Left)));
                foreach(string id in TownIds())if(TownGoal(id,out var at))list.Add((id,PlaceName(id,at),Far((at-MapPlace).Length)));
                return list;
            }
        }
        public void GuideTo(string id)
        {
            if(id=="Stop")guide?.Stop();else if(TownGoal(id,out var at)&&GuideTo(at))Toast(UiIcon.Mark,PlaceName(id,at)+"  ·  "+Far(guide.Left));
            // From the large map one sees the way first.
            if(id!="Stop"&&Guiding&&BigOpenNow){ShowBig(guide.Goal);return;}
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
            if(mapArrow==null)mapArrow=PaintArrow();bool stands=uiGlides;uiGlides=true;try{PaintTownNow(x,y,wide,tall,centre,up,metres,names);}finally{uiGlides=stands;}
        }
        private void PaintTownNow(float x,float y,float wide,float tall,Vector2 centre,Vector2 up,float metres,bool names)
        {
            float px=menuScale/metres;var middle=new Vector2(x+wide*.5f,y+tall*.5f)*menuScale;var right=new Vector2(up.y,-up.x);
            float reach=new Vector2(wide,tall).magnitude*.5f*metres+4;
            Vector2 At(double mx,double mz){var d=new Vector2((float)mx-centre.x,(float)mz-centre.y);return middle+new Vector2(Vector2.Dot(d,right),-Vector2.Dot(d,up))*px;}
            // Beyond the picture there is only open country.
            if(!BigOpenNow)HudFill(new Rect(x*menuScale,y*menuScale,wide*menuScale,tall*menuScale),new Color(MapLand.r,MapLand.g,MapLand.b,uiAlpha));

            var matrix=GUI.matrix;GUIUtility.RotateAroundPivot(-Mathf.Atan2(up.x,up.y)*Mathf.Rad2Deg,middle);
            // The sea in the west goes on beyond the picture.
            if(worldMap!=null)foreach(bool north in new[]{true,false})
            {
                float coast=(float)OuterLand.ShoreX(north?OuterLand.North:OuterLand.South),west=centre.x-reach,east=Mathf.Min(centre.x+reach,coast),low=north?Mathf.Max(0,centre.y-reach):centre.y-reach,high=north?centre.y+reach:Mathf.Min(0,centre.y+reach);if(east<=west||high<=low)continue;
                HudFill(new Rect(middle.x+(west-centre.x)*px,middle.y-(high-centre.y)*px,(east-west)*px,(high-low)*px),new Color(24/255f,44/255f,66/255f,BigOpenNow?1:uiAlpha));
            }
            // The land around first, the finer picture of the streets over it.
            if(worldMap!=null)LayPicture(worldMap,OuterPicture.X0,OuterPicture.Z0,OuterPicture.Metre,middle,centre,reach,px);LayPicture(townMap,TownPicture.X0,TownPicture.Z0,TownPicture.Metre,middle,centre,reach,px);GUI.matrix=matrix;PaintOuterRoads(At,centre,reach,px);
            // Under the ground the streets are only a hint of where one is.
            float deep=BigOpenNow?bigDeep:mapDeep;if(deep>0){var earth=DeepEarth;earth.a=.88f*deep*uiAlpha;HudFill(new Rect(x*menuScale,y*menuScale,wide*menuScale,tall*menuScale),earth);PaintBelow(At,middle,reach,px,metres,deep,BigOpenNow);}
            if(Guiding&&(deep<.5f||guide.Legs.Count>0))
            {
                for(int pass=0;pass<2;pass++)
                {
                    var last=At(guide.Here.X,guide.Here.Z);
                    for(int i=guide.Segment+1;i<guide.Line.Count;i++)
                    {
                        var p=At(guide.Line[i].X,guide.Line[i].Z);
                        // Under the ground only what lies there.
                        var kind=guide.KindAt(i-1);if((deep<.5f||kind==FootWays.Kind.Metro)&&Math.Min((p-middle).magnitude,(last-middle).magnitude)<reach*px+400*px)Stroke(last,p,(pass==0?7.5f:4.8f)*menuScale,pass==0?new Color(.03f,.08f,.18f,.9f):GuideColour(kind));last=p;
                    }
                }
            }
            if(deep<.5f)PaintBuses(At,x,y,wide,tall,metres);PaintSpots(At,x,y,wide,tall,metres,names&&BigOpenNow,deep>=.5f);if(Guiding)foreach(var l in guide.Legs)if(l.Kind!=FootWays.Kind.Walk&&l.Last>guide.Segment){Change(l.First,l.Kind);Change(l.Last,l.Kind);}
            // Where one gets on and off.
            void Change(int point,FootWays.Kind kind){var p=At(guide.Line[point].X,guide.Line[point].Z)/menuScale;if(p.x<x||p.y<y||p.x>x+wide||p.y>y+tall)return;UiBox(p.x-6.5f,p.y-6.5f,13,13,GuideColour(kind),6.5f);UiBox(p.x-3.4f,p.y-3.4f,6.8f,6.8f,Color.white,3.4f);}
            if(Guiding)Pin(At(guide.Goal.X,guide.Goal.Z),x,y,wide,tall);
            // The car, when its driver is out, and the player on top of all.
            if(OnFoot&&footWorld!=null&&deep<.5f){var c=OwnAt;double way=ownCarAway&&cityLife?.Own!=null?cityLife.Own.Body.Heading:footWorld.Car.Heading;Arrow(At(c.X,c.Z),new Vector2((float)Math.Cos(way),(float)Math.Sin(way)),13,UiMark);}
            var me=DrawnPlace;double h=DrawnHeading;Arrow(At(me.X,me.Z),new Vector2((float)Math.Cos(h),(float)Math.Sin(h)),19,Color.white);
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
                case TownGuide.Turn.Bus:case TownGuide.Turn.Metro:case TownGuide.Turn.Alight:DrawVehicle(turn,x,y,size,color);break;
                case TownGuide.Turn.Arrive:UiBox(x+size*.2f,y+size*.2f,size*.6f,size*.6f,color,size*.3f);UiBox(x+size*.38f,y+size*.38f,size*.24f,size*.24f,UiInk,size*.12f);break;
                default:Stroke(P(.5f,.92f),P(.5f,.1f),t,color);Head(P(.5f,.1f),Vector2.down);break;
            }
        }
        // Turning towards where the way goes; that far at a glance for the speed.
        private float smallMetres;
        private float MapMetres(float speed)=>Mathf.Lerp(.62f,1.15f,Mathf.Clamp01(speed/22));
        // On foot nearer; before a turn nearer too, so that the crossing can be made out.
        private float SmallMetres()
        {
            float want=Riding||BusAboard?.62f:OnFoot?.32f:MapMetres(Mathf.Abs(DrivingForwardSpeed));if(!OnFoot&&Guiding&&guide.NextIn<110)want=Mathf.Min(want,.70f);
            if(smallMetres<=0||motion.Still)smallMetres=want;if(Painting)smallMetres=Mathf.Lerp(smallMetres,want,1-Mathf.Exp(-2.2f*Mathf.Min(Time.unscaledDeltaTime,.1f)));return smallMetres;
        }
        private bool DrawSmallMap(float h)
        {
            if(!CityMap)return false;const float x=28;float y=h-28-MapTall;
            if(Painting)mapDeep=Deepen(mapDeep,MapBelow,motion.Still);
            mapPicture=Sized(mapPicture,"Small map",MapWide,MapTall,false);
            var me=DrawnPlace;var up=MapForward;float metres=SmallMetres();var centre=new Vector2((float)me.X,(float)me.Z)+up*(MapTall*.2f*metres);
            if(Painting)Onto(mapPicture,()=>PaintTown(0,0,MapWide,MapTall,centre,up,metres,false));
            GUI.DrawTexture(Scaled(x,y,MapWide,MapTall),mapPicture,ScaleMode.StretchToFill,true,0,new Color(1,1,1,uiAlpha),0,3*menuScale);UiOutline(x,y,MapWide,MapTall,MapRim,12,1.5f);
            // North on the rim.
            var n=new Vector2(up.x==0&&up.y==0?0:-up.x,up.y);float k=Mathf.Min((MapWide*.5f-12)/Mathf.Max(.01f,Mathf.Abs(n.x)),(MapTall*.5f-12)/Mathf.Max(.01f,Mathf.Abs(n.y)));
            float nx=x+MapWide*.5f+n.x*k,ny=y+MapTall*.5f-n.y*k;uiGlides=true;UiBox(nx-9,ny-9,18,18,new Color(.05f,.06f,.08f,.85f),9);UiLabel(Scaled(nx-9,ny-9,18,17),"N",unitStyle,UiText);uiGlides=false;
            BelowTag(x+8,y+8,46,mapDeep);if(MapBelow)DrawBelowCard(x,y-66,MapWide,58);else if(Guiding)DrawNextTurn(x,y-66,MapWide,58);return true;
        }
        private void DrawNextTurn(float x,float y,float wide,float tall)
        {
            if(OnFoot){DrawFootTurn(x,y,wide,tall);return;}
            bool soon=guide.NextIn<Math.Max(45,Math.Abs(DrivingForwardSpeed)*5)&&!OnFoot;UiBox(x,y,wide,tall,soon?new Color(.10f,.30f,.62f,.95f):UiPanel,12);
            DrawTurn(guide.Next,x+10,y+9,tall-18,UiText);UiLabel(Scaled(x+tall,y+4,wide-tall-8,28),Far(guide.NextIn),menuCard,UiText);
            UiLabel(Scaled(x+tall,y+31,wide-tall-8,20),Far(guide.Left)+"  ·  "+Minutes(guide.Seconds),unitLeft,soon?UiText:UiMuted);
        }
        private GUIStyle unitLeftStyle;private float unitLeftSize;
        private GUIStyle unitLeft{get{if(unitLeftStyle==null||unitLeftSize!=menuScale){unitLeftSize=menuScale;unitLeftStyle=new GUIStyle(menuLabel){fontSize=Mathf.Max(8,Mathf.RoundToInt(13*menuScale))};}return unitLeftStyle;}}
        private string Minutes(double seconds)=>Math.Max(1,(int)Math.Ceiling((OnFoot&&guide.Legs.Count==0?guide.Left/FootPlayer.Walk:seconds)/60)).ToString(CultureInfo.InvariantCulture)+" "+PlayerText("Minutes");

        // A place somewhere inside a block becomes the street beside it.
        private TrafficVector OnRoad(TrafficVector p)
        {
            double best=double.MaxValue;var found=p;foreach(var l in cityLife.World.Network.Lanes){if(l.IsConnector)continue;var q=l.PointAt(l.Project(p,out _));double d=(q-p).Length;if(d<best){best=d;found=q;}}
            return best<9?p:found;
        }
    }
}
#endif
