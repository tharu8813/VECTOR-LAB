#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The player opens and shuts bonnet and boot by hand, standing at that end of the car.
    public sealed partial class RefinedSkinPreview
    {
        private const float LidReach=.85f;
        private readonly TownLids.Lid[] lids=new TownLids.Lid[2];
        private readonly float[] lidShare=new float[2];
        private readonly bool[] lidWant=new bool[2];
        private CarPanels lidsOf;
        private int lidNear=-1;
        // Seconds left to walk round a door that has just been opened, before its opening.
        private float lidSteps;
        private Vector3? lidHand;
        private static float LidEase(float t)=>t*t*(3-2*t);
        private void ReadyLids()
        {
            if(lidsOf==carPanels)return;lidsOf=carPanels;var model=carView.Model;float front=0;foreach(var v in model.Body.Vertices)front=Math.Max(front,v.z);
            EndTrunk();trunk.Fit(model,StoreLid);for(int i=0;i<2;i++){lidShare[i]=0;lidWant[i]=false;lids[i]=model.Panels.Length>i&&!model.Panels[i].Fixed?TownLids.Of(model.Panels[i],i==TownLids.Bonnet?front:model.Tail,-model.Shift.y):null;}
        }
        // Once a frame on foot. True when the key was for a lid.
        private bool UpdateLids(bool pressed)
        {
            lidNear=-1;if(TrunkBusy&&!InShop){footWish=default;footRun=false;return true;}if(!HasDriver||boardWay!=0||approach>0||foot.State!=FootPlayer.Doing.Upright||footWorld.OtherStorey||footWorld.Car.Velocity.Length>.3||fuelVisit.Busy||fuelVisit.Choosing||InShop||UnderRoof||sitShare>0||walkTo!=null)return false;ReadyLids();
            float best=LidReach;
            for(int i=0;i<2;i++)
            {
                if(lids[i]==null||carPanels[i]==CarPanels.State.Loose&&(i!=StoreLid||!HasGoods))continue;var p=LidPlace(i,lids[i].Furthest*LidEase(lidShare[i]));float far=(float)(p-foot.Position).Length;if(far<best){best=far;lidNear=i;}
            }
            // The flap of the tank may be nearer.
            if(lidNear>=0&&fuelAtFlap){var flap=FlapNow(out _);if((foot.Position-new TrafficVector(flap.x,flap.z)).Length<best)lidNear=-1;}
            if(lidNear<0||!pressed)return false;if(Stores(lidNear)){TrunkPanel();return true;}
            if(carPanels[lidNear]==CarPanels.State.Swinging&&lidShare[lidNear]<=0)lidShare[lidNear]=Mathf.Clamp(carPanels.Angle(lidNear)/lids[lidNear].Furthest,.02f,1);
            lidWant[lidNear]=!lidWant[lidNear];if(lidWant[lidNear])FootNoise(FootSound.Kind.Click,.5f);return true;
        }
        // Once a frame, whoever holds them.
        private void MoveLids(float dt)
        {
            lidHand=null;footView?.LeftHand(null);if(carPanels==null||carView==null){lidsOf=null;return;}ReadyLids();StepTrunk(dt);
            bool drives=footWorld!=null&&OnFoot?footWorld.Car.Velocity.Length>1.2:Mathf.Abs(DrivingForwardSpeed)>1.2f;
            for(int i=0;i<2;i++)
            {
                float before=lidShare[i];if(before<=0&&!lidWant[i]||lids[i]==null)continue;
                // Torn off, or the car was set back to how it was.
                if(carPanels[i]==CarPanels.State.Loose||before>.1f&&carPanels.Angle(i)<=0){lidShare[i]=0;lidWant[i]=false;carPanels.Prop(i,false);continue;}
                // Who drives off with it open hears it fall shut.
                if(drives)lidWant[i]=false;
                float share=lidShare[i]=Mathf.MoveTowards(before,lidWant[i]?1:0,dt/(float)TownLids.Seconds);float angle=lids[i].Furthest*LidEase(share);carPanels.Prop(i,share>0);carPanels.Work(i,angle);
                if(before>0&&share<=0)FootNoise(FootSound.Kind.Door,Mathf.Clamp01(.6f-CarDistance*.02f));
                if(share!=before)lidSteps=1.6f;if(!OnFoot||boardWay!=0)continue;carView.Cabin(out var at,out var turn);
                if(share==before){if(lids[i].Aside!=0&&lidSteps>0){lidSteps=footWish.Length>.2||ToStand(i,angle,dt)<.05f?0:lidSteps-dt;FaceLid(i,turn,dt);}continue;}
                // The hand goes with the edge, and whoever stands too near steps back.
                if((LidPlace(i,angle)-foot.Position).Length>1.6)continue;
                var edge=at+turn*lids[i].Turned(lids[i].Latch,angle);if((edge-new Vector3((float)foot.Position.X,edge.y,(float)foot.Position.Z)).magnitude<1.25f)lidHand=edge;
                FaceLid(i,turn,dt);
                ToStand(i,angle,dt);
            }
        }
        // Where one stands for it on the map, outside of what stops a person at the car.
        private TrafficVector LidPlace(int i,float angle)
        {var p=BoardPlace(lids[i].Stand(angle));for(int k=0;k<2;k++)if(FootWorld.Touch(footWorld.Car,p,FootPlayer.Radius+.01,out var normal,out double depth))p+=normal*depth;return p;}
        // Small steps to where one stands for it; gives back how far it still is.
        private float ToStand(int i,float angle,float dt)
        {
            var gap=LidPlace(i,angle)-foot.Position;float far=(float)gap.Length;if(far<.02f||foot.Speed>.3)return far;
            var by=gap*(Math.Min(far,dt*(lids[i].Aside==0?1.1:1.7))/far);if(footWorld.Free(foot.Position+by)){foot.Position+=by;foot.Before+=by;foot.Stride+=by.Length/TownPeople.Cycle(1);foot.StrideBefore=foot.Stride;}return far;
        }
        private void FaceLid(int i,Quaternion turn,float dt)
        {var way=turn*Vector3.forward*(i==TownLids.Bonnet?-1:1);double off=Math.IEEERemainder(Math.Atan2(way.z,way.x)-foot.Heading,2*Math.PI),step=Math.Max(-dt*4,Math.Min(dt*4,off));foot.Heading+=step;foot.HeadingBefore+=step;}
        private string LidText=>Stores(lidNear)?PlayerText("Lid.Use"):PlayerText("Lid."+(CarCatalog.Find(carView.Model.Name)?.EngineBehind==true?1-lidNear+2:lidNear)+(lidWant[lidNear]?".Shut":".Open"));
        private bool DrawLids(float w,float h){if(lidNear<0||lidNear>1||carView==null)return false;Prompt(w,h,LidText);return true;}

        // ---- For checks and pictures ----

        // Walks round the car to both ends, opens, looks, and shuts again.
        private System.Collections.IEnumerator LidCheck(string folder,string name)
        {
            System.Collections.IEnumerator Until(Func<bool> done,float seconds,string what){for(float end=Time.unscaledTime+seconds;!done()&&Time.unscaledTime<end;)yield return null;MenuCheckRequire(done(),what+" of "+name);}
            ReadyLids();footScript=(default,false);
            foreach(int i in new[]{TownLids.Bonnet,TownLids.Boot})
            {
                MenuCheckRequire(lids[i]!=null,"Opens "+i+" of "+name);if(lids[i]==null)continue;
                var p=BoardPlace(lids[i].Stand(0));foot.Position=foot.Before=p;carView.Cabin(out _,out var turn);var ahead=turn*Vector3.forward*(i==TownLids.Bonnet?-1:1);foot.Heading=foot.HeadingBefore=Math.Atan2(ahead.z,ahead.x);
                yield return Until(()=>lidNear==i,3,"The lid is offered: "+i);if(lidNear!=i)continue;placeScript=true;yield return Until(()=>lidWant[i],2,"The key opens "+i);
                Look(i,2.1f);yield return Until(()=>lidShare[i]>.55f,4,"Half way");yield return MenuCheckPicture(folder,name+"-lid"+i+"-1-hand");
                yield return Until(()=>lidShare[i]>=1,4,"Open");MenuCheckRequire(carPanels.Angle(i)>lids[i].Furthest*.98f,"Stays open "+i+" of "+name);foot.Position=foot.Before=BoardPlace(new Vector3(-2.3f,0,lids[i].Stand(0).z*.7f));
                Look(i,1.75f);yield return new WaitForSecondsRealtime(.4f);yield return MenuCheckPicture(folder,name+"-lid"+i+"-2-open");Look(i,0);yield return new WaitForSecondsRealtime(.3f);yield return MenuCheckPicture(folder,name+"-lid"+i+"-3-in");
                foot.Position=foot.Before=BoardPlace(lids[i].Stand(lids[i].Furthest));yield return Until(()=>lidNear==i,3,"At the open lid "+i);placeScript=true;yield return Until(()=>lidShare[i]<=0,5,"Shut "+i);MenuCheckRequire(carPanels[i]==CarPanels.State.Shut&&carPanels.Angle(i)==0,"Shut as before "+i+" of "+name);
            }
            void Look(int i,float aside)
            {
                carView.Cabin(out var at,out var turn);float g=-carView.Model.Shift.y,end=lids[i].End,way=Math.Sign(end);var eye=aside>0?new Vector3(aside*way,g+1.75f,end+way*2.3f):new Vector3(.25f,g+2.15f,end+way*.75f);var aim=aside>0?new Vector3(0,g+.85f,end-way*.6f):new Vector3(0,g+.55f,end-way*.55f);
                cityEye=transform.TransformPoint(at+turn*eye);cityAim=transform.TransformPoint(at+turn*aim);cityFixed=true;cameraSnap=true;
            }
        }
    }
}
#endif
