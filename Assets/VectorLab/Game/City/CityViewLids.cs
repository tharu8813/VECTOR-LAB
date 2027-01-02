#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // Bonnet and boot of the cars of the town while somebody has them open, and what the hands do there.
    public sealed partial class CityView
    {
        private sealed class LidDrawn{public Transform Root,Leaf;public MeshRenderer Skin;public GameObject Under,Parcel;}
        private readonly Dictionary<string,Material> underLooks=new Dictionary<string,Material>();
        private readonly Dictionary<int,FootPose> lidPoses=new Dictionary<int,FootPose>();
        private Mesh parcelMesh;
        private Material parcelLook;

        private void Lids(Inside kept,TownLids lids)
        {
            kept.Lids=lids;
            for(int i=0;i<2;i++)
            {
                kept.Lid[i]=Build(lids.Lids[i].Skin,out kept.LidLooks[i]);kept.LidLining[i]=Wide(lids.Lids[i].Back);
                var v=new List<Vector3>();var n=new List<Vector3>();var lists=new List<int[]>();var looks=new List<Material>();
                foreach(var f in lids.Fittings)
                {
                    if(f.Under!=i)continue;
                    // An incomplete fitting must not invalidate the bounds of the entire assembly.
                    bool valid=true;
                    foreach(var vertex in f.Shape.Vertices)
                        if(!float.IsFinite(vertex.sqrMagnitude)){valid=false;break;}
                    if(!valid)continue;
                    int first=v.Count;v.AddRange(f.Shape.Vertices);n.AddRange(f.Shape.Normals);lists.Add(Array.ConvertAll(f.Shape.High,k=>k+first));
                    if(!underLooks.TryGetValue(f.Name,out var m))underLooks.Add(f.Name,m=Make("Under the lid: "+f.Name,new Color(f.Colour.x,f.Colour.y,f.Colour.z),f.Metal,f.Smooth));looks.Add(m);
                }
                var mesh=new Mesh{name="Under a lid",indexFormat=IndexFormat.UInt32};if(v.Count>0){mesh.SetVertices(v);mesh.SetNormals(n);}mesh.subMeshCount=lists.Count;for(int k=0;k<lists.Count;k++)mesh.SetTriangles(lists[k],k,false);if(v.Count>0)mesh.RecalculateBounds();meshes.Add(mesh);kept.Under[i]=mesh;kept.UnderLooks[i]=looks.ToArray();
            }
        }
        // With the body in its parts both lids are drawn by themselves, open or not.
        private void Lids(DrawnCar d,Riding r,Inside inside,bool open)
        {
            for(int i=0;i<2;i++)
            {
                var l=r.Lids[i];if(l==null){if(!open)continue;l=r.Lids[i]=NewLid(r,inside,i);}
                if(l.Root.gameObject.activeSelf!=open)l.Root.gameObject.SetActive(open);if(open)l.Skin.sharedMaterials=Panes(inside.LidLooks[i],d);
            }
        }
        private LidDrawn NewLid(Riding r,Inside inside,int i)
        {
            var shape=inside.Lids.Lids[i];var l=new LidDrawn{Root=new GameObject(i==TownLids.Boot?"Boot":"Bonnet").transform};l.Root.SetParent(r.Root.transform,false);l.Leaf=new GameObject("Lid").transform;l.Leaf.SetParent(l.Root,false);l.Leaf.localPosition=shape.HingeA;
            l.Skin=Item("Skin",l.Leaf,inside.Lid[i],Array.Empty<Material>());var back=Item("Lining",l.Leaf,inside.LidLining[i],new[]{lining});back.shadowCastingMode=ShadowCastingMode.Off;l.Skin.transform.localPosition=back.transform.localPosition=shape.HingeA*-1;
            var under=Item("Under",l.Root,inside.Under[i],inside.UnderLooks[i]);under.shadowCastingMode=ShadowCastingMode.Off;l.Under=under.gameObject;
            if(i==TownLids.Boot){Parcels();var p=Item("Shopping",l.Root,parcelMesh,new[]{parcelLook});p.shadowCastingMode=ShadowCastingMode.Off;p.transform.localPosition=inside.Lids.Place;l.Parcel=p.gameObject;}
            return l;
        }
        private static float LidAngle(CityLife.Car car,TownLids.Lid lid,int i,double alpha){float t=Mathf.Clamp01((float)(car.LidBefore[i]+(car.Lid[i]-car.LidBefore[i])*alpha));return lid.Furthest*t*t*(3-2*t);}
        private void TurnLids(DrawnCar d,Riding r,Inside inside,double alpha)
        {
            for(int i=0;i<2;i++)
            {
                var l=r.Lids[i];if(l==null)continue;var shape=inside.Lids.Lids[i];float angle=LidAngle(d.Car,shape,i,alpha);l.Leaf.localRotation=Quaternion.AngleAxis(angle*Mathf.Rad2Deg,shape.Axis);
                bool seen=angle>.01f;if(l.Under.activeSelf!=seen)l.Under.SetActive(seen);if(l.Parcel!=null&&l.Parcel.activeSelf!=(seen&&d.Car.Load))l.Parcel.SetActive(seen&&d.Car.Load);
            }
        }
        // A paper bag with two handles, standing on its foot.
        private void Parcels()
        {
            if(parcelMesh!=null)return;var b=new MapBuilder();b.Box(-.13f,.13f,0,.30f,-.055f,.055f,true);foreach(float z in new[]{-.045f,.045f}){b.Rod(new Vector3(-.05f,.29f,z),new Vector3(-.04f,.375f,z*.3f),.004f,.004f,6);b.Rod(new Vector3(.05f,.29f,z),new Vector3(.04f,.375f,z*.3f),.004f,.004f,6);b.Rod(new Vector3(-.04f,.375f,z*.3f),new Vector3(.04f,.375f,z*.3f),.004f,.004f,6);}
            parcelMesh=Build(b.ToMesh());meshes.Add(parcelMesh);parcelLook=Make("Shopping bag",new Color(.42f,.27f,.13f),0,.15f);
        }
        // It hangs from the left hand.
        private void ShowParcel(DrawnPerson d,bool shown,Vector3 pelvis)
        {
            if(d.Parcel==null)
            {
                if(!shown)return;Parcels();d.Parcel=Item("Shopping",d.Root.transform,parcelMesh,new[]{parcelLook}).transform;
            }
            // It hangs straight down, whichever way the arm swings.
            if(shown){HandHold.Hangs(d.Look,LeftOf(d),turns,pelvis,out var at,out var across);d.Parcel.localPosition=at+Vector3.down*.372f;d.Parcel.localRotation=Quaternion.LookRotation(across);}
            if(d.Parcel.gameObject.activeSelf!=shown)d.Parcel.gameObject.SetActive(shown);
        }
        // The right hand on the edge of the lid while it moves; with it open they bend over what is there.
        private void WorkLid(DrawnPerson d,CityLife.Person q,double alpha,Vector3 place,Quaternion facing,Vector3 pelvis)
        {
            var car=q.Ride;DrawnCar drawn=null;if(car!=null)foreach(var c in cars)if(c.Car==car){drawn=c;break;}if(drawn==null||!insides.TryGetValue(drawn.Body,out var inside))return;
            int i=q.Act==CityLife.Act.Boot?TownLids.Boot:TownLids.Bonnet;var lid=inside.Lids.Lids[i];float angle=LidAngle(car,lid,i,alpha),share=(float)car.Lid[i];bool open=share>=1;
            d.Bow=Mathf.MoveTowards(d.Bow,open?1:0,step*1.6f);float bow=d.Bow*d.Bow*(3-2*d.Bow)*(i==TownLids.Boot?26:32);
            foreach(var b in new[]{TownPeople.Bone.Spine,TownPeople.Bone.Spine2}){int k=(int)b;turns[k]=TownPeople.Turn.About(0,bow*.5)*turns[k];}
            if(!lidPoses.TryGetValue(d.Number,out var pose))lidPoses.Add(d.Number,pose=new FootPose(figures,d.Look));
            var body=drawn.Root.transform;var edge=body.localPosition+body.localRotation*lid.Turned(lid.Latch,angle);
            // Among the hoses, or on the floor of the boot; it wanders a little.
            var inner=body.localPosition+body.localRotation*(i==TownLids.Boot?inside.Lids.Place+new Vector3(.1f,.22f,0):new Vector3(.12f*Mathf.Sin(clock*.9f+q.Look),lid.Latch.y-.02f,lid.Latch.z-.22f));
            var aim=Vector3.Lerp(edge,inner,d.Bow);pose.Hand(turns,pelvis,Quaternion.Inverse(facing)*(aim-place)/d.Scale,open||share>0||q.Velocity.Length<.1?1:0);
            // The bag hangs a hand and its handles below the palm.
            if(q.Lays>0)pose.Hand(turns,pelvis,Quaternion.Inverse(facing)*(body.localPosition+body.localRotation*(inside.Lids.Place+Vector3.up*.40f)-place)/d.Scale,(float)q.Lays,true);
        }
    }
}
#endif
