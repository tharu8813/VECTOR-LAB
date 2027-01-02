#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Out of the car and back in: keys, the view and the display while on foot.
    // The car goes on being simulated without a driver.
    public sealed partial class RefinedSkinPreview
    {
        private const float FadeOut=.16f,FadeIn=.30f;
        private FootPlayer foot;
        private FootWorld footWorld;
        private FootView footView;
        private readonly FootCamera footCamera=new FootCamera();
        private TrafficVector footWish;
        private bool footRun,footChanged;
        // When the picture began to go dark for getting in or out.
        private float footSwap=-1,footOutSince,footClock;
        private Func<double,double,double> footGround;
        private Func<Vector3,Vector3,float> footSight;
        private AudioSource footVoice,footStepVoiceL,footStepVoiceR;
        private readonly Dictionary<(FootSound.Kind,int),AudioClip> footClips=new Dictionary<(FootSound.Kind,int),AudioClip>();
        private readonly Dictionary<string,AudioClip> realStepClips=new Dictionary<string,AudioClip>();
        private readonly Dictionary<int,AudioClip> stepClips=new Dictionary<int,AudioClip>();
        private readonly AudioClip[] breathClips=new AudioClip[4];
        private int footTread,footStepSide,footRunBreaths;
        private bool footLed;
        // For checks and pictures: walks by itself.
        private (TrafficVector Wish,bool Run)? footScript;
        private readonly List<(FootView View,double X,double Z,double Heading,double Stride,double Speed,double Lying,FootSteps Steps)> footFilm=new List<(FootView View,double X,double Z,double Heading,double Stride,double Speed,double Lying,FootSteps Steps)>();
        private bool OnFoot=>foot!=null;
        // The way out of the car (1) or in (-1), and where on it; 0 when neither.
        private const int DriverDoor=2;
        private int boardWay;
        private double boardTime;
        private readonly DriverHabits habits=new DriverHabits();
        private readonly WheelHands wheelHands=new WheelHands();
        private float boardIn;
        // Walking up to the door by itself, seconds left.
        private float approach;
        private Vector3 boardOff;
        private float boardOffTurn;
        // For pictures: stays at that moment.
        private bool boardHeld;
        // From the view before to the one after: 1 is still the old one.
        private float viewBlend,viewTime;
        private Vector3 viewPlace;
        private Quaternion viewTurned;
        private float viewFov;
        private bool HasDriver=>carView!=null&&carPanels!=null&&carView.Model.Panels.Length>DriverDoor;
        private bool FootSwapping=>footSwap>=0&&!footChanged;

        // ---- Getting out and in ----

        // Once a frame while driving or walking.
        private void UpdateFoot()
        {
            footWish=default;footRun=false;if(foot!=null)foot.Face=null;
            if(spatialSession==null||!running)return;
            if(menu==null)UpdatePhone();HoldFromPhone();StepDispatch();
            if(boardWay!=0)
            {
                // Another press turns back.
                if(KeyPressed(DriveKey.Foot)||menu!=null&&gamepadEnabled&&PadPressed(PadAction.Foot))boardWay=-boardWay;
                return;
            }
            if(FootSwapping&&Time.unscaledTime-footSwap>=FadeOut){footChanged=true;if(OnFoot)EnterCar();else LeaveCar();}
            bool pressed=!FootSwapping&&(KeyPressed(DriveKey.Foot)||menu!=null&&gamepadEnabled&&PadPressed(PadAction.Foot));
            if(!OnFoot&&boardWay==0){bool asked=pressed||placeScript;placeScript=false;if(UpdateDriveThru(asked))pressed=false;}if(pressed&&!OnFoot){pressed=false;AskFoot();}
            if(!OnFoot||boardWay!=0){fuelTrigger=false;return;}
            if(UseOverpassLift(pressed))pressed=false;
            // Nothing is done in mid-air.
            if(foot.InAir){pressed=false;}
            if(footScript.HasValue){if(footCamera.First)foot.Face=ViewHeading;footWish=footScript.Value.Wish;footRun=footScript.Value.Run;if(UpdateBus(placeScript)){placeScript=false;return;}if(UpdateLids(placeScript)){placeScript=false;UpdateFuel(false);return;}UpdateFuel(false);UpdatePlaces(placeScript);placeScript=false;return;}
            float ahead=(KeyHeld(DriveKey.Forward)?1:0)-(KeyHeld(DriveKey.Reverse)?1:0),side=(KeyHeld(DriveKey.Right)?1:0)-(KeyHeld(DriveKey.Left)?1:0);
            footRun=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
            if(ahead==0&&side==0&&gamepadEnabled&&gamepadArmed&&!padProfile.ExplicitDevices)
            {
                float x=PadAxis(0,0),y=-PadAxis(0,1),size=Mathf.Sqrt(x*x+y*y),want=Mathf.InverseLerp(.18f,.95f,size);
                if(want>0){side=x/size*want;ahead=y/size*want;}
                footRun|=padThrottle>.3f;
            }
            if(ahead==0&&side==0){if((strideRest+=Time.unscaledDeltaTime)>.35f)footStride=false;}else strideRest=0;footRun|=footStride;
            var way=footCamera.Forward*ahead+footCamera.Right*side;float length=way.magnitude;if(length>1)way/=length;footWish=new TrafficVector(way.x,way.z);
            if(UpdateDispatchFoot(pressed))return;if(UpdateBus(pressed))return;if(UpdateLids(pressed))UpdateFuel(false);else if(!UpdateFuel(pressed)&&!UpdatePlaces(pressed)&&pressed)AskFoot();if(PlacesHold||TrunkBusy)return;
            if(approach<=0&&!fuelVisit.Busy&&!fuelVisit.Choosing&&!InShop&&!ShopUiOpen&&!PhoneOut)
            {
                if(footCamera.First&&!footCamera.Scope.HasValue)foot.Face=ViewHeading;
                // With both hands full one stays on the ground.
                if((KeyPressed(DriveKey.Brake)||menu!=null&&gamepadEnabled&&PadPressed(PadAction.ParkingBrake))&&!cartOut&&trayAt!=TrayAt.Hands&&!footCamera.Scope.HasValue&&foot.Jump())PlayPlayerStep(FootSound.Gait.Scuff,.20f);
            }
            if(approach>0)
            {
                // To the door, unless the player walks off.
                approach-=Time.deltaTime;if(length>.3f||!foot.CanEnter(footWorld)){approach=0;return;}
                var gap=BoardPlace(CarBoarding.Beside)-foot.Position;double far=gap.Length,off=Math.Abs(Math.IEEERemainder(foot.Heading-footWorld.Car.Heading,2*Math.PI));footRun=false;
                if(far<.22&&foot.Speed<.5||approach<=0&&far<.6){footWish=default;if(foot.Speed<.12||approach<=0)BeginBoarding();}
                else if(approach<=0)BeginFade();
                else footWish=gap*(Math.Min(1,Math.Max(.3,far*1.5))/Math.Max(.01,far));
            }
        }
        private double ViewHeading=>Math.PI*.5-footCamera.Yaw*Math.PI/180;
        // A place of the car on the map.
        private TrafficVector BoardPlace(Vector3 local){carView.Cabin(out var at,out var turn);var p=at+turn*local;return new TrafficVector(p.x,p.z);}
        // Is there a door to use and room beside it?
        private bool CanBoard()
        {
            if(!HasDriver||footView==null&&CityView.Figures()==null||carPanels[DriverDoor]==CarPanels.State.Loose||carPanels.Bent(DriverDoor)>.22f)return false;
            carView.Cabin(out var at,out var turn);if((turn*Vector3.up).y<.9f)return false;
            foreach(float z in new[]{CarBoarding.Beside.z,-.1f,.35f})if(!footWorld.Free(BoardPlace(new Vector3(CarBoarding.Beside.x,0,z))))return false;
            return true;
        }
        private void BeginBoarding()
        {
            approach=0;if(!foot.CanEnter(footWorld)||!CanBoard()){BeginFade();return;}
            if(footCamera.First)KeepView(.5f);carView.Cabin(out var at,out var turn);var there=at+turn*CarBoarding.Beside;boardWay=-1;boardTime=CarBoarding.End;
            boardOff=new Vector3((float)foot.Position.X-there.x,0,(float)foot.Position.Z-there.z);boardOffTurn=(float)(Math.IEEERemainder(footWorld.Car.Heading-foot.Heading,2*Math.PI)*180/Math.PI);
        }
        private void KeepView(float seconds)
        {if(drivingCamera==null)return;viewBlend=1;viewTime=seconds;viewPlace=transform.InverseTransformPoint(drivingCamera.transform.position);viewTurned=Quaternion.Inverse(transform.rotation)*drivingCamera.transform.rotation;viewFov=drivingCamera.fieldOfView;}
        // After the camera of the car or of the walker has been set.
        private void BlendView()
        {
            if(viewBlend<=0||drivingCamera==null)return;if(running)viewBlend-=Mathf.Min(Time.unscaledDeltaTime,.1f)/viewTime;if(viewBlend<=0)return;
            float old=viewBlend*viewBlend*(3-2*viewBlend);var t=drivingCamera.transform;
            t.position=Vector3.Lerp(t.position,transform.TransformPoint(viewPlace),old);t.rotation=Quaternion.Slerp(t.rotation,transform.rotation*viewTurned,old);drivingCamera.fieldOfView=Mathf.Lerp(drivingCamera.fieldOfView,viewFov,old);
        }
        // The figure in the car, once a frame.
        private void DrawDriver(float dt)
        {
            if(!HasDriver||spatialSession==null||boardWay==0&&OnFoot)return;
            if(footView==null){var people=CityView.Figures();if(people==null)return;footView=new FootView(people,footFigure,transform,(name,color)=>MakeMaterial(name,color));}
            footView.Ride(transform);
            carView.Cabin(out var at,out var turn);
            if(boardWay==0){footView.DrawInCar(carView.Model.Panels[DriverDoor],0,steering*CarView.SteeringRatio,footClock,at,turn,Vector3.zero,0,0,!InDriverSeat||viewBlend>.25f,carView.Seat,Sitting(dt,turn));return;}
            carView.LeverFree=true;boardIn=Mathf.MoveTowards(boardIn,boardWay<0?1:0,boardTime>=CarBoarding.End-.01?1:dt*3);
            double before=boardTime;if(!boardHeld)boardTime+=boardWay*dt*CarBoarding.Pace(boardTime);float angle=CarBoarding.Door(boardTime);carPanels.Work(DriverDoor,angle);
            bool Over(double t)=>before<t!=boardTime<t;
            if(Over(CarBoarding.Unlatch)||Over(CarBoarding.Latch))FootNoise(FootSound.Kind.Door,Over(CarBoarding.Unlatch)==boardWay>0?.22f:.5f);
            float k=boardWay<0?Mathf.Clamp01((float)(boardTime-(CarBoarding.End-.45))/.45f):0;k=k*k*(3-2*k);
            var stand=at+turn*CarBoarding.Beside;float ground=(float)footGround(stand.x,stand.z)-stand.y;
            footView.DrawInCar(carView.Model.Panels[DriverDoor],boardTime,steering*CarView.SteeringRatio,footClock,at,turn,boardOff*k,boardOffTurn*k,ground,true,carView.Seat,new DriverBody{Hands=wheelHands},boardIn);
            foot.Position=foot.Before=new TrafficVector(footView.Hip.x,footView.Hip.z);
            if(boardTime>=CarBoarding.End&&boardWay>0){var p=BoardPlace(CarBoarding.Beside);foot=new FootPlayer(p,footWorld.Car.Heading);boardWay=0;boardOff=Vector3.zero;if(footCamera.First)KeepView(.5f);}
            else if(boardTime<=0&&boardWay<0){boardWay=0;boardOff=Vector3.zero;KeepView(.9f);EndWalk();cameraOrbit.Center();cameraSnap=true;}
        }
        private DriverBody Sitting(float dt,Quaternion turn)
        {
            var body=habits.Step(dt,solver.Momentum()/SprungMass,turn*Vector3.right,turn*Vector3.forward,steering,carView.LeverGate);
            carView.LeverFree=habits.LeverTaken;body.Knob=carView.Knob;body.Screen=carView.Screen;wheelHands.Step(dt,steering*CarView.SteeringRatio,body.Lever>.3f||body.Touch>.3f);body.Hands=wheelHands;EatAtWheel(ref body);return body;
        }
        private void AskFoot()
        {
            if(OnFoot)
            {
                if(fuelVisit.Busy&&foot.CanEnter(footWorld)){Toast(UiIcon.Fuel,PlayerText("FuelNozzleFirst"));return;}
                if(foot.CanEnter(footWorld)){if((foot.Position-FootPlayer.Door(footWorld.Car,1)).Length<FootPlayer.EnterReach&&CanBoard())approach=approach>0?0:3;else BeginFade();}
                else if(foot.State==FootPlayer.Doing.Upright&&(foot.Position-footWorld.Car.At).Length<6)
                    Toast(UiIcon.Mark,PlayerText(footWorld.Car.Velocity.Length>FootPlayer.LeaveSpeed?"FootMoving":"FootDoor"));
                return;
            }
            ReadyFootWorld();
            if(footWorld.Car.Velocity.Length>FootPlayer.LeaveSpeed){Toast(UiIcon.Mark,PlayerText("FootStop"));return;}
            if(!FootPlayer.TryLeave(footWorld,out _)){Toast(UiIcon.Mark,PlayerText("FootBlocked"));return;}
            if(CanBoard()&&!cityFixed){KeepView(1.5f);if(LeaveCar(true)){boardWay=1;boardTime=0;boardOff=Vector3.zero;boardOffTurn=0;return;}}
            BeginFade();
        }
        private void BeginFade(){footSwap=Time.unscaledTime;footChanged=false;}
        private void ReadyFootWorld()
        {
            if(footWorld==null)
            {
                footGround=FootGround;eyeGround=EyeGround;
                footWorld=new FootWorld(FootLevel,spatialSession.ObstacleField,CrashAreaActive?track?.Obstacles:null,cityLife);
                if(track!=null){footWorld.MaxX=track.BoundHalfWidth-1;footWorld.MinX=-footWorld.MaxX;footWorld.MinZ=track.BoundMinZ+1;footWorld.MaxZ=track.BoundMaxZ-1;footWorld.Open=null;
                    if(CityActive&&OuterLand.Here){footWorld.MinX=OuterLand.West;footWorld.MaxX=OuterLand.East;footWorld.MinZ=OuterLand.South;footWorld.MaxZ=OuterLand.North;footWorld.Open=(x,z)=>track==null||track.Contains(new Vector3((float)x,0,(float)z));}}
                footSight=(a,b)=>{if(BusAboard)return InBus(a,b);float free=footWorld.Sight(a,b);return CityActive?Mathf.Min(free,Mathf.Min(OffBus(a,b),SpatialCityParking.Sight(a,b,.12f))):free;};
            }
            var c=spatialSession.Center;if(foot==null)footY=c.y-.5;footWorld.Gather(foot!=null?foot.Position:new TrafficVector(c.x,c.z),FootWorld.Of(spatialSession));
        }
        // The height the player walks at: in the car park it tells which storey carries them.
        private double footY;
        private double FootLevel(double x,double z)
        {if(BusAboard)return BusModel.Under(x,z);
            if(OnFoot&&CityActive){double bridge=SpatialCityScenery.BridgeFloor(x,footY,z);if(!double.IsNaN(bridge))return bridge;}
            double inside=indoor!=null&&OnFoot?indoor.Floor(x,footY,z):double.NaN;if(double.IsNaN(inside)&&OnFoot&&CityActive)inside=TownFloor(x,z);return double.IsNaN(inside)?OpenLevel(x,z):inside;}
        // Down in the stairs of the underground, or up on the terraces of the great places.
        private double TownFloor(double x,double z){double below=SpatialCityEntrances.Floor(x,footY,z);return double.IsNaN(below)&&footY>-.5?SpatialCityScenery.RaisedFloor(x,footY,z):below;}
        private double OpenLevel(double x,double z)=>track?.Terrain!=null?track.Terrain.Height(x,footY,z,out _,out _):spatialSession?.Road!=null?spatialSession.Road.At(new Vector3((float)x,0,(float)z)).Point.y:0;
        // As it is drawn: the kerbs of the town are steps.
        private double FootGround(double x,double z)
        {if(BusAboard)return BusModel.Under(x,z);
            if(OnFoot&&CityActive){double bridge=SpatialCityScenery.BridgeFloor(x,footY,z);if(!double.IsNaN(bridge))return bridge;}
            double inside=indoor!=null&&OnFoot?indoor.Floor(x,footY,z):double.NaN;if(double.IsNaN(inside)&&OnFoot&&CityActive)inside=TownFloor(x,z);return double.IsNaN(inside)?OpenGround(x,z):inside;}
        // What the view is held above. Under the town there is no street to climb to when it gets out over the tracks.
        private Func<double,double,double> eyeGround;
        private double EyeGround(double x,double z)
        {
            if(!Below||BusAboard)return FootGround(x,z);double inside=indoor!=null?indoor.Floor(x,footY,z):double.NaN;if(double.IsNaN(inside)&&CityActive)inside=TownFloor(x,z);return double.IsNaN(inside)?footY:inside;
        }
        private double OpenGround(double x,double z)=>CityActive&&SpatialCityScenery.InUnderpass(x,z)?OpenLevel(x,z):CityActive&&!OuterLand.Beyond(x,z)&&!SpatialCityParking.Inside(x,z)&&!SpatialCityHill.Around(x,z)?SpatialCityStation.Lowered(x,z,SpatialCity.Curb(x,z,out _,out _)<0?SpatialCity.CurbHeight:0):OpenLevel(x,z);
        private bool LeaveCar(bool boarding=false)
        {
            ReadyFootWorld();if(!FootPlayer.TryLeave(footWorld,out foot))return false;
            controls.Horn=controls.Flash=false;gearRequest.Clear();steeringInput.Reset();rumbleOutput?.Stop();
            if(footView==null)
            {
                var people=CityView.Figures();if(people==null){foot=null;return false;}
                footView=new FootView(people,footFigure,transform,(name,color)=>MakeMaterial(name,color));
            }
            footCamera.Behind(foot.Heading);footOutSince=Time.unscaledTime;footTread=0;if(!boarding)FootNoise(FootSound.Kind.Door,.5f);
            bool held=spatialParkingBrake||powertrain.Lever==RefinedDrivingPowertrain.GearLever.Park;
            bool pulls=controls.EngineOn&&(powertrain.Lever==RefinedDrivingPowertrain.GearLever.Drive||powertrain.Lever==RefinedDrivingPowertrain.GearLever.Reverse);
            if(!held&&(pulls||Math.Abs(spatialSession.LastRoadSlope)>.015))Toast(UiIcon.Parking,PlayerText("FootRolls"));
            return true;
        }
        private void EnterCar()
        {
            if(!OnFoot||!foot.CanEnter(footWorld))return;
            EndWalk();FootNoise(FootSound.Kind.Door,.5f);cameraOrbit.Center();cameraSnap=true;
        }
        private void EndWalk(){activeOverpassLift=null;overpassRodeAt=double.NaN;overpassLiftText=null;overpassLiftTells=false;HumLift(0);LeaveBus();ReleaseVenues();umbrellaUsed=null;foot=null;footScript=null;cityLife?.OffFoot();boardWay=0;boardHeld=false;approach=0;footView?.Hide();ReleasePlaces();footView?.Hand(null);footView?.Press(null);if(footView!=null){footView.Seat=0;footView.Tin(null,null,false);}}
        // With the map or the car.
        private void ReleaseFoot()
        {
            EndWalk();footView?.Release();footView=null;viewBlend=0;footWorld=null;footSwap=-1;footChanged=false;
            foreach(var f in footFilm)f.View.Release();footFilm.Clear();
        }

        // ---- With every tick of the drive ----

        // Realistic pedestrian overpass elevators (matching Hansan Tower's lift workflow).
        private SpatialCityScenery.OverpassLift activeOverpassLift;
        private double overpassRodeAt=double.NaN;
        private string overpassLiftText;
        private bool overpassLiftTells;
        private bool InOverpassLift=>OnFoot&&CityActive&&activeOverpassLift!=null&&activeOverpassLift.Inside(foot.Position.X,footY,foot.Position.Z);
        private void StepOverpassLifts(float dt)
        {
            overpassLiftText=null;overpassLiftTells=false;
            if(!CityActive||!SpatialCity.Seoul)return;
            var lifts=SpatialCityScenery.OverpassLifts;
            if(lifts.Count==0)return;
            SpatialCityScenery.OverpassLift aboard=null;
            foreach(var lift in lifts)
            {
                bool held=OnFoot&&!BusAboard&&!RidingCar&&lift.Doorway(foot.Position.X,footY,foot.Position.Z,foot.Heading,foot.Speed);
                lift.Step(dt,held);
                bool inside=OnFoot&&!BusAboard&&!RidingCar&&lift.Inside(foot.Position.X,footY,foot.Position.Z);
                bool near=inside||OnFoot&&!BusAboard&&!RidingCar&&lift.NearCallButton(foot.Position.X,footY,foot.Position.Z,out _);
                if(lift.Came&&near)FootNoise(FootSound.Kind.Bell,.35f);
                if(lift.Left&&near)FootNoise(FootSound.Kind.Click,.25f);
                if(inside)aboard=lift;
            }
            activeOverpassLift=aboard;
            if(aboard!=null)
            {
                HumLift((float)Math.Abs(aboard.Speed/SpatialCityScenery.OverpassLift.Most),aboard.Center+Vector3.up*(float)(aboard.Rise+1.5));
                if(aboard.Moves)
                {
                    overpassLiftTells=true;
                    overpassLiftText=(aboard.Goal==1?Say("육교(2층)로 올라가는 중","Going up to the bridge"):Say("지상(1층)으로 내려가는 중","Going down to the street"))+"  ·  "+aboard.Rise.ToString("F1",CultureInfo.InvariantCulture)+" m";
                }
            }
            else if(!InTower)HumLift(0);
        }
        private void RideOverpassLift()
        {
            if(activeOverpassLift==null||!InOverpassLift){overpassRodeAt=double.NaN;return;}
            double now=activeOverpassLift.Rise;
            if(!double.IsNaN(overpassRodeAt)&&now!=overpassRodeAt)
            {
                float up=(float)(now-overpassRodeAt);
                footY=SpatialCityScenery.Base+now;
                footView.Carry(up);footCamera.Carry(up);
            }
            overpassRodeAt=now;
        }
        private bool UseOverpassLift(bool pressed)
        {
            overpassLiftText=null;overpassLiftTells=false;
            if(!OnFoot||!CityActive||!SpatialCity.Seoul||BusAboard||RidingCar||inRoom>=0||foot.State!=FootPlayer.Doing.Upright||foot.InAir||InShop||PhoneOut||fuelVisit.Busy)return false;
            var lifts=SpatialCityScenery.OverpassLifts;
            foreach(var lift in lifts)
            {
                if(lift.Inside(foot.Position.X,footY,foot.Position.Z))
                {
                    if(lift.Moves)
                    {
                        overpassLiftTells=true;
                        overpassLiftText=(lift.Goal==1?Say("육교(2층)로 올라가는 중","Going up to the bridge"):Say("지상(1층)으로 내려가는 중","Going down to the street"))+"  ·  "+lift.Rise.ToString("F1",CultureInfo.InvariantCulture)+" m";
                        return true;
                    }
                    int to=1-lift.Here;
                    if(lift.Goal==to){overpassLiftText=Say("문이 닫힙니다","The doors are closing");overpassLiftTells=true;}
                    else
                    {
                        overpassLiftText=to==1?Say("육교(2층)로 올라가기","Go up to the bridge (2F)"):Say("지상(1층)으로 내려가기","Go down to the street (1F)");
                        if(pressed){lift.Press(to);FootNoise(FootSound.Kind.Click,.25f);}
                    }
                    return true;
                }
                if(lift.NearCallButton(foot.Position.X,footY,foot.Position.Z,out int floor))
                {
                    if(lift.Here==floor&&lift.Passes)return false;
                    if(lift.Moves||lift.Goal!=lift.Here)
                    {
                        overpassLiftText=Say("엘리베이터가 오고 있습니다","The lift is on its way")+"  ·  "+lift.Rise.ToString("F1",CultureInfo.InvariantCulture)+" m";
                        overpassLiftTells=true;
                    }
                    else
                    {
                        overpassLiftText=Say("엘리베이터 부르기","Call the lift");
                        if(pressed){lift.Press(floor);FootNoise(FootSound.Kind.Click,.25f);}
                    }
                    return true;
                }
            }
            return false;
        }

        private void StepFoot()
        {
            StepWounds();if(foot==null)return;
            StepOverpassLifts((float)FootPlayer.Dt);
            if(RidingCar){StepRidingCar();return;}
            foot.OwnMass=spatialSession.Rig.SprungMass;footWorld.Gather(BusAboard?FootMap:foot.Position,FootWorld.Of(spatialSession));
            if(foot.Steps==null&&footView!=null)foot.Steps=footView.Steps();
            foot.Flesh??=(who,ground)=>footView==null||Riding||BusAboard?null:footView.Flesh(who.Position.X,double.IsNaN(ground)?FootLevel(who.Position.X,who.Position.Z):ground,who.Position.Z,who.Heading);foot.Wetness=weather.Wetness;
            if(BusAboard)StepBus();else if(boardWay==0&&sitShare<=0&&!sitting&&walkTo==null&&!shopView&&seatOn==null){int came=foot.Landings;foot.Step(footWish,footRun,footWorld);if(foot.Landings!=came){footTread=(int)Math.Floor(foot.Stride*2+.04);footLed=false;PlayPlayerStep(FootSound.Gait.Land,.56f);}}else if(foot.InAir)foot.Lift=foot.LiftBefore=0;footY=FootLevel(foot.Position.X,foot.Position.Z);if(Below||!BusAboard&&!double.IsNaN(SpatialCityScenery.BridgeFloor(foot.Position.X,footY,foot.Position.Z))&&footY>1.9)cityLife?.OffFoot();else if(BusAboard)cityLife?.InBus(FootMap);else cityLife?.OnFoot(foot.Position,foot.Velocity);
            // In the first and last steps the feet of the recording are heard, else those of the round.
            bool led=foot.Steps!=null&&foot.Steps.Busy;int tread=led?foot.Steps.Treads:(int)Math.Floor(foot.Stride*2+.04);if(led!=footLed){footLed=led;footTread=tread;return;}
            if(tread==footTread)return;footTread=tread;if(foot.InAir)return;
            if(led||foot.Speed>.3)
            {
                bool stopping=led&&foot.Steps.Playing==TownPeople.Once.RunStop;
                bool runningNow=!stopping&&foot.Speed>=3.05;
                var gait=stopping?FootSound.Gait.Scuff:runningNow?FootSound.Gait.Run:FootSound.Gait.Walk;
                float speed01=Mathf.Clamp01((float)(foot.Speed/FootPlayer.Run));
                float gain=stopping?.34f:runningNow?Mathf.Lerp(.30f,.46f,Mathf.InverseLerp(.5f,1f,speed01)):Mathf.Lerp(.17f,.31f,Mathf.InverseLerp(.05f,.42f,speed01));
                if(foot.Limp>.15)gain*=footStepSide==0?1.15f:.82f;
                PlayPlayerStep(gait,gain);
                if(runningNow&&foot.Speed>4.15&&++footRunBreaths%4==0)PlayPlayerBreath(foot.Speed>5.1);
                else if(!runningNow)footRunBreaths=0;
            }
        }
        private FootSound.Surface PlayerFootSurface(TrafficVector p)
        {
            if(BusAboard||Riding||InOverpassLift)return FootSound.Surface.Metal;
            if(CityActive&&!double.IsNaN(SpatialCityScenery.BridgeFloor(p.X,footY,p.Z))&&footY>1.5)return FootSound.Surface.Metal;
            if(Below||InTunnelNow)return FootSound.Surface.Tile;
            var fit=FitHere;
            if(fit.HasValue)
            {
                switch(fit.Value)
                {
                    case ShopRooms.Fit.Cafe:case ShopRooms.Fit.Coffee:case ShopRooms.Fit.CoffeeUp:
                    case ShopRooms.Fit.Books:case ShopRooms.Fit.BookCafe:case ShopRooms.Fit.BookUp:
                    case ShopRooms.Fit.Korean:case ShopRooms.Fit.Home:case ShopRooms.Fit.Officetel:
                    case ShopRooms.Fit.Pub:case ShopRooms.Fit.Bakery:case ShopRooms.Fit.Clothes:
                    case ShopRooms.Fit.Fashion:case ShopRooms.Fit.FashionUp:case ShopRooms.Fit.Church:
                    case ShopRooms.Fit.ClassRoom:case ShopRooms.Fit.Lecture:
                        return FootSound.Surface.Wood;
                    case ShopRooms.Fit.TowerCar:case ShopRooms.Fit.TowerShaft:
                        return FootSound.Surface.Metal;
                    default:
                        return FootSound.Surface.Tile;
                }
            }
            if(SoftGround(p))return FootSound.Surface.Grass;
            if(CityActive)
            {
                var block=SpatialCity.BlockAt(p.X,p.Z);
                if(block!=null&&(block.Use==SpatialCity.District.Park||block.Use==SpatialCity.District.Garden))
                {
                    // Inside the lawn/park interior (past the sidewalk curb), turf/grass is underfoot.
                    if(SpatialCity.Curb(p.X,p.Z,out _,out _)<-block.Walk)return FootSound.Surface.Grass;
                }
                if(SpatialCityHill.Here&&SpatialCityHill.Rise(p.X,p.Z)>6)return FootSound.Surface.Grass;
            }
            return FootSound.Surface.Asphalt;
        }
        private bool IsResonantFootSpace()
        {
            if(Below||InTunnelNow)return true;
            var fit=FitHere;
            if(!fit.HasValue)return false;
            switch(fit.Value)
            {
                case ShopRooms.Fit.Metro:case ShopRooms.Fit.Platform:case ShopRooms.Fit.MetroWay:
                case ShopRooms.Fit.Hyper:case ShopRooms.Fit.FoodCourt:case ShopRooms.Fit.Bank:
                case ShopRooms.Fit.Church:case ShopRooms.Fit.TowerLobby:case ShopRooms.Fit.TowerDeck:
                case ShopRooms.Fit.School:case ShopRooms.Fit.Campus:case ShopRooms.Fit.Police:
                case ShopRooms.Fit.Clinic:case ShopRooms.Fit.FireHall:
                    return true;
                default:return false;
            }
        }
        private AudioClip LoadRealStep(string name)
        {
            if(realStepClips.TryGetValue(name,out var clip))return clip;
            clip=Resources.Load<AudioClip>("LivingAudio/Steps/"+name);
            realStepClips[name]=clip;
            return clip;
        }
        private void PlayPlayerStep(FootSound.Gait gait,float gain)
        {
            if(soundMuted||Application.isBatchMode)return;
            if(footStepVoiceL==null)
            {
                footStepVoiceL=gameObject.AddComponent<AudioSource>();footStepVoiceL.playOnAwake=false;footStepVoiceL.spatialBlend=0;footStepVoiceL.dopplerLevel=0;
                footStepVoiceR=gameObject.AddComponent<AudioSource>();footStepVoiceR.playOnAwake=false;footStepVoiceR.spatialBlend=0;footStepVoiceR.dopplerLevel=0;
            }
            var surface=PlayerFootSurface(foot.Position);
            bool left=(footStepSide^=1)==0;
            var src=left?footStepVoiceL:footStepVoiceR;
            int wetBucket=!UnderRoof&&!Below?Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(weather.Wetness,weather.Film)*2f),0,2):0;
            bool resonant=IsResonantFootSpace();
            bool run=gait==FootSound.Gait.Run;
            int idx=UnityEngine.Random.Range(0,6);
            string prefix=surface==FootSound.Surface.Tile?(run?"tile_run_":"tile_walk_"):
                          surface==FootSound.Surface.Wood?"wood_walk_":
                          surface==FootSound.Surface.Grass?(run?"grass_run_":"grass_walk_"):
                          surface==FootSound.Surface.Metal?"metal_walk_":
                          (run?"asphalt_run_":"asphalt_walk_");
            var realClip=LoadRealStep(prefix+idx);
            if(realClip!=null)
            {
                float basePitch=(left?.97f:1.03f)+UnityEngine.Random.Range(-.035f,.035f);
                if(gait==FootSound.Gait.Land)basePitch*=.88f;
                else if(gait==FootSound.Gait.Scuff)basePitch*=1.10f;
                src.pitch=basePitch;
                src.PlayOneShot(realClip,gain*(resonant?1.08f:.95f));
                if(wetBucket>0&&gait!=FootSound.Gait.Scuff)
                {
                    var wetClip=LoadRealStep("wet_walk_"+UnityEngine.Random.Range(0,6));
                    if(wetClip!=null)src.PlayOneShot(wetClip,gain*(wetBucket==2?.55f:.32f));
                }
                return;
            }
            // Fallback to procedural synthesis if Resources clips are unavailable.
            int variant=UnityEngine.Random.Range(0,FootSound.StepVariants);
            int key=((int)surface<<12)|((int)gait<<9)|(variant<<5)|((left?1:0)<<4)|(wetBucket<<1)|(resonant?1:0);
            if(!stepClips.TryGetValue(key,out var clip)||clip==null)
            {
                var data=FootSound.CreateStep(surface,gait,variant,left,wetBucket*.5f,resonant);
                clip=AudioClip.Create("Step "+surface+" "+gait,data.Length,1,FootSound.Rate,false);
                clip.SetData(data,0);stepClips[key]=clip;
            }
            src.pitch=1f;
            src.PlayOneShot(clip,gain);
        }
        private void PlayPlayerBreath(bool heavy)
        {
            if(soundMuted||Application.isBatchMode)return;
            if(footVoice==null){footVoice=gameObject.AddComponent<AudioSource>();footVoice.playOnAwake=false;footVoice.spatialBlend=0;footVoice.dopplerLevel=0;}
            var realBreath=LoadRealStep("breath_"+UnityEngine.Random.Range(0,4));
            if(realBreath!=null){footVoice.PlayOneShot(realBreath,heavy?.15f:.09f);return;}
            int idx=(heavy?2:0)+UnityEngine.Random.Range(0,2);
            if(breathClips[idx]==null)
            {
                var data=FootSound.CreateBreath(idx,heavy);
                breathClips[idx]=AudioClip.Create("RunBreath "+idx,data.Length,1,FootSound.Rate,false);
                breathClips[idx].SetData(data,0);
            }
            footVoice.PlayOneShot(breathClips[idx],heavy?.13f:.08f);
        }
        private bool SoftGround(TrafficVector p)
        {
            if(CityActive&&OuterLand.Beyond(p.X,p.Z))return OuterLand.Grip(p.X,p.Z)<.99f;if(MeadowActive)return Math.Abs(p.X-SpatialMeadow.RoadX(p.Z,out _))>SpatialMeadow.RoadHalfWidth;
            if(CircuitActive)return Circuit.Grip(p.X,p.Z)<1;
            if(!RunwayActive||track?.Strips==null)return false;
            foreach(var s in track.Strips)if(!s.Grass&&Math.Abs(p.X-s.Center.x)<=s.Size.x*.5f&&Math.Abs(p.Z-s.Center.z)<=s.Size.z*.5f)return false;
            return true;
        }
        private void FootNoise(FootSound.Kind kind,float gain)
        {
            if(soundMuted||Application.isBatchMode)return;
            if(footVoice==null){footVoice=gameObject.AddComponent<AudioSource>();footVoice.playOnAwake=false;footVoice.spatialBlend=0;footVoice.dopplerLevel=0;}
            var key=(kind,UnityEngine.Random.Range(0,FootSound.Steps));
            if(!footClips.TryGetValue(key,out var clip)||clip==null)
            {var data=FootSound.Create(kind,key.Item2);clip=AudioClip.Create("Foot "+kind,data.Length,1,FootSound.Rate,false);clip.SetData(data,0);footClips[key]=clip;}
            footVoice.PlayOneShot(clip,gain);
        }
        private void ReleaseFootSounds(){foreach(var clip in footClips.Values)if(clip!=null)Destroy(clip);footClips.Clear();foreach(var clip in stepClips.Values)if(clip!=null)Destroy(clip);stepClips.Clear();for(int i=0;i<breathClips.Length;i++){if(breathClips[i]!=null)Destroy(breathClips[i]);breathClips[i]=null;}realStepClips.Clear();}
        // How far the listener is from the car, for its sounds.
        private float CarDistance=>foot!=null&&footWorld!=null?(float)(FootMap-OwnAt).Length:0;

        // ---- The view ----

        private Vector3 FootPlace(Vector3 center)=>foot!=null?new Vector3((float)foot.Position.X,(float)FootGround(foot.Position.X,foot.Position.Z),(float)foot.Position.Z):center;
        private void DrawFootFigures()
        {
            float dt=running?Mathf.Min(Time.unscaledDeltaTime,.1f):0;footClock+=dt;bool rides=boardWay!=0;MoveLids(dt);DrawDriver(dt);DrawFuel(dt);FrameMarkers.Took("foot drawn");DrawTrains();FrameMarkers.Took("metro drawn");PlaceBus();BusSounds();
            if(foot==null&&footFilm.Count==0)return;
            var eye=transform.InverseTransformPoint(drivingCamera.transform.position);
            foreach(var f in footFilm)f.View.Draw(f.X,f.Z,f.Heading,f.Stride,f.Speed,f.Lying,1,dt,FootGround,eye,steps:f.Steps);
            if(foot==null)return;if(RidingCar){footView.Hide();CarryPhone();return;}if(Riding||BusAboard)eye=Quaternion.Inverse(carrier.localRotation)*(eye-carrier.localPosition);
            if(rides)
            {
                // The view waits where the walk begins.
                var wait=BoardPlace(CarBoarding.Beside);footCamera.Step(dt,new Vector3((float)wait.X,(float)footGround(wait.X,wait.Z),(float)wait.Z),footWorld.Car.Heading,0,footSight,footGround);return;
            }
            double a=spatialPoseInterpolated?spatialRenderAlpha:1;var p=foot.Before+(foot.Position-foot.Before)*a;
            double heading=foot.HeadingBefore+Math.IEEERemainder(foot.Heading-foot.HeadingBefore,2*Math.PI)*a,stride=foot.StrideBefore+(foot.Stride-foot.StrideBefore)*a,speed=foot.SpeedBefore+(foot.Speed-foot.SpeedBefore)*a,lying=foot.LyingBefore+(foot.Lying-foot.LyingBefore)*a;
            double lift=foot.LiftBefore+(foot.Lift-foot.LiftBefore)*a;footView.First=(footCamera.First||phoneShoots)&&!footCamera.Scope.HasValue&&!(phoneShoots&&phoneSelfie);footView.UmbrellaKind=umbrellaUsed==FoundUmbrella?4:1;
            double lookYaw=0,lookPitch=0;
            if(foot.State==FootPlayer.Doing.Upright&&!shopView&&walkTo==null)
            {
                double camHeading=Math.Atan2(footCamera.Forward.z,footCamera.Forward.x);
                double rel=Math.IEEERemainder(heading-camHeading,2*Math.PI)*180/Math.PI;
                if(Math.Abs(rel)<105){lookYaw=rel;lookPitch=Mathf.Clamp(footCamera.Pitch*.45f,-14,14);}
            }
            RideLift();RideOverpassLift();HoldPhone();footView.Body=foot.Body;float body=footView.Draw(p.X,p.Z,heading,stride,speed,lying,footClock,dt,footGround,eye,UmbrellaOut,foot.Drive*(foot.Drive>0?2.6:1.9),foot.Bend*2.2,foot.Gaze*180/Math.PI,foot.State==FootPlayer.Doing.Rise,foot.Steps,a,lookYaw,lookPitch,lift,foot.Dip);LayNozzle(dt);CarryPhone();
            // Down, the view stays over the hips, wherever the feet are.
            var at=new Vector3((float)p.X,body-.55f*(float)lying,(float)p.Z);if(foot.Flesh!=null){float k=(float)Math.Min(1,lying);at.x+=(footView.Hip.x-at.x)*k;at.z+=(footView.Hip.z-at.z)*k;}
            ShopView(dt);footCamera.Step(dt,at,foot.State==FootPlayer.Doing.Upright?heading:Math.PI*.5-footCamera.Yaw*Math.PI/180,speed,footSight,eyeGround,footView.Eyes);
        }
        private bool viewInside;
        private bool PlaceFootCamera()
        {
            if(foot==null)return false;
            if(RidingCar&&PlaceRidingCarCamera())return true;if(PlacePhoneCamera())return true;if(BusAboard&&PlaceBusCamera())return true;
            if(outsideNear<0)outsideNear=drivingCamera.nearClipPlane;
            drivingCamera.nearClipPlane=.06f;
            // Into the head and out of it the view glides.
            bool inside=footCamera.First&&boardWay==0;if(inside!=viewInside){viewInside=inside;if(!cameraSnap||viewBlend<=0)KeepView(.28f);}
            var by=Riding||BusAboard?carrier:transform;
            if(kioskZoom>.001f)
            {
                float s=kioskZoom*kioskZoom*(3-2*kioskZoom);
                drivingCamera.transform.position=Vector3.Lerp(by.TransformPoint(footCamera.Eye),by.TransformPoint(kioskEye),s);
                drivingCamera.transform.LookAt(Vector3.Lerp(by.TransformPoint(footCamera.Look),by.TransformPoint(kioskAim),s),by.up);
                drivingCamera.fieldOfView=Mathf.Lerp(footCamera.Fov,36f,s);cameraSnap=true;BlendView();return true;
            }
            drivingCamera.transform.position=by.TransformPoint(footCamera.Eye);drivingCamera.transform.LookAt(by.TransformPoint(footCamera.Look),by.up);
            drivingCamera.fieldOfView=footCamera.Fov;cameraSnap=true;BlendView();return true;
        }

        // ---- The display ----

        private void DrawFootFade()
        {
            if(footSwap<0)return;float t=Time.unscaledTime-footSwap,dark=!footChanged?UiMotion.Smooth(t/FadeOut):1-UiMotion.Smooth((t-FadeOut)/FadeIn);
            if(dark>0)HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,dark));
        }
        private bool placeScript;
        private void DrawFoot(float w,float h,float left)
        {
            DrawWounds(w,h);DrawToast(w*.5f,h-150);
            if(overpassLiftText!=null)
            {
                if(overpassLiftTells)Tell(w,h,overpassLiftText);
                else
                {
                    string liftKey=menuPadUsed?MenuText.PadButton(gameSettings.PadButton(PadAction.Foot),PlayerKorean):MenuText.KeyLabel(gameSettings.Key(DriveKey.Foot),PlayerKorean);
                    float cap=Mathf.Max(26,menuKey.CalcSize(UiContent(liftKey)).x/menuScale+14),width=cap+menuLabel.CalcSize(UiContent(overpassLiftText)).x/menuScale*.86f+44;
                    UiBox(w*.5f-width*.5f,h-96,width,40,UiPanel,10);
                    UiKey(w*.5f-width*.5f+14,h-88,liftKey,overpassLiftText);
                }
                return;
            }
            if(lidNear>=0&&DrawLids(w,h))return;if(DrawFuelStation(w,h)){DrawCarMark(w,h);return;}
            if(boardWay!=0)return;if(DrawDispatchPrompt(w,h)){DrawCarMark(w,h);return;}if(DrawBusPrompt(w,h)){DrawCarMark(w,h);return;}if(DrawPlaces(w,h)){if(!InShop)DrawCarMark(w,h);return;}
            if(foot.State==FootPlayer.Doing.Upright&&!FootSwapping&&approach<=0&&foot.CanEnter(footWorld))
            {
                string key=menuPadUsed?MenuText.PadButton(gameSettings.PadButton(PadAction.Foot),PlayerKorean):MenuText.KeyLabel(gameSettings.Key(DriveKey.Foot),PlayerKorean),text=PlayerText("FootEnter");
                float cap=Mathf.Max(26,menuKey.CalcSize(UiContent(key)).x/menuScale+14),width=cap+menuLabel.CalcSize(UiContent(text)).x/menuScale*.86f+40;
                UiBox(w*.5f-width*.5f,h-96,width,40,UiPanel,10);UiKey(w*.5f-width*.5f+14,h-88,key,text);
            }
            DrawCarMark(w,h);
        }
        private GUIStyle markDistStyle;
        private GUIStyle MarkDistStyle{get{if(markDistStyle==null){markDistStyle=new GUIStyle(stateLeft){alignment=TextAnchor.MiddleCenter};markDistStyle.fontSize=Math.Max(10,stateLeft.fontSize-2);}return markDistStyle;}}
        // Draws a compact silhouette marker with a small distance label for own car, called taxi, and dispatched tow trucks.
        private void DrawCarMark(float w,float h)
        {
            if(phoneShoots||drivingCamera==null||BusAboard)return;
            float away=CarDistance;
            if(away>=8&&!ownCarAway)DrawVehiclePin(w,h,OwnAt,away,UiMark,0);
            DrawCalledMarks(w,h);
        }
        private void DrawCalledMarks(float w,float h)
        {
            if(phoneShoots||drivingCamera==null||cityLife==null)return;
            var ear=transform.InverseTransformPoint(drivingCamera.transform.position);
            // Called taxi silhouette marker (amber-yellow with roof cap).
            var cab=cityLife.Cab;
            if(cab!=null&&cab.Car!=null&&!cab.Car.Hidden&&!cabAboard)
            {
                var pos=cab.Car.Body.Position;float dist=Vector2.Distance(new Vector2(ear.x,ear.z),new Vector2((float)pos.X,(float)pos.Z));
                if(dist>=4)DrawVehiclePin(w,h,pos,dist,new Color(1f,.78f,.14f),1);
            }
            // Dispatched tow truck silhouette markers (orange-amber with boom).
            for(int i=0;i<cityLife.Units.Count;i++)
            {
                var u=cityLife.Units[i];if(u.Case==null||u.Now==CityLife.Unit.Part.Base||u.Car.Hidden)continue;
                var pos=u.Car.Body.Position;float dist=Vector2.Distance(new Vector2(ear.x,ear.z),new Vector2((float)pos.X,(float)pos.Z));
                if(dist>=4)DrawVehiclePin(w,h,pos,dist,new Color(1f,.52f,.12f),2);
            }
        }
        // kind: 0 = own car, 1 = called taxi, 2 = dispatched tow truck.
        private void DrawVehiclePin(float w,float h,TrafficVector pos,float away,Color tint,int kind)
        {
            var p=drivingCamera.WorldToScreenPoint(transform.TransformPoint(new Vector3((float)pos.X,(float)FootGround(pos.X,pos.Z)+2.15f,(float)pos.Z)));
            float x=p.x/menuScale,y=h-p.y/menuScale;
            if(p.z<0){x=w-x;y=h-70;if(Mathf.Abs(x-w*.5f)<w*.42f)x=x<w*.5f?0:w;}
            x=Mathf.Clamp(x,40,w-40);y=Mathf.Clamp(y,32,h-70);
            string text=gameSettings.Mph?(away*1.0936f>=1000?FormattableString.Invariant($"{away*0.00062137f:F1} mi"):Mathf.RoundToInt(away*1.0936f)+" yd"):(away>=1000?FormattableString.Invariant($"{away/1000f:F1} km"):Mathf.RoundToInt(away)+" m");
            const float boxW=46,boxH=38;
            UiBox(x-boxW*.5f,y-boxH*.5f,boxW,boxH,UiPanel,10);
            DrawCarSilhouette(x,y-7,tint,kind);
            UiLabel(Scaled(x-boxW*.5f,y+4,boxW,14),text,MarkDistStyle,UiText);
        }
        // Minimal crisp side-profile silhouette: sedan (0), taxi with roof sign (1), or tow truck with boom (2).
        private void DrawCarSilhouette(float cx,float cy,Color tint,int kind)
        {
            Color wheel=new Color(.08f,.10f,.12f,.95f);
            if(kind==2)
            {
                // Tow truck: cab on right, flatbed + angled boom on left.
                UiBox(cx-13,cy-1,26,7,tint,2);
                UiBox(cx+1,cy-7,10,7,tint,2);
                UiBox(cx-11,cy-5,9,2.5f,tint,1);
                UiBox(cx-13,cy-8,5,2.5f,tint,1);
            }
            else
            {
                // Sedan / Taxi body + cabin roof.
                UiBox(cx-13,cy-1,26,7,tint,3);
                UiBox(cx-7,cy-6.5f,14,6,tint,3);
                if(kind==1)UiBox(cx-3,cy-9,6,2.5f,tint,1);
            }
            UiBox(cx-10,cy+4,5,5,wheel,2.5f);
            UiBox(cx+5,cy+4,5,5,wheel,2.5f);
        }

        // ---- For checks and pictures ----

        // Part of the menu check: out, a run, a pause, back and in again; then out once more for the way to the main menu.
        private System.Collections.IEnumerator FootCheck(string folder)
        {
            System.Collections.IEnumerator Wait(float seconds){float until=Time.unscaledTime+seconds;while(Time.unscaledTime<until)yield return null;}
            for(float until=Time.unscaledTime+6;Time.unscaledTime<until&&SpatialSpeed>.3f;)yield return null;
            AskFoot();yield return Wait(1.35f);MenuCheckRequire(OnFoot&&boardWay==1,"Getting out of the car");yield return MenuCheckPicture(folder,"09-foot-out");
            for(float until=Time.unscaledTime+6;Time.unscaledTime<until&&boardWay!=0;)yield return null;yield return Wait(.3f);MenuCheckRequire(OnFoot&&boardWay==0&&carPanels.Angle(DriverDoor)<.01f,"Out of the car, door shut");if(!OnFoot)yield break;
            var car=DrivingCenter;var from=foot.Position;yield return MenuCheckPicture(folder,"09-foot");
            footScript=(new TrafficVector(-1,.6).Normalized,true);for(int end=completed+120*3;completed<end;)yield return null;
            MenuCheckRequire((foot.Position-from).Length>9&&foot.Speed>4.5,FormattableString.Invariant($"Runs ({(foot.Position-from).Length:F1} m, {foot.Speed:F1} m/s, from {from.X:F1}:{from.Z:F1} to {foot.Position.X:F1}:{foot.Position.Z:F1})"));yield return MenuCheckPicture(folder,"09-foot-run");
            OpenMenu(MenuPage.Pause);yield return null;yield return null;var still=foot.Position;yield return Wait(.5f);
            MenuCheckRequire((foot.Position-still).Length==0,"Stands still while paused");yield return MenuCheckPicture(folder,"09-foot-pause");MenuCheckPick("Resume");
            for(float until=Time.unscaledTime+20;Time.unscaledTime<until&&!(foot.CanEnter(footWorld)&&foot.Speed<.1);)
            {bool near=foot.CanEnter(footWorld);footScript=(near?default:(FootPlayer.Door(footWorld.Car,1)-foot.Position).Normalized,false);yield return null;}
            MenuCheckRequire(foot.CanEnter(footWorld),"Back at the door");yield return MenuCheckPicture(folder,"09-foot-door");
            footScript=null;AskFoot();for(float until=Time.unscaledTime+9;Time.unscaledTime<until&&OnFoot;)yield return null;yield return Wait(1);
            MenuCheckRequire(!OnFoot&&(DrivingCenter-car).magnitude<.5f&&carPanels.Angle(DriverDoor)<.01f,"In again, the car where it was");yield return MenuCheckPicture(folder,"09-foot-in");
            AskFoot();for(float until=Time.unscaledTime+6;Time.unscaledTime<until&&(boardWay!=0||!OnFoot);)yield return null;MenuCheckRequire(OnFoot,"Out once more");
        }
        private float SpatialSpeed{get{var v=solver.Momentum()/SprungMass;return v.magnitude;}}

        // -vector-foot at=x:z,heading=90,run,yaw=30,pitch=8,zoom=1.5,person=11,down,hud,cycle=4
        // heading and yaw in degrees, 0 is north; cycle shows eight moments of a step at that speed side by side.
        private void FootFromCommandLine(string[] args)
        {
            int index=Array.IndexOf(args,"-vector-foot");if(index<0||index+1>=args.Length)return;
            float Number(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
            if(SpatialSpeed>.2f){PausePreview();for(int i=0;i<2400&&SpatialSpeed>.2f;i++)StepDrivingForSmoke(false,false,true,0);RunPreview();}
            var watch=System.Diagnostics.Stopwatch.StartNew();if(!LeaveCar())throw new InvalidOperationException("No way out of the car");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB FOOT | out after {watch.Elapsed.TotalMilliseconds:F0} ms"));
            footScript=(default,false);float speed=0;double angle=foot.Heading;footOutSince=Time.unscaledTime;
            foreach(string part in args[index+1].Split(','))
            {
                var pair=part.Split('=');string value=pair.Length>1?pair[1]:"";
                switch(pair[0])
                {
                    case "at":var at=value.Split(':');foot.Position=foot.Before=new TrafficVector(Number(at[0]),Number(at[1]));break;
                    case "heading":angle=(90-Number(value))*Math.PI/180;foot.Heading=foot.HeadingBefore=angle;footCamera.Behind(angle);break;
                    case "stand":break;
                    case "enter":boardIn=1;boardWay=-1;boardTime=Number(value);boardHeld=true;boardOff=Vector3.zero;break;
                    case "board":boardIn=0;boardWay=1;boardTime=Number(value);boardHeld=true;boardOff=Vector3.zero;break;
                    case "walk":speed=1;break;
                    case "run":speed=2;break;
                    case "yaw":footCamera.Behind(foot.Heading);footCamera.Turn(Number(value),0);footCamera.Hold=1e6f;break;
                    case "pitch":footCamera.Turn(0,Number(value)-footCamera.Pitch);break;
                    case "zoom":footCamera.Magnify(Mathf.Log(Number(value))/Mathf.Log(.9f));break;
                    case "person":footView.Release();foot.Steps=null;footView=new FootView(CityView.Figures(),int.Parse(value),transform,(name,color)=>MakeMaterial(name,color));break;
                    case "down":foot.Knock(new TrafficVector(Math.Cos(angle),Math.Sin(angle))*3,4);break;
                    case "hud":showDrivingHud=true;break;
                    case "eyes":while(!footCamera.First)footCamera.Next();break;
                    case "cycle":
                        for(int i=0;i<8;i++)footFilm.Add((new FootView(CityView.Figures(),footFigure,transform,(name,color)=>MakeMaterial(name,color)),foot.Position.X+i*1.15,foot.Position.Z,0,i/8.0,Number(value),0,null));
                        foot.Position=foot.Before=foot.Position+new TrafficVector(-4,0);break;
                    // Eight moments of a start, a stop or a turn: film=walk:0:.12, stop:0:.12, run, halt, turn, back; first moment and time between.
                    case "film":
                        var how=value.Split(':');bool fast=how[0]=="run"||how[0]=="halt",ends=how[0]=="stop"||how[0]=="halt";
                        for(int i=0;i<8;i++)
                        {
                            var view=new FootView(CityView.Figures(),footFigure,transform,(name,color)=>MakeMaterial(name,color));var walker=new FootPlayer(default,0){Steps=view.Steps()};var empty=new FootWorld();
                            empty.Gather(default,new FootWorld.Hull{At=new TrafficVector(900,900),HalfLength=2,HalfWidth=1});double until=Number(how[1])+i*Number(how[2])+(ends?2.4:0),turn=how[0]=="turn"?1.5:how[0]=="back"?3.1:0;
                            for(double time=0;time<until;time+=FootPlayer.Dt)walker.Step(ends&&time>=2.4?default:TrafficVector.FromAngle(turn),fast,empty);
                            footFilm.Add((view,foot.Position.X+i*1.15,foot.Position.Z,walker.Heading,walker.Stride,walker.Speed,0,walker.Steps));
                        }
                        foot.Position=foot.Before=foot.Position+new TrafficVector(-4,0);break;
                    default:throw new ArgumentException("Unknown word "+part);
                }
            }
            if(speed>0)footScript=(TrafficVector.FromAngle(angle),speed>1);
        }
    }
}
#endif
