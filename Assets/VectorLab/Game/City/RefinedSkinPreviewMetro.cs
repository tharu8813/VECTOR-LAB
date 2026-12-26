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
        private sealed class Wagon{public GameObject Root,Words;public readonly GameObject[] Leaves=new GameObject[2];public int Says=-1;}
        private Wagon[] wagons;
        private readonly GameObject[] platformLeaves=new GameObject[2];
        private GameObject platformLamps;
        private readonly Mesh[] wagonMeshes=new Mesh[3],leafMeshes=new Mesh[4],lampMeshes=new Mesh[4],wordMeshes=new Mesh[9];
        private readonly Dictionary<MetroLine.Noise,AudioClip> trainClips=new Dictionary<MetroLine.Noise,AudioClip>();
        private AudioSource trainRolls;
        private List<(GameObject Item,Vector3 Middle)> tunnel;
        private System.Threading.Tasks.Task<List<(SpatialDrivingRoadPreset.SurfaceMesh Mesh,Vector3 Middle)>> tunnelWork;
        private MetroTrack metro;
        private MetroLife metroLife;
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
        private TrafficVector FootMap{get{if(!Riding||carrier==null)return foot.Position;var p=carrier.localPosition+carrier.localRotation*FootStands;return new TrafficVector(p.x,p.z);}}
        private double HeadingMap{get{if(!Riding||carrier==null)return foot.Heading;var w=carrier.localRotation*new Vector3((float)Math.Cos(foot.Heading),0,(float)Math.Sin(foot.Heading));return Math.Atan2(w.z,w.x);}}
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
                    if(b>r.D-MetroLine.Edge+.12f){rideStop=stop;rideTrain=metro.Last(stop,MetroNow);rideCar=a<r.W*.5f?1:2;rideSaid=-1;indoor=Wagon_(stop,rideCar);footWorld.House=indoor;inRoom=0;StepRide();}
                }
                if(!Riding){int near=stop;for(int i=0;i<3;i++){var f=flaps[i];if(f==null||metroLife==null||walkTo!=null)continue;bool pass=metroLife.AtGate(near,i);if(f.activeSelf==pass)f.SetActive(!pass);}}
            }
            if(metroLife==null)
            {
                metroLife=new MetroLife(metro,MetroNow);metroStepped=MetroNow;cityLife?.WentDown.Clear();
                // Those who leave go on in the street; those who come from there are the ones one saw on the stairs.
                var stops=metro.Stops;metroLife.Up=(stop,x,z,heading,look)=>{var s=stops[stop];var at=s.At((float)x,(float)z);var way=s.Right*(float)Math.Cos(heading)+s.Into*(float)Math.Sin(heading);cityLife?.ComeUp(new TrafficVector(at.x,at.z),Math.Atan2(way.z,way.x),look);};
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
            cityView.Walker=null;cityView.PlayersDoor=-1;footView.Indoors(cityView.ShopGlow);
            if(carrier==null){carrier=new GameObject("Carried").transform;carrier.SetParent(transform,false);}footView.Ride(carrier);PlaceCarrier(MetroNow);
            int next=since<MetroLine.Stands?stop:(stop+1)%3;double left=metro.Run[stop]-(since-MetroLine.Stands);int say=since<MetroLine.Stands?stop*2:left<11?next*2+1:next*2+8;
            if(say!=rideSaid)
            {
                if(rideSaid>=0&&since>=MetroLine.Stands){if(left<11){Toast(UiIcon.Mark,Say("이번 역은 ","This is ")+MetroLine.Name(next,PlayerKorean)+Say("입니다 · 내리실 문은 오른쪽"," · doors open on the right"));TrainNoise(MetroLine.Noise.Chime,.45f);}else Toast(UiIcon.Mark,Say("다음 역은 ","Next stop: ")+MetroLine.Name(next,PlayerKorean)+Say("입니다",""));}
                rideSaid=say;
            }
            if(open&&b<-.2f&&walkTo==null&&seatOn==null)Alight(stop);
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
            if(metroShown==on)return;metroShown=on;if(on)return;stopNear=-1;stopBefore=-1;if(trainRolls!=null)trainRolls.Stop();
            if(wagons!=null)foreach(var w in wagons)if(w!=null)w.Root.SetActive(false);foreach(var g in platformLeaves)if(g!=null)g.SetActive(false);if(platformLamps!=null)platformLamps.SetActive(false);if(tunnel!=null)foreach(var t in tunnel)t.Item.SetActive(false);cityView?.HidePassengers();
        }
        private void DrawTrains()
        {
            if(metro==null||!metroShown||foot==null||cityView==null)return;double time=MetroShown;PlaceCarrier(time);Carry(heldThing);Carry(tray);
            var eye=transform.InverseTransformPoint(drivingCamera.transform.position);MakeTrains();bool low=eye.y<.5f||Below;
            for(int t=0;t<metro.Trains;t++)
            {
                double s=metro.Train(t,time,out int stop,out double since,out _);float open=MetroLine.Open(since)*(MetroLine.DoorHalf-.03f);int says=since<MetroLine.Stands+4?stop:3+stop;
                for(int c=0;c<MetroLine.Cars;c++)
                {
                    var w=wagons[t*MetroLine.Cars+c];var p=metro.Car(s,c);bool seen=low&&(p.At-eye).sqrMagnitude<130*130;if(w.Root.activeSelf!=seen)w.Root.SetActive(seen);if(!seen)continue;
                    w.Root.transform.localPosition=p.At;w.Root.transform.localRotation=Quaternion.LookRotation(p.Side,p.Up);for(int i=0;i<2;i++)w.Leaves[i].transform.localPosition=new Vector3(i==0?-open:open,0,0);if(w.Says!=says){w.Says=says;w.Words.GetComponent<MeshFilter>().sharedMesh=Words(says);}
                }
            }
            // The doors and lamps of the platform that is nearest.
            int near=0;float best=float.MaxValue;for(int i=0;i<3;i++){float d=(metro.Stops[i].Middle-new Vector3(eye.x,0,eye.z)).sqrMagnitude;if(d<best){best=d;near=i;}}
            double u=metro.Since(near,time);{var site=metro.Stops[near];float open=MetroLine.Open(u)*(MetroLine.DoorHalf-.03f);bool seen=low&&best<90*90;var turn=Quaternion.LookRotation(site.Into);for(int i=0;i<2;i++){var g=platformLeaves[i];if(g.activeSelf!=seen)g.SetActive(seen);g.transform.localPosition=site.At(site.HallWide*.5f+(i==0?-open:open),site.HallDeep-MetroLine.Edge,site.LevelY(1));g.transform.localRotation=turn;}
            if(platformLamps.activeSelf!=seen)platformLamps.SetActive(seen);platformLamps.transform.localPosition=site.At(0,0,site.LevelY(1));platformLamps.transform.localRotation=turn;var says=lampMeshes[MetroLine.Says(u,metro.Round)];var shown=platformLamps.GetComponent<MeshFilter>();if(shown.sharedMesh!=says)shown.sharedMesh=says;}
            if(tunnel!=null)foreach(var t in tunnel){bool seen=low&&(t.Middle-eye).sqrMagnitude<170*170;if(t.Item.activeSelf!=seen)t.Item.SetActive(seen);}
            if(metroLife!=null)cityView.DrawPassengers(metroLife,eye,(t,c)=>wagons[t*MetroLine.Cars+c].Root.transform,Riding||Below);
            Hear(near,u,time,best);
        }
        private void Hear(int stop,double u,double time,float away)
        {
            if(stop!=stopNear){stopNear=stop;stopBefore=-1;}
            // On the platform one hears it come and go, up at the street only faintly, and in the car its rolling.
            float gain=away>60*60||!Below&&!UnderRoof?0:Riding?.35f:Below?1:.2f;double round=metro.Round,before=stopBefore;stopBefore=u;
            void Now(double at,MetroLine.Noise what,float loud){if(gain>0&&before>=0&&(before<=u?before<at&&u>=at:at>before||at<=u))TrainNoise(what,loud*gain);}
            if(!Riding){Now(round-13,MetroLine.Noise.Chime,.5f);Now(round-MetroLine.Comes,MetroLine.Noise.Comes,.8f);Now(MetroLine.Stands,MetroLine.Noise.Leaves,.7f);}
            float inside=Riding?1/.35f:1;Now(MetroLine.Opens-.1,MetroLine.Noise.Doors,.5f*inside);Now(MetroLine.Shuts-1.6,MetroLine.Noise.Chime,.4f*inside);Now(MetroLine.Shuts,MetroLine.Noise.Doors,.5f*inside);
            if(soundMuted||Application.isBatchMode){if(trainRolls!=null&&trainRolls.isPlaying)trainRolls.Stop();return;}
            double speed=0;if(Riding)metro.Train(rideTrain,time,out _,out _,out speed);float loudness=running?Mathf.Clamp01((float)(speed/MetroTrack.Fast))*.5f:0;if(loudness<=0&&trainRolls==null)return;
            if(trainRolls==null){trainRolls=gameObject.AddComponent<AudioSource>();trainRolls.playOnAwake=false;trainRolls.loop=true;trainRolls.spatialBlend=0;trainRolls.dopplerLevel=0;var data=MetroLine.Sound(MetroLine.Noise.Rolls);var clip=AudioClip.Create("Rolling",data.Length,1,MetroLine.Rate,false);clip.SetData(data,0);trainRolls.clip=clip;}
            trainRolls.volume=Mathf.MoveTowards(trainRolls.volume,loudness,.02f);trainRolls.pitch=.55f+.5f*(float)(speed/MetroTrack.Fast);if(loudness>0&&!trainRolls.isPlaying)trainRolls.Play();else if(trainRolls.volume<=0&&trainRolls.isPlaying)trainRolls.Stop();
        }
        private void TrainNoise(MetroLine.Noise what,float gain)
        {
            if(soundMuted||Application.isBatchMode)return;FootNoise(FootSound.Kind.Soft,.001f);if(footVoice==null)return;
            if(!trainClips.TryGetValue(what,out var clip)||clip==null){var data=MetroLine.Sound(what);clip=AudioClip.Create("Train "+what,data.Length,1,MetroLine.Rate,false);clip.SetData(data,0);trainClips[what]=clip;}
            footVoice.PlayOneShot(clip,gain);
        }
        private static Mesh Lit(MapBuilder b,string name)=>Lit(b.ToMesh(),name);
        private static Mesh Lit(SpatialDrivingRoadPreset.SurfaceMesh m,string name){var mesh=new Mesh{name=name};if(m.Vertices.Length>65000)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.vertices=m.Vertices;mesh.normals=m.Normals;mesh.SetUVs(0,m.Uv);mesh.SetTriangles(m.High,0);mesh.RecalculateBounds();return mesh;}
        private GameObject BoardThing(string name,Mesh mesh){var g=RoomThing(name,mesh);if(cityView?.MetroLook!=null)g.GetComponent<MeshRenderer>().sharedMaterial=cityView.MetroLook;return g;}
        private Mesh Words(int says)=>wordMeshes[says]!=null?wordMeshes[says]:wordMeshes[says]=TrainBoards(says);
        private void MakeTrains()
        {
            if(tunnel==null)
            {
                if(tunnelWork==null){var t=metro;tunnelWork=System.Threading.Tasks.Task.Run(()=>{var list=new List<(SpatialDrivingRoadPreset.SurfaceMesh,Vector3)>();foreach(var p in ShopRooms.Tunnel(t))list.Add((p.Mesh.ToMesh(),p.Middle));return list;});}
                else if(tunnelWork.IsCompleted){tunnel=new List<(GameObject,Vector3)>();if(tunnelWork.IsFaulted)Debug.LogException(tunnelWork.Exception);else foreach(var p in tunnelWork.Result){var g=RoomThing("Tunnel",Lit(p.Mesh,"Tunnel"));g.SetActive(false);tunnel.Add((g,p.Middle));}tunnelWork=null;}
            }
            if(wagons!=null&&wagons[0]?.Root!=null)return;wagons=new Wagon[metro.Trains*MetroLine.Cars];for(int i=0;i<3;i++)if(wagonMeshes[i]==null)wagonMeshes[i]=WagonShape(i);
            for(int i=0;i<2;i++)if(leafMeshes[i]==null){leafMeshes[i]=LeafShape(i,true);leafMeshes[i+2]=LeafShape(i,false);}
            for(int k=0;k<wagons.Length;k++)
            {
                int c=k%MetroLine.Cars;var w=wagons[k]=new Wagon{Root=RoomThing("Wagon",wagonMeshes[c==0?0:c==MetroLine.Cars-1?2:1])};w.Words=BoardThing("Wagon boards",Words(0));w.Says=0;w.Words.transform.SetParent(w.Root.transform,false);
                for(int i=0;i<2;i++){w.Leaves[i]=RoomThing("Wagon doors",leafMeshes[i]);w.Leaves[i].transform.SetParent(w.Root.transform,false);}w.Root.SetActive(false);
            }
            for(int i=0;i<2;i++)platformLeaves[i]=RoomThing("Platform doors",leafMeshes[i+2]);var site=metro.Stops[0];
            for(int k=0;k<4;k++)if(lampMeshes[k]==null)
            {
                var b=new MapBuilder();foreach(var at in ShopRooms.LampsAt(site.HallWide,site.HallDeep)){ShopRooms.Board(b,at+new Vector3(.094f,0,0),Vector3.forward,Vector3.right,ShopRooms.LampsWide,ShopRooms.Lamps+k,1.7f);ShopRooms.Board(b,at-new Vector3(.094f,0,0),Vector3.back,Vector3.left,ShopRooms.LampsWide,ShopRooms.Lamps+k,1.7f);}
                lampMeshes[k]=Lit(b,"Lamps");
            }
            platformLamps=BoardThing("Lamps",lampMeshes[0]);
        }
        private void ForgetMetro()
        {
            EndRide();wagonRooms.Clear();metroLife=null;metro=null;metroShown=false;stopNear=-1;stopBefore=-1;cityView?.HidePassengers();if(wagons!=null)foreach(var w in wagons)if(w?.Root!=null)Destroy(w.Root);wagons=null;
            if(tunnel!=null)foreach(var t in tunnel)if(t.Item!=null){Destroy(t.Item.GetComponent<MeshFilter>().sharedMesh);Destroy(t.Item);}tunnel=null;tunnelWork=null;for(int i=0;i<2;i++){if(platformLeaves[i]!=null)Destroy(platformLeaves[i]);platformLeaves[i]=null;}if(platformLamps!=null)Destroy(platformLamps);platformLamps=null;if(trainRolls!=null)trainRolls.Stop();
        }

        // One car: the first of a train (0), one between (1) or the last (2). Its middle lies between the rails at the height of the
        // floor; the platform is on the side of -z. Colours are those of Goods.png.
        private static Mesh WagonShape(int which)
        {
            const int steel=43,dark=7,blue=27,grey=5,white=0,seat=26,pink=31;const float h=MetroLine.Half,d=MetroLine.DoorHalf;var b=new Inks();
            {
                float x0=-MetroLine.Car*.5f,a=x0+.28f,z=x0+MetroLine.Car-.28f;bool first=which==0,last=which==2;
                b.Box(grey,a,z,-.08f,0,-h+.05f,h-.05f);b.Glow(white,a,z,2.36f,2.42f,-h+.05f,h-.05f,.92f);foreach(float s in new[]{-.55f,.55f})b.Glow(52,a+.3f,z-.3f,2.33f,2.362f,s-.09f,s+.09f,1.8f);
                b.Box(steel,a,z,2.62f,2.80f,-h,h);b.Box(44,a+.02f,z-.02f,2.80f,2.92f,-h+.18f,h-.18f);foreach(float x in new[]{x0+3.0f,x0+8.7f})b.Box(44,x-1.2f,x+1.2f,2.92f,3.16f,-.85f,.85f);
                b.Box(dark,a+.6f,z-.6f,-.80f,-.30f,-1.15f,1.15f);
                foreach(float x in new[]{x0+2.1f,x0+MetroLine.Car-2.1f})foreach(float w in new[]{-.95f,.95f}){foreach(float s in new[]{-.72f,.72f})b.Rod(47,new Vector3(x+w,-.46f,s-.06f),new Vector3(x+w,-.46f,s+.06f),.39f,.39f,18);}
                foreach(int side in new[]{-1,1})
                {
                    // Inner and outer face of the wall.
                    void Wall(int ink,float p,float q,float y0,float y1,float o=0){float n=side*(h-.06f),f=side*(h+o);b.Box(ink,p,q,y0,y1,Math.Min(n,f),Math.Max(n,f));}
                    float from=a;for(int k=0;k<4;k++)
                    {
                        float door=x0+(k+.5f)*MetroLine.Pitch,to=k<3?door-d:z;Wall(steel,from,to,-.35f,.86f);Wall(steel,from,to,1.86f,2.62f);Wall(blue,from,to,.60f,.76f,.006f);Wall(blue,from,to,2.16f,2.24f,.006f);
                        float i0=from+(k==0?.16f:.22f),i1=to-(k==3?.16f:.22f);Wall(steel,from,i0,.86f,1.86f);Wall(steel,i1,to,.86f,1.86f);Wall(dark,i0,i1,.86f,.90f,.004f);Wall(dark,i0,i1,1.82f,1.86f,.004f);Wall(dark,i0,i0+.04f,.86f,1.86f,.004f);Wall(dark,i1-.04f,i1,.86f,1.86f,.004f);
                        // Seats along the wall, the short ones at the ends in another colour, with rails and straps.
                        int ink=k==0||k==3?pink:seat;float n0=side*(h-.07f),n1=side*(h-.52f),p0=from+(k==0?.10f:.12f),p1=to-(k==3?.10f:.12f);b.Box(ink,p0,p1,.34f,.44f,Math.Min(n0,n1),Math.Max(n0,n1));b.Box(ink,p0,p1,.50f,.86f,Math.Min(n0,side*(h-.13f)),Math.Max(n0,side*(h-.13f)));b.Box(44,p0+.05f,p1-.05f,.10f,.34f,Math.Min(n0,side*(h-.34f)),Math.Max(n0,side*(h-.34f)));
                        for(float q=p0+.45f;q<p1-.2f;q+=.45f)b.Box(dark,q-.004f,q+.004f,.44f,.444f,Math.Min(n0,n1),Math.Max(n0,n1));
                        foreach(float e in new[]{p0,p1}){b.Rod(44,new Vector3(e,0,side*(h-.50f)),new Vector3(e,2.36f,side*(h-.50f)),.017f,.017f,8);b.Rod(44,new Vector3(e,.95f,side*(h-.50f)),new Vector3(e,.95f,side*(h-.08f)),.014f,.014f,6);}
                        b.Rod(44,new Vector3(p0,1.98f,side*(h-.50f)),new Vector3(p1,1.98f,side*(h-.50f)),.015f,.015f,8);for(float q=p0+.28f;q<p1-.1f;q+=.46f){b.Box(47,q-.012f,q+.012f,1.76f,1.98f,side*(h-.50f)-.004f,side*(h-.50f)+.004f);b.Box(white,q-.055f,q+.055f,1.66f,1.685f,side*(h-.50f)-.012f,side*(h-.50f)+.012f);foreach(float s in new[]{-.05f,.05f})b.Box(white,q+s-.01f,q+s+.01f,1.68f,1.765f,side*(h-.50f)-.012f,side*(h-.50f)+.012f);}
                        if(k==3)break;Wall(steel,door-d,door+d,-.35f,-.03f);Wall(steel,door-d,door+d,2.04f,2.62f);Wall(19,door-d,door+d,-.03f,.004f,-.004f);
                        // On the far side the doors stay shut.
                        if(side>0)foreach(int leaf in new[]{0,1})Leaf(b,door,leaf,h-.03f,h+.005f);
                        b.Rod(44,new Vector3(door,0,0),new Vector3(door,2.36f,0),.019f,.019f,8);from=door+d;
                    }
                }
                foreach(int e in new[]{0,1})
                {
                    // The ends: a way through to the next car, and the cab of the driver at the very end.
                    float x=e==0?a:z-.07f;bool cab=e==0?first:last;foreach(float s in new[]{-1f,1f})b.Box(steel,x,x+.07f,-.3f,2.62f,Math.Min(s*.42f,s*h),Math.Max(s*.42f,s*h));b.Box(steel,x,x+.07f,2.02f,2.62f,-.42f,.42f);
                    if(!cab){float g0=e==0?x0:z,g1=e==0?a:x0+MetroLine.Car;foreach(float s in new[]{-.50f,.50f})b.Box(dark,g0,g1,-.1f,2.10f,s-.05f,s+.05f);b.Box(dark,g0,g1,2.05f,2.12f,-.55f,.55f);b.Box(dark,g0,g1,-.12f,-.02f,-.55f,.55f);continue;}
                    float f0=e==0?a-.10f:z,f1=e==0?a:z+.10f,g=e==0?f0-.006f:f1,k=e==0?f0:f1+.006f;b.Box(steel,f0,f1,-.35f,2.62f,-h,h);b.Box(dark,g,k,1.02f,2.10f,-1.32f,1.32f);b.Box(blue,g,k,.60f,.80f,-h,h);
                    foreach(float s in new[]{-1f,1f}){b.Glow(e==0?16:52,g-.004f,k+.004f,.22f,.40f,s*1.08f-.16f,s*1.08f+.16f,2.0f);b.Box(47,g-.03f,k+.03f,1.02f,1.05f,s*.6f-.3f,s*.6f+.3f);}
                }
            }
            return b.Make("Wagon");
        }
        private static void Leaf(Inks b,float door,int leaf,float z0,float z1)
        {
            float d=MetroLine.DoorHalf,x0=leaf==0?door-d:door+.004f,x1=leaf==0?door-.004f:door+d;b.Box(44,x0,x1,0,.98f,z0,z1);b.Box(44,x0,x1,1.78f,2.05f,z0,z1);b.Box(44,x0,x0+.10f,.98f,1.78f,z0,z1);b.Box(44,x1-.10f,x1,.98f,1.78f,z0,z1);
            b.Box(27,x0,x1,.60f,.76f,z0-.003f,z1+.003f);float e=leaf==0?x1-.012f:x0;b.Box(7,e,e+.012f,0,2.05f,z0-.004f,z1+.004f);
        }
        private static Mesh LeafShape(int leaf,bool ofTrain)
        {
            var b=new Inks();float d=MetroLine.DoorHalf;
            if(ofTrain)for(int k=0;k<3;k++)Leaf(b,MetroLine.DoorAt(k),leaf,-MetroLine.Half-.045f,-MetroLine.Half-.012f);
            else for(int k=0;k<MetroLine.Doors;k++)
            {
                float c=MetroLine.Door(k),x0=leaf==0?c-d:c+.004f,x1=leaf==0?c-.004f:c+d;const float z0=.055f,z1=.085f;b.Box(43,x0,x1,.02f,.34f,z0,z1);b.Box(43,x0,x1,2.02f,2.11f,z0,z1);b.Box(43,x0,x0+.045f,.34f,2.02f,z0,z1);b.Box(43,x1-.045f,x1,.34f,2.02f,z0,z1);b.Box(27,x0,x1,1.02f,1.07f,z0-.002f,z1+.002f);b.Box(0,x0,x1,1.40f,1.415f,z0,z1);
            }
            return b.Make(ofTrain?"Train doors":"Platform doors");
        }
        private static Mesh TrainBoards(int says)
        {
            // Where it goes, on the outside; the stop, the line and adverts inside.
            int stop=says%3,here=says<3?stop:(stop+1)%3;var b=new MapBuilder();const float h=MetroLine.Half;float x0=-MetroLine.Car*.5f;ShopRooms.Board(b,new Vector3(x0+MetroLine.Pitch,2.43f,-h-.006f),Vector3.right,Vector3.back,1.15f,ShopRooms.GoesTo+stop,1.7f);
            for(int k=0;k<3;k++){float door=MetroLine.DoorAt(k);ShopRooms.Board(b,new Vector3(door,2.19f,h-.066f),Vector3.right,Vector3.back,1.2f,ShopRooms.LineMap,1.35f);ShopRooms.Board(b,new Vector3(door,2.19f,-h+.066f),Vector3.left,Vector3.forward,1.2f,ShopRooms.LineMap,1.35f);}
            for(int k=0;k<2;k++){float m=x0+(k+1)*MetroLine.Pitch;ShopRooms.Board(b,new Vector3(m,2.24f,h-.066f),Vector3.right,Vector3.back,2.3f,ShopRooms.StopStrip+here,1.6f);for(int i=0;i<2;i++)ShopRooms.Board(b,new Vector3(m-.5f+i,2.24f,-h+.066f),Vector3.left,Vector3.forward,.17f,ShopRooms.Advert+(k*2+i)%4,1.4f);}
            return Lit(b,"Wagon boards");
        }

        // At the doors of the platform.
        private void TrainPanel(Indoor.Thing t)
        {
            int stop=metro?.Stop(indoor.Site)??-1;if(stop<0)return;double since=metro.Since(stop,MetroNow);
            if(MetroLine.Boards(since)){Toast(UiIcon.Mark,Say("문이 열렸습니다 · 안으로 걸어 들어가세요","The doors are open · walk in"));return;}
            Toast(UiIcon.Mark,Say("다음 열차 · ","Next train · ")+MetroLine.Name((stop+1)%3,PlayerKorean)+Say(" 방면 · "," · ")+Math.Ceiling(MetroLine.Wait(since,metro.Round)).ToString("0")+Say("초 뒤"," s"));
        }
        private string StationName(SpatialCityVenues.Site s)=>MetroLine.Name(MetroLine.Stop(s),PlayerKorean);
    }
}
#endif
