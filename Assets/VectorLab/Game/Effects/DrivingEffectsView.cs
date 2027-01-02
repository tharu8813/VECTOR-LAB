#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using VectorLab.Research;

namespace VectorLab.Game
{
    // Draws DrivingEffects with three meshes of fixed size: marks, windows and
    // particles. Only the part that changed goes to the graphics card.
    public sealed partial class DrivingEffectsView:IDrivingEffects
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct Vertex{public Vector3 Position,Extra;public Vector4 Color,Data;}
        private static readonly VertexAttributeDescriptor[] Layout={
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.Float32,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4)};
        private const MeshUpdateFlags Quiet=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontNotifyMeshUsers;
        private const int GlassVertices=8*1600;
        private sealed class Layer
        {
            public readonly Mesh Mesh=new Mesh();public readonly Material Material;public readonly GameObject Object;
            public readonly Vertex[] Vertices;private readonly MeshRenderer renderer;private int shown=-1;
            public Layer(string name,Transform parent,Shader shader,int mode,int queue,int vertices,bool quads)
            {
                Vertices=new Vertex[vertices];Mesh.name=name;Mesh.MarkDynamic();
                Mesh.SetVertexBufferParams(vertices,Layout);
                int count=quads?vertices/4*6:vertices;var indices=new int[count];
                if(quads)for(int i=0,v=0;i<count;i+=6,v+=4){indices[i]=v;indices[i+1]=indices[i+3]=v+1;indices[i+2]=indices[i+5]=v+2;indices[i+4]=v+3;}
                else for(int i=0;i<count;i++)indices[i]=i;
                Mesh.SetIndexBufferParams(count,IndexFormat.UInt32);Mesh.SetIndexBufferData(indices,0,0,count,Quiet);
                // The effects are around the car wherever that is.
                Mesh.bounds=new Bounds(Vector3.zero,Vector3.one*20000);
                Material=new Material(shader){name=name,renderQueue=queue};Material.SetFloat("_Mode",mode);
                Object=new GameObject(name+" (visual only)");Object.transform.SetParent(parent,false);
                Object.AddComponent<MeshFilter>().sharedMesh=Mesh;
                renderer=Object.AddComponent<MeshRenderer>();renderer.sharedMaterial=Material;
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                Show(0);
            }
            public void Upload(int first,int count){if(count>0)Mesh.SetVertexBufferData(Vertices,first,first,count,0,Quiet);}
            public void Show(int indices)
            {
                if(indices==shown)return;shown=indices;renderer.enabled=indices>0;
                Mesh.subMeshCount=1;
                Mesh.SetSubMesh(0,new SubMeshDescriptor(0,indices){bounds=Mesh.bounds,vertexCount=Vertices.Length},Quiet);
            }
            public void Release()
            {
                Object.SetActive(false);UnityEngine.Object.Destroy(Object);UnityEngine.Object.Destroy(Mesh);UnityEngine.Object.Destroy(Material);
            }
        }
        private static readonly int LightId=Shader.PropertyToID("_Light"),NowId=Shader.PropertyToID("_Now"),CountId=Shader.PropertyToID("_Count"),CornersId=Shader.PropertyToID("_Corners");
        private readonly Vector4[] corners=new Vector4[32];
        private DrivingEffects effects;
        private Layer marks,windows,particles;
        private int glassRevision=-1;
        private Light blaze;
        private bool failed;
        // An imported car draws its windows itself.
        private bool ownWindows;
        public int WindowState(int pane,out float u,out float v)
        {
            u=v=.5f;if(effects==null||pane>=effects.Glass.Count)return 0;
            u=effects.Glass.CrackU(pane);v=effects.Glass.CrackV(pane);return (int)effects.Glass[pane];
        }
        public DrivingEffects Effects=>effects;
        public void Listen(ref DrivingSoundScene scene)
        {
            if(effects==null)return;
            scene.Slide=0;for(int i=0;i<4;i++)scene.Slide=Mathf.Max(scene.Slide,effects.SlideLevel(i));
            scene.Contact=effects.Touching*.25f;scene.Surface=(int)effects.Under;scene.Sparks=effects.SparkCount;scene.Fire=effects.Fire;
            for(int i=0;i<effects.Glass.Count;i++)
            {if(effects.Glass[i]==WindowGlass.State.Cracked)scene.CrackedWindows++;else if(effects.Glass[i]==WindowGlass.State.Broken)scene.BrokenWindows++;}
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if(RenderMaterials.IsHdrp&&Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-effects-off")<0)
                DrivingEffectsSlot.Current=new DrivingEffectsView();
        }
        public void Begin(RefinedSpatialDrivingSession session,RefinedSedanAsset sedan,CarModel car,Transform parent)
        {
            End();if(session==null)return;ownWindows=car!=null;
            effects=new DrivingEffects(session,sedan,car){Stress=Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-effects-stress")>=0};
            var shader=Resources.Load<Shader>("VectorLabDrivingEffects");
            // Without a graphics device the logic still runs in the player check.
            if(shader==null||!shader.isSupported)
            {
                if(!failed&&SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)Debug.LogWarning("Driving effects shader unavailable");
                failed=true;return;
            }
            marks=new Layer("Skid marks",parent,shader,0,2990,SkidMarks.Budget*4,true);
            windows=new Layer("Broken glass",parent,shader,2,3000,GlassVertices,false);
            particles=new Layer("Smoke and sparks",parent,shader,1,3010,(EffectParticles.Capacity+AirStuff.Count)*4,true);air.Clear();
            particlesAt=parent;blaze=new GameObject("Engine fire").AddComponent<Light>();blaze.transform.SetParent(parent,false);blaze.type=LightType.Point;
            blaze.lightUnit=UnityEngine.Rendering.LightUnit.Candela;blaze.color=new Color(1,.46f,.13f);blaze.range=16;blaze.shadows=LightShadows.None;blaze.enabled=false;
            glassRevision=-1;rainShader=shader;rainParent=parent;
        }
        public void End()
        {
            if(blaze!=null)UnityEngine.Object.Destroy(blaze.gameObject);blaze=null;
            effects=null;marks?.Release();windows?.Release();particles?.Release();EndRain();marks=windows=particles=null;
        }
        private Transform particlesAt;
        public void Step(){DrivingEffects.AirOutside=20-Shader.GetGlobalFloat("_VectorColder");effects?.Step();}
        public void Body(Vector3[] vertices)
        {
            if(effects==null||ownWindows)return;
            var glass=effects.Glass;
            for(int p=0;p<glass.Count&&p<8;p++)
            {
                var state=glass[p];if(state==WindowGlass.State.Whole)continue;
                Vector3 a=vertices[glass.Vertex(p,0)],b=vertices[glass.Vertex(p,1)],c=vertices[glass.Vertex(p,2)],d=vertices[glass.Vertex(p,3)];
                // Outward side, taken from the undamaged shape.
                Vector3 r0=glass.Rest(p,0),r1=glass.Rest(p,1),r3=glass.Rest(p,3);
                var away=(r0+glass.Rest(p,2))*.5f-new Vector3(0,.8f,-.3f);
                float side=Vector3.Dot(Vector3.Cross(r1-r0,r3-r0),away)>0?1:-1;
                // Torn apart: no window shape left to draw.
                float now=(a-c).sqrMagnitude+(b-d).sqrMagnitude,rest=(r0-glass.Rest(p,2)).sqrMagnitude+(r1-r3).sqrMagnitude;
                if(now>rest*3)side=0;
                corners[4*p]=new Vector4(a.x,a.y,a.z,side);corners[4*p+1]=b;corners[4*p+2]=c;corners[4*p+3]=d;
                if(state!=WindowGlass.State.Broken)continue;
                var middle=(a+b+c+d)*.25f;
                for(int k=0;k<4;k++)vertices[glass.Vertex(p,k)]=middle;
            }
        }
        public void Draw(Color light,float rain,Camera camera)
        {
            if(effects==null||marks==null)return;
            float fire=effects.Fire;blaze.enabled=fire>.02f;
            if(blaze.enabled)
            {
                // Uneven, but the same at every frame rate.
                float now=effects.Now,flicker=.78f+.13f*Mathf.Sin(now*23)+.09f*Mathf.Sin(now*41+1.3f)+.08f*Mathf.Sin(now*9.7f);
                blaze.transform.localPosition=effects.Hearth+new Vector3(.05f*Mathf.Sin(now*17),.55f,0);blaze.intensity=900*fire*flicker;
            }
            DrawRain(rain,camera,light);
            DrawMarks(light);Drift(rain,camera);DrawParticles(light);if(!ownWindows)DrawWindows(light);
        }
        private static readonly Vector4[] MarkColors={new Vector4(.004f,.004f,.0045f,.95f),new Vector4(.062f,.036f,.018f,.82f),new Vector4(.045f,.032f,.016f,.82f)};
        private void DrawMarks(Color light)
        {
            var ring=effects.Marks;long from=Math.Max(ring.Dirty,ring.Count-SkidMarks.Budget);
            if(from<ring.Count)
            {
                for(long n=from;n<ring.Count;n++)
                {
                    var p=ring[n];int v=(int)(n%SkidMarks.Budget)*4;
                    var color=MarkColors[(int)p.Surface];
                    // The drawn meadow is coarser than the real ground.
                    var data=new Vector3(n%1048576,p.Born,p.Surface==DrivingSurface.Grass?.09f:.05f);
                    float along=p.Along+(p.B-p.A).magnitude;
                    Put(v,p.A-p.SideA,-1,p.Along,p.StrengthA);Put(v+1,p.B-p.SideB,-1,along,p.StrengthB);
                    Put(v+2,p.A+p.SideA,1,p.Along,p.StrengthA);Put(v+3,p.B+p.SideB,1,along,p.StrengthB);
                    void Put(int at,Vector3 position,float across,float length,float strength)=>
                        marks.Vertices[at]=new Vertex{Position=position,Extra=data,Color=color,Data=new Vector4(across,length,strength,0)};
                }
                int first=(int)(from%SkidMarks.Budget),count=(int)(ring.Count-from),head=Math.Min(count,SkidMarks.Budget-first);
                marks.Upload(first*4,head*4);marks.Upload(0,(count-head)*4);ring.Uploaded();
            }
            marks.Show(ring.Live*6);if(ring.Live==0)return;
            marks.Material.SetColor(LightId,light);marks.Material.SetFloat(NowId,effects.Now);marks.Material.SetFloat(CountId,ring.Count%1048576);
        }
        private readonly AirStuff air=new AirStuff();
        private Vector3 seenBefore;
        // Leaves and specks in the air go with the clock of the picture; nothing drives by them.
        private void Drift(float rain,Camera camera)
        {
            var road=effects.Road;if(camera==null||camera.targetTexture!=null&&!camera.enabled)return;var eye=camera.transform.position-particlesAt.position;if((eye-seenBefore).sqrMagnitude>900)air.Clear();seenBefore=eye;
            var ahead=camera.transform.forward;ahead.y=0;ahead=ahead.sqrMagnitude>.01f?ahead.normalized:Vector3.forward;var terrain=road?.Terrain;float trees=terrain==null||terrain.Racing?0:1;
            float gust=1.2f+.8f*Mathf.Sin(Time.time*.31f)+.6f*Mathf.Sin(Time.time*.83f+1);var wind=new Vector3(.8f,0,.5f)*(Mathf.Max(.2f,gust)*(1+1.5f*rain));
            air.Step(Time.deltaTime,eye,ahead,effects.Middle,effects.Velocity,wind,trees*(1-.6f*rain),1-Mathf.Clamp01(rain*3),p=>DrivingEffects.Ground(road,p.x,p.z,out _,p.y+.5f).y);
        }
        private void DrawParticles(Color light)
        {
            var pool=effects.Particles;int v=0;
            for(int i=0;i<AirStuff.Count;i++)
            {
                var t=air[i];if(!t.Alive||RainShelter.Dry(t.Position))continue;bool leaf=AirStuff.Leaf(i);float show=Mathf.Clamp01(t.Age*2.5f)*Mathf.Clamp01((t.Life-t.Age)*1.5f);
                // Dry yellow, brown and what is left of the green.
                var color=leaf?new Vector4(Mathf.Lerp(.30f,.16f,t.Tone),Mathf.Lerp(.19f,.13f,t.Tone*t.Tone),.035f,.96f*show):new Vector4(1.05f,1,.86f,.42f*show);
                for(int k=0;k<4;k++)particles.Vertices[v++]=new Vertex{Position=t.Position,Extra=Vector3.zero,Color=color,Data=new Vector4(k<2?-1:1,(k&1)*2-1,t.Size,leaf?-20-t.Turn%60:-2)};
            }
            if(pool.Live>0)for(int i=0;i<EffectParticles.Capacity;i++)
            {
                var p=pool[i];if(!p.Alive)continue;
                float t=p.Age/p.Life;Vector4 color;Vector3 extra=Vector3.zero;float turn=p.Turn,size=p.Size;
                switch(p.Kind)
                {
                    case EffectParticles.Kind.Smoke:color=new Vector4(.72f,.73f,.75f,p.Strength*(1-t)*(1-t)*Mathf.Clamp01(t*12));turn+=p.Age*.5f;break;
                    // Steam is white, oil smoke black.
                    case EffectParticles.Kind.Fume:color=new Vector4(.78f-.72f*p.Shade,.79f-.735f*p.Shade,.81f-.755f*p.Shade,p.Strength*(1-t)*Mathf.Clamp01(t*(p.Shade>.5f?7:16)));turn+=p.Age*.35f;break;
                    // From yellow over orange to a dull red.
                    case EffectParticles.Kind.Flame:color=new Vector4(5.2f-2.6f*t,2.5f*(1-.8f*t),.62f*(1-t)*(1-t),p.Strength*Mathf.Clamp01(t*9)*Mathf.Clamp01((1-t)*2.2f));turn=100+p.Turn+p.Age*1.7f;break;
                    case EffectParticles.Kind.Spray:color=new Vector4(.63f,.62f,.60f,p.Strength*(1-t)*Mathf.Clamp01(t*14));turn+=p.Age*.6f;break;
                    case EffectParticles.Kind.Dust:color=new Vector4(.44f,.34f,.23f,p.Strength*(1-t)*Mathf.Clamp01(t*10));turn+=p.Age*.4f;break;
                    // White hot, then orange, then out.
                    case EffectParticles.Kind.Spark:color=new Vector4(7,3.4f*(1-.6f*t),1.3f*(1-t)*(1-t),p.Strength*(1-t*t));extra=p.Velocity*.024f;turn=-1;break;
                    default:color=new Vector4(.55f+.35f*p.Strength,.68f+.3f*p.Strength,.68f+.3f*p.Strength,Mathf.Clamp01(4*(1-t))*.9f);turn=-2f-(p.Turn+(p.Velocity.y!=0?p.Age*9f:0f))%12f;break;
                }
                for(int k=0;k<4;k++)
                    particles.Vertices[v++]=new Vertex{Position=p.Position,Extra=extra,Color=color,Data=new Vector4(k<2?-1:1,(k&1)*2-1,size,turn)};
            }
            particles.Upload(0,v);particles.Show(v/4*6);
            if(v>0)particles.Material.SetColor(LightId,light);
        }
        private void DrawWindows(Color light)
        {
            var glass=effects.Glass;
            if(glass.Revision!=glassRevision)
            {
                glassRevision=glass.Revision;int v=0;
                for(int p=0;p<glass.Count&&p<8;p++)
                {
                    if(glass[p]==WindowGlass.State.Whole){corners[4*p]=Vector4.zero;continue;}
                    float width=(glass.Rest(p,1)-glass.Rest(p,0)+glass.Rest(p,2)-glass.Rest(p,3)).magnitude*.5f,
                        height=(glass.Rest(p,3)-glass.Rest(p,0)+glass.Rest(p,2)-glass.Rest(p,1)).magnitude*.5f;
                    v=glass[p]==WindowGlass.State.Cracked?GlassPattern.Cracks(p,glass.CrackU(p),glass.CrackV(p),width,height,Add,v):GlassPattern.Remains(p,p==0||p==glass.Count-1,width,height,Add,v);
                }
                void Add(int at,int pane,float u,float w,float x,float y,float inset,Vector4 color)
                {if(at<GlassVertices)windows.Vertices[at]=new Vertex{Position=Vector3.zero,Extra=new Vector3(pane,inset,0),Color=color,Data=new Vector4(u,w,x,y)};}
                v=Math.Min(v,GlassVertices/3*3);windows.Upload(0,v);windows.Show(v);
            }
            windows.Material.SetVectorArray(CornersId,corners);windows.Material.SetColor(LightId,light);
        }
        public IEnumerator Film(string prefix,Camera camera,RefinedSkinPreview preview,Action<string> pick)=>
            DrivingEffectsFilm.Run(this,prefix,camera,preview,pick);
    }
}
#endif
