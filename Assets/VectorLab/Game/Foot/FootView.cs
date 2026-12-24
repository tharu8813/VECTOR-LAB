#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Draws the player on foot with one of the town's people.
    public sealed class FootView
    {
        private readonly FootPose pose;
        private readonly FootStance stance;
        private readonly GameObject root;
        private readonly Transform[] bones=new Transform[TownPeople.Bones];
        private readonly SkinnedMeshRenderer renderer;
        private readonly Mesh mesh;
        private readonly List<Mesh> meshes=new List<Mesh>();
        private readonly Func<string,Color,Material> make;
        private readonly TownPeople.Person who;
        private Transform umbrella;
        private readonly List<Material> materials=new List<Material>();
        private readonly TownPeople.Turn[] turns=new TownPeople.Turn[TownPeople.Bones];
        public FootView(TownPeople all,int person,Transform parent,Func<string,Color,Material> make)
        {
            this.make=make;who=all.People[person];pose=new FootPose(all,who);stance=new FootStance(pose);
            root=new GameObject("Player on foot");root.transform.SetParent(parent,false);
            var shape=who.Shapes[0];int n=shape.Vertices.Length;var uv=new Vector2[n];var weights=new BoneWeight[n];var joints=new Matrix4x4[bones.Length];
            for(int i=0;i<n;i++)
            {
                uv[i]=new Vector2(shape.U[i],shape.V[i]);int k=i*4;
                weights[i]=new BoneWeight{boneIndex0=shape.Bones[k],boneIndex1=shape.Bones[k+1],boneIndex2=shape.Bones[k+2],boneIndex3=shape.Bones[k+3],
                    weight0=shape.Shares[k]/255f,weight1=shape.Shares[k+1]/255f,weight2=shape.Shares[k+2]/255f,weight3=shape.Shares[k+3]/255f};
            }
            for(int i=0;i<bones.Length;i++)
            {
                joints[i]=Matrix4x4.Translate(-who.Joints[i]);int up=TownPeople.Parent[i];
                bones[i]=new GameObject(((TownPeople.Bone)i).ToString()).transform;bones[i].SetParent(up<0?root.transform:bones[up],false);bones[i].localPosition=who.Joints[i]-(up<0?Vector3.zero:who.Joints[up]);
            }
            bool hair=shape.Triangles[2].Length>0;
            mesh=new Mesh{name="Player "+who.Name,vertices=shape.Vertices,normals=shape.Normals,uv=uv,boneWeights=weights,bindposes=joints,subMeshCount=hair?3:2};
            for(int p=0;p<mesh.subMeshCount;p++)mesh.SetTriangles(shape.Triangles[p],p,false);
            mesh.RecalculateBounds();mesh.RecalculateTangents();
            foreach(string part in hair?new[]{"body","head","opacity"}:new[]{"body","head"})
            {
                var saved=RenderMaterials.IsHdrp?Resources.Load<Material>("Surfaces/"+(part=="opacity"?"PersonHair":"Person")):null;
                var m=saved!=null?new Material(saved):make(who.Name,new Color(.6f,.5f,.45f));m.name="Player "+part;materials.Add(m);
                var picture=Resources.Load<Texture2D>("People/"+who.Name+"_"+part+"_color");foreach(string slot in new[]{"_BaseColorMap","_MainTex"})if(picture!=null&&m.HasProperty(slot))m.SetTexture(slot,picture);
                if(part=="opacity")continue;
                if(saved!=null)m.SetTexture("_NormalMap",Resources.Load<Texture2D>("People/"+who.Name+"_"+part+"_normal"));
                if(part=="head"&&m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.36f);
            }
            renderer=root.AddComponent<SkinnedMeshRenderer>();renderer.sharedMesh=mesh;renderer.bones=bones;renderer.rootBone=root.transform;renderer.sharedMaterials=materials.ToArray();
            renderer.localBounds=new Bounds(new Vector3(0,.9f,0),new Vector3(2.4f,2.6f,2.4f));renderer.skinnedMotionVectors=false;
        }
        // Gives back the height of the ground the figure stands on, smoothed over kerbs.
        public float Draw(double x,double z,double heading,double stride,double speed,double lying,double seconds,float dt,Func<double,double,double> ground,Vector3 eye,bool rain=false)
        {
            pose.Pose(stride,speed,seconds,lying,turns,out var pelvis);
            stance.Stand(x,z,heading,speed,lying,dt,ground,turns,ref pelvis);
            float lie=(float)(lying*lying*(3-2*lying));bool open=rain&&lying<=0;
            if(open&&umbrella==null)umbrella=new UmbrellaView(make,meshes,materials).New(1,root.transform);
            if(open)UmbrellaView.Hold(umbrella,who,turns,pelvis);
            root.transform.localPosition=new Vector3((float)x,stance.Body+.13f*lie,(float)z);
            root.transform.localRotation=Quaternion.LookRotation(new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading)))*Quaternion.Euler(86*lie,0,0);
            bones[0].localPosition=pelvis;for(int i=0;i<bones.Length;i++){var t=turns[i];bones[i].localRotation=new Quaternion(t.X,t.Y,t.Z,t.W);}
            // With a wall behind, the camera comes so near that only the inside of the head would be seen.
            float away=(eye-(root.transform.localPosition+Vector3.up*(1.5f*(1-lie)))).magnitude;renderer.enabled=away>.55f;
            // Nor should the cloth fill the picture.
            if(umbrella!=null){bool shown=open&&away>.9f;if(umbrella.gameObject.activeSelf!=shown)umbrella.gameObject.SetActive(shown);}
            return stance.Body;
        }
        public void Release()
        {
            if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            if(mesh!=null)UnityEngine.Object.Destroy(mesh);foreach(var m in meshes)UnityEngine.Object.Destroy(m);foreach(var m in materials)UnityEngine.Object.Destroy(m);
        }
    }
}
#endif
