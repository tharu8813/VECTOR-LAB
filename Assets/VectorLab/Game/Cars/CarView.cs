#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // Draws an imported car around the driving session: bent body, windows that
    // crack and fall out, lamps, and wheels with squashed tires.
    public sealed class CarView
    {
        // The car does not mirror itself: what is on this layer stays out of the picture of the surroundings.
        public const int Layer=29,MirrorLayer=CarMirrors.Layer;
        // Without a name the bare soft body of the experiments is drawn.
        public const string None="";
        public static string[] Names=>CarCatalog.Names;
        private static readonly Dictionary<string,CarModel> Loaded=new Dictionary<string,CarModel>();
        private struct BendJob:IJobParallelFor
        {
            public const int Size=2048;
            public static CarBodySkin Skin;
            public void Execute(int part)=>Skin.Bend(part*Size,Math.Min(Skin.VertexCount,(part+1)*Size));
        }
        private static void BendTogether(CarBodySkin skin)
        {
            BendJob.Skin=skin;
            new BendJob().Schedule((skin.VertexCount+BendJob.Size-1)/BendJob.Size,1).Complete();
        }
        // Null when the file is missing; the bare body is drawn then.
        public static CarModel Load(string name)
        {
            var kind=CarCatalog.Find(name);if(kind==null)return null;
            if(Loaded.TryGetValue(name,out var car))return car;
            if(!kind.OwnFile)
            {
                var entry=CityView.Vehicles?.Find(name);var first=Load(CarCatalog.First);if(entry==null||first==null){Debug.LogError("Car missing in the fleet: "+name);return null;}
                car=FleetCar.Make(entry,kind,first);Loaded[name]=car;return car;
            }
            var file=Resources.Load<TextAsset>(name);
            if(file==null){Debug.LogError("Car file missing: "+name);return null;}
            car=CarModel.Parse(file.bytes);Resources.UnloadAsset(file);Loaded[name]=car;return car;
        }
        // Main-thread asset read followed by background Parse so loading does not hitch.
        public static byte[] ReadRawBytes(string name)
        {
            var kind=CarCatalog.Find(name);if(kind==null||!kind.OwnFile||Loaded.ContainsKey(name))return null;
            var file=Resources.Load<TextAsset>(name);if(file==null)return null;
            var bytes=file.bytes;Resources.UnloadAsset(file);return bytes;
        }
        public static CarModel ParseRawBytes(string name,byte[] bytes)
        {
            if(bytes==null)return null;
            lock(Loaded){if(Loaded.TryGetValue(name,out var existing))return existing;}
            var car=CarModel.Parse(bytes);
            lock(Loaded){if(!Loaded.ContainsKey(name))Loaded[name]=car;return Loaded[name];}
        }

        private sealed class Piece
        {
            public GameObject Object;
            public Mesh Mesh;
            public CarModel.Part Part;
            public CarBodySkin Skin;
            public int[][] Kept;
            // Door or lid it belongs to, -1 for the body.
            public int Panel=-1;
            // Scratches and cracked paint of the sheet metal; null for the rest.
            public float[] Worn,Way;public Color32[] Marks;public int Renewed;public bool Marked;
            // Glass that opens; a seat moved from where it was made, with its back turned.
            public SideWindow Opens;
            public Vector3 Shift,Origin;
            public Quaternion Lean=Quaternion.identity,Turned=Quaternion.identity;
            public void Place(){Object.transform.localPosition=Origin+Turned*Shift;Object.transform.localRotation=Turned*Lean;}
        }
        public readonly CarModel Model;
        public readonly CarStyle Style;
        private readonly GameObject root;
        public bool Visible{get=>root!=null&&root.activeSelf;set{if(root!=null&&root.activeSelf!=value)root.SetActive(value);}}
        private Piece body,glass;
        private readonly List<Piece> pieces=new List<Piece>();
        // How the doors, the bonnet and the boot lid move. Null leaves them shut.
        public CarPanels Panels { get; set; }
        private readonly Dictionary<string,Material> made=new Dictionary<string,Material>();
        private readonly List<Material> materials=new List<Material>();
        private readonly List<Mesh> meshes=new List<Mesh>();
        private readonly Material[] signals=new Material[4];
        private Material backLamp,wiperMaterial;
        private CarWipers wipers;
        private readonly GlassDrops drops;
        private ComputeBuffer dropBuffer,cellBuffer,touchBuffer;
        private bool dropsShown;
        private static readonly int BlownId=Shader.PropertyToID("_Blown"),LeftId=Shader.PropertyToID("_Left");
        private readonly CarMirrors mirrors;
        // Where the driver looks from, in the car as it was made.
        public Vector3 DriverEye=>seat.Eye;
        public Vector3 Eyes(float yaw)=>DriverHead.Eye(seat,yaw);
        public DriverSeat Seat=>seat;
        private DriverSeat seat;
        private Piece cushion,backrest;
        // Moves the seat, and turns the mirrors to the eyes of the driver in it.
        public void Sit(DriverSeat to,float outward)
        {
            mirrors.Adjust(to.Eye,outward);if(to.Same(seat))return;
            seat=to;var lean=Quaternion.AngleAxis(-to.Lean,Vector3.right);
            if(cushion!=null){cushion.Shift=to.Shift;cushion.Place();}
            if(backrest!=null){backrest.Lean=lean;backrest.Shift=to.Shift+DriverSeat.Joint-lean*DriverSeat.Joint;backrest.Place();}
        }
        private void SlideWindows(CarControls controls)
        {
            foreach(var piece in pieces)
            {
                var moved=piece.Opens?.Lower(piece.Skin.Vertices,piece.Skin.Bends,controls.Window(piece.Opens.Which));if(moved!=null)piece.Mesh.SetVertices(moved);
            }
        }
        private bool mirrorsReady;
        private Transform steeringWheel;
        private GameObject cowl;
        private Transform gearLever;
        // Turns of the hands for one of the front wheels.
        public const float SteeringRatio=13;
        private readonly Vector4[] wipe=new Vector4[2];
        private static readonly int WipeId=Shader.PropertyToID("_Wipe"),WipeAtId=Shader.PropertyToID("_WipeAt"),FanId=Shader.PropertyToID("_WipeFan"),WaterId=Shader.PropertyToID("_Water"),InsideId=Shader.PropertyToID("_Inside"),RainingId=Shader.PropertyToID("_Falling");
        private readonly List<(Material Material,int Side)> tailLamps=new List<(Material,int)>(),headLamps=new List<(Material,int)>();private readonly List<Material> solid=new List<Material>();
        private readonly Material glassMaterial;
        private readonly GameObject[] calipers=new GameObject[4];
        private readonly Transform[] drawnWheels=new Transform[4];
        private readonly Mesh[] wheelMeshes=new Mesh[4];
        private Vector3[] wheelVertices;
        private bool[] tire;
        private float tireRadius;
        private readonly float[] drawnRadius=new float[4];
        private readonly Vector4[] panes=new Vector4[8];
        private long topology=-1;
        private bool split;
        private const float Bead=.235f;
        private static readonly int PanesId=Shader.PropertyToID("_Panes"),LightId=Shader.PropertyToID("_Light");
        // Metal in the paint of the player's cars.
        private const float PaintMetal=.7f;
        public Material Paint { get; private set; }
        public Material TailLamp=>tailLamps.Count>0?tailLamps[0].Material:null;
        public int VertexCount { get{int n=0;foreach(var piece in pieces)n+=piece.Skin.VertexCount;return n;} }
        public long Bends=>body.Skin.Bends;
        // The body without doors and lids as it was made, and its corners as they are bent now; both in the frame of Cabin.
        public CarModel.Part Shell=>body.Part;
        // The opening of the tank; null when the bodywork has none.
        public FuelFiller Filler { get; private set; }
        private FuelFiller linerHole;
        private Piece liner;
        private bool fillerOpen;
        // Where the wing went there since the car was made.
        public Vector3 FillerMoved=>Filler==null?Vector3.zero:body.Skin.Vertices[Filler.Part.Vertices.Length-1]-Filler.Part.Vertices[Filler.Part.Vertices.Length-1];
        public void OpenFiller(bool open)
        {
            if(Filler==null||open==fillerOpen)return;fillerOpen=open;Refill(body,Filler);if(liner!=null)Refill(liner,linerHole);
        }
        private void Refill(Piece piece,FuelFiller hole)
        {
            foreach(var list in new[]{hole.Shut,hole.Opened})foreach(int g in list)Fill(piece,g);
        }
        private void Fill(Piece piece,int g)
        {
            var hole=piece==body?Filler:piece==liner?linerHole:null;bool away=hole!=null&&(fillerOpen?hole.Shut:hole.Opened).Contains(g);
            int count=away?0:piece.Skin.CopyTriangles(piece.Part.Groups[g].Indices,piece.Kept[g]);piece.Mesh.SetTriangles(piece.Kept[g],0,count,g,false);
        }
        public Vector3[] ShellVertices=>body.Skin.Vertices;
        public Vector3[] ShellNormals=>body.Skin.Normals;

        public CarView(CarModel car,RefinedFrontChassis model,Transform parent,Func<string,Color,Material> make) : this(car,parent)
        {
            var steps=InitStaged(model,make);while(steps.MoveNext()){}
        }
        public static IEnumerator<float> CreateStaged(CarModel car,RefinedFrontChassis model,Transform parent,Func<string,Color,Material> make,Action<CarView> onReady)
        {
            var view=new CarView(car,parent);
            var steps=view.InitStaged(model,make,true);
            while(steps.MoveNext())yield return steps.Current;
            onReady(view);
        }
        private CarView(CarModel car,Transform parent)
        {
            var style=CarCatalog.Style(car.Name);Style=style;
            Model=car;mirrors=new CarMirrors(DriverSeat.Middle,car.Tail);CarBodySkin.Runner=BendTogether;drops=new GlassDrops(car);
            root=new GameObject("Car "+car.Name);root.transform.SetParent(parent,false);
            var shader=Resources.Load<Shader>("VectorLabCarGlass");
            if(shader!=null&&shader.isSupported)
            {
                glassMaterial=new Material(shader){name="Car glass",renderQueue=2995};materials.Add(glassMaterial);
                dropBuffer=new ComputeBuffer(GlassDrops.Most,32);cellBuffer=new ComputeBuffer(drops.Cells.Length,8);touchBuffer=new ComputeBuffer(drops.Touching.Length,4);
                glassMaterial.SetBuffer("_Drops",dropBuffer);glassMaterial.SetBuffer("_Cells",cellBuffer);glassMaterial.SetBuffer("_Touching",touchBuffer);
                glassMaterial.SetVectorArray("_DropPanes",drops.Panes);glassMaterial.SetFloatArray("_DropRows",drops.Rows);cellBuffer.SetData(drops.Cells);
            }
        }
        private IEnumerator<float> InitStaged(RefinedFrontChassis model,Func<string,Color,Material> make,bool asynchronous=false)
        {
            var car=Model;var style=Style;
            var swSlice=System.Diagnostics.Stopwatch.StartNew();
            Material Make(CarModel.Group group)
            {
                if(glassMaterial!=null&&(group.Role==CarModel.Role.Glass||group.Role==CarModel.Role.Cover))return glassMaterial;
                if(made.TryGetValue(group.Name,out var known))return known;
                // The colours in the file are linear.
                string cloth=group.Name==CarCabin.Pleats?"SeatPleats":group.Name==CarCabin.Leather||group.Name==CarCabin.Soft||group.Name==CarCabin.Lining?"Leather":group.Name==CarCabin.Wood&&(style.Original||style.Wood)?"Veneer":null;
                bool ownColours=group.Name=="Body trim"&&group.Smoothness>.7f;
                var saved=cloth!=null&&RenderMaterials.IsHdrp?Resources.Load<Material>("Surfaces/"+cloth):null;
                Material material;
                // The pictures reflect a third of the light.
                if(group.Role==CarModel.Role.Paint||ownColours)
                {
                    // Its own dullness lies under the lacquer; the file only has the shine of the whole.
                    material=CarLacquer.Make("Car "+group.Name,new Color(group.R,group.G,group.B).gamma,PaintMetal,0,group.Texture!=""?Resources.Load<Texture2D>(group.Texture):null,ownColours);
                    if(material!=null){if(Paint==null)Paint=material;materials.Add(material);solid.Add(material);made[group.Name]=material;return material;}
                }
                CarLacquer.Part? part=group.Texture!=""?null:group.Name=="Tire"?CarLacquer.Part.Tyre:group.Name=="BrakeDisc"?CarLacquer.Part.Disc:group.Role==CarModel.Role.TailLamp||group.Role==CarModel.Role.Indicator||group.Name.StartsWith("RearLightInner")?CarLacquer.Part.Lens:null;
                var special=part!=null?CarLacquer.Make("Car "+group.Name,part.Value,new Color(group.R,group.G,group.B).gamma,group.Smoothness):null;
                if(special!=null)material=special;
                else if(saved!=null){material=new Material(saved){name="Car "+group.Name};RenderMaterials.SetColor(material,(group.Name==CarCabin.Lining&&style.Original?new Color(.46f,.44f,.42f):new Color(group.R*3,group.G*3,group.B*3)).gamma);if(group.Name==CarCabin.Lining&&material.HasProperty("_Smoothness")){material.SetFloat("_Smoothness",.08f);if(material.HasProperty("_NormalScale"))material.SetFloat("_NormalScale",.3f);foreach(string slot in new[]{"_BaseColorMap","_NormalMap"})if(material.HasProperty(slot))material.SetTextureScale(slot,material.GetTextureScale(slot)*2.4f);}}
                else material=make("Car "+group.Name,new Color(group.R,group.G,group.B).gamma);
                materials.Add(RenderMaterials.Moving(material));
                if(special==null)foreach(var pair in new[]{("_Metallic",group.Metallic),("_Smoothness",group.Smoothness),("_Glossiness",group.Smoothness)})
                    if(material.HasProperty(pair.Item1))material.SetFloat(pair.Item1,pair.Item2);
                if(group.Texture!="")
                {
                    var texture=Resources.Load<Texture2D>(group.Texture);
                    foreach(string slot in new[]{"_BaseColorMap","_MainTex"})if(texture!=null&&material.HasProperty(slot))material.SetTexture(slot,texture);
                }
                if(group.Role==CarModel.Role.TailLamp)tailLamps.Add((material,group.Name.EndsWith(" L")?0:1));
                if(group.Role==CarModel.Role.HeadLamp)headLamps.Add((material,group.Name.EndsWith(" L")?0:1));
                if(group.Role==CarModel.Role.Indicator)signals[(group.Name.EndsWith(" L")?0:1)+(group.Name.Contains(" front")?0:2)]=material;
                if(group.Name.StartsWith("RearLightInner"))backLamp=material;
                if(group.Role==CarModel.Role.Paint&&Paint==null)Paint=material;
                if(group.Name=="Tire"){tread=material;ShineTread(0);}
                solid.Add(material);made[group.Name]=material;return material;
            }
            Mesh Build(string name,CarModel.Part part)
            {
                var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};meshes.Add(mesh);
                mesh.vertices=part.Vertices;mesh.normals=part.Normals;mesh.subMeshCount=part.Groups.Length;
                for(int g=0;g<part.Groups.Length;g++)mesh.SetTriangles(part.Groups[g].Indices,g,false);
                return mesh;
            }
            GameObject Show(string name,Transform under,Mesh mesh,Material[] list)
            {
                var item=new GameObject(name){layer=Layer};item.transform.SetParent(under,false);
                item.AddComponent<MeshFilter>().sharedMesh=mesh;item.AddComponent<MeshRenderer>().sharedMaterials=list;return item;
            }
            // Reflections follow the bending shape, not the one it was made with.
            GameObject Bends(GameObject item){item.GetComponent<MeshRenderer>().rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.DynamicGeometry;return item;}
            Material[] Materials(CarModel.Part part){var list=new Material[part.Groups.Length];for(int i=0;i<list.Length;i++)list[i]=Make(part.Groups[i]);return list;}
            CarBodySkin Bind(CarModel.Part part, CarBodySkin first) =>
                new CarBodySkin(model,part.Vertices,part.Normals,car.Shift,car.Fit,first);
            Piece Bent(string name,CarModel.Part part,int panel=-1,CarBodySkin prepared=null)
            {
                var mesh=Build(name,part);mesh.MarkDynamic();
                var kept=new int[part.Groups.Length][];for(int g=0;g<kept.Length;g++)kept[g]=new int[part.Groups[g].Indices.Length];
                var piece=new Piece{Panel=panel,Part=part,Mesh=mesh,Kept=kept,Skin=prepared??Bind(part,pieces.Count>0?pieces[0].Skin:null),Object=Bends(Show(name,root.transform,mesh,Materials(part)))};
                pieces.Add(piece);return piece;
            }
            Material Housing(){var dark=make("Mirror housing",new Color(.035f,.035f,.04f));materials.Add(dark);if(dark.HasProperty("_Smoothness"))dark.SetFloat("_Smoothness",.3f);return dark;}
            for(int panel=-1;panel<car.Panels.Length;panel++)
            {
                string at=panel<0?"":" "+panel;var part=CarModel.Only(car.Body,panel<0?255:panel);
                CarModel.Part steering=null;
                if(part!=null){part=CarModel.Sides(part);if(panel<0)part=CarModel.TakeSteering(part,out steering);}
                CarModel.Part cabin=null;
                if(part!=null){var trim=panel<0?CarCabin.Join(CarCabin.Join(CarCabin.Inside(part,car.Plain,style),CarCabin.Trim(car)),car.Plain?null:CarCabin.Underbody()):CarCabin.Join(CarCabin.Door(part,panel,style),CarCabin.Frame(car,panel));cabin=CarCabin.Join(CarCabin.Take(part,out part),trim);style.Dress(cabin);}
                if(swSlice.ElapsedMilliseconds>=16){yield return (panel+1.1f)/(car.Panels.Length+2f);swSlice.Restart();}
                if(part!=null&&panel<0){Filler=FuelFiller.Cut(part,FuelFiller.Place(car,part));if(Filler!=null)part=Filler.Part;}
                // Skin binding only reads the chassis and managed vertex arrays. Unity mesh upload stays here.
                CarBodySkin shellSkin=null;
                if(asynchronous && part!=null && panel<0)
                {
                    var shell=part;
                    var work=System.Threading.Tasks.Task.Run(()=>Bind(shell,null));
                    while(!work.IsCompleted)yield return .035f;
                    shellSkin=work.GetAwaiter().GetResult();
                    swSlice.Restart();
                }
                if(part!=null){var piece=Bent("Car body"+at,part,panel,shellSkin);var metal=new bool[part.Vertices.Length];foreach(var g in part.Groups)if(g.Role==CarModel.Role.Paint||g.Role==CarModel.Role.Trim||g.Role==CarModel.Role.Plain)foreach(int i in g.Indices)metal[i]=true;piece.Skin.MakeSheet(v=>metal[v]);piece.Worn=new float[metal.Length];piece.Way=new float[metal.Length];piece.Marks=new Color32[metal.Length];SetUv(piece.Mesh,part);body??=piece;mirrors.Take(part,piece.Skin,piece.Object.transform,panel<0,panel<0?Housing():null);if(panel<0&&Filler!=null)Refill(piece,Filler);}
                if(swSlice.ElapsedMilliseconds>=12){yield return (panel+1.25f)/(car.Panels.Length+2f);swSlice.Restart();}
                if(cabin!=null&&panel<0)
                {
                    cabin=DriverSeat.Take(cabin,out var low,out var high);
                    Piece Seat(string name,CarModel.Part of){if(of==null)return null;var seated=Bent(name,of);SetUv(seated.Mesh,of);seated.Mesh.RecalculateTangents();return seated;}
                    cushion=Seat("Driver's seat",low);backrest=Seat("Driver's seat back",high);
                }
                if(swSlice.ElapsedMilliseconds>=12){yield return (panel+1.5f)/(car.Panels.Length+2f);swSlice.Restart();}
                if(cabin!=null){var behind=panel<0&&Filler!=null?FuelFiller.Cut(cabin,Filler.Middle,false):null;if(behind!=null)cabin=behind.Part;
                    CarBodySkin cabinSkin=null;
                    if(asynchronous && panel<0)
                    {
                        var interior=cabin;
                        var first=pieces.Count>0?pieces[0].Skin:null;
                        var work=System.Threading.Tasks.Task.Run(()=>Bind(interior,first));
                        while(!work.IsCompleted)yield return 1.6f/(car.Panels.Length+2f);
                        cabinSkin=work.GetAwaiter().GetResult();
                        swSlice.Restart();
                    }
                    var piece=Bent("Car cabin"+at,cabin,panel,cabinSkin);if(behind!=null){liner=piece;linerHole=behind;Refill(piece,behind);}SetUv(piece.Mesh,cabin);piece.Mesh.RecalculateTangents();}
                if(swSlice.ElapsedMilliseconds>=12){yield return (panel+1.75f)/(car.Panels.Length+2f);swSlice.Restart();}
                if(steering!=null)
                {
                    // The plain wheel of the file makes room for a finer one.
                    steering=CarCabin.Wheel(style);style.Dress(steering);var hands=Build("Steering wheel",steering);SetUv(hands,steering);hands.RecalculateTangents();
                    steeringWheel=Show("Steering wheel",body.Object.transform,hands,Materials(steering)).transform;steeringWheel.localPosition=CarModel.SteeringMiddle;
                    var stem=CarCabin.Lever(style);style.Dress(stem);var lever=Build("Gear lever",stem);SetUv(lever,stem);lever.RecalculateTangents();
                    gearLever=Show("Gear lever",body.Object.transform,lever,Materials(stem)).transform;gearLever.localPosition=CarCabin.LeverFoot;
                    if(car.Plain)goto shut;
                    // Closes the gap in front of the dashboard, seen only from the driver's seat.
                    var under=new Mesh{name="Cowl"};meshes.Add(under);
                    under.vertices=new[]{new Vector3(-.80f,.872f,.76f),new Vector3(.80f,.872f,.76f),new Vector3(-.80f,.885f,1.26f),new Vector3(.80f,.885f,1.26f)};
                    under.triangles=new[]{0,2,1,1,2,3};under.RecalculateNormals();
                    var black=make("Cowl",new Color(.03f,.03f,.032f));materials.Add(black);if(black.HasProperty("_Smoothness"))black.SetFloat("_Smoothness",.2f);
                    cowl=Show("Cowl",body.Object.transform,under,new[]{black});cowl.SetActive(false);
                    shut:;
                }
                part=CarModel.Only(car.Glass,panel<0?255:panel);if(part==null)continue;
                var pane=Bent("Car glass"+at,part,panel);pane.Opens=SideWindow.Of(car,part,panel);glass??=pane;
                var edge=CarModel.EdgeDistance(part);var uv=new List<Vector4>(edge.Length);
                for(int i=0;i<edge.Length;i++)uv.Add(new Vector4(part.U[i],part.V[i],edge[i],part.Pane[i]==255?8:part.Pane[i]));
                if(wipers==null)
                {
                    var map=new WindscreenMap(car,part);
                    if(map.Found)
                    {
                        wiperMaterial=make("Car wipers",new Color(.05f,.05f,.055f));materials.Add(wiperMaterial);if(wiperMaterial.HasProperty("_Smoothness"))wiperMaterial.SetFloat("_Smoothness",.35f);
                        wipers=new CarWipers(map,pane.Skin,pane.Object.transform,wiperMaterial);
                        for(int w=0;w<2;w++){var b=CarControls.Blades[w];wipe[w]=new Vector4(b.Along,b.Up,b.Length,b.Rest);}
                        glassMaterial?.SetVectorArray(WipeId,wipe);
                        glassMaterial?.SetVector(WipeAtId,new Vector4(map.Pane,CarControls.Blades[0].Turn,CarControls.Rubber,CarControls.Strips));
                    }
                }
                pane.Mesh.SetUVs(0,uv);pane.Object.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                if(swSlice.ElapsedMilliseconds>=12){yield return (panel+2f)/(car.Panels.Length+2f);swSlice.Restart();}
            }
            if(swSlice.ElapsedMilliseconds>=12){yield return .95f;swSlice.Restart();}

            for(int i=0;i<car.Windows.Length;i++){var c=car.Windows[i].Corners;var m=(c[0]+c[1]+c[2]+c[3])*.25f;if(!car.Windows[i].Laminated&&m.z<-1&&Math.Abs((c[1]-c[0]).normalized.z)<.6f)RearWindow=i;if(i<blown.Length)blown[i]=Math.Abs(m.x)>.5f&&m.z>-.5f;}
            tire=new bool[car.Wheel.Vertices.Length];wheelVertices=new Vector3[tire.Length];
            foreach(var group in car.Wheel.Groups)
                if(group.Name=="Tire")foreach(int i in group.Indices){tire[i]=true;tireRadius=Math.Max(tireRadius,Radial(car.Wheel.Vertices[i]));}
            wheelLook=Materials(car.Wheel);if(Paint==null&&solid.Count>0)Paint=solid[0];
            wheelBuild=i=>
            {
                var mesh=Build("Car wheel "+i,car.Wheel);SetUv(mesh,car.Wheel);mesh.MarkDynamic();mesh.RecalculateBounds();return mesh;
            };
            for(int i=0;i<4;i++)drawnRadius[i]=-1;
            if(car.Caliper!=null){var caliperLook=Materials(car.Caliper);var caliper=Build("Car caliper",car.Caliper);for(int i=0;i<4;i++)calipers[i]=Show("Caliper "+i,root.transform,caliper,caliperLook);}
            if(!car.Plain)links=new WheelLinks((name,shape)=>Show(name,root.transform,Build(name,shape),Materials(shape)));
            yield break;
        }
        // Arms, dampers and shafts between the body and the wheels; both move, and whichever comes last sets them.
        private WheelLinks links;
        private Material[] wheelLook;
        private Func<int,Mesh> wheelBuild;
        private static void SetUv(Mesh mesh,CarModel.Part part)
        {
            var uv=new List<Vector2>(part.U.Length);for(int i=0;i<part.U.Length;i++)uv.Add(new Vector2(part.U[i],part.V[i]));
            mesh.SetUVs(0,uv);
        }
        private static float Radial(Vector3 v)=>(float)Math.Sqrt(v.y*v.y+v.z*v.z);
        // The wheel under the turning hub object; right ones are turned around.
        public void AddWheel(int i,GameObject hub)
        {
            wheelMeshes[i]=wheelBuild(i);
            var item=new GameObject("Wheel "+(RefinedSuspensionSupport.Corner)i){layer=Layer};item.transform.SetParent(hub.transform,false);
            item.transform.localRotation=Side(i);drawnWheels[i]=item.transform;
            item.AddComponent<MeshFilter>().sharedMesh=wheelMeshes[i];var renderer=item.AddComponent<MeshRenderer>();renderer.sharedMaterials=wheelLook;renderer.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.DynamicGeometry;
        }
        private static Quaternion Side(int i)=>i%2==0?Quaternion.identity:Quaternion.Euler(0,180,0);
        public void PoseWheel(int i,Vector3 hub,Quaternion steered,bool attached,float radius)
        {
            if(calipers[i]!=null){calipers[i].SetActive(attached);calipers[i].transform.localPosition=hub;calipers[i].transform.localRotation=steered*Side(i);}
            if(links!=null){links.Hub(i,hub,attached);if(i==3)links.Follow(body.Object.transform);}
            if(Model.Hubs!=null)
            {
                // The axles of this car stand elsewhere than those of the soft body, and its wheels have another size.
                var h=Model.Hubs[i];var off=new Vector3(0,tireRadius-RefinedUnsprungSuspension.Radius,0);var turned=drawnWheels[i].parent.localRotation;
                if(attached)off=body.Object.transform.localRotation*new Vector3(h.x-(i%2==0?-TownCar.Track:TownCar.Track),off.y,h.z-(i<2?TownCar.FrontAxle:TownCar.RearAxle));
                drawnWheels[i].localPosition=Quaternion.Inverse(turned)*off;radius*=tireRadius/RefinedUnsprungSuspension.Radius;
            }
            if(Math.Abs(radius-drawnRadius[i])<.0004f)return;
            drawnRadius[i]=radius;var rest=Model.Wheel.Vertices;float scale=(Math.Max(radius,Bead+.01f)-Bead)/(tireRadius-Bead);
            for(int v=0;v<rest.Length;v++)
            {
                var p=rest[v];float r;
                if(tire[v]&&(r=Radial(p))>Bead){float f=(Bead+(r-Bead)*scale)/r;p.y*=f;p.z*=f;}
                wheelVertices[v]=p;
            }
            wheelMeshes[i].vertices=wheelVertices;
        }
        public CarScrapes Scrapes;
        // For pictures: the left half rubbed and the right one cracked that much.
        public void TestWear(float much){foreach(var piece in pieces)if(piece.Worn!=null){for(int v=0;v<piece.Worn.Length;v++){bool left=piece.Skin.Rest[v].x<0;piece.Worn[v]=left?much:0;piece.Skin.Creased[v]=left?0:much;piece.Way[v]=.5f;piece.Marks[v]=new Color32((byte)(left?255:255-255*much),(byte)(left?255-255*much:255),128,255);}piece.Marked=true;piece.Mesh.SetColors(piece.Marks);}}
        // Where it is rubbed, for the record of a check.
        public string WornPlaces
        {
            get
            {
                string all="";
                foreach(var piece in pieces)
                {
                    if(piece.Worn==null)continue;int n=0,hard=0;var middle=Vector3.zero;for(int v=0;v<piece.Worn.Length;v++){if(piece.Worn[v]<=.05f)continue;n++;if(piece.Worn[v]>.5f)hard++;middle+=piece.Skin.Rest[v];}
                    if(n>0)all+=FormattableString.Invariant($" [{n} of {piece.Worn.Length}, {hard} deep, at {middle.x/n:F2} {middle.y/n:F2} {middle.z/n:F2}]");
                }
                return all;
            }
        }
        public int WornCount{get{int n=0;foreach(var piece in pieces)if(piece.Worn!=null)foreach(float w in piece.Worn)if(w>.05f)n++;return n;}}
        private float scrapedAt;
        // Red: cracked where it is folded; green: rubbed; blue: which way. All from 255 down, as a mesh without colours counts as white.
        private void Wear(Piece piece,bool look,bool bent)
        {
            if(Scrapes!=null&&piece.Renewed!=Scrapes.Renewed){piece.Renewed=Scrapes.Renewed;if(piece.Marked){Array.Clear(piece.Worn,0,piece.Worn.Length);bent=true;}}
            if(look)bent|=Scrapes.Mark(piece.Skin,piece.Worn,piece.Way);if(!bent)return;
            var creased=piece.Skin.Creased;bool any=false;
            for(int v=0;v<creased.Length;v++){byte r=(byte)(255-255*creased[v]),g=(byte)(255-255*piece.Worn[v]);any|=(r&g)!=255;piece.Marks[v]=new Color32(r,g,(byte)(255*piece.Way[v]),255);}
            if(any||piece.Marked)piece.Mesh.SetColors(piece.Marks);piece.Marked=any;
        }
        // Share runs from the tick before to the last one, as the pose does.
        public void Pose(Func<int,Vector3> position,RefinedComponentGraph parts,float share=1)
        {
            bool look=Scrapes!=null&&Scrapes.Fresh&&Time.unscaledTime>=scrapedAt;if(look)scrapedAt=Time.unscaledTime+.1f;
            foreach(var piece in pieces)
            {
                // A panel that came off keeps the shape it had.
                bool loose=Panels!=null&&piece.Panel>=0&&Panels[piece.Panel]==CarPanels.State.Loose;
                bool changed=!loose&&piece.Skin.Follow(position,parts);var frame=piece.Skin.Frame;var origin=piece.Skin.Origin;
                if(Panels!=null&&piece.Panel>=0)Panels.Pose(piece.Panel,share,origin,frame,out origin,out frame);
                piece.Origin=origin;piece.Turned=Quaternion.LookRotation(frame.Z,frame.Y);piece.Place();if(piece.Worn!=null)Wear(piece,look&&!loose,changed);
                if(!changed&&(topology>=0||loose))continue;
                piece.Mesh.SetVertices(piece.Skin.Vertices);piece.Mesh.SetNormals(piece.Skin.Normals);
                Vector3 lo=piece.Skin.Vertices[0],hi=lo;
                for(int i=0;i<piece.Skin.VertexCount;i+=16){lo=Vector3.Min(lo,piece.Skin.Vertices[i]);hi=Vector3.Max(hi,piece.Skin.Vertices[i]);}
                var bounds=new Bounds((lo+hi)*.5f,hi-lo+Vector3.one*.6f);piece.Mesh.bounds=bounds;
            }
            if(look)Scrapes.Taken();
            links?.Follow(body.Object.transform);
            long now=parts==null?0:parts.RebuildCount;
            if(now==topology)return;
            topology=now;if(!body.Skin.Split&&!split)return;
            split=body.Skin.Split;
            foreach(var piece in pieces)
            {
                if(Panels!=null&&piece.Panel>=0&&Panels[piece.Panel]==CarPanels.State.Loose)continue;
                for(int g=0;g<piece.Kept.Length;g++)
                {
                    Fill(piece,g);
                }
            }
            // Torn sheets are seen from both sides.
            foreach(var material in solid)foreach(string cull in new[]{"_CullMode","_CullModeForward","_Cull"})
                if(material.HasProperty(cull))material.SetFloat(cull,split?0:2);
        }
        // State 0 whole, 1 cracked, 2 broken; where it was struck in 0..1.
        public void Glass(IDrivingEffects effects,SpatialDaytime.Time time)
        {
            if(glassMaterial==null)return;
            for(int i=0;i<8;i++)
            {
                panes[i]=Vector4.zero;if(effects==null||i>=Model.Windows.Length)continue;
                int state=effects.WindowState(i,out float u,out float v);var m=Model.Windows[i].Marks;
                var hit=(m[0]*(1-u)+m[1]*u)*(1-v)+(m[3]*(1-u)+m[2]*u)*v;
                panes[i]=new Vector4(state,hit.x,hit.y,Model.Windows[i].Laminated?1:0);
            }
            glassMaterial.SetVectorArray(PanesId,panes);
            glassMaterial.SetFloat(LightId,time==SpatialDaytime.Time.Night?.10f:time==SpatialDaytime.Time.Evening?.45f:.95f);
        }
        // The cabin as drawn, for a camera inside. Tracks the actual deformed driver's seat if the cabin frame shifts on impact.
        public void Cabin(out Vector3 origin,out Quaternion turn)
        {
            var at=body.Object.transform;origin=at.localPosition;turn=at.localRotation;
            if(cushion!=null&&cushion.Skin.VertexCount>0&&cushion.Skin.Bends>0)
            {
                var cur=cushion.Skin.Vertices;var rest=cushion.Skin.Rest;
                int n=cushion.Skin.VertexCount,step=Math.Max(1,n/16),samples=0;var drift=Vector3.zero;
                for(int i=0;i<n;i+=step){var d=cur[i]-rest[i];if(d.sqrMagnitude<100f){drift+=d;samples++;}}
                if(samples>0){drift/=samples;if(drift.sqrMagnitude>1e-4f)origin+=turn*drift;}
            }
        }
        // The lever waits for the hand of the driver.
        public bool LeverFree=true;
        public float LeverGate { get; private set; }=3;
        public Vector3 Knob=>(gearLever!=null?gearLever.localPosition:CarCabin.LeverFoot)+Vector3.up*.10f;
        // Water on the glass, the wipers, and whether the eye is in the car.
        public void Work(CarControls controls,bool raining,bool inside,float steering,float gate=3)
        {
            // Park is in front, Drive nearest to the arm rest.
            LeverGate=gate;if(gearLever!=null&&LeverFree){var to=CarCabin.LeverFoot+Vector3.forward*((1.5f-gate)*CarCabin.LeverStep);gearLever.localPosition=Vector3.MoveTowards(gearLever.localPosition,to,Time.deltaTime*.35f);}
            if(steeringWheel!=null)steeringWheel.localRotation=Quaternion.AngleAxis(-steering*SteeringRatio,CarModel.SteeringColumn);
            if(cowl!=null&&cowl.activeSelf!=inside)cowl.SetActive(inside);
            wipers?.Pose(controls.Sweep);SlideWindows(controls);
            if(glassMaterial==null)return;
            glassMaterial.SetFloat(WaterId,controls.Wet);glassMaterial.SetFloatArray(FanId,controls.Fan);
            glassMaterial.SetFloat(InsideId,inside?1:0);glassMaterial.SetFloat(RainingId,raining?1:0);
        }
        // Worn rubber is dull, wet rubber shines.
        private Material tread;
        private void ShineTread(float film){if(tread!=null&&tread.HasProperty("_Smoothness"))tread.SetFloat("_Smoothness",Mathf.Lerp(.20f,.62f,film));}
        public void Soak(float film)=>ShineTread(film);
        // Mist on the inside of the windows; null when there is none. The sun in the driver's face: way towards it, strength.
        private readonly float[] mistFront=new float[CabinAir.Across*CabinAir.Up],mistPane=new float[CabinAir.Panes];
        private static readonly int MistFrontId=Shader.PropertyToID("_MistFront"),MistPaneId=Shader.PropertyToID("_MistPane"),MistAtId=Shader.PropertyToID("_MistAt"),GlareId=Shader.PropertyToID("_Glare");
        private bool misted;
        public int RearWindow { get; private set; }=-1;
        private readonly bool[] blown=new bool[CabinAir.Panes];
        public void Mist(CabinAir air,Vector4 glare)
        {
            if(glassMaterial==null)return;
            glassMaterial.SetVector(GlareId,glare);
            if(air==null){if(misted){misted=false;glassMaterial.SetVector(MistAtId,Vector4.zero);}return;}
            misted=true;air.Heated=RearWindow;Array.Copy(blown,air.Blown,blown.Length);air.Copy(mistFront);for(int i=0;i<mistPane.Length;i++)mistPane[i]=air.Pane(i);
            glassMaterial.SetFloatArray(MistFrontId,mistFront);glassMaterial.SetFloatArray(MistPaneId,mistPane);glassMaterial.SetVector(MistAtId,new Vector4(1,RearWindow,air.Rear,0));
        }
        // The drive as the drops on the windows feel it.
        public void Blow(float dt,float rain,float speed,float ahead,float toRight,float sweep)
        {
            if(glassMaterial==null)return;
            drops.Step(dt,rain,speed,ahead,toRight,sweep);glassMaterial.SetFloat(BlownId,Mathf.Clamp01(speed/32));
            if(drops.Count==0&&!dropsShown)return;
            ShowDrops();dropsShown=drops.Count>0;
        }
        public void Spray(float seconds)=>drops.Spray(seconds);
        public void DryGlass(){if(glassMaterial==null)return;drops.Clear();ShowDrops();dropsShown=false;}
        private void ShowDrops()
        {
            if(drops.Count>0)dropBuffer.SetData(drops.Drops,0,0,drops.Count);
            if(drops.Touches>0)touchBuffer.SetData(drops.Touching,0,0,drops.Touches);
            cellBuffer.SetData(drops.Cells);glassMaterial.SetFloat(LeftId,drops.Count>0?1:0);
        }
        public bool HasCluster=>mirrors.HasCluster;
        // Its place in the frame of the car, also after a crash.
        public CarFace ScreenFace=>mirrors.MiddleFace;
        public Vector3 Screen=>mirrors.Middle??Knob+new Vector3(0,.25f,.35f);
        // The picture settings are copied to the cameras of the mirrors when they change.
        public void RenewMirrors()=>mirrorsReady=false;
        public void Mirrors(Camera eye,bool inside,bool on,bool reversing,Texture cluster,Texture middle,float cabinCandela)
        {
            if(inside&&!mirrorsReady){mirrorsReady=true;mirrors.Prepare(camera=>RefinedSkinPreview.GraphicsRenderer?.ApplyMirror(camera,eye));}
            mirrors.Lit(inside,light=>RefinedSkinPreview.GraphicsRenderer?.CabinLight(light,cabinCandela));
            mirrors.Draw(eye,inside,on,reversing,cluster,middle);
        }
        // Front left, front right, rear left, rear right: 0 dark, 1 bright.
        public void Signals(float[] lit,bool back)
        {
            for(int i=0;i<4;i++)RenderMaterials.SetGlow(signals[i],RenderMaterials.AmberLamp*lit[i]);
            RenderMaterials.SetGlow(backLamp,back?new Color(2.6f,2.5f,2.3f):Color.black);
        }
        // Keys, marks and the thin lines on doors and dashboard shine with the lamps of the car.
        public void Backlight(float k)
        {
            void Shine(string name,Color color){if(made.TryGetValue(name,out var m))RenderMaterials.SetGlow(m,color*k);}
            Shine(CarCabin.Mark,new Color(.50f,.47f,.41f));Shine(CarCabin.Red,new Color(.55f,.05f,.03f));Shine(CarCabin.Glow,new Color(.62f,.36f,.15f));
        }
        // Share of its brightness each lamp has: head left and right, tail left and right.
        public void Lamps(float tail,float head,float[] works)
        {
            foreach(var lamp in tailLamps)RenderMaterials.SetGlow(lamp.Material,RenderMaterials.RearLamp(tail*works[2+lamp.Side]));
            foreach(var lamp in headLamps){float k=head*works[lamp.Side];RenderMaterials.SetGlow(lamp.Material,new Color(k,k*.95f,k*.86f));}
        }
        public void Release()
        {
            wipers?.Release();mirrors.Release();dropBuffer?.Release();cellBuffer?.Release();touchBuffer?.Release();root.SetActive(false);UnityEngine.Object.Destroy(root);
            foreach(var mesh in meshes)UnityEngine.Object.Destroy(mesh);
            foreach(var material in materials)UnityEngine.Object.Destroy(material);
        }
    }
}
#endif
