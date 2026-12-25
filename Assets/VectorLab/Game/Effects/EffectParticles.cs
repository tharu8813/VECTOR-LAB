using System;
using UnityEngine;

namespace VectorLab.Game
{
    // Smoke, dust, sparks and glass crumbs: three fixed rings that reuse their
    // oldest entry. They fall and bounce on their own and touch no physics.
    public sealed class EffectParticles
    {
        public enum Kind { Smoke, Spray, Dust, Spark, Glass, Fume, Flame }
        public const int Puffs=704,Sparks=384,Crumbs=384,Capacity=Puffs+Sparks+Crumbs;
        public struct Particle
        {
            public Vector3 Position,Velocity;
            public float Age,Life,Size,Growth,Strength,Turn,Floor,Shade;
            public Kind Kind;
            public bool Alive=>Age<Life;
        }
        private readonly Particle[] all=new Particle[Capacity];
        private int nextPuff,nextSpark,nextCrumb;
        private uint state;
        public Particle this[int i]=>all[i];
        public int Live { get; private set; }
        public long Emitted { get; private set; }
        public EffectParticles(){Clear();}
        public void Clear(){Array.Clear(all,0,all.Length);nextPuff=nextSpark=nextCrumb=Live=0;Emitted=0;state=20261224;}
        public float Next(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/16777216f;}
        public Vector3 Scatter()=>new Vector3(2*Next()-1,2*Next()-1,2*Next()-1);
        public void Emit(Kind kind,Vector3 position,Vector3 velocity,float life,float size,float growth,float strength,float floor,float shade=0)
        {
            int slot;
            if(kind==Kind.Spark){slot=Puffs+nextSpark;nextSpark=(nextSpark+1)%Sparks;}
            else if(kind==Kind.Glass){slot=Puffs+Sparks+nextCrumb;nextCrumb=(nextCrumb+1)%Crumbs;}
            else{slot=nextPuff;nextPuff=(nextPuff+1)%Puffs;}
            if(!all[slot].Alive)Live++;
            all[slot]=new Particle{Kind=kind,Position=position,Velocity=velocity,Life=life,Size=size,Growth=growth,Strength=strength,Floor=floor,Shade=shade,Turn=Next()*6.2831853f};
            Emitted++;
        }
        public void Step(float dt)
        {
            if(Live==0)return;
            for(int i=0;i<all.Length;i++)
            {
                ref var p=ref all[i];if(!p.Alive)continue;
                p.Age+=dt;if(!p.Alive){Live--;continue;}
                if(p.Kind>=Kind.Fume)
                {
                    // Hot gas climbs and is carried off by the air; flames are gone before that.
                    bool flame=p.Kind==Kind.Flame;p.Velocity*=1-(flame?2.4f:.75f)*dt;p.Velocity.y+=(flame?5.5f:1.05f*(1-p.Age/p.Life))*dt;
                    if(!flame)p.Velocity+=new Vector3(.32f,0,.18f)*dt;
                    p.Size+=p.Growth*dt;p.Position+=p.Velocity*dt;continue;
                }
                if(p.Kind<=Kind.Dust)
                {
                    p.Velocity*=1-1.8f*dt;p.Velocity.y+=(p.Kind==Kind.Smoke?.35f:p.Kind==Kind.Spray?-.9f:-.25f)*dt;p.Size+=p.Growth*dt;
                    p.Position+=p.Velocity*dt;continue;
                }
                p.Velocity.y-=9.81f*dt;p.Position+=p.Velocity*dt;
                if(p.Position.y>=p.Floor)continue;
                p.Position.y=p.Floor;float keep=p.Kind==Kind.Spark?.45f:.25f;
                p.Velocity=new Vector3(p.Velocity.x*.6f,Math.Abs(p.Velocity.y)*keep,p.Velocity.z*.6f);
                if(p.Velocity.y<.3f)p.Velocity.y=0;
            }
        }
    }
}
