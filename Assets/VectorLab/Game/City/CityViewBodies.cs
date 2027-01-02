#if UNITY_5_3_OR_NEWER
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace VectorLab.Research
{
    // Draws the cars of the traffic that have a body of their own: they lean, bounce and fold with it.
    public sealed partial class CityView
    {
        // The skin of one car stretched over the frame; made in the background once it is needed.
        private sealed class Folds
        {
            public Task<CarBodySkin> Making;
            public CarBodySkin Skin;
            public Vector3[] Nodes,Vertices,Rest;
            public Vector3 Scale;
            public int Shape=-1;
            public float Next;
        }
        private static Quaternion Turned(CarBodySkin.Turn t)=>Quaternion.LookRotation(t.Z,t.Y);
        private bool DrawBody(DrawnCar d,float share,Vector3 eye,bool lit)
        {
            var rig=d.Car.Rig;if(rig==null)return false;
            TownRig.State a=rig.Before,b=rig.Now;var root=d.Root.transform;d.SetVisible(true);Cast(d.Renderer,true);
            var place=Vector3.Lerp(a.Origin,b.Origin,share);var turn=Quaternion.Slerp(Turned(a.Frame),Turned(b.Frame),share);root.localPosition=place;root.localRotation=turn;d.Placed=false;
            Fold(d,rig);Blink(d,d.Car,(place-eye).magnitude);Dress(d,0,lit);ApplyCarFade(d,1f,1f);
            if(d.Wheels==null)return true;
            var back=Quaternion.Inverse(turn);
            for(int i=0;i<4;i++)
            {
                TownRig.Wheel w=b[i],v=a[i];var at=back*(Vector3.Lerp(v.Place,w.Place,share)-place);
                // The axles of this car stand elsewhere than those of the frame.
                if(!w.Off)at+=d.Body.Hubs[i]-rig.RestHubs[i];else at.y+=d.Body.Hubs[i].y-rig.RestHubs[i].y;
                var pose=Quaternion.Slerp(Quaternion.LookRotation(v.Pose.Forward,v.Pose.Up),Quaternion.LookRotation(w.Pose.Forward,w.Pose.Up),share);
                float spin=v.Spin+Mathf.DeltaAngle(v.Spin,w.Spin)*share;
                d.Wheels[i].localPosition=at;d.Wheels[i].localRotation=back*pose*Quaternion.Euler(0,Mathf.Lerp(v.Steer,w.Steer,share),0)*Quaternion.Euler(spin,0,0)*(i%2==0?Quaternion.identity:Quaternion.Euler(0,180,0));
            }
            d.Moved=true;return true;
        }
        private void Fold(DrawnCar d,TownRig rig)
        {
            if(!rig.Bent)return;var f=d.Folds;
            if(f==null)
            {
                f=d.Folds=new Folds();var shape=d.Body.Shapes[0];float length=.1f,width=.1f;foreach(var v in shape.Vertices){length=Math.Max(length,Math.Abs(v.z));width=Math.Max(width,Math.Abs(v.x));}
                f.Scale=new Vector3(TownRig.HalfWidth/width,1,TownRig.HalfLength/length);f.Rest=shape.Vertices;var fitted=new Vector3[f.Rest.Length];
                for(int i=0;i<fitted.Length;i++)fitted[i]=Vector3.Scale(f.Rest[i],f.Scale);var normals=shape.Normals;var model=rig.Model;
                f.Making=Task.Run(()=>new CarBodySkin(model,fitted,normals));
            }
            if(f.Skin==null){if(!f.Making.IsCompleted)return;if(f.Making.IsFaulted){if(f.Shape!=-2)Debug.LogError("Town car skin: "+f.Making.Exception);f.Shape=-2;return;}f.Skin=f.Making.Result;f.Vertices=new Vector3[f.Rest.Length];}
            // Often while it folds, seldom while it only trembles.
            if(f.Shape==rig.Shape||clock<f.Next)return;f.Shape=rig.Shape;f.Next=clock+.04f;
            if(!f.Skin.Follow(rig.Session.Rig.Solver.Position,rig.Parts)&&d.Bent!=null)return;
            for(int i=0;i<f.Vertices.Length;i++){var move=f.Skin.Vertices[i]-f.Skin.Rest[i];f.Vertices[i]=f.Rest[i]+move;}
            if(d.Bent==null){d.Bent=UnityEngine.Object.Instantiate(d.Body.Meshes[0]);d.Bent.name="Folded town car";d.Bent.MarkDynamic();d.Level=-1;}
            d.Bent.vertices=f.Vertices;d.Bent.normals=f.Skin.Normals;d.Bent.RecalculateBounds();d.Dents=d.Car.Dents.Count;
        }
        // Without its body again: whole cars get their own wheels and shape back, wrecks stay as they were.
        private void Rest(DrawnCar d)
        {
            if(d.Car.Crumpled||!d.Moved)return;d.Moved=false;d.Folds=null;d.Dents=-1;
            if(d.Wheels!=null)for(int i=0;i<4;i++)d.Wheels[i].localPosition=d.Body.Hubs[i];
        }
    }
}
#endif
