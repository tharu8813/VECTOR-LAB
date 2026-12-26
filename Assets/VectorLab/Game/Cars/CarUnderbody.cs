using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What one sees of a car from below: covers, exhaust, shafts and frames, and the links that hold the wheels.
    public static partial class CarCabin
    {
        public const float AxleZ=1.65f,TrackX=.72f,HubY=.312f;
        public static CarModel.Part Underbody()
        {
            var kit=new Kit();Vector3 up=Vector3.up,down=Vector3.up*-1,right=Vector3.right,ahead=Vector3.forward;Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
            void Cover(float x,float z0,float z1){Tile(kit,Black,V(0,.25f,(z0+z1)*.5f),right,ahead,down,x,(z1-z0)*.5f,-.01f,.014f,.010f,14);}
            Cover(.75f,-1.18f,.98f);Cover(.485f,1.03f,2.22f);Cover(.485f,-2.37f,-1.38f);
            // Pressed ribs, the rails under the doors with their places for a jack.
            foreach(int s in new[]{-1,1})
            {
                foreach(float x in new[]{.30f,.55f})Band(kit,Black,V(s*x,.236f,-1.05f),V(s*x,.236f,.88f),right,down,.022f,.012f,3);
                Block(kit[Soft],s*.725f-.028f,s*.725f+.028f,.205f,.250f,-1.12f,.92f);foreach(float z in new[]{-.95f,.75f})Block(kit[Black],s*.725f-.04f,s*.725f+.04f,.196f,.21f,z-.05f,z+.05f);
                for(int k=0;k<4;k++)Block(kit[Gloss],s*.26f-.09f,s*.26f+.09f,.2352f,.2362f,1.18f+k*.055f,1.20f+k*.055f);
            }
            // Tank before the rear axle.
            Tile(kit,Soft,V(-.28f,.245f,-.90f),right,ahead,down,.34f,.20f,-.01f,.055f,.022f,6);
            // Exhaust from the engine to the back, with a silencer in the middle and one across the back.
            var pipe=new[]{V(.16f,.235f,1.12f),V(.16f,.200f,.92f),V(.16f,.200f,-.20f),V(.16f,.200f,-1.10f),V(.24f,.205f,-1.36f),V(.24f,.215f,-1.98f)};
            for(int i=0;i+1<pipe.Length;i++)kit[Metal].Rod(pipe[i],pipe[i+1],.027f,.027f,12,false);foreach(var p in pipe)kit[Metal].Rod(p+ahead*-.012f,p+ahead*.012f,.030f,.030f,12);
            Can(kit[Metal],V(.16f,.198f,.05f),V(.16f,.198f,-.52f),.072f);Can(kit[Metal],V(-.34f,.222f,-2.02f),V(.34f,.222f,-2.02f),.085f);
            foreach(int s in new[]{-1,1}){kit[Metal].Rod(V(s*.29f,.222f,-2.05f),V(s*.40f,.236f,-2.36f),.026f,.028f,12,false);kit[Black].Rod(V(s*.398f,.2358f,-2.33f),V(s*.40f,.236f,-2.355f),.024f,.024f,12);}
            // Shaft to the back and the gears between the rear wheels.
            kit[Metal].Rod(V(0,.215f,1.05f),V(0,.215f,-1.46f),.029f,.029f,14,false);foreach(float z in new[]{.98f,-.12f,-1.40f})kit[Black].Rod(V(0,.215f,z-.03f),V(0,.215f,z+.03f),.042f,.042f,14);
            Can(kit[Soft],V(0,.265f,-1.45f),V(0,.265f,-1.80f),.105f);Can(kit[Soft],V(-.16f,.275f,-1.65f),V(.16f,.275f,-1.65f),.075f);
            // Frames that carry the arms.
            foreach(float axle in new[]{AxleZ,-AxleZ})
            {
                foreach(float z in new[]{axle-.21f,axle+.21f})kit[Soft].Rod(V(-.40f,.228f,z),V(.40f,.228f,z),.030f,.030f,10);
                foreach(int s in new[]{-1,1}){kit[Soft].Rod(V(s*.36f,.230f,axle-.30f),V(s*.36f,.230f,axle+.30f),.034f,.034f,10);foreach(float z in new[]{axle-.20f,axle+.20f})kit[Black].Rod(V(s*.36f,.235f,z-.03f),V(s*.36f,.235f,z+.03f),.040f,.040f,12);}
            }
            // Bar against leaning.
            kit[Metal].Rod(V(-.44f,.262f,AxleZ-.34f),V(.44f,.262f,AxleZ-.34f),.011f,.011f,8);
            return kit.Join(255);
        }
        // A closed drum with rounded ends.
        private static void Can(MapBuilder on,Vector3 a,Vector3 b,float radius)
        {
            var way=(b-a).normalized;on.Rod(a,b,radius,radius,20,false);
            foreach(int e in new[]{-1,1}){var p=e<0?a:b;var out_=way*e;on.Rod(p,p+out_*(radius*.18f),radius,radius*.86f,20,false);on.Rod(p+out_*(radius*.18f),p+out_*(radius*.26f),radius*.86f,radius*.55f,20);}
        }
        // One link of a wheel: from the body to the hub, both for the right side; the left one mirrors it.
        public readonly struct Link
        {
            // At: on the body. End: from the middle of the hub, in the directions of the body. From and To: which share of the way it fills.
            public readonly string Name;public readonly CarModel.Part Shape;public readonly Vector3 At,End;public readonly float From,To;public readonly bool Front,Rear;
            public Link(string name,CarModel.Part shape,Vector3 at,Vector3 end,float from=0,float to=1,bool front=true,bool rear=true){Name=name;Shape=shape;At=at;End=end;From=from;To=to;Front=front;Rear=rear;}
        }
        // Shapes are a metre long along z; At is given from the middle of the axle.
        public static Link[] Links()
        {
            CarModel.Part Rod(string name,float a,float b){var kit=new Kit();kit[name].Rod(Vector3.zero,Vector3.forward,a,b,12);return kit.Join(255);}
            var coil=new Kit();const int turns=6,steps=16;
            for(int i=0;i<turns*steps;i++)
            {
                Vector3 P(int k){double a=2*Math.PI*k/steps;return new Vector3((float)Math.Cos(a)*.052f,(float)Math.Sin(a)*.052f,k/(float)(turns*steps));}
                coil[Metal].Rod(P(i),P(i+1),.0065f,.0065f,6,false);
            }
            var spring=coil.Join(255);
            return new[]
            {
                new Link("Lower arm front",Rod(Soft,.021f,.016f),new Vector3(.36f,.235f,.20f),new Vector3(-.055f,-.115f,.01f)),
                new Link("Lower arm rear",Rod(Soft,.021f,.016f),new Vector3(.36f,.235f,-.20f),new Vector3(-.055f,-.115f,-.01f)),
                new Link("Track rod",Rod(Metal,.0095f,.0085f),new Vector3(.34f,.275f,-.10f),new Vector3(-.07f,-.02f,-.125f)),
                new Link("Damper",Rod(Black,.026f,.026f),new Vector3(.50f,.68f,0),new Vector3(-.085f,-.07f,0),.48f,1),
                new Link("Damper rod",Rod(Metal,.0105f,.0105f),new Vector3(.50f,.68f,0),new Vector3(-.085f,-.07f,0),0,.55f),
                new Link("Spring",spring,new Vector3(.50f,.68f,0),new Vector3(-.085f,-.07f,0),.03f,.60f),
                new Link("Drive shaft",Rod(Metal,.017f,.017f),new Vector3(.14f,.275f,0),new Vector3(-.05f,0,0),0,1,false,true)
            };
        }
    }
#if UNITY_5_3_OR_NEWER
    // Draws the links of all wheels between the body and the hubs, wherever these are.
    public sealed class WheelLinks
    {
        private readonly List<(CarCabin.Link Link,int Wheel,Transform Drawn)> all=new List<(CarCabin.Link,int,Transform)>();
        private readonly Vector3[] hubs=new Vector3[4];private readonly bool[] held=new bool[4];
        public WheelLinks(Func<string,CarModel.Part,GameObject> show)
        {
            foreach(var link in CarCabin.Links())for(int i=0;i<4;i++)if(i<2?link.Front:link.Rear)
            {
                var o=show(link.Name+" "+i,link.Shape);foreach(var r in o.GetComponentsInChildren<Renderer>())r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;all.Add((link,i,o.transform));
            }
        }
        public void Hub(int i,Vector3 at,bool attached){hubs[i]=at;held[i]=attached;}
        public void Follow(Transform body)
        {
            var origin=body.localPosition;var turn=body.localRotation;
            foreach(var (link,i,drawn) in all)
            {
                if(drawn.gameObject.activeSelf!=held[i])drawn.gameObject.SetActive(held[i]);if(!held[i])continue;
                float side=i%2==0?-1:1,axle=i<2?CarCabin.AxleZ:-CarCabin.AxleZ;Vector3 a=origin+turn*new Vector3(link.At.x*side,link.At.y,axle+link.At.z),b=hubs[i]+turn*new Vector3(link.End.x*side,link.End.y,link.End.z);
                var way=b-a;float length=way.magnitude;if(length<.01f)continue;
                drawn.localPosition=a+way*link.From;drawn.localRotation=Quaternion.LookRotation(way/length,turn*Vector3.forward);drawn.localScale=new Vector3(1,1,length*(link.To-link.From));
            }
        }
    }
#endif
}
