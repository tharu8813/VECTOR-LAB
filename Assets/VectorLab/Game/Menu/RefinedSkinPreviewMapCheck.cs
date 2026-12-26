#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The large map worked with a pretended pad, with pictures.
    public sealed partial class RefinedSkinPreview
    {
        private System.Collections.IEnumerator MapCheck(string folder)
        {
            var spare=new XInputPads.State();
            System.Collections.IEnumerator Hold(float seconds,int buttons=0,float lx=0,float ly=0,float nearer=0,float further=0)
            {
                xinputPads.Pretend=new XInputPads.State{Buttons=(ushort)buttons,Lx=(short)(lx*32767),Ly=(short)(-ly*32767),RightTrigger=(byte)(nearer*255),LeftTrigger=(byte)(further*255)};
                float end=Time.unscaledTime+seconds;int frames=0;do{yield return null;if(BigOpenNow)ReadBigMap(Time.unscaledDeltaTime,PressedPadButton());frames++;}while(Time.unscaledTime<end||frames<3);
            }
            System.Collections.IEnumerator Push(int button){yield return Hold(.05f,button);yield return Hold(.05f);}
            System.Collections.IEnumerator Over(Vector2 at){bigCentre+=at-BigAt(bigRing);yield return Hold(.5f);}
            const int a=0x1000,b=0x2000,x=0x4000;
            guideWish="Tower";for(float late=Time.unscaledTime+9;!Guiding&&Time.unscaledTime<late;)yield return null;MenuCheckRequire(Guiding,"A way to the tower");yield return PlacePicture(folder,"map-01-small");
            menuReady=true;menu=new GameMenu(gameSettings,this);menuCheck=true;xinputPads.Pretend=spare;yield return null;OpenTownMap();MenuCheckRequire(BigOpenNow&&!touchHeld,"The map opens over the whole screen");
            yield return Hold(.4f);menuPadUsed=true;yield return PlacePicture(folder,"map-02-open");
            var ring=bigRing;var centre=bigCentre;yield return Hold(.12f,lx:1);MenuCheckRequire(bigRing.x>ring.x+20&&(bigCentre-centre).magnitude<1,"The stick moves the ring: "+(bigRing.x-ring.x));yield return Hold(1,lx:1);MenuCheckRequire(bigCentre.x>centre.x+100,"At the side the map goes along");
            var under=BigAt(bigRing);yield return Hold(3,further:1);MenuCheckRequire(bigMetres>BigFar*.98f,"The left trigger shows everything: "+bigMetres);yield return PlacePicture(folder,"map-03-all");
            yield return Hold(.1f);var kept=BigAt(bigRing);yield return Hold(.5f,nearer:1);MenuCheckRequire(bigMetres<BigFar*.7f&&(BigAt(bigRing)-kept).magnitude<8,"The right trigger comes nearer to what is under the ring: "+(BigAt(bigRing)-kept).magnitude+" from "+under);
            foreach(string id in new[]{"Hospital","Metro","Korean","Tower"})
            {
                MapSpot s=null;foreach(var q in Spots())if(q.Id==id&&(s==null||(q.At-bigCentre).sqrMagnitude<(s.At-bigCentre).sqrMagnitude))s=q;MenuCheckRequire(s!=null,"On the map: "+id);if(s==null)continue;
                bigWanted=.9f;yield return Hold(.4f);yield return Over(s.At+new Vector2(5,4));MenuCheckRequire(bigOn==s&&s.Grown==1,id+" grows under the ring, not "+bigOn?.Id);yield return PlacePicture(folder,"map-04-"+id);
                if(id=="Hospital"||id=="Tower"){yield return Push(a);MenuCheckRequire(Guiding&&(guide.Goal-s.Goal).Length<25,"A leads to "+id);}
            }
            yield return Over(new Vector2(30,60));for(int i=0;i<30&&(bigOn!=null||!bigRoadThere||(bigRoad-BigAt(bigRing)).magnitude<35);i++)yield return Over(BigAt(bigRing)+new Vector2(13,9));
            MenuCheckRequire(bigOn==null&&bigRoadThere,"A road beside the ring");yield return PlacePicture(folder,"map-05-road");yield return Push(a);var goal=new Vector2((float)guide.Goal.X,(float)guide.Goal.Z);MenuCheckRequire(Guiding&&(goal-bigRoad).magnitude<12,"A leads to the road: "+(goal-bigRoad).magnitude);
            yield return PlacePicture(folder,"map-06-goal");yield return Over(goal);if(bigOn==null){yield return PlacePicture(folder,"map-07-again");yield return Push(a);MenuCheckRequire(!Guiding,"Pressed again it stops");}
            yield return Push(x);MenuCheckRequire(bigList,"The list");yield return PlacePicture(folder,"map-08-list");menu.Point(3);yield return Push(a);MenuCheckRequire(Guiding&&!bigList&&BigOpenNow,"Led from the list");yield return Hold(.5f);yield return PlacePicture(folder,"map-09-from-list");
            double slow=0;int n=0;for(;n<120;n++){yield return Hold(0,lx:n%40<20?.8f:-.8f);slow+=Time.unscaledDeltaTime;}Debug.Log(FormattableString.Invariant($"VECTOR LAB MAP CHECK | {Spots().Count} places, {slow/n*1000:F2} ms a frame"));
            yield return Push(b);MenuCheckRequire(!menu.Open,"B goes back to the road");yield return null;xinputPads.Pretend=null;menuCheck=false;menuPadUsed=false;yield return PlacePicture(folder,"map-10-small");
            // The names on the signs: the second and later of a kind, and a petrol station.
            showDrivingHud=false;cityFixed=true;foreach(var v in SpatialCityVenues.All)
            {
                if(v.Number!=1||v.Sort!=SpatialCityVenues.Sort.Hospital&&v.Sort!=SpatialCityVenues.Sort.Korean&&v.Sort!=SpatialCityVenues.Sort.Market&&v.Sort!=SpatialCityVenues.Sort.Bank)continue;
                float wide=v.HallWide,back=Mathf.Clamp(wide*.75f+4,13,26);var from=v.At(wide*.8f,-v.Design.Setback-back*.8f);var to=v.At(wide*.5f,0);cityEye=new Vector3(from.x,3.4f,from.z);cityAim=new Vector3(to.x,4,to.z);yield return Hold(3);yield return PlacePicture(folder,"map-11-"+v.Sort);
            }
            {var site=SpatialCityStation.Sites[0];cityEye=new Vector3((float)site.Edge+4,2.4f,(float)site.Middle+4);cityAim=new Vector3((float)site.Edge-10,4.6f,(float)site.Middle+3);yield return Hold(3);yield return PlacePicture(folder,"map-12-fuel");}
            xinputPads.Pretend=null;cityFixed=false;
        }
    }
}
#endif
