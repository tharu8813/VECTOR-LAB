#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // From one physics tick to what is heard, felt in the pad and written on the screen: all three
    // take the same blow. The place of every sound is worked out here, the sound itself is in DrivingSynth.
    public sealed partial class RefinedSkinPreview
    {
        private readonly DrivingSoundEvents soundEvents=new DrivingSoundEvents();
        private readonly DrivingListener soundListener=new DrivingListener();
        private readonly SoundCaptions soundCaptions=new SoundCaptions();
        private readonly double[] pendingKerb=new double[4];
        private DrivingSynth.Place pendingFrom;
        private float scraping,skidding;
        private long sparksHeard=-1;
        private int windowsGone;
        private Vector3 heardCenter,heardHeading=Vector3.forward,earBefore,lastTickCenter,lastTickVelocity;
        private int tickVelStage;
        private bool heardBefore;
        // How far a side window is let down, 0 to 1: driver's, passenger's, rear left, rear right.
        private float WindowDown(int which)=>controls.Window(which);
        // The hardest wheel blow of the last tick for the motors of the pad.
        private double TickBlow{get{double most=0;for(int i=0;i<soundEvents.Count;i++)most=Math.Max(most,soundEvents[i].Gain);return most;}}
        private void NoteImpact(float gain,Vector3 way)
        {
            if(!(gain>pendingImpact))return;pendingImpact=gain;
            var ahead=DriveForward();ahead.y=0;ahead=ahead.sqrMagnitude>1e-6f?ahead.normalized:Vector3.forward;way.y=0;way=way.sqrMagnitude>1e-6f?way.normalized:Vector3.zero;
            pendingFrom=new DrivingSynth.Place(Vector3.Dot(way,new Vector3(ahead.z,0,-ahead.x))*.95,Vector3.Dot(way,ahead)*2.1);
        }
        // After every tick with what hit the car in it.
        private void HearTick(int gearBefore,long hitsBefore,Vector3 impulseBefore,Vector3 groundBefore,Vector3 hub)
        {
            pendingShift|=gearBefore!=powertrain.Gear;
            // What stood in the way is on the side the car was pushed away from.
            var box=solver.BoxContactImpulse-impulseBefore;float wheel=hub.magnitude;
            if(solver.BoxContactImpulseCount>hitsBefore||wheel>0)NoteImpact(RefinedDrivingSound.ImpactGain(box.magnitude+wheel),(box+hub)*-1);
            // Catch sudden horizontal velocity jolts (e.g. colliding with civilian traffic or barriers) even when single-tick box impulse is spread out.
            if(spatialSession!=null)
            {
                var pos=spatialSession.Center;pos.y=0;
                if(tickVelStage>0)
                {
                    var delta=pos-lastTickCenter;
                    if(delta.sqrMagnitude<25f)
                    {
                        var vel=delta*(1f/RefinedSpatialDrivingSession.Dt);
                        if(tickVelStage>1)
                        {
                            var dv=vel-lastTickVelocity;float jolt=dv.magnitude;
                            if(jolt>.55f)NoteImpact(RefinedDrivingSound.ImpactGain(jolt*1500f*.35f),-dv);
                        }
                        lastTickVelocity=vel;tickVelStage=2;
                    }
                    else tickVelStage=1;
                }
                else tickVelStage=1;
                lastTickCenter=pos;
            }
            // A pole that comes down rings, fainter from further away.
            if(cityLife!=null&&cityLife.Poles.Clang>0)
            {
                var from=cityLife.Poles.ClangAt-spatialSession.Center;float blow=cityLife.Poles.TakeClang();
                NoteImpact(RefinedDrivingSound.ImpactGain(blow*2)*Mathf.Clamp01(8/(8+from.magnitude)),from);
            }
            // Ignore ordinary small resting support impulses.
            float ground=(solver.PlaneContactImpulse-groundBefore).magnitude;if(ground>180f)NoteImpact(RefinedDrivingSound.ImpactGain(ground)*.6f,Vector3.zero);
            // A wheel that hits a post is heard as that hit already.
            if(wheel<=0)for(int i=0;i<soundEvents.Count;i++)
            {
                var b=soundEvents[i];pendingKerb[b.Wheel]=Math.Max(pendingKerb[b.Wheel],b.Gain);
                if(soundRecorder==null)continue;if(b.Gain>.2)kerbBlows++;
                Debug.Log(FormattableString.Invariant($"VECTOR LAB BLOW | tick {b.Tick} wheel {b.Wheel} {b.Impulse:F1} N s, gain {b.Gain:F2}, {DrivingForwardSpeed:F1} m/s, steering {spatialSession.LastForceFeedback.Road:F2} N m, heard so far {soundRecorder.Samples/Math.Max(1,soundRecorder.Channels)/(double)soundRecorder.Rate:F3} s"));
            }
        }
        // With -vector-sound-kerb a recorded drive through the town drifts to the right until two wheels have met the kerb, then returns.
        private static readonly bool kerbDrive=Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-sound-kerb")>=0;
        private int kerbBlows;private float kerbAim,kerbTime;
        private float KerbAim(float time)
        {
            if(!kerbDrive)return 0;float dt=time-kerbTime;kerbTime=time;
            kerbAim=time>5&&kerbBlows<2?Mathf.Min(6,kerbAim+.8f*dt):Mathf.Max(0,kerbAim-.8f*dt);return kerbAim;
        }
        private void ForgetSounds(){pendingImpact=0;pendingFrom=default;pendingShift=false;Array.Clear(pendingKerb,0,4);}
        private void ResetSounds()
        {ForgetSounds();soundEvents.Reset();soundListener.Reset();soundCaptions.Clear();tireSoundGain=scraping=skidding=0;sparksHeard=-1;windowsGone=0;heardBefore=false;tickVelStage=0;}
        private void UpdateDrivingAudio()
        {
            float dt=Time.unscaledDeltaTime;bool going=running&&!failed&&solver!=null;
            if(!going){drivingAudio?.Stop();ForgetSounds();heardBefore=false;chimes.Reset();return;}
            var heard=default(DrivingSoundScene);heard.Contact=1;DrivingEffectsSlot.Current?.Listen(ref heard);
            // Sparks per second tell how hard metal rubs along a wall or the road.
            float rubbing=sparksHeard<0||heard.Sparks<sparksHeard||dt<=0?0:Mathf.Clamp01((heard.Sparks-sparksHeard)/dt/1400);sparksHeard=heard.Sparks;
            scraping=Mathf.Lerp(scraping,rubbing,RefinedDrivingHandling.Blend(rubbing>scraping?22:7,dt));
            Warn(dt);
            if(drivingAudio!=null&&!soundMuted&&(!scriptedDrive||soundRecorder!=null))
            {
                var state=new DrivingSynth.State{Rpm=powertrain.EngineRpm,Load=powertrain.Shifting?.08:Math.Max(lastThrottle,lastReverse),Speed=DrivingForwardSpeed,Slide=heard.Slide,Contact=heard.Contact,
                    Surface=heard.Surface,Scrape=scraping,Rain=RainHeard,Wet=InTunnelNow?0:weather.Film,Horn=(controls.Horn||chimes.AlarmHorn)&&(electrics==null||electrics.HornSounds)?1:0,Fire=heard.Fire,Away=RefinedDrivingAudio.Away(CarDistance),Inside=InDriverSeat?1:0,Radio=radio.Speaking||tv.Speaking?RadioVolume:0};if(tv.Speaking)drivingAudio.Station=tv.Read;else drivingAudio.Station=radio.Read;
                if(spatialSession!=null){state.Wheels=true;for(int i=0;i<4;i++){state.SlideAt[i]=soundEvents.Slide[i];state.ContactAt[i]=soundEvents.Contact[i];}}
                if(CityActive&&!Below&&!Riding)
                {
                    var p=DrawnPlace;double h=hour;
                    double night=h<5.5||h>20.5?1:h<7?(7-h)/1.5:h>18.5?(h-18.5)/2:0;
                    double coast=p.X<-1200?Math.Min(1,(-1200-p.X)/600):0;
                    double rural=p.X>2500?Math.Min(1,(p.X-2500)/500):0;
                    bool park=SpatialCityHill.Here&&SpatialCityHill.Rise(p.X,p.Z)>8;
                    state.Night=night;state.Coast=coast;state.Nature=Math.Max(rural,park?.75:0);
                    state.City=Math.Max(0,1-Math.Max(coast,rural))*(park?.35:1);
                }
                OpenWindows(ref state);PlaceEars(ref state,dt);
                if(CityActive&&!Below&&!Riding)
                {
                    double outside=(1-state.Tunnel)*(OnFoot&&UnderRoof?.15:1);
                    state.City*=outside;state.Nature*=outside;state.Coast*=outside;
                    if(!OnFoot||InTunnelNow)
                    {
                        state.Rain=weather.Rain*(.12+.88*(1-state.Tunnel));
                        state.Wet=weather.Film*(1-state.Tunnel);
                    }
                }
                for(int i=0;i<4;i++)if(pendingKerb[i]>0)drivingAudio.Kerb(i,pendingKerb[i]);
                drivingAudio.Impact(pendingImpact,pendingFrom);
                if(soundRecorder!=null&&(pendingImpact>0||Array.Exists(pendingKerb,x=>x>0)))
                    Debug.Log(FormattableString.Invariant($"VECTOR LAB HEARD | kerb {pendingKerb[0]:F2} {pendingKerb[1]:F2} {pendingKerb[2]:F2} {pendingKerb[3]:F2}, hit {pendingImpact:F2} from {pendingFrom.Right:F1} {pendingFrom.Ahead:F1} | ears {state.HeadRight:F2} {state.HeadUp:F2} {state.HeadAhead:F2}, look {state.Look:F2}, walls {state.WallLeft:F1} {state.WallRight:F1}"));
                drivingAudio.Update(true,state,heard,pendingShift,dt,controls,powertrain.Lever,spatialParkingBrake);
            }
            else drivingAudio?.Stop();
            UpdateCityAudio(dt);
            Caption(heard,dt);ForgetSounds();
        }
        private readonly CarChimes chimes=new CarChimes();
        private readonly ParkingSensors sensors=new ParkingSensors();
        private readonly System.Collections.Generic.List<VectorLab.Game.Menu.DrivingNotices.Notice> chimeNotices=new System.Collections.Generic.List<VectorLab.Game.Menu.DrivingNotices.Notice>();
        private readonly int[] sensorIds=new int[16];
        private bool alarmLamps;
        // What the car tells its driver by sound.
        private void Warn(float dt)
        {
            if(spatialSession==null)return;
            var s=new CarChimes.Seen{Ignition=controls.Ignition,EngineOn=controls.EngineOn,Reverse=powertrain.Gear<0,Drive=powertrain.Gear>0,ParkingBrake=spatialParkingBrake&&!handBrake.Pulled,LampsOn=controls.Lamps!=CarControls.Beam.Off,
                LowFuel=fuel.Litres<FuelTank.Low,Boarded=!OnFoot,Speed=DrivingForwardSpeed,Blow=pendingImpact};
            if(carPanels!=null)for(int i=2;i<carPanels.Count&&i<6;i++)s.DoorOpen|=carPanels[i]!=CarPanels.State.Loose&&carPanels.Angle(i)>.06f;
            VectorLab.Game.Menu.DrivingNotices.Collect(spatialSession,false,0,RefinedDrivingPowertrain.ShiftDecision.None,chimeNotices,64);
            foreach(var n in chimeNotices)if(VectorLab.Game.Menu.DrivingNotices.Damage(n)){if(VectorLab.Game.Menu.DrivingNotices.Serious(n))s.Grave|=1L<<(int)n;else s.Slight|=1L<<(int)n;}
            FeelAround();s.Rear=sensors.Rear;s.Front=sensors.Front;s.RearSide=sensors.RearSide;s.FrontSide=sensors.FrontSide;s.HitIn=HitIn();
            chimes.Step(dt,s);
            if(drivingAudio!=null&&!soundMuted&&(!scriptedDrive||soundRecorder!=null))
            {
                float volume=gameSettings!=null?gameSettings.Chimes:1;bool inside=InDriverSeat;
                foreach(var tone in chimes.Now)drivingAudio.Say(tone,volume,inside,OnFoot);
            }
            // The lamps of the alarm flash with it and end with it.
            if(chimes.Alarm!=alarmLamps){alarmLamps=chimes.Alarm;if(controls.Hazards!=alarmLamps)controls.ToggleHazards();}
        }
        private void FeelAround()
        {
            var center=DrivingCenter;var ahead=DriveForward();ahead.y=0;ahead=ahead.sqrMagnitude>1e-6f?ahead.normalized:Vector3.forward;
            // The ends of the car as they are now, dented or not; parts that flew off do not count.
            float front=1.5f,rear=1.5f;for(int i=0;i<solver.NodeCount;i++){float z=Vector3.Dot(solver.Position(i)-center,ahead);if(z<2.7f)front=Mathf.Max(front,z);if(z>-2.9f)rear=Mathf.Max(rear,-z);}
            sensors.Begin(center,ahead,front,rear,center.y-.5f);if(Math.Abs(DrivingForwardSpeed)>4)return;
            var field=spatialSession.ObstacleField;
            if(field!=null){int count=field.Select(center.x,center.z,5,sensorIds);for(int i=0;i<count;i++){var b=field.Box(sensorIds[i]);sensors.Box(b.Min,b.Max);}}
            else if(track?.Obstacles!=null)foreach(var b in track.Obstacles)sensors.Box(b.Min,b.Max);
            if(cityLife==null)return;
            foreach(var car in cityLife.Cars){var p=new Vector3((float)car.Body.Position.X,0,(float)car.Body.Position.Z);if((p-center).sqrMagnitude<90)sensors.Turned(p,new Vector3((float)car.Body.Forward.X,0,(float)car.Body.Forward.Z),(float)car.Body.Length*.5f,(float)car.Body.Width*.5f);}
            foreach(var who in cityLife.People){var p=new Vector3((float)who.Position.X,0,(float)who.Position.Z);if((p-center).sqrMagnitude<40)sensors.Turned(p,Vector3.forward,.22f,.22f);}
        }
        // Seconds until this car would run into the one ahead, on the way it is turning now.
        private double HitIn()
        {
            double least=99,v=DrivingForwardSpeed;if(cityLife==null||v<5)return least;
            var center=DrivingCenter;var ahead=DriveForward();ahead.y=0;ahead=ahead.normalized;var right=new Vector3(ahead.z,0,-ahead.x);double bend=.5*Math.Tan(spatialSession.Steering*Math.PI/180)/2.8;
            foreach(var car in cityLife.Cars)
            {
                var d=new Vector3((float)car.Body.Position.X-center.x,0,(float)car.Body.Position.Z-center.z);double far=Vector3.Dot(d,ahead);if(far<2||far>45)continue;
                if(Math.Abs(Vector3.Dot(d,right)-bend*far*far)>1.35)continue;var f=car.Body.Forward;double own=car.Body.Speed*(f.X*ahead.x+f.Z*ahead.z),closing=v-own;
                if(closing>3)least=Math.Min(least,Math.Max(0,far-4.7)/closing);
            }
            return least;
        }
        // Shut unless let down or broken; without its windscreen a car is open to both sides.
        private void OpenWindows(ref DrivingSynth.State state)
        {
            state.OpenLeft=Math.Max(WindowDown(0),.6*WindowDown(2));state.OpenRight=Math.Max(WindowDown(1),.6*WindowDown(3));
            var effects=DrivingEffectsSlot.Current;var panes=carView?.Model?.Windows;if(effects==null||panes==null)return;
            for(int i=0;i<panes.Length;i++)
            {
                if(effects.WindowState(i,out _,out _)<2)continue;
                float x=0,z=0;foreach(var c in panes[i].Corners){x+=c.x*.25f;z+=c.z*.25f;}
                if(Mathf.Abs(x)<.3f){state.OpenLeft=Math.Max(state.OpenLeft,.7);state.OpenRight=Math.Max(state.OpenRight,.7);}
                else if(x<0)state.OpenLeft=Math.Max(state.OpenLeft,z<-.3f?.6:1);else state.OpenRight=Math.Max(state.OpenRight,z<-.3f?.6:1);
            }
        }
        // The camera is still where the last frame left it, so it is set against the car of that frame.
        private void PlaceEars(ref DrivingSynth.State state,float dt)
        {
            var center=spatialPoseInterpolated?spatialSnapshots.Center(spatialRenderAlpha):DrivingCenter;var ahead=spatialPoseInterpolated?spatialSnapshots.Heading(spatialRenderAlpha):DriveForward();
            ahead.y=0;ahead=ahead.sqrMagnitude>1e-6f?ahead.normalized:Vector3.forward;
            if(!heardBefore||drivingCamera==null){heardBefore=true;heardCenter=center;heardHeading=ahead;}
            if(drivingCamera!=null)
            {
                var away=transform.InverseTransformPoint(drivingCamera.transform.position)-heardCenter;var look=transform.InverseTransformDirection(drivingCamera.transform.forward);var side=new Vector3(heardHeading.z,0,-heardHeading.x);
                state.HeadRight=Vector3.Dot(away,side);state.HeadAhead=Vector3.Dot(away,heardHeading);state.HeadUp=away.y;
                state.Look=Math.Atan2(Vector3.Dot(look,side),Vector3.Dot(look,heardHeading));
                var right=new Vector3(ahead.z,0,-ahead.x);var ear=center+right*(float)state.HeadRight+ahead*(float)state.HeadAhead+Vector3.up*away.y;
                // A cut to another camera is no movement.
                var going=dt>1e-4f&&(ear-earBefore).magnitude<120*dt?(ear-earBefore)*(1/dt):Vector3.zero;earBefore=ear;
                soundListener.Surround(ref state,cityLife,track?.Obstacles,ear,going,center,ahead);
            }
            heardCenter=center;heardHeading=ahead;
        }
        private void Caption(in DrivingSoundScene heard,float dt)
        {
            soundCaptions.Pass(dt);int gone=heard.CrackedWindows+2*heard.BrokenWindows;
            if(gameSettings!=null&&gameSettings.Captions)
            {
                for(int i=0;i<4;i++)if(pendingKerb[i]>=SoundCaptions.KerbGain)soundCaptions.Hear(SoundCaptions.Sound.Kerb,i);
                if(pendingImpact>.1f)soundCaptions.Hear(pendingImpact>=RefinedDrivingSound.CrashGain?SoundCaptions.Sound.Crash:SoundCaptions.Sound.Knock,
                    Math.Abs(pendingFrom.Right)+Math.Abs(pendingFrom.Ahead)<.1?-1:SoundCaptions.Quarter(pendingFrom.Right/.95,pendingFrom.Ahead/2.1));
                if(gone>windowsGone)soundCaptions.Hear(SoundCaptions.Sound.Glass);
                double slide=0;for(int i=0;i<4;i++)slide=Math.Max(slide,soundEvents.Slide[i]*soundEvents.Contact[i]);
                skidding=slide>.45&&Mathf.Abs(DrivingForwardSpeed)>3?skidding+dt:0;
                if(skidding>.25f&&heard.Surface==0)soundCaptions.Hear(SoundCaptions.Sound.Skid,seconds:SoundCaptions.HoldSeconds);
                if(scraping>.12f)soundCaptions.Hear(SoundCaptions.Sound.Scrape,seconds:SoundCaptions.HoldSeconds);
                if(heard.Fire>.05f)soundCaptions.Hear(SoundCaptions.Sound.Fire,seconds:SoundCaptions.HoldSeconds);
            }
            else soundCaptions.Clear();
            windowsGone=gone;
        }
        // At the lower left, above the picture of the damage: clear of the car and of the instruments. Newest at the bottom.
        private void DrawCaptions(float left,float foot)
        {
            for(int i=soundCaptions.Shown.Count-1;i>=0;i--)
            {
                string text=PlayerText(soundCaptions.Shown[i].Text);float width=menuLabel.CalcSize(UiContent(text)).x/menuScale+58;
                UiBox(left,foot-34,width,34,new Color(0,0,0,.78f),6);UiPicture(UiIcon.Sound,left+12,foot-27,20,UiMark);
                UiLabel(Scaled(left+40,foot-34,width-46,33),text,menuLabel,UiText);foot-=38;
            }
        }
    }
}
#endif
