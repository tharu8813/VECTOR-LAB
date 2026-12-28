#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The trains of the underground: they come out of the tunnel, open their doors, and take one to the next stop.
    public sealed partial class RefinedSkinPreview
    {
        private sealed class Wagon{public GameObject Root,Words,Folds;public readonly GameObject[] Leaves=new GameObject[2];public int Says=-1;}
        private Wagon[] wagons;
        private readonly GameObject[] platformLeaves=new GameObject[2];
        private GameObject platformLamps;
        private readonly Mesh[] wagonMeshes=new Mesh[MetroLine.Cars],leafMeshes=new Mesh[MetroLine.Cars*2],edgeMeshes=new Mesh[2],lampMeshes=new Mesh[4],wordMeshes=new Mesh[MetroLine.Cars*2*MetroLine.Count];
        private Mesh foldMesh;
        private System.Threading.Tasks.Task<SpatialDrivingRoadPreset.SurfaceMesh[]> wagonWork;
        private List<(GameObject Item,Vector3 Middle)> tunnel;
        private System.Threading.Tasks.Task<List<(SpatialDrivingRoadPreset.SurfaceMesh Mesh,Vector3 Middle)>> tunnelWork;
        private MetroTrack metro;
        private MetroLife metroLife;
        private System.Threading.Tasks.Task<MetroLife> metroLifeWork;
        // Seconds the trains were held up so that nobody is caught in a door.
        private double metroHeld,metroStepped;
        private int stopNear=-1;
        private double stopBefore=-1;
        // The ride: which car, and the stop in whose numbers the player goes on walking while the car carries them.
        private int rideTrain=-1,rideCar,rideStop,rideSaid=-1;
        private Transform carrier;
        private readonly Dictionary<int,Indoor> wagonRooms=new Dictionary<int,Indoor>();
        private bool Riding=>rideTrain>=0;
        private bool Below=>foot!=null&&footY<-1.5;
        private double MetroNow=>VenueNow-metroHeld;
        // The time that is drawn lies between two ticks of the drive.
        private double MetroShown=>MetroNow-(spatialPoseInterpolated?(1-spatialRenderAlpha)/120.0:0);
        private bool TrainStands{get{int s=metro!=null&&indoor?.Site!=null&&indoor.Site.Sunk?metro.Stop(indoor.Site):-1;return s>=0&&MetroLine.Boards(metro.Since(s,MetroNow));}}
        // Where the player really is on the map.
        private TrafficVector FootMap{get{if(!Riding&&!BusAboard||carrier==null)return foot.Position;var p=carrier.localPosition+carrier.localRotation*FootStands;return new TrafficVector(p.x,p.z);}}
        private double HeadingMap{get{if(!Riding&&!BusAboard||carrier==null)return foot.Heading;var w=carrier.localRotation*new Vector3((float)Math.Cos(foot.Heading),0,(float)Math.Sin(foot.Heading));return Math.Atan2(w.z,w.x);}}
        private void SetTrain(int stop,double since){double off=metro.Since(stop,MetroNow)-since;metroHeld+=off;metroStepped=MetroNow;stopBefore=since;}

        // Once a frame on foot: who may go through which door, and the people down there.
        private void StepTrain()
        {
            var site=indoor?.Site;bool there=site!=null&&site.Sunk;if(metro!=MetroTrack.Current){ForgetMetro();metro=MetroTrack.Current;}
            if(footWorld!=null)footWorld.Below=Below;if(metro==null||!there&&!Riding){ShowMetro(false);return;}ShowMetro(true);
            if(Riding)StepRide();else
            {
                int stop=metro.Stop(site);double since=metro.Since(stop,MetroNow);bool open=MetroLine.Open(since)>.6;site=indoor.Site;indoor.ShutDoors(!open);
                if(open&&inRoom==1&&walkTo==null&&seatOn==null)
                {
                    var r=indoor.Rooms[1];r.Local(foot.Position.X,foot.Position.Z,out float a,out float b);
                    if(b>r.D-MetroLine.Edge+.12f){rideStop=stop;rideTrain=metro.Last(stop,MetroNow);rideCar=Mathf.Clamp((int)((a-r.W*.5f)/MetroLine.Car+MetroLine.Cars*.5f),0,MetroLine.Cars-1);rideSaid=-1;indoor=Wagon_(stop,rideCar);footWorld.House=indoor;inRoom=0;StepRide();}
                }
                if(!Riding)StepGates(stop);
            }
            if(metroLife==null)
            {
                // Worked out beside the game: where one can walk in six stations.
                if(metroLifeWork==null){var track=metro;double now_=MetroNow;var view=cityView;int first=there?metro.Stop(site):-1;metroLifeWork=System.Threading.Tasks.Task.Run(()=>new MetroLife(track,now_,5,view.IsWoman,first));}if(!metroLifeWork.IsCompleted)return;var made=metroLifeWork;metroLifeWork=null;if(made.IsFaulted)Debug.LogException(made.Exception);metroLife=made.IsFaulted||made.Result.Track!=metro?new MetroLife(metro,MetroNow,5,cityView.IsWoman):made.Result;metroStepped=MetroNow;cityLife?.WentDown.Clear();
                // Those who leave go on in the street; those who come from there are the ones one saw on the stairs.
                var stops=metro.Stops;metroLife.Up=(stop,x,z,heading,look)=>{var s=stops[stop];var from=s.At((float)x,(float)z);var e=SpatialCityEntrances.Near(from.x,from.z,9)??SpatialCityEntrances.Exit(s,1);var at=e.At(0,-.7f);var way=e.Into*-1;cityLife?.ComeUp(new TrafficVector(at.x,at.z),Math.Atan2(way.z,way.x),look);};
            }
            if(cityLife!=null&&cityLife.WentDown.Count>0){foreach(var (from,look) in cityLife.WentDown){int stop=Array.IndexOf(metro.Stops,from);if(stop>=0)metroLife.Arrive(stop,look);}cityLife.WentDown.Clear();}
            double now=MetroNow,dt=now-metroStepped;if(dt<0||dt>2){metroStepped=now;dt=0;}
            metroLife.PlayerIn=true;metroLife.PlayerAboard=Riding;metroLife.PlayerPlace=-1;
            if(Riding){var r=indoor.Rooms[0];r.Local(foot.Position.X,foot.Position.Z,out float a,out float b);metroLife.PlayerTrain=rideTrain;metroLife.PlayerCar=rideCar;metroLife.PlayerX=a-r.W*.5f;metroLife.PlayerZ=b-r.D*.5f;if(seatOn!=null)metroLife.PlayerPlace=indoor.Things.IndexOf(seatOn);}
            else{var r=indoor.Rooms[Mathf.Max(0,inRoom)];r.Local(foot.Position.X,foot.Position.Z,out float a,out float b);metroLife.PlayerStop=metro.Stop(indoor.Site);metroLife.PlayerLevel=inRoom==1?1:0;metroLife.PlayerX=a;metroLife.PlayerZ=b;}
            while(dt>1e-6){double step=Math.Min(dt,1/50.0);metroStepped+=step;metroLife.Step(step,metroStepped);dt-=step;}
        }
        private Indoor Wagon_(int stop,int car){if(!wagonRooms.TryGetValue(stop*4+car,out var w)){w=new Indoor(metro,stop,car);wagonRooms.Add(stop*4+car,w);}return w;}
        private void StepRide()
        {
            metro.Train(rideTrain,MetroNow,out int stop,out double since,out _);var r=indoor.Rooms[0];r.Local(foot.Position.X,foot.Position.Z,out float a,out float b);bool open=MetroLine.Open(since)>.6;
            // Whoever stands in the door holds it.
            if(b<.34f&&since>MetroLine.Shuts-.25&&since<MetroLine.Shuts+.4){metroHeld+=Math.Max(0,MetroNow-metroStepped);open=true;}indoor.ShutDoors(!open);
            for(int i=0;i<indoor.Things.Count;i++)indoor.Things[i].Taken=metroLife!=null&&metroLife.Taken(rideTrain,rideCar,i);
            cityView.Walker=null;cityView.PlayersDoor=-1;footView.Indoors(cityView.ShopGlow*CityView.TrainShare,CityView.DayBelow);
            if(carrier==null){carrier=new GameObject("Carried").transform;carrier.SetParent(transform,false);}footView.Ride(carrier);PlaceCarrier(MetroNow);if(walkTo==null&&seatOn==null&&MetroLine.Next(rideCar,a)!=rideCar){Change(MetroLine.Next(rideCar,a));r=indoor.Rooms[0];r.Local(foot.Position.X,foot.Position.Z,out a,out b);indoor.ShutDoors(!open);}
            int next=since<MetroLine.Stands?stop:(stop+1)%metro.Stops.Length;double left=metro.Run[stop]-(since-MetroLine.Stands);int say=since<MetroLine.Stands?stop*2:left<MetroLine.Told?next*2+1:next*2+2*MetroLine.Count;
            if(say!=rideSaid)
            {
                if(rideSaid>=0&&since>=MetroLine.Stands){if(left<MetroLine.Told){Announce(MetroSay.This,next);Toast(UiIcon.Mark,Say("이번 역은 ","This is ")+MetroLine.Name(next,PlayerKorean)+Say("입니다 · 내리실 문은 오른쪽"," · doors open on the right"));}else{Announce(MetroSay.Next,next,left-MetroLine.Told);Toast(UiIcon.Mark,Say("다음 역은 ","Next stop: ")+MetroLine.Name(next,PlayerKorean)+Say("입니다",""));}}
                rideSaid=say;
            }
            if(open&&b<-.2f&&walkTo==null&&seatOn==null)Alight(stop);
        }
        // Through the folds into the next car: the same place on the map in the numbers of another car, which may stand at an angle to this one.
        private float changeJump=-1;
        private void Change(int car)
        {
            var at=carrier.localPosition;var turn=carrier.localRotation;var stood=FootMap;rideCar=car;indoor=Wagon_(rideStop,car);footWorld.House=indoor;inRoom=0;PlaceCarrier(MetroNow);var back=Quaternion.Inverse(carrier.localRotation);var by=back*turn;var off=back*(at-carrier.localPosition);
            TrafficVector Place(TrafficVector p){var q=by*new Vector3((float)p.X,(float)footY,(float)p.Z)+off;return new TrafficVector(q.x,q.z);}TrafficVector Way(TrafficVector v){var q=by*new Vector3((float)v.X,0,(float)v.Z);return new TrafficVector(q.x,q.z);}
            var ahead=Way(TrafficVector.FromAngle(foot.Heading));double bend=Math.IEEERemainder(Math.Atan2(ahead.Z,ahead.X)-foot.Heading,2*Math.PI);foot.Steps?.Release();foot.Position=Place(foot.Position);foot.Before=Place(foot.Before);foot.Velocity=Way(foot.Velocity);foot.Heading=Math.IEEERemainder(foot.Heading+bend,2*Math.PI);foot.HeadingBefore=Math.IEEERemainder(foot.HeadingBefore+bend,2*Math.PI);footCamera.Yaw-=(float)(bend*180/Math.PI);changeJump=(float)(FootMap-stood).Length;
        }
        // Out of the car onto the platform: from here on the numbers of that station count.
        private void Alight(int stop)
        {
            PlaceCarrier(MetroNow);var at=carrier.localPosition+carrier.localRotation*FootStands;var turn=carrier.localRotation;double by=HeadingMap-foot.Heading;var look=turn*footCamera.Forward;EndRide();
            foot.Steps?.Release();foot.Position=foot.Before=new TrafficVector(at.x,at.z);foot.Heading=foot.HeadingBefore=Math.IEEERemainder(foot.Heading+by,2*Math.PI);var v=turn*new Vector3((float)foot.Velocity.X,0,(float)foot.Velocity.Z);foot.Velocity=new TrafficVector(v.x,v.z);
            footCamera.Yaw=(float)(Math.Atan2(look.x,look.z)*180/Math.PI);if(stop!=rideStop)footView.Settle();indoor=HouseOf(metro.Stops[stop]);footWorld.House=indoor;footY=indoor.Rooms[1].Corner.y;indoor.ShutDoors(false);CloseGates();inRoom=1;foot.Steps?.Release();
        }
        private void EndRide()
        {rideTrain=-1;footView?.Ride(transform);if(carrier!=null){carrier.localPosition=Vector3.zero;carrier.localRotation=Quaternion.identity;}}
        // From where the car stood when the player got on to where it is now.
        private void PlaceCarrier(double time)
        {
            if(!Riding||carrier==null)return;var from=metro.Car(metro.Mark[rideStop],rideCar);var to=metro.Car(metro.Train(rideTrain,time,out _,out _,out _),rideCar);
            var turn=Quaternion.LookRotation(to.Side,to.Up)*Quaternion.Inverse(Quaternion.LookRotation(from.Side,from.Up));carrier.localRotation=turn;carrier.localPosition=to.At-turn*from.At;
        }
        // Things in the hand go along.
        private void Carry(GameObject thing){var to=Riding?carrier:transform;if(thing!=null&&thing.transform.parent!=to)thing.transform.SetParent(to,false);}

        // ---- What one sees of it, once a frame ----

        private bool metroShown;
        private void ShowMetro(bool on)
        {
            if(metroShown==on)return;metroShown=on;if(on)return;stopNear=-1;stopBefore=-1;QuietTrains();cityView?.Shade(null,0);
            if(wagons!=null)foreach(var w in wagons)if(w!=null)w.Root.SetActive(false);foreach(var g in platformLeaves)if(g!=null)g.SetActive(false);if(platformLamps!=null)platformLamps.SetActive(false);if(tunnel!=null)foreach(var t in tunnel)t.Item.SetActive(false);cityView?.HidePassengers();
        }
        private void DrawTrains()
        {
            if(metro==null||!metroShown||foot==null||cityView==null)return;double time=MetroShown;WorkAnnouncer();PlaceCarrier(time);Carry(heldThing);Carry(tray);
            var eye=transform.InverseTransformPoint(drivingCamera.transform.position);if(!MakeTrains())return;bool low=eye.y<.5f||Below;
            for(int t=0;t<metro.Trains;t++)
            {
                double s=metro.Train(t,time,out int stop,out double since,out _);float open=MetroLine.Open(since)*(MetroLine.DoorHalf-.03f);int says=since<MetroLine.Stands+4?stop:MetroLine.Count+stop;
                for(int c=0;c<MetroLine.Cars;c++)
                {
                    var w=wagons[t*MetroLine.Cars+c];var p=metro.Car(s,c);bool seen=low&&(p.At-eye).sqrMagnitude<130*130;if(w.Root.activeSelf!=seen)w.Root.SetActive(seen);if(!seen)continue;
                    w.Root.transform.localPosition=p.At;w.Root.transform.localRotation=Quaternion.LookRotation(p.Side,p.Up);for(int i=0;i<2;i++)w.Leaves[i].transform.localPosition=new Vector3(i==0?-open:open,0,0);if(w.Says!=says){w.Says=says;w.Words.GetComponent<MeshFilter>().sharedMesh=Words(c,says);}
                }
            }
            // The doors and lamps of the platform that is nearest.
            int near=0;float best=float.MaxValue;for(int i=0;i<metro.Stops.Length;i++){float d=(metro.Stops[i].Middle-new Vector3(eye.x,0,eye.z)).sqrMagnitude;if(d<best){best=d;near=i;}}
            double u=metro.Since(near,time);{var site=metro.Stops[near];float open=MetroLine.Open(u)*(MetroLine.DoorHalf-.03f);bool seen=low&&best<90*90;var turn=Quaternion.LookRotation(site.Into);for(int i=0;i<2;i++){var g=platformLeaves[i];if(g.activeSelf!=seen)g.SetActive(seen);g.transform.localPosition=site.At(site.PlatformWide*.5f+(i==0?-open:open),site.HallDeep-MetroLine.Edge,site.LevelY(1));g.transform.localRotation=turn;}
            if(platformLamps.activeSelf!=seen)platformLamps.SetActive(seen);platformLamps.transform.localPosition=site.At(0,0,site.LevelY(1));platformLamps.transform.localRotation=turn;var says=lampMeshes[MetroLine.Says(u,metro.Round)];var shown=platformLamps.GetComponent<MeshFilter>();if(shown.sharedMesh!=says)shown.sharedMesh=says;}
            if(tunnel!=null)foreach(var t in tunnel){bool seen=low&&(t.Middle-eye).sqrMagnitude<170*170;if(t.Item.activeSelf!=seen)t.Item.SetActive(seen);}
            if(metroLife!=null)cityView.DrawPassengers(metroLife,eye,(t,c)=>wagons[t*MetroLine.Cars+c].Root.transform,Riding||Below);
            // The player throws a shadow as well.
            double a_=spatialPoseInterpolated?spatialRenderAlpha:1;var p_=foot.Before+(foot.Position-foot.Before)*a_;cityView.AddShade((Riding?carrier:transform).TransformPoint(new Vector3((float)p_.X,(float)footY,(float)p_.Z)),(Riding?carrier:transform).TransformDirection(new Vector3((float)Math.Cos(foot.Heading),0,(float)Math.Sin(foot.Heading))),(float)seatShare);cityView.CastShades(drivingCamera.transform.position);
            Hear(near,u,time,best);
        }
        private static Mesh Lit(MapBuilder b,string name)=>Lit(b.ToMesh(),name);
        private static Mesh Lit(SpatialDrivingRoadPreset.SurfaceMesh m,string name){var mesh=new Mesh{name=name};if(m.Vertices.Length>65000)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.vertices=m.Vertices;mesh.normals=m.Normals;mesh.SetUVs(0,m.Uv);mesh.SetTriangles(m.High,0);mesh.RecalculateBounds();return mesh;}
        private GameObject BoardThing(string name,Mesh mesh){var g=RoomThing(name,mesh);if(cityView?.MetroLook!=null)g.GetComponent<MeshRenderer>().sharedMaterial=cityView.MetroLook;return g;}
        private Mesh Words(int car,int says){int k=car*2*MetroLine.Count+says;return wordMeshes[k]!=null?wordMeshes[k]:wordMeshes[k]=Lit(MetroTrain.Boards(car,says),"Wagon boards");}
        // The cars and the light in them are worked out beside the game; false until they are there.
        private bool MakeTrains()
        {
            if(tunnel==null)
            {
                if(tunnelWork==null){var t=metro;tunnelWork=System.Threading.Tasks.Task.Run(()=>{var list=new List<(SpatialDrivingRoadPreset.SurfaceMesh,Vector3)>();foreach(var p in ShopRooms.Tunnel(t))list.Add((p.Mesh.ToMesh(),p.Middle));return list;});}
                else if(tunnelWork.IsCompleted){tunnel=new List<(GameObject,Vector3)>();if(tunnelWork.IsFaulted)Debug.LogException(tunnelWork.Exception);else foreach(var p in tunnelWork.Result){var g=RoomThing("Tunnel",Lit(p.Mesh,"Tunnel"));g.SetActive(false);tunnel.Add((g,p.Middle));}tunnelWork=null;}
            }
            if(wagons!=null&&wagons[0]?.Root!=null)return true;const int cars=MetroLine.Cars;
            if(wagonMeshes[0]==null)
            {
                if(wagonWork==null){wagonWork=System.Threading.Tasks.Task.Run(()=>{var made=new SpatialDrivingRoadPreset.SurfaceMesh[cars*3];System.Threading.Tasks.Parallel.For(0,cars,c=>{made[c]=new MetroTrain(c).Build().ToMesh();for(int i=0;i<2;i++)made[cars+c*2+i]=new MetroTrain(c,i).Build().ToMesh();});return made;});return false;}
                if(!wagonWork.IsCompleted)return false;if(wagonWork.IsFaulted){Debug.LogException(wagonWork.Exception);metro=null;return false;}
                for(int c=0;c<cars;c++){wagonMeshes[c]=Lit(wagonWork.Result[c],"Wagon");for(int i=0;i<2;i++)leafMeshes[c*2+i]=Lit(wagonWork.Result[cars+c*2+i],"Train doors");}wagonWork=null;foldMesh=FoldShape();for(int i=0;i<2;i++)edgeMeshes[i]=LeafShape(i);
            }
            wagons=new Wagon[metro.Trains*cars];
            for(int k=0;k<wagons.Length;k++)
            {
                int c=k%MetroLine.Cars;var w=wagons[k]=new Wagon{Root=RoomThing("Wagon",wagonMeshes[c])};w.Words=BoardThing("Wagon boards",Words(c,0));w.Says=0;w.Words.transform.SetParent(w.Root.transform,false);
                for(int i=0;i<2;i++){w.Leaves[i]=RoomThing("Wagon doors",leafMeshes[c*2+i]);w.Leaves[i].transform.SetParent(w.Root.transform,false);}w.Root.SetActive(false);
                if(c==0)continue;var last=wagons[k-1];last.Folds=RoomThing("Folds",foldMesh);UnityEngine.Object.DestroyImmediate(last.Folds.GetComponent<MeshRenderer>());last.Folds.transform.SetParent(last.Root.transform,false);var skin=last.Folds.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=foldMesh;skin.bones=new[]{last.Root.transform,w.Root.transform};skin.rootBone=last.Root.transform;skin.localBounds=new Bounds(new Vector3(MetroLine.Car*.5f,1,0),new Vector3(3,4,4));skin.sharedMaterial=cityView.RoomLook;skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;skin.quality=SkinQuality.Bone2;
            }
            for(int i=0;i<2;i++)platformLeaves[i]=RoomThing("Platform doors",edgeMeshes[i]);var site=metro.Stops[0];
            for(int k=0;k<4;k++)if(lampMeshes[k]==null)
            {
                var b=new MapBuilder();foreach(var at in ShopRooms.LampsAt(site.PlatformWide,site.HallDeep)){ShopRooms.Board(b,at+new Vector3(.094f,0,0),Vector3.forward,Vector3.right,ShopRooms.LampsWide,ShopRooms.Lamps+k,1.7f);ShopRooms.Board(b,at-new Vector3(.094f,0,0),Vector3.back,Vector3.left,ShopRooms.LampsWide,ShopRooms.Lamps+k,1.7f);}
                lampMeshes[k]=Lit(b,"Lamps");
            }
            platformLamps=BoardThing("Lamps",lampMeshes[0]);return true;
        }
        private void ForgetMetro()
        {
            EndRide();wagonRooms.Clear();metroLife=null;metro=null;metroShown=false;stopNear=-1;stopBefore=-1;cityView?.HidePassengers();if(wagons!=null)foreach(var w in wagons)if(w?.Root!=null)Destroy(w.Root);wagons=null;
            if(tunnel!=null)foreach(var t in tunnel)if(t.Item!=null){Destroy(t.Item.GetComponent<MeshFilter>().sharedMesh);Destroy(t.Item);}tunnel=null;tunnelWork=null;for(int i=0;i<2;i++){if(platformLeaves[i]!=null)Destroy(platformLeaves[i]);platformLeaves[i]=null;}if(platformLamps!=null)Destroy(platformLamps);platformLamps=null;QuietTrains();
        }

        private static Mesh FoldShape()
        {
            var data=MetroTrain.Bellows(out var share);var mesh=Lit(data,"Folds");var weights=new BoneWeight[share.Length];for(int i=0;i<share.Length;i++)weights[i]=new BoneWeight{boneIndex0=0,weight0=1-share[i],boneIndex1=1,weight1=share[i]};mesh.boneWeights=weights;mesh.bindposes=new[]{Matrix4x4.identity,Matrix4x4.Translate(new Vector3(-MetroLine.Car,0,0))};return mesh;
        }
        // The doors of glass at the edge of the platform.
        private static Mesh LeafShape(int leaf)
        {
            var b=new Inks();float d=MetroLine.DoorHalf;
            for(int k=0;k<MetroLine.Doors;k++)
            {
                float c=MetroLine.Door(k),x0=leaf==0?c-d:c+.004f,x1=leaf==0?c-.004f:c+d;const float z0=.052f,z1=.080f;b.Box(43,x0,x1,.02f,.34f,z0,z1);b.Box(43,x0,x1,2.02f,2.09f,z0,z1);b.Box(43,x0,x0+.045f,.34f,2.02f,z0,z1);b.Box(43,x1-.045f,x1,.34f,2.02f,z0,z1);b.Box(27,x0+.002f,x1-.002f,1.02f,1.07f,z0-.003f,z1+.003f);b.Box(0,x0+.046f,x1-.046f,1.40f,1.415f,z0+.004f,z1-.004f);
            }
            return b.Make("Platform doors");
        }

        // At the doors of the platform.
        private void TrainPanel(Indoor.Thing t)
        {
            int stop=metro?.Stop(indoor.Site)??-1;if(stop<0)return;double since=metro.Since(stop,MetroNow);
            if(MetroLine.Boards(since)){Toast(UiIcon.Mark,Say("문이 열렸습니다 · 안으로 걸어 들어가세요","The doors are open · walk in"));return;}
            Toast(UiIcon.Mark,Say("다음 열차 · ","Next train · ")+MetroLine.Name((stop+1)%metro.Stops.Length,PlayerKorean)+Say(" 방면 · "," · ")+Math.Ceiling(MetroLine.Wait(since,metro.Round)).ToString("0")+Say("초 뒤"," s"));
        }
        private string StationName(SpatialCityVenues.Site s)=>MetroLine.Name(MetroLine.Stop(s),PlayerKorean);
    }
}
#endif
