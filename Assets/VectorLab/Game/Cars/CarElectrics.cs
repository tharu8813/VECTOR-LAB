using System;
using UnityEngine;

namespace VectorLab.Research
{
    // What a crash does to the lamps, the wipers, the horn and the battery. Each part sits
    // somewhere in the body: pushed in a little its contact is loose and it flickers, pushed
    // in more it is dead until the car is repaired. Independent of Unity; looks at the body
    // and never pushes it.
    public sealed class CarElectrics
    {
        public enum Part { HeadLeft, HeadRight, FrontLeft, FrontRight, TailLeft, TailRight, RearLeft, RearRight, Wipers, Horn, Battery }
        public const int Parts=11;
        // How far the body around a part was pushed in, in metres, that loosens it and that kills
        // it. The motor of the wipers, the horn and the battery sit deeper and hold out longer.
        public const float Loose=.22f,Dead=.32f,Deeper=1.2f;
        // The front lamps and the horn feel the blow itself; the tail whips in any crash, so there and deep inside only what stays bent counts.
        private static float Blow(int i)=>i>=(int)Part.Horn&&i!=(int)Part.Battery||i<4?1:0;
        private static float Stays(int i)=>i==(int)Part.Wipers?3.2f:i==(int)Part.Battery?2.5f:i>=4&&i<8?2.6f:1.2f;
        // A car on fire loses its wires after some seconds.
        public const double WiresBurn=14;
        // Seconds a dying lamp still flickers.
        public const double Dying=.7;
        public readonly RefinedFrontChassis Model;
        private static readonly Vector3[] Places=
        {
            new Vector3(-.62f,.3f,2.25f),new Vector3(.62f,.3f,2.25f),new Vector3(-.78f,.3f,2.05f),new Vector3(.78f,.3f,2.05f),
            new Vector3(-.65f,.4f,-2.25f),new Vector3(.65f,.4f,-2.25f),new Vector3(-.8f,.4f,-2.1f),new Vector3(.8f,.4f,-2.1f),
            new Vector3(-.2f,.5f,1.15f),new Vector3(.2f,.05f,2.2f),new Vector3(-.45f,.3f,1.6f)
        };
        // Stiff places round the cabin: how far a part has come from them tells its dent.
        private static readonly Vector3[] Firm={new Vector3(-.6f,.1f,.6f),new Vector3(.6f,.1f,.6f),new Vector3(-.6f,.1f,-.7f),new Vector3(.6f,.1f,-.7f)};
        private readonly int[] node=new int[Parts],firm=new int[4];
        private readonly float[,] rest=new float[Parts,4];
        private readonly float[] stay=new float[Parts],peak=new float[Parts],dent=new float[Parts],calm=new float[Parts];
        private readonly double[] dying=new double[Parts];
        private readonly bool[] dead=new bool[Parts];
        private double time,burning;
        private float shaken;
        // A bit for each part that has died since the last look.
        private int news;
        public CarElectrics(RefinedFrontChassis model)
        {
            Model=model??throw new ArgumentNullException(nameof(model));
            var center=(model.Node(14).Position+model.Node(15).Position)*.5f;
            int Near(Vector3 at)
            {
                int pick=0;float best=float.MaxValue;
                for(int i=0;i<model.NodeCount;i++){float far=(model.Node(i).Position-center-at).sqrMagnitude;if(far<best){best=far;pick=i;}}
                return pick;
            }
            for(int k=0;k<4;k++)firm[k]=Near(Firm[k]);
            for(int i=0;i<Parts;i++)
            {
                node[i]=Near(Places[i]);
                for(int k=0;k<4;k++)rest[i,k]=(model.Node(node[i]).Position-model.Node(firm[k]).Position).magnitude;
            }
        }
        public static float Limit(Part part,float limit)=>part>=Part.Wipers?limit*Deeper:limit;
        public bool Broken(Part part)=>dead[(int)part];
        public bool Shaky(Part part)=>!dead[(int)part]&&dent[(int)part]>Limit(part,Loose);
        public float Dent(Part part)=>dent[(int)part];
        public float Peak(Part part)=>peak[(int)part];
        public float Stays(Part part)=>stay[(int)part];
        public bool Current=>!dead[(int)Part.Battery];
        public int Failures{get{int n=0;foreach(bool x in dead)if(x)n++;return n;}}
        // What has failed since the last call, a bit for each part.
        public int Take(){int n=news;news=0;return n;}
        private void Kill(int i){if(dead[i])return;dead[i]=true;news|=1<<i;}
        // For pictures and checks.
        public void Break(Part part){dying[(int)part]=0;Kill((int)part);}
        // position: of the nodes now. jolt: how hard the car is being shaken, m/s². fire: the engine burns.
        public void Step(double dt,Func<int,Vector3> position,float jolt,bool fire)
        {
            if(!(dt>0)||dt>1)return;
            time+=dt;shaken=Math.Max(shaken*(float)Math.Exp(-dt*3),Math.Min(1,Math.Max(0,jolt-4)/25));
            burning=fire?burning+dt:burning;
            float blend=(float)(1-Math.Exp(-dt/.5));
            for(int i=0;i<Parts;i++)
            {
                if(dead[i])continue;
                float sum=0;var at=position(node[i]);
                // Against its own end of the cabin: a blow at the other end is none here.
                int first=i>=(int)Part.TailLeft&&i<=(int)Part.RearRight?2:0;for(int k=first;k<first+2;k++){float d=(at-position(firm[k])).magnitude-rest[i,k];sum+=d*d;}
                float now=(float)Math.Sqrt(sum*.5);if(!(now<10))now=10;
                // Sheet that only swings and springs back is no dent.
                peak[i]=Math.Max(peak[i],now);calm[i]+=(now-calm[i])*blend;stay[i]=Math.Max(stay[i],calm[i]);dent[i]=Math.Max(dent[i],Math.Max(peak[i]*Blow(i),calm[i]*Stays(i)));
                bool burnt=burning>WiresBurn*(.6+.8*Chance(i,77));
                if(dying[i]>0){if((dying[i]-=dt)<=0)Kill(i);}
                else if(burnt||dent[i]>Limit((Part)i,Dead))dying[i]=Dying*(.3+Chance(i,5));
            }
        }
        private static double Chance(int a,int b){uint h=(uint)(a*374761393+b*668265263);h=(h^h>>13)*1274126177;return ((h^h>>16)&0xffff)/65536.0;}
        // 1 good contact, 0 none; changes from moment to moment for a loose one.
        public float Contact(Part part)
        {
            int i=(int)part;if(dead[i]||!Current)return 0;
            bool last=dying[i]>0;if(!last&&!Shaky(part))return 1;
            float worn=last?1:Math.Min(1,(dent[i]-Limit(part,Loose))/(Limit(part,Dead)-Limit(part,Loose)));
            // Good and bad spells of a second or two; a bump always makes it worse.
            if(!last&&shaken<.15f&&Chance(i,(int)(time*.7))>.2+.6*worn)return 1;
            double chance=Chance(i+31,(int)(time*17));
            return chance<.25+.35*worn+.3*shaken?chance<.12?.35f:0:1;
        }
        // Lamps get dimmer while the battery dies.
        public float Lamp(Part part)=>Contact(part)*(dying[(int)Part.Battery]>0?.45f:1);
        // One dead bulb makes the relay of that side run twice as fast.
        public bool Hurried(bool left)=>left?dead[(int)Part.FrontLeft]!=dead[(int)Part.RearLeft]:dead[(int)Part.FrontRight]!=dead[(int)Part.RearRight];
        // How fast the motor of the wipers still turns, 0 to 1.
        public float WiperSpeed=>dead[(int)Part.Wipers]||!Current?0:!Shaky(Part.Wipers)?1:.45f*Contact(Part.Wipers);
        public bool HornSounds=>Contact(Part.Horn)>.5f;
    }
}
