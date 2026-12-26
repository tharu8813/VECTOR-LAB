using System;
using UnityEngine;

namespace VectorLab.Game.Menu
{
    // How the head of the driver, or a camera behind the car, is thrown about by the
    // drive: leaning in bends and under brakes, the grain of the road, the air at speed,
    // and blows, which push the way they came from. Stepped with the physics, read in between.
    public sealed class CameraShake
    {
        // Metres to the right, up and ahead; degrees of pitch (down), yaw (right) and roll (left).
        public struct Pose
        {
            public Vector3 Shift,Turn;
            public static Pose Blend(Pose a,Pose b,float t)=>new Pose{Shift=a.Shift+(b.Shift-a.Shift)*t,Turn=a.Turn+(b.Turn-a.Turn)*t};
        }
        // Farthest the head goes, m. Harder blows than this only make it tremble.
        public const float Reach=.075f;
        private const float Side=11,Upward=15,Damping=.55f,Give=.36f,Bounce=.42f;
        // The tremble of a blow: hard and quick at first, a slow swing at its end.
        private const float Quick=11.5f,Slow=3.2f;
        private Vector3 last,felt,head,moving,blow;
        private bool ready;
        private float time,buzz,rough;
        private Pose before,now;
        // What comes up through the wheels into a camera fixed to the car: more with speed and on bad ground.
        private Pose wheelsBefore,wheels;
        // The head of the driver on its neck: thrown down and forward by a crash, against the head rest by a blow from behind,
        // to the side by one from there; then it comes up again. Degrees down and to the right.
        public const float Down=38,Back=13,Aside=24;
        private const float Neck=5.2f,Stiff=.78f,Throw=42,Belted=14;
        private float nod,nodding,tip,tipping,nodBefore,tipBefore;
        public float Nod=>nod;
        private float ground;
        // Share of a hard crash still in the bones, 0 to 1.
        public float Jolt { get; private set; }
        public void Reset(){ready=false;last=felt=head=moving=blow=Vector3.zero;Jolt=buzz=rough=ground=nod=nodding=tip=tipping=nodBefore=tipBefore=0;before=now=wheelsBefore=wheels=default;}
        // A smooth line through random points: never the same twice, where sums of waves
        // repeat and are felt as a machine. From -1 to 1.
        public static float Noise(float at,int line)
        {
            float whole=(float)Math.Floor(at),t=at-whole;int i=(int)whole;t=t*t*t*(t*(t*6-15)+10);
            float Point(int n){unchecked{uint h=(uint)(n*374761393+line*668265263);h=(h^h>>13)*1274126177u;h^=h>>16;return h/(float)uint.MaxValue*2-1;}}
            float a=Point(i),b=Point(i+1);return a+(b-a)*t;
        }
        // Velocity of the cabin and the way it looks, both in the world.
        public void Step(Vector3 velocity,Vector3 forward,float h)
        {
            before=now;wheelsBefore=wheels;nodBefore=nod;tipBefore=tip;if(!(h>0)||float.IsNaN(velocity.sqrMagnitude))return;
            if(!ready){ready=true;last=velocity;}
            var a=(velocity-last)*(1/h);last=velocity;
            // Set down somewhere else rather than struck.
            if(a.magnitude*h>12)a=Vector3.zero;
            forward.y=0;forward=forward.sqrMagnitude>1e-6f?forward.normalized:Vector3.forward;var right=new Vector3(forward.z,0,-forward.x);
            var own=new Vector3(Vector3.Dot(a,right),a.y,Vector3.Dot(a,forward));felt+=(own-felt)*(1-(float)Math.Exp(-h*38));
            float g=felt.magnitude,hit=Math.Min(1,Math.Max(0,g-22)/110);
            // Where the blow drove the head; it lasts a little longer than the blow.
            if(hit>Jolt)blow=felt*(-hit/Math.Max(1e-3f,g));
            Jolt=Math.Max(Jolt*(float)Math.Exp(-h*2.6f),hit);blow=blow*(float)Math.Exp(-h*7);
            // A soft limit: a head in a belt and against its rest.
            var push=felt*(1/(1+g/45));
            Vector3 pull=new Vector3(-push.x*Give-head.x*Side*Side-2*Damping*Side*moving.x,-push.y*Bounce-head.y*Upward*Upward-2*Damping*Upward*moving.y,-push.z*Give-head.z*Side*Side-2*Damping*Side*moving.z);
            moving+=pull*h;head+=moving*h;float far=head.magnitude;if(far>Reach){head=head*(Reach/far);moving=moving*.5f;}
            // Only what is harder than any brake or bend moves the neck.
            float Over(float x)=>x>Belted?x-Belted:x<-Belted?x+Belted:0;
            nodding+=(-Over(felt.z)*Throw-Neck*Neck*nod-2*Stiff*Neck*nodding)*h;nod+=nodding*h;
            tipping+=(-Over(felt.x)*Throw*.7f-Neck*Neck*tip-2*Stiff*Neck*tipping)*h;tip+=tipping*h;
            // Chin on the chest, or the head rest.
            if(nod>Down){nod=Down;nodding=Math.Min(0,nodding);}else if(nod<-Back){nod=-Back;nodding=Math.Max(0,nodding);}
            if(Math.Abs(tip)>Aside){tip=Math.Sign(tip)*Aside;tipping=0;}
            float speed=velocity.magnitude;time+=h;if(time>4096)time-=4096;
            // The road through the wheels, as rough as the car is really shaken: at once on bad ground, dying away after it.
            float bumps=Math.Min(1.3f,Math.Max(0,Math.Abs(own.y)-.35f)*.045f);rough+=(bumps-rough)*(1-(float)Math.Exp(-h*(bumps>rough?16:2.4f)));
            float target=.07f*Math.Min(1,speed/6)+.62f*(float)Math.Pow(Math.Min(1.3f,speed/45),1.7)+rough;buzz+=(target-buzz)*(1-(float)Math.Exp(-h*8));
            // Air against a fast car: slow and wide, from about 80 km/h.
            float air=Math.Max(0,Math.Min(1,(speed-22)/30));air*=air;
            float N(float hz,int k)=>Noise(hz*time+k*37.3f,k)*.68f+Noise(hz*2.3f*time+k*11.9f,k+40)*.32f;
            float j=Jolt*Jolt,sharp=Math.Max(0,Math.Min(1,(Jolt-.25f)/.5f));float T(int k)=>N(Quick,k)*sharp+N(Slow,k+20)*(1-sharp);
            float rolling=.30f*Math.Min(1,speed/7)+.80f*Math.Min(1,speed/45)+rough*1.6f;ground+=(rolling-ground)*(1-(float)Math.Exp(-h*7));
            // Uneven stretches come and go; the same tremble all the time would feel like a motor.
            float w=ground*(.75f+.45f*Noise(1.1f*time,60));
            wheels=new Pose
            {
                Shift=new Vector3(N(9,61)*.0045f,N(13,62)*.0085f,0)*w,
                Turn=new Vector3(N(14,63)*.17f,N(8,64)*.075f,N(10,65)*.15f)*w
            };
            now=new Pose
            {
                Shift=head+new Vector3(N(9.5f,1)*.0008f,N(12.5f,2)*.0016f,0)*buzz+new Vector3(N(.9f,3)*.0011f,N(1.3f,4)*.0008f,0)*air+blow*.018f+new Vector3(T(5),T(6),T(7))*(.021f*j),
                Turn=new Vector3(head.z*32+head.y*14+N(10.5f,8)*.055f*buzz+blow.z*1.5f-blow.y*.8f+T(9)*1.7f*j,head.x*9+N(7.5f,10)*.03f*buzz+N(.7f,11)*.05f*air+blow.x*1.1f+T(12)*1.2f*j,-head.x*34+N(6.5f,13)*.035f*buzz+N(.8f,14)*.07f*air-blow.x*2.1f+T(15)*2.1f*j)
            };
        }
        // Share runs from the tick before to the last one; strength is the player's choice, 0 for a still camera.
        public Pose At(float share,float strength)
        {var p=Pose.Blend(before,now,Math.Max(0,Math.Min(1,share)));p.Shift=p.Shift*strength;p.Turn=(p.Turn+Wheels(share).Turn*.4f)*strength;var neck=Head(Math.Max(0,Math.Min(1,share)),strength);p.Shift+=neck.Shift;p.Turn+=neck.Turn;return p;}
        // The eyes sit in front of and above the joint, so they go down and ahead with the nod.
        private Pose Head(float share,float strength)
        {
            double rad=Math.PI/180;float down=(nodBefore+(nod-nodBefore)*share)*strength,side=(tipBefore+(tip-tipBefore)*share)*strength;
            float n=(float)(Math.Sin(down*rad)),c=(float)(1-Math.Cos(down*rad)),s=(float)Math.Sin(side*rad);
            return new Pose{Shift=new Vector3(.16f*s,-.16f*c-.07f*Math.Max(0,n),.17f*n),Turn=new Vector3(down,side*.25f,-side*.8f)};
        }
        private Pose Wheels(float share)=>Pose.Blend(wheelsBefore,wheels,Math.Max(0,Math.Min(1,share)));
        // For a camera behind the car: several metres away the car has to move further in the picture to be seen shaking.
        public Pose Behind(float share,float strength){var p=Pose.Blend(before,now,Math.Max(0,Math.Min(1,share)));var w=Wheels(share);p.Shift=(p.Shift*3.5f+w.Shift)*strength;p.Turn=(p.Turn*.85f+w.Turn)*strength;return p;}
    }
}
