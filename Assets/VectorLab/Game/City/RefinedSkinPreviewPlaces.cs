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
        private enum PlaceAct { None, Thing, Machine, Bench, Shop, Talk, Mend, MendCar, Bin }
        private int footFigure=CityView.PlayersOwn;
        private SpatialCityPlaces.Place placeNear,placeUsed;
        private CityLife.Person personNear,personSpeaks;
        private PlaceAct placeNow;
        // The way onto the bench, 0 standing and 1 sitting.
        private float sitShare,speechUntil=-1;
        private bool sitting,mending;
        private float mendDark;
        private int shopVisits,talks,spent;
        private string speech="";
        private const int MachineGoods=8;
        private static readonly int[][] ShopPrices={new[]{1500,1800,1000},new[]{4500,5000,6500},new[]{15000,7000,12000},new[]{9000,10000,8500},null,new[]{0,0,0},new[]{5000,8000,6000},new[]{5000,2000,1500},new[]{1500,1200,1600},new[]{18000,9000,2000}};
        // c cold tin, h hot cup, b bottle in the hand; e eaten there, k kept, w worn.
        private static readonly string[] ShopKinds={"ecb","hhe","kkk","eee",null,"www","kkk","kkb","ccc","kkk"};
        private static readonly Color[] TinColours={new Color(.70f,.05f,.05f),new Color(.30f,.16f,.08f),new Color(.10f,.32f,.68f)};
        private bool PlacesHold=>InShop||ShopUiOpen||mending||walkTo!=null||sitShare>0||Getting||seatOn!=null||cprOn;

        // ---- A list to choose from: goods, an estimate, answers ----

        private readonly List<(string Name,string Value,bool Plain)> choices=new List<(string,string,bool)>();
        private Action<int> onChoice;
        private Action onChoiceEnd;
        private string choiceTitle="";
        private int choice;
        private bool InShop=>onChoice!=null;
        private const int ChoiceColumns=4;
        // A button of the panel was clicked: taken up with the next frame, like a key.
        private bool choiceClicked;
        private bool ManyChoices{get{int n=0;foreach(var c in choices)if(!c.Plain)n++;return n>6;}}
        private void Ask(string title,Action<int> pick,Action end){panelFill=null;bagShown=false;choiceClicked=false;RestUiMouse();choices.Clear();choiceTitle=title;onChoice=pick;onChoiceEnd=end;choice=0;}
        private void EndAsk(){bagShown=false;var end=onChoiceEnd;onChoice=null;onChoiceEnd=null;end?.Invoke();}
        private void Choose(bool pressed)
        {
            if(BagOpen){StepBag(pressed);return;}
            ReadUiMouse();if(choiceClicked){choiceClicked=false;pressed=true;}
            bool pad=gamepadEnabled&&gamepadArmed&&!padProfile.ExplicitDevices&&PadFocus;
            float side=pad?PadAxis(0,0)+DPad(5):0;int by=(KeyPressed(DriveKey.Right)||Input.GetKeyDown(KeyCode.RightArrow)||side>.6f&&fuelSide<=.6f?1:0)-(KeyPressed(DriveKey.Left)||Input.GetKeyDown(KeyCode.LeftArrow)||side<-.6f&&fuelSide>=-.6f?1:0);fuelSide=side;
            footWish=default;footRun=false;if(by!=0){do choice=(choice+by+choices.Count)%choices.Count;while(choices[choice].Plain);FootNoise(FootSound.Kind.Click,.10f);}
            float rise=pad?PadAxis(0,1)-DPad(6):0;int down=(KeyPressed(DriveKey.Reverse)||Input.GetKeyDown(KeyCode.DownArrow)||rise>.6f&&choiceRise<=.6f?1:0)-(KeyPressed(DriveKey.Forward)||Input.GetKeyDown(KeyCode.UpArrow)||rise<-.6f&&choiceRise>=-.6f?1:0);choiceRise=rise;
            if(ManyChoices)
            {
                // Several rows: up and down go to the button above and below.
                if(down!=0){var open=new List<int>();for(int i=0;i<choices.Count;i++)if(!choices[i].Plain)open.Add(i);int at=open.IndexOf(choice)+down*ChoiceColumns;if(at>=open.Count&&open.IndexOf(choice)/ChoiceColumns<(open.Count-1)/ChoiceColumns)at=open.Count-1;if(at>=0&&at<open.Count){choice=open[at];FootNoise(FootSound.Kind.Click,.10f);}}
            }
            else if(down!=0)
            {
                do choice=(choice+down+choices.Count)%choices.Count;while(choices[choice].Plain);FootNoise(FootSound.Kind.Click,.10f);
            }
            if(!menuCheck&&pad&&PadButtonDown(0,1)){EndAsk();return;}
            if(!menuCheck&&(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||pad&&PadButtonDown(0,0)))pressed=true;
            if(!pressed)return;if(choice==choices.Count-1)EndAsk();else onChoice(choice);
        }
        // A card is held to the reader; the bank sends a message at once, as it does here.
        private bool Pay(int won,string at)=>Afford(won,at);
        private float choiceRise;

        private static bool Usable(SpatialCityPlaces.Place p,TrafficVector at)
        {
            double away=(at-new TrafficVector(p.At.x,p.At.z)).Length;
            switch(p.Kind){case SpatialCityPlaces.Kind.Shop:return false;case SpatialCityPlaces.Kind.Workshop:return away<5;default:return away<1.15;}
        }
        // Once a frame on foot; true when the key was for one of these.
        private bool UpdatePlaces(bool pressed)
        {
            float dt=Mathf.Min(Time.deltaTime,.1f);placeNow=PlaceAct.None;placeNear=null;personNear=null;footView.Stoop=0;
            if(foot!=null&&boardWay==0&&(!CityActive||cityLife==null)&&BagAlone(pressed))return true;
            if(!CityActive||cityLife==null||foot==null||footView==null||boardWay!=0)return false;
            if(foot.State!=FootPlayer.Doing.Upright){ReleasePlaces();sitting=false;sitShare=0;footView.Seat=0;return false;}
            VenueTick(dt);StepTower(dt);if(speechUntil>0&&cityLife.World.Time>speechUntil)speechUntil=-1;
            if(biteTime<0&&!cartOut&&!cprOn)Drink(dt);else if(reachFor<=0&&biteTime>=0)drinkTime=-1;if(reachFor>0)reachFor-=dt;if(walkTo!=null){footWish=default;WalkOn(dt);return true;}
            StepKioskZoom(dt);
            if(mending){footWish=default;return true;}
            if(ShopUiOpen){StepShopUi(pressed);return true;}
            if(InShop){if(personSpeaks!=null&&talking)Listen();Choose(pressed);return true;}
            if(SeatStep(dt,pressed)||CprStep(dt,pressed))return true;if(trayAt==TrayAt.Hands)placeAim=new Vector3(.17f,.99f,.36f);
            if(sitShare>0||sitting){Sit(dt,pressed);return true;}
            if(Getting){footWish=default;footRun=false;return pressed;}
            if(fuelVisit.Busy||fuelVisit.Choosing||foot.CanEnter(footWorld))return false;
            if(UseTower(pressed))return true;
            thingNear=FindThing();if(thingNear!=null){placeNow=PlaceAct.Thing;if(!pressed)return false;UseThing(thingNear);return true;}if(UnderRoof)return pressed;
            var at=foot.Position;placeNear=SpatialCityPlaces.Near(at.X,at.Z,5,p=>Usable(p,at));personNear=cityLife.Nearest(at,1.7);
            if(drinkEmpty&&BinNear(out _))placeNow=PlaceAct.Bin;
            else if(placeNear!=null&&placeNear.Kind!=SpatialCityPlaces.Kind.Workshop)
                placeNow=placeNear.Kind==SpatialCityPlaces.Kind.Shop?PlaceAct.Shop:placeNear.Kind==SpatialCityPlaces.Kind.Bench?PlaceAct.Bench:PlaceAct.Machine;
            else if(personNear!=null)placeNow=PlaceAct.Talk;
            else if(placeNear!=null){Damage(out bool here);placeNow=here?PlaceAct.Mend:PlaceAct.MendCar;}
            if(!pressed||placeNow==PlaceAct.None)return false;
            switch(placeNow)
            {
                case PlaceAct.Machine:placeUsed=placeNear;Turn(placeNear.Way);AskGoods(MachineGoods,PlayerText("Town.Machine"),()=>{});break;
                case PlaceAct.Bench:placeUsed=placeNear;sitting=true;break;
                case PlaceAct.Shop:placeUsed=placeNear;shopVisits++;GoIn();break;
                case PlaceAct.Talk:Talk(personNear);break;
                case PlaceAct.Bin:BinNear(out var bin);Turn(bin-FootAt);drinkEmpty=false;drinkToss=0;break;
                case PlaceAct.Mend:Estimate();break;
                default:Toast(UiIcon.Engine,PlayerText("Place.MendCar"));break;
            }
            return true;
        }
        private Vector3 FootAt=>new Vector3((float)foot.Position.X,0,(float)foot.Position.Z);
        private void Turn(Vector3 way){double h=Math.Atan2(way.z,way.x);foot.Heading=foot.HeadingBefore+Math.IEEERemainder(h-foot.HeadingBefore,2*Math.PI);}

        // ---- A few steps by itself, through a door ----

        private readonly List<Vector3> walkWay=new List<Vector3>();
        private Vector3? walkTo;
        private Vector3 walkFace;
        private Action walkEnd;
        private float walkPace;
        private void WalkAlong(Vector3 face,Action end,params Vector3[] way){walkWay.Clear();walkWay.AddRange(way);walkTo=walkWay[0];walkFace=face;walkEnd=end;walkPace=(float)foot.Speed;}
        private void WalkOn(float dt)
        {
            var goal=walkTo.Value;var gap=new TrafficVector(goal.x,goal.z)-foot.Position;double far=gap.Length;bool last=walkWay.Count==1;
            foot.Steps?.Release();foot.Before=foot.Position;foot.HeadingBefore=foot.Heading;foot.StrideBefore=foot.Stride;foot.SpeedBefore=foot.Speed;foot.Velocity=default;
            double wish=far>.03?gap.Angle:Math.Atan2(walkFace.z,walkFace.x),off=Math.IEEERemainder(wish-foot.Heading,2*Math.PI);
            foot.Heading=Math.IEEERemainder(foot.Heading+Math.Max(-4.6*dt,Math.Min(4.6*dt,off*Math.Min(1,dt*11))),2*Math.PI);
            // Slower through the door, and to a stand at the end.
            float most=far<=.03?0:1.25f*Mathf.Max(0,(float)Math.Cos(off));if(last)most=Mathf.Min(most,.18f+(float)far*2.4f);walkPace=Mathf.MoveTowards(walkPace,most,dt*3.4f);
            double step=Math.Min(far,walkPace*dt);if(far>1e-4)foot.Position+=gap*(step/far);foot.Speed=walkPace;foot.Stride+=walkPace*dt/FootPose.Cycle(walkPace);
            if(far>.03||last&&Math.Abs(off)>.06)return;
            walkWay.RemoveAt(0);if(walkWay.Count>0){walkTo=walkWay[0];return;}
            walkTo=null;foot.Speed=foot.SpeedBefore=0;var end=walkEnd;walkEnd=null;end?.Invoke();
        }
        private void GoIn()
        {
            var p=placeUsed;cityView.PlayersDoor=p.Id;FootNoise(FootSound.Kind.Click,.14f);if(p.Goods<=1||p.Goods==5||p.Goods==7)FootNoise(FootSound.Kind.Bell,.22f);
            // The view goes round behind them so that one looks into the shop.
            shopView=true;WalkAlong(p.Way,()=>{cityView.PlayersDoor=-1;AskGoods(p.Goods,SpatialCityNames.Shop(p.Sign,PlayerKorean),GoOut);},p.At,p.Door,p.In);
        }
        private bool shopView;
        private void GoOut()
        {
            var p=placeUsed;cityView.PlayersDoor=p.Id;var out_=p.At-p.Way*.35f;WalkAlong(p.Way*-1,()=>{cityView.PlayersDoor=-1;shopView=false;},p.Door,out_);
        }
        private void ShopView(float dt)
        {if(!shopView||placeUsed==null)return;float off=Mathf.DeltaAngle(footCamera.Yaw,Mathf.Atan2(placeUsed.Way.x,placeUsed.Way.z)*Mathf.Rad2Deg+14);footCamera.Turn(off*(1-Mathf.Exp(-3.2f*dt)),(6-footCamera.Pitch)*(1-Mathf.Exp(-3*dt)));}

        // ---- Goods ----

        private void AskGoods(int goods,string title,Action end)
        {
            Ask(title,k=>Buy(goods,k),end);for(int i=0;i<3;i++)choices.Add((PlayerText("Goods."+goods+"."+i),ShopPrices[goods][i]>0?Won(ShopPrices[goods][i]):"",false));choices.Add((PlayerText("Place.Leave"),"",false));
        }
        private float reachFor;
        private void Buy(int goods,int k)
        {
            string name=choices[k].Name;int price=ShopPrices[goods][k];char kind=ShopKinds[goods][k];
            if(goods==MachineGoods){if(!Pay(price,name))return;DropDrink();drinkCup='c';drinkColour=k;drinkTime=0;drinkBought=true;onChoice=null;onChoiceEnd=null;return;}
            if(kind=='w'){Dress((new[]{4,10,17})[k]);Toast(UiIcon.Mark,PlayerText("Place.Dressed"));return;}
            if(!Pay(price,name))return;reachFor=.9f;
            if(kind=='c'||kind=='h'||kind=='b'){DropDrink();drinkCup=kind;drinkColour=kind=='c'?1:k;drinkTime=2.3f;drinkBought=false;}
        }
        private void Dress(int figure)
        {
            var people=CityView.Figures();if(people==null)return;footFigure=figure%people.People.Length;footView.Release();foot.Steps=null;
            footView=new FootView(people,footFigure,transform,(name,color)=>MakeMaterial(name,color));
        }

        // ---- A drink ----

        // Seconds into it; -1 without one. Afterwards the empty one stays in the hand until there is a bin.
        private float drinkTime=-1,drinkToss=-1,drinkHeld;
        private bool drinkBought,drinkEmpty;
        private char drinkCup='c';
        private int drinkColour;
        private bool Getting=>drinkBought&&drinkTime>=0&&drinkTime<3||drinkToss>=0;
        private Vector3? placeAim;
        // Where the right hand should be while nothing else needs it.
        private Vector3? PlaceHand=>lidHand.HasValue?lidHand:placeAim.HasValue?footView.InFront(placeAim.Value):(Vector3?)null;
        private readonly Dictionary<string,Mesh[]> drinkMeshes=new Dictionary<string,Mesh[]>();
        private readonly Dictionary<string,Material> placeMaterials=new Dictionary<string,Material>();
        private void DropDrink(){drinkTime=drinkToss=-1;drinkEmpty=false;placeAim=null;footView?.Tin(null,null,false);}
        private void Drink(float dt)
        {
            placeAim=reachFor>0?new Vector3(.20f,1.12f,.50f):(Vector3?)null;
            if(drinkToss>=0)
            {
                float was=drinkToss;drinkToss+=dt;placeAim=new Vector3(.18f,.98f,.52f);footView.Stoop=14*Mathf.Sin(Mathf.Clamp01(drinkToss/1.1f)*Mathf.PI);
                if(was<.6f&&drinkToss>=.6f){footView.Tin(null,null,false);FootNoise(FootSound.Kind.Tin,.26f);}if(drinkToss>1.1f){drinkToss=-1;placeAim=null;}return;
            }
            if(drinkEmpty){drinkHeld+=dt;ShowDrink(true);if(drinkHeld>240)DropDrink();return;}
            if(drinkTime<0)return;float before=drinkTime;drinkTime+=dt;bool Past(float t)=>before<t&&drinkTime>=t;float d=drinkTime;
            // The button, the tin falls into the tray, down for it, up again, open, and sips now and then.
            if(Past(.35f))FootNoise(FootSound.Kind.Click,.22f);if(Past(1.0f))FootNoise(FootSound.Kind.Tin,.34f);if(Past(3.35f)&&drinkCup=='c')FootNoise(FootSound.Kind.Hiss,.24f);
            float after=d-3.6f,round=after%6.2f;int sips=(int)(after/6.2f);bool sip=after>.3f&&round>.4f&&round<2.1f;
            if(drinkBought&&d>1.15f&&d<2.9f)footView.Stoop=52*Mathf.SmoothStep(0,1,Mathf.Clamp01((d-1.15f)/.55f))*Mathf.SmoothStep(0,1,Mathf.Clamp01((2.9f-d)/.6f));
            if(drinkBought&&d<.75f)placeAim=new Vector3(.30f,1.16f,.52f);
            else if(drinkBought&&d<2.2f)placeAim=d<1.15f?new Vector3(.26f,.95f,.42f):new Vector3(.16f,.36f,.58f);
            else if(d<3.6f)placeAim=new Vector3(.10f,1.18f,.30f);
            // The elbow stays down; in between the hand hangs in front of the belly.
            else placeAim=sip?new Vector3(.055f,1.475f,.165f):new Vector3(.19f,1.08f,.29f);
            if(after>6.2f*4||sips>=4){drinkEmpty=true;drinkTime=-1;drinkHeld=0;placeAim=null;if(!binTold){binTold=true;Toast(UiIcon.Mark,PlayerText("Place.Empty"));}}
            ShowDrink(!drinkBought||d>2.1f);
        }
        private bool binTold;
        private void ShowDrink(bool shown)
        {
            shown&=!fuelVisit.Busy;string key=drinkCup.ToString();if(!drinkMeshes.TryGetValue(key,out var parts))
            {
                MapBuilder a=new MapBuilder(),b=new MapBuilder();
                if(drinkCup=='c')
                {
                    a.Rod(new Vector3(0,-.054f,0),new Vector3(0,.050f,0),.0328f,.0328f,24,false);
                    b.Rod(new Vector3(0,.050f,0),new Vector3(0,.060f,0),.0328f,.027f,24);b.Rod(new Vector3(0,-.054f,0),new Vector3(0,-.061f,0),.0328f,.026f,24);b.Box(-.006f,.006f,.0605f,.0625f,-.004f,.018f);
                }
                else if(drinkCup=='h')
                {
                    a.Rod(new Vector3(0,-.068f,0),new Vector3(0,.060f,0),.030f,.041f,24,false);a.Rod(new Vector3(0,-.064f,0),new Vector3(0,-.068f,0),.030f,.0295f,24);
                    b.Rod(new Vector3(0,.058f,0),new Vector3(0,.068f,0),.0435f,.0425f,24,false);b.Rod(new Vector3(0,.066f,0),new Vector3(0,.077f,0),.0425f,.036f,24);b.Rod(new Vector3(0,-.030f,0),new Vector3(0,.026f,0),.0338f,.0386f,24,false);
                }
                else
                {
                    a.Rod(new Vector3(0,-.10f,0),new Vector3(0,.055f,0),.030f,.030f,24,false);a.Rod(new Vector3(0,.055f,0),new Vector3(0,.092f,0),.030f,.013f,24,false);a.Rod(new Vector3(0,-.095f,0),new Vector3(0,-.10f,0),.030f,.027f,24);
                    b.Rod(new Vector3(0,.092f,0),new Vector3(0,.110f,0),.0145f,.0145f,16);b.Rod(new Vector3(0,-.035f,0),new Vector3(0,.022f,0),.0304f,.0304f,24,false);
                }
                drinkMeshes[key]=parts=new[]{BuildMesh(a),BuildMesh(b)};
            }
            var look=drinkCup=='c'?new[]{PlaceMaterial("Tin "+drinkColour,TinColours[drinkColour%3],.72f,.55f),PlaceMaterial("Tin lid",new Color(.75f,.76f,.77f),.72f,.95f)}:
                drinkCup=='h'?new[]{PlaceMaterial("Paper cup",new Color(.90f,.88f,.84f),.25f,0),PlaceMaterial("Cup sleeve",new Color(.20f,.13f,.09f),.3f,0)}:new[]{PlaceMaterial("Water bottle",new Color(.72f,.84f,.90f),.92f,0),PlaceMaterial("Bottle label",new Color(.12f,.38f,.72f),.6f,0)};
            footView.Tin(parts,look,shown);
        }
        private bool BinNear(out Vector3 at)
        {
            at=default;if(townBins==null){townBins=new List<Vector3>();foreach(var s in SpatialCityScenery.Stands)if(s.Thing=="Bin")townBins.Add(s.Foot);}
            float best=1.25f*1.25f;var me=FootAt;foreach(var b in townBins){float d=(b.x-me.x)*(b.x-me.x)+(b.z-me.z)*(b.z-me.z);if(d<best){best=d;at=new Vector3(b.x,0,b.z);}}return best<1.25f*1.25f;
        }
        private List<Vector3> townBins;
        private Material PlaceMaterial(string name,Color color,float smooth,float metal)
        {if(!placeMaterials.TryGetValue(name,out var m)||m==null){placeMaterials[name]=m=MakeMaterial(name,color);foreach(string s in new[]{"_Smoothness","_Glossiness"})if(m.HasProperty(s))m.SetFloat(s,smooth);if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metal);}return m;}
        private static Mesh BuildMesh(MapBuilder b){var from=b.ToMesh();var m=new Mesh{name="Drink",vertices=from.Vertices,normals=from.Normals,triangles=from.High};m.SetUVs(0,from.Uv);m.RecalculateBounds();return m;}

        // ---- A bench ----

        private void Sit(float dt,bool pressed)
        {
            var place=placeUsed;var stand=new TrafficVector(place.At.x,place.At.z);var way=new TrafficVector(place.Way.x,place.Way.z).Normalized;
            if(sitting&&(pressed||sitShare>=1&&footWish.Length>.4))sitting=false;
            footWish=default;footRun=false;
            double turn=Math.IEEERemainder(way.Angle-foot.Heading,2*Math.PI);var gap=stand-foot.Position;
            // Before it and round first, with real steps.
            if(sitShare<=0&&sitting&&(Math.Abs(turn)>.07||gap.Length>.05)){WalkAlong(place.Way,null,place.At);return;}
            sitShare=Mathf.MoveTowards(sitShare,sitting?1:0,dt/(sitting?1.1f:1f));float k=sitShare*sitShare*(3-2*sitShare);
            foot.Heading=foot.HeadingBefore=way.Angle;foot.Position=foot.Before=stand-way*(.58*k);foot.Velocity=default;foot.Speed=foot.SpeedBefore=0;footView.Seat=sitShare;
        }

        // ---- People ----

        private const int TalkLines=12;
        private bool talking;
        private double talkSince;
        private void Talk(CityLife.Person p)
        {
            var who=p.Friend??p;personSpeaks=who;talking=true;talks++;talkSince=cityLife.World.Time;var way=who.Position-foot.Position;if(way.Length>.2)Turn(new Vector3((float)way.X,0,(float)way.Z));
            Answer(who.Hurt!=null&&who.Hurt.Limp>.2?Say("아야… 다리를 다쳤어요. 천천히 걸으면 괜찮아요.","Ow... my leg is hurt. Slowly it works."):PlayerText("Talk.Hello."+who.Look%3));
            Ask(PlayerText("Talk.Title"),k=>
            {
                if(k==0){string id=talks%4==0&&Raining?"Talk.Rain":talks%3==2&&HeadlightsDue?"Talk.Night":"Talk."+(who.Look*7+talks++*5)%TalkLines;Answer(PlayerText(id));return;}
                string goal=k==1?"Cafe":k==2?"Fuel":"Food";
                if(TownGoal(goal,out var at)&&GuideTo(at))Answer(string.Format(PlayerText(guide.Left<120?"Talk.Close":"Talk.Way"),Far(guide.Left),PlaceName(goal,at)));else Answer(PlayerText("Talk.Unknown"));
            },()=>{Answer(PlayerText("Talk.Bye."+who.Look%2));talking=false;cityLife.Address(who,foot.Position,1.8);});
            foreach(string id in new[]{"Talk.Ask","Talk.AskCafe","Talk.AskFuel","Talk.AskFood"})choices.Add((PlayerText(id),"",false));choices.Add((PlayerText("Talk.End"),"",false));
        }
        private void Answer(string text)
        {
            speech=text;double now=cityLife.World.Time,reads=1.6+text.Length*.075;speechUntil=(float)(now+reads+.8);personSpeaks.SpeaksUntil=now+reads;cityLife.Address(personSpeaks,foot.Position,Math.Max(4,reads+1));
        }
        // They stay as long as the player does; somebody who was knocked away does not go on talking.
        private void Listen()
        {
            var q=personSpeaks;double now=cityLife.World.Time;if(q.Doing==CityLife.Doing.Down||(q.Position-foot.Position).Length>3.2||now-talkSince>90){talking=false;onChoice=null;onChoiceEnd=null;return;}
            cityLife.Address(q,foot.Position,2.5);var way=q.Position-foot.Position;double off=Math.IEEERemainder(way.Angle-foot.Heading,2*Math.PI);foot.HeadingBefore=foot.Heading;if(Math.Abs(off)>.05)foot.Heading+=off*Math.Min(1,Time.deltaTime*6);
        }
        private bool HeadlightsDue=>TimeOfDay==SpatialDaytime.Time.Night;

        // ---- The workshop ----

        // What is broken on the car and what it costs; whether it stands before the workshop.
        private List<(string Id,int Count,int Won)> Damage(out bool here)
        {
            var list=new List<(string,int,int)>();here=false;if(footWorld==null||spatialSession==null)return list;
            float best=float.MaxValue;for(int i=0;i<SpatialCityStation.Sites.Length;i++){var p=SpatialCityStation.Workshop(i);best=Mathf.Min(best,(float)(footWorld.Car.At-new TrafficVector(p.x,p.z)).Length);}
            foreach(var g in SpatialCityVenues.All)if(g.Sort==SpatialCityVenues.Sort.Garage)best=Mathf.Min(best,(float)(footWorld.Car.At-new TrafficVector(g.Door.x+g.Out.x*2,g.Door.z+g.Out.z*2)).Length-3);
            here=best<9&&footWorld.Car.Velocity.Length<.3;var rig=spatialSession.Rig;var power=new SpatialPowertrainHudData(spatialSession);
            list.Add(("Check",1,40000));if(rig.DetachedWheelCount>0)list.Add(("Wheel",rig.DetachedWheelCount,rig.DetachedWheelCount*210000));if(rig.BrokenGuideCount>0)list.Add(("Arm",rig.BrokenGuideCount,rig.BrokenGuideCount*85000));
            double crush=spatialSession.FrontPermanentCrush;if(crush>.02)list.Add(("Body",1,(int)(180000+crush*900000)/10000*10000));if(power.Has(SpatialPowertrainHudData.Warning.EngineFailed))list.Add(("Engine",1,1450000));
            return list;
        }
        private void Estimate()
        {
            var work=Damage(out _);int sum=0;foreach(var w in work)sum+=w.Won;if(insured&&work.Count>1)sum=(sum+40000)/2/1000*1000;
            Ask(PlayerText("Place.Estimate"),k=>{if(wallet.Account<sum&&wallet.Cash<sum){Toast(UiIcon.Warning,Say("잔액이 부족합니다","Not enough money"));return;}onChoice=null;onChoiceEnd=null;StartCoroutine(Mend(sum));},()=>{});
            choices.Add((PlayerText("Place.Accept"),Won(sum),false));foreach(var w in work)choices.Add((PlayerText("Mend."+w.Id)+(w.Count>1?" ×"+w.Count:""),Won(w.Won),true));choices.Add((PlayerText("Place.Later"),"",false));
        }
        private System.Collections.IEnumerator Mend(int price)
        {
            mending=true;for(float t=0;t<.8f;t+=Time.unscaledDeltaTime){mendDark=t/.8f;yield return null;}mendDark=1;
            // The time in between is only heard: wheel nuts, sheet metal, a hammer.
            var sounds=new[]{FootSound.Kind.Wrench,FootSound.Kind.Wrench,FootSound.Kind.Tin,FootSound.Kind.Click,FootSound.Kind.Wrench,FootSound.Kind.Fall,FootSound.Kind.Wrench};
            for(int i=0;i<sounds.Length;i++){FootNoise(sounds[i],.24f);if(i==3&&foot!=null&&spatialSession!=null)MendNow();for(float t=0;t<.72f;t+=Mathf.Min(.1f,Time.unscaledDeltaTime))yield return null;}
            Pay(price,PlayerText("Town.Workshop"));insured=false;for(float t=0;t<.9f;t+=Time.unscaledDeltaTime){mendDark=1-t/.9f;yield return null;}
            mendDark=0;mending=false;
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

        private void DrawMending()
        {
            if(mendDark<=0)return;HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,Mathf.Clamp01(mendDark)));
            if(mendDark>=1)UiLabel(new Rect(0,Screen.height*.5f-24*menuScale,Screen.width,48*menuScale),fadeText??PlayerText("Place.Working"),menuValue,UiMuted);
        }
        // Something to know, with nothing to press.
        private void Remark(float w,float h,string text){float width=menuLabel.CalcSize(UiContent(text)).x/menuScale+40;UiBox(w*.5f-width*.5f,h-96,width,40,UiPanel,10);UiLabel(Scaled(w*.5f-width*.5f+20,h-96,width-20,38),text,menuLabel,UiText);}
        private void Prompt(float w,float h,string text)
        {
            float cap=Mathf.Max(26,menuKey.CalcSize(UiContent(FuelKeyName)).x/menuScale+14),width=cap+menuLabel.CalcSize(UiContent(text)).x/menuScale*.86f+40;
            UiBox(w*.5f-width*.5f,h-96,width,40,UiPanel,10);UiKey(w*.5f-width*.5f+14,h-88,FuelKeyName,text);
        }
        // True when it took the place of the other prompts.
        private bool DrawPlaces(float w,float h)
        {
            if(speechUntil>0&&personSpeaks!=null&&drivingCamera!=null)DrawSpeech(w,h);
            DrawVenueNote(w);if(ShopUiOpen){DrawShopUi(w,h);return true;}if(InShop){DrawChoices(w,h);return true;}if(towerText!=null&&!mending){if(towerTells)Tell(w,h,towerText);else Prompt(w,h,towerText);return true;}
            string prompt=mending||walkTo!=null?null:VenuePrompt();if(prompt!=null){Prompt(w,h,prompt);return true;}if(seatOn!=null)return true;
            if(sitting&&sitShare>=1){Prompt(w,h,PlayerText("Place.Stand"));return true;}
            if(walkTo!=null)return true;if(placeNow==PlaceAct.None||mending)return false;
            string text=PlayerText("Place."+placeNow);
            if(placeNow==PlaceAct.Shop)text=SpatialCityNames.Shop(placeNear.Sign,PlayerKorean)+"  ·  "+text;
            Prompt(w,h,text);return true;
        }
        // Along the lower edge, so that one still sees where one stands. Plain lines are only read, as on an estimate.
        private void DrawChoices(float w,float h)
        {
            var plain=new List<(string Name,string Value)>();var open=new List<int>();for(int i=0;i<choices.Count;i++)if(choices[i].Plain)plain.Add((choices[i].Name,choices[i].Value));else open.Add(i);
            bool many=open.Count>6;int across=many?ChoiceColumns:open.Count,deep=(open.Count+across-1)/across;float each=many?176:Mathf.Clamp((w-140)/open.Count-8,110,176),width=Mathf.Max(across*(each+8)-8+44,440,Mathf.Min(w-60,menuCard.CalcSize(UiContent(choiceTitle??"")).x/menuScale+48)),high=plain.Count*28+(plain.Count>0?12:0)+148+(deep-1)*62,x=w*.5f-width*.5f,y=h-high-34;
            UiBox(x,y,width,high,UiPanel,14);UiLabel(Scaled(x+22,y+10,width-44,28),choiceTitle,menuCard,UiText);y+=46;
            foreach(var (name,value) in plain){UiLabel(Scaled(x+22,y,width-44,26),name,menuLabel,UiMuted);UiLabel(Scaled(x+22,y,width-44,26),value,menuRight,UiText);y+=28;}if(plain.Count>0){UiBox(x+22,y+3,width-44,1.5f,UiLine,1);y+=12;}
            float cx=w*.5f-(across*(each+8)-8)*.5f,left=cx;int placed=0;
            foreach(int i in open)
            {
                if(placed>0&&placed%across==0){cx=left;y+=62;}placed++;
                bool here=i==choice;UiBox(cx,y,each,54,here?UiMark:new Color(1,1,1,.07f),9);bool two=choices[i].Value!="";
                UiLabel(Scaled(cx+4,y+(two?4:0),each-8,two?26:54),Fit(choices[i].Name,menuValue,each-10),menuValue,here?UiInk:UiText);if(two)UiLabel(Scaled(cx,y+28,each,22),choices[i].Value,menuValue,here?UiInk:UiMuted);
                if(UiPoints(cx,y,each,54))choice=i;if(UiClick(cx,y,each,54,out _)){choice=i;choiceClicked=true;}cx+=each+8;
            }
            if(Painting){uiMouseButton=-1;uiMouseMoved=false;}
            float kx=UiKey(x+22,y+66,menuPadUsed?PlayerText("FootStick"):MenuText.KeyLabel(gameSettings.Key(DriveKey.Left),PlayerKorean)+" "+MenuText.KeyLabel(gameSettings.Key(DriveKey.Right),PlayerKorean)+(many?" "+MenuText.KeyLabel(gameSettings.Key(DriveKey.Forward),PlayerKorean)+" "+MenuText.KeyLabel(gameSettings.Key(DriveKey.Reverse),PlayerKorean):""),PlayerText("FuelPick"));
            kx=UiKey(kx,y+66,FuelKeyName,PlayerText("Select"));if(!menuPadUsed&&!many)UiKey(kx,y+66,MenuText.KeyLabel(gameSettings.Key(DriveKey.Reverse),PlayerKorean),choices[choices.Count-1].Name);
        }
        private void DrawSpeech(float w,float h)
        {
            var q=personSpeaks;var top=new Vector3((float)q.Position.X,(float)SpatialCity.Height(q.Position.X,q.Position.Z,out _,out _)+(q.Seat>.5?1.45f:1.98f),(float)q.Position.Z);
            var p=drivingCamera.WorldToScreenPoint(transform.TransformPoint(top));if(p.z<=.2f||p.z>16)return;float width=menuLabel.CalcSize(UiContent(speech)).x/menuScale+36,x=Mathf.Clamp(p.x/menuScale,width*.5f+12,w-width*.5f-12),y=Mathf.Clamp(h-p.y/menuScale-46,16,h-160);
            UiBox(x-width*.5f,y,width,38,new Color(.96f,.96f,.94f,.95f),14);for(int i=0;i<7;i++)UiBox(x-7+i,y+37+i,14-i*2,1.6f,new Color(.96f,.96f,.94f,.95f),0);UiLabel(Scaled(x-width*.5f,y,width,37),speech,menuValue,UiInk);
        }
        private void ReleasePlaces()
        {
            ReleaseVenues();ReleaseTower();CloseShopUi();kioskZoom=0;onChoice=null;onChoiceEnd=null;sitting=talking=shopView=false;sitShare=0;walkTo=null;walkWay.Clear();walkEnd=null;speechUntil=-1;personSpeaks=personNear=null;placeNow=PlaceAct.None;reachFor=0;DropDrink();if(cityView!=null)cityView.PlayersDoor=-1;
        }
        private void ReleasePlaceThings()
        {ReleaseBag();foreach(var list in drinkMeshes.Values)foreach(var m in list)if(m!=null)Destroy(m);drinkMeshes.Clear();ForgetVenues();foreach(var m in foodMeshes.Values)if(m!=null)Destroy(m);foodMeshes.Clear();foreach(var m in placeMaterials.Values)if(m!=null)Destroy(m);placeMaterials.Clear();}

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
            for(float late=Time.unscaledTime+90;!CityMap&&Time.unscaledTime<late;)yield return null;MenuCheckRequire(CityMap,"A map");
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
            placeScript=true;yield return Wait(.4f);MenuCheckRequire(InShop,"Chooses a drink");yield return PlacePicture(folder,"places-06-choose");placeScript=true;for(int end=completed+600;completed<end&&drinkTime<1.9f;)yield return null;yield return PlacePicture(folder,"places-07-buys");footCamera.Turn(40,0);for(int end=completed+900;completed<end&&drinkTime<4.7f;)yield return null;footView.Palm(out var palm,out _);MenuCheckRequire(palm.y-SpatialCity.Height(palm.x,palm.z,out _,out _)>1.3,"Drinks, hand at "+palm);yield return PlacePicture(folder,"places-08-drinks");yield return Wait(1.2f);
            foreach(int k in new[]{0,1})
            {
                var bench=First(p=>p.Kind==SpatialCityPlaces.Kind.Bench&&(k==0||p.Id%5==0));if(k==0)yield return To(bench,150);else break;MenuCheckRequire(placeNow==PlaceAct.Bench,"At a bench: "+placeNow);
                placeScript=true;for(int end=completed+120*6;completed<end&&sitShare<1;)yield return null;MenuCheckRequire(sitShare>=1,"Sits");yield return PlacePicture(folder,"places-09-bench");placeScript=true;yield return Wait(1.6f);MenuCheckRequire(sitShare<=0&&!sitting,"Stands again");
            }
            // A cafe: one pushes the door open by hand, walks in and orders at the counter; the visits of VenuesCheck go on from there.
            var cafe=First(p=>p.Kind==SpatialCityPlaces.Kind.Shop&&(ShopRooms.Fit)p.Room.Fit==ShopRooms.Fit.Cafe);yield return To(cafe,62);
            // From outside and, further down, from inside: the hand is on the shut door first, then the door goes with it.
            System.Collections.IEnumerator Through(TrafficVector way,string name)
            {
                footScript=(default,false);foot.Position=foot.Before=new TrafficVector(cafe.Door.x,cafe.Door.z)-way*1.9;foot.Heading=foot.HeadingBefore=way.Angle;footCamera.Behind(foot.Heading);footCamera.Turn(62,6);footCamera.Hold=1e6f;yield return Wait(3);MenuCheckRequire(cityView.DoorOpen(cafe.Id)<.05f,"Shut before "+name);
                double Left()=>TrafficVector.Dot(new TrafficVector(cafe.Door.x,cafe.Door.z)-foot.Position,way);int shot=0;float early=0;
                foreach(double at in new[]{.60,.45,.25,.05,-.35})
                {
                    footScript=(way,false);for(int end=completed+120*5;completed<end&&Left()>at;){if(footView.PressShare<.9f)early=Mathf.Max(early,Left()>0?cityView.DoorOpen(cafe.Id):0);yield return null;}footScript=(default,false);
                    MenuCheckRequire(Left()<=at,"Gets to the door "+name);Debug.Log(FormattableString.Invariant($"VECTOR LAB PLACES | {name} {Left():F2} m, hand {footView.PressShare:F2} {(footView.PressLeft?"left":"right")}, door {cityView.DoorOpen(cafe.Id):F2}"));yield return PlacePicture(folder,"places-10-"+name+"-"+shot++);
                }
                MenuCheckRequire(early<.12f&&cityView.DoorOpen(cafe.Id)>.5f,"The hand opens the door "+name+": "+early+" "+cityView.DoorOpen(cafe.Id));
            }
            var into=new TrafficVector(cafe.Way.x,cafe.Way.z).Normalized;yield return Through(into,"in");
            footScript=(new TrafficVector(cafe.Way.x,cafe.Way.z).Normalized,false);for(int end=completed+120*6;completed<end&&!(inRoom>=0&&indoor.Rooms[0].Holds(foot.Position.X,foot.Position.Z,-.6f));)yield return null;footScript=(default,false);MenuCheckRequire(inRoom>=0,"Inside");yield return Wait(.6f);yield return PlacePicture(folder,"places-11-inside");
            footScript=(new TrafficVector(-cafe.Way.x,-cafe.Way.z).Normalized,false);yield return null;yield return Through(into*-1,"out");footScript=(into*-1,false);yield return Wait(1.5f);footScript=(default,false);MenuCheckRequire(inRoom<0,"Out again");yield return To(First(p=>p.Kind==SpatialCityPlaces.Kind.Vending),70);yield return Wait(3);MenuCheckRequire(cityView.DoorOpen(cafe.Id)<.05f,"The door closes");
            if(!drinkEmpty)drinkTime=28.4f;yield return Wait(.6f);MenuCheckRequire(drinkEmpty,"Empty");BinNear(out _);if(townBins.Count>0){var near=townBins[0];foreach(var b in townBins)if((b-FootAt).sqrMagnitude<(near-FootAt).sqrMagnitude)near=b;
                foreach(var side in new[]{Vector3.left,Vector3.right,Vector3.back,Vector3.forward}){var q=near+side*.9f;if(SpatialCity.Curb(q.x,q.z,out _,out _)>-.3)continue;foot.Position=foot.Before=new TrafficVector(q.x,q.z);yield return Wait(.3f);if(placeNow==PlaceAct.Bin)break;}
                MenuCheckRequire(placeNow==PlaceAct.Bin,"At a bin: "+placeNow);placeScript=true;yield return Wait(.45f);yield return PlacePicture(folder,"places-11-bin");yield return Wait(1);MenuCheckRequire(!drinkEmpty&&drinkToss<0,"Thrown away");}
            bool talked=false;
            for(int tries=0;tries<12&&!talked;tries++)
            {
                CityLife.Person somebody=null;int skip=tries;
                foreach(var p in cityLife.People)if(p.Doing==CityLife.Doing.Walk&&p.Act==CityLife.Act.None&&p.Friend==null&&p.With==null&&(p.Position-foot.Position).Length<120&&SpatialCityPlaces.Near(p.Position.X,p.Position.Z,5,q=>q.Kind!=SpatialCityPlaces.Kind.Workshop)==null&&skip--<=0){somebody=p;break;}
                if(somebody==null){yield return Wait(1);continue;}
                foot.Position=foot.Before=somebody.Position+TrafficVector.FromAngle(somebody.Heading)*1.2;foot.Heading=foot.HeadingBefore=somebody.Heading+Math.PI;footCamera.Behind(foot.Heading);footCamera.Turn(35,2);yield return Wait(.1f);
                if(placeNow!=PlaceAct.Talk)continue;placeScript=true;yield return Wait(1);talked=speechUntil>0&&InShop;yield return PlacePicture(folder,"places-12-talk");choice=1;placeScript=true;yield return Wait(.8f);MenuCheckRequire(Guiding,"Told the way");yield return PlacePicture(folder,"places-12-way");choice=choices.Count-1;placeScript=true;yield return Wait(.3f);MenuCheckRequire(!InShop,"Said goodbye");guide.Stop();
            }
            MenuCheckRequire(talked,"Somebody answers");
            // The car in the workshop, the wrong way round for a change.
            var bay=SpatialCityStation.Workshop(0);var shop=First(p=>p.Kind==SpatialCityPlaces.Kind.Workshop);foreach(var p in SpatialCityPlaces.All)if(p.Kind==SpatialCityPlaces.Kind.Workshop&&(p.At-bay).magnitude<(shop.At-bay).magnitude)shop=p;
            spatialSession.Relocate(bay.x+4,bay.z);cameraSnap=true;fuel.Set(21);yield return To(shop,40);MenuCheckRequire(placeNow==PlaceAct.Mend,"At the workshop: "+placeNow);yield return PlacePicture(folder,"places-13-workshop");
            var stood=DrivingCenter;var old=spatialSession;placeScript=true;yield return Wait(.3f);MenuCheckRequire(InShop&&choices.Count>2,"An estimate");yield return PlacePicture(folder,"places-13-estimate");placeScript=true;yield return Wait(.2f);for(float late=Time.unscaledTime+40;mending&&Time.unscaledTime<late;)yield return null;yield return Wait(1);
            MenuCheckRequire(OnFoot&&!mending&&old!=spatialSession&&(DrivingCenter-stood).magnitude<.4f&&Math.Abs(fuel.Litres-21)<.1&&!controls.EngineOn,"Mended "+DrivingCenter+" from "+stood);yield return PlacePicture(folder,"places-14-mended");
            // The page with the large map, as a player opens it.
            menuReady=true;menu=new GameMenu(gameSettings,this);OpenMenu(MenuPage.Town);menuCheck=true;yield return null;yield return PlacePicture(folder,"places-15-town");MenuCheckRequire(menu.Page==MenuPage.Town&&menu.Rows.Count>9,"The town page");
            menu.Point(2);MenuSubmit();yield return null;MenuCheckRequire(Guiding&&menu.Open,"Guided from the page");Resume();yield return null;MenuCheckRequire(!menu.Open,"Back in the town");yield return Wait(1);yield return PlacePicture(folder,"places-16-foot-guide");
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
