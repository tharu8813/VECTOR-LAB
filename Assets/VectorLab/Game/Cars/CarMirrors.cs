#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // Mirrors and dashboard screens of an imported car, for the driver's seat.
    // One camera draws in a frame: the mirrors in sight take turns, and the one
    // at the tail joins them while reversing.
    internal sealed class CarMirrors
    {
        private sealed class Face
        {
            public CarFace Shape;
            public CarBodySkin Skin;
            public GameObject Item;
            public Mesh Mesh;
            public Material Material;
            public Vector3[] Vertices;
            public long Bends=-1;
            // Mirrors only.
            public Vector3 Tilt,Way,Centre,Normal;
            // Of the bulge, 0 for flat glass.
            public float Radius;
            public Camera Camera;
            public bool Seen;
        }
        private static readonly int PictureId=Shader.PropertyToID("_MainTex"),ShineId=Shader.PropertyToID("_Shine"),FlipId=Shader.PropertyToID("_Flip"),LinesId=Shader.PropertyToID("_Lines");
        private static readonly Vector3 Inner=MirrorView.Inner;
        private const float InnerWidth=MirrorView.InnerWidth,InnerHeight=MirrorView.InnerHeight;
        private readonly Shader shader=Resources.Load<Shader>("VectorLabScreen");
        private Vector3 driver;
        private float outward;
        private readonly List<Face> mirrors=new List<Face>();
        private readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        // Unseen by the mirrors, or each would show itself in itself.
        public const int Layer=30;
        private Face cluster,middle;
        private Light cabin;
        private Camera tail;
        private bool tailSeen;
        private int turn;
        public bool HasCluster=>cluster!=null;
        // Middle of the screen in the dashboard, in the frame of the car.
        public CarFace MiddleFace{get{if(middle!=null)Follow(middle);return middle?.Shape;}}
        public Vector3? Middle=>middle==null?(Vector3?)null:middle.Shape.Centre;
        private readonly float tailEnd;
        public CarMirrors(Vector3 driver,float tailEnd){this.driver=driver;this.tailEnd=tailEnd;}

        // Looks for faces in a piece of the car: a door with its mirror, or the body with the dashboard.
        public void Take(CarModel.Part part,CarBodySkin skin,Transform under,bool body,Material housing)
        {
            if(shader==null||!shader.isSupported)return;
            if(!body)
            {
                foreach(bool left in new[]{true,false})
                {
                    var shape=CarFace.Mirror(part,left);if(shape==null)continue;
                    var face=Show("Mirror "+(left?"left":"right"),shape,part,skin,under,.88f);
                    face.Radius=MirrorView.OuterRadius;Aim(face,MirrorView.OuterWay(left),under,512,320);
                }
                return;
            }
            var screen=CarFace.Display(part,true);if(screen!=null)cluster=Show("Dashboard display",screen,part,skin,under,1.5f);
            screen=CarFace.Display(part,false);if(screen!=null)middle=Show("Middle display",screen,part,skin,under,1.5f);
            AddInner(under,housing);
            cabin=new GameObject("Cabin light").AddComponent<Light>();cabin.transform.SetParent(under,false);cabin.transform.localPosition=new Vector3(0,1.16f,-.05f);cabin.enabled=false;
            // As wide as the screen that shows it.
            float aspect=middle==null?2:middle.Shape.HalfWidth/middle.Shape.HalfHeight;tail=NewCamera("Reversing camera",under,Mathf.RoundToInt(450*Mathf.Sqrt(aspect)),Mathf.RoundToInt(450/Mathf.Sqrt(aspect)));tail.fieldOfView=aspect<1?96:78;
            tail.transform.localPosition=new Vector3(0,.86f,tailEnd-.05f);tail.transform.localRotation=Quaternion.Euler(24,180,0);
        }
        private Face Show(string name,CarFace shape,CarModel.Part part,CarBodySkin skin,Transform under,float shine)
        {
            var face=new Face{Shape=shape,Skin=skin,Vertices=new Vector3[shape.Indices.Length],Mesh=new Mesh{name=name},Material=new Material(shader){name=name,renderQueue=2750}};
            owned.Add(face.Mesh);owned.Add(face.Material);face.Material.SetFloat(ShineId,shine);
            var marks=new Vector2[shape.Indices.Length];var order=new int[marks.Length];var source=part.Vertices;
            for(int i=0;i<marks.Length;i++){shape.Mark(source[shape.Indices[i]],out float u,out float v);marks[i]=new Vector2(u,v);order[i]=i;}
            face.Mesh.MarkDynamic();face.Mesh.vertices=face.Vertices;face.Mesh.uv=marks;face.Mesh.triangles=order;
            Place(face,name,under);return face;
        }
        private static void Place(Face face,string name,Transform under)
        {
            face.Item=new GameObject(name){layer=Layer};face.Item.transform.SetParent(under,false);
            face.Item.AddComponent<MeshFilter>().sharedMesh=face.Mesh;var renderer=face.Item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=face.Material;renderer.shadowCastingMode=ShadowCastingMode.Off;face.Item.SetActive(false);
        }
        private Camera NewCamera(string name,Transform under,int width,int height)
        {
            var camera=new GameObject(name).AddComponent<Camera>();camera.transform.SetParent(under,false);camera.enabled=false;
            var picture=new RenderTexture(width,height,24,RenderTextureFormat.ARGBHalf){name=name,useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,anisoLevel=4};
            owned.Add(picture);camera.targetTexture=picture;return camera;
        }
        private void Turn(Face face)=>face.Tilt=MirrorView.Facing(face.Centre,driver,face.Way)-face.Normal;
        // As a driver sets them after moving the seat; outward in degrees for the two outside.
        public void Adjust(Vector3 eye,float outward)
        {
            if(eye==driver&&outward==this.outward)return;
            driver=eye;this.outward=outward;
            foreach(var face in mirrors){if(face.Radius>0)face.Way=MirrorView.OuterWay(face.Centre.x<0,outward);Turn(face);}
        }
        // Turned in its housing so that the driver sees that way in its middle.
        private void Aim(Face face,Vector3 way,Transform under,int width,int height)
        {
            face.Way=way;face.Centre=face.Shape.Centre;face.Normal=face.Shape.Normal;Turn(face);
            face.Camera=NewCamera(face.Item.name+" camera",under,width,height);face.Material.SetTexture(PictureId,face.Camera.targetTexture);mirrors.Add(face);
        }
        private void AddInner(Transform under,Material housing)
        {
            var part=new CarModel.Part{Vertices=new Vector3[4],Normals=new Vector3[4]};
            var normal=MirrorView.Facing(Inner,driver,MirrorView.InnerWay);MirrorView.Axes(normal,out var right,out var up);
            for(int i=0;i<4;i++){part.Vertices[i]=Inner+right*(i%2==0?-InnerWidth:InnerWidth)+up*(i<2?-InnerHeight:InnerHeight);part.Normals[i]=normal;}
            var shape=CarFace.Plate(part.Vertices);
            var face=new Face{Shape=shape,Vertices=part.Vertices,Mesh=new Mesh{name="Mirror inside"},Material=new Material(shader){name="Mirror inside",renderQueue=2750}};
            owned.Add(face.Mesh);owned.Add(face.Material);face.Material.SetFloat(ShineId,.85f);
            face.Mesh.vertices=part.Vertices;face.Mesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(0,1),new Vector2(1,1)};face.Mesh.triangles=shape.Indices;
            Place(face,"Mirror inside",under);Aim(face,MirrorView.InnerWay,under,768,208);
            // Its housing, and the arm to the foot on the windscreen.
            var shell=CarCabin.InnerMirror(Inner,normal,right,up,InnerWidth,InnerHeight);var made=new Mesh{name="Mirror housing",vertices=shell.Vertices,normals=shell.Normals,subMeshCount=1};owned.Add(made);
            var all=new List<int>();foreach(var g in shell.Groups)all.AddRange(g.Indices);made.SetTriangles(all,0);
            var item=new GameObject("Mirror housing"){layer=CarView.Layer};item.transform.SetParent(under,false);item.AddComponent<MeshFilter>().sharedMesh=made;item.AddComponent<MeshRenderer>().sharedMaterial=housing;
        }
        private static void Follow(Face face)
        {
            if(face.Skin==null||face.Bends==face.Skin.Bends)return;
            face.Bends=face.Skin.Bends;var source=face.Skin.Vertices;face.Shape.Fit(source);var lift=face.Shape.Normal*.0015f;
            for(int i=0;i<face.Vertices.Length;i++)face.Vertices[i]=source[face.Shape.Indices[i]]+lift;
            face.Mesh.vertices=face.Vertices;face.Mesh.RecalculateBounds();
        }
        // The cameras need the settings of the game's own one.
        public void Prepare(Action<Camera> set){void Set(Camera camera){set(camera);camera.cullingMask&=~(1<<Layer);}foreach(var mirror in mirrors)Set(mirror.Camera);if(tail!=null)Set(tail);}
        // Daylight that the seats and doors throw around inside; only drawn for an eye in there.
        public void Lit(bool inside,Action<Light> set){if(cabin==null)return;cabin.enabled=inside;if(inside)set(cabin);}
        // After the driver's camera has its place. Without mirrors their glass keeps the sky in it.
        public void Draw(Camera eye,bool inside,bool on,bool reversing,Texture clusterPicture,Texture middlePicture)
        {
            foreach(var face in mirrors){face.Camera.enabled=false;if(!inside||!on){face.Seen=false;if(face.Item.activeSelf)face.Item.SetActive(false);}}
            if(tail!=null)tail.enabled=false;
            Screen(cluster,inside,clusterPicture);
            if(!reversing)tailSeen=false;
            bool back=reversing&&tailSeen&&inside;Screen(middle,inside,back?tail.targetTexture:middlePicture);
            if(middle!=null){middle.Material.SetFloat(FlipId,back?1:0);middle.Material.SetFloat(LinesId,back?1:0);middle.Material.SetFloat(ShineId,back?1.1f:1.5f);}
            if(!inside){tailSeen=false;return;}
            int count=mirrors.Count+1;
            for(int i=0;i<count;i++)
            {
                turn=(turn+1)%count;
                if(turn==mirrors.Count){if(!reversing||tail==null||middle==null)continue;tail.farClipPlane=Math.Min(eye.farClipPlane,150);tail.nearClipPlane=.05f;tail.enabled=true;tailSeen=true;return;}
                if(!on)continue;
                var face=mirrors[turn];Follow(face);var under=face.Item.transform;
                var centre=under.TransformPoint(face.Shape.Centre);var at=eye.WorldToViewportPoint(centre);
                if(at.z<=0||at.x<-.12f||at.x>1.12f||at.y<-.12f||at.y>1.12f)continue;
                // In the car's own axes, so that its lean does not turn the picture.
                var seat=under.InverseTransformPoint(eye.transform.position);
                var glass=(face.Shape.Normal+face.Tilt).normalized;MirrorView.Bulge(seat,face.Shape.Centre,glass,face.Radius,out float across,out float upward);
                if(!MirrorView.Through(seat,face.Shape.Centre,glass,face.Shape.HalfWidth*across,face.Shape.HalfHeight*upward,1,out var view))continue;
                var camera=face.Camera;camera.transform.localPosition=view.Eye;camera.transform.localRotation=Quaternion.LookRotation(view.Forward,view.Up);
                camera.nearClipPlane=view.Near;camera.farClipPlane=Math.Min(eye.farClipPlane,400);
                camera.projectionMatrix=Matrix4x4.Frustum(view.Left,view.Rightmost,view.Bottom,view.Top,view.Near,camera.farClipPlane);
                camera.enabled=true;face.Seen=true;if(!face.Item.activeSelf)face.Item.SetActive(true);
                return;
            }
        }
        private static void Screen(Face face,bool inside,Texture picture)
        {
            if(face==null)return;
            bool on=inside&&picture!=null;if(face.Item.activeSelf!=on)face.Item.SetActive(on);
            if(!on)return;
            Follow(face);face.Material.SetTexture(PictureId,picture);
        }
        public void Release()
        {
            foreach(var face in mirrors)face.Camera.targetTexture=null;if(tail!=null)tail.targetTexture=null;
            foreach(var item in owned)UnityEngine.Object.Destroy(item);
        }
    }
}
#endif
