using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Game;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    public static class EngineHarmChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Engine harm: "+message);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private readonly struct End{public readonly float Level,Smoke,Fire;public readonly bool Stopped,Again;public readonly int Fumes,Flames;public readonly string Text;
            public End(float level,float smoke,float fire,bool stopped,int fumes,int flames,bool again,string text){Level=level;Smoke=smoke;Fire=fire;Stopped=stopped;Fumes=fumes;Flames=flames;Again=again;Text=text;}}
        private static End Crash(float speed)
        {
            var s=BodyWobbleChecks.Fresh(speed,false);s.Harm=new EngineHarm();BodyWobbleChecks.Touch(s,speed);
            var e=new DrivingEffects(s,null,CarModel.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/Cars/Resources/Gourami.bytes")));int fumes=0,flames=0;
            for(int t=0;t<120*8;t++)
            {
                s.Step(new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f));e.Step();
                if(t%40==39){int f=0,b=0;for(int i=0;i<EffectParticles.Capacity;i++){var p=e.Particles[i];if(!p.Alive)continue;if(p.Kind==EffectParticles.Kind.Fume)f++;else if(p.Kind==EffectParticles.Kind.Flame)b++;}fumes=Math.Max(fumes,f);flames=Math.Max(flames,b);}
            }
            var h=s.Harm;var text=F($"{speed*3.6:F0} km/h level {h.Level:F2} steam {h.Steam:F2} smoke {h.Smoke:F2} fire {h.Fire:F2}{(h.Stopped?" stopped":"")} puffs {fumes} flames {flames}");
            float level=h.Level,smoke=h.Smoke,fire=h.Fire;bool stopped=h.Stopped;s.Reset();return new End(level,smoke,fire,stopped,fumes,flames,h.Level==0&&!h.Burning&&!h.Stopped,text);
        }
        public static void Run()
        {
            // A leaking radiator cooks the engine only while it runs, and only after a while.
            var a=new EngineHarm();a.Step(.04,.04,true,1,1f/120);float first=a.Level;Require(first>.15f&&first<.4f&&a.Steam>0&&a.Smoke==0,"A light hit only steams "+first);
            for(int t=0;t<120*60;t++)a.Step(.04,.04,false,0,1f/120);Require(a.Level==first,"A stopped engine cools");
            int seconds=0;while(!a.Burning&&seconds<600){for(int t=0;t<120;t++)a.Step(.04,.04,true,.7,1f/120);seconds++;}
            Require(seconds>40&&seconds<400&&a.Power<1,"Driven on it burns after "+seconds);
            for(int t=0;t<120*140;t++)a.Step(.04,.04,true,.7,1f/120);Require(a.Stopped&&a.Fire==0,"The fire burns out "+a.Fire);
            for(int i=0;i<120*30;i++)a.Step(.04,.04,true,.7,1f/120);Require(a.Fire==0,"And does not start again");
            var speeds=new[]{4f,8.33f,13.9f,30f};var r=new End[speeds.Length];System.Threading.Tasks.Parallel.For(0,r.Length,i=>r[i]=Crash(speeds[i]));
            string text=F($"cooks in {seconds} s");foreach(var x in r)text+=" | "+x.Text;
            foreach(var x in r)Require(x.Again,"A new start repairs it: "+text);
            Require(r[0].Level<.12f&&r[0].Fumes==0,"A bump does nothing: "+text);
            Require(r[1].Fire==0&&r[2].Level>r[1].Level&&r[2].Fire==0&&r[2].Fumes>0,"Town speed smokes but does not burn: "+text);
            Require(r[3].Fire>.2f&&r[3].Flames>10&&r[3].Stopped,"The worst crash burns: "+text);
            Debug.Log("VECTOR LAB ENGINE HARM PASS | "+text);
        }
    }
}
