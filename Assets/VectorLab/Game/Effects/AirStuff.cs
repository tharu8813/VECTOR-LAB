using System;
using UnityEngine;

namespace VectorLab.Game
{
    // What drifts in the air near the eye: leaves that let go of the trees or are whirled up behind a car, and the specks one
    // sees against the light. Few, and only to be looked at.
    public sealed class AirStuff
    {
        public const int Leaves=72,Specks=88,Count=Leaves+Specks;
        public struct Thing{public Vector3 Position,Velocity;public float Age,Life,Size,Turn,Tone;public bool Alive=>Age<Life;}
        private readonly Thing[] all=new Thing[Count];
        private int nextLeaf,nextSpeck;private float leafDue,wakeDue,speckDue,time;private uint state=20261227;
        public Thing this[int i]=>all[i];
        public static bool Leaf(int i)=>i<Leaves;
        public int Live{get{int n=0;foreach(var t in all)if(t.Alive)n++;return n;}}
        private float Next(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/16777216f;}
        private float Side()=>2*Next()-1;
        public void Clear(){Array.Clear(all,0,all.Length);leafDue=wakeDue=speckDue=0;}
        // Trees and sun: 0..1, how many leaves fall here and how much one sees in the light. Wind in m/s.
        public void Step(float dt,Vector3 eye,Vector3 ahead,Vector3 car,Vector3 speed,Vector3 wind,float trees,float sun,Func<Vector3,float> ground)
        {
            if(!(dt>0))return;dt=Math.Min(dt,.1f);time+=dt;float pace=speed.magnitude;
            leafDue=Math.Min(3,leafDue+(.9f+.5f*wind.magnitude+pace*.10f)*trees*dt);
            for(;leafDue>=1;leafDue--)
            {
                // Out in front, so that one drives through them.
                float far=4+(16+pace*1.1f)*Next();var at=eye+ahead*far+new Vector3(9*Side(),0,9*Side());at.y=ground(at)+2.2f+3.6f*Next();Put(true,at,wind*.6f+new Vector3(.4f*Side(),-.5f,.4f*Side()),5+4*Next());
            }
            // The air behind a car lifts what lies on the road.
            wakeDue=Math.Min(3,wakeDue+Math.Max(0,pace-6)*.16f*trees*dt);
            for(;wakeDue>=1;wakeDue--)
            {
                var way=speed/Math.Max(pace,.1f);var at=car-way*(2+2*Next())+new Vector3(way.z,0,-way.x)*(1.3f*Side());at.y=ground(at)+.06f;Put(true,at,speed*(.25f+.25f*Next())+new Vector3(1.4f*Side(),1.3f+2.2f*Next(),1.4f*Side()),2.2f+2*Next());
            }
            speckDue=Math.Min(4,speckDue+11*sun*Math.Max(0,1-pace/14)*dt);
            for(;speckDue>=1;speckDue--)
            {var at=eye+ahead*(1.2f+6*Next())+new Vector3(3.5f*Side(),1.6f*Side(),3.5f*Side());at.y=Math.Max(at.y,ground(at)+.2f);Put(false,at,wind*.25f+new Vector3(.12f*Side(),.05f*Side(),.12f*Side()),3+4*Next());}
            for(int i=0;i<Count;i++)
            {
                ref var t=ref all[i];if(!t.Alive)continue;t.Age+=dt;if(!t.Alive)continue;
                if(!Leaf(i))
                {t.Velocity+=new Vector3((float)Math.Sin(time*1.7f+t.Turn*9),.6f*(float)Math.Sin(time*2.3f+t.Turn*5),(float)Math.Cos(time*1.3f+t.Turn*7))*(.10f*dt);t.Position+=t.Velocity*dt;continue;}
                float floor=ground(t.Position)+.015f;
                if(t.Position.y<=floor&&t.Velocity.y<=0){t.Position.y=floor;t.Velocity*=Math.Max(0,1-7*dt);continue;}
                // Swings from side to side as it sinks, and is taken along by the air.
                t.Velocity+=((wind*.7f-t.Velocity)*1.5f+new Vector3(1.7f*(float)Math.Sin(t.Age*3.1f+t.Turn),0,1.7f*(float)Math.Cos(t.Age*2.6f+t.Turn*2)))*dt;t.Velocity.y=Math.Max(-1.1f,t.Velocity.y-2.4f*dt);
                t.Turn+=dt*(2.2f+t.Tone*2.5f);t.Position+=t.Velocity*dt;
            }
        }
        private void Put(bool leaf,Vector3 at,Vector3 velocity,float life)
        {
            int slot=leaf?nextLeaf:Leaves+nextSpeck;if(leaf)nextLeaf=(nextLeaf+1)%Leaves;else nextSpeck=(nextSpeck+1)%Specks;
            all[slot]=new Thing{Position=at,Velocity=velocity,Life=life,Size=leaf?.026f+.022f*Next():.0022f+.0026f*Next(),Turn=Next()*6.28f,Tone=Next()};
        }
    }
}
