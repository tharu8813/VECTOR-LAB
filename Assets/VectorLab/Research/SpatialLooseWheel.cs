using System;
using UnityEngine;

namespace VectorLab.Research
{
    // A wheel that came off: a solid disc that rolls, bounces, curves as it
    // leans, wobbles like a coin and in the end lies down.
    public sealed class SpatialLooseWheel
    {
        // Half the tread. The outline is round like a ring, so it does not stand by itself.
        public const float HalfWidth=.095f,Friction=.75f,Rolling=.035f,Bounce=.48f;
        private const int Parts=4,Rim=3,Most=Rim+8,Rounds=6;
        private readonly float mass,round,across,radius;
        public Vector3 Place,Speed;
        // Directions: axle to the car's right, and one that turns with the axle but not with the spin.
        public Vector3 Axle,Ahead;
        private Vector3 momentum;
        public int Still { get; private set; }
        // Hardest blow of the last step, m/s.
        public float Blow { get; private set; }
        public bool Clear;
        private readonly Vector3[] arms=new Vector3[Most],normals=new Vector3[Most],others=new Vector3[Most],rub=new Vector3[Most];
        private readonly float[] pressed=new float[Most],wanted=new float[Most];
        private int count;private Vector3 lift;
        public SpatialLooseWheel(float mass,float inertia,float radius,Vector3 place,Vector3 speed,Vector3 axle,Vector3 ahead,float spin,Vector3 turning)
        {
            this.mass=mass;this.radius=radius;round=inertia;across=inertia*.5f+mass*HalfWidth*HalfWidth/3;
            Place=place;Speed=speed;Axle=axle.normalized;Ahead=(ahead-Axle*Vector3.Dot(ahead,Axle)).normalized;
            Turning=turning-Axle*Vector3.Dot(turning,Axle)+Axle*spin;
        }
        public Vector3 Turning
        {
            get=>Give(momentum);
            set{float along=Vector3.Dot(value,Axle);momentum=(value-Axle*along)*across+Axle*(along*round);}
        }
        public float Spin=>Vector3.Dot(momentum,Axle)/round;
        public SpatialWheelPose Pose=>SpatialWheelPose.FromGeometry(Ahead,Vector3.Cross(Ahead,Axle));
        private Vector3 Give(Vector3 l)=>l/across+Axle*(Vector3.Dot(Axle,l)*(1/round-1/across));
        public float Reach(Vector3 normal)
        {float a=Vector3.Dot(Axle,normal);return(radius-HalfWidth)*(float)Math.Sqrt(Math.Max(0,1-a*a))+HalfWidth;}
        public void Push(Vector3 impulse,Vector3 shift){Speed+=impulse/mass;Place+=shift;if(impulse.sqrMagnitude>1e-6f||shift.sqrMagnitude>1e-10f)Still=0;}
        public void Wake()=>Still=0;
        // ground: the surface under a place. hitBoxes: adds what stands near, see Box.
        public void Step(float dt,Func<Vector3,(Vector3 point,Vector3 normal)> ground,Action<SpatialLooseWheel> hitBoxes)
        {
            Blow=0;if(Still>=60)return;
            float h=dt/Parts;bool touched=false;
            for(int s=0;s<Parts;s++)
            {
                Speed+=new Vector3(0,-9.81f*h,0);Speed*=1-.012f*h;
                var turning=Turning;float angle=turning.magnitude*h;
                // The axle swings about what turns it; the momentum itself stays.
                var next=(Axle+Vector3.Cross(turning,Axle)*h+Vector3.Cross(turning,Vector3.Cross(turning,Axle))*(.5f*h*h)).normalized;
                Axle=next;Ahead=(Ahead-Axle*Vector3.Dot(Ahead,Axle)).normalized;
                Place+=Speed*h;count=0;lift=Vector3.zero;
                {
                    var (_,n)=ground(Place);
                    var down=Axle*Vector3.Dot(Axle,n)-n;if(down.sqrMagnitude<1e-6f)down=Ahead;down=down.normalized;var along=Vector3.Cross(Axle,down);
                    for(int k=0;k<Rim;k++)
                    {
                        var arm=(k==0?down:down*-.5f+along*(k==1?.866f:-.866f))*(radius-HalfWidth)-n*HalfWidth;
                        var (point,normal)=ground(Place+arm);Touch(arm,normal,Vector3.Dot(point-Place-arm,normal),Vector3.zero);
                    }
                }
                hitBoxes?.Invoke(this);
                touched|=count>0;Solve(h);Place+=lift;
            }
            if(!(Place.sqrMagnitude<1e12f)||!(momentum.sqrMagnitude<1e12f))throw new InvalidOperationException("Nonfinite loose wheel");
            Still=touched&&Speed.sqrMagnitude<.004f&&Turning.sqrMagnitude<.05f&&Math.Abs(Axle.y)>.8f?Still+1:0;
            if(Still>=60){Speed=Vector3.zero;momentum=Vector3.zero;}
        }
        private void Touch(Vector3 arm,Vector3 normal,float deep,Vector3 other)
        {
            if(deep<=0||count>=Most)return;
            arms[count]=arm;normals[count]=normal;others[count]=other;pressed[count]=0;rub[count]=Vector3.zero;
            float into=-Vector3.Dot(Speed+Vector3.Cross(Turning,arm)-other,normal);
            wanted[count]=into>.5f?into*Bounce:0;Blow=Math.Max(Blow,into);count++;
            // Out of what it sank into, gently.
            var more=normal*(Math.Max(0,deep-.003f)*.3f);float have=Vector3.Dot(lift,normal);if(more.magnitude>have)lift+=more-normal*Math.Max(0,have);
        }
        // A box with the given middle, half sizes along three unit directions, and speed.
        public void Box(Vector3 middle,Vector3 half,Vector3 x,Vector3 y,Vector3 z,Vector3 speed)
        {
            var d=Place-middle;float a=Vector3.Dot(d,x),b=Vector3.Dot(d,y),c=Vector3.Dot(d,z);
            float outX=Math.Abs(a)-half.x,outY=Math.Abs(b)-half.y,outZ=Math.Abs(c)-half.z;
            if(outX>radius||outY>radius||outZ>radius)return;
            var normal=x*(Math.Max(0,outX)*Math.Sign(a))+y*(Math.Max(0,outY)*Math.Sign(b))+z*(Math.Max(0,outZ)*Math.Sign(c));float far=normal.magnitude;
            if(far>1e-5f)normal/=far;
            else if(outX>=outY&&outX>=outZ){normal=x*(a<0?-1:1);far=outX;}
            else if(outZ>=outY){normal=z*(c<0?-1:1);far=outZ;}
            else{normal=y*(b<0?-1:1);far=outY;}
            var rim=Axle*Vector3.Dot(Axle,normal)-normal;rim=rim.sqrMagnitude>1e-4f?rim.normalized*(radius-HalfWidth):Vector3.zero;
            Touch(rim-normal*HalfWidth,normal,Reach(normal)-far,speed);
        }
        private void Solve(float h)
        {
            if(count==0)return;
            for(int round=0;round<Rounds;round++)for(int i=0;i<count;i++)
            {
                Vector3 r=arms[i],n=normals[i];var v=Speed+Vector3.Cross(Turning,r)-others[i];
                float want=(wanted[i]-Vector3.Dot(v,n))/Stiff(r,n),before=pressed[i];pressed[i]=Math.Max(0,before+want);Kick(r,n*(pressed[i]-before));
                v=Speed+Vector3.Cross(Turning,r)-others[i];v-=n*Vector3.Dot(v,n);float slide=v.magnitude;if(slide<1e-5f)continue;
                var way=v/slide;var held=rub[i];var now=held-way*(slide/Stiff(r,way));float most=Friction*pressed[i],have=now.magnitude;if(have>most)now*=most/have;
                rub[i]=now;Kick(r,now-held);
            }
            float load=0;for(int i=0;i<count;i++)load+=pressed[i];
            // Rubber gives and takes back a little less: it slows the roll and calms the wobble.
            float spin=Spin,slow=Math.Min(Math.Abs(spin)*this.round,Rolling*radius*load);momentum-=Axle*(Math.Sign(spin)*slow);
            var rest=momentum-Axle*Vector3.Dot(momentum,Axle);momentum-=rest*Math.Min(1,.9f*h);
        }
        private float Stiff(Vector3 r,Vector3 n){var c=Vector3.Cross(r,n);return 1/mass+Vector3.Dot(c,Give(c));}
        private void Kick(Vector3 r,Vector3 j){Speed+=j/mass;momentum+=Vector3.Cross(r,j);}
    }
}
