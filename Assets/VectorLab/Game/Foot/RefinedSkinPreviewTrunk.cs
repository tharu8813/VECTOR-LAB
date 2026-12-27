#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // The player lays what they bought into the boot and takes it out again, one thing after the other with both hands.
    public sealed partial class RefinedSkinPreview
    {
        private readonly CarTrunk trunk=new CarTrunk();
        private sealed class Move{public CarTrunk.Thing Thing;public bool Putting;public Vector3 Slot;}
        private readonly Queue<Move> trunkMoves=new Queue<Move>();
        private readonly Dictionary<CarTrunk.Thing,GameObject> trunkShown=new Dictionary<CarTrunk.Thing,GameObject>();
        private readonly List<CarTrunk.Thing> trunkGone=new List<CarTrunk.Thing>();
        // Walking up to it comes first, but not for ever.
        private float trunkTime,trunkWaits;
        private bool trunkShuts;
        private int StoreLid=>carView!=null&&CarCatalog.Find(carView.Model.Name)?.EngineBehind==true?TownLids.Bonnet:TownLids.Boot;
        private bool TrunkBusy=>trunkMoves.Count>0;
        private bool HasGoods=>CityActive&&trunk.Slots.Length>0&&(bag.Count>0||trunk.Things.Count>0);
        // An open boot is there to be used as long as there is something to put in or to take.
        private bool Stores(int lid)=>lid==StoreLid&&HasGoods&&(carPanels[lid]==CarPanels.State.Loose||lidWant[lid]&&lidShare[lid]>=1);

        private void TrunkPanel()
        {
            Panel(Say("트렁크","Boot"),()=>
            {
                // The same things together, with how many there are.
                void Offer(List<TownItem> from,bool putting)
                {
                    var seen=new List<TownItem>();foreach(var i in from)if(!seen.Contains(i)&&seen.Count<9)
                    {seen.Add(i);var item=i;int n=0;foreach(var q in from)if(q==i)n++;Button(i.Name(PlayerKorean)+(n>1?" ×"+n:""),putting?Say("넣기","Put in"):Say("꺼내기","Take out"),()=>Shift(item,putting));}
                }
                var inside=new List<TownItem>();foreach(var t in trunk.Things)inside.Add(t.Item);
                Offer(bag,true);if(bag.Count>1)Button(Say("모두 넣기","All in"),"×"+bag.Count,()=>{foreach(var i in bag.ToArray())if(!Shift(i,true))break;});
                Offer(inside,false);if(inside.Count>1)Button(Say("모두 꺼내기","All out"),"×"+inside.Count,()=>{foreach(var i in inside)Shift(i,false);});
                if(carPanels!=null&&carPanels[StoreLid]!=CarPanels.State.Loose)Button(PlayerText("Lid."+(StoreLid==TownLids.Bonnet?3:1)+".Shut"),"",()=>{trunkShuts=true;ClosePanel();});
                Line(Say("가방 ","Bag ")+bag.Count,Say("트렁크 ","Boot ")+inside.Count+" / "+trunk.Slots.Length);Close(Say("그만","Done"));
            });
        }
        // What belongs where is settled at once; the hands follow.
        private bool Shift(TownItem item,bool putting)
        {
            if(putting)
            {
                if(trunk.Full){Toast(UiIcon.Mark,Say("트렁크가 가득 찼습니다","The boot is full"));return false;}
                if(!bag.Remove(item))return false;if(umbrellaUsed==item)umbrellaUsed=null;var t=trunk.Put(item);trunkMoves.Enqueue(new Move{Thing=t,Putting=true,Slot=trunk.Slots[t.Slot]});return true;
            }
            var out_=trunk.Take(item);if(out_==null)return false;bag.Add(item);trunkMoves.Enqueue(new Move{Thing=out_,Slot=trunk.Slots[Math.Max(0,out_.Slot)]});return true;
        }
        private void EndTrunk(){trunkMoves.Clear();trunkTime=trunkWaits=0;trunkShuts=false;if(footView!=null){footView.LeftHand(null);footView.Stoop=0;}}
        // Once a frame, before the figure is drawn.
        private void StepTrunk(float dt)
        {
            int lid=StoreLid;carView.Cabin(out var at,out var turn);
            if(TrunkBusy&&(!OnFoot||footView==null||foot.State!=FootPlayer.Doing.Upright||footWorld.Car.Velocity.Length>.6))EndTrunk();
            if(trunkShuts&&!TrunkBusy){trunkShuts=false;lidWant[lid]=false;}
            CarTrunk.Thing moving=null;
            if(TrunkBusy)
            {
                // More things to go are handed over faster.
                var m=trunkMoves.Peek();moving=m.Thing;FaceLid(lid,turn,dt);trunkWaits=ToStand(lid,carPanels[lid]==CarPanels.State.Loose?0:lids[lid].Furthest,dt)>.10f?trunkWaits+dt:9;if(trunkTime<=0&&trunkWaits<1.3f)dt=0;float before=trunkTime;trunkTime+=dt/TrunkMotion.Long*(trunkMoves.Count>2?1.5f:1);float t=trunkTime,put=m.Putting?TrunkMotion.Grip:1-TrunkMotion.Grip;
                if(before<put&&t>=put)FootNoise(FootSound.Kind.Soft,.30f);
                var slot=at+turn*m.Slot;var p=TrunkMotion.Path(t,m.Putting,footView.InFront(new Vector3(-.24f,.86f,.06f)),footView.InFront(new Vector3(0,1.00f,.36f)),slot);float bend=TrunkMotion.Bend(t,m.Putting);
                var feet=footView.InFront(Vector3.zero);float far=new Vector2(slot.x-feet.x,slot.z-feet.z).magnitude;
                // The lower and the further away, the deeper they bend.
                footView.Stoop=Mathf.Clamp(22+(1.05f-(slot.y-feet.y))*62+(far-.60f)*80,16,80)*bend;
                if(TrunkMotion.Reaches(t,m.Putting)){var side=footView.InFront(Vector3.right)-footView.InFront(Vector3.zero);lidHand=p+side*.085f+Vector3.up*.055f;footView.LeftHand(p-side*.085f+Vector3.up*.055f);}
                var g=Shown(m.Thing);if(g!=null){bool seen=t<1&&TrunkMotion.Seen(t,m.Putting);if(g.activeSelf!=seen)g.SetActive(seen);g.transform.localPosition=p;g.transform.localRotation=Quaternion.LookRotation(turn*Vector3.forward,turn*Vector3.up);}
                if(t>=1){trunkMoves.Dequeue();trunkTime=trunkWaits=0;if(!TrunkBusy)footView.Stoop=0;}
            }
            // What stands on the floor is seen while it is open; what waits to be carried is not there yet or not gone yet.
            bool open=CityActive&&(trunk.Bare||lidShare[lid]>.02f||carPanels[lid]!=CarPanels.State.Shut);
            foreach(var t in trunk.Things){if(t==moving)continue;bool waits=false;foreach(var m in trunkMoves)waits|=m.Thing==t;Stand(t,open&&!waits&&t.Slot>=0,t.Slot);}
            foreach(var m in trunkMoves)if(!m.Putting&&m.Thing!=moving)Stand(m.Thing,open,m.Thing.Slot);
            trunkGone.Clear();foreach(var t in trunkShown.Keys){bool kept=t==moving||trunk.Things.Contains(t);foreach(var m in trunkMoves)kept|=m.Thing==t;if(!kept)trunkGone.Add(t);}
            foreach(var t in trunkGone){if(trunkShown[t]!=null)Destroy(trunkShown[t]);trunkShown.Remove(t);}
            void Stand(CarTrunk.Thing t,bool seen,int slot)
            {
                if(!seen){if(trunkShown.TryGetValue(t,out var old)&&old!=null&&old.activeSelf)old.SetActive(false);return;}
                var g=Shown(t);if(g==null||slot<0||slot>=trunk.Slots.Length)return;if(!g.activeSelf)g.SetActive(true);g.transform.localPosition=at+turn*trunk.Slots[slot];g.transform.localRotation=turn;
            }
        }
        private GameObject Shown(CarTrunk.Thing t){if(!CityActive)return null;if(!trunkShown.TryGetValue(t,out var g)||g==null)trunkShown[t]=g=RoomThing("In the boot",FoodMesh(t.Item.Shape));return g;}

        // ---- For checks and pictures ----

        // Puts three things in, one after the other, looks at them, drives nothing, and takes them out again.
        private System.Collections.IEnumerator TrunkCheck(string folder,string name)
        {
            System.Collections.IEnumerator Until(Func<bool> done,float seconds,string what){for(float end=Time.unscaledTime+seconds;!done()&&Time.unscaledTime<end;)yield return null;MenuCheckRequire(done(),what+" of "+name);}
            int Row(string text){for(int i=0;i<choices.Count;i++)if(choices[i].Value==text||choices[i].Name==text)return i;return -1;}
            showDrivingHud=true;bag.Clear();trunk.Things.Clear();foreach(var i in new[]{TownMenus.Burger[0],TownMenus.Fridge[0],TownMenus.Fridge[1]})bag.Add(i);int lid=StoreLid;
            MenuCheckRequire(trunk.Slots.Length>=3,"Room in the boot of "+name+": "+trunk.Slots.Length);if(lids[lid]==null||trunk.Slots.Length<3)yield break;
            foot.Position=foot.Before=BoardPlace(lids[lid].Stand(0));footScript=(default,false);yield return Until(()=>lidNear==lid,3,"At the boot");placeScript=true;yield return Until(()=>lidShare[lid]>=1,5,"Open");
            yield return Until(()=>lidNear==lid&&Stores(lid),3,"Offers to load");placeScript=true;yield return Until(()=>InShop,2,"The panel");Look(2.1f,2.2f,1.6f);yield return MenuCheckPicture(folder,name+"-trunk-1-panel");
            choice=Row(Say("넣기","Put in"));placeScript=true;yield return Until(()=>TrunkBusy,2,"Puts in");yield return Until(()=>trunkTime>.30f,3,"Lifts");yield return MenuCheckPicture(folder,name+"-trunk-2-lift");yield return Until(()=>trunkTime>.59f,3,"Lays");yield return MenuCheckPicture(folder,name+"-trunk-3-lay");
            yield return Until(()=>!TrunkBusy,4,"Laid");MenuCheckRequire(bag.Count==2&&trunk.Things.Count==1,"One inside "+name);
            choice=Row(Say("모두 넣기","All in"));MenuCheckRequire(choice>=0,"All in");placeScript=true;yield return Until(()=>TrunkBusy,2,"Puts the rest in");yield return Until(()=>!TrunkBusy,9,"All laid");MenuCheckRequire(bag.Count==0&&trunk.Things.Count==3,"Three inside "+name);
            Look(.35f,.55f,1.95f);yield return new WaitForSecondsRealtime(.4f);yield return MenuCheckPicture(folder,name+"-trunk-4-inside");Look(2.1f,2.2f,1.6f);
            // Shut and open again: it is all still there.
            choice=Row(PlayerText("Lid."+(lid==0?3:1)+".Shut"));placeScript=true;yield return Until(()=>lidShare[lid]<=0,5,"Shut");int seen=0;foreach(var g in trunkShown.Values)if(g!=null&&g.activeSelf)seen++;MenuCheckRequire(seen==(trunk.Bare?3:0),"Hidden when shut "+name+": "+seen);
            yield return Until(()=>lidNear==lid,3,"At the boot again");placeScript=true;yield return Until(()=>lidShare[lid]>=1&&Stores(lid),5,"Open again");placeScript=true;yield return Until(()=>InShop,2,"The panel again");
            choice=Row(Say("꺼내기","Take out"));placeScript=true;yield return Until(()=>TrunkBusy,2,"Takes out");yield return Until(()=>trunkTime>.62f,3,"Lifts it out");yield return MenuCheckPicture(folder,name+"-trunk-5-out");yield return Until(()=>!TrunkBusy,4,"Out");
            choice=Row(Say("모두 꺼내기","All out"));placeScript=true;yield return Until(()=>bag.Count==3,3,"All back in the bag");yield return Until(()=>!TrunkBusy&&trunk.Things.Count==0&&trunkShown.Count==0,8,"Empty");choice=choices.Count-1;placeScript=true;yield return Until(()=>!InShop,2,"Done");bag.Clear();
            Debug.Log("VECTOR LAB TRUNK | "+name+": "+trunk.Slots.Length+" places");
            void Look(float aside,float back,float high)
            {
                carView.Cabin(out var at,out var turn);float g=-carView.Model.Shift.y,end=lids[lid].End,way=Math.Sign(end);cityEye=transform.TransformPoint(at+turn*new Vector3(aside*way,g+high,end+way*back*.45f));cityAim=transform.TransformPoint(at+turn*new Vector3(0,g+.75f,end-way*.15f));cityFixed=true;cameraSnap=true;
            }
        }
    }
}
#endif
