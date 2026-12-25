using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // One blow, told four ways: wheels of one side meet a kerb, and the wheel, the body, the sound,
    // the motors of the pad and the steering torque are written down for the same ticks.
    public static class DrivingSoundEventChecks
    {
        private const int Rate=48000,PerTick=Rate/120;
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private sealed class Told
        {
            public readonly StringBuilder Csv=new StringBuilder();public readonly int[] First={-1,-1,-1,-1},Hits=new int[4];public readonly double[] At=new double[4],Hardest=new double[4];
            // Of the front blow: ears, first sample, motors and steering before and after.
            public double Left,Right,RumbleBefore,RumbleAt,RumbleMost,Kick,TorqueMost,SlewMost,EyeMost,BodyMost,BodyLift;public int Onset=-1;public int BodyTick=-1;public double Wheelbase;
        }
        // side -1 left, 1 right, 0 no kerb.
        private static Told Drive(int side)
        {
            void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Kerb on side "+side+": "+message);}
            var terrain=side==0?new SpatialTerrain(new SpatialTerrain.Ramp[0]):new SpatialTerrain(new[]{new SpatialTerrain.Ramp(side*3.1,2,24,.10,.15,3,.15)});
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedSpatialRoad(terrain),car:CarSpec.Gourami);s.RoadHandling=true;
            var events=new DrivingSoundEvents();var rumble=new SpatialGamepadRumble();var shake=new CameraShake();var told=new Told();
            // The same drive with and without the blows: what is left between them is the blow.
            var with=new DrivingSynth(Rate);var without=new DrivingSynth(Rate);var a=new float[PerTick*2];var b=new float[PerTick*2];var thump=RefinedDrivingSound.Generate(RefinedDrivingSound.Kind.Kerb);
            told.Csv.AppendLine("tick,speed_m_s,wheel_struck,impulse_N_s,hub_up_FL,hub_up_FR,hub_up_RL,hub_up_RR,load_FL,load_FR,load_RL,load_RR,body_up_m_s,eye_up_m_s,sound_left,sound_right,sound_first_ms,rumble_low,rumble_high,ffb_road_Nm,ffb_out_Nm");
            double torque=0,rest=0,eyeBefore=0,bodyBefore=0;Vector3 shift=default;int front=side<0?0:1;
            for(int i=0;i<900;i++)
            {
                var tick=s.Step(new RefinedSpatialDrivingSession.Input(s.ForwardSpeed<9?.8f:0,0,0,0));events.Step(s);
                double hardest=0;int struck=-1;for(int n=0;n<events.Count;n++){var x=events[n];told.Hits[x.Wheel]++;told.Hardest[x.Wheel]=Math.Max(told.Hardest[x.Wheel],x.Impulse);if(x.Gain>hardest){hardest=x.Gain;struck=x.Wheel;}
                    if(told.First[x.Wheel]<0){told.First[x.Wheel]=i;told.At[x.Wheel]=s.Center.z;}}
                var state=new DrivingSynth.State{Active=true,Rpm=s.Powertrain.EngineRpm,Load=.1,Speed=s.ForwardSpeed,Cylinders=6,Inside=1,Wheels=true,HeadRight=-.36,HeadUp=1.1,HeadAhead=-.12};for(int w=0;w<4;w++){state.SlideAt[w]=events.Slide[w];state.ContactAt[w]=events.Contact[w];}
                with.Set(state);without.Set(state);for(int n=0;n<events.Count;n++)with.Strike(thump,events[n].Gain*.8,1,DrivingSynth.Wheel(events[n].Wheel),through:.6);
                with.Fill(a,2);without.Fill(b,2);double l=0,r=0;int onset=-1;for(int k=0;k<PerTick;k++){double x=a[2*k]-b[2*k],y=a[2*k+1]-b[2*k+1];l+=x*x;r+=y*y;if(onset<0&&Math.Abs(x)+Math.Abs(y)>2e-4)onset=k;}
                l=Math.Sqrt(l/PerTick);r=Math.Sqrt(r/PerTick);
                double before=rumble.Current.Low;var level=rumble.Step(1/120.0,new SpatialGamepadRumble.Input(s.ForwardSpeed,RefinedDrivingSound.TireGain(tick.TireLoss,1/120.0,s.ForwardSpeed),0,tick.MeanLoads.Front,tick.MeanLoads.Rear,tick.FrontLeftCurbImpulse+tick.FrontRightCurbImpulse,tick.AbsWheelMask!=0,hardest));
                var body=s.Rig.Solver;var v=(body.Velocity(14)+body.Velocity(15))*.5f;shake.Step(v,s.Heading,1/120f);var now=shake.At(1,1).Shift;double eye=v.y+(now.y-shift.y)*120;shift=now;
                var feel=s.LastForceFeedback;
                if(i>200)
                {
                    told.EyeMost=Math.Max(told.EyeMost,Math.Abs(eye-eyeBefore));told.BodyMost=Math.Max(told.BodyMost,Math.Abs(v.y-bodyBefore));told.TorqueMost=Math.Max(told.TorqueMost,Math.Abs(feel.Filtered));told.SlewMost=Math.Max(told.SlewMost,Math.Abs(feel.Filtered-torque)*120);told.RumbleMost=Math.Max(told.RumbleMost,Math.Max(level.Low,level.High));
                    if(told.First[front]==i&&side!=0){told.Onset=onset;told.RumbleBefore=before;told.RumbleAt=level.Low;}
                    if(side!=0&&told.First[front]>=0&&i-told.First[front]<24)
                    {
                        told.Left+=l*l;told.Right+=r*r;if(Math.Abs(feel.Road)>Math.Abs(told.Kick))told.Kick=feel.Road;
                        told.BodyLift=Math.Max(told.BodyLift,v.y);if(told.BodyTick<0&&Math.Abs(v.y-rest)>.02)told.BodyTick=i;
                    }
                    else if(told.First[front]<0)rest=v.y;
                }
                eyeBefore=eye;bodyBefore=v.y;torque=feel.Filtered;
                told.Csv.AppendLine(F($"{s.Ticks},{s.ForwardSpeed:F3},{struck},{(struck<0?0:events.Jolt[struck]):F2},{s.Rig.HubVelocity(RefinedSuspensionSupport.Corner.FrontLeft).y:F4},{s.Rig.HubVelocity(RefinedSuspensionSupport.Corner.FrontRight).y:F4},{s.Rig.HubVelocity(RefinedSuspensionSupport.Corner.RearLeft).y:F4},{s.Rig.HubVelocity(RefinedSuspensionSupport.Corner.RearRight).y:F4},{tick.MeanLoads.FrontLeft:F0},{tick.MeanLoads.FrontRight:F0},{tick.MeanLoads.RearLeft:F0},{tick.MeanLoads.RearRight:F0},{v.y:F4},{eye:F4},{l:F5},{r:F5},{(onset<0?-1:onset*1000.0/Rate):F2},{level.Low:F3},{level.High:F3},{feel.Road:F4},{feel.Filtered:F4}"));
            }
            told.Wheelbase=(s.Rig.HubPosition(RefinedSuspensionSupport.Corner.FrontLeft)-s.Rig.HubPosition(RefinedSuspensionSupport.Corner.RearLeft)).magnitude;
            Require(told.TorqueMost<=SpatialForceFeedback.MaximumTorque+1e-9&&told.SlewMost<=SpatialForceFeedback.MaxSlew+.02&&told.RumbleMost<=1,F($"Limits of the feedback stay: {told.TorqueMost:F2} N m, {told.SlewMost:F1} N m/s, motors {told.RumbleMost:F2}"));
            return told;
        }
        public static void Kerb()
        {
            void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("One-sided kerb: "+message);}
            var runs=new Told[3];System.Threading.Tasks.Parallel.For(0,3,k=>runs[k]=Drive(k-1));Directory.CreateDirectory("Logs/ResearchHarness");
            for(int k=0;k<3;k++)File.WriteAllText("Logs/ResearchHarness/kerb-"+(k==0?"left":k==1?"none":"right")+".csv",runs[k].Csv.ToString());
            string all="";
            for(int side=-1;side<=1;side+=2)
            {
                var t=runs[side+1];int f=side<0?0:1,r=f+2,other=1-f;string name=side<0?"left":"right";
                Require(t.Hits[f]>0&&t.Hits[r]>0&&t.Hits[other]==0&&t.Hits[other+2]==0,F($"Only the {name} wheels are struck: {t.Hits[0]} {t.Hits[1]} {t.Hits[2]} {t.Hits[3]}"));
                Require(Math.Abs(t.At[r]-t.At[f]-t.Wheelbase)<.25,F($"The rear wheel follows one wheelbase later: {t.At[r]-t.At[f]:F2} m, {t.Wheelbase:F2}"));
                Require(t.Onset>=0&&t.Onset<PerTick,F($"The sound begins in the tick of the blow, after {t.Onset*1000.0/Rate:F2} ms"));
                double near=Math.Sqrt(side<0?t.Left:t.Right),far=Math.Sqrt(side<0?t.Right:t.Left);
                Require(t.RumbleAt>t.RumbleBefore+.15,F($"The motors answer in the same tick: {t.RumbleBefore:F2} to {t.RumbleAt:F2}"));
                Require(Math.Abs(t.Kick)>.05,F($"The steering is kicked: {t.Kick:F3} N m"));
                Require(t.BodyTick>=t.First[f]&&t.BodyTick-t.First[f]<12&&t.BodyLift>.02,F($"The body follows its wheel: {t.BodyTick-t.First[f]} ticks, {t.BodyLift:F2} m/s"));
                // The head hangs in the seat: a blow reaches it once, through the body, and never larger than there.
                Require(t.EyeMost<1.02*t.BodyMost,F($"No second blow for the view: {t.EyeMost:F4} m/s in a tick, body {t.BodyMost:F4}"));
                all+=F($" | {name}: tick {t.First[f]} front {t.Hardest[f]:F0} N s, rear {t.First[r]-t.First[f]} ticks later {t.Hardest[r]:F0} N s; sound after {t.Onset*1000.0/Rate:F2} ms, near ear +{20*Math.Log10(near/far):F1} dB; motors {t.RumbleBefore:F2}>{t.RumbleAt:F2}; steering {t.Kick:+0.000;-0.000} N m; body after {(t.BodyTick-t.First[f])*1000/120.0:F0} ms, eye/body {t.EyeMost/t.BodyMost:F2}");
            }
            // The driver sits on the left: the left wheel is almost ahead of him, the right one clearly to the right.
            double turn=10*Math.Log10(runs[0].Left/runs[0].Right*runs[2].Right/runs[2].Left);Require(runs[2].Right>runs[2].Left&&turn>1.5,F($"The two sides sound {turn:F1} dB apart"));all+=F($" | sides {turn:F1} dB apart for the driver");
            Require(runs[0].Kick*runs[2].Kick<0,"The steering is kicked the other way from the other side");
            Require(runs[1].Hits[0]+runs[1].Hits[1]+runs[1].Hits[2]+runs[1].Hits[3]==0,"No blows on a flat road");
            Debug.Log("VECTOR LAB ONE-SIDED KERB PASS"+all+" | Logs/ResearchHarness/kerb-*.csv");
        }
        public static void Captions()
        {
            void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Sound captions: "+message);}
            var c=new SoundCaptions();c.Hear(SoundCaptions.Sound.Kerb,0);c.Pass(.3);c.Hear(SoundCaptions.Sound.Kerb,2);Require(c.Shown.Count==2&&c.Shown[0].Text=="Caption.Kerb.0"&&c.Shown[1].Text=="Caption.Kerb.2","One line for each wheel");
            c.Hear(SoundCaptions.Sound.Kerb,0);Require(c.Shown.Count==2,"The same wheel again is the same line");
            c.Hear(SoundCaptions.Sound.Crash,1);Require(c.Shown.Count==1&&c.Shown[0].Text=="Caption.Crash.1","A crash comes before knocks");c.Hear(SoundCaptions.Sound.Knock,1);Require(c.Shown.Count==1,"No knock beside a crash");
            c.Hear(SoundCaptions.Sound.Glass);c.Hear(SoundCaptions.Sound.Skid,seconds:.6);c.Hear(SoundCaptions.Sound.Scrape,seconds:.6);Require(c.Shown.Count==SoundCaptions.Most&&c.Shown[2].Sound==SoundCaptions.Sound.Scrape,"Never more than fits");
            for(int i=0;i<10;i++)c.Pass(.1);Require(c.Shown.Count==1&&c.Shown[0].Text=="Caption.Glass","Lasting sounds go when they end");for(int i=0;i<30;i++)c.Pass(.1);Require(c.Shown.Count==0,"All gone");
            Require(SoundCaptions.Quarter(0,2)==0&&SoundCaptions.Quarter(1,0)==1&&SoundCaptions.Quarter(.2,-2)==2&&SoundCaptions.Quarter(-1,.3)==3,"Sides of the car");
            foreach(SoundCaptions.Sound sound in Enum.GetValues(typeof(SoundCaptions.Sound)))for(int w=-1;w<4;w++)
            {
                bool placed=sound==SoundCaptions.Sound.Kerb||sound==SoundCaptions.Sound.Knock||sound==SoundCaptions.Sound.Crash;if(w>=0!=placed&&!(w<0&&sound!=SoundCaptions.Sound.Kerb))continue;
                string id=new SoundCaptions.Line{Sound=sound,Where=w}.Text;foreach(bool korean in new[]{true,false})Require(MenuText.Get(id,korean)!=id&&MenuText.Get(id,korean)!="","Words for "+id);
            }
            Debug.Log("VECTOR LAB SOUND CAPTIONS PASS");
        }
    }
}
