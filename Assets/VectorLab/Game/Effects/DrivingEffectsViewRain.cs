#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab.Game
{
    // Falling rain in a box around the camera and the small rings where drops
    // meet the ground. The drops are moved by the shader; only the rings are uploaded.
    public sealed partial class DrivingEffectsView
    {
        private const int Drops=4200,Rings=480;
        private const float RingLife=.24f;
        private static readonly Vector3 Box=new Vector3(26,16,26),Fall=new Vector3(.9f,-9,.5f);
        private static readonly int BoxId=Shader.PropertyToID("_RainBox"),OffsetId=Shader.PropertyToID("_RainOffset"),StreakId=Shader.PropertyToID("_RainStreak");
        private static readonly int RoofId=Shader.PropertyToID("_RainRoof"),RoofWayId=Shader.PropertyToID("_RainRoofWay"),RoofsId=Shader.PropertyToID("_RainRoofs");
        private readonly Vector4[] roofAt=new Vector4[RainShelter.Most],roofWay=new Vector4[RainShelter.Most];
        private Layer drops,rings;
        private Shader rainShader;
        private Transform rainParent;
        private double fellX,fellY,fellZ;
        private Vector3 lastEye;
        private float rainClock;
        private readonly Vector4[] ringAt=new Vector4[Rings];
        private System.Random dice=new System.Random(5);
        private float Chance()=>(float)dice.NextDouble();
        private void EndRain(){drops?.Release();rings?.Release();drops=rings=null;rainShader=null;rainParent=null;}
        private static float Wrapped(double x){x-=Math.Floor(x);return (float)x;}
        private void DrawRain(float rain,Camera camera,Color light)
        {
            if(rain<=0||camera==null){drops?.Show(0);rings?.Show(0);return;}
            if(drops==null)
            {
                if(rainShader==null)return;
                drops=new Layer("Rain",rainParent,rainShader,3,3020,Drops*4,true);rings=new Layer("Rain on the ground",rainParent,rainShader,4,2995,Rings*4,true);
                for(int i=0;i<Drops;i++)
                {
                    var seed=new Vector3(Chance(),Chance(),Chance());float strong=.5f+.5f*Chance();
                    for(int k=0;k<4;k++)drops.Vertices[4*i+k]=new Vertex{Position=seed,Color=new Vector4(.80f,.84f,.88f,strong),Data=new Vector4(k<2?-1:1,(k&1)*2-1,0,0)};
                }
                drops.Upload(0,Drops*4);for(int i=0;i<Rings;i++)ringAt[i]=new Vector4(0,-1000,0,-Chance()*RingLife);
                lastEye=camera.transform.position;
            }
            float dt=Mathf.Min(.05f,Time.deltaTime);rainClock+=dt;
            var eye=camera.transform.position;var moved=eye-lastEye;lastEye=eye;
            // A cut to another place is no wind.
            var pass=dt>0&&moved.magnitude<120*dt?moved/dt:Vector3.zero;
            fellX+=Fall.x*dt;fellY+=Fall.y*dt;fellZ+=Fall.z*dt;
            drops.Material.SetVector(BoxId,Box);drops.Material.SetColor(LightId,light);
            drops.Material.SetVector(OffsetId,new Vector4(Wrapped((fellX-eye.x)/Box.x),Wrapped((fellY-eye.y)/Box.y),Wrapped((fellZ-eye.z)/Box.z),0));
            drops.Material.SetVector(StreakId,(Fall-pass)*.016f);
            // None falls under a roof.
            rain=Mathf.Clamp01(rain);
            var roofs=RainShelter.Places;int roofCount=Mathf.Min(roofs.Count,RainShelter.Most);for(int i=0;i<roofCount;i++){var q=roofs[i];var m=rainParent.TransformPoint(q.Middle);var a=rainParent.TransformDirection(q.Along);roofAt[i]=new Vector4(m.x,m.y,m.z,q.Wide);roofWay[i]=new Vector4(a.x,a.z,0,q.Deep);}
            drops.Material.SetVectorArray(RoofId,roofAt);drops.Material.SetVectorArray(RoofWayId,roofWay);drops.Material.SetFloat(RoofsId,roofCount);
            // Weak rain has fewer drops, each as strong as ever.
            drops.Show(Mathf.CeilToInt(Drops*rain)*6);int shown=Mathf.CeilToInt(Rings*rain);
            var road=effects.Road;var local=rainParent.InverseTransformPoint(eye);var ahead=rainParent.InverseTransformDirection(camera.transform.forward);
            var flat=new Vector2(ahead.x,ahead.z).normalized*8;
            for(int i=0;i<shown;i++)
            {
                var r=ringAt[i];r.w+=dt;
                if(r.w>=RingLife)
                {
                    float x=local.x+flat.x+(2*Chance()-1)*11,z=local.z+flat.y+(2*Chance()-1)*11;
                    float y=DrivingEffects.Ground(road,x,z,out _,local.y).y;r=new Vector4(x,RainShelter.Dry(new Vector3(x,y,z))?-900:y+.018f,z,r.w-RingLife);if(r.w>RingLife)r.w=0;
                }
                ringAt[i]=r;float t=Mathf.Clamp01(r.w/RingLife);
                for(int k=0;k<4;k++)rings.Vertices[4*i+k]=new Vertex{Position=r,Color=new Vector4(.80f,.84f,.88f,.24f*(1-t)),Data=new Vector4(k<2?-1:1,(k&1)*2-1,.010f+.055f*t,t)};
            }
            rings.Upload(0,shown*4);rings.Material.SetColor(LightId,light);rings.Show(shown*6);
        }
    }
}
#endif
