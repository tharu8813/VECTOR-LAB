#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Draws the traffic, the people and the lamps of the town. Only reads CityLife.
    public sealed partial class CityView
    {
        private sealed class Body
        {
            public TownCar[] Shapes;
            public Mesh[] Meshes;
            public int[][] Looks;
            public Mesh Wheel;
            public int[] WheelLooks;
            public Vector3[] Hubs;
            // Pictures of the body and the wheels, if it has some.
            public Texture2D Skin,WheelSkin;
            public Material Trim,Rubber;
            public Mesh[] Amber;
            public readonly Dictionary<int,Material> Paints=new Dictionary<int,Material>();
            public readonly Dictionary<long,Material[]> MaterialSets=new Dictionary<long,Material[]>();
        }
        private sealed class DrawnCar
        {
            public CityLife.Car Car;
            // The car root is created active. Keep transitions in one place so
            // distant cars need no native GameObject queries on every frame.
            public bool Active { get; private set; }=true;
            public void SetVisible(bool visible)
            {
                if(Active==visible)return;
                Root.SetActive(visible);
                Active=visible;
            }
            public Body Body;
            public GameObject Root;
            public MeshFilter Filter;
            public MeshRenderer Renderer,Sign;
            public Transform[] Wheels;
            public Renderer[] WheelRenderers;
            public float Fade=1f,ShadowFade=1f;
            public int Level=-1,Dents,Lit=-1;
            public bool Placed;
            public Vector3 PlacedAt;
            public Mesh Bent;
            public Material Paint;
            public float Steer;
            public Folds Folds;
            public Riding Riding;
            // What its panes were last made for, and how often the body was changed.
            public int Glazed=-1,Changes,Shape;
            public bool Moved;
            // Amber corners, left and right; made when first needed.
            public GameObject Left,Right;
        }
        private sealed class DrawnPerson
        {
            public CityLife.Person Person;
            public GameObject Root;
            public Transform[] Bones;
            public SkinnedMeshRenderer Renderer;
            public Mesh[] Meshes;
            public Material[] Materials;
            public TownPeople.Person Look;
            public float Scale;
            public int Level=-1,Number;
            // Far away: a still shape for every part of a step, without bones.
            public MeshFilter Still;public MeshRenderer StillLook;public int Step=-1;public Vector3 Last;public bool Late;public float LateUntil;
            public Transform Umbrella,Phone,Parcel;public float Bow;
            // From near by: steady feet, a leaning body, no jump from one thing to the next.
            public WalkerMotion Motion;public bool Moving;public Func<double,double,double> Ground;
            // Which of the figures, in which clothes; what they wear and hold, and what they ride.
            public int Figure,Key,Held;public CityLooks.Set Set;public readonly List<Renderer> Worn=new List<Renderer>();public Transform Thing;public DrawnBike Bike;public bool Inside,AtEar;
            // How far the telephone is up; how far the hands are closed, and in which mesh; hand pushing a shop door.
            public float Calls,ClosedLeft,ClosedRight,DoorShare;public int ClosedIn=-1;public bool DoorLeft;public Vector3 DoorPalm,DoorInto;
            // Ceremonial palace guard dress attached to real CityLife.Person guard rigs.
            public readonly List<Renderer> GuardDress=new List<Renderer>();public Transform GuardArms;
            public float Fade,ShadowFade;
        }
        private sealed class FallenPole{public TownPoles.Pole Pole;public Transform Root;}
        private sealed class Lamp{public SpatialCity.Crossing At;public int Colour;public bool Along,Walkers,On=true;public MeshRenderer Renderer;}
        // Small things of the town that are hidden far away.
        // Scaled down on low-spec / integrated GPUs; stays 1.0 on High and above.
        public static float DetailScale=1f;
        public int VisiblePeople
        {
            get
            {
                int n = 0;
                for (int i = 0; i < people.Count; i++)
                {
                    var d = people[i];
                    if ((d.Renderer is not null && d.Renderer.enabled) || (d.StillLook is not null && d.StillLook.enabled)) n++;
                }
                return n;
            }
        }
        public int VisibleCars
        {
            get
            {
                int n = 0;
                for (int i = 0; i < cars.Count; i++) if (cars[i].Active) n++;
                return n;
            }
        }
        // The eye of the picture; who is moved in the town does not appear before it.
        public static Camera Watcher;
        // The view distance the player chose.
        public static float ViewScale=1;
        private static float Far(float most)=>most*ViewScale;
        public static bool ShopLightsEnabled=true;
        private readonly List<(Renderer Drawn,Vector3 Center,float Reach,float Cast,float Horizon)> small=new List<(Renderer,Vector3,float,float,float)>();
        private int turn;
        private readonly Vector3[] lastEyes=new Vector3[8];
        private readonly float[] lastPressure=new float[8],lastScale=new float[8];
        // Recheck each slice after movement, a preset change or a change of budget.
        private bool RefreshSlice(int slice,Vector3 eye,bool jump)
        {
            if(!jump && lastScale[slice]==ViewScale && Mathf.Abs(detailPressure-lastPressure[slice])<.001f &&
                (eye-lastEyes[slice]).sqrMagnitude<.25f)return false;
            lastEyes[slice]=eye;lastScale[slice]=ViewScale;lastPressure[slice]=detailPressure;
            return true;
        }
        // Apply pressure only to distant detailing. Prioritize tall silhouettes, road surfaces,
        // traffic signals and simulated people at their configured distances.
        public float DetailPressure=>detailPressure;
        private float detailPressure, frameAverage=.016f, lateFrames;
        private void TrackBudget(float seconds)
        {
            if(Application.targetFrameRate>0 && Application.targetFrameRate<60){detailPressure=0;return;}
            if(seconds<=0)return;
            seconds=Time.unscaledDeltaTime;
            if(seconds<=0 || seconds>.15f)return;
            frameAverage=Mathf.Lerp(frameAverage,seconds,1-Mathf.Exp(-seconds*5));
            float target=QualitySettings.vSyncCount>0||Application.targetFrameRate==60 ? .0173f : .0148f;
            // Count late frames rather than letting many cheap frames mask recurring stalls.
            lateFrames=Mathf.Lerp(lateFrames,seconds>Mathf.Max(.01667f,target)?1f:0f,.025f);
            float rate=frameAverage>target || lateFrames>.05f ? .85f :
                frameAverage<.0125f && lateFrames<.02f ? -.12f : 0;
            detailPressure=Mathf.Clamp01(detailPressure+seconds*rate);
        }
        private float CarDistance(bool parked)
        {
            float configured=Far(parked?FarParked:FarCar);
            return Mathf.Lerp(configured,Mathf.Min(configured,parked?750:1050),detailPressure);
        }
        private float DetailDistance(float reach)
        {
            float configured=Far(reach);
            if(reach>1500 || float.IsInfinity(configured))return configured;
            return Mathf.Lerp(configured,Mathf.Min(configured,Mathf.Clamp(reach*.78f,350,900)),detailPressure);
        }

        private readonly CityLife life;
        private readonly GameObject root;
        private readonly Func<string,Color,Material> make;
        private readonly List<Mesh> meshes=new List<Mesh>();
        private readonly List<Material> materials=new List<Material>();
        private readonly List<DrawnCar> cars=new List<DrawnCar>();
        private readonly List<DrawnPerson> people=new List<DrawnPerson>();
        private readonly Dictionary<CityLife.Person,DrawnPerson> staffModels=new Dictionary<CityLife.Person,DrawnPerson>();
        private readonly List<Lamp> lamps=new List<Lamp>();
        private readonly List<FallenPole> fallen=new List<FallenPole>();
        // Where every pole sits in the meshes of the standing town.
        private readonly Dictionary<int,List<(MeshRenderer Renderer,int First,int Count)>> parts=new Dictionary<int,List<(MeshRenderer,int,int)>>();
        private readonly Dictionary<int,Body> bodies=new Dictionary<int,Body>();
        private Material deadLamp;
        private readonly Material[] paints=new Material[13];
        private Color[] colours;
        private Material glass,dark,metal,tire,taxiSign,lampGlass;
        // Off or on; tail lamps also bright for braking.
        private readonly Material[] tails=new Material[3],heads=new Material[2],fleetTails=new Material[3],fleetHeads=new Material[2];
        private TownPeople figures;
        private readonly Dictionary<int,(Mesh[] Meshes,Material[] Materials)> looks=new Dictionary<int,(Mesh[],Material[])>();
        private static TownPeople loaded;
        private Light[] street,beams,station;
        private float beamBase;
        private readonly List<(float Away,DrawnCar Car)> nearBeams=new List<(float,DrawnCar)>();
        private readonly IDaytimeRenderer dayLights;
        private readonly IReadOnlyDictionary<SpatialCityScenery.Part,Material> scenery;
        private readonly TownPeople.Turn[] turns=new TownPeople.Turn[TownPeople.Bones];
        private int[] order;
        private float[] far,farSorted;
        private float clock,step;
        private Vector3 seenFrom=new Vector3(1e6f,0,0);
        private const float FarCar=1600,FarParked=1200,FarPerson=800,StillPerson=85,CastCar=420,CastPerson=260,FarSignal=850;

        // Nobody in the town looks just like the player at the start.
        internal const int PlayersOwn=10;
        internal static TownPeople Figures()
        {
            if(loaded==null){var file=Resources.Load<TextAsset>("People/People");if(file!=null){loaded=TownPeople.Parse(file.bytes);Resources.UnloadAsset(file);}else Debug.LogError("People file missing");}
            return loaded;
        }
        private static readonly Unity.Profiling.ProfilerMarker CvInitMark=new Unity.Profiling.ProfilerMarker("VectorLab.CityView.Init");
        private static readonly Unity.Profiling.ProfilerMarker CvMaterialsMark=new Unity.Profiling.ProfilerMarker("VectorLab.CityView.Materials");
        private static readonly Unity.Profiling.ProfilerMarker CvOwnCarsMark=new Unity.Profiling.ProfilerMarker("VectorLab.CityView.OwnCars");
        private static readonly Unity.Profiling.ProfilerMarker CvFleetCarsMark=new Unity.Profiling.ProfilerMarker("VectorLab.CityView.FleetCars");
        private static readonly Unity.Profiling.ProfilerMarker CvPeopleMark=new Unity.Profiling.ProfilerMarker("VectorLab.CityView.People");
        private static readonly Unity.Profiling.ProfilerMarker CvSignalsMark=new Unity.Profiling.ProfilerMarker("VectorLab.CityView.Signals");
        private static readonly Unity.Profiling.ProfilerMarker CvLightsMark=new Unity.Profiling.ProfilerMarker("VectorLab.CityView.Lights");
        private static readonly Unity.Profiling.ProfilerMarker CvModelsMark=new Unity.Profiling.ProfilerMarker("VectorLab.CityView.Models");
        private static readonly Unity.Profiling.ProfilerMarker CvStopsMark=new Unity.Profiling.ProfilerMarker("VectorLab.CityView.Stops");

        public CityView(CityLife life,Transform parent,Func<string,Color,Material> make,IDaytimeRenderer lights,IReadOnlyDictionary<SpatialCityScenery.Part,Material> scenery) : this(life,parent,make,lights,scenery,true)
        {
            var steps=InitStaged(lights,false);while(steps.MoveNext()){}
        }
        public static IEnumerator<float> CreateStaged(CityLife life,Transform parent,Func<string,Color,Material> make,IDaytimeRenderer lights,IReadOnlyDictionary<SpatialCityScenery.Part,Material> scenery,Action<CityView> onReady)
        {
            var view=new CityView(life,parent,make,lights,scenery,true);
            var steps=view.InitStaged(lights,true);
            while(steps.MoveNext())yield return steps.Current;
            onReady(view);
        }
        private CityView(CityLife life,Transform parent,Func<string,Color,Material> make,IDaytimeRenderer lights,IReadOnlyDictionary<SpatialCityScenery.Part,Material> scenery,bool _)
        {
            this.life=life;this.make=make;dayLights=lights;this.scenery=scenery;root=new GameObject("Town life (visual only)");root.transform.SetParent(parent,false);
        }
        private readonly List<(SpatialCityScenery.OverpassLift Lift,Transform Cabin,Transform[] Doors)> bridgeLifts=new List<(SpatialCityScenery.OverpassLift,Transform,Transform[])>();
        private void BuildBridgeDoors()
        {
            bridgeLifts.Clear();
            if(!SpatialCity.Seoul)return;
            var lifts=SpatialCityScenery.OverpassLifts;
            if(lifts.Count==0)return;
            var metal=Make("Bridge lift doors",new Color(.39f,.46f,.52f),.62f,.38f);
            var steel=Make("Bridge lift cabin",new Color(.30f,.35f,.40f),.7f,.45f);
            var lamp=Make("Bridge lift lamp",new Color(.95f,.94f,.88f),0,.2f);
            RenderMaterials.SetGlow(lamp,new Color(1.4f,1.35f,1.2f));
            foreach(var lift in lifts)
            {
                var rot=Quaternion.Euler(0,lift.AlongZ?0:90,0);
                // Always-present cabin moving along the glass shaft.
                var cabin=new GameObject("Overpass lift cabin").transform;
                cabin.SetParent(root.transform,false);
                cabin.localRotation=rot;
                cabin.localPosition=lift.Center;
                void Panel(Vector3 at,Vector3 size,Material mat)
                {
                    var p=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    UnityEngine.Object.Destroy(p.GetComponent<Collider>());
                    p.transform.SetParent(cabin,false);
                    p.transform.localPosition=at;p.transform.localScale=size;
                    p.GetComponent<MeshRenderer>().sharedMaterial=mat;
                }
                // Top surface of cabin floor sits exactly at y = 0 so feet stand flush on the deck.
                Panel(new Vector3(0,-.055f,0),new Vector3(1.56f,.11f,2.02f),steel);
                Panel(new Vector3(0,2.14f,0),new Vector3(1.56f,.08f,2.02f),steel);
                Panel(new Vector3(0,2.09f,0),new Vector3(.95f,.025f,1.2f),lamp);
                foreach(int side in new[]{-1,1})
                    Panel(new Vector3(side*.71f,.92f,0),new Vector3(.05f,.05f,1.94f),metal);
                // Ground (0,1) and upper deck (2,3) sliding bi-parting doors.
                var panels=new Transform[4];
                int idx=0;
                foreach(bool upper in new[]{false,true})
                {
                    var frame=new GameObject("Lift entrance").transform;
                    frame.SetParent(root.transform,false);
                    frame.localRotation=rot;
                    frame.localPosition=lift.Center+rot*new Vector3(0,(upper?(float)SpatialCityScenery.OverpassLift.Height:0)+1.07f,upper?1.075f:-1.075f);
                    foreach(int sign in new[]{-1,1})
                    {
                        var door=GameObject.CreatePrimitive(PrimitiveType.Cube);
                        UnityEngine.Object.Destroy(door.GetComponent<Collider>());
                        door.transform.SetParent(frame,false);
                        door.GetComponent<MeshRenderer>().sharedMaterial=metal;
                        panels[idx++]=door.transform;
                    }
                }
                bridgeLifts.Add((lift,cabin,panels));
            }
            UpdateBridgeLifts();
        }
        public void UpdateBridgeLifts()
        {
            foreach(var item in bridgeLifts)
            {
                var lift=item.Lift;
                item.Cabin.localPosition=lift.Center+Vector3.up*(float)lift.Rise;
                float k=(float)lift.Door;k=k*k*(3-2*k);
                for(int f=0;f<2;f++)
                {
                    float open=lift.Here==f?k:0;
                    float width=.592f-.57f*open;
                    for(int s=0;s<2;s++)
                    {
                        int sign=s==0?-1:1;
                        var panel=item.Doors[f*2+s];
                        panel.localScale=new Vector3(width,2.12f,.05f);
                        panel.localPosition=new Vector3(sign*(.6f-width*.5f),0,0);
                    }
                }
            }
        }
        public void MoveBridgeDoors(SpatialCityScenery.BridgeLift lift,float time)=>UpdateBridgeLifts();

        private IEnumerator<float> InitStaged(IDaytimeRenderer lights,bool staged)
        {
            var sw=System.Diagnostics.Stopwatch.StartNew();
            var swSlice=System.Diagnostics.Stopwatch.StartNew();
            double Mark(){double ms=sw.Elapsed.TotalMilliseconds;sw.Restart();return ms;}
            bool SliceDue()=>staged&&swSlice.ElapsedMilliseconds>=20;
            BuildBridgeDoors();
            using(CvMaterialsMark.Auto())
            {
            colours=new[]{new Color(.84f,.84f,.825f),new Color(.06f,.065f,.07f),new Color(.55f,.57f,.59f),new Color(.23f,.25f,.28f),new Color(.10f,.17f,.32f),new Color(.44f,.06f,.06f),new Color(.72f,.70f,.64f),new Color(.16f,.24f,.22f),
                new Color(.85f,.43f,.09f),new Color(.17f,.34f,.62f),
                // The fire engine, the tow truck, and the car of the player when somebody else brings it.
                new Color(.62f,.035f,.03f),new Color(.90f,.62f,.05f),OwnPaint};
            for(int i=0;i<paints.Length;i++)paints[i]=Painted("Town paint "+i,i,null);
            glass=Make("Town car glass",new Color(.035f,.045f,.05f),0,.95f);dark=Make("Town car trim",new Color(.045f,.045f,.05f),0,.35f);metal=Make("Town car metal",new Color(.62f,.64f,.66f),.85f,.68f);
            tire=Make("Town tire",new Color(.05f,.05f,.052f),0,.18f);taxiSign=Make("Taxi sign",new Color(.95f,.86f,.55f),0,.5f);
            var lampPicture=Resources.Load<Texture2D>("Fleet/Lamps");lampGlass=Pictured("Town lamp glass",Color.white,lampPicture,.85f);
            deadLamp=Make("Dead lamp",new Color(.10f,.10f,.095f),0,.7f);
            for(int i=0;i<3;i++)tails[i]=Make("Town tail lamp "+i,new Color(.45f,.03f,.03f),0,.85f);
            // Unlit lamps show their glass; the saloon of the player has none.
            for(int i=0;i<3;i++)fleetTails[i]=Pictured("Fleet tail lamp "+i,Color.white,lampPicture,.85f);for(int i=0;i<2;i++)fleetHeads[i]=Pictured("Fleet head lamp "+i,Color.white,lampPicture,.9f);
            for(int i=0;i<2;i++)heads[i]=Make("Town head lamp "+i,new Color(.82f,.84f,.86f),.2f,.9f);
            foreach(var set in new[]{tails,fleetTails})
            {
                RenderMaterials.SetGlow(set[1],RenderMaterials.RearLamp(RenderMaterials.RunningLamp));
                RenderMaterials.SetGlow(set[2],RenderMaterials.RearLamp(RenderMaterials.BrakeLamp));
            }
            RenderMaterials.SetGlow(heads[1],new Color(.95f,.92f,.84f));RenderMaterials.SetGlow(fleetHeads[1],new Color(.95f,.92f,.84f));
            }
            double matMs=Mark();
            if(SliceDue()){yield return .05f;swSlice.Restart();}
            figures=Figures();Stage(life);StageRiders();double figMs=Mark();
            if(SliceDue()){yield return .10f;swSlice.Restart();}

            // Those with a file of their own; the others come out of the fleet when the first of them is met.
            for(int i=0;i<CarCatalog.All.Length;i++)
            {
                if(!CarCatalog.All[i].OwnFile)continue;
                using(CvOwnCarsMark.Auto())
                {
                var own=CarView.Load(CarCatalog.All[i].Name);if(own==null)continue;
                float radius=0;foreach(var v in own.Wheel.Vertices)radius=Math.Max(radius,new Vector2(v.y,v.z).magnitude);
                var hubs=TownCar.HubsOf(TownCar.Track,TownCar.FrontAxle,TownCar.RearAxle,radius);
                bodies[i]=Prepare(hubs,TownCar.WheelOf(own,.012f),TownCar.From(own,hubs,radius,.02f,false),TownCar.From(own,hubs,radius,.11f,true),TownCar.From(own,hubs,radius,.2f,true),TownCar.From(own,hubs,radius,.42f,true));
                }
                if(SliceDue()){yield return .16f;swSlice.Restart();}
            }
            double ownCarsMs=Mark();
            BuildStation();double stationMs=Mark();
            if(SliceDue()){yield return .20f;swSlice.Restart();}
            for(int ci=0;ci<life.Cars.Count;ci++)
            {
                var car=life.Cars[ci];
                using(CvFleetCarsMark.Auto())
                {
                if(car.Bus!=null){var bus=BusBody(car.Colour);if(bus!=null)cars.Add(Show(car,bus));}
                else
                {
                    if(!bodies.TryGetValue(car.Model,out var body)&&(body=Fleet(car.Model))!=null)bodies[car.Model]=body;
                    if(body!=null||bodies.TryGetValue(TownFleet.Saloon,out body))cars.Add(Show(car,body));
                }
                }
                if(SliceDue()){yield return .20f+.18f*ci/Math.Max(1,life.Cars.Count);swSlice.Restart();}
            }
            double carsMs=Mark();
            life.PopulateStaff();
            if(figures!=null)for(int i=0;i<life.People.Count;i++)
            {
                using(CvPeopleMark.Auto())
                {
                    var person=life.People[i];
                    var drawn=Show(person,true);
                    people.Add(drawn);
                    if(person.Staff!=null&&person.Staff.GuestIndex>=0)staffModels[person]=drawn;
                }
                if(SliceDue()){yield return .38f+.16f*i/Math.Max(1,life.People.Count);swSlice.Restart();}
            }
            double peopleMs=Mark();
            var glow=new[]{Lit("Red signal",new Color(3,.10f,.06f)),Lit("Yellow signal",new Color(3,1.5f,.08f)),Lit("Green signal",new Color(.08f,2.6f,1.1f)),null};glow[3]=glow[2];
            int crossingCount=SpatialCity.Crossings.Length;
            for(int ci=0;ci<crossingCount;ci++)
            {
                var at=SpatialCity.Crossings[ci];if(!at.Signalled)continue;
                using(CvSignalsMark.Auto())
                foreach(bool along in new[]{true,false})foreach(bool walkers in new[]{true,false})for(int c=0;c<4;c++)
                {
                    if(walkers&&(c==1||!at.Walkers)||c==3&&(walkers||!at.Arrows))continue;
                    var shares=new List<SpatialCityScenery.Share>();
                    var item=Item("Signal lamp",root.transform,Build(SpatialCityScenery.CreateLamps(at.Id,along,walkers,c,shares),true),new[]{glow[c]});item.shadowCastingMode=ShadowCastingMode.Off;Own(item,shares);
                    lamps.Add(new Lamp{At=at,Along=along,Walkers=walkers,Colour=c,Renderer=item});
                }
                if(SliceDue()){yield return .54f+.12f*ci/Math.Max(1,crossingCount);swSlice.Restart();}
            }
            double signalsMs=Mark();
            using(CvLightsMark.Auto())
            {
            var all=SpatialCityScenery.Lanterns;order=new int[all.Count];far=new float[all.Count];farSorted=new float[all.Count];for(int i=0;i<order.Length;i++)order[i]=i;
            street=new Light[lights!=null?48:0];beams=new Light[lights!=null?10:0];
            for(int i=0;i<street.Length;i++)
            {street[i]=lights.CreateFloodLight(root.transform,Vector3.up*7,Vector3.down,true);street[i].name="Street lamp";street[i].intensity=StreetLamp;street[i].range=26;street[i].color=new Color(1,.86f,.66f);}
            if(lights!=null)BuildFarLamps(all);
            // Under the roof of the petrol station, and one at its shop.
            station=new Light[lights!=null?6:0];
            for(int i=0;i<station.Length;i++)
            {
                var at=StationLamp(SpatialCityStation.Sites[0],i);
                station[i]=lights.CreateFloodLight(root.transform,at,Vector3.down,i<4);station[i].name="Station lamp";station[i].range=i<4?16:i==4?7:10;station[i].color=new Color(.96f,.98f,1);station[i].enabled=false;
            }
            BuildHalls(lights);BuildSights(lights);
            }
            double lightsMs=Mark();
            if(SliceDue()){yield return .70f;swSlice.Restart();}
            var modelSteps=BuildModelsStaged(staged,swSlice);
            while(modelSteps.MoveNext()){yield return .70f+.20f*modelSteps.Current;swSlice.Restart();}
            double modelsMs=Mark();
            var busSteps=StageBusStopsStaged(staged,swSlice);
            while(busSteps.MoveNext()){yield return .90f+.05f*busSteps.Current;swSlice.Restart();}
            var standSteps=StageTaxiStandsStaged(staged,swSlice);
            while(standSteps.MoveNext()){yield return .95f+.04f*standSteps.Current;swSlice.Restart();}
            double stopsMs=Mark();
            for(int i=0;i<beams.Length;i++){beams[i]=lights.CreateHeadlight(root.transform,"Town headlights",false);beams[i].enabled=false;beams[i].range=30;beams[i].intensity=2200f;}
            beamBase=beams.Length>0?beams[0].intensity:0;
            double beamsMs=Mark();
            Debug.Log(FormattableString.Invariant($"VECTOR LAB CITYVIEW PROFILE | total={matMs+figMs+ownCarsMs+stationMs+carsMs+peopleMs+signalsMs+lightsMs+modelsMs+stopsMs+beamsMs:F0}ms mat={matMs:F0} fig={figMs:F0} ownCars={ownCarsMs:F0} station={stationMs:F0} cars={carsMs:F0}({cars.Count}) people={peopleMs:F0}({people.Count}) signals={signalsMs:F0}({lamps.Count}) lights={lightsMs:F0} models={modelsMs:F0} stops={stopsMs:F0} beams={beamsMs:F0}"));
        }
        // Lamps beyond those with a light of their own shine as pools on the road, all in one mesh.
        private MeshRenderer farLamps;
        private float farNear;
        private static readonly int FarNear=Shader.PropertyToID("_Near"),FarColour=Shader.PropertyToID("_Colour");
        private void BuildFarLamps(IReadOnlyList<SpatialCityScenery.Lantern> all)
        {
            var shader=Resources.Load<Shader>("VectorLabFarLamps");if(shader==null||!shader.isSupported||all.Count==0)return;
            var points=new List<Vector3>();var ways=new List<Vector2>();var faces=new List<int>();const float wide=15;
            foreach(var l in all)
            {
                var m=l.Head+l.Way*1.5f;int first=points.Count;
                foreach(var way in new[]{new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,-1)})
                {
                    float x=m.x+way.x*wide,z=m.z+way.y*wide;points.Add(new Vector3(x,(float)SpatialCity.Height(x,0,z,out _,out _)+.03f,z));ways.Add(way);
                }
                foreach(int k in new[]{0,1,2,0,2,3})faces.Add(first+k);
            }
            var mesh=new Mesh{name="Far lamps",indexFormat=IndexFormat.UInt32};mesh.SetVertices(points);mesh.SetUVs(0,ways);mesh.SetTriangles(faces,0);mesh.RecalculateBounds();mesh.UploadMeshData(true);meshes.Add(mesh);
            var material=new Material(shader){name="Far lamps"};materials.Add(material);
            farLamps=Item("Far lamps",root.transform,mesh,new[]{material});farLamps.shadowCastingMode=ShadowCastingMode.Off;farLamps.receiveShadows=false;farLamps.enabled=false;
        }
        private static Vector3 StationLamp(SpatialCityStation.Site s,int i)=>i<4?s.Move(i%2==0?270.7f:264.4f,5,(float)SpatialCityStation.MiddleZ+(i<2?-5:5)):i==4?s.Move(260.2f,2.8f,(float)SpatialCityStation.MiddleZ):s.Move(256.5f,4,SpatialCityStation.ShopZ);
        public void Limit(Renderer renderer,Vector3 center,float reach,float cast,bool building=false,float horizon=float.PositiveInfinity)
        {
            if(renderer.shadowCastingMode==ShadowCastingMode.Off)cast=0;
            if(building)
            {
                // Retain large silhouettes and allow for tiles centred beyond their nearest facade.
                var size=renderer.localBounds.size;
                horizon=1400+Mathf.Max(size.x,size.z)+size.y*20;
            }
            if(!float.IsInfinity(horizon)||!float.IsInfinity(reach)||!float.IsInfinity(cast)&&cast>0)
            {
                small.Add((renderer,center,reach,cast,horizon));
                RegisterSmallFade(renderer);
            }
        }
        public void Own(Renderer renderer,List<SpatialCityScenery.Share> shares)
        {
            if(shares==null)return;
            foreach(var s in shares)
            {
                if(!parts.TryGetValue(s.Stand,out var list))parts.Add(s.Stand,list=new List<(MeshRenderer,int,int)>());
                list.Add(((MeshRenderer)renderer,s.First,s.Count));
            }
        }
        // Takes a pole out of the standing town and shows it as a body of its own.
        private void Fell(TownPoles.Pole pole)
        {
            if(parts.TryGetValue(pole.Number,out var list))foreach(var part in list)
            {
                // The town's own shape stays whole for the next time it is built.
                var filter=part.Renderer.GetComponent<MeshFilter>();var mesh=filter.sharedMesh;if(!meshes.Contains(mesh)){mesh=UnityEngine.Object.Instantiate(mesh);meshes.Add(mesh);filter.sharedMesh=mesh;}var vertices=mesh.vertices;
                for(int i=0;i<part.Count;i++)vertices[part.First+i]=vertices[part.First];
                mesh.vertices=vertices;part.Renderer.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.DynamicGeometry;
            }
            var go=new GameObject("Fallen pole");go.transform.SetParent(root.transform,false);
            foreach(var part in SpatialCityScenery.StandParts)
            {
                var data=SpatialCityScenery.CreateStand(pole.Number,part);if(data==null)continue;
                var item=Item(part.ToString(),go.transform,Build(data),new[]{part==SpatialCityScenery.Part.Lamp?deadLamp:scenery[part]});
                item.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.DynamicTransform;
            }
            var stub=Item("Stub",root.transform,Build(SpatialCityScenery.CreateStub(pole.Number)),new[]{scenery[SpatialCityScenery.Part.Metal]});stub.transform.localPosition=pole.Stand.Foot;
            fallen.Add(new FallenPole{Pole=pole,Root=go.transform});
        }
        private Material Make(string name,Color color,float metallic,float smooth)
        {
            var m=make(name,color);materials.Add(m);
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metallic);foreach(string s in new[]{"_Smoothness","_Glossiness"})if(m.HasProperty(s))m.SetFloat(s,smooth);
            m.enableInstancing=true;return m;
        }
        private Material Lit(string name,Color glow){var m=Make(name,new Color(Math.Min(1,glow.r)*.5f,Math.Min(1,glow.g)*.5f,Math.Min(1,glow.b)*.5f),0,.6f);RenderMaterials.SetGlow(m,glow);return m;}
        private Mesh Build(SpatialDrivingRoadPreset.SurfaceMesh data)=>Build(data,false);
        private Mesh Build(SpatialDrivingRoadPreset.SurfaceMesh data,bool readable)
        {
            var mesh=new Mesh{name="Town piece"};mesh.vertices=data.Vertices;mesh.normals=data.Normals;mesh.SetUVs(0,data.Uv);mesh.SetTriangles(data.High,0);mesh.RecalculateBounds();if(!readable)mesh.UploadMeshData(true);meshes.Add(mesh);return mesh;
        }
        private static MeshRenderer Item(string name,Transform parent,Mesh mesh,Material[] list)
        {
            var item=new GameObject(name);item.transform.SetParent(parent,false);item.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=item.AddComponent<MeshRenderer>();r.sharedMaterials=list;return r;
        }
        private Body Prepare(Vector3[] hubs,TownCar wheel,params TownCar[] shapes)
        {
            var body=new Body{Hubs=hubs,Shapes=shapes,Meshes=new Mesh[shapes.Length],Looks=new int[shapes.Length][]};
            for(int i=0;i<shapes.Length;i++)
            {
                if(i>0&&shapes[i]==shapes[i-1]){body.Meshes[i]=body.Meshes[i-1];body.Looks[i]=body.Looks[i-1];continue;}
                body.Meshes[i]=Build(shapes[i],out body.Looks[i],i==0);
            }
            if(wheel!=null)body.Wheel=Build(wheel,out body.WheelLooks);
            return body;
        }
        private Material Pictured(string name,Color color,Texture2D picture,float smooth)
        {
            var m=Make(name,color,0,smooth);m.SetShaderPassEnabled("MotionVectors",true);foreach(string slot in new[]{"_BaseColorMap","_MainTex"})if(picture!=null&&m.HasProperty(slot))m.SetTexture(slot,picture);return m;
        }
        // The paint of a fleet body is grey in its picture and takes the colour.
        private Material Paint(Body body,int colour)
        {
            if(body.Skin==null)return paints[colour];
            if(!body.Paints.TryGetValue(colour,out var m))body.Paints[colour]=m=Painted("Fleet paint "+colour,colour,body.Skin);return m;
        }
        // Silver, greys, blue and green have metal in them, black a little; white, red, beige and orange are plain. Some are due for a wash.
        private static readonly float[] Metal={.08f,.4f,1,.9f,.8f,.25f,.15f,.6f,0,.7f,.05f,0,.6f},Dust={.35f,.55f,.3f,.6f,.25f,.2f,.5f,.4f,.3f,.35f,.15f,.45f,.1f};
        private Material Painted(string name,int colour,Texture2D skin)
        {
            var m=CarLacquer.Make(name,colours[colour],Metal[colour],Dust[colour],skin);if(m!=null){materials.Add(m);return m;}
            return Pictured(name,colours[colour],skin,.80f);
        }
        private static TownFleet vehicles,things;
        private static TownFleet Read(string name,ref TownFleet kept)
        {
            if(kept==null){var file=Resources.Load<TextAsset>("Fleet/"+name);if(file!=null){kept=TownFleet.Parse(file.bytes);Resources.UnloadAsset(file);}else Debug.LogError("Fleet file missing: "+name);}
            return kept;
        }
        public static TownFleet Vehicles=>Read("Fleet",ref vehicles);
        internal static TownFleet Things()=>Read("Props",ref things);
        private Body Fleet(int model)
        {
            string name=TownFleet.Models[model].Name;var e=Read("Fleet",ref vehicles)?.Find(name);if(e==null)return null;var shell=TownCabin.Hollow(e.Body);
            // Few enough triangles to be drawn whole until far away.
            var whole=TownCar.Join(shell,e.Wheel,0);var body=Prepare(e.Body.Hubs,e.Wheel,shell,whole,whole,TownCar.Join(shell,e.Wheel,.16f));
            body.Skin=Resources.Load<Texture2D>("Fleet/"+name);body.WheelSkin=e.OwnWheel?Resources.Load<Texture2D>("Fleet/"+name+"_wheel"):body.Skin;
            bool own=e.Body.Indices[(int)TownCar.Look.Paint].Length==0;body.Trim=own?CarLacquer.Make("Fleet body "+name,Color.white,0,.3f,body.Skin,true):null;
            if(body.Trim!=null)materials.Add(body.Trim);else body.Trim=Pictured("Fleet trim "+name,Color.white,body.Skin,own?.72f:.38f);body.Rubber=Pictured("Fleet wheel "+name,Color.white,body.WheelSkin,.36f);return body;
        }
        private Mesh Build(TownCar shape,out int[] looks,bool readable=false)
        {
            var mesh=new Mesh{name="Town car",indexFormat=IndexFormat.UInt32};mesh.vertices=shape.Vertices;mesh.normals=shape.Normals;
            if(shape.U!=null){var uv=new Vector2[shape.U.Length];for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(shape.U[i],shape.V[i]);mesh.uv=uv;}
            var used=new List<int>();for(int k=0;k<TownCar.Looks;k++)if(shape.Indices[k].Length>0)used.Add(k);
            mesh.subMeshCount=used.Count;for(int k=0;k<used.Count;k++)mesh.SetTriangles(shape.Indices[used[k]],k,false);
            mesh.RecalculateBounds();if(!readable)mesh.UploadMeshData(true);meshes.Add(mesh);looks=used.ToArray();return mesh;
        }
        private Material Of(Body body,int look,Material paint,int tail,int head)
        {
            if(body.Skin!=null)switch((TownCar.Look)look)
            {
                case TownCar.Look.Dark:return body.Trim;case TownCar.Look.Tire:return body.Rubber;case TownCar.Look.Cargo:return lampGlass;
                case TownCar.Look.Tail:return fleetTails[tail];case TownCar.Look.Head:return fleetHeads[head];
            }
            switch((TownCar.Look)look)
            {
                case TownCar.Look.Paint:return paint;case TownCar.Look.Glass:return glass;case TownCar.Look.Metal:return metal;case TownCar.Look.Tail:return tails[tail];
                case TownCar.Look.Head:return heads[head];case TownCar.Look.Tire:return tire;
            }
            return dark;
        }
        private DrawnCar Show(CityLife.Car car,Body body)
        {
            var d=new DrawnCar{Car=car,Body=body,Shape=car.Model,Paint=Paint(body,car==life.Own?Own_:car.Unit!=null?11:car.Kind==CityLife.Kind.Taxi?car.Colour%2==0?8:0:car.Kind==CityLife.Kind.Van?car.Colour%3==0?9:0:car.Colour%8)};
            d.Renderer=Item("Town car",root.transform,body.Meshes[0],Array.Empty<Material>());d.Root=d.Renderer.gameObject;d.Filter=d.Root.GetComponent<MeshFilter>();
            d.Renderer.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.DynamicTransform;
            d.Renderer.motionVectorGenerationMode=MotionVectorGenerationMode.Object;
            if(body.Wheel!=null)
            {
                d.Wheels=new Transform[4];d.WheelRenderers=new Renderer[4];var list=new Material[body.WheelLooks.Length];for(int i=0;i<list.Length;i++)list[i]=Of(body,body.WheelLooks[i],metal,0,0);
                for(int i=0;i<4;i++){var wr=Item("Wheel",d.Root.transform,body.Wheel,list);d.WheelRenderers[i]=wr;d.Wheels[i]=wr.transform;d.Wheels[i].localPosition=body.Hubs[i];}
            }
            if(car.Kind==CityLife.Kind.Taxi)
            {
                // Lit cap over the small sign of the model: Korean taxis carry a wide one.
                float top=0;foreach(var v in body.Shapes[0].Vertices)if(Math.Abs(v.x)<.1f&&Math.Abs(v.z+.05f)<.3f)top=Math.Max(top,v.y);
                var b=new MapBuilder();b.Box(-.30f,.30f,top-.02f,top+.13f,-.06f,.11f);d.Sign=Item("Taxi sign",d.Root.transform,Build(b.ToMesh()),new[]{taxiSign});
            }
            return d;
        }
        private int Number(int look){int number=look*7%figures.People.Length;return number==PlayersOwn?(number+1)%figures.People.Length:number;}
        public bool IsWoman(int look)=>figures!=null&&figures.People[Number(look)].Woman;
        private int Number(CityLife.Person p)=>p.Figure>=0?p.Figure%figures.People.Length:Number(p.Look);
        private DrawnPerson Show(CityLife.Person person,bool lazy=false)
        {
            if(person.Crew!=null)while(CityLooks.Suit(person.Look))person.Look++;
            if(person.Staff!=null&&(person.Staff.Role==CityLife.StaffRole.PalaceGuard||person.Staff.Role==CityLife.StaffRole.PalaceOfficer))
                while(figures.People[Number(person)].Woman)person.Look++;
            int number=Number(person);var who=figures.People[number];bool inTown=person.Pace>0;var set=CityLooks.Of(person.Look,who.Woman,who.Name.StartsWith("Business"),person.Runner,person.Bike!=null);if(person.Crew!=null)Uniform(ref set);if(person.Figure>=0)set=default;int key=number*3+set.Clothes;
            // Nothing on the head that meets a roof, and no bag at work or in a seat.
            if(!inTown||person.Even){set.Pack=false;if(set.Hat==CityLooks.Hat.Brim)set.Hat=CityLooks.Hat.None;}
            if(!looks.TryGetValue(key,out var look))
            {
                Mesh[] list=null;for(int c=0;c<CityLooks.Clothes;c++)if(looks.TryGetValue(number*3+c,out var same))list=same.Meshes;bool made=list!=null;list??=new Mesh[TownPeople.Levels];var joints=new Matrix4x4[TownPeople.Bones];for(int i=0;i<joints.Length;i++)joints[i]=Matrix4x4.Translate(-who.Joints[i]);
                bool hair=who.Shapes[0].Triangles[2].Length>0;
                for(int l=0;l<list.Length&&!made;l++)
                {
                    var shape=who.Shapes[l];int n=shape.Vertices.Length;var mesh=list[l]=new Mesh{name=who.Name+" "+l};meshes.Add(mesh);var uv=new Vector2[n];var weights=new BoneWeight[n];
                    for(int i=0;i<n;i++)
                    {
                        uv[i]=new Vector2(shape.U[i],shape.V[i]);int k=i*4;
                        weights[i]=new BoneWeight{boneIndex0=shape.Bones[k],boneIndex1=shape.Bones[k+1],boneIndex2=shape.Bones[k+2],boneIndex3=shape.Bones[k+3],
                            weight0=shape.Shares[k]/255f,weight1=shape.Shares[k+1]/255f,weight2=shape.Shares[k+2]/255f,weight3=shape.Shares[k+3]/255f};
                    }
                    mesh.vertices=shape.Vertices;mesh.normals=shape.Normals;mesh.uv=uv;mesh.boneWeights=weights;mesh.bindposes=joints;mesh.subMeshCount=hair?3:2;
                    for(int p=0;p<mesh.subMeshCount;p++)mesh.SetTriangles(shape.Triangles[p],p,false);
                    mesh.RecalculateBounds();mesh.RecalculateTangents();
                    // Hands that close round what they hold, as far as one sees it.
                    if(l<2)foreach(bool left in new[]{true,false})
                    {
                        var closed=(Vector3[])shape.Vertices.Clone();var turned=(Vector3[])shape.Normals.Clone();new GripHand(who,shape,left).Close(closed,turned);for(int i=0;i<n;i++){closed[i]-=shape.Vertices[i];turned[i]-=shape.Normals[i];}mesh.AddBlendShapeFrame(left?"Left grip":"Right grip",100,closed,turned,null);
                    }
                }
                var parts=new List<Material>();
                foreach(string part in hair?new[]{"body","head","opacity"}:new[]{"body","head"})
                {
                    var saved=RenderMaterials.IsHdrp?Resources.Load<Material>("Surfaces/"+(part=="opacity"?"PersonHair":"Person")):null;
                    var m=saved!=null?new Material(saved):make(who.Name,new Color(.6f,.5f,.45f));m.name=who.Name+" "+part;materials.Add(RenderMaterials.Moving(RenderMaterials.AdoptFade(m,true)));parts.Add(m);
                    var picture=part=="body"&&set.Clothes>0?Resources.Load<Texture2D>("People/"+who.Name+"_body_color_"+(set.Clothes+1)):null;if(picture==null)picture=Resources.Load<Texture2D>("People/"+who.Name+"_"+part+"_color");foreach(string slot in new[]{"_BaseColorMap","_MainTex"})if(picture!=null&&m.HasProperty(slot))m.SetTexture(slot,picture);
                    if(part=="opacity"){if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.14f);continue;}
                    if(saved!=null)m.SetTexture("_NormalMap",Resources.Load<Texture2D>("People/"+who.Name+"_"+part+"_normal"));
                    if(part=="head"&&m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.36f);
                }
                look=(list,parts.ToArray());looks.Add(key,look);
            }
            bool deferRoot=lazy&&person.Staff!=null;
            var d=new DrawnPerson{Person=person,Look=who,Meshes=look.Meshes,Materials=person.Crew!=null?Wears(key,look.Materials):look.Materials,Number=person.Look,Figure=number,Key=key,Set=set,Scale=person.Even?1:.965f+.07f*(person.Look*37%100)/100f,Root=deferRoot?null:new GameObject("Person")};
            if(!deferRoot){d.Root.transform.SetParent(root.transform,false);d.Root.transform.localScale=Vector3.one*d.Scale;person.Embody(figures,who,d.Scale);}
            if(!lazy)EnsureRig(d);return d;
        }
        private void EnsureRig(DrawnPerson d)
        {
            if(d.Renderer!=null)return;
            if(d.Root==null)
            {
                d.Root=new GameObject("Person");d.Root.transform.SetParent(root.transform,false);d.Root.transform.localScale=Vector3.one*d.Scale;
                d.Person.Embody(figures,d.Look,d.Scale);
            }
            d.Bones=new Transform[TownPeople.Bones];
            for(int i=0;i<d.Bones.Length;i++)
            {
                d.Bones[i]=new GameObject(((TownPeople.Bone)i).ToString()).transform;int up=TownPeople.Parent[i];d.Bones[i].SetParent(up<0?d.Root.transform:d.Bones[up],false);
                d.Bones[i].localPosition=d.Look.Joints[i]-(up<0?Vector3.zero:d.Look.Joints[up]);
            }
            d.Renderer=d.Root.AddComponent<SkinnedMeshRenderer>();d.Renderer.sharedMesh=d.Meshes[2];d.Renderer.bones=d.Bones;d.Renderer.rootBone=d.Root.transform;d.Renderer.sharedMaterials=d.Materials;
            d.Renderer.localBounds=new Bounds(new Vector3(0,.9f,.3f),new Vector3(2.2f,2.4f,4));d.Renderer.skinnedMotionVectors=false;
            d.Renderer.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.Off;d.Level=-1;d.ClosedIn=-1;Wear(d,d.Set);
        }
        private static void DropRig(DrawnPerson d)
        {
            if(d.Renderer==null||d.Renderer.enabled||d.Bike!=null||d.Umbrella!=null||d.Phone!=null||d.Parcel!=null||d.Thing!=null||d.Person.Within&&d.Person.Staff==null)return;
            if(d.GuardArms!=null){UnityEngine.Object.Destroy(d.GuardArms.gameObject);d.GuardArms=null;}
            d.GuardDress.Clear();
            if(d.Person.Staff!=null&&d.Root!=null)
            {
                UnityEngine.Object.Destroy(d.Root);d.Root=null;d.Renderer=null;d.Bones=null;d.Worn.Clear();d.Level=-1;d.ClosedIn=-1;d.ClosedLeft=d.ClosedRight=0;return;
            }
            if(d.Bones!=null)for(int i=0;i<d.Bones.Length;i++)if(TownPeople.Parent[i]<0&&d.Bones[i]!=null)UnityEngine.Object.Destroy(d.Bones[i].gameObject);
            d.Worn.Clear();UnityEngine.Object.Destroy(d.Renderer);d.Renderer=null;d.Bones=null;d.Level=-1;d.ClosedIn=-1;d.ClosedLeft=d.ClosedRight=0;
        }

        private Vector3 camFwd;
        private float coneCos;
        // Horizontal envelope of the whole camera frustum, with a margin for long buses.
        // Leave nearby and shadow-casting vehicles active even when they are out of shot.
        private bool OutsideCarView(float x,float z,float distanceSq)
        {
            if(!hasCamFwd || distanceSq<55*55)return false;
            float dot=x*camFwd.x+z*camFwd.z;
            if(dot<0 && dot*dot>.0625f*distanceSq)return true;
            return distanceSq>CastCar*CastCar && coneCos>0 && (dot<0 || dot*dot<coneCos*coneCos*distanceSq);
        }
        private bool hasCamFwd,currentJump;
        private Vector3 lastLanternEye=new Vector3(1e9f,0,1e9f);
        private int lastLanternFallen=-1,lastLanternMost=-1;
        private bool lastLanternLit;
        // Share runs over the last tick of the drive, like the pose of the player's car.
        public void Draw(float share,Vector3 eye,in SpatialSkyClock.Look look,float seconds,float rain=0)
        {
            clock+=seconds;step=seconds;newRiders=newBusRiders=0;baked=0;Glow(look);WriteRecord(seconds);
            TrackBudget(seconds);
            hasCamFwd=Watcher!=null;if(hasCamFwd){camFwd=Watcher.transform.forward;
                float half=Watcher.fieldOfView*.5f*Mathf.Deg2Rad;
                float radius=Mathf.Atan(Mathf.Tan(half)*Mathf.Sqrt(1+Watcher.aspect*Watcher.aspect));
                float pitch=Mathf.Asin(Mathf.Clamp(Mathf.Abs(camFwd.y),0,1));
                coneCos=Watcher.orthographic?0:Mathf.Cos(Mathf.Min(Mathf.PI*.5f,radius+pitch+.09f));
                camFwd.y=0;float fl=camFwd.magnitude;if(fl>.01f)camFwd/=fl;else hasCamFwd=false;}
            bool jump=(eye-seenFrom).sqrMagnitude>400;currentJump=jump;
            ShowDeep(eye,jump);bool lit=look.Lamps>0;double alpha=(life.Tick-1+share)/CityLife.TicksPerStep;
            if(!Deep)for(int i=0;i<cars.Count;i++){Redress(i);var dc=cars[i];Draw(dc,alpha,share,eye,Lamps(i,look,rain));if(!dc.Active)continue;if(dc.Car.Unit!=null)Equip(dc,alpha,eye);if(dc.Car.Bus!=null)DrawBus(dc,alpha,eye);else if(!dc.Car.Parked)Ride(dc,i,alpha,eye);}
            Beacons(eye,look.Lamps>0&&!Deep);if(!Deep)for(int i=0;i<people.Count;i++)
            {
                var dp=people[i];var q=dp.Person;
                // Inside a car they are drawn with it.
                if(q.Doing==CityLife.Doing.Aboard||q.Act==CityLife.Act.Away)
                {
                    if(dp.Root is null&&dp.Renderer is null)continue;
                    See(dp,false);ShowWorn(dp,false,false);Show(dp,0);HideHeld(dp);continue;
                }
                if(q.Staff!=null&&dp.Root is null&&dp.Renderer is null)
                {
                    float maxR=q.Staff.Indoors?FarGuest:FarVisitor;
                    float sdx=(float)q.Position.X-eye.x,sdz=(float)q.Position.Z-eye.z;
                    if(sdx*sdx+sdz*sdz>maxR*maxR)continue;
                }
                if(dp.Number!=q.Look){if(dp.Bike!=null)UnityEngine.Object.Destroy(dp.Bike.Root);if(dp.Root!=null)UnityEngine.Object.Destroy(dp.Root);people[i]=dp=Show(q,true);}
                Draw(dp,alpha,eye,rain);
            }
            while(fallen.Count<life.Poles.Fallen.Count)Fell(life.Poles.Fallen[fallen.Count]);
            foreach(var f in fallen)
            {
                var p=f.Pole;var t=TownPeople.Turn.Blend(p.TurnedBefore,p.Turned,share);f.Root.localPosition=p.Before+(p.Position-p.Before)*share-t*p.Center;f.Root.localRotation=new Quaternion(t.X,t.Y,t.Z,t.W);
            }
            // An eighth of them in every picture; all when the view jumps.
            seenFrom=eye;
            var swJump=jump?System.Diagnostics.Stopwatch.StartNew():null;
            double JMark(){if(swJump==null)return 0;double ms=swJump.Elapsed.TotalMilliseconds;swJump.Restart();return ms;}
            FrameMarkers.Took("town movers");ShowModels(eye,jump);double jModels=JMark();FrameMarkers.Took("town models");DrawGuests(eye,jump);double jGuests=JMark();FrameMarkers.Took("town guests");ShowStation(eye);FrameMarkers.Took("town halls below");ShowSights(eye,look.Lamps);DrawVisitors(eye,jump,look.Lamps,rain);double jVisitors=JMark();FrameMarkers.Took("town visitors");ShowPark(eye,look.Lamps);FrameMarkers.Took("town station");ShowDoors(eye,seconds,jump);ShowSliders(eye,seconds);double jDoors=JMark();FrameMarkers.Took("town doors");ShowRooms(eye,jump,look.Lamps);double jRooms=JMark();FrameMarkers.Took("town rooms");ShowHalls(eye,look.Lamps);double jHalls=JMark();FrameMarkers.Took("town halls");
            if(jump)Debug.Log(FormattableString.Invariant($"VECTOR LAB CITYVIEW JUMP | total={jModels+jGuests+jVisitors+jDoors+jRooms+jHalls:F0}ms models={jModels:F0} guests={jGuests:F0} visitors={jVisitors:F0} doors={jDoors:F0} rooms={jRooms:F0} halls={jHalls:F0}"));
            int slice=turn++ & 7;
            if(jump)Array.Clear(lastScale,0,lastScale.Length);
            if(RefreshSlice(slice,eye,jump))
            for(int i=jump?0:slice;i<small.Count;i+=jump?1:8)
            {
                var (drawn,center,reach,cast,horizon)=small[i];float dx=center.x-eye.x,dz=center.z-eye.z;float r=DetailDistance(reach);
                if(detailPressure>0 && horizon<r)
                {
                    float slack=1-detailPressure;
                    r=Mathf.Lerp(horizon,Mathf.Max(horizon,Mathf.Min(r,4500)),slack*slack);
                }
                bool enabled=drawn.enabled;
                if(enabled)r*=1.075f;
                bool near=dx*dx+dz*dz<r*r;
                bool hasShadowLimit=cast>0&&!float.IsInfinity(cast);
                bool casts=false;
                if(near&&hasShadowLimit){float c=Mathf.Lerp(cast,Mathf.Min(cast,260f),detailPressure)*(drawn.shadowCastingMode==ShadowCastingMode.Off?1:1.05f);casts=dx*dx+dz*dz<c*c;}
                UpdateSmallTarget(i,drawn,near,hasShadowLimit,casts,jump);
            }
            StepSmallFades(seconds,jump);
            foreach(var lamp in lamps)
            {
                bool on;double ax=lamp.At.X-eye.x,az=lamp.At.Z-eye.z;
                if(ax*ax+az*az>FarSignal*FarSignal)on=false;
                else if(lamp.Walkers){var w=life.WalkSignal(lamp.At,lamp.Along);on=lamp.Colour==0?w==CityLife.Walk.Stop:w==CityLife.Walk.Go||w==CityLife.Walk.Blink&&life.World.Time%1<.5;}
                else if(lamp.At.Arrows)
                {
                    // Red stays on beside the arrow; the end of either is shown by the yellow one.
                    var on_=life.Signal(lamp.At,lamp.Along,out _);var turn=life.Signal(lamp.At,lamp.Along,out _,true);
                    on=lamp.Colour==3?turn==SignalColor.Green:lamp.Colour==2?on_==SignalColor.Green:lamp.Colour==1?on_==SignalColor.Yellow||turn==SignalColor.Yellow:on_==SignalColor.Red&&turn!=SignalColor.Yellow;
                }
                else on=(int)life.Signal(lamp.At,lamp.Along,out _)==(lamp.Colour==0?(int)SignalColor.Red:lamp.Colour==1?(int)SignalColor.Yellow:(int)SignalColor.Green);
                if(lamp.On!=on){lamp.Renderer.enabled=on;lamp.On=on;}
            }
            // The lamps belong to the nearest station.
            var site=SpatialCityStation.Sites[0];double closest=double.MaxValue;foreach(var s in SpatialCityStation.Sites){double gx=eye.x-268-s.DX,gz=eye.z-s.Middle,g=gx*gx+gz*gz;if(g<closest){closest=g;site=s;}}
            bool atStation=lit&&closest<130*130;if(atStation)for(int i=0;i<station.Length;i++)station[i].transform.localPosition=StationLamp(site,i);
            for(int i=0;i<station.Length;i++){if(station[i].enabled!=atStation)station[i].enabled=atStation;if(atStation)station[i].intensity=StreetLamp*look.Lamps*(i<4?.8f:.3f);}
            int most=DetailScale>=1?48:DetailScale>=.9f?28:14;
            bool inOrNearTunnel=SpatialCityScenery.InTunnel(eye.x,eye.z)||SpatialCityScenery.InTunnel(eye.x+60,eye.z)||SpatialCityScenery.InTunnel(eye.x-60,eye.z)||SpatialCityScenery.InTunnel(eye.x,eye.z+60)||SpatialCityScenery.InTunnel(eye.x,eye.z-60);
            if(farLamps!=null&&farLamps.enabled!=lit)farLamps.enabled=lit;
            if(!lit&&!inOrNearTunnel){for(int i=0;i<street.Length;i++)if(street[i].enabled)street[i].enabled=false;foreach(var b in beams)if(b.enabled)b.enabled=false;return;}
            var all=SpatialCityScenery.Lanterns;
            bool needSort=lit!=lastLanternLit||most!=lastLanternMost||fallen.Count!=lastLanternFallen||(eye-lastLanternEye).sqrMagnitude>16f;
            if(needSort)
            {
                lastLanternEye=eye;lastLanternFallen=fallen.Count;lastLanternLit=lit;lastLanternMost=most;
                var gone=fallen;bool dark(int lantern){for(int g=0;g<gone.Count;g++)if(gone[g].Pole.Stand.Lantern==lantern)return true;return false;}
                for(int i=0;i<far.Length;i++){var h=all[i].Head;bool tun=SpatialCityScenery.InTunnel(h.x,h.z);far[i]=dark(i)||(!lit&&!tun)?float.MaxValue:(h.x-eye.x)*(h.x-eye.x)+(h.z-eye.z)*(h.z-eye.z);order[i]=i;}
                Array.Copy(far,farSorted,far.Length);Array.Sort(farSorted,order);
            }
            if(farLamps!=null&&lit)
            {
                float targetNear=most<order.Length&&far[order[most]]<float.MaxValue?Mathf.Sqrt(far[order[most]]):1e6f;
                farNear=farNear<=0||Mathf.Abs(targetNear-farNear)>400?targetNear:Mathf.Lerp(farNear,targetNear,.15f);
                farLamps.sharedMaterial.SetFloat(FarNear,farNear);
                farLamps.sharedMaterial.SetVector(FarColour,new Vector4(.24f,.170f,.092f)*look.Lamps);
            }
            for(int i=0;i<street.Length;i++)
            {
                bool valid=i<most&&i<order.Length&&far[order[i]]<float.MaxValue;
                if(!valid){if(street[i].enabled)street[i].enabled=false;continue;}
                var l=all[order[i]];bool tun=SpatialCityScenery.InTunnel(l.Head.x,l.Head.z);
                if(!street[i].enabled)street[i].enabled=true;
                street[i].transform.localPosition=l.Head-Vector3.up*.05f;
                street[i].transform.localRotation=tun?Quaternion.LookRotation(Vector3.down,Vector3.forward):Quaternion.LookRotation(Vector3.down+l.Way*.25f,l.Way);
                street[i].color=tun?new Color(.88f,.94f,1f):new Color(1,.86f,.66f);
                street[i].range=tun?36f:26f;
                street[i].spotAngle=tun?148f:130f;
                // Smoothly fade outer pooled streetlights into FarLamps so lights never pop/flicker at the boundary.
                float dist=Mathf.Sqrt(far[order[i]]);
                float edgeFade=!tun&&farLamps!=null&&farNear>30?Mathf.Clamp01((farNear+14f-dist)/22f):1f;
                // Tunnel LEDs stay bright cool-white 24/7; outdoor street lamps follow night/evening look.Lamps.
                street[i].intensity=tun?StreetLamp*(lit?1.55f:2.8f):StreetLamp*look.Lamps*Mathf.Clamp(l.Tall*l.Tall/55,1,2.4f)*edgeFade;
            }
            if(!lit){foreach(var b in beams)if(b.enabled)b.enabled=false;return;}
            // Headlights of the nearest moving cars, sorted by distance with smooth range fade so wet-road reflections never flash on/off.
            nearBeams.Clear();
            foreach(var d in cars)
            {
                if(!d.Active||d.Car.Hidden||d.Car.Parked||d.Car.Empty||d.Car.Loose||d.Car.LampsGone(true)||d.Lit%2!=1)continue;
                var p=d.Root.transform.localPosition;float away=(p-eye).magnitude;
                if(away>95f)continue;
                nearBeams.Add((away,d));
            }
            nearBeams.Sort((a,b)=>a.Away.CompareTo(b.Away));
            int used=0;
            for(int k=0;k<nearBeams.Count&&used<beams.Length;k++)
            {
                var (away,d)=nearBeams[k];
                float fade=Mathf.Clamp01((95f-away)/22f)*look.Lamps;
                if(fade<=.01f)continue;
                var p=d.Root.transform.localPosition;
                beams[used].enabled=true;
                beams[used].intensity=beamBase*fade;
                beams[used].transform.localPosition=p+d.Root.transform.localRotation*new Vector3(0,.65f,(float)d.Car.Body.Length*.5f);
                beams[used].transform.localRotation=d.Root.transform.localRotation*Quaternion.Euler(11,0,0);
                used++;
            }
            for(;used<beams.Length;used++)beams[used].enabled=false;
        }
        private void Draw(DrawnCar d,double alpha,float share,Vector3 eye,bool lit)
        {
            var car=d.Car;if(car.Hidden){d.SetVisible(false);return;}lit&=!car.Empty;if(DrawBody(d,share,eye,lit))return;Rest(d);
            // Fast path for stationary parked cars: skip Pose/Height/Terrain queries completely.
            if(car.Parked&&d.Placed)
            {
                var pd=d.PlacedAt-eye;float awaySq=pd.sqrMagnitude;float maxFar=CarDistance(true);
                bool pSeen=awaySq<maxFar*maxFar;
                bool outside=pSeen&&OutsideCarView(pd.x,pd.z,awaySq);
                if(outside)pSeen=false;
                float pAway=pSeen||d.Active?Mathf.Sqrt(awaySq):maxFar;
                float pFadeBand=Mathf.Clamp(maxFar*.12f,18f,45f);
                float pTarget=pSeen?Mathf.Clamp01((maxFar-pAway)/pFadeBand):0f;
                if(!pSeen&&!d.Active){d.Fade=0f;d.ShadowFade=0f;return;}
                if(outside||currentJump)d.Fade=pTarget;
                else d.Fade=Mathf.MoveTowards(d.Fade,pTarget,Mathf.Max(Mathf.Min(step,.08f),.016f)*3.5f);
                bool pShow=d.Fade>.005f;
                if(!pShow){d.SetVisible(false);d.Fade=0f;d.ShadowFade=0f;return;}
                d.SetVisible(true);
                float pShadowTarget=Mathf.Clamp01((CastCar-pAway)/22f);
                d.ShadowFade=currentJump?pShadowTarget:Mathf.MoveTowards(d.ShadowFade,pShadowTarget,Mathf.Max(Mathf.Min(step,.08f),.016f)*2.4f);
                Cast(d.Renderer,d.ShadowFade>.005f);
                if(car.Dents.Count!=d.Dents&&!car.Crumpled)Bend(d);
                float pEdge(float at,int below)=>d.Level<0?at:d.Level<=below?at+2.5f:at-1.5f;
                int pLevel=d.Bent!=null?0:pAway<pEdge(32,0)?0:pAway<pEdge(95,1)?1:pAway<pEdge(170,2)?2:3;Dress(d,pLevel,lit);
                ApplyCarFade(d,d.Fade,d.ShadowFade);
                return;
            }
            CityLife.Pose(car,alpha,out var p,out double heading,out var v);

            if(car.Loose){p-=v*((1-share)/120.0);heading-=car.Spin*(1-share)/120.0;}
            float dx=(float)p.X-eye.x,dz=(float)p.Z-eye.z;float flatSq=dx*dx+dz*dz;float farLim=CarDistance(car.Parked);
            bool outOfView=OutsideCarView(dx,dz,flatSq);
            if(outOfView||(!d.Active&&flatSq>farLim*farLim))
            {
                d.SetVisible(false);d.Fade=0f;d.ShadowFade=0f;return;
            }
            if(!lit&&!car.Empty&&SpatialCityScenery.InTunnel(p.X,p.Z))lit=true;
            var place=new Vector3((float)p.X,(float)SpatialCity.TrafficHeight(p.X,car.Ground,p.Z,out double sx,out double sz),(float)p.Z);float away=(place-eye).magnitude;bool seen=away<farLim;
            float carFadeBand=Mathf.Clamp(farLim*.10f,18f,50f);
            float carTarget=seen?Mathf.Clamp01((farLim-away)/carFadeBand):0f;
            float carDelta=Mathf.Max(Mathf.Min(step,.08f),.016f)*4.0f;
            d.Fade=currentJump?carTarget:Mathf.MoveTowards(d.Fade,carTarget,carDelta);
            bool showCar=d.Fade>.005f;
            d.SetVisible(showCar);if(!showCar){d.Fade=0f;d.ShadowFade=0f;return;}
            float carShadowTarget=Mathf.Clamp01((CastCar-away)/22f);
            d.ShadowFade=currentJump?carShadowTarget:Mathf.MoveTowards(d.ShadowFade,carShadowTarget,Mathf.Max(Mathf.Min(step,.08f),.016f)*2.4f);
            Cast(d.Renderer,d.ShadowFade>.005f);
            if(!car.Parked||!d.Placed)
            {
            var t=d.Root.transform;
            // A wreck lies as it came to rest.
            if(car.Crumpled&&car.Loose&&car.Body.Speed<.02&&car.On==null&&!car.Shifted){t.localPosition=car.LastRig.Origin;t.localRotation=Turned(car.LastRig.Frame);}
            else
            {
            // Use the same road surface for culling, position and pitch.
            t.localPosition=place;
            // The body dips a little when it brakes and pulls away.
            float dip=car.Loose?0:Mathf.Clamp((float)car.Body.Acceleration*-.35f,-1.2f,2);
            t.localRotation=(sx==0&&sz==0?Quaternion.LookRotation(new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading))):Quaternion.LookRotation(new Vector3((float)Math.Cos(heading),(float)(sx*Math.Cos(heading)+sz*Math.Sin(heading)),(float)Math.Sin(heading)),new Vector3((float)-sx,1,(float)-sz)))*Quaternion.Euler(dip,0,0);
            // Its front wheels hang on the truck, the others roll.
            if(car.On!=null&&car.On.Load==car&&car.On.Hitched){float up=(float)(car.On.LiftBefore+(car.On.Lift-car.On.LiftBefore)*alpha)*7.5f;t.localRotation*=Quaternion.Euler(car.On.ByRear?up:-up,0,0);t.localPosition+=Vector3.up*(Mathf.Sin(up*Mathf.Deg2Rad)*(float)car.Body.Length*.29f);}
            }
            d.Placed=car.Parked;if(d.Placed)d.PlacedAt=t.localPosition;
            }
            Blink(d,car,away);
            if(car.Dents.Count!=d.Dents&&!car.Crumpled)Bend(d);
            // Some room at each step, so that a car at the edge does not change back and forth.
            float Edge(float at,int below)=>d.Level<0?at:d.Level<=below?at+2.5f:at-1.5f;
            int level=d.Bent!=null||car.Bus!=null&&away<Edge(FarBusInside,0)?0:away<Edge(32,0)?0:away<Edge(95,1)?1:away<Edge(170,2)?2:3;Dress(d,level,lit);
            ApplyCarFade(d,d.Fade,d.ShadowFade);
            if(level!=0||d.Wheels==null||car.Crumpled&&car.Loose)return;
            float steer=car.Body.Speed>.3?(float)(car.Body.YawRate/(car.Body.Backs?-car.Body.Speed:car.Body.Speed)*(car.Bus!=null?car.Body.Wheelbase:TownCar.FrontAxle-TownCar.RearAxle)*-57.3):d.Steer;d.Steer=Mathf.Lerp(d.Steer,Mathf.Clamp(steer,-32,32),.2f);
            float turn=car.Loose?0:(float)(car.WheelTurn+(car.Body.Backs?-car.Body.Speed:car.Body.Speed)*(alpha-1)*CityLife.Dt/.33)*(car.Bus!=null?.33f/.46f:1)*Mathf.Rad2Deg;
            for(int i=0;i<4;i++)d.Wheels[i].localRotation=Quaternion.Euler(0,i<2?d.Steer:0,0)*Quaternion.Euler(turn,0,0)*(i%2==0?Quaternion.identity:Quaternion.Euler(0,180,0));
        }
        // Shape and lamps for that distance.
        private void Dress(DrawnCar d,int level,bool lit)
        {
            var car=d.Car;int look=(car.Braking&&!car.Loose?2:lit?1:0)*2+(lit?1:0);
            if(level!=d.Level||look!=d.Lit)
            {
                if(level!=d.Level){d.Filter.sharedMesh=d.Bent!=null?d.Bent:d.Body.Meshes[level];if(d.Wheels!=null)foreach(var w in d.Wheels)w.gameObject.SetActive(level==0);}
                long setKey=((long)d.Paint.GetInstanceID()<<16)|((long)level<<4)|(uint)look;
                if(!d.Body.MaterialSets.TryGetValue(setKey,out var list))
                {
                    var looks=d.Body.Looks[level];list=new Material[looks.Length];
                    for(int i=0;i<list.Length;i++)list[i]=Of(d.Body,looks[i],d.Paint,look/2,look%2);
                    d.Body.MaterialSets[setKey]=list;
                }
                d.Renderer.sharedMaterials=list;d.Changes++;d.Level=level;d.Lit=look;
            }
        }
        private Material blinkLook;
        private Mesh[] Ambers(TownCar shape)=>Array.ConvertAll(TownCar.Ambers(shape),Build);
        // On its way round a corner or into another lane, and both sides after a crash.
        private void Blink(DrawnCar d,CityLife.Car car,float away)
        {
            int side=car.Parked?0:car.Body.Indicator;bool both=car.Loose&&!car.Parked&&car.On==null||car.Body.Works,flash=away<140&&(life.World.Time*1.45+car.Body.Id*.37)%1<.5;
            bool left=flash&&(both||side>0),right=flash&&(both||side<0);if(d.Left==null&&!left&&!right)return;
            if(d.Left==null)
            {
                blinkLook??=Lit("Blinker",RenderMaterials.AmberLamp);d.Body.Amber??=Ambers(d.Body.Shapes[0]);
                foreach(bool l in new[]{true,false})
                {
                    var g=new GameObject(l?"Blinker left":"Blinker right");g.transform.SetParent(d.Root.transform,false);if(l)d.Left=g;else d.Right=g;
                    for(int end=0;end<2;end++)Item("Lamp",g.transform,d.Body.Amber[(l?0:2)+end],new[]{blinkLook});
                }
            }
            // Smashed lamps stay dark.
            for(int end=0;end<2;end++){bool ahead=end==0,there=!car.LampsGone(ahead);for(int side_=0;side_<2;side_++){var lamp=(side_==0?d.Left:d.Right).transform.GetChild(ahead?0:1).gameObject;if(lamp.activeSelf!=there)lamp.SetActive(there);}}
            if(d.Left.activeSelf!=left)d.Left.SetActive(left);if(d.Right.activeSelf!=right)d.Right.SetActive(right);
        }
        private void Bend(DrawnCar d)
        {
            d.Dents=d.Car.Dents.Count;d.Level=-1;
            if(d.Bent!=null){UnityEngine.Object.Destroy(d.Bent);d.Bent=null;}
            if(d.Dents==0)return;
            d.Bent=UnityEngine.Object.Instantiate(d.Body.Meshes[0]);d.Bent.name="Dented town car";var vertices=(Vector3[])d.Body.Shapes[0].Vertices.Clone();
            foreach(var dent in d.Car.Dents)TownCar.Dent(vertices,dent.At,dent.Push);
            // Shade the folds: facets turn with the pushed skin.
            d.Bent.vertices=vertices;d.Bent.RecalculateNormals();d.Bent.RecalculateBounds();
        }
        private static void Cast(Renderer drawn,bool casts){var mode=casts?ShadowCastingMode.On:ShadowCastingMode.Off;if(drawn.shadowCastingMode!=mode)drawn.shadowCastingMode=mode;}
        private bool OnScreen(Vector3 place)
        {
            if(Watcher==null)return false;var p=Watcher.WorldToViewportPoint(root.transform.TransformPoint(place+Vector3.up));return p.z>0&&p.x>-.05f&&p.x<1.05f&&p.y>-.05f&&p.y<1.05f;
        }
        // Eight parts of a step, then standing and sitting, for every look.
        private const int Steps=8,Standing=8,Sitting=9;
        private readonly Dictionary<int,Mesh[]> stills=new Dictionary<int,Mesh[]>();
        private int baked;
        // False while its shape is not made yet: only a few are in one picture.
        private bool Still(DrawnPerson d,double stride,double pace,double seat)
        {
            int step=pace>.35?(int)((stride-Math.Floor(stride))*Steps)%Steps:seat>.5?Sitting:Standing;
            if(!stills.TryGetValue(d.Figure,out var made))stills.Add(d.Figure,made=new Mesh[Steps+2]);
            if(made[step]==null)
            {
                if(baked>=3)return false;baked++;EnsureRig(d);
                figures.Pose(d.Look,(step+.5)/Steps,step<Steps?1.35:0,0,0,turns,out var hip,TownPeople.Kind.Idle,false,step==Sitting?1:step==Standing?0:-1);ArmRoom.Of(d.Look).Keep(turns,hip);
                d.Bones[0].localPosition=hip;for(int i=0;i<d.Bones.Length;i++){var t=turns[i];d.Bones[i].localRotation=new Quaternion(t.X,t.Y,t.Z,t.W);}
                var mesh=new Mesh{name=d.Look.Name+" still "+step};meshes.Add(mesh);d.Renderer.sharedMesh=d.Meshes[d.Meshes.Length-1];d.Level=-1;d.Renderer.BakeMesh(mesh,true);mesh.RecalculateBounds();mesh.UploadMeshData(true);made[step]=mesh;
            }
            if(d.Still==null)
            {
                d.StillLook=Item("Far away",d.Root.transform,made[step],d.Materials);d.Still=d.StillLook.GetComponent<MeshFilter>();d.StillLook.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
                d.StillLook.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.Off;d.Step=step;
            }
            if(d.Step!=step){d.Step=step;d.Still.sharedMesh=made[step];}return true;
        }
        // Isolate the ground callback's captured state. Draw runs even for
        // distant people, while this closure is needed only once per rig.
        private void StartMotion(DrawnPerson d)
        {
            var person=d.Person;
            d.Motion=new WalkerMotion(figures,d.Look,person.Look);
            double size=d.Scale;
            d.Ground=person.Staff!=null?(Func<double,double,double>)((a,b)=>person.High/size)
                :(a,b)=>(SpatialCity.Height(a*size,b*size,out _,out _)+life.Floor(person,a*size,b*size))/size;
        }

        private void Draw(DrawnPerson d,double alpha,Vector3 eye,float rain)
        {
            var q=d.Person;double x=q.Before.X+(q.Position.X-q.Before.X)*alpha,z=q.Before.Z+(q.Position.Z-q.Before.Z)*alpha;
            bool isStaff=q.Staff!=null;
            // Ground height cannot bring a point inside a horizontal range it already exceeds.
            float dx=(float)x-eye.x,dz=(float)z-eye.z;
            float beside=dx*dx+dz*dz;
            float reach=q.Within?(q.Hub?95f:FarWithin):q.Bike!=null&&q.Bike.On?Far(FarBike):Far(FarPerson);
            if(!isStaff && beside>Mathf.Max(150*150,reach*reach) && q.Bike==null && d.Bike==null &&
                !q.Within && !d.Inside && ReferenceEquals(d.Renderer,null) &&
                (ReferenceEquals(d.StillLook,null)||!d.StillLook.enabled))
            {
                // Preserve relocation detection when a distant pedestrian comes back into range.
                var previous=d.Last;
                float movedX=(float)x-previous.x,movedZ=(float)z-previous.z;
                if(previous==default || d.Late || movedX*movedX+movedZ*movedZ>36)previous.y=(float)SpatialCity.Height(x,z,out _,out _);
                if(d.Last!=default && movedX*movedX+movedZ*movedZ>36){d.Late=true;d.LateUntil=clock+.2f;}
                d.Last=new Vector3((float)x,previous.y,(float)z);
                if(d.Late&&(!OnScreen(d.Last)||clock>=d.LateUntil)){d.Late=false;d.LateUntil=0;}
                return;
            }
            float yPos=isStaff?(float)q.High:(float)(SpatialCity.Height(x,z,out _,out _)+q.DepthBefore+(q.Depth-q.DepthBefore)*alpha)+(q.Within?.02f:0);
            var place=new Vector3((float)x,yPos,(float)z);float away=(place-eye).magnitude;
            float staffReach=isStaff?(q.Staff.Indoors?FarGuest*Mathf.Lerp(.55f,1f,DetailScale):FarVisitor*Mathf.Lerp(.6f,1f,DetailScale)):0;
            // Citizens near the camera transition into the shader's optical overlap filter instead of popping out.
            float maxPersonDist=isStaff?staffReach:reach;
            bool inFrustum=beside<CastPerson*CastPerson || !OutsideCarView(place.x-eye.x,place.z-eye.z,beside);
            bool inDuty=!isStaff||q.Staff.State!=CityLife.StaffState.OffDuty;
            bool seen=inFrustum&&inDuty&&away<maxPersonDist;
            float personFadeBand=Mathf.Clamp(maxPersonDist*.14f,6f,28f);
            float personTarget=seen?Mathf.Clamp01((maxPersonDist-away)/personFadeBand):0f;
            if(!inFrustum||!inDuty||currentJump)d.Fade=personTarget;
            else d.Fade=Mathf.MoveTowards(d.Fade,personTarget,Mathf.Max(Mathf.Min(step,.08f),.016f)*3.2f);
            bool showPerson=d.Fade>.005f;
            float personShadowTarget=(isStaff&&q.Staff.Indoors)?0f:Mathf.Clamp01((CastPerson-away)/14f);
            d.ShadowFade=currentJump?personShadowTarget:Mathf.MoveTowards(d.ShadowFade,personShadowTarget,Mathf.Max(Mathf.Min(step,.08f),.016f)*2.4f);
            // Fast path for distant or off-duty staff: zero GameObject/material/rig work outside rendering range.
            if(isStaff&&!showPerson)
            {
                d.Fade=0f;d.ShadowFade=0f;
                if(d.Renderer!=null&&d.Renderer.enabled)d.Renderer.enabled=false;
                foreach(var gr in d.GuardDress)if(gr!=null&&gr.enabled)gr.enabled=false;
                if(d.Root!=null&&away>(q.Staff.Indoors?DropGuest:DropVisitor))DropRig(d);
                return;
            }
            // Who was set down in another street comes into the picture from its edge, or when the eye gets near.
            if(!isStaff&&(place-d.Last).sqrMagnitude>36&&d.Last!=default&&away>150){d.Late=true;d.LateUntil=clock+.2f;}
            d.Last=place;
            if(d.Late){if(away<150||!OnScreen(place)||clock>=d.LateUntil){d.Late=false;d.LateUntil=0;}else{showPerson=false;d.Fade=0f;}}
            seen=showPerson;
            bool isGuard=isStaff&&(q.Staff.Role==CityLife.StaffRole.PalaceGuard||q.Staff.Role==CityLife.StaffRole.PalaceOfficer);
            bool full=q.Within||isStaff||q.Bike!=null||q.Runner||q.Load==CityLife.Load.Box||q.Act==CityLife.Act.Table,wet=!full&&(rain>CityUmbrellas.Opens(q.Look)||d.Set.Parasol&&rain<=0&&life.Hour>=10&&life.Hour<16.5&&q.Act!=CityLife.Act.Sit),lies=q.Doing==CityLife.Doing.Down||q.Doing==CityLife.Doing.Rise;
            if(isStaff)EnsureRig(d);
            ShowWorn(d,seen&&!isGuard&&away<FarWorn,away<140);if(d.Inside!=q.Within&&q.Crew==null){d.Inside=q.Within;d.Materials=q.Within?Indoors(d):looks[d.Key].Materials;if(d.Renderer!=null)d.Renderer.sharedMaterials=d.Materials;if(d.StillLook!=null)d.StillLook.sharedMaterials=d.Materials;}
            double way=q.HeadingBefore+Math.IEEERemainder(q.Heading-q.HeadingBefore,2*Math.PI)*alpha;bool rolls=false;Vector3 perched=default;if(q.Bike!=null){if(seen)EnsureRig(d);d.Bike??=NewBike(q);rolls=Ride(d,q,place,Quaternion.LookRotation(new Vector3((float)Math.Cos(way),0,(float)Math.Sin(way))),q.GazeBefore+(q.Gaze-q.GazeBefore)*alpha,seen,out perched);}
            if(!seen)HideHeld(d);if(seen&&!isStaff&&!rolls&&!q.Within&&away>StillPerson+(d.StillLook!=null&&d.StillLook.enabled?0:4)&&!lies&&(!wet||away>170))
            {
                double sat=q.SeatBefore+(q.Seat-q.SeatBefore)*alpha,step=q.StrideBefore+(q.Stride-q.StrideBefore)*alpha,turned=q.HeadingBefore+Math.IEEERemainder(q.Heading-q.HeadingBefore,2*Math.PI)*alpha;
                if(Still(d,step,q.Velocity.Length/d.Scale,sat))
                {
                    if(d.Renderer!=null&&d.Renderer.enabled)d.Renderer.enabled=false;if(!d.StillLook.enabled)d.StillLook.enabled=true;Cast(d.StillLook,d.ShadowFade>.01f);
                    ApplyPersonFade(d,d.Fade,d.ShadowFade);
                    HideHeld(d);if(away>StillPerson+40)DropRig(d);
                    d.Moving=false;d.Root.transform.localPosition=place;d.Root.transform.localRotation=Quaternion.LookRotation(new Vector3((float)Math.Cos(turned),0,(float)Math.Sin(turned)));return;
                }
            }
            if(d.StillLook!=null&&d.StillLook.enabled)d.StillLook.enabled=false;
            if(!seen){if(d.Renderer!=null&&d.Renderer.enabled)d.Renderer.enabled=false;foreach(var gr in d.GuardDress)if(gr!=null&&gr.enabled)gr.enabled=false;if(d.Umbrella!=null&&d.Umbrella.gameObject.activeSelf)d.Umbrella.gameObject.SetActive(false);if(away>(isStaff?(q.Staff.Indoors?DropGuest:DropVisitor):140f))DropRig(d);return;}
            EnsureRig(d);if(!d.Renderer.enabled)d.Renderer.enabled=true;
            if(isStaff&&q.Staff.Indoors)d.Renderer.shadowCastingMode=ShadowCastingMode.Off;
            else Cast(d.Renderer,d.ShadowFade>.01f);
            if(isGuard){EnsureGuardDress(d,q.Staff.Role==CityLife.StaffRole.PalaceOfficer);foreach(var gr in d.GuardDress)if(gr!=null&&!gr.enabled)gr.enabled=true;}
            bool atLid=q.Act==CityLife.Act.Boot||q.Act==CityLife.Act.Bonnet,open=!atLid&&wet&&q.Act!=CityLife.Act.Lock;
            if(open&&d.Umbrella==null)d.Umbrella=(umbrellas??=new UmbrellaView(make,meshes,materials)).New(d.Set.Parasol?3:CityUmbrellas.Kind(q.Look),d.Root.transform);if(d.Umbrella!=null&&d.Umbrella.gameObject.activeSelf!=open)d.Umbrella.gameObject.SetActive(open);
            int level=away<16?0:away<45?1:2;if(level!=d.Level){d.Level=level;d.Renderer.sharedMesh=d.Meshes[level];}
            double heading=q.HeadingBefore+Math.IEEERemainder(q.Heading-q.HeadingBefore,2*Math.PI)*alpha,stride=q.StrideBefore+(q.Stride-q.StrideBefore)*alpha;
            var facing=Quaternion.LookRotation(new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading)));
            bool down=q.Doing==CityLife.Doing.Down||q.Doing==CityLife.Doing.Rise;
            // Nobody reads a message under an umbrella.
            var kind=down?TownPeople.Kind.Idle:open?TownPeople.Kind.Umbrella:Doing(q);
            // The right hand is wanted for something else: no telephone in it, not even one that is just being put away.
            bool eats=q.Act==CityLife.Act.Table&&q.Eats,busy=rolls||down||atLid||isGuard||q.Load==CityLife.Load.Box||q.Load==CityLife.Load.Cup||eats;if(busy&&(kind==TownPeople.Kind.Text||kind==TownPeople.Kind.Phone))kind=TownPeople.Kind.Idle;if(busy&&(!eats||q.Seat>.5))d.Calls=0;kind=Telephone(d,kind);double seat=q.SeatBefore+(q.Seat-q.SeatBefore)*alpha;
            double pace=down?0:q.Velocity.Length/d.Scale,seated=q.Act!=CityLife.Act.None||seat>0?seat:-1,gaze=(q.GazeBefore+(q.Gaze-q.GazeBefore)*alpha)*(d.AtEar?1:1-d.Calls);Vector3 pelvis;bool near=away<NearPerson&&!rolls&&!q.InLift&&(!isStaff||away<10f);
            if(rolls){pelvis=perched;facing=d.Bike.Root.transform.localRotation;}
            else if(near||down&&q.Body!=null)
            {
                if(d.Motion==null)StartMotion(d);if(!d.Moving)d.Motion.Reset();
                d.Motion.Limp=q.Hurt?.Limp??0;d.Motion.Lame=q.Lame;if(down&&q.Body!=null){q.Body.Show(alpha,x,place.y,z,heading,turns,out pelvis);d.Motion.Follow(turns,pelvis,heading);near=true;}else place.y=d.Motion.Pose(x/d.Scale,z/d.Scale,heading,stride,pace,clock+q.Look*3.7,q.Lying,q.Doing==CityLife.Doing.Rise,kind,seated,gaze,q.Doing==CityLife.Doing.Dodge,step,d.Ground,turns,out pelvis)*d.Scale;
                heading=d.Motion.Facing;facing=Quaternion.LookRotation(new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading)));
            }
            else if(pace>FootPose.RunFrom&&q.Lying<=0)PoseOf(d).Pose(stride,pace,clock+q.Look*3.7,0,turns,out pelvis);
            else figures.Pose(d.Look,stride,pace,clock+q.Look*3.7,q.Lying,turns,out pelvis,kind,q.Doing==CityLife.Doing.Rise,seated);
            if(!near&&away<NearArms&&q.Lying<=0)ArmRoom.Of(d.Look).Keep(turns,pelvis);d.Moving=near;bool hangs=q.Carries&&!down&&!rolls&&(q.Load==CityLife.Load.None||q.Load==CityLife.Load.Bag);if(d.Thing!=null&&!d.Thing.gameObject.activeSelf)d.Thing.gameObject.SetActive(true);if(!rolls&&!down&&life.Tipsy(q)&&seat<=0)Reel(q);if(!rolls)Carry(d,q,pelvis,down,open);else Show(d,0);if(!rolls&&!down)AtWork(d,q,ref pelvis);
            if(isStaff&&q.Staff.Scripted&&q.Staff.HandReach>.001f){if(!lidPoses.TryGetValue(-10000-q.Staff.Id,out var arm))lidPoses.Add(-10000-q.Staff.Id,arm=new FootPose(figures,d.Look));arm.Hand(turns,pelvis,Quaternion.Inverse(facing)*(q.Staff.HandTarget-place)/d.Scale,q.Staff.HandReach);}
            ShowPhone(d,pelvis);ShowParcel(d,hangs,pelvis);Closes(d,hangs||d.Held==2?.92f:0,open?.92f:d.Held==3||d.Held==4?.62f:d.Held==5?.95f:d.Calls>.35f?.34f:0);if(!open&&life.Waves(q))CityUmbrellas.Hail(d.Look,turns,pelvis,clock);if(near&&atLid)WorkLid(d,q,alpha,place,facing,pelvis);else if(near&&!isStaff&&!rolls&&!down&&q.Load!=CityLife.Load.Box)PushShopDoor(d,q,heading,place,facing,pelvis,open);else d.DoorShare=0;if(!near&&!rolls&&!down&&d.Calls<=0&&d.Held!=3&&d.Held!=4&&d.Held!=5)TownPeople.Glance(turns,gaze);
            if(open)
            {
                if(q.Lying<=0){d.Umbrella.SetParent(d.Root.transform,false);UmbrellaView.Hold(d.Umbrella,d.Look,turns,pelvis);}
                // Dropped beside somebody who fell.
                else if(d.Umbrella.parent!=root.transform){d.Umbrella.SetParent(root.transform,false);d.Umbrella.localPosition=place+facing*new Vector3(.95f,.45f,.3f);d.Umbrella.localRotation=facing*Quaternion.Euler(18,40,122);}
            }
            d.Root.transform.localPosition=place;d.Root.transform.localRotation=facing;
            d.Bones[0].localPosition=pelvis;for(int i=0;i<d.Bones.Length;i++){var t=turns[i];d.Bones[i].localRotation=new Quaternion(t.X,t.Y,t.Z,t.W);}
            ApplyPersonFade(d,d.Fade,d.ShadowFade);
        }
        // Metres within which somebody can tell how the feet are set.
        private const float NearPerson=34,NearArms=70;
        // Citizen lays a hand on a shop door and pushes it open ahead of them.
        private void PushShopDoor(DrawnPerson d,CityLife.Person q,double heading,Vector3 place,Quaternion facing,Vector3 pelvis,bool umbrella)
        {
            bool touching=DoorPalmFor(q,heading,out var palm,out var into,out bool left);
            if(touching){bool rightBusy=umbrella||d.Held>=3||d.Calls>.1f;if(d.DoorShare<=0)d.DoorLeft=left||rightBusy;d.DoorPalm=palm;d.DoorInto=into;}
            d.DoorShare=Mathf.MoveTowards(d.DoorShare,touching?1:0,step*5f);if(d.DoorShare<=0)return;
            if(!lidPoses.TryGetValue(d.Number,out var pose))lidPoses.Add(d.Number,pose=new FootPose(figures,d.Look));
            var inv=Quaternion.Inverse(facing);pose.Press(turns,pelvis,inv*(d.DoorPalm-place)/d.Scale,inv*d.DoorInto,d.DoorLeft?LeftOf(d):RightOf(d),d.DoorShare,d.DoorLeft);
        }
        private UmbrellaView umbrellas;
        public void Release()
        {
            if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            foreach(var d in cars)if(d.Bent!=null)UnityEngine.Object.Destroy(d.Bent);
            DropRooms();foreach(var mesh in meshes)UnityEngine.Object.Destroy(mesh);foreach(var m in materials)UnityEngine.Object.Destroy(m);
        }
    }
}
#endif
