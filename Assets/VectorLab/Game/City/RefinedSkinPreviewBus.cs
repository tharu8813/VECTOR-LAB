#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The player in the bus: in at the front door, a seat or a place at a pole, the button for the next stop, out at the rear
    // door. One sees it from outside, from behind and above the bus, and turns round it as one likes; the view key leads through
    // three distances to their own eyes at the window, as on foot. While they are in it they are told in the numbers of the bus: x to its right, z ahead, as in the trains.
    public sealed partial class RefinedSkinPreview
    {
        private enum BusPart { In, There, Out }
        private CityLife.BusRun busRide;private BusPart busPart;
        private readonly List<Vector2> busWay=new List<Vector2>();
        private double busSeat,busPace;private float busPress=-1;private Vector2 busPlace;private bool busSits,busSaid;private int busNext=-1;
        private BusStops.Stop busStopMenuStop;private int busStopPick;
        private bool BusAboard=>busRide!=null;
        private void SyncBusStopSelection(BusStops.Stop stop)
        {
            if(stop==busStopMenuStop)return;
            busStopMenuStop=stop;busStopPick=0;
            if(stop==null||stop.Lines.Count<=1||cityLife==null)return;
            // Default to the bus line arriving soonest at this stop.
            double bestDue=double.PositiveInfinity;
            for(int i=0;i<stop.Lines.Count;i++)
            {
                int id=stop.Lines[i];if(id<0||id>=BusStops.Lines.Length)continue;
                var l=BusStops.Lines[id];double due=cityLife.Due(l,l.Index(stop),out _);
                double score=due<0?-1:due;
                if(score<bestDue){bestDue=score;busStopPick=i;}
            }
        }
        private BusStops.Line SelectedBusStopLine(BusStops.Stop stop)
        {
            if(stop==null||stop.Lines.Count==0)return null;
            SyncBusStopSelection(stop);
            int idx=Mathf.Clamp(busStopPick,0,stop.Lines.Count-1);
            int lineId=stop.Lines[idx];
            return lineId>=0&&lineId<BusStops.Lines.Length?BusStops.Lines[lineId]:null;
        }
        // How they looked before they got in, and how far the picture is from the bus just now, a share of what it could be.
        private bool busEyes;private float busFree=1,busLeaf=1;
        // The bus whose front door stands open before them.
        private CityLife.BusRun BusDoor()
        {
            if(cityLife==null||foot==null||BusAboard||Riding||Below)return null;
            foreach(var r in cityLife.BusRuns)if(r.Open&&r.Free>0&&(CityLife.At(r.Car,BusModel.Half+.6,BusStops.Front)-foot.Position).Length<1.35)return r;return null;
        }
        // Once a frame on foot, before everything else there is to do. True when it was for the bus.
        private bool UpdateBus(bool pressed)
        {
            if(!BusAboard)
            {
                SyncBusStopSelection(PlayerBusStop());
                if(!pressed||foot.State!=FootPlayer.Doing.Upright||trayAt==TrayAt.Hands||cartOut||PlacesHold)return false;var run=BusDoor();if(run==null)return false;GetOn(run);return true;
            }
            bool wants=footWish.Length>.4;footWish=default;footRun=false;var bus=busRide;
            if(busPart==BusPart.There)
            {
                if(bus.Standing&&bus.Rear>.9&&!bus.Shuts&&(pressed||wants))GetOff();else if(pressed)RingBus();
                // A crash: everybody has to get out.
                else if(bus.Car.Loose&&bus.Car.Rest>1.2&&bus.Rear>.9)GetOff();
            }
            return true;
        }
        private void RingBus()
        {
            if(!BusAboard||busPart!=BusPart.There||busPress>=0)return;if(busRide.Standing){Toast(UiIcon.Mark,Say("문이 열려 있으니 내릴 수 있습니다","The doors are open"));return;}
            if(busRide.Bell){Toast(UiIcon.Mark,Say("이미 하차벨이 눌렸습니다","Somebody has already rung"));return;}busPress=0;
        }
        private static double TurnIn(CityLife.BusRun run)=>Math.PI/2-run.Car.Body.Heading;
        private void GetOn(CityLife.BusRun run)
        {
            var body=run.Car.Body;var d=foot.Position-body.Position;var f=TrafficVector.FromAngle(body.Heading);var at=new TrafficVector(-TrafficVector.Dot(d,f.Left),TrafficVector.Dot(d,f));double by=TurnIn(run);
            ReleasePlaces();foot.Steps?.Release();foot.Steps=null;busRide=run;busPart=BusPart.In;run.Player=true;busSeat=0;busPace=foot.Speed;busPress=-1;busSaid=false;busNext=run.Next;
            foot.Position=foot.Before=at;foot.Velocity=default;foot.Heading=foot.HeadingBefore=Math.IEEERemainder(foot.Heading+by,2*Math.PI);footCamera.Yaw-=(float)(by*180/Math.PI);
            // The free seat nearest to the front, else a place to stand.
            run.PlayerSeat=-1;for(int i=0;i<run.Seats.Length&&run.PlayerSeat<0;i++)if(run.Seats[i]==null&&BusModel.Seats[i].X>0)run.PlayerSeat=i;for(int i=0;i<run.Seats.Length&&run.PlayerSeat<0;i++)if(run.Seats[i]==null)run.PlayerSeat=i;busSits=run.PlayerSeat>=0;
            busWay.Clear();busWay.Add(new Vector2(1,(float)BusStops.Front));busWay.Add(new Vector2(.14f,BusModel.Entry));
            if(busSits){var s=BusModel.Seats[run.PlayerSeat];float front=s.Z+.38f;busPlace=new Vector2(s.X,s.Z);busWay.Add(new Vector2(BusModel.Aisle,Mathf.Clamp(front,BusModel.AisleBack,BusModel.AisleFront)));if(front<BusModel.AisleBack)busWay.Add(new Vector2(BusModel.Aisle,front));busWay.Add(new Vector2(s.X,front));}
            else{busPlace=new Vector2(.12f,3.40f);busWay.Add(busPlace);}
            FootNoise(FootSound.Kind.Paid,.22f);KeepView(.6f);busEyes=footCamera.First;footCamera.Put(false);footCamera.Yaw=-28;footCamera.Pitch=15;busFree=busLeaf=1;PlaceBus();footView?.Settle();
        }
        private void GetOff()
        {
            busPart=BusPart.Out;cityLife.PlayerLeaves=true;busWay.Clear();busPress=-1;footView.Hand(null);float z=(float)BusStops.Rear;if(busPlace.y<BusModel.AisleBack)busWay.Add(new Vector2(BusModel.Aisle,busPlace.y+.38f));busWay.Add(new Vector2(BusModel.Aisle,(busSits?busPlace.y+.38f:busPlace.y)+(busPlace.y<z?.1f:-.1f)));busWay.Add(new Vector2(.05f,z));busWay.Add(new Vector2(.55f,z));busWay.Add(new Vector2(BusModel.Half+.85f,z));
        }
        // With every tick of the drive.
        private void StepBus()
        {
            const double dt=1/120.0;var run=busRide;foot.Before=foot.Position;foot.HeadingBefore=foot.Heading;foot.StrideBefore=foot.Stride;foot.SpeedBefore=foot.Speed;foot.Velocity=default;footY=BusModel.Under(foot.Position.X,foot.Position.Z);
            if(busPart==BusPart.Out&&busSeat>0){busSeat=Math.Max(0,busSeat-dt/1.0);Sinks();return;}
            if(busWay.Count>0)
            {
                // The driver does not leave the door open for ever, nor drives with it open: who is too late stays in.
                if(busPart==BusPart.Out&&foot.Position.X<.7&&!(run.Rear>.8)){if(run.Rear<=0&&!run.Standing&&!run.Car.Loose){busPart=BusPart.In;cityLife.PlayerLeaves=false;busWay.Clear();if(busSits)busWay.Add(new Vector2(busPlace.x,busPlace.y+.38f));else busWay.Add(busPlace);}Slow();return;}
                var goal=busWay[0];var gap=new TrafficVector(goal.x,goal.y)-foot.Position;double far=gap.Length;if(far<.05){busWay.RemoveAt(0);if(busWay.Count==0&&busPart==BusPart.Out){LeaveBus();return;}return;}
                double off=Math.IEEERemainder(gap.Angle-foot.Heading,2*Math.PI);Turns(off);busPace+=TrafficMath.Clamp((busWay.Count==1&&busPart==BusPart.In?Math.Min(1.1,.2+far*2):1.1)*Math.Max(.1,Math.Cos(off))-busPace,-5*dt,3*dt);
                double step=Math.Min(far,Math.Max(0,busPace)*dt);foot.Position+=gap*(step/far);foot.Speed=Math.Max(0,busPace);foot.Stride+=foot.Speed*dt/FootPose.Cycle(foot.Speed);return;
            }
            if(busPart==BusPart.In)
            {
                Slow();double off=Math.IEEERemainder(Math.PI/2-foot.Heading,2*Math.PI);Turns(off);if(!busSits){if(Math.Abs(off)<.1)busPart=BusPart.There;return;}
                if(Math.Abs(off)>.1&&busSeat<=0)return;busSeat=Math.Min(1,busSeat+dt/1.1);Sinks();if(busSeat>=1)busPart=BusPart.There;return;
            }
            Slow();
            void Turns(double off){foot.Heading=Math.IEEERemainder(foot.Heading+TrafficMath.Clamp(off*Math.Min(1,9*dt),-5*dt,5*dt),2*Math.PI);}
            void Slow(){busPace=Math.Max(0,busPace-5*dt);foot.Speed=busPace;}
            void Sinks(){double k=busSeat*busSeat*(3-2*busSeat);foot.Position=new TrafficVector(busPlace.x,busPlace.y+.38*(1-k));foot.Speed=busPace=0;footView.Seat=(float)busSeat;}
        }
        // How far one looks back from somebody before the walls are in the way, as a share. On the steps they are outside of them.
        private static float InBus(Vector3 from,Vector3 to)
        {
            float share=1;void Wall(float a,float b,float low,float high){if(a<=low||a>=high)return;float d=b-a;if(d>1e-4f)share=Math.Min(share,(high-a)/d);else if(d<-1e-4f)share=Math.Min(share,(low-a)/d);}
            Wall(from.x,to.x,-BusModel.Inside+.12f,BusModel.Inside-.12f);Wall(from.y,to.y,BusModel.Floor+.3f,BusModel.Ceiling-.14f);Wall(from.z,to.z,-4.7f,4.9f);return Mathf.Clamp01(share);
        }
        // From outside not through its wall, as right after getting out.
        private float OffBus(Vector3 from,Vector3 to)
        {
            float share=1;if(cityLife==null)return share;
            foreach(var run in cityLife.BusRuns)
            {
                var car=run.Car;var r=new TrafficVector(from.x,from.z)-car.Body.Position;if(r.SquareLength>144)continue;CityLife.Pose(car,cityLife.Alpha,out var p,out double heading,out _);var f=TrafficVector.FromAngle(heading);
                Vector3 In(Vector3 at){var d=new TrafficVector(at.x,at.z)-p;return new Vector3(-(float)TrafficVector.Dot(d,f.Left),at.y-(float)car.Ground,(float)TrafficVector.Dot(d,f));}
                Vector3 a=In(from),b=In(to);float enter=0,leave=1;bool inside=true;
                void Slab(float s,float e,float low,float high){if(s<low||s>high)inside=false;float d=e-s;if(Mathf.Abs(d)<1e-5f){if(s<low||s>high)leave=-1;return;}float one=(low-s)/d,two=(high-s)/d;enter=Mathf.Max(enter,Mathf.Min(one,two));leave=Mathf.Min(leave,Mathf.Max(one,two));}
                Slab(a.x,b.x,-BusModel.Half-.15f,BusModel.Half+.15f);Slab(a.z,b.z,-BusModel.Length*.5f-.15f,BusModel.Length*.5f+.15f);Slab(a.y,b.y,.2f,BusModel.High+.15f);
                if(!inside&&enter<leave)share=Mathf.Min(share,enter);
            }
            return share;
        }
        // Out on the pavement, or the bus is gone: in the numbers of the city again.
        private void LeaveBus()
        {
            var run=busRide;if(run==null)return;if(cityLife!=null&&cityLife.BusRuns.Contains(run))PlaceBus();var at=FootMap;double heading=HeadingMap,by=TurnIn(run);busRide=null;run.Player=false;run.PlayerSeat=-1;if(cityLife!=null)cityLife.PlayerLeaves=false;busWay.Clear();
            if(foot!=null){foot.Steps?.Release();foot.Steps=null;foot.Position=foot.Before=at;foot.Heading=foot.HeadingBefore=heading;foot.Speed=foot.SpeedBefore=0;foot.Velocity=default;footY=OpenLevel(at.X,at.Z);footCamera.Yaw+=(float)(by*180/Math.PI);footCamera.Put(busEyes);KeepView(.6f);}
            if(footView!=null){footView.Seat=0;footView.EyeTurn=0;footView.Hand(null);footView.Ride(transform);footView.Settle();}if(carrier!=null){carrier.localPosition=Vector3.zero;carrier.localRotation=Quaternion.identity;}
        }
        // Where the bus is drawn in this picture; and what the player sees and hears of the ride.
        private void PlaceBus()
        {
            if(!BusAboard)return;if(cityLife==null||!cityLife.BusRuns.Contains(busRide)){LeaveBus();return;}
            if(carrier==null){carrier=new GameObject("Carried").transform;carrier.SetParent(transform,false);}footView?.Ride(carrier);float share=spatialPoseInterpolated?spatialRenderAlpha:1;var car=busRide.Car;
            CityLife.Pose(car,(cityLife.Tick-1+share)/CityLife.TicksPerStep,out var p,out double heading,out var v);if(car.Loose){p-=v*((1-share)/120.0);heading-=car.Spin*(1-share)/120.0;}
            carrier.localPosition=new Vector3((float)p.X,(float)SpatialCity.TrafficHeight(p.X,car.Ground,p.Z,out double sx,out double sz),(float)p.Z);if(!OuterLand.Beyond(p.X,p.Z)&&!SpatialCityScenery.InUnderpass(p.X,p.Z))sx=sz=0;float dip=car.Loose?0:Mathf.Clamp((float)car.Body.Acceleration*-.35f,-1.2f,2);carrier.localRotation=Quaternion.LookRotation(new Vector3((float)Math.Cos(heading),(float)(sx*Math.Cos(heading)+sz*Math.Sin(heading)),(float)Math.Sin(heading)),new Vector3((float)-sx,1,(float)-sz))*Quaternion.Euler(dip,0,0);
            // Nobody turns their head all the way round.
            if(footCamera.First&&busPart==BusPart.There){footCamera.Yaw=Mathf.Clamp(Mathf.DeltaAngle(0,footCamera.Yaw),-115,115);/* Nor do they look down their own back. */footCamera.Pitch=Mathf.Min(footCamera.Pitch,Mathf.Lerp(80,16,Mathf.InverseLerp(55,105,Mathf.Abs(footCamera.Yaw))));}
            if(footView!=null)footView.EyeTurn=footCamera.First&&busPart==BusPart.There?footCamera.Yaw:0;
            Carry(heldThing);float dt=running?Mathf.Min(Time.deltaTime,.1f):0;
            if(busPress>=0)
            {
                float before=busPress;busPress+=dt;var (bx,bz)=BusModel.Button(foot.Position.X,foot.Position.Z+.25);var at=new Vector3(bx,BusModel.ButtonHigh,bz);if((at-new Vector3((float)foot.Position.X,BusModel.Floor+1,(float)foot.Position.Z)).magnitude<1.3f)footView.Hand(at);
                if(before<.5f&&busPress>=.5f&&cityLife.Ring(busRide))Toast(UiIcon.Mark,Say("하차벨을 눌렀습니다 · 다음은 ","Rung · next is ")+BusStopName(busRide.Stop));if(busPress>1.1f){busPress=-1;footView.Hand(null);}
            }
            // What comes next, and that it is there.
            if(busNext!=busRide.Next){busNext=busRide.Next;busSaid=false;}
            if(!busSaid&&!busRide.Standing&&busPart==BusPart.There){busSaid=true;Toast(UiIcon.Mark,busRide.Line.Number+Say("번 · 다음 정류장은 "," · next stop: ")+BusStopName(busRide.Stop));}
            // The guide knows where to get off.
            if(Guiding&&!busRide.Bell&&!busRide.Standing&&!busTold&&guide.Leg is FootWays.Leg l&&l.Kind==FootWays.Kind.Bus&&l.Line==busRide.Line.Id&&l.Off==busRide.Next){busTold=true;Toast(UiIcon.Mark,Say("이번에 내리세요 · 하차벨을 누르세요","Get off here · press the bell"));}else if(guide==null||guide.Leg==null||guide.Leg.Off!=busRide.Next)busTold=false;
        }
        // From behind and above the bus. It turns with it; how far one looks round, and up and down, is theirs. Neither walls nor the ground come between, nor another bus.
        private bool PlaceBusCamera()
        {
            if(footCamera.First||phoneShoots||carrier==null||drivingCamera==null)return false;if(outsideNear<0)outsideNear=drivingCamera.nearClipPlane;var place=carrier.localPosition;var target=place+Vector3.up*(BusModel.High*.62f);
            var forward=carrier.localRotation*Vector3.forward;float yaw=footCamera.Yaw+Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg,far=Mathf.Lerp(9.5f,19,Mathf.InverseLerp(.6f,1.7f,footCamera.Zoom));if(footCamera.Zoom>=.99f&&footCamera.Zoom<=1.01f)far=13;
            var way=Quaternion.Euler(Mathf.Clamp(footCamera.Pitch+3,-3,70),yaw,0)*Vector3.back;float free=Mathf.Min(footWorld!=null?footWorld.Sight(target,target+way*far):1,Mathf.Min(OffBus(target,target+way*far),SpatialCityParking.Sight(target,target+way*far,.12f)));
            float wanted=Mathf.Max(0,far*free-.35f)/far,dt=running?Mathf.Min(Time.unscaledDeltaTime,.1f):0;busFree=wanted<busFree?wanted:Mathf.MoveTowards(busFree,wanted,dt*.55f);
            // Before the crowns of the trees at the kerb rather than in their leaves, and gently: one goes past after the other.
            busLeaf=Mathf.MoveTowards(busLeaf,LeafSight(target,target+way*far),dt*(busLeaf>.5f?1.6f:.5f));var eye=target+way*(far*Mathf.Min(busFree,busLeaf));
            // Never into the bus itself: when a wall is close by, it is looked at from over its roof.
            float flat=new Vector2(eye.x-target.x,eye.z-target.z).magnitude,edge=BusEdge(footCamera.Yaw)+.45f;if(flat<edge)eye.y=Mathf.Max(eye.y,place.y+BusModel.High+.5f+1.6f*(1-flat/edge));
            float ground=(float)SpatialCity.Height(eye.x,eye.y,eye.z,out _,out _)+.35f;if(eye.y<ground)eye.y=ground;drivingCamera.nearClipPlane=.15f;drivingCamera.transform.position=transform.TransformPoint(eye);drivingCamera.transform.LookAt(transform.TransformPoint(target),transform.up);drivingCamera.fieldOfView=56;cameraSnap=true;BlendView();return true;
        }
        // How far one sees from there to there before the first crown of leaves, 1: all the way.
        private static float LeafSight(Vector3 from,Vector3 to)
        {
            float free=1;var way=to-from;float reach=way.magnitude+8;foreach(var grove in SpatialCityScenery.Groves())
            {
                float gx=grove.Center.x-from.x,gz=grove.Center.z-from.z;if(gx*gx+gz*gz>(reach+17)*(reach+17))continue;
                foreach(var t in grove.Trees)
                {
                    // A ball once its height and its width are taken out.
                    var by=new Vector3(1/(t.Wide*.36f),1/(t.High*.36f),1/(t.Wide*.36f));var o=Vector3.Scale(from-t.Foot-Vector3.up*(t.High*.66f),by);var d=Vector3.Scale(way,by);
                    float a=d.sqrMagnitude,b=Vector3.Dot(o,d),c=o.sqrMagnitude-1,root=b*b-a*c;if(root<=0||c<=0||b>=0)continue;float at=(-b-Mathf.Sqrt(root))/a;if(at<free)free=Mathf.Max(0,at-.02f);
                }
            }
            return free;
        }
        // From its middle to its edge in that direction, in degrees about it.
        private static float BusEdge(float yaw){float s=Mathf.Abs(Mathf.Sin(yaw*Mathf.Deg2Rad)),c=Mathf.Abs(Mathf.Cos(yaw*Mathf.Deg2Rad));return Mathf.Min(BusModel.Half/Mathf.Max(s,.001f),BusModel.Length*.5f/Mathf.Max(c,.001f));}
        private bool busTold;
        private bool DrawBusPrompt(float w,float h)
        {
            if(BusAboard)
            {
                if(busPart!=BusPart.There)return true;if(busRide.Standing&&busRide.Rear>.9&&!busRide.Shuts)Prompt(w,h,Say("내리기","Get off"));else if(!busRide.Bell)Prompt(w,h,Say("하차벨 누르기  ·  다음 ","Press the bell  ·  next ")+BusStopName(busRide.Stop));else Tell(w,h,BusStopName(busRide.Stop)+Say("에 섭니다"," · stopping"));return true;
            }
            var run=BusDoor();if(run!=null&&!PlacesHold){Prompt(w,h,run.Line.Number+Say("번 버스 타기"," · get on"));return true;}
            // At a stop: which lines come and when.
            if(cityLife==null||PlacesHold||Below)return false;foreach(var s in BusStops.All)if(s.Holds(foot.Position))
            {
                string text=BusStopName(s);foreach(int k in s.Lines){var l=BusStops.Lines[k];double due=cityLife.Due(l,l.Index(s),out _);text+="   "+l.Number+Say("번 ","  ")+(due<0?Say("정차 중","here"):due>1e8?"-":due<50?Say("곧 도착","soon"):Math.Ceiling(due/60)+Say("분"," min"));}
                Tell(w,h,text);return true;
            }
            return false;
        }

        // ---- What one hears of a bus ----

        private AudioSource busVoice;private AudioClip busChime,busDoors;private readonly Dictionary<CityLife.BusRun,(int Bells,int Moves)> busHeard=new Dictionary<CityLife.BusRun,(int,int)>();
        private void BusSounds()
        {
            if(Application.isBatchMode||cityLife==null||drivingCamera==null)return;var ear=transform.InverseTransformPoint(drivingCamera.transform.position);foreach(var r in cityLife.BusRuns)
            {
                var now=(r.Bells,r.Moves);if(!busHeard.TryGetValue(r,out var was)||was==now){busHeard[r]=now;continue;}busHeard[r]=now;if(soundMuted||!running)continue;var at=r.Car.Body.Position;bool mine=r==busRide;double dx=at.X-ear.x,dz=at.Z-ear.z;if(!mine&&dx*dx+dz*dz>45*45)continue;
                if(busVoice==null)
                {
                    var item=new GameObject("Bus sounds");item.transform.SetParent(transform,false);busVoice=item.AddComponent<AudioSource>();busVoice.playOnAwake=false;busVoice.dopplerLevel=0;busVoice.rolloffMode=AudioRolloffMode.Logarithmic;busVoice.minDistance=3;busVoice.maxDistance=60;
                    busChime=Clip("Bus chime",1.1,t=>(t<.42?Math.Sin(t*2*Math.PI*880)*Math.Exp(-t*7):0)+(t>.22?Math.Sin((t-.22)*2*Math.PI*698.5)*Math.Exp(-(t-.22)*5):0));uint seed=7;double low=0;
                    busDoors=Clip("Bus doors",1.25,t=>{unchecked{seed=1664525u*seed+1013904223u;}double n=(seed>>8)/8388607.5-1;low+=(n-low)*.35;return (n-low)*.8*Math.Exp(-t*5)+(t>1.0?low*2.2*Math.Exp(-(t-1.0)*26):0);});
                }
                busVoice.transform.localPosition=new Vector3((float)at.X,1.8f,(float)at.Z);busVoice.spatialBlend=mine?.25f:1;if(was.Bells!=now.Bells)busVoice.PlayOneShot(busChime,mine?.30f:.16f);if(was.Moves!=now.Moves)busVoice.PlayOneShot(busDoors,mine?.26f:.34f);
            }
            AudioClip Clip(string name,double seconds,Func<double,double> wave){int n=(int)(FootSound.Rate*seconds);var data=new float[n];for(int i=0;i<n;i++)data[i]=Mathf.Clamp((float)(wave(i/(double)FootSound.Rate)*.7),-1,1);var c=AudioClip.Create(name,n,1,FootSound.Rate,false);c.SetData(data,0);return c;}
        }
    }
}
#endif
