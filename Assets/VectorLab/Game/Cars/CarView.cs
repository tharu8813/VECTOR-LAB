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
        public const string Sedan="Sedan";
        // The first one is what a new player gets.
        public static readonly string[] Names={"Gourami",Sedan};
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
        // Null when the file is missing; the sedan is drawn then.
        public static CarModel Load(string name)
        {
            if(name==Sedan||string.IsNullOrEmpty(name))return null;
            if(Loaded.TryGetValue(name,out var car))return car;
            var file=Resources.Load<TextAsset>(name);
            if(file==null){Debug.LogError("Car file missing: "+name);return null;}
            car=CarModel.Parse(file.bytes);Resources.UnloadAsset(file);Loaded[name]=car;return car;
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
        }
        public readonly CarModel Model;
        private readonly GameObject root;
        private readonly Piece body,glass;
        private readonly List<Piece> pieces=new List<Piece>();
        // How the doors, the bonnet and the boot lid move. Null leaves them shut.
        public CarPanels Panels { get; set; }
        private readonly Dictionary<string,Material> made=new Dictionary<string,Material>();
        private readonly List<Material> materials=new List<Material>();
        private readonly List<Mesh> meshes=new List<Mesh>();
        private readonly List<Material> tailLamps=new List<Material>(),headLamps=new List<Material>(),solid=new List<Material>();
        private readonly Material glassMaterial;
        private readonly GameObject[] calipers=new GameObject[4];
        private readonly Mesh[] wheelMeshes=new Mesh[4];
        private readonly Vector3[] wheelVertices;
        private readonly bool[] tire;
        private readonly float tireRadius;
        private readonly float[] drawnRadius=new float[4];
        private readonly Vector4[] panes=new Vector4[8];
        private long topology=-1;
        private bool split;
        private const float Bead=.235f;
        private static readonly int PanesId=Shader.PropertyToID("_Panes"),LightId=Shader.PropertyToID("_Light");
        public Material TailLamp=>tailLamps.Count>0?tailLamps[0]:null;
        public int VertexCount { get{int n=0;foreach(var piece in pieces)n+=piece.Skin.VertexCount;return n;} }
        public long Bends=>body.Skin.Bends;

        public CarView(CarModel car,RefinedFrontChassis model,Transform parent,Func<string,Color,Material> make)
        {
            Model=car;CarBodySkin.Runner=BendTogether;
            root=new GameObject("Car "+car.Name);root.transform.SetParent(parent,false);
            var shader=Resources.Load<Shader>("VectorLabCarGlass");
            if(shader!=null&&shader.isSupported)
            {glassMaterial=new Material(shader){name="Car glass",renderQueue=2995};materials.Add(glassMaterial);}
            Material Make(CarModel.Group group)
            {
                if(glassMaterial!=null&&(group.Role==CarModel.Role.Glass||group.Role==CarModel.Role.Cover))return glassMaterial;
                if(made.TryGetValue(group.Name,out var known))return known;
                // The colours in the file are linear.
                var material=make("Car "+group.Name,new Color(group.R,group.G,group.B).gamma);materials.Add(material);
                foreach(var pair in new[]{("_Metallic",group.Metallic),("_Smoothness",group.Smoothness),("_Glossiness",group.Smoothness)})
                    if(material.HasProperty(pair.Item1))material.SetFloat(pair.Item1,pair.Item2);
                if(group.Texture!="")
                {
                    var texture=Resources.Load<Texture2D>(group.Texture);
                    foreach(string slot in new[]{"_BaseColorMap","_MainTex"})if(texture!=null&&material.HasProperty(slot))material.SetTexture(slot,texture);
                }
                if(group.Role==CarModel.Role.TailLamp)tailLamps.Add(material);
                if(group.Role==CarModel.Role.HeadLamp)headLamps.Add(material);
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
                var item=new GameObject(name);item.transform.SetParent(under,false);
                item.AddComponent<MeshFilter>().sharedMesh=mesh;item.AddComponent<MeshRenderer>().sharedMaterials=list;return item;
            }
            // Reflections follow the bending shape, not the one it was made with.
            GameObject Bends(GameObject item){item.GetComponent<MeshRenderer>().rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.DynamicGeometry;return item;}
            Material[] Materials(CarModel.Part part){var list=new Material[part.Groups.Length];for(int i=0;i<list.Length;i++)list[i]=Make(part.Groups[i]);return list;}
            Piece Bent(string name,CarModel.Part part,int panel=-1)
            {
                var mesh=Build(name,part);mesh.MarkDynamic();
                var kept=new int[part.Groups.Length][];for(int g=0;g<kept.Length;g++)kept[g]=new int[part.Groups[g].Indices.Length];
                var piece=new Piece{Panel=panel,Part=part,Mesh=mesh,Kept=kept,Skin=new CarBodySkin(model,part.Vertices,part.Normals),Object=Bends(Show(name,root.transform,mesh,Materials(part)))};
                pieces.Add(piece);return piece;
            }
            for(int panel=-1;panel<car.Panels.Length;panel++)
            {
                string at=panel<0?"":" "+panel;var part=CarModel.Only(car.Body,panel<0?255:panel);
                if(part!=null){var piece=Bent("Car body"+at,part,panel);SetUv(piece.Mesh,part);body??=piece;}
                part=CarModel.Only(car.Glass,panel<0?255:panel);if(part==null)continue;
                var pane=Bent("Car glass"+at,part,panel);glass??=pane;
                var edge=CarModel.EdgeDistance(part);var uv=new List<Vector4>(edge.Length);
                for(int i=0;i<edge.Length;i++)uv.Add(new Vector4(part.U[i],part.V[i],edge[i],part.Pane[i]==255?8:part.Pane[i]));
                pane.Mesh.SetUVs(0,uv);pane.Object.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            }

            tire=new bool[car.Wheel.Vertices.Length];wheelVertices=new Vector3[tire.Length];
            foreach(var group in car.Wheel.Groups)
                if(group.Name=="Tire")foreach(int i in group.Indices){tire[i]=true;tireRadius=Math.Max(tireRadius,Radial(car.Wheel.Vertices[i]));}
            wheelLook=Materials(car.Wheel);var caliperLook=Materials(car.Caliper);var caliper=Build("Car caliper",car.Caliper);
            wheelBuild=i=>
            {
                var mesh=Build("Car wheel "+i,car.Wheel);SetUv(mesh,car.Wheel);mesh.MarkDynamic();mesh.RecalculateBounds();return mesh;
            };
            for(int i=0;i<4;i++){calipers[i]=Show("Caliper "+i,root.transform,caliper,caliperLook);drawnRadius[i]=-1;}
            Resources.UnloadUnusedAssets();
        }
        private readonly Material[] wheelLook;
        private readonly Func<int,Mesh> wheelBuild;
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
            var item=new GameObject("Wheel "+(RefinedSuspensionSupport.Corner)i);item.transform.SetParent(hub.transform,false);
            item.transform.localRotation=Side(i);
            item.AddComponent<MeshFilter>().sharedMesh=wheelMeshes[i];var renderer=item.AddComponent<MeshRenderer>();renderer.sharedMaterials=wheelLook;renderer.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.DynamicGeometry;
        }
        private static Quaternion Side(int i)=>i%2==0?Quaternion.identity:Quaternion.Euler(0,180,0);
        public void PoseWheel(int i,Vector3 hub,Quaternion steered,bool attached,float radius)
        {
            calipers[i].SetActive(attached);calipers[i].transform.localPosition=hub;calipers[i].transform.localRotation=steered*Side(i);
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
        // Share runs from the tick before to the last one, as the pose does.
        public void Pose(Func<int,Vector3> position,RefinedComponentGraph parts,float share=1)
        {
            foreach(var piece in pieces)
            {
                // A panel that came off keeps the shape it had.
                bool loose=Panels!=null&&piece.Panel>=0&&Panels[piece.Panel]==CarPanels.State.Loose;
                bool changed=!loose&&piece.Skin.Follow(position,parts);var frame=piece.Skin.Frame;var origin=piece.Skin.Origin;
                if(Panels!=null&&piece.Panel>=0)Panels.Pose(piece.Panel,share,origin,frame,out origin,out frame);
                piece.Object.transform.localPosition=origin;piece.Object.transform.localRotation=Quaternion.LookRotation(frame.Z,frame.Y);
                if(!changed&&(topology>=0||loose))continue;
                piece.Mesh.SetVertices(piece.Skin.Vertices);piece.Mesh.SetNormals(piece.Skin.Normals);
                Vector3 lo=piece.Skin.Vertices[0],hi=lo;
                for(int i=0;i<piece.Skin.VertexCount;i+=16){lo=Vector3.Min(lo,piece.Skin.Vertices[i]);hi=Vector3.Max(hi,piece.Skin.Vertices[i]);}
                var bounds=new Bounds((lo+hi)*.5f,hi-lo+Vector3.one*.6f);piece.Mesh.bounds=bounds;
            }
            long now=parts==null?0:parts.RebuildCount;
            if(now==topology)return;
            topology=now;if(!body.Skin.Split&&!split)return;
            split=body.Skin.Split;
            foreach(var piece in pieces)
            {
                if(Panels!=null&&piece.Panel>=0&&Panels[piece.Panel]==CarPanels.State.Loose)continue;
                for(int g=0;g<piece.Kept.Length;g++)
                {
                    int count=piece.Skin.CopyTriangles(piece.Part.Groups[g].Indices,piece.Kept[g]);
                    piece.Mesh.SetTriangles(piece.Kept[g],0,count,g,false);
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
        public void Lamps(float tail,float head)
        {
            foreach(var lamp in tailLamps)RenderMaterials.SetGlow(lamp,new Color(tail,tail*.05f,tail*.03f));
            foreach(var lamp in headLamps)RenderMaterials.SetGlow(lamp,new Color(head,head*.95f,head*.86f));
        }
        public void Release()
        {
            root.SetActive(false);UnityEngine.Object.Destroy(root);
            foreach(var mesh in meshes)UnityEngine.Object.Destroy(mesh);
            foreach(var material in materials)UnityEngine.Object.Destroy(material);
        }
    }
}
#endif
