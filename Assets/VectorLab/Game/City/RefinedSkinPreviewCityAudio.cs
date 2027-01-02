#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Extra 3D spatial city audio details:
    // - Korean acoustic pedestrian crosswalk signals (bird chirp for N-S, cricket trill for E-W, faster when blinking)
    // - Periodic overhead jet flyover near Inman Airport
    public sealed partial class RefinedSkinPreview
    {
        private AudioSource crosswalkVoice,jetVoice;
        private AudioClip birdWalkClip,cricketWalkClip,jetFlyClip;
        private float crosswalkCooldown,jetTimer=18f,jetAge=-1f,jetDir=1f;
        private const float JetDuration=13f;

        private void UpdateCityAudio(float dt)
        {
            if(Application.isBatchMode||soundMuted||!running||!CityActive||InTunnelNow||Below||Riding)
            {
                if(jetVoice!=null&&jetVoice.isPlaying)jetVoice.Stop();
                if(crosswalkVoice!=null&&crosswalkVoice.isPlaying)crosswalkVoice.Stop();
                jetAge=-1f;
                return;
            }
            var at=DrawnPlace;
            float exterior=OnFoot?1f:Mathf.Lerp(.20f,.85f,Mathf.Max(WindowDown(0),WindowDown(1)));
            StepCrosswalkAudio(dt,at,exterior);
            StepAirportJetAudio(dt,at,exterior);
        }

        private void StepCrosswalkAudio(float dt,Game.Traffic.TrafficVector at,float exterior)
        {
            if(cityLife==null)return;
            crosswalkCooldown-=dt;
            if(crosswalkCooldown>0)return;
            SpatialCity.Crossing best=null;double bestD2=34*34;
            foreach(var c in SpatialCity.Crossings)
            {
                if(!c.Signalled)continue;
                double dx=c.X-at.X,dz=c.Z-at.Z,d2=dx*dx+dz*dz;
                if(d2<bestD2){bestD2=d2;best=c;}
            }
            if(best==null){crosswalkCooldown=.35f;return;}
            var ns=cityLife.WalkSignal(best,true);
            var ew=cityLife.WalkSignal(best,false);
            bool nsActive=ns==CityLife.Walk.Go||ns==CityLife.Walk.Blink;
            bool ewActive=ew==CityLife.Walk.Go||ew==CityLife.Walk.Blink;
            if(!nsActive&&!ewActive){crosswalkCooldown=.25f;return;}
            bool useNs=nsActive;
            bool blink=useNs?ns==CityLife.Walk.Blink:ew==CityLife.Walk.Blink;
            if(crosswalkVoice==null)
            {
                var g=new GameObject("CrosswalkSignal");g.transform.SetParent(transform,false);
                crosswalkVoice=g.AddComponent<AudioSource>();crosswalkVoice.playOnAwake=false;
                crosswalkVoice.spatialBlend=.92f;crosswalkVoice.dopplerLevel=0;crosswalkVoice.minDistance=3.5f;crosswalkVoice.maxDistance=36f;
                crosswalkVoice.rolloffMode=AudioRolloffMode.Logarithmic;crosswalkVoice.spread=22f;
            }
            // Place at the nearest corner signal pole of the crossing.
            float sx=(float)(best.X+(at.X>=best.X?best.HalfX+1.4:-best.HalfX-1.4));
            float sz=(float)(best.Z+(at.Z>=best.Z?best.HalfZ+1.4:-best.HalfZ-1.4));
            crosswalkVoice.transform.position=new Vector3(sx,2.4f,sz);
            if(useNs)
            {
                if(birdWalkClip==null)birdWalkClip=MakeBirdWalkClip();
                crosswalkVoice.PlayOneShot(birdWalkClip,.26f*exterior);
            }
            else
            {
                if(cricketWalkClip==null)cricketWalkClip=MakeCricketWalkClip();
                crosswalkVoice.PlayOneShot(cricketWalkClip,.22f*exterior);
            }
            crosswalkCooldown=blink?1.05f:1.85f;
        }

        private void StepAirportJetAudio(float dt,Game.Traffic.TrafficVector at,float exterior)
        {
            if(at.X>-3600)
            {
                if(jetVoice!=null&&jetVoice.isPlaying)jetVoice.Stop();
                jetAge=-1f;return;
            }
            if(jetAge>=0)
            {
                jetAge+=dt;
                if(jetAge>=JetDuration||jetVoice==null){jetAge=-1f;jetTimer=42f+((int)(Time.unscaledTime*13)%32);return;}
                float u=jetAge/JetDuration;
                float z=(float)at.Z+jetDir*(u-.5f)*900f;
                float x=(float)OuterLand.RunwayX;
                float y=85f+Mathf.Abs(u-.5f)*110f;
                jetVoice.transform.position=new Vector3(x,y,z);
                // Subtle Doppler pitch drop as the aircraft passes overhead.
                jetVoice.pitch=Mathf.Lerp(1.16f,.82f,u);
                jetVoice.volume=.46f*exterior*Mathf.Sin(Mathf.PI*u);
                return;
            }
            jetTimer-=dt;
            if(jetTimer>0)return;
            if(jetVoice==null)
            {
                var g=new GameObject("AirportJet");g.transform.SetParent(transform,false);
                jetVoice=g.AddComponent<AudioSource>();jetVoice.playOnAwake=false;jetVoice.loop=false;
                jetVoice.spatialBlend=.86f;jetVoice.dopplerLevel=.25f;jetVoice.minDistance=75f;jetVoice.maxDistance=1200f;
                jetVoice.rolloffMode=AudioRolloffMode.Logarithmic;jetVoice.spread=40f;
                jetFlyClip=MakeJetFlyClip();jetVoice.clip=jetFlyClip;
            }
            jetDir=-jetDir;jetAge=0f;
            jetVoice.transform.position=new Vector3((float)OuterLand.RunwayX,140f,(float)at.Z-jetDir*450f);
            jetVoice.volume=.01f;jetVoice.pitch=1.16f;jetVoice.Play();
        }

        private void ReleaseCityAudio()
        {
            if(crosswalkVoice!=null)Destroy(crosswalkVoice.gameObject);
            if(jetVoice!=null)Destroy(jetVoice.gameObject);
            crosswalkVoice=jetVoice=null;
            if(birdWalkClip!=null)Destroy(birdWalkClip);
            if(cricketWalkClip!=null)Destroy(cricketWalkClip);
            if(jetFlyClip!=null)Destroy(jetFlyClip);
            birdWalkClip=cricketWalkClip=jetFlyClip=null;
            jetAge=-1f;
        }

        // Korean N-S pedestrian signal: crisp two-note bird chirp ("ppi-ppippi").
        private static AudioClip MakeBirdWalkClip()
        {
            const int rate=22050,len=(int)(rate*.42f);
            var data=new float[len];
            for(int i=0;i<len;i++)
            {
                double t=i/(double)rate,v=0;
                if(t<.14){double u=t/.14,f=2650+700*Math.Sin(Math.PI*u);v=Math.Sin(2*Math.PI*f*t)*Math.Sin(Math.PI*u)*.55;}
                else if(t>.18&&t<.38){double u=(t-.18)/.20,f=2950+520*Math.Sin(Math.PI*u*2);v=Math.Sin(2*Math.PI*f*(t-.18))*Math.Sin(Math.PI*u)*.62;}
                data[i]=(float)v;
            }
            var clip=AudioClip.Create("CrosswalkBird",len,1,rate,false);clip.SetData(data,0);return clip;
        }

        // Korean E-W pedestrian signal: bright cricket trill ("jjireureu").
        private static AudioClip MakeCricketWalkClip()
        {
            const int rate=22050,len=(int)(rate*.46f);
            var data=new float[len];
            for(int i=0;i<len;i++)
            {
                double t=i/(double)rate,env=Math.Sin(Math.PI*Math.Min(1,t/.46));
                double pulse=.5+.5*Math.Sin(2*Math.PI*28*t);
                double tone=Math.Sin(2*Math.PI*4150*t)*.65+Math.Sin(2*Math.PI*8300*t)*.20;
                data[i]=(float)(tone*pulse*env*.45);
            }
            var clip=AudioClip.Create("CrosswalkCricket",len,1,rate,false);clip.SetData(data,0);return clip;
        }

        // Procedural jet airliner pass-by (broadband roar + turbine whine).
        private static AudioClip MakeJetFlyClip()
        {
            const int rate=22050,len=(int)(rate*JetDuration);
            var data=new float[len];
            var rng=new System.Random(909);
            double lp1=0,lp2=0,phase=0;
            for(int i=0;i<len;i++)
            {
                double u=i/(double)len,n=rng.NextDouble()*2-1;
                lp1+=(n-lp1)*.045;lp2+=(lp1-lp2)*.035;
                double f=1650-380*u;phase+=2*Math.PI*f/rate;
                double roar=lp2*2.6+(lp1-lp2)*1.1+Math.Sin(phase)*.035;
                double env=Math.Sin(Math.PI*u);
                data[i]=(float)Math.Tanh(roar*env*.9);
            }
            var clip=AudioClip.Create("AirportJetFly",len,1,rate,false);clip.SetData(data,0);return clip;
        }
    }
}
#endif
