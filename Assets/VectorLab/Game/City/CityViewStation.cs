#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The pumps of the petrol station with their nozzles and hoses.
    public sealed partial class CityView
    {
        // Far from the pumps their hoses are not worth drawing.
        private const float FarPump=550,FarNozzle=160;
        private sealed class HungNozzle{public int Pump;public bool East,North;public GameObject Root;public Renderer[] Renderers;public float Fade;}
        private sealed class DrawnPump{public GameObject Root;public Renderer Renderer;public Vector3 At;public float Fade;}
        private readonly List<DrawnPump> pumps=new List<DrawnPump>();
        private readonly List<HungNozzle> hung=new List<HungNozzle>();
        private int takenPump=-1;
        private bool takenEast;
        // The nozzle on the north side of that face is in somebody's hand or in a car; -1 for none.
        public void TakeNozzle(int pump,bool east){takenPump=pump;takenEast=east;}
        // A thing of one mesh, only the surfaces of one look if asked for.
        internal static Mesh Shape(TownCar shape,TownCar.Look? only=null)
        {
            var mesh=new Mesh{name="Town thing",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.vertices=shape.Vertices;mesh.normals=shape.Normals;
            var uv=new Vector2[shape.U.Length];for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(shape.U[i],shape.V[i]);mesh.uv=uv;
            var all=new List<int>();for(int k=0;k<TownCar.Looks;k++)if(only==null||(int)only==k)all.AddRange(shape.Indices[k]);
            mesh.SetTriangles(all,0);mesh.RecalculateBounds();mesh.UploadMeshData(true);return mesh;
        }
        private void BuildStation()
        {
            var parts=Things();if(parts==null)return;
            Mesh Of(string name){var m=Shape(parts.Find(name).Body);meshes.Add(m);return m;}
            var look=new[]{Pictured("Pump",Color.white,Resources.Load<Texture2D>("Fleet/Pump"),.45f)};
            Mesh pump=Of("Pump");var nozzles=new[]{Of("HungLeft"),Of("HungRight")};var hoses=new[]{Of("HoseLeft"),Of("HoseRight")};
            for(int i=0;i<SpatialCityStation.Pumps.Length;i++)
            {
                var at=SpatialCityStation.Pumps[i]+Vector3.up*((float)SpatialCity.CurbHeight+SpatialCityStation.Island);
                var body=Item("Pump",root.transform,pump,look);body.transform.localPosition=at;body.transform.localRotation=Quaternion.LookRotation(Vector3.right);pumps.Add(new DrawnPump{Root=body.gameObject,Renderer=body,At=at,Fade=1f});
                foreach(bool east in new[]{true,false})for(int k=0;k<2;k++)
                {
                    var item=new GameObject("Hung nozzle");item.transform.SetParent(root.transform,false);item.transform.localPosition=at;item.transform.localRotation=Quaternion.LookRotation(east?Vector3.right:Vector3.left);
                    var rNoz=Item("Nozzle",item.transform,nozzles[k],look);var rHose=Item("Hose",item.transform,hoses[k],look);
                    hung.Add(new HungNozzle{Pump=i,East=east,North=east==(k==0),Root=item,Renderers=new Renderer[]{rNoz,rHose},Fade=1f});
                }
            }
        }
        private void ShowStation(Vector3 eye)
        {
            float delta=Mathf.Min(step,.08f)*2.6f;
            foreach(var p in pumps)
            {
                float dist=(p.At-eye).magnitude;
                float target=Mathf.Clamp01((FarPump*1.05f-dist)/18f);
                p.Fade=currentJump?target:Mathf.MoveTowards(p.Fade,target,delta);
                bool show=p.Fade>.01f;
                if(p.Root.activeSelf!=show)p.Root.SetActive(show);
                if(show)RenderMaterials.SetFade(p.Renderer,p.Fade,p.Fade);
            }
            foreach(var n in hung)
            {
                bool taken=n.Pump==takenPump&&n.East==takenEast&&n.North;
                float dist=(pumps[n.Pump].At-eye).magnitude;
                float target=taken?0f:Mathf.Clamp01((FarNozzle*1.1f-dist)/8f);
                n.Fade=taken||currentJump?target:Mathf.MoveTowards(n.Fade,target,delta);
                bool show=n.Fade>.01f;
                if(n.Root.activeSelf!=show)n.Root.SetActive(show);
                if(show&&n.Renderers!=null)for(int ri=0;ri<n.Renderers.Length;ri++)RenderMaterials.SetFade(n.Renderers[ri],n.Fade,n.Fade);
            }
        }
    }
}
#endif
