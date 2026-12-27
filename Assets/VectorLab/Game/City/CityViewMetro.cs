#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The passengers of the underground, in the halls and in the cars that carry them.
    public sealed partial class CityView
    {
        private const float FarGuestBelow=42;
        private readonly Dictionary<MetroLife.Rider,DrawnPerson> passengers=new Dictionary<MetroLife.Rider,DrawnPerson>();
        private readonly List<MetroLife.Rider> gonePassengers=new List<MetroLife.Rider>();
        public int PassengersShown=>passengers.Count;
        public void HidePassengers(){foreach(var d in passengers.Values)if(d.Root!=null)UnityEngine.Object.Destroy(d.Root);passengers.Clear();}
        public void DrawPassengers(MetroLife life,Vector3 eye,Func<int,int,Transform> wagon,bool below)
        {
            if(figures==null)return;foreach(var g in passengers.Values)ShowWorn(g,g.Renderer.enabled,false);int room=2;foreach(var p in life.People)
            {
                bool there=passengers.TryGetValue(p,out var d);Vector3 at,real;Transform by=root.transform;SpatialCityVenues.Site site=null;
                if(p.Now==MetroLife.State.Gone){if(there)gonePassengers.Add(p);continue;}
                if(p.Aboard){by=wagon(p.Train,p.Car);at=new Vector3((float)p.X,0,(float)p.Z);real=by.localPosition+by.localRotation*at;if(!by.gameObject.activeSelf){if(there)gonePassengers.Add(p);continue;}}
                else{site=life.Track.Stops[p.Stop];real=at=site.At((float)p.X,(float)p.Z,site.LevelY(1)+life.Height(p,p.X,p.Z));}
                float away=(real-eye).magnitude;
                // Somebody else took over the life of one who left.
                if(there&&(d.Person.Look!=p.Look||away>FarGuestBelow+10)){gonePassengers.Add(p);continue;}
                if(!there){if(away>FarGuestBelow||room--<=0)continue;d=Show(new CityLife.Person{Look=p.Look});d.Renderer.sharedMaterials=Indoors(d);d.Renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;d.Root.name="Rider";passengers.Add(p,d);}
                if(d.Root.transform.parent!=by){d.Root.transform.SetParent(by,false);d.Moving=false;}
                double heading=p.Heading;if(site!=null){var w=site.Right*(float)Math.Cos(p.Heading)+site.Into*(float)Math.Sin(p.Heading);heading=Math.Atan2(w.z,w.x);}
                bool seen=(real-eye).sqrMagnitude>.45f*.45f&&(p.Aboard||p.Level==1||p.OnStairs?below||eye.y<3:true);var flat=new Vector2(real.x-eye.x,real.z-eye.z);if(flat.sqrMagnitude<.5f*.5f&&Mathf.Abs(real.y+1-eye.y)<1.2f)seen=false;if(d.Renderer.enabled!=seen)d.Renderer.enabled=seen;if(!seen){d.Moving=false;continue;}
                int level=away<9?0:away<20?1:2;if(level!=d.Level){d.Level=level;d.Renderer.sharedMesh=d.Meshes[level];}
                var kind=Telephone(d,p.Kind,!there);double pace=p.Speed/d.Scale,seated=p.Seat>0?p.Seat:-1;Vector3 pelvis;bool near=away<14&&p.Seat<=0;
                if(near)
                {
                    double size=d.Scale;if(d.Motion==null)d.Motion=new WalkerMotion(figures,d.Look,p.Look);var who=p;var place=site;float level0=at.y;
                    // The floor under the feet: steps on the stairs, level everywhere else.
                    d.Ground=(a,b)=>{if(place==null||!who.OnStairs)return level0/size;var g=new Vector3((float)(a*size),0,(float)(b*size))-place.Corner;return place.At(0,0,place.LevelY(1)+life.Height(who,Vector3.Dot(g,place.Right),Vector3.Dot(g,place.Into))).y/size;};
                    if(!d.Moving)d.Motion.Reset();at.y=d.Motion.Pose(at.x/size,at.z/size,heading,p.Stride,pace,clock+p.Look*2.9,0,false,kind,seated,0,false,step,d.Ground,turns,out pelvis)*d.Scale;heading=d.Motion.Facing;
                }
                else figures.Pose(d.Look,p.Stride,pace,clock+p.Look*2.9,0,turns,out pelvis,kind,false,seated);if(!near)ArmRoom.Of(d.Look).Keep(turns,pelvis);
                d.Moving=near;ShowPhone(d,pelvis);Closes(d,0,d.Calls>.35f?.34f:0);Stand(d,at,heading);d.Bones[0].localPosition=pelvis;for(int b=0;b<d.Bones.Length;b++){var t=turns[b];d.Bones[b].localRotation=new Quaternion(t.X,t.Y,t.Z,t.W);}
            }
            foreach(var p in gonePassengers){if(passengers.TryGetValue(p,out var d)&&d.Root!=null)UnityEngine.Object.Destroy(d.Root);passengers.Remove(p);}gonePassengers.Clear();
        }
    }
}
#endif
