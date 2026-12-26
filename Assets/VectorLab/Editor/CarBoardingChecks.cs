using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // The driver in the seat, and the way in and out.
    public static class CarBoardingChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Boarding: "+m);}
        public static void Run()
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));var car=CarModel.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/Cars/Resources/Gourami.bytes"));
            var who=all.People[10];var way=new CarBoarding(all,who,car.Panels[2]);var local=new TownPeople.Turn[TownPeople.Bones];
            Vector3 At(TownPeople.Bone b,Vector3 pelvis)=>TownPeople.Reach(who,local,pelvis,b,out _);
            way.Pose(0,0,0,0,local,out var hip);var head=At(TownPeople.Bone.Head,hip);float hands=way.HandMiss;
            {string j="";foreach(var b in new[]{TownPeople.Bone.Pelvis,TownPeople.Bone.LeftThigh,TownPeople.Bone.LeftCalf,TownPeople.Bone.LeftFoot,TownPeople.Bone.Head,TownPeople.Bone.LeftUpperArm,TownPeople.Bone.LeftForearm,TownPeople.Bone.LeftHand}){var q=who.Joints[(int)b];var a=At(b,hip);j+=F($"\n{b} rest {q.x:F2} {q.y:F2} {q.z:F2} seated {a.x:F2} {a.y:F2} {a.z:F2}");}float top=0;foreach(var v in who.Shapes[0].Vertices)top=Math.Max(top,v.y);Debug.Log(F($"JOINTS tall {top:F2} hands {hands:F2}")+j);}
            for(int s=-400;s<=400;s+=40){way.Pose(0,s,0,0,local,out hip);hands=Math.Max(hands,way.HandMiss);}
            string text=F($"head {head.x:F2} {head.y:F2} {head.z:F2}, hands off {hands*100:F1} cm");float slide=0,miss=0,fastest=0,roof=9,hand=0;Vector3 l0=default,r0=default,p0=default,h0=default;double when=0,missed=0,low=0;
            for(int i=0;i<=CarBoarding.End*60;i++)
            {
                double t=i/60.0;way.Pose(t,0,0,0,local,out hip);Vector3 l=At(TownPeople.Bone.LeftFoot,hip),r=At(TownPeople.Bone.RightFoot,hip),h=At(TownPeople.Bone.Head,hip),w=At(TownPeople.Bone.LeftHand,hip);
                if(i>0)
                {
                    if(way.Stands(true,t)&&way.Stands(true,t-1/60.0))slide=Math.Max(slide,(l-l0).magnitude);if(way.Stands(false,t)&&way.Stands(false,t-1/60.0))slide=Math.Max(slide,(r-r0).magnitude);
                    float v=(hip-p0).magnitude*60;if(v>fastest){fastest=v;when=t;}hand=Math.Max(hand,(w-h0).magnitude*60);
                }
                if(way.FootMiss>miss){miss=way.FootMiss;missed=t;}
                // From the joint of the head to the top of it.
                if(h.x>-.74f){float free=CarBoarding.Ceiling(h)-h.y;if(free<roof){roof=free;low=t;}}
                l0=l;r0=r;p0=hip;h0=w;
            }
            text+=F($" | standing feet slide {slide*100:F1} cm, miss {miss*100:F1} cm at {missed:F2} s | hip up to {fastest:F2} m/s at {when:F2} s, hand {hand:F1} m/s | room under the roof {roof*100:F0} cm at {low:F2} s");
            Require(Math.Abs(head.x-CarView_DriverEye.x)<.06f&&head.y>.98f&&head.y<1.10f&&Math.Abs(head.z-CarView_DriverEye.z)<.16f,"Sits at the wheel: "+text);
            Require(hands<.05f,"Hands on the wheel: "+text);Require(miss<.03f&&slide<.012f,"Feet: "+text);Require(fastest<1.7f&&hand<3.5f,"Not hasty: "+text);Require(roof>-.012f,"Head under the roof: "+text);
            // The finger tips of a hand that holds the door from inside stay on their side of its skin.
            void Fingers(Vector3 wrist,TownPeople.Bone bone,GripHand grip,double t)
            {
                TownPeople.Reach(who,local,hip,bone,out var turned);var tip=wrist+turned*grip.Along*.17f;float angle=CarBoarding.Door(t);
                // Back to where the door is shut.
                var shut=way.OnDoor(tip,-angle);Require(shut.x>-.85f,F($"Fingers through the door at {t:F2} s: {shut}"));
            }
            // Both ways: neither the head nor a hand jumps, and the hands get where they work.
            foreach(double entering in new[]{0.0,1})
            {
                Vector3 a=default,b=default,c=default;float headMost=0,handMost=0;double headAt=0,handAt=0;float opens=9,sits=9,takes=9,shuts=9;
                for(int i=0;i<=CarBoarding.End*120;i++)
                {
                    double t=i/120.0;way.Pose(t,0,0,0,local,out hip,default,default,entering);Vector3 h=At(TownPeople.Bone.Head,hip),l=At(TownPeople.Bone.LeftHand,hip),r=At(TownPeople.Bone.RightHand,hip);float door=CarBoarding.Door(t);
                    if(i>0){float pace=120*(float)CarBoarding.Pace(t),v=(h-a).magnitude*pace,w=Math.Max((l-b).magnitude,(r-c).magnitude)*pace;if(v>headMost){headMost=v;headAt=t;}if(w>handMost){handMost=w;handAt=t;}}
                    if(t>.5&&t<1)opens=Math.Min(opens,(l-way.OnDoor(CarBoarding.Handle,door)).magnitude);if(t>1.4&&t<1.6)sits=Math.Min(sits,(l-CarBoarding.Seat).magnitude);if(t>1.2&&t<1.7)takes=Math.Min(takes,(r-way.OnDoor(CarBoarding.Handle,door)).magnitude);
                    if(t>.5&&t<.95)Fingers(l,TownPeople.Bone.LeftHand,way.LeftGrip,t);if(t>1.25&&t<1.7)Fingers(r,TownPeople.Bone.RightHand,way.RightGrip,t);
                    if(t>2.6&&t<3.05)shuts=Math.Min(shuts,entering>0?(r-way.OnDoor(CarBoarding.Outer,door)).magnitude:Math.Min((l-way.OnDoor(CarBoarding.Edge,door)).magnitude,(r-way.OnDoor(CarBoarding.Edge,door)).magnitude));a=h;b=l;c=r;
                }
                text+=F($" | {(entering>0?"in":"out")}: head up to {headMost:F1} m/s at {headAt:F2} s, hands {handMost:F1} at {handAt:F2} s, off the handle {opens*100:F0}, seat {sits*100:F0}, door {takes*100:F0}, outside {shuts*100:F0} cm");
                Require(headMost<2.4f&&handMost<4.2f,"No jump: "+text);Require(opens<.03f&&sits<.05f&&takes<.03f&&shuts<.06f,"The hands reach the door and the seat: "+text);
            }
            // With the seat all the way forward or back the body goes along and the hands stay on the wheel.
            foreach(int e in new[]{-1,1})
            {
                var place=new DriverSeat{Slide=e*DriverSeat.MostSlide,Height=e<0?DriverSeat.Lowest:DriverSeat.Highest,Lean=e<0?DriverSeat.MostLean:DriverSeat.LeastLean};
                way.Pose(0,0,0,0,local,out hip,place);Vector3 h=At(TownPeople.Bone.Head,hip),eye=place.Eye;text+=F($" | seat {(e<0?"back":"front")}: eyes {eye.y-h.y:F2} above and {eye.z-h.z:F2} ahead of the neck, hands off {way.HandMiss*100:F1} cm, feet {way.FootMiss*100:F1} cm");
                Require(eye.z-h.z<.17f&&eye.z-h.z>-.05f&&eye.y-h.y>-.02f&&eye.y-h.y<.16f,"The body goes with the seat: "+text);Require(way.HandMiss<.06f&&way.FootMiss<.06f,"Reaches wheel and pedals: "+text);
            }
            // The hand on the lever in every gear, and thrown about by the car the hands and feet stay where they belong.
            for(int gate=0;gate<4;gate++)
            {
                var knob=CarCabin.LeverFoot+new Vector3(0,.10f,(1.5f-gate)*CarCabin.LeverStep);way.Pose(0,0,0,0,local,out hip,default,new DriverBody{Lever=1,Knob=knob});
                float off=(At(TownPeople.Bone.RightHand,hip)-knob).magnitude;if(gate==0)text+=F($" | wrist {off*100:F0} cm from the knob");Require(off>.06f&&off<.13f,"On the lever: "+text);
            }
            way.Pose(0,0,0,0,local,out hip);var still=At(TownPeople.Bone.Head,hip);
            foreach(var thrown in new[]{new DriverBody{Side=5.5f},new DriverBody{Side=-5.5f},new DriverBody{Ahead=3.9f},new DriverBody{Look=-58},new DriverBody{Look=34,Down=5}})
            {
                way.Pose(0,0,0,0,local,out hip,default,thrown);var moved=At(TownPeople.Bone.Head,hip)-still;
                Require(way.HandMiss<.04f&&way.FootMiss<.02f&&moved.magnitude<.075f&&CarBoarding.Ceiling(still+moved)-(still+moved).y>-.02f,F($"Thrown {thrown.Side} {thrown.Ahead}: head by {moved}, hands off {way.HandMiss}"));
                Require(thrown.Side==0||moved.x*thrown.Side>.05f,"To the outside "+moved);Require(thrown.Ahead<=0||moved.z>.01f,"Nods when braking "+moved);
            }
            Habits();text+=" | "+Turning(way,local);
            // Ends as they stand on foot.
            var stand=new TownPeople.Turn[TownPeople.Bones];all.Pose(who,0,0,0,0,stand,out var up);way.Pose(CarBoarding.End,0,0,0,local,out hip);
            foreach(TownPeople.Bone b in Enum.GetValues(typeof(TownPeople.Bone))){float d=(At(b,hip)-CarBoarding.Beside-TownPeople.Reach(who,stand,up,b,out _)).magnitude;Require(d<.02f,"Ends standing, "+b+" off by "+d);}
            Require(CarBoarding.Door(0)==0&&CarBoarding.Door(1.3)>.8f&&CarBoarding.Door(CarBoarding.End)==0,"Door");
            Debug.Log("VECTOR LAB CAR BOARDING PASS | "+text);
        }
        // From lock to lock and back the hands go round with the wheel, one always on it, and both end at their places.
        private static string Turning(CarBoarding way,TownPeople.Turn[] local)
        {
            const double dt=1/60.0;float worst=0;double slips=0,most=0;int lifts=0;bool up=false;
            foreach(double speed in new[]{120.0,300,585})
            {
                var hands=new WheelHands();double wheel=0,l=0,r=0;
                foreach(double goal in new[]{450.0,-450,0})
                    for(int hold=0;hold<150;)
                    {
                        double by=Math.Max(-speed*dt,Math.Min(speed*dt,goal-wheel));wheel+=by;if(by==0)hold++;hands.Step(dt,wheel);
                        Require(hands.LeftOff==0||hands.RightOff==0,"One hand stays on the wheel");way.Pose(0,wheel,0,0,local,out _,default,new DriverBody{Hands=hands});worst=Math.Max(worst,way.HandMiss);
                        double slip=Math.Min(hands.LeftOff>0?999:Math.Abs(hands.Left-l-by),hands.RightOff>0?999:Math.Abs(hands.Right-r-by));if(slip<900&&by!=0){slips+=slip;most+=Math.Abs(by);}
                        if(hands.LeftOff+hands.RightOff>0!=up){up=!up;if(up)lifts++;}l=hands.Left;r=hands.Right;
                    }
                Require(Math.Abs(hands.Left)<35&&Math.Abs(hands.Right)<35,F($"Back at their places: {hands.Left:F0} {hands.Right:F0}"));
            }
            string text=F($"lock to lock: hands taken off {lifts} times, slip {slips/most*100:F0} % of the way, off by {worst*100:F1} cm");
            Require(worst<.06f&&slips/most<.12&&lifts>20,text);return text;
        }
        private static void Habits()
        {
            const float dt=1/60f;Vector3 right=new Vector3(1,0,0),ahead=Vector3.forward;
            // Sixteen metres a second, then the brakes, then a bend to the right.
            var h=new DriverHabits();DriverBody b=default;float turned=0,turnedBack=0;for(int i=0;i<60*14;i++){b=h.Step(dt,ahead*16,right,ahead,0,3);turned=Math.Max(turned,b.Look);turnedBack=Math.Min(turnedBack,b.Look);}
            Require(Math.Abs(b.Side)<.05f&&Math.Abs(b.Ahead)<.05f&&turned>25&&turnedBack<-20,F($"Looks into both mirrors {turned} {turnedBack}"));
            float v=16;for(int i=0;i<60;i++){v-=6*dt;b=h.Step(dt,ahead*v,right,ahead,0,3);}Require(b.Ahead>2&&b.Ahead<5,"Thrown forwards by the brakes "+b.Ahead);
            double angle=0;for(int i=0;i<90;i++){angle+=.5*dt;var f=new Vector3((float)Math.Sin(angle),0,(float)Math.Cos(angle));b=h.Step(dt,f*10,new Vector3(f.z,0,-f.x),f,9,3);}
            Require(b.Side<-2&&b.Side>-6.5f&&b.Look<-5,F($"To the outside of a bend to the right {b.Side}, looks {b.Look}"));
            // A new gear: the lever waits for the hand, and the hand goes back.
            h.Step(dt,Vector3.zero,right,ahead,0,1);Require(!h.LeverTaken,"The lever waits");float most=0;for(int i=0;i<70;i++){b=h.Step(dt,Vector3.zero,right,ahead,0,1);most=Math.Max(most,b.Lever);if(i==24)Require(h.LeverTaken,"Taken");}
            Require(most>.99f&&b.Lever==0,"The hand on the lever "+most+" "+b.Lever);for(int i=0;i<90;i++)b=h.Step(dt,ahead*-2,right,ahead,0,1);Require(b.Look<-50,"Over the shoulder in reverse "+b.Look);
        }
        private static readonly Vector3 CarView_DriverEye=new Vector3(-.36f,1.11f,-.12f);
    }
}
