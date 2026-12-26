#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What moves in the larger places: doors of glass that slide apart for whoever comes near, and clerks who leave their counter.
    public sealed partial class CityView
    {
        private sealed class Slider{public SpatialCityVenues.Site Site;public int Door;public Transform[] Leaves=new Transform[2];public GameObject Root;public float Open;public Vector3 At,Along;public float Half;}
        private readonly Dictionary<int,Slider> sliders=new Dictionary<int,Slider>();
        private readonly List<int> goneSliders=new List<int>();
        private Mesh sliderGlass;
        // Where the player stands on foot; doors open for them.
        public Vector3? Walker;
        // The look of things in rooms, for goods and food.
        public Material RoomLook=>roomLook;
        public float SliderOpen(int site,int door)=>sliders.TryGetValue(site*8+door,out var s)?s.Open:0;
        private void ShowSliders(Vector3 eye,float seconds)
        {
            foreach(var s in SpatialCityVenues.All)
            {
                float dx=s.Middle.x-eye.x,dz=s.Middle.z-eye.z;if(dx*dx+dz*dz>FarRoom*FarRoom*1.4f)continue;
                for(int i=0;i<s.Design.Doors.Length;i++)if(s.Design.Doors[i].Glass&&!sliders.ContainsKey(s.Id*8+i))sliders.Add(s.Id*8+i,HangSlider(s,i));
            }
            foreach(var pair in sliders)
            {
                var s=pair.Value;float ex=s.At.x-eye.x,ez=s.At.z-eye.z;if(ex*ex+ez*ez>110*110){goneSliders.Add(pair.Key);continue;}
                bool wanted=false;if(Walker.HasValue){var d=Walker.Value-s.At;wanted=d.x*d.x+d.z*d.z<2.6f*2.6f&&Math.Abs(d.y)<2;}
                float to=Mathf.MoveTowards(s.Open,wanted?1:0,seconds*1.7f);if(to==s.Open&&seconds>0)continue;s.Open=to;float k=to*to*(3-2*to);
                for(int i=0;i<2;i++){float side=i==0?-1:1;s.Leaves[i].localPosition=s.Along*(side*s.Half*(.5f+.94f*k));}
            }
            foreach(int id in goneSliders){UnityEngine.Object.Destroy(sliders[id].Root);sliders.Remove(id);}goneSliders.Clear();
        }
        private Slider HangSlider(SpatialCityVenues.Site site,int door)
        {
            if(sliderGlass==null){var g=new MapBuilder();foreach(var way in new[]{Vector3.forward,Vector3.back})g.Quad(new Vector3(-.5f,.06f,0),new Vector3(-.5f,1,0),new Vector3(.5f,1,0),new Vector3(.5f,.06f,0),way);sliderGlass=Build(g.ToMesh());}
            var gap=site.Design.Doors[door];var s=new Slider{Site=site,Door=door,Half=gap.Half,At=site.At(gap.X,-.06f),Along=site.Right,Root=new GameObject("Sliding door")};s.Root.transform.SetParent(root.transform,false);s.Root.transform.localPosition=s.At;
            for(int i=0;i<2;i++)
            {
                var leaf=new GameObject("Leaf").transform;leaf.SetParent(s.Root.transform,false);leaf.localRotation=Quaternion.LookRotation(site.Out);s.Leaves[i]=leaf;leaf.localPosition=s.Along*((i==0?-1:1)*gap.Half*.5f);
                // The frame of a shop door is a metre wide; two of them fill the gap.
                var frame=Item("Frame",leaf,FrameMesh(site.Design.Frame),new[]{scenery.TryGetValue(SpatialCityScenery.Part.Storefront,out var paint)?paint:dark}).transform;frame.localPosition=new Vector3(-gap.Half*.5f,0,0);frame.localScale=new Vector3(gap.Half,gap.High/2.38f,1);
                if(scenery.TryGetValue(SpatialCityScenery.Part.ShopGlass,out var pane)){var glass=Item("Pane",leaf,sliderGlass,new[]{pane});glass.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;glass.transform.localScale=new Vector3(gap.Half*.92f,gap.High*.97f,1);}
            }
            return s;
        }

        // ---- Clerks on their way ----

        // Hand: where the right hand goes to, by the share of Reach.
        public struct Errand{public Vector3 At;public double Heading,Stride,Speed;public TownPeople.Kind Kind;public Vector3 Hand;public float Reach;}
        private readonly Dictionary<int,Errand> errands=new Dictionary<int,Errand>();
        public void SendGuest(int guest,Errand at)=>errands[guest]=at;
        public void FreeGuest(int guest){if(!errands.Remove(guest)||!guests.TryGetValue(guest,out var d))return;var g=SpatialCityScenery.Guests[guest];Stand(d,g.Position,g.Heading);}
        // The palm of the right hand of somebody who is drawn.
        public bool GuestPalm(int guest,out Vector3 palm)
        {
            palm=default;if(!guests.TryGetValue(guest,out var d))return false;Vector3 hand=d.Bones[(int)TownPeople.Bone.RightHand].position,elbow=d.Bones[(int)TownPeople.Bone.RightForearm].position;palm=root.transform.InverseTransformPoint(hand+(hand-elbow).normalized*.09f);return true;
        }
        // Bends the elbow until the hand is as far from the shoulder as its goal, then turns the arm there.
        private void ReachOut(DrawnPerson d,Vector3 goal,float share)
        {
            Transform upper=d.Bones[(int)TownPeople.Bone.RightUpperArm],fore=d.Bones[(int)TownPeople.Bone.RightForearm],hand=d.Bones[(int)TownPeople.Bone.RightHand];Quaternion from=upper.localRotation,bent=fore.localRotation;goal=root.transform.TransformPoint(goal);
            Vector3 p=upper.position,e=fore.position-p,f=hand.position-fore.position;float a=e.magnitude,b=f.magnitude,far=Mathf.Clamp((goal-p).magnitude,Mathf.Abs(a-b)+.02f,(a+b)*.985f);
            var axis=Vector3.Cross(e,f);if(axis.sqrMagnitude<1e-6f)axis=-d.Root.transform.right;float want=Mathf.Acos(Mathf.Clamp((far*far-a*a-b*b)/(2*a*b),-1,1))*Mathf.Rad2Deg;fore.rotation=Quaternion.AngleAxis(want-Vector3.Angle(e,f),axis.normalized)*fore.rotation;
            upper.rotation=Quaternion.FromToRotation(hand.position-p,goal-p)*upper.rotation;
            // The elbow hangs below the line from the shoulder to the hand.
            var line=(goal-p).normalized;Vector3 now=Vector3.ProjectOnPlane(fore.position-p,line),down=Vector3.ProjectOnPlane(Vector3.down,line);if(now.sqrMagnitude>1e-6f&&down.sqrMagnitude>1e-6f)upper.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(now,down,line),line)*upper.rotation;
            upper.localRotation=Quaternion.Slerp(from,upper.localRotation,share);fore.localRotation=Quaternion.Slerp(bent,fore.localRotation,share);
        }
        private static void Stand(DrawnPerson d,Vector3 at,double heading){d.Root.transform.localPosition=at;d.Root.transform.localRotation=Quaternion.LookRotation(new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading)));}
    }
}
#endif
