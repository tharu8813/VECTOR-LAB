using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;
using Turn=VectorLab.Research.TownPeople.Turn;
using Bone=VectorLab.Research.TownPeople.Bone;

namespace VectorLab.Research
{
    // The body of somebody who was struck: sixteen parts with their weight, held together by joints that
    // bend as far as real ones, and moved by muscles of limited strength. What the muscles want is in
    // LivingBodyWill.cs. No recording is played: every fall comes out of the blow, the ground and the will.
    // Position based (small steps, one pass each), in metres about a place on the map near the body.
    public sealed partial class LivingBody
    {
        public const int Parts=16;
        public const int Pelvis=0,Belly=1,Chest=2,Head=3,LUpper=4,LFore=5,LHand=6,RUpper=7,RFore=8,RHand=9,LThigh=10,LCalf=11,LFoot=12,RThigh=13,RCalf=14,RFoot=15;
        public static readonly int[] Parent={-1,0,1,2,2,4,5,2,7,8,0,10,11,0,13,14};
        private static readonly Bone[] pivotBone={Bone.Pelvis,Bone.Spine,Bone.Spine2,Bone.Neck,Bone.LeftUpperArm,Bone.LeftForearm,Bone.LeftHand,Bone.RightUpperArm,Bone.RightForearm,Bone.RightHand,Bone.LeftThigh,Bone.LeftCalf,Bone.LeftFoot,Bone.RightThigh,Bone.RightCalf,Bone.RightFoot};
        private static readonly float[] kilograms={10,9,16,5,2.1f,1.3f,.5f,2.1f,1.3f,.5f,8.2f,3.4f,1.1f,8.2f,3.4f,1.1f};
        // Which part carries a bone, for the bones that have one of their own; the others lie between two.
        private static readonly int[] partOf={0,1,-1,2,-1,3,2,4,5,6,2,7,8,9,10,11,12,12,13,14,15,15};
        public const float Gravity=9.81f,Tick=1/120f;
        private const int Slices=6;

        // A solid the body can meet, in the numbers of the map.
        public struct Solid
        {
            public double X,Z;
            public float Low,High,HalfLength,HalfWidth;
            // The way its length runs, radians on the map; how fast it moves and turns.
            public double Heading;
            public TrafficVector Velocity;
            public double Spin;
            // A car: a bonnet, a sloping windscreen and a roof instead of a block.
            public bool Car;
        }
        private struct Near{public Vector3 At,Along,Speed;public float Low,High,Long,Wide,Spin;public bool Car;}
        private struct Ball{public int Part;public Vector3 Off;public float R,Grip;}

        public readonly TownPeople.Person Who;
        private readonly TownPeople all;
        // The body on the map is that much bigger than the figure.
        public readonly float Size;
        private readonly double originX,originZ;
        private readonly Vector3[] middle=new Vector3[Parts],pivot=new Vector3[Parts],socket=new Vector3[Parts],axis=new Vector3[Parts];
        private readonly float[] light=new float[Parts],across=new float[Parts],along=new float[Parts];
        private readonly Vector3[] x=new Vector3[Parts],v=new Vector3[Parts],w=new Vector3[Parts],was=new Vector3[Parts],way=new Vector3[Parts];
        private readonly Turn[] q=new Turn[Parts],qWas=new Turn[Parts];
        private readonly Ball[] balls;
        private readonly float[] floor;
        private readonly bool[] touches;
        private readonly List<Near> solids=new List<Near>();
        private readonly Vector3[] joints=new Vector3[TownPeople.Bones];
        private readonly Vector3 elbowL,elbowR;
        private readonly Turn shoulderL,shoulderR;
        private readonly Turn[] calm=new Turn[Parts];
        private float standing,weight;
        private const float Degree=(float)(Math.PI/180);

        // The body as it is posed at this moment: turns against the parent bones and the place of the pelvis, in the figure's own frame.
        public LivingBody(TownPeople all,TownPeople.Person who,float size,double atX,double y,double atZ,double heading,Turn[] local,Vector3 hip)
        {
            this.all=all;Who=who;Size=size;originX=atX;originZ=atZ;for(int i=0;i<joints.Length;i++)joints[i]=who.Joints[i]*size;
            Vector3 J(Bone b)=>joints[(int)b];
            for(int i=0;i<Parts;i++){pivot[i]=J(pivotBone[i]);weight+=kilograms[i];}
            var handL=(J(Bone.LeftHand)-J(Bone.LeftForearm)).normalized;var handR=(J(Bone.RightHand)-J(Bone.RightForearm)).normalized;
            void Lump(int i,Vector3 from,Vector3 to,float at,float thick)
            {
                float l=(to-from).magnitude,m=kilograms[i];middle[i]=from+(to-from)*at;axis[i]=(to-from).normalized;light[i]=1/m;
                float broad=Math.Max(.0035f,m*(l*l/12+thick*thick/4)),slim=Math.Max(broad*.4f,m*thick*thick/2);across[i]=1/broad;along[i]=1/slim;
            }
            var up=Vector3.up*size;
            Lump(Pelvis,J(Bone.Pelvis)-up*.10f,J(Bone.Spine)+up*.02f,.5f,.16f);Lump(Belly,J(Bone.Spine),J(Bone.Spine2),.5f,.15f);Lump(Chest,J(Bone.Spine2),J(Bone.Neck),.5f,.17f);Lump(Head,J(Bone.Neck),J(Bone.Head)+up*.18f,.62f,.09f);
            for(int s=0;s<2;s++)
            {
                int a=s==0?LUpper:RUpper,t=s==0?LThigh:RThigh;Lump(a,pivot[a],pivot[a+1],.45f,.045f);Lump(a+1,pivot[a+1],pivot[a+2],.45f,.04f);Lump(a+2,pivot[a+2],pivot[a+2]+(s==0?handL:handR)*(.16f*size),.5f,.03f);
                Lump(t,pivot[t],pivot[t+1],.44f,.08f);Lump(t+1,pivot[t+1],pivot[t+2],.43f,.055f);Lump(t+2,pivot[t+2]+new Vector3(0,-.04f,-.06f)*size,J(s==0?Bone.LeftToe:Bone.RightToe)+new Vector3(0,0,.05f)*size,.45f,.04f);
            }
            for(int i=1;i<Parts;i++){socket[i]=pivot[i]-middle[Parent[i]];}

            // Where it can touch something.
            var list=new List<Ball>();void Put(int part,Vector3 at,float r,float grip)=>list.Add(new Ball{Part=part,Off=at-middle[part],R=r*size,Grip=grip});
            foreach(int side in new[]{-1,1})
            {
                int a=side<0?LUpper:RUpper,t=side<0?LThigh:RThigh;var hand=side<0?handL:handR;
                Put(Pelvis,J(Bone.Pelvis)+new Vector3(side*.085f,-.02f,-.01f)*size,.115f,.7f);Put(Chest,J(Bone.Spine2)+new Vector3(side*.10f,.10f,.01f)*size,.115f,.65f);Put(Chest,pivot[a]-new Vector3(side*.02f,.01f,0)*size,.065f,.65f);
                Put(a+1,pivot[a+1],.045f,.6f);Put(a+2,pivot[a+2],.034f,.7f);Put(a+2,pivot[a+2]+hand*(.13f*size),.024f,.9f);
                Put(t,(pivot[t]+pivot[t+1])*.5f,.08f,.65f);Put(t+1,pivot[t+1],.06f,.65f);Put(t+1,(pivot[t+1]+pivot[t+2])*.5f,.052f,.6f);
                float ankle=pivot[t+2].y;var toe=J(side<0?Bone.LeftToe:Bone.RightToe);Put(t+2,new Vector3(pivot[t+2].x,.034f*size,pivot[t+2].z-.05f*size),.034f,.9f);Put(t+2,new Vector3(toe.x,.028f*size,toe.z+.02f*size),.028f,.9f);if(ankle<.03f)standing=0;
            }
            Put(Belly,(J(Bone.Spine)+J(Bone.Spine2))*.5f,.125f,.65f);Put(Head,J(Bone.Head)+new Vector3(0,.085f,.02f)*size,.095f,.6f);
            balls=list.ToArray();floor=new float[balls.Length];touches=new bool[balls.Length];

            // How somebody stands at ease, and which way the elbows bend: the way they do with a telephone.
            var pose=new Turn[TownPeople.Bones];all.Pose(who,0,0,0,0,pose,out var ease);standing=ease.y*size;Gather(pose,calm);var idle=new Turn[Parts];for(int i=1;i<Parts;i++)idle[i]=calm[Parent[i]].Back*calm[i];calm[0]=Turn.None;for(int i=1;i<Parts;i++)calm[i]=idle[i];
            var phone=new Turn[Parts];all.Pose(who,0,0,1,0,pose,out _,TownPeople.Kind.Phone);Gather(pose,phone);bool right=all.Right(who);int fore=right?RFore:LFore;var bend=Vector((phone[Parent[fore]].Back*phone[fore])).normalized;
            elbowR=right?bend:new Vector3(bend.x,-bend.y,-bend.z);elbowL=right?new Vector3(bend.x,-bend.y,-bend.z):bend;
            Turn Open(int part,int side){var hang=calm[part]*axis[part];return FootPose.Between(hang,new Vector3(side*.55f,-.45f,.75f).normalized)*calm[part];}
            shoulderL=Open(LUpper,-1);shoulderR=Open(RUpper,1);

            // Into the place where it is drawn now.
            var face=Turn.About(1,90-heading*180/Math.PI);var now=new Turn[Parts];Gather(local,now,out var bones);for(int i=0;i<Parts;i++)q[i]=Clean(face*now[i]);
            x[0]=new Vector3(0,(float)y,0)+face*(hip*size)+q[0]*(middle[0]-pivot[0]);for(int i=1;i<Parts;i++){int p=Parent[i];x[i]=x[p]+q[p]*socket[i]-q[i]*(pivot[i]-middle[i]);}
            for(int b=0;b<bones.Length;b++)rest[b]=Carried(b).Back*(face*bones[b]);
            Array.Copy(calm,aim,Parts);Begin();Keep();Keep();
        }
        private static Turn Clean(Turn t){float l=1/(float)Math.Sqrt(t.X*t.X+t.Y*t.Y+t.Z*t.Z+t.W*t.W);return new Turn(t.X*l,t.Y*l,t.Z*l,t.W*l);}
        // The turns of the bones in the frame of the whole figure, and of the parts among them.
        private static void Gather(Turn[] local,Turn[] parts){Gather(local,parts,out _);}
        private static void Gather(Turn[] local,Turn[] parts,out Turn[] bones)
        {
            bones=new Turn[TownPeople.Bones];for(int b=0;b<bones.Length;b++){int up=TownPeople.Parent[b];bones[b]=up<0?local[b]:bones[up]*local[b];}
            for(int i=0;i<Parts;i++)parts[i]=bones[(int)(i==Head?Bone.Head:pivotBone[i])];
        }
        // A turn as its axis times its angle, the short way.
        private static Vector3 Vector(Turn t)
        {
            var a=new Vector3(t.X,t.Y,t.Z);float s=a.magnitude,c=t.W;if(c<0){a=a*-1;c=-c;}if(s<1e-6f)return a*2;return a*(2*(float)Math.Atan2(s,c)/s);
        }
        private static Turn FromVector(Vector3 r){float a=r.magnitude;if(a<1e-6f)return new Turn(r.x*.5f,r.y*.5f,r.z*.5f,1);float s=(float)Math.Sin(a*.5f)/a;return new Turn(r.x*s,r.y*s,r.z*s,(float)Math.Cos(a*.5f));}

        // ---- What is around ----

        public void Surround(IReadOnlyList<Solid> around)
        {
            solids.Clear();foreach(var s in around)solids.Add(new Near{At=new Vector3((float)(s.X-originX),0,(float)(s.Z-originZ)),Along=new Vector3((float)Math.Cos(s.Heading),0,(float)Math.Sin(s.Heading)),
                Speed=new Vector3((float)s.Velocity.X,0,(float)s.Velocity.Z),Low=s.Low,High=s.High,Long=s.HalfLength,Wide=s.HalfWidth,Spin=(float)s.Spin,Car=s.Car});
        }
        public static Solid Of(StaticBoxContact b)
        {
            var c=(b.Min+b.Max)*.5f;var half=(b.Max-b.Min)*.5f;var s=new Solid{X=c.x,Z=c.z,Low=b.Min.y,High=b.Max.y,HalfLength=half.x,HalfWidth=half.z};
            if(b.Own!=null){var a=b.Back(new Vector3(1,0,0));s.Heading=Math.Atan2(a.z,a.x);s.HalfLength=b.Own.Max.x;s.HalfWidth=b.Own.Max.z;}return s;
        }
        // A car that stands on that height.
        public static Solid Car(TrafficVector at,double heading,TrafficVector velocity,double spin,double halfLength,double halfWidth,double ground)
        {bool tall=halfLength>2.9;return new Solid{X=at.X,Z=at.Z,Heading=heading,Velocity=velocity,Spin=spin,HalfLength=(float)halfLength,HalfWidth=(float)halfWidth,Low=(float)ground+.30f,High=(float)ground+(tall?2.9f:1.45f),Car=!tall};}

        // ---- A blow ----

        // Speeds the whole body up, m/s.
        public void Go(Vector3 velocity){for(int i=0;i<Parts;i++)v[i]+=velocity;}
        // A push of that many Ns at a height above the ground, shared by the parts near it.
        public void Push(Vector3 push,float height,float reach=.35f)
        {
            float sum=0;for(int i=0;i<Parts;i++)sum+=Share(i);if(sum<=0)return;for(int i=0;i<Parts;i++)v[i]+=push*(Share(i)/sum*light[i]);
            float Share(int i){float d=Math.Abs(x[i].y-under-height)/reach;return d>=1?0:(1-d)/light[i];}
        }

        // ---- The steps ----

        private float left;
        public double Age { get; private set; }
        public int Steps { get; private set; }
        // Moves on by that time, in ticks of a 120th of a second. The ground is asked for at places of the map.
        public void Step(double dt,Func<double,double,double> ground)
        {
            left+=(float)dt;int n=(int)(left/Tick+.01f);left-=n*Tick;Keep();if(Asleep){Age+=dt;Think(ground,(float)dt);return;}
            for(int k=0;k<n;k++)
            {
                Age+=Tick;hitBy=Math.Max(0,hitBy-Tick*3);Think(ground,Tick);for(int i=0;i<balls.Length;i++){var at=Place(i);floor[i]=(float)ground(at.x+originX,at.z+originZ);touches[i]=false;}
                const float h=Tick/Slices;if(!rises)for(int s=0;s<Slices;s++)Slice(h);
                for(int i=0;i<solids.Count;i++){var s=solids[i];s.At+=s.Speed*Tick;if(s.Spin!=0){float a=s.Spin*Tick;s.Along=new Vector3(s.Along.x-s.Along.z*a,0,s.Along.z+s.Along.x*a).normalized;}solids[i]=s;}
            }
            Settle();
        }
        private Vector3 Place(int ball)=>x[balls[ball].Part]+q[balls[ball].Part]*balls[ball].Off;
        private Vector3 Give(int i,Vector3 a)=>a*across[i]+way[i]*(Vector3.Dot(way[i],a)*(along[i]-across[i]));
        private void Twist(int i,Vector3 a){var d=new Turn(a.x,a.y,a.z,0)*q[i];var p=q[i];q[i]=Clean(new Turn(p.X+d.X*.5f,p.Y+d.Y*.5f,p.Z+d.Z*.5f,p.W+d.W*.5f));}
        private float Yields(int i,Vector3 r,Vector3 n){var c=Vector3.Cross(r,n);return light[i]+Vector3.Dot(c,Give(i,c));}
        private void Shove(int i,Vector3 r,Vector3 p){x[i]+=p*light[i];Twist(i,Give(i,Vector3.Cross(r,p)));}
        private void Slice(float h)
        {
            for(int i=0;i<Parts;i++)
            {
                was[i]=x[i];qWas[i]=q[i];v[i]+=(Vector3.down*Gravity+lift[i]*light[i])*h;
                float s=v[i].magnitude;if(s>32)v[i]*=32/s;s=w[i].magnitude;if(s>38)w[i]*=38/s;
                x[i]+=v[i]*h;Twist(i,w[i]*h);way[i]=q[i]*axis[i];
            }
            Upright(h);
            for(int i=1;i<Parts;i++)
            {
                int p=Parent[i];var rel=q[p].Back*q[i];
                if(force[i]>0)Bend(p,i,q[p]*Vector(aim[i]*rel.Back),1/Math.Max(1e-3f,stiff[i]),force[i],h);
                rel=q[p].Back*q[i];var kept=Limit(i,rel);var over=Vector(kept*rel.Back);if(over.sqrMagnitude>1e-8f)Bend(p,i,q[p]*over,0,1e9f,h);
            }
            Hold(h);
            for(int pass=0;pass<2;pass++)for(int i=1;i<Parts;i++)
            {
                int p=Parent[i];var a=q[p]*socket[i];var b=q[i]*(pivot[i]-middle[i]);var gap=x[p]+a-x[i]-b;float far=gap.magnitude;if(far<1e-7f)continue;var n=gap*(1/far);
                var push=n*(far/(Yields(p,a,n)+Yields(i,b,n)));Shove(i,b,push);Shove(p,a,push*-1);
            }
            Meet(h);Apart();
            float per=1/h;
            for(int i=0;i<Parts;i++)
            {
                v[i]=(x[i]-was[i])*per;w[i]=Vector(q[i]*qWas[i].Back)*per;
            }
            // Flesh and sinews take speed out of the joints.
            for(int i=1;i<Parts;i++)
            {
                int p=Parent[i];var off=w[i]-w[p];float soft=across[i]+across[p];var push=off*(Math.Min(1,damp[i]*h*soft)/soft);w[i]-=Give(i,push);w[p]+=Give(p,push);
            }
        }
        // Turns the child by that much against its parent, as far as the strength goes, Nm.
        private void Bend(int p,int i,Vector3 by,float yield,float most,float h)
        {
            float angle=by.magnitude;if(angle<1e-6f)return;var n=by*(1/angle);float soft=Vector3.Dot(n,Give(i,n))+(p<0?0:Vector3.Dot(n,Give(p,n)));
            float push=Math.Min(angle/(soft+yield/(h*h)),most*h*h);Twist(i,Give(i,n*push));if(p>=0)Twist(p,Give(p,n*-push));
        }
        // As far as the joint goes.
        private Turn Limit(int i,Turn rel)
        {
            Turn Box(double x0,double x1,double y,double z0,double z1){var r=Vector(rel);var k=new Vector3(Between(r.x,x0,x1),Between(r.y,-y,y),Between(r.z,z0,z1));return (k-r).sqrMagnitude<1e-10f?rel:FromVector(k);}
            Turn Hinge(Vector3 about,double least,double most,double loose)
            {
                float along=rel.X*about.x+rel.Y*about.y+rel.Z*about.z,c=rel.W;if(c<0){along=-along;c=-c;}float angle=2*(float)Math.Atan2(along,c);
                var turn=FromVector(about*angle);var side=Vector(rel*turn.Back);float off=side.magnitude,max=(float)loose*Degree;float kept=Between(angle,least,most);
                if(off<=max&&kept==angle)return rel;if(off>max)side=side*(max/off);return FromVector(side)*FromVector(about*kept);
            }
            Turn Cone(Turn about,double most){var r=Vector(about.Back*rel);float a=r.magnitude,max=(float)most*Degree;return a<=max?rel:about*FromVector(r*(max/a));}
            switch(i)
            {
                case Belly:return Box(-16,34,22,-16,16);
                case Chest:return Box(-16,30,24,-18,18);
                case Head:return Box(-52,50,68,-36,36);
                case LUpper:return Cone(shoulderL,112);
                case RUpper:return Cone(shoulderR,112);
                case LFore:return Hinge(elbowL,-4,142,58);
                case RFore:return Hinge(elbowR,-4,142,58);
                case LHand:case RHand:return Box(-62,62,45,-62,62);
                case LThigh:return Box(-118,24,38,-48,22);
                case RThigh:return Box(-118,24,38,-22,48);
                case LCalf:case RCalf:return Hinge(Vector3.right,-1,142,9);
                default:return Box(-28,48,16,-18,18);
            }
        }
        private static float Between(float a,double low,double high)=>Math.Max((float)low*Degree,Math.Min((float)high*Degree,a));

        // ---- Touching things ----

        // How hard something that moves strikes them, m/s, for a moment; and where it is.
        private float hitBy;
        private Vector3 hitFrom;
        private void Meet(float h)
        {
            for(int k=0;k<balls.Length;k++)
            {
                var b=balls[k];var at=Place(k);
                float deep=floor[k]+b.R-at.y;if(deep>0&&deep<.8f)Contact(k,Vector3.up,deep,default,1-(1-.6f)*slump,h);
                for(int s=0;s<solids.Count;s++)
                {
                    var o=solids[s];at=Place(k);if(at.y-b.R>o.High||at.y+b.R*.2f<o.Low)continue;var d=at-o.At;float a=d.x*o.Along.x+d.z*o.Along.z,c=d.z*o.Along.x-d.x*o.Along.z;if(Math.Abs(a)>o.Long+b.R||Math.Abs(c)>o.Wide+b.R)continue;
                    float ends=o.Long+b.R-Math.Abs(a),sides=o.Wide+b.R-Math.Abs(c),top;Vector3 over;
                    if(o.Car){top=Roof(o,a,out float slope)+b.R-at.y;float l=1/(float)Math.Sqrt(1+slope*slope);top*=l;over=new Vector3(-slope*l,l,0);}else{top=o.High+b.R-at.y;over=Vector3.up;}
                    if(top<=0)continue;Vector3 n;float depth;
                    if(top<=ends&&top<=sides){n=over;depth=top;}else if(ends<sides){n=new Vector3(a<0?-1:1,0,0);depth=ends;}else{n=new Vector3(0,0,c<0?-1:1);depth=sides;}
                    n=new Vector3(n.x*o.Along.x-n.z*o.Along.z,n.y,n.x*o.Along.z+n.z*o.Along.x);var speed=o.Speed+new Vector3(-d.z,0,d.x)*o.Spin;
                    Contact(k,n,depth,speed,1-.9f*slump,h);leans=.1f;if(o.Car||leanOn.sqrMagnitude<1e-6f){leanOn=o.Along;leanAt=c;if(!o.Car&&o.Long<o.Wide){leanOn=new Vector3(-o.Along.z,0,o.Along.x);leanAt=0;}else if(o.Car)leanOn=new Vector3(-o.Along.z,0,o.Along.x);}if(speed.sqrMagnitude>.5f){hitBy=Math.Max(hitBy,Math.Min(1,Vector3.Dot(speed,n)*.4f));hitFrom=o.At+o.Along*(Math.Max(-o.Long,Math.Min(o.Long,a)));}
                }
            }
        }
        // The height of a car over its length, forwards positive, and how it rises there.
        private static float Roof(in Near o,float a,out float slope)
        {
            float low=o.Low-.30f,front=o.Long-a,back=o.Long+a;slope=0;
            if(front<1.1f){slope=-.17f;return low+.74f+front*.17f;}
            if(front<1.95f){slope=-.60f;return low+.927f+(front-1.1f)*.60f;}
            if(back<.55f)return low+1.0f;if(back<1.15f){slope=.72f;return low+1.0f+(back-.55f)*.72f;}
            return o.High;
        }
        private void Contact(int k,Vector3 n,float depth,Vector3 speed,float rough,float h)
        {
            var b=balls[k];int i=b.Part;var r=q[i]*b.Off-n*b.R;var before=was[i]+qWas[i]*b.Off-n*b.R;var moved=x[i]+r-before-speed*h;float into=Vector3.Dot(moved,n);
            // What it came in by this time goes at once, what it was in before only slowly: nothing is thrown out.
            float by=Math.Min(depth,Math.Max(0,-into)+1.1f*h);if(by<=0)return;touches[k]=true;float soft=Yields(i,r,n),push=by/soft;Shove(i,r,n*push);
            moved=x[i]+q[i]*b.Off-n*b.R-before-speed*h;var slide=moved-n*Vector3.Dot(moved,n);float far=slide.magnitude;if(far<1e-7f)return;var t=slide*(1/far);
            r=q[i]*b.Off-n*b.R;float hold=Math.Min(far/Yields(i,r,t),push*b.Grip*slick*rough);Shove(i,r,t*-hold);
        }
        // On wet ground everything slides further.
        private float slick=1;
        public double Wetness{set=>slick=(float)(1-.35*Math.Max(0,Math.Min(1,value)));}
        // Arms do not go through the trunk, nor one leg through the other.
        private static readonly (int A,int B,float R)[] pairs=
        {
            (LFore,Chest,.17f),(RFore,Chest,.17f),(LFore,Belly,.16f),(RFore,Belly,.16f),(LHand,Chest,.155f),(RHand,Chest,.155f),(LHand,Belly,.15f),(RHand,Belly,.15f),(LHand,Pelvis,.15f),(RHand,Pelvis,.15f),
            (LHand,Head,.125f),(RHand,Head,.125f),(LFore,Head,.13f),(RFore,Head,.13f),(LThigh,RThigh,.135f),(LCalf,RCalf,.11f),(LFoot,RFoot,.09f),(LCalf,RFoot,.09f),(LFoot,RCalf,.09f),(LFore,RFore,.08f)
        };
        private void Apart()
        {
            foreach(var (a,b,r) in pairs)
            {
                var gap=x[a]-x[b];float d=gap.magnitude,need=r*Size;if(d>=need||d<1e-4f)continue;var n=gap*(1/d);float by=Math.Min(need-d,.0012f)/(light[a]+light[b]);x[a]+=n*(by*light[a]);x[b]-=n*(by*light[b]);
            }
        }

        // ---- For the picture ----

        private readonly Turn[] rest=new Turn[TownPeople.Bones];
        private struct Seen{public Vector3 Hip;public Turn[] Turns;}
        private Seen before=new Seen{Turns=new Turn[TownPeople.Bones]},now=new Seen{Turns=new Turn[TownPeople.Bones]};
        // The part or the two parts a bone goes with.
        private Turn Carried(int b)
        {
            if(b==(int)Bone.Spine1)return Turn.Blend(q[Belly],q[Chest],.5f);if(b==(int)Bone.Neck)return Turn.Blend(q[Chest],q[Head],.5f);return q[partOf[b]];
        }
        private void Keep(){(before,now)=(now,before);Take(ref now);}
        private void Settle()=>Take(ref now);
        private void Take(ref Seen s)
        {
            if(rises){s.Hip=riseHip;Array.Copy(riseTurns,s.Turns,s.Turns.Length);return;}
            // The posture it was in when it was struck goes over into the parts' own.
            float k=(float)Math.Max(0,1-Age/.3);k=k*k*(3-2*k);for(int b=0;b<s.Turns.Length;b++){var t=Carried(b);s.Turns[b]=k>0?t*Turn.Blend(Turn.None,rest[b],k):t;}
            s.Hip=x[0]+q[0]*(pivot[0]-middle[0]);
        }
        // The figure between the last two steps, for a root that stands at that place, height and heading.
        public void Show(double share,double atX,double y,double atZ,double heading,Turn[] local,out Vector3 hip)
        {
            float t=(float)Math.Max(0,Math.Min(1,share));var back=Turn.About(1,heading*180/Math.PI-90);
            for(int b=0;b<shown.Length;b++)shown[b]=back*Turn.Blend(before.Turns[b],now.Turns[b],t);for(int b=0;b<shown.Length;b++)local[b]=b==0?shown[0]:shown[TownPeople.Parent[b]].Back*shown[b];
            var at=before.Hip+(now.Hip-before.Hip)*t;hip=back*new Vector3((float)(at.x+originX-atX),(float)(at.y-y),(float)(at.z+originZ-atZ))*(1/Size);
        }
        private readonly Turn[] shown=new Turn[TownPeople.Bones];

        // ---- For checks ----

        public Vector3 PartAt(int i)=>new Vector3(x[i].x+(float)originX,x[i].y,x[i].z+(float)originZ);
        public Vector3 SpeedOf(int i)=>v[i];
        // The widest gap in any joint, m.
        public float Gap(){float most=0;for(int i=1;i<Parts;i++){int p=Parent[i];most=Math.Max(most,(x[p]+q[p]*socket[i]-x[i]-q[i]*(pivot[i]-middle[i])).magnitude);}return most;}
        // How far any joint is bent beyond what it can, degrees.
        public float Overbent(){float most=0;for(int i=1;i<Parts;i++){var rel=q[Parent[i]].Back*q[i];most=Math.Max(most,Vector(Limit(i,rel)*rel.Back).magnitude/Degree);}return most;}
        // How deep anything is in the ground, m.
        public float Sunk(Func<double,double,double> ground){float most=0;for(int i=0;i<balls.Length;i++){var at=Place(i);most=Math.Max(most,(float)ground(at.x+originX,at.z+originZ)+balls[i].R-at.y);}return most;}
        public float Energy(){float e=0;for(int i=0;i<Parts;i++)e+=.5f/light[i]*v[i].sqrMagnitude+Gravity/light[i]*x[i].y+.5f*w[i].sqrMagnitude/across[i];return e;}
    }
}
