using System;
using UnityEngine;
using VectorLab.Game.Traffic;
using Turn=VectorLab.Research.TownPeople.Turn;
using Bone=VectorLab.Research.TownPeople.Bone;

namespace VectorLab.Research
{
    // What somebody who was struck tries to do: keep on their feet by quick steps, put the hands out
    // when that fails, guard the head while they are thrown about, hold what hurts, and get up again.
    public sealed partial class LivingBody
    {
        // Reel: on the feet and fighting for balance. Fall: going down. Lie: on the ground. Rise: getting up.
        public enum Mood { Reel, Fall, Lie, Rise }
        public Mood Now { get; private set; }
        // Passed out: nothing but the weight of the body.
        public bool Out;
        // 0 is well, 1 badly hurt: weaker, and slower to give up lying.
        public double Pain;
        // The leg that hurts, 1 for the right one.
        public int Lame=1;
        // Steady on the feet again without having fallen.
        public bool Caught { get; private set; }
        // Lies still enough to get up.
        public bool Quiet=>Now==Mood.Lie&&calmFor>.35f;
        public bool Risen { get; private set; }
        // 0 upright, 1 lying.
        public double Lying { get; private set; }
        public bool Asleep { get; private set; }
        public int Paces { get; private set; }
        // What brought them down.
        public string Why { get; private set; }
        private readonly Turn[] aim=new Turn[Parts];
        private readonly float[] stiff=new float[Parts],force=new float[Parts],damp=new float[Parts];
        private readonly Vector3[] lift=new Vector3[Parts];
        //                                             pelvis belly chest head  arm fore hand  arm fore hand  thigh calf foot  thigh calf foot
        private static readonly float[] stiffness={0,520,480,70, 95,60,10, 95,60,10, 330,240,70, 330,240,70},strength={0,240,220,32, 62,42,9, 62,42,9, 210,170,70, 210,170,70},soften={0,9,9,1.6f, 1.7f,.8f,.12f, 1.7f,.8f,.12f, 6.5f,3.4f,.7f, 6.5f,3.4f,.7f};
        private float under,tone,calmFor,moodFor,shaken;
        private Vector3 mass,pace;
        private struct Sole{public Vector3 At,From,To;public bool Swings;public float Since;}
        private Sole soleL,soleR;
        private float holds,uprightForce,sinceStep,steadyFor,ankleHigh;
        private Turn uprightPelvis,uprightChest;
        private bool lastRight;
        private float wilds;
        // Against a wall or a car, for a moment more; the way out from there, and on which side of its middle they are.
        private float leans,leanAt;
        private Vector3 leanOn;
        // Jammed or propped up there: 1 when they have let go of everything and slide down.
        private float slump,stuckFor;
        private void Begin()
        {
            Now=Mood.Reel;tone=1;ankleHigh=pivot[LFoot].y;soleL.At=Ankle(LFoot);soleR.At=Ankle(RFoot);under=Math.Min(soleL.At.y,soleR.At.y)-ankleHigh;for(int i=0;i<Parts;i++)damp[i]=soften[i];
        }
        private Vector3 Ankle(int foot)=>x[foot]+q[foot]*(pivot[foot]-middle[foot]);
        private static Vector3 Flat(Vector3 a)=>new Vector3(a.x,0,a.z);
        private Vector3 Ahead=>Level(q[0]*Vector3.forward,q[Chest]*Vector3.up*-1);
        private static Vector3 Level(Vector3 a,Vector3 other){a.y=0;if(a.sqrMagnitude<.04f){a=other;a.y=0;}return a.sqrMagnitude>1e-6f?a.normalized:Vector3.forward;}
        private void Turned(Mood to){Now=to;moodFor=0;calmFor=0;}
        // Down at once, however weak the blow was.
        public void Topple(){if(Now==Mood.Reel)Turned(Mood.Fall);}
        private void Sense()
        {
            mass=pace=default;for(int i=0;i<Parts;i++){float m=1/light[i];mass+=x[i]*m;pace+=v[i]*m;}mass=mass*(1/weight);pace=pace*(1/weight);
        }
        private void Think(Func<double,double,double> ground,float dt)
        {
            if(rises){Raise(ground,dt);return;}
            Sense();moodFor+=dt;for(int i=0;i<Parts;i++)lift[i]=default;holds=uprightForce=0;under=(float)ground(mass.x+originX,mass.z+originZ);
            if(Out){tone=Math.Max(.015f,tone-dt*4);if(Now==Mood.Reel)Turned(Mood.Fall);}
            Slump(dt);
            switch(Now){case Mood.Reel:Reel(ground,dt);break;case Mood.Fall:Fall(dt);break;case Mood.Lie:Lie(dt);break;}
            float hold=tone*(1-.94f*slump);for(int i=1;i<Parts;i++){stiff[i]=stiffness[i]*hold;force[i]=strength[i]*hold;}
            // Balance is the work of legs and back; the arms only swing along.
            if(Now==Mood.Reel)for(int i=LUpper;i<=RHand;i++){force[i]*=.45f;stiff[i]*=.55f;}
            float upright=(q[Chest]*Vector3.up).y,high=(x[0].y-under)/Math.Max(.3f,standing);
            double lying=Now==Mood.Reel?0:Now==Mood.Lie?1:Math.Max(.05,Math.Min(.92,1-(upright*.5+.5*high)));Lying+=Math.Max(-dt*4,Math.Min(dt*4,lying-Lying));if(Now==Mood.Lie&&Lying>.99)Lying=1;
        }

        // How far the body is from lying: hips, chest or feet held up by what it leans on.
        private bool Propped=>x[Pelvis].y-under>.30f*Size||x[Chest].y-under>.40f*Size||Math.Max(x[LFoot].y,x[RFoot].y)-under>.27f*Size;
        // Nobody stays hanging between a car and a wall, or on their head with the legs against it: once nothing
        // moves any more they go limp, find no hold there, and tip over to the side where it is open.
        private void Slump(float dt)
        {
            leans=Math.Max(0,leans-dt);bool jammed=(Now==Mood.Fall||Now==Mood.Lie)&&leans>0&&pace.magnitude<(slump>0?1.6f:.45f)&&Propped;
            stuckFor=jammed?stuckFor+dt:Math.Max(0,stuckFor-dt*3);slump+=Math.Max(-dt*4,Math.Min(dt*4,(stuckFor>.35f?1:0)-slump));
            if(slump>0){var to=leanOn*(leanAt<0?-1:1);for(int i=0;i<Parts;i++)if(x[i].y-under>.2f*Size)lift[i]+=to*(3.2f*slump/light[i]);}
            else if(leans<=0)leanOn=default;
        }

        // ---- On the feet ----

        // Where the body would come to rest over a foot that is put there now.
        private void Reel(Func<double,double,double> ground,float dt)
        {
            float tall=Math.Max(.4f,mass.y-under),beat=(float)Math.Sqrt(Gravity/tall);var catches=Flat(mass+pace*(1/beat));
            var facing=Ahead;var side=new Vector3(facing.z,0,-facing.x);float leg=standing-ankleHigh;sinceStep+=dt;
            void Swing(ref Sole s,int sign)
            {
                if(!s.Swings)return;s.Since+=dt;float t=Math.Min(1,s.Since/StepTime);
                // Along with the body while the foot rises; fixed on its spot as it comes down, never through the other one.
                if(t<.75f||s.Since<=dt*1.5f)
                {
                    var lead=Flat(pace)*.22f;if(lead.magnitude>.10f)lead=lead.normalized*.10f;
                    var go=catches+lead;float over=Vector3.Dot(go-Flat(mass),side)*sign;if(over<.09f)go+=side*(sign*(.09f-over));
                    var from=go-Flat(mass);float far=from.magnitude;if(far>leg*.74f)go=Flat(mass)+from*(leg*.74f/far);
                    s.To=new Vector3(go.x,(float)ground(go.x+originX,go.z+originZ)+ankleHigh,go.z);
                }
                float k=t*t*(3-2*t);s.At=s.From+(s.To-s.From)*k;s.At.y+=.11f*(float)Math.Sin(Math.PI*t);if(t>=1){s.Swings=false;s.At=s.To;sinceStep=0;}
            }
            Swing(ref soleL,-1);Swing(ref soleR,1);
            var a=Flat(soleL.At);var b=Flat(soleR.At);
            // The middle of the pressure: as far to where they are falling as the feet reach.
            bool both=!soleL.Swings&&!soleR.Swings;var near=both?Closest(a,b,catches):soleL.Swings?b:a;var off=catches-near;float outside=off.magnitude;var centre=both?(a+b)*.5f:near;
            var press=catches+(catches-centre)*.6f;var foot=both?Closest(a,b,press):near;var beyond=press-foot;float reach=beyond.magnitude;press=reach>.10f?foot+beyond*(.10f/reach):press;
            if(both&&(outside>.11f||(a-b).magnitude>leg*.95f)&&sinceStep>.02f)
            {
                // The foot that is further from where it is needed, and the other one when both are nearly as far.
                float farL=(catches-a).magnitude,farR=(catches-b).magnitude;bool right=Math.Abs(farL-farR)<.08f?!lastRight:farR>farL;lastRight=right;Paces++;
                if(right){soleR.Swings=true;soleR.Since=0;soleR.From=soleR.To=soleR.At;}else{soleL.Swings=true;soleL.Since=0;soleL.From=soleL.To=soleL.At;}
            }
            // The legs carry as much as they can while the feet are under the body, dipping into a wide step.
            float spread=Math.Max((a-Flat(mass)).magnitude,(b-Flat(mass)).magnitude);float want=Math.Min(standing*.955f,ankleHigh+(float)Math.Sqrt(Math.Max(.09f,leg*leg-spread*spread*.82f))*.97f)+under;
            float up=weight*Gravity+(want-x[0].y)*weight*95-v[0].y*weight*15;up=Math.Max(0,Math.Min(weight*Gravity*1.75f,up));var drive=(Flat(mass)-press)*(weight*Gravity/tall);float hold=weight*Gravity*.62f*slick;if(drive.magnitude>hold)drive=drive.normalized*hold;
            var carry=(new Vector3(drive.x,up,drive.z))*tone;lift[Pelvis]=carry*.5f;lift[Belly]=carry*.2f;lift[Chest]=carry*.3f;holds=tone;
            // Bent against the fall, the face where it was.
            var lean=Flat(pace)*-1;float ahead=Math.Max(-1,Math.Min(1,Vector3.Dot(lean,facing)*.30f)),aside=Math.Max(-1,Math.Min(1,Vector3.Dot(lean,side)*.25f));var yaw=Turn.About(1,Math.Atan2(facing.x,facing.z)*180/Math.PI);
            uprightPelvis=yaw*Turn.About(0,4+ahead*10)*Turn.About(2,-aside*8);uprightChest=yaw*Turn.About(0,7+ahead*20)*Turn.About(2,-aside*16);uprightForce=260*tone;
            Array.Copy(calm,aim,Parts);
            for(int s=0;s<2;s++)
            {
                int thigh=s==0?LThigh:RThigh;var target=(s==0?soleL:soleR).At;
                var toFoot=q[Pelvis].Back*(target-(x[Pelvis]+q[Pelvis]*socket[thigh]));float limb=Math.Max(.3f,pivot[thigh].y-pivot[thigh+2].y),dist=toFoot.magnitude;
                float knee=2*(float)Math.Acos(Math.Max(-1,Math.Min(.995f,dist/limb)))/Degree;var dir=dist>1e-4f?toFoot*(1/dist):Vector3.down;
                float hip=(float)Math.Asin(Math.Max(-1,Math.Min(1,dir.z)))/Degree+knee*.5f,apart=(float)Math.Asin(Math.Max(-1,Math.Min(1,dir.x)))/Degree;
                Leg(thigh,hip,knee,apart);aim[thigh+2]=Turn.About(0,knee*.5f-hip);
            }
            // Arms out like somebody on ice, the more the faster they go; round they go when it gets close.
            wilds+=(Math.Min(1,pace.magnitude*.55f+outside*1.3f)-wilds)*Math.Min(1,dt*6);float wild=wilds,turn=(float)Age*9;
            for(int s=0;s<2;s++)
            {
                int sign=s==0?-1:1,arm=s==0?LUpper:RUpper;float swing=(float)Math.Sin(turn+s*2.4f)*.35f*wild,raise=(float)Math.Cos(turn+s*2.4f)*.3f*wild;
                var to=new Vector3(sign*(.25f+.85f*wild),-1+.85f*wild+raise,.18f+.3f*wild+swing);if(hitBy>.2f&&moodFor<.5f)to=q[Chest].Back*((hitFrom-x[Chest])+Vector3.up*.1f).normalized;Point(arm,to,sign,24+34*wild);
            }
            aim[Head]=Turn.About(0,-6)*calm[Head];
            // Stood long enough: caught. Too far, too fast or swept off the feet: not.
            float tilt=(q[Chest]*Vector3.up).y,sinks=(x[0].y-under)/standing;
            bool offL=!soleL.Swings&&(Ankle(LFoot)-soleL.At).magnitude>.34f,offR=!soleR.Swings&&(Ankle(RFoot)-soleR.At).magnitude>.34f;
            bool swept=(both?offL&&offR:soleL.Swings?offR:offL)||(near-Flat(mass)).magnitude>leg*1.02f;
            Why=tilt<.62f?"tilt":sinks<.64f?"sinks":swept?"swept":Paces>11&&pace.magnitude>.5f?"paces":moodFor>4.2f?"long":pace.magnitude>4.3f?"fast":null;if(Why!=null)
            {Turned(Mood.Fall);return;}
            if(pace.magnitude<.16f&&both&&outside<.10f&&tilt>.93f&&sinceStep>.12f)steadyFor+=dt;else steadyFor=0;if(steadyFor>.22f)Caught=true;
        }
        private const float StepTime=.23f;
        private static Vector3 Closest(Vector3 a,Vector3 b,Vector3 p){var d=b-a;float l=d.sqrMagnitude;return l<1e-6f?a:a+d*Math.Max(0,Math.Min(1,Vector3.Dot(p-a,d)/l));}
        // The feet where they stand or swing to, and the soles flat.
        private void Hold(float h)
        {
            if(holds<=0)return;Pin(LFoot,soleL);Pin(RFoot,soleR);
            void Pin(int foot,in Sole s)
            {
                var r=q[foot]*(pivot[foot]-middle[foot]);var gap=s.At-x[foot]-r;float far=gap.magnitude;if(far>1e-6f){var n=gap*(1/far);Shove(foot,r,n*Math.Min(far/(Yields(foot,r,n)+2e-5f/(h*h)),(s.Swings?520:1100)*holds*h*h));}
                var face=Ahead;var flat=Turn.About(1,Math.Atan2(face.x,face.z)*180/Math.PI);Bend(-1,foot,Vector(flat*q[foot].Back),1/60f,45*holds,h);
            }
        }
        private void Upright(float h)
        {if(uprightForce<=0)return;Bend(-1,Pelvis,Vector(uprightPelvis*q[Pelvis].Back),1/900f,uprightForce,h);Bend(-1,Chest,Vector(uprightChest*q[Chest].Back),1/700f,uprightForce*.8f,h);}

        // ---- Going down ----

        // An arm along that way of the chest, the elbow bent by so many degrees.
        private void Point(int arm,Vector3 to,int side,float bend)
        {
            var hang=calm[arm]*axis[arm];aim[arm]=FootPose.Between(hang,to.normalized)*calm[arm];aim[arm+1]=FromVector((side<0?elbowL:elbowR)*(bend*Degree));aim[arm+2]=calm[arm+2];
        }
        private void Leg(int thigh,float hip,float knee,float apart){aim[thigh]=Turn.About(2,apart)*Turn.About(0,-hip);aim[thigh+1]=Turn.About(0,knee);aim[thigh+2]=Turn.About(0,12);}
        private void Fall(float dt)
        {
            // The first instant after a hard blow nobody commands anything.
            float dazed=Math.Max(0,1-moodFor/.16f)*Math.Min(1,hitBy);if(!Out)tone=Math.Max(.12f,(.85f-.35f*(float)Pain)*(1-.8f*dazed));
            Array.Copy(calm,aim,Parts);float height=x[Chest].y-under,spin=w[Pelvis].magnitude;var chest=q[Chest];var travel=Flat(pace);var forward=chest*Vector3.forward;bool grounded=false;for(int i=0;i<touches.Length;i++)grounded|=touches[i];
            bool backwards=(forward.y>.25f)||Vector3.Dot(Flat(forward),travel)<-.35f&&forward.y>-.35f;
            bool tumbles=spin>6.5f||height>1.7f;
            for(int s=0;s<2;s++)
            {
                int sign=s==0?-1:1,arm=s==0?LUpper:RUpper;Vector3 to;float bend;
                if(tumbles&&moodFor>.12f){to=new Vector3(sign*.25f,.55f,.8f);bend=118;}
                else if(hitBy>.35f){to=chest.Back*(hitFrom+Vector3.up*(under+.9f)-x[Chest]);bend=35;}
                else
                {
                    // To the ground where the chest is going to be.
                    var down=Vector3.down*Math.Max(.35f,height)+travel*.22f+Flat(chest*Vector3.up)*.25f+Flat(chest*new Vector3(sign,0,0))*.22f;to=chest.Back*down;
                    if(backwards){to=to+new Vector3(sign*.5f,0,-.1f);bend=22;}else bend=height>.6f?30:62;
                }
                Point(arm,to,sign,bend);
            }
            if(tumbles){Leg(LThigh,62,85,-5);Leg(RThigh,48,95,5);aim[Belly]=Turn.About(0,20);aim[Chest]=Turn.About(0,18);aim[Head]=Turn.About(0,32);}
            else if(backwards){Leg(LThigh,48,58,-7);Leg(RThigh,34,42,7);aim[Belly]=Turn.About(0,17);aim[Chest]=Turn.About(0,15);aim[Head]=Turn.About(0,38);}
            else{Leg(LThigh,14,38,-6);Leg(RThigh,30,55,6);aim[Belly]=Turn.About(0,4);aim[Chest]=Turn.About(0,2);aim[Head]=Turn.About(0,-32)*Turn.About(1,Lame*28);}
            if(grounded&&pace.magnitude<.75f&&spin<3&&height<.62f)calmFor+=dt;else calmFor=Math.Max(0,calmFor-dt);if(slump>.5f)calmFor=0;if(calmFor>.25f||moodFor>7&&grounded){Turned(Mood.Lie);shaken=(float)(1.4+Pain*2.6);Array.Copy(q,restAim,Parts);}
        }

        // ---- On the ground ----

        private readonly Turn[] restAim=new Turn[Parts];
        private void Lie(float dt)
        {
            shaken=Math.Max(0,shaken-dt);bool face=(q[Pelvis]*Vector3.forward).y<0;float ache=Math.Min(1,shaken)*(Out?0:1)*(1-slump);float target=.10f+.30f*ache;if(!Out)tone+=(target-tone)*Math.Min(1,dt*5);
            // Curls up round the leg that hurts, rocks a little, and lets go.
            for(int i=1;i<Parts;i++)aim[i]=q[Parent[i]].Back*q[i];
            if(ache>0)
            {
                float rock=(float)Math.Sin(moodFor*3.1f)*.5f+.5f;int sore=Lame>0?RThigh:LThigh,sound=Lame>0?LThigh:RThigh;Leg(sore,(face?18:58)+18*rock,(face?40:88)+14*rock,Lame*6);Leg(sound,(face?6:26)+8*(1-rock),(face?18:42)+10*rock,-Lame*6);
                aim[Belly]=Turn.About(0,(face?4:15)+4*rock)*Turn.About(1,Lame*6*rock);aim[Chest]=Turn.About(0,face?3:12);aim[Head]=face?Turn.About(0,-10)*Turn.About(1,-Lame*48):Turn.About(0,24+6*rock);
                // One hand goes to the thigh, the other holds the ground or the ribs.
                int arm=Lame>0?RUpper:LUpper,free=Lame>0?LUpper:RUpper;var knee=x[sore]-x[arm]+(q[sore]*axis[sore])*.05f;
                if(face){Point(arm,new Vector3(Lame*.9f,.25f,.75f),Lame,85);Point(free,new Vector3(-Lame*.9f,.15f,.7f),-Lame,80);}else{Point(arm,q[Chest].Back*knee,Lame,32);Point(free,new Vector3(Lame*.45f,-.7f,.65f),-Lame,95);}
            }
            float fastest=0;for(int i=0;i<Parts;i++)fastest=Math.Max(fastest,v[i].magnitude);if(fastest>3.2f&&pace.magnitude>1.2f){Turned(Mood.Fall);Asleep=false;return;}
            if(ache<=.05f&&pace.magnitude<.25f)calmFor+=dt;else if(pace.magnitude>.6f)calmFor=0;if(slump>0)calmFor=0;
            // Nothing goes on any more: the body rests, until something that moves comes near.
            bool moved=false;foreach(var s in solids)if(s.Speed.sqrMagnitude>.04f)moved=true;Asleep=!moved&&slump<=0&&moodFor>2.5f&&ache<=0&&(Asleep||fastest<.05f);
        }

        // ---- Up again ----

        private bool rises;
        private float riseFor,riseTime;
        private Vector3 riseHip,riseFrom,riseTo;
        private readonly Turn[] riseTurns=new Turn[TownPeople.Bones],riseStart=new Turn[TownPeople.Bones],riseEnd=new Turn[TownPeople.Bones];
        private Turn risePelvis;
        // Where the figure stands for the recording of getting up, once the body has come to lie as that begins.
        public TrafficVector Stand { get; private set; }
        public double Heading { get; private set; }
        // Turns over onto the front, if need be, and draws the hands in. After that the plain way up goes on.
        public void Rise()
        {
            if(rises)return;Take(ref now);riseFrom=now.Hip;Array.Copy(now.Turns,riseTurns,riseTurns.Length);bool front=(q[Pelvis]*Vector3.forward).y<.15f;
            var along=Level(x[Chest]-x[0],q[Pelvis]*Vector3.up);Heading=Math.Atan2(along.z,along.x);var face=Turn.About(1,90-Heading*180/Math.PI);
            var local=new Turn[TownPeople.Bones];all.Pose(Who,0,0,0,1,local,out var hip,TownPeople.Kind.Idle,true);var goal=face*(hip*Size);riseTo=new Vector3(riseFrom.x,goal.y,riseFrom.z);
            Stand=new TrafficVector(riseFrom.x-goal.x+originX,riseFrom.z-goal.z+originZ);
            for(int b=0;b<local.Length;b++){riseStart[b]=b==0?now.Turns[0]:now.Turns[TownPeople.Parent[b]].Back*now.Turns[b];riseEnd[b]=b==0?face*local[0]:local[b];}
            risePelvis=riseEnd[0]*riseStart[0].Back;riseHip=riseFrom;riseTime=front?.6f:1.25f;riseFor=0;rises=true;Turned(Mood.Rise);Asleep=false;Lying=1;
        }
        private void Raise(Func<double,double,double> ground,float dt)
        {
            riseFor=Math.Min(riseTime,riseFor+dt);float t=riseFor/riseTime,k=t*t*(3-2*t);
            // The legs are stretched first, then the body turns over them and the arms come after.
            float Part(float from,float to){float s=Math.Max(0,Math.Min(1,(t-from)/(to-from)));return s*s*(3-2*s);}float late=Part(.2f,1),legs=Part(0,.45f),turn=Part(riseTime>1?.18f:0,1);
            for(int b=0;b<riseTurns.Length;b++)riseTurns[b]=b==0?FromVector(Vector(risePelvis)*turn)*riseStart[0]:riseTurns[TownPeople.Parent[b]]*Turn.Blend(riseStart[b],riseEnd[b],b<=(int)Bone.Head?k:b>=(int)Bone.LeftThigh?legs:late);
            float floor=(float)ground(riseFrom.x+originX,riseFrom.z+originZ);riseHip=riseFrom+(new Vector3(riseTo.x,riseTo.y+floor,riseTo.z)-riseFrom)*k;
            // Nothing of it goes into the ground on the way.
            // An arm that passes under the body lifts it only a little.
            float high=0,arm=0;var at=new Vector3[TownPeople.Bones];for(int b=0;b<at.Length;b++){int up=TownPeople.Parent[b];at[b]=up<0?riseHip:at[up]+riseTurns[up]*(joints[b]-joints[up]);float deep=floor+Thick(b)*Size-at[b].y;if(b>=(int)Bone.LeftUpperArm&&b<=(int)Bone.RightHand)arm=Math.Max(arm,deep);else high=Math.Max(high,deep);}
            high=Math.Max(high,Math.Min(arm,high+.05f));
            riseHip.y+=high*(1-t*t*t*t*t*t);mass=riseHip;pace=default;Risen=riseFor>=riseTime;
        }
        private static float Thick(int b)=>b==0?.12f:b<=(int)Bone.Spine2?.12f:b==(int)Bone.Head?.09f:b==(int)Bone.LeftHand||b==(int)Bone.RightHand?.03f:b>=(int)Bone.LeftThigh?.05f:.045f;

        // Where whoever watches them should think they are: between the feet, and the way they lie or look.
        public TrafficVector Feet
        {
            get
            {
                if(rises)return Stand;var f=(Ankle(LFoot)+Ankle(RFoot))*.5f;if(Now==Mood.Reel){f=mass;}
                // A body curled up is no shorter than the one that will get up from there.
                else if(Now==Mood.Lie){var a=Level(x[Chest]-x[0],q[Pelvis]*Vector3.up);f=x[0]-a*(.85f*Size);}
                return new TrafficVector(f.x+originX,f.z+originZ);
            }
        }
        public double Way
        {get{if(rises)return Heading;var a=Now==Mood.Lie||Now==Mood.Fall&&Lying>.6?Level(x[Chest]-x[0],q[Pelvis]*Vector3.up):Ahead;return Math.Atan2(a.z,a.x);}}
        public TrafficVector Middle{get{var a=rises?riseHip:mass;return new TrafficVector(a.x+originX,a.z+originZ);}}
        public Vector3 Pace=>pace;
        public float Height=>rises?riseHip.y:x[0].y;
    }
}
