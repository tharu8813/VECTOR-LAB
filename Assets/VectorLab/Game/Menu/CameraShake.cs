using System;
using UnityEngine;

namespace VectorLab.Game.Menu
{
    // How the head of the driver, or a camera behind the car, is thrown about by the
    // drive: leaning in bends and under brakes, trembling with speed, jolted by blows.
    // Stepped with the physics, read in between.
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
        private Vector3 last,felt,head,moving;
        private bool ready;
        private float time,buzz;
        private Pose before,now;
        // Share of a hard crash still in the bones, 0 to 1.
        public float Jolt { get; private set; }
        public void Reset(){ready=false;last=felt=head=moving=Vector3.zero;Jolt=buzz=0;before=now=default;}
        // Velocity of the cabin and the way it looks, both in the world.
        public void Step(Vector3 velocity,Vector3 forward,float h)
        {
            before=now;if(!(h>0)||float.IsNaN(velocity.sqrMagnitude))return;
            if(!ready){ready=true;last=velocity;}
            var a=(velocity-last)*(1/h);last=velocity;
            // Set down somewhere else rather than struck.
            if(a.magnitude*h>12)a=Vector3.zero;
            forward.y=0;forward=forward.sqrMagnitude>1e-6f?forward.normalized:Vector3.forward;var right=new Vector3(forward.z,0,-forward.x);
            var own=new Vector3(Vector3.Dot(a,right),a.y,Vector3.Dot(a,forward));felt+=(own-felt)*(1-(float)Math.Exp(-h*38));
            float g=felt.magnitude;Jolt=Math.Max(Jolt*(float)Math.Exp(-h*2.6f),Math.Min(1,Math.Max(0,g-22)/110));
            // A soft limit: a head in a belt and against its rest.
            var push=felt*(1/(1+g/45));
            Vector3 pull=new Vector3(-push.x*Give-head.x*Side*Side-2*Damping*Side*moving.x,-push.y*Bounce-head.y*Upward*Upward-2*Damping*Upward*moving.y,-push.z*Give-head.z*Side*Side-2*Damping*Side*moving.z);
            moving+=pull*h;head+=moving*h;float far=head.magnitude;if(far>Reach){head=head*(Reach/far);moving=moving*.5f;}
            float speed=velocity.magnitude;time+=h;if(time>4096)time-=4096;
            // The road through the wheels: hardly there in town, plain on a fast road, more over rough ground.
            float target=.10f*Math.Min(1,speed/6)+.9f*(float)Math.Pow(Math.Min(1.3f,speed/45),1.6)+Math.Min(1.2f,Math.Abs(felt.y)*.10f);buzz+=(target-buzz)*(1-(float)Math.Exp(-h*5));
            float N(float hz,int k)=>(float)(Math.Sin(2*Math.PI*hz*time+k*1.7)*.55+Math.Sin(2*Math.PI*hz*1.618*time+k*4.1)*.30+Math.Sin(2*Math.PI*hz*2.41*time+k*2.3)*.15);
            float j=Jolt*Jolt;
            now=new Pose
            {
                Shift=head+new Vector3(N(7.3f,1)*.0007f,N(9.1f,2)*.0013f,0)*buzz+new Vector3(N(9.7f,5),N(11.3f,6),N(8.1f,7))*(.022f*j),
                Turn=new Vector3(head.z*32+head.y*14+N(8.3f,3)*.045f*buzz+N(10.1f,8)*1.7f*j,head.x*9+N(6.1f,4)*.025f*buzz+N(8.9f,9)*1.3f*j,-head.x*34+N(5.3f,10)*.03f*buzz+N(7.7f,11)*2.1f*j)
            };
        }
        // Share runs from the tick before to the last one; strength is the player's choice, 0 for a still camera.
        public Pose At(float share,float strength)
        {var p=Pose.Blend(before,now,Math.Max(0,Math.Min(1,share)));p.Shift=p.Shift*strength;p.Turn=p.Turn*strength;return p;}
        // For a camera behind the car: several metres away the car has to move further in the picture to be seen shaking.
        public Pose Behind(float share,float strength){var p=At(share,strength);p.Shift=p.Shift*3.5f;p.Turn=p.Turn*.85f;return p;}
    }
}
