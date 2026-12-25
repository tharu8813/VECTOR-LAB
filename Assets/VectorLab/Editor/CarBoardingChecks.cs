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
                if(h.x>-.70f){float free=1.30f-.095f*Math.Abs(h.x)*(h.x<-.4f?1:0)-(h.y+.19f);if(free<roof){roof=free;low=t;}}
                l0=l;r0=r;p0=hip;h0=w;
            }
            text+=F($" | standing feet slide {slide*100:F1} cm, miss {miss*100:F1} cm at {missed:F2} s | hip up to {fastest:F2} m/s at {when:F2} s, hand {hand:F1} m/s | room under the roof {roof*100:F0} cm at {low:F2} s");
            Require(Math.Abs(head.x-CarView_DriverEye.x)<.06f&&head.y>.98f&&head.y<1.10f&&Math.Abs(head.z-CarView_DriverEye.z)<.16f,"Sits at the wheel: "+text);
            Require(hands<.05f,"Hands on the wheel: "+text);Require(miss<.03f&&slide<.012f,"Feet: "+text);Require(fastest<1.7f&&hand<3.5f,"Not hasty: "+text);Require(roof>-.04f,"Head under the roof: "+text);
            // With the seat all the way forward or back the body goes along and the hands stay on the wheel.
            foreach(int e in new[]{-1,1})
            {
                var place=new DriverSeat{Slide=e*DriverSeat.MostSlide,Height=e<0?DriverSeat.Lowest:DriverSeat.Highest,Lean=e<0?DriverSeat.MostLean:DriverSeat.LeastLean};
                way.Pose(0,0,0,0,local,out hip,place);Vector3 h=At(TownPeople.Bone.Head,hip),eye=place.Eye;text+=F($" | seat {(e<0?"back":"front")}: eyes {eye.y-h.y:F2} above and {eye.z-h.z:F2} ahead of the neck, hands off {way.HandMiss*100:F1} cm, feet {way.FootMiss*100:F1} cm");
                Require(eye.z-h.z<.17f&&eye.z-h.z>-.05f&&eye.y-h.y>-.02f&&eye.y-h.y<.16f,"The body goes with the seat: "+text);Require(way.HandMiss<.06f&&way.FootMiss<.06f,"Reaches wheel and pedals: "+text);
            }
            // Ends as they stand on foot.
            var stand=new TownPeople.Turn[TownPeople.Bones];all.Pose(who,0,0,0,0,stand,out var up);way.Pose(CarBoarding.End,0,0,0,local,out hip);
            foreach(TownPeople.Bone b in Enum.GetValues(typeof(TownPeople.Bone))){float d=(At(b,hip)-CarBoarding.Beside-TownPeople.Reach(who,stand,up,b,out _)).magnitude;Require(d<.02f,"Ends standing, "+b+" off by "+d);}
            Require(CarBoarding.Door(0)==0&&CarBoarding.Door(1.3)>.8f&&CarBoarding.Door(CarBoarding.End)==0,"Door");
            Debug.Log("VECTOR LAB CAR BOARDING PASS | "+text);
        }
        private static readonly Vector3 CarView_DriverEye=new Vector3(-.36f,1.11f,-.12f);
    }
}
