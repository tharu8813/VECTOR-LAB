#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // A ride with the bus from one stop to the next, and the map over the running game, with pictures into a folder.
    public sealed partial class RefinedSkinPreview
    {
        // -vector-menu-check <folder> -vector-bus-check
        private System.Collections.IEnumerator BusVisit()
        {
            var args=Environment.GetCommandLineArgs();string folder=args[Array.IndexOf(args,MenuCheckFlag)+1];while(Travelling)yield return null;
            gameSettings.SetGraphics(GraphicsPreset.High);ApplyMenuSettings();MenuCheckChoose("Map","Seoul");while(Travelling)yield return null;MenuCheckGo("Start");MenuSubmit();while(Travelling)yield return null;
            motion.Still=false;yield return BusCheck(folder);Application.Quit(failed||menuCheckError!=null?1:0);
        }
        private System.Collections.IEnumerator BusCheck(string folder)
        {
            System.Collections.IEnumerator Wait(float seconds){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(completed<end&&Time.unscaledTime<late)yield return null;}
            System.Collections.IEnumerator Until(Func<bool> done,float seconds,string what){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(!done()&&completed<end&&Time.unscaledTime<late)yield return null;MenuCheckRequire(done(),what);}
            System.Collections.IEnumerator Picture(string name){yield return MenuCheckPicture(folder,"bus-"+name);}
            // The next picture on the screen, without waiting for it to settle.
            var quick=new System.Collections.Generic.List<(string,Texture2D)>();
            System.Collections.IEnumerator Quick(string name){yield return new WaitForEndOfFrame();var t=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);t.Apply();quick.Add((name,t));yield return null;}
            void Keep(){foreach(var (name,t) in quick){System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"bus-"+name+".jpg"),t.EncodeToJPG(80));Destroy(t);}quick.Clear();}
            System.Collections.IEnumerator Press(){placeScript=true;yield return null;yield return null;yield return Wait(.12f);}
            Application.runInBackground=true;System.IO.Directory.CreateDirectory(folder);menuCheckError=null;showDrivingHud=true;cameraMode=RefinedDrivingHandling.CameraMode.Chase;scriptedDrive=true;scriptedThrottle=0;scriptedBrake=1;footOutSince=-99;
            for(float late=Time.unscaledTime+90;(!CityMap||cityLife==null)&&Time.unscaledTime<late;)yield return null;MenuCheckRequire(CityMap&&cityLife!=null&&cityLife.BusRuns.Count==12,"Buses in the city");if(cityLife==null||cityLife.BusRuns.Count==0)yield break;
            AskFoot();yield return Until(()=>OnFoot&&boardWay==0,14,"On foot");if(!OnFoot)yield break;footScript=(default,false);
            // The bus that has the farthest to go to a stop within a minute's drive.
            CityLife.BusRun run=null;double most=0;var args=Environment.GetCommandLineArgs();int asked=Array.IndexOf(args,"-vector-bus-line");string number=asked>=0&&asked+1<args.Length?args[asked+1]:null;foreach(var r in cityLife.BusRuns){if(number!=null&&r.Line.Number!=number)continue;double d=(r.Car.Body.Position-r.Stop.Kerb).Length;if(!r.Standing&&!r.Pulls&&d>most&&d<260){most=d;run=r;}}
            // Of a line that was asked for: where the next stop comes soon, not beyond the sea.
            if(number!=null){double least=1e9;foreach(var r in cityLife.BusRuns)if(r.Line.Number==number&&!r.Standing&&!r.Pulls){int at=r.Line.Index(r.Stop);double far=(r.Car.Body.Position-r.Stop.Kerb).Length+r.Line.Between(at,(at+1)%r.Line.Stops.Count);if(far<least){least=far;run=r;}}}
            run??=cityLife.BusRuns.Find(r=>number==null||r.Line.Number==number)??cityLife.BusRuns[0];var stop=run.Stop;var line=run.Line;
            var stand=stop.At(2.2,1.5);Appear(new Vector3((float)stand.X,(float)OpenLevel(stand.X,stand.Z),(float)stand.Z),new Vector3(-(float)stop.In.X,0,-(float)stop.In.Z));footCamera.Hold=1e6f;yield return Wait(1.5f);MenuCheckRequire((FootMap-stand).Length<1.5,"At the stop");
            void Eye(TrafficVector from,float high,TrafficVector to,float at){float y=(float)OpenLevel(from.X,from.Z);cityEye=new Vector3((float)from.X,y+high,(float)from.Z);cityAim=new Vector3((float)to.X,y+at,(float)to.Z);cityFixed=true;cameraSnap=true;}
            Eye(stop.At(-7,-5.5),2.6f,stop.At(1.5,1.8),1.2f);yield return Wait(.5f);yield return Picture("01-stop");Eye(stop.At(7,.6),1.7f,stop.At(-1,2.2),1.3f);yield return Wait(.5f);yield return Picture("02-shelter");cityFixed=false;footCamera.Turn(150,8);yield return Wait(.3f);yield return Picture("03-waiting");
            // The map over it: the town goes on while it is open.
            double clock=cityLife.World.Time;int tick=completed;OpenTownMap();for(int i=0;i<12;i++){yield return Quick("04-map-opens-"+i);}Keep();yield return Wait(.6f);yield return Picture("05-map");MenuCheckRequire(BigOpenNow&&completed-tick>40&&cityLife.World.Time-clock>.3,FormattableString.Invariant($"The town goes on under the map ({cityLife.World.Time-clock:F1} s)"));
            // A way with bus or underground, and the same on foot.
            guideTransit=true;TrafficVector goal=line.Stops[(line.Index(stop)+3)%line.Stops.Count].At(12,2);MenuCheckRequire(GuideTo(goal),"A way with the bus");yield return Wait(.6f);bool rides=false;if(guide?.Legs!=null)foreach(var l in guide.Legs)if(l.Kind!=FootWays.Kind.Walk)rides=true;MenuCheckRequire(rides,"The way takes a ride");yield return Picture("06-map-transit");
            SwitchGuide();yield return Wait(.6f);/* Outside the city one walks along the road, without a plan of legs. */bool foots=guide!=null&&(guide.Legs.Count==0?goal.X<SpatialCity.EdgeMinX||goal.X>SpatialCity.EdgeMaxX||FootMap.X<SpatialCity.EdgeMinX||FootMap.X>SpatialCity.EdgeMaxX:guide.Legs.Count==1&&guide.Legs[0].Kind==FootWays.Kind.Walk);MenuCheckRequire(foots,"The way on foot is on foot");yield return Picture("07-map-walk");SwitchGuide();yield return Wait(.3f);CloseMenu();for(int i=0;i<6;i++)yield return Quick("08-map-closes-"+i);Keep();yield return Wait(.8f);yield return Picture("09-guide");
            string how="";double asks=cityLife.World.Time;yield return Until(()=>{var b=run.Car.Body;if(cityLife.World.Time>asks){asks=cityLife.World.Time+10;how+=FormattableString.Invariant($"\n{asks:F0} s: {(b.Position-stop.Kerb).Length:F0} m, {b.Speed:F1} m/s, lane {b.Lane}, {b.Wait} for {b.WaitFor}, stood {b.StoppedTime:F0} s");}// One that found no way over to the kerb goes round again: whichever of the line comes first.
                foreach(var r in cityLife.BusRuns)if(r.Line==line&&r.Stop==stop&&(r.Pulls||r.Standing)){run=r;return true;}return false;},420,"The bus comes");Debug.Log("VECTOR LAB BUS ON ITS WAY"+how);MenuCheckRequire(run.Stop==stop,"It stops here");Eye(stop.At(13,-7),2.4f,stop.At(-3,-1),1.4f);yield return Wait(1);yield return Picture("10-comes");cityFixed=false;
            yield return Until(()=>run.Open,30,"The front door opens");var door=CityLife.At(run.Car,BusModel.Half+.6,BusStops.Front);Eye(CityLife.At(run.Car,3.6,8.2),2.0f,CityLife.At(run.Car,1,2),1.3f);yield return Wait(.3f);yield return Picture("11-doors");cityFixed=false;
            Appear(new Vector3((float)door.X,(float)OpenLevel(door.X,door.Z),(float)door.Z),new Vector3(-(float)stop.In.X,0,-(float)stop.In.Z));yield return Wait(.1f);MenuCheckRequire(BusDoor()==run,"Before the door");yield return Press();MenuCheckRequire(BusAboard,"Got on");if(!BusAboard){Debug.LogError("VECTOR LAB BUS CHECK FAIL | "+menuCheckError);yield break;}
            // From outside at once, and never in the bus or in a wall.
            float close=99;string where="";void Outside(string when){if(footCamera.First||drivingCamera==null)return;var eye=transform.InverseTransformPoint(drivingCamera.transform.position);var p=Quaternion.Inverse(carrier.localRotation)*(eye-carrier.localPosition);float d=Mathf.Max(Mathf.Abs(p.x)-BusModel.Half,Mathf.Max(Mathf.Abs(p.z)-BusModel.Length*.5f,p.y-BusModel.High));if(d<close){close=d;where=when+" "+p;}}
            yield return Wait(1.6f);MenuCheckRequire(!footCamera.First,"Seen from outside");Outside("on");yield return Picture("12-outside");yield return Until(()=>busPart==BusPart.There,25,"At a seat");yield return Wait(.5f);for(int i=0;i<12;i++){footCamera.Turn(30,i==6?12:0);yield return Wait(i%3==2?.8f:.2f);Outside("turn "+i);if(i%3==2)yield return Picture("13-round-"+i);}
            yield return Until(()=>!run.Standing&&run.Car.Body.Speed>6,130,"It drives on");for(int i=0;i<8;i++){yield return Wait(.7f);Outside("drive "+i);if(i%3==1)yield return Picture("13-drives-"+i);}MenuCheckRequire(close>.1f,"The view is in the bus: "+close+" "+where);for(int i=0;i<4&&!footCamera.First;i++){yield return Picture("13-distance-"+i);footCamera.Next();yield return Wait(.4f);}yield return Wait(.6f);MenuCheckRequire(footCamera.First,"Out of their own eyes");yield return Picture("14-eyes");footCamera.Turn(70,0);yield return Wait(.4f);yield return Picture("15-window");footCamera.Turn(110,4);yield return Wait(.4f);yield return Picture("16-back");footCamera.Turn(180,-4);
            var before=FootMap;yield return Wait(3);var next=run.Stop;int bells=cityLife.BusBells;bool rung=run.Bell;yield return Press();yield return Wait(.45f);yield return Picture("17-rings");yield return Wait(1);MenuCheckRequire(run.Bell&&(rung||cityLife.BusBells==bells+1),"The bell rings");
            for(int i=0;i<3&&footCamera.First;i++)footCamera.Next();Eye(CityLife.At(run.Car,5.5,9),2.2f,CityLife.At(run.Car,0,0),1.5f);yield return null;yield return Picture("18-drives");cityFixed=false;
            yield return Until(()=>run.Standing&&run.Rear>.95&&!run.Shuts||run.Stop!=next,480,"The next stop");MenuCheckRequire(run.Stop==next,"Stops for the bell");MenuCheckRequire((FootMap-before).Length>20,"Carried along");yield return Press();yield return Wait(1.2f);yield return Picture("19-out");yield return Until(()=>!BusAboard,25,"Got off");yield return Wait(.5f);
            MenuCheckRequire(OnFoot&&(FootMap-next.Kerb).Length<14&&SpatialCity.Curb(FootMap.X,FootMap.Z,out _,out _)<.2,FormattableString.Invariant($"On the pavement of the next stop ({(FootMap-next.Kerb).Length:F1} m)"));yield return Picture("20-there");
            // The buttons that had nothing to do on foot, once the bus and those who got off with them have made room.
            yield return Until(()=>run.Stop!=next&&(run.Car.Body.Position-next.Kerb).Length>25,90,"The bus leaves again");yield return Wait(3);footStride=true;double quick_=0;foreach(var to in new[]{next.Way,next.Way*-1,next.In*-1,next.In}){footScript=(to,true);yield return Wait(1.4f);quick_=Math.Max(quick_,foot.Speed);if(quick_>3)break;}MenuCheckRequire(quick_>3,"Runs");footScript=(default,false);footStride=false;yield return Wait(.5f);
            if(menuCheckError==null)Debug.Log("VECTOR LAB BUS CHECK PASS | line "+line.Number+", from "+stop.Name(false)+" to "+next.Name(false));else Debug.LogError("VECTOR LAB BUS CHECK FAIL | "+menuCheckError);
        }
    }
}
#endif
