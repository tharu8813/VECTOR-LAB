using System;
using UnityEngine;
using Turn=VectorLab.Research.TownPeople.Turn;
using Bone=VectorLab.Research.TownPeople.Bone;

namespace VectorLab.Research
{
    // What the driver does with the body at the wheel: thrown to the right and forwards by the car,
    // degrees; the head turned to the left and down; the right hand on the gear lever, 0 to 1.
    public struct DriverBody
    {
        public float Side,Ahead,Look,Down,Lever,Touch;
        // Top of the gear lever, and the middle of the screen in the dashboard.
        public Vector3 Knob,Screen;
        // Where the hands hold the wheel; without it they only go along a little way.
        public WheelHands Hands;
    }
    // The driver at the wheel, and the way out of the car and back: door, legs out,
    // up, a step back, door shut. Getting in is the same way backwards, with a hand on the outer handle.
    // Everything is in the frame of the car as it was made, driver on the left.
    public sealed class CarBoarding
    {
        // Seconds from sitting at the wheel to standing beside the car.
        public const double End=3.5;
        public const float Open=.87f;
        // When the latch lets go and when it falls shut again.
        public const double Unlatch=.42,Latch=3.05;
        // Where the player stands in the end, facing ahead.
        public static readonly Vector3 Beside=new Vector3(-1.42f,0,-.62f);
        public static readonly Vector3 Handle=new Vector3(-.735f,.755f,.22f),Edge=new Vector3(-.83f,.97f,-.27f),Outer=new Vector3(-.925f,.835f,-.19f),Seat=new Vector3(-.62f,.50f,-.16f);
        private const int Parts=TownPeople.Bones;
        private readonly TownPeople all;
        private readonly TownPeople.Person who;
        private readonly CarModel.Hinged door;
        private readonly Vector3 axis;
        private readonly Turn[] idle=new Turn[Parts],world=new Turn[Parts];
        private readonly Vector3[] at=new Vector3[Parts];
        private readonly Vector3 standing;
        private readonly float ankle;
        // t, pelvis x y z, turned to the left, leaning forwards, back bent forwards.
        private readonly double[][] body;
        // Lifted, down, x y z, turned to the left, toes up, how high in between.
        private readonly double[][] left,right;
        // How both hands hold the wheel.
        public readonly GripHand LeftGrip,RightGrip;
        // 1 with the hand closed round the wheel, 0 with it open.
        public float LeftHold { get; private set; }
        public float RightHold { get; private set; }
        // How far the feet and hands stay from where they should be, for checks.
        public float FootMiss { get; private set; }
        public float HandMiss { get; private set; }

        public CarBoarding(TownPeople all,TownPeople.Person who,CarModel.Hinged door)
        {
            this.all=all;this.who=who;this.door=door;axis=(door.HingeB-door.HingeA).normalized;
            if(Vector3.Dot(Vector3.Cross(axis,door.Latch-door.HingeA),door.Way)<0)axis=axis*-1;
            LeftGrip=new GripHand(who,who.Shapes[0],true);RightGrip=new GripHand(who,who.Shapes[0],false);
            Idle(0,out standing);double hip=standing.y;ankle=at[(int)Bone.LeftFoot].y;Vector3 l=at[(int)Bone.LeftFoot],r=at[(int)Bone.RightFoot];var e=Beside;
            body=new[]
            {
                new[]{0,-.37,.455,.10,0,-29,9},new[]{.45,-.38,.445,.10,20,-24,18},new[]{.8,-.45,.43,.08,56,2,30},new[]{1.05,-.50,.45,.07,68,26,30},new[]{1.35,-.62,.49,.06,76,38,28},
                new[]{1.75,-.88,.67,.06,72,36,18},new[]{2.15,-1.06,hip-.06,.02,56,13,6},new[]{2.6,-1.24,hip-.02,-.30,30,5,3},
                new[]{3.05,e.x+standing.x,hip-.005,e.z+standing.z+.02,8,3,2},new[]{End,e.x+standing.x,hip,e.z+standing.z,0,0,0}
            };
            left=new[]
            {
                new[]{-1,0,-.48,.38,.78,4,28,0},new[]{.5,1.0,-1.06,ankle,.30,66,0,.12},new[]{1.85,2.2,-1.36,ankle,-.10,34,0,.07},
                new[]{2.58,2.98,e.x+l.x,l.y,e.z+l.z,0,0,.07}
            };
            right=new[]
            {
                new[]{-1,0,-.28,.39,.80,-6,30,0},new[]{.55,.95,-.42,.38,.50,24,8,.04},new[]{1.2,1.75,-1.02,ankle,.02,58,0,.20},new[]{2.2,2.58,-1.22,ankle,-.46,16,0,.07},
                new[]{3.0,3.32,e.x+r.x,r.y,e.z+r.z,0,0,.05}
            };
        }
        private readonly Turn[] spare=new Turn[Parts];
        private void Idle(double seconds,out Vector3 pelvis)
        {
            all.Pose(who,0,0,seconds,0,world,out pelvis);for(int i=0;i<Parts;i++)idle[i]=i==0?world[0]:idle[TownPeople.Parent[i]]*world[i];
            Array.Copy(idle,world,Parts);Reach(pelvis);
        }
        private static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
        // Smooth through the rows, still at both ends.
        private static double Row(double[][] rows,double t,int column)
        {
            int n=rows.Length;if(t<=rows[0][0])return rows[0][column];if(t>=rows[n-1][0])return rows[n-1][column];
            int i=0;while(t>rows[i+1][0])i++;
            double Way(int k)=>k==0||k==n-1?0:(rows[k+1][column]-rows[k-1][column])/(rows[k+1][0]-rows[k-1][0]);
            double h=rows[i+1][0]-rows[i][0],s=(t-rows[i][0])/h,s2=s*s,s3=s2*s;
            return (2*s3-3*s2+1)*rows[i][column]+(s3-2*s2+s)*h*Way(i)+(3*s2-2*s3)*rows[i+1][column]+(s3-s2)*h*Way(i+1);
        }
        private static Vector3 Step(double[][] rows,double t,out double turned,out double toes)
        {
            int i=0;while(i+1<rows.Length&&t>rows[i+1][0])i++;
            var b=rows[i];var a=rows[Math.Max(0,i-1)];double k=i==0?1:Ease((t-b[0])/(b[1]-b[0])),raise=i==0?0:Math.Sin(Math.PI*Math.Max(0,Math.Min(1,(t-b[0])/(b[1]-b[0]))))*b[7];
            double Mix(int c)=>a[c]+(b[c]-a[c])*k;turned=Mix(5);toes=Mix(6);return new Vector3((float)Mix(2),(float)(Mix(3)+raise),(float)Mix(4));
        }
        // Does the foot stand on the ground or the floor of the car now?
        public bool Stands(bool isLeft,double t)
        {var rows=isLeft?left:right;int i=0;while(i+1<rows.Length&&t>rows[i+1][0])i++;return i==0||t>=rows[i][1];}
        // How fast it all goes: with care while the head passes under the frame of the door, and easily into the last step.
        public static double Pace(double t)=>.95-.45*Ease((t-.42)/.14)*(1-Ease((t-.72)/.2))-.12*Ease((t-1.2)/.2)*(1-Ease((t-1.9)/.3));
        // Opening of the door, radians.
        public static float Door(double t)=>(float)(Open*Ease((t-Unlatch)/.62)*(1-Math.Pow(Math.Max(0,Math.Min(1,(t-2.35)/(Latch-2.35))),2)));
        // A point of the shut door once it is open that far.
        public Vector3 OnDoor(Vector3 p,float angle)
        {
            float s=(float)Math.Sin(angle),c=(float)Math.Cos(angle);var v=p-door.HingeA;
            return door.HingeA+v*c+Vector3.Cross(axis,v)*s+axis*(Vector3.Dot(axis,v)*(1-c));
        }
        private Vector3 OnDoorWay(Vector3 way,float angle)=>Around(axis,angle*180/Math.PI,way);
        // Steering in degrees at the hands, to the right. Ground: its height under the way out, in the frame of the car.
        public void Pose(double t,double steering,double seconds,float ground,Turn[] local,out Vector3 pelvis,DriverSeat place=default,DriverBody body_=default,double entering=0)
        {
            t=Math.Max(0,Math.Min(End,t));Idle(seconds,out var stand);var sway=stand-standing;
            double yaw=Row(body,t,4),lean=Row(body,t,5),bow=Row(body,t,6),seat=1-Ease((t-1.2)/.8);
            // Along with the seat. From far back the shoulders come forward to reach the wheel.
            lean-=place.Lean*(place.Lean>0?.6:1)*seat;bow+=(Math.Max(0,-place.Slide/DriverSeat.MostSlide)*3.5f+Math.Max(0,place.Lean/DriverSeat.MostLean)*2)*seat;double reach=25+Math.Max(0,-place.Slide/DriverSeat.MostSlide)*8+Math.Max(0,place.Lean/DriverSeat.MostLean)*8;
            pelvis=new Vector3((float)Row(body,t,1),(float)Row(body,t,2),(float)Row(body,t,3))+sway*(float)(1-seat)+place.Shift*(float)seat+Vector3.up*(ground*(float)(1-seat));
            // Getting in, one bends towards the handle.
            double pull=entering*Ease((End-t)/.4)*Ease((t-2.45)/.35);lean+=17*pull;yaw-=12*pull;pelvis+=new Vector3(.05f,-.03f,.07f)*(float)pull;
            float firm=(float)seat*(t<=0?1:(float)(1-Ease(t/.4)));double roll=body_.Side*firm,nod=body_.Ahead*firm;
            Turn Of(double k,double back,double thrown=0)=>Turn.About(1,-yaw)*Turn.About(2,-roll*thrown)*Turn.About(0,lean*k+back+nod*thrown);
            void Put(Bone b,Turn q)=>world[(int)b]=q*idle[(int)b];
            // The eyes go to the door, then to where the feet go.
            double look=28*Ease(t/.35)*(1-Ease((t-.8)/.6)),down=14*Ease((t-.9)/.5)*(1-Ease((t-2)/.5));
            look+=body_.Look*firm;down+=body_.Down*firm;
            // Under the roof and the frame of the door the back curls up as far as it must.
            double room=.25*(1-Ease((t-.02)/.25))+.25*Ease((t-1.35)/.2),curl=.7*(1-Ease((t-.5)/.5)),straight=lean,bent=bow;var middle=pelvis;
            float Over(double more)
            {
                lean=straight-curl*more;bow=bent+more;
                Put(Bone.Pelvis,Of(1,0));Put(Bone.Spine,Of(1,bow*.4,.35));Put(Bone.Spine1,Of(1,bow*.8,.7));Put(Bone.Spine2,Of(1,bow*1.2,1));
                Put(Bone.Neck,Turn.About(1,-look*.4)*Of(.6,bow*.6+down*.4,.7));Put(Bone.Head,Turn.About(1,-look)*Of(.12,down+more*.35,.4));
                Reach(middle);var top=at[(int)Bone.Head];return top.y-Ceiling(top)-(float)room-Math.Max(0,-top.x-.74f)*.9f;
            }
            if(Over(0)>0){double low=0,high=60;for(int pass=0;pass<11;pass++){double m=(low+high)*.5;if(Over(m)>0)low=m;else high=m;}Over(high);}
            var chest=Of(1,bow*1.2,1);var hang=Of(.35,0);
            foreach(var c in new[]{Bone.LeftClavicle,Bone.RightClavicle}){Put(c,chest*Turn.About(1,(c==Bone.LeftClavicle?1:-1)*reach*seat));for(int k=1;k<4;k++)Put(c+k,hang);}
            Reach(pelvis);FootMiss=HandMiss=0;LeftHold=RightHold=0;
            var ahead=Turn.About(1,-yaw)*Vector3.forward;var aside=Turn.About(1,-yaw)*new Vector3(1,0,0);
            for(int side=-1;side<=1;side+=2)
            {
                var foot=Step(side<0?left:right,t,out double turned,out double toes);
                // Inside the feet are on the floor of the car, outside on the ground.
                foot.y+=ground*(float)Ease((-.62-foot.x)/.2);
                Bone thigh=side<0?Bone.LeftThigh:Bone.RightThigh;var set=Turn.About(1,-turned)*Turn.About(0,-toes);world[(int)thigh+2]=set*idle[(int)thigh+2];world[(int)thigh+3]=set*idle[(int)thigh+3];
                Limb((int)thigh,foot,ahead+Vector3.up*(float)(.8*seat)+aside*(side*(float)(.10+.18*seat)));FootMiss=Math.Max(FootMiss,(at[(int)thigh+2]-foot).magnitude);
            }
            // Hands: at a quarter to three on the wheel, on the door, or hanging down.
            float angle=Door(t);double little=32*Math.Tanh(steering/50);
            for(int side=-1;side<=1;side+=2)
            {
                int upper=(int)(side<0?Bone.LeftUpperArm:Bone.RightUpperArm);double wheel,door_;Vector3 onDoor,fingers=new Vector3(0,.25f,1),face=new Vector3(-1,0,0);
                                // The left opens, then pushes off the seat, then throws the door shut. The right takes the door over.
                if(side<0)
                {
                    wheel=1-Ease((t-.02)/.42);double sit=Ease((t-.98)/.5);door_=Ease((t-.1)/.4)*(1-Ease((t-1.62)/.36));onDoor=OnDoor(Handle,angle);onDoor+=(Seat-onDoor)*(float)sit;
                    fingers=OnDoorWay(fingers,angle);face=OnDoorWay(face,angle);fingers+=(new Vector3(-.9f,-.1f,.3f)-fingers)*(float)sit;face+=(new Vector3(0,-1,0)-face)*(float)sit;
                    double shut=Ease((t-1.95)/.5)*(1-Ease((t-2.70)/.34))*(1-entering);if(shut>0&&t>1.95){double both=Math.Max(shut,door_);onDoor=onDoor*(float)(door_/(door_+shut))+OnDoor(Edge,angle)*(float)(shut/(door_+shut));door_=both;fingers+=(OnDoorWay(new Vector3(.1f,.75f,.65f),angle)-fingers)*(float)shut;face+=(OnDoorWay(new Vector3(1,0,0),angle)-face)*(float)shut;}
                }
                else
                {
                    wheel=1-Ease((t-.55)/.65);door_=Ease((t-.6)/.6)*(1-Ease((t-1.75)/.45));onDoor=OnDoor(Handle,angle);
                    double outer=pull>0?entering*Ease((End-t)/.42)*Ease((t-2.45)/.4):0;if(outer>door_){door_=outer;onDoor=OnDoor(Outer,angle);fingers=new Vector3(0,.1f,1);face=new Vector3(1,0,0);}fingers=OnDoorWay(fingers,angle);face=OnDoorWay(face,angle);
                    // It takes the door over from the left hand as that comes past, and throws it shut.
                    double shuts=Ease((t-2.58)/.30)*(1-Ease((t-3.02)/.36))*(1-entering);if(shuts>door_){door_=shuts;onDoor=OnDoor(Edge,angle);fingers=OnDoorWay(new Vector3(.1f,.75f,.65f),angle);face=OnDoorWay(new Vector3(1,0,0),angle);}
                }
                if(wheel+door_<=.001)continue;
                var hands=body_.Hands;double hold=hands==null?little:side<0?hands.Left:hands.Right;float lift=hands==null?0:(float)(side<0?hands.LeftOff:hands.RightOff);
                var spoke=Around(CarModel.SteeringColumn,-hold,new Vector3(1,0,0));
                var free=at[upper+2];if(side<0)LeftHold=(float)wheel*(1-.75f*lift);else RightHold=(float)wheel*(1-.75f*lift);
                // The palm lies on the outside of the rim, the fingers go round behind it.
                var grip=side<0?LeftGrip:RightGrip;var hub=spoke*-side;var ahead_=(CarModel.SteeringColumn*.93f+hub*.36f).normalized;var palm=(hub-ahead_*Vector3.Dot(hub,ahead_)).normalized;
                var rim=CarModel.SteeringMiddle+spoke*(side*CarCabin.RimAt((side<0?180:0)-hold+steering))-ahead_*grip.BarAlong-palm*GripHand.BarOut+(spoke*(side*.035f)-CarModel.SteeringColumn*.05f)*lift;
                door_=Math.Min(door_,1-wheel);var target=free*(float)(1-wheel-door_)+rim*(float)wheel+onDoor*(float)door_;
                // From the wheel to the door over the knees, not through them.
                if(side>0&&t>.4&&t<1.3)target+=(Vector3.up*.10f+ahead*.05f)*(float)Math.Sin(Math.PI*Ease((t-.45)/.8));
                // Having let go of the door the hand comes back round the front of the body, not through it.
                if(side<0&&t>2.70&&door_>0)target+=(ahead*.14f-aside*.10f)*(float)Math.Sin(Math.PI*Math.Min(1,door_));
                float shift=side>0?body_.Lever*firm:0;
                if(shift>0){target+=(body_.Knob+new Vector3(-.01f,.045f,-.085f)-target)*shift;target.y+=.05f*(float)Math.Sin(Math.PI*shift);RightHold=1-Math.Min(1,shift*3)+Math.Max(0,shift*3-2)*.45f;}
                // A finger on the screen, never while the lever is in the hand.
                float poke=side>0&&shift<=0?body_.Touch*firm:0;
                if(poke>0){target+=(body_.Screen+new Vector3(-.055f,-.045f,-.165f)-target)*poke;target.y+=.03f*(float)Math.Sin(Math.PI*poke);RightHold=1-Math.Min(1,poke*3);}
                if(wheel>0)Shoulder(upper,target,(float)wheel);else if(door_>0)Shoulder(upper,target,(float)door_);
                Limb(upper,target,Vector3.down*1f+aside*(side*.55f)-ahead*.15f);if(wheel>.99&&shift<=0&&poke<=0)HandMiss=Math.Max(HandMiss,(at[upper+2]-target).magnitude);
                // Flat on what it holds, not through it.
                if(door_>0)
                {
                    var own=side<0?LeftGrip:RightGrip;var flat=FootPose.Between(world[upper+2]*own.Along,fingers.normalized)*world[upper+2];var toward=(face-fingers.normalized*Vector3.Dot(face,fingers.normalized)).normalized;
                    flat=FootPose.Between(flat*own.Palm,toward)*flat;world[upper+2]=Turn.Blend(world[upper+2],flat,(float)Ease(door_*1.3));
                }
                // Thumbs up.
                if(wheel>0)
                {
                    var held=FootPose.Between(world[upper+2]*grip.Along,ahead_)*world[upper+2];held=FootPose.Between(held*grip.Palm,palm)*held;
                    world[upper+2]=Turn.Blend(world[upper+2],held,(float)wheel*(1-shift-poke));
                    if(poke>0)
                    {
                        var point=FootPose.Between(world[upper+2]*grip.Along,new Vector3(.26f,.20f,.95f).normalized)*world[upper+2];point=FootPose.Between(point*grip.Palm,new Vector3(-.35f,-.92f,.15f).normalized)*point;world[upper+2]=Turn.Blend(world[upper+2],point,poke);
                    }
                    // Over the knob the palm looks down.
                    if(shift>0)
                    {
                        var over=FootPose.Between(world[upper+2]*grip.Along,new Vector3(.12f,-.30f,.95f).normalized)*world[upper+2];over=FootPose.Between(over*grip.Palm,new Vector3(-.10f,-.95f,-.30f).normalized)*over;world[upper+2]=Turn.Blend(world[upper+2],over,shift);
                    }
                }
            }
            for(int i=0;i<Parts;i++)local[i]=i==0?world[0]:world[TownPeople.Parent[i]].Back*world[i];
            if(t<=.95)return;
            // Grows in, so that no hand jumps.
            float grown=(float)Ease((t-.95)/.25);if(grown>=1){ArmRoom.Of(who).Keep(local,pelvis);return;}
            Array.Copy(local,spare,Parts);ArmRoom.Of(who).Keep(spare,pelvis);for(int i=(int)Bone.LeftUpperArm;i<=(int)Bone.RightHand;i++)local[i]=Turn.Blend(local[i],spare[i],grown);
        }
        // How high the joint of the head may be, with the top of it and the hair below the roof and the frame of the door.
        public static float Ceiling(Vector3 head)
        {float x=Math.Abs(head.x);return 1.30f-.15f*Math.Max(0,head.z+.1f)-.55f*Math.Max(0,Math.Min(x,.72f)-.45f)-.205f;}
        private static Vector3 Around(Vector3 axis,double degrees,Vector3 v)
        {float s=(float)Math.Sin(degrees*Math.PI/180),c=(float)Math.Cos(degrees*Math.PI/180);return v*c+Vector3.Cross(axis,v)*s+axis*(Vector3.Dot(axis,v)*(1-c));}
        private void Reach(Vector3 pelvis)
        {for(int i=0;i<Parts;i++)at[i]=i==0?pelvis:at[TownPeople.Parent[i]]+world[TownPeople.Parent[i]]*(who.Joints[i]-who.Joints[TownPeople.Parent[i]]);}
        // The shoulder goes towards a hand hold that the arm alone does not reach, as far as a shoulder can.
        private void Shoulder(int upper,Vector3 target,float share)
        {
            int blade=TownPeople.Parent[upper];float arm=((who.Joints[upper+1]-who.Joints[upper]).magnitude+(who.Joints[upper+2]-who.Joints[upper+1]).magnitude)*.985f;
            var from=at[upper]-at[blade];if((target-at[upper]).magnitude<=arm)return;var axis=Vector3.Cross(from,target-at[blade]).normalized;
            double low=0,high=Most*share;for(int i=0;i<12;i++){double m=(low+high)*.5;if((target-at[blade]-Around(axis,m,from)).magnitude>arm)low=m;else high=m;}
            var moved=Around(axis,high,from);var turn=FootPose.Between(from,moved);for(int i=blade;i<=upper+2;i++)world[i]=turn*world[i];at[upper]=at[blade]+moved;
        }
        private const double Most=28;
        // Two bones from a to c, the joint between them towards the pole. The last bone keeps its turn when it is a foot.
        private void Limb(int a,Vector3 target,Vector3 pole)
        {
            int b=a+1,c=a+2;var root=at[a];float l1=(who.Joints[b]-who.Joints[a]).magnitude,l2=(who.Joints[c]-who.Joints[b]).magnitude;var way=target-root;float far=way.magnitude;
            if(far<1e-4f)return;way=way/far;float r=Math.Max(Math.Abs(l1-l2)+.03f,Math.Min((l1+l2)*.998f,far));
            pole=(pole-way*Vector3.Dot(pole,way)).normalized;float along=(l1*l1+r*r-l2*l2)/(2*r),off=(float)Math.Sqrt(Math.Max(0,l1*l1-along*along));
            var bent=way*along+pole*off;var end=way*r;var one=FootPose.Between(world[a]*(who.Joints[b]-who.Joints[a]),bent);var two=FootPose.Between(world[b]*(who.Joints[c]-who.Joints[b]),end-bent);
            world[a]=one*world[a];world[b]=two*world[b];if(a<(int)Bone.LeftThigh)world[c]=two*world[c];
            at[b]=root+bent;at[c]=root+end;
        }
    }
}
