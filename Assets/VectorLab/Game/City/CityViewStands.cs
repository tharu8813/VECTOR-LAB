#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // The taxi stands: a yellow sign on a post, and a small roof with a bench for those who wait.
    public sealed partial class CityView
    {
        // Letters out of straight strokes, in a square from the lower left.
        private static float[][] LetterLines(char c)
        {
            switch(c)
            {
                case 'T':return new[]{new[]{0f,1,1,1},new[]{.5f,1,.5f,0}};case 'A':return new[]{new[]{0f,0,.5f,1},new[]{.5f,1,1,0},new[]{.2f,.36f,.8f,.36f}};
                case 'X':return new[]{new[]{0f,0,1,1},new[]{0f,1,1,0}};case 'I':return new[]{new[]{.5f,0,.5f,1}};
                case '택':return new[]{new[]{0f,1,.5f,1},new[]{0f,.73f,.5f,.73f},new[]{0f,.46f,.5f,.46f},new[]{0f,.46f,0,1},new[]{.68f,.42f,.68f,1},new[]{.95f,.42f,.95f,1},new[]{.68f,.72f,.95f,.72f},new[]{.18f,.26f,.95f,.26f},new[]{.95f,.26f,.95f,-.04f}};
                case '시':return new[]{new[]{.33f,.98f,.30f,.62f},new[]{.31f,.66f,0,.12f},new[]{.31f,.66f,.64f,.12f},new[]{.92f,-.04f,.92f,1}};default:return new float[0][];
            }
        }
        private static void Letters(MapBuilder b,string text,Vector3 middle,Vector3 right,float high,float deep)
        {
            var out_=Vector3.Cross(Vector3.up,right).normalized;float step=high*1.22f,t=high*.075f;var at=middle-right*(step*(text.Length-1)*.5f)+out_*deep;foreach(char c in text)
            {
                foreach(var s in LetterLines(c))
                {
                    var p=at+right*((s[0]-.5f)*high*.86f)+Vector3.up*((s[1]-.5f)*high);var q=at+right*((s[2]-.5f)*high*.86f)+Vector3.up*((s[3]-.5f)*high);var way=(q-p).normalized;var side=Vector3.Cross(out_,way)*t;p-=way*t;q+=way*t;b.Quad(p-side,q-side,q+side,p+side,out_);
                }
                at+=right*step;
            }
        }
        private IEnumerator<float> StageTaxiStandsStaged(bool staged,System.Diagnostics.Stopwatch swSlice)
        {
            if(TaxiStands.All.Length==0)yield break;var steel=Make("Taxi stand steel",new Color(.24f,.26f,.29f),.75f,.55f);var yellow=Make("Taxi stand yellow",new Color(.95f,.70f,.05f),0,.45f);var ink=Make("Taxi stand letters",new Color(.05f,.05f,.06f),0,.3f);var wood=Make("Taxi stand bench",new Color(.42f,.27f,.15f),0,.35f);var pane=clearGlass??glass;var lamp=Lit("Taxi stand lamp",new Color(1.3f,1.2f,.95f));
            for(int si=0;si<TaxiStands.All.Length;si++)
            {
                var s=TaxiStands.All[si];
                var metal_=new MapBuilder();var plate=new MapBuilder();var letters=new MapBuilder();var bench=new MapBuilder();var panes=new MapBuilder();var light=new MapBuilder();
                // As with the bus stops: along the kerb the way one drives, and in from the kerb.
                static void Slab(MapBuilder to,float x0,float x1,float y0,float y1,float z0,float z1)=>to.Box(-x1,-x0,y0,y1,z0,z1,true);
                const float px=(float)TaxiStands.Sign,pz=(float)TaxiStands.Post;metal_.Rod(new Vector3(-px,0,pz),new Vector3(-px,2.98f,pz),.04f,.04f,10);
                Slab(plate,px-.06f,px+.06f,2.18f,2.94f,pz-.42f,pz+.42f);foreach(int side in new[]{1,-1}){Letters(letters,"택시",new Vector3(-px,2.70f,pz),new Vector3(0,0,side),.30f,.064f);Letters(letters,"TAXI",new Vector3(-px,2.34f,pz),new Vector3(0,0,side),.155f,.064f);}
                if(s.Back>0)
                {
                    const float L=(float)TaxiStands.RoofBack,R=(float)TaxiStands.RoofFront,H=TaxiStands.High;float back=(float)s.Back;foreach(float x in new[]{L+.05f,R-.05f}){Slab(metal_,x-.04f,x+.04f,0,H,back-.12f,back-.04f);Slab(metal_,x-.035f,x+.035f,H-.10f,H,back-1.3f,back-.04f);}
                    Slab(metal_,L,R,H-.10f,H,back-.12f,back-.04f);Slab(metal_,L,R,.10f,.16f,back-.11f,back-.05f);Slab(plate,L-.1f,R+.1f,H,H+.24f,back-1.45f,back+.02f);Letters(letters,"택시",new Vector3(-(L+R)*.5f-.62f,H+.12f,back-1.45f),Vector3.right,.17f,.006f);Letters(letters,"TAXI",new Vector3(-(L+R)*.5f+.42f,H+.12f,back-1.45f),Vector3.right,.15f,.006f);
                    Slab(light,L+.3f,R-.3f,H-.022f,H-.002f,back-.80f,back-.71f);Slab(panes,L+.09f,R-.09f,.18f,H-.12f,back-.085f,back-.075f);foreach(float x in new[]{L+.05f,R-.05f})Slab(panes,x-.005f,x+.005f,.25f,H-.12f,back-.6f,back-.14f);
                    Slab(bench,L+.6f,R-.6f,.41f,.46f,back-.55f,back-.18f);foreach(float x in new[]{L+.8f,R-.8f})Slab(metal_,x-.03f,x+.03f,0,.41f,back-.5f,back-.23f);
                }
                var item=new GameObject("Taxi stand");item.transform.SetParent(root.transform,false);item.transform.localPosition=new Vector3((float)s.Kerb.X,(float)SpatialCity.CurbHeight,(float)s.Kerb.Z);item.transform.localRotation=Quaternion.LookRotation(new Vector3((float)s.In.X,0,(float)s.In.Z));
                var list=new List<(MapBuilder B,Material M)>{(metal_,steel),(plate,yellow),(letters,ink)};if(s.Back>0){list.Add((bench,wood));list.Add((panes,pane));list.Add((light,lamp));}
                foreach(var (b,m) in list){var r=Item("Taxi stand part",item.transform,Build(b.ToMesh()),new[]{m});Limit(r,item.transform.localPosition,m==pane||m==ink?120:260,m==pane||m==lamp||m==ink?0:70);if(m==pane||m==lamp||m==ink)r.shadowCastingMode=ShadowCastingMode.Off;}
                if(staged&&swSlice.ElapsedMilliseconds>=12)yield return (si+1f)/TaxiStands.All.Length;
            }
        }
    }
}
#endif
