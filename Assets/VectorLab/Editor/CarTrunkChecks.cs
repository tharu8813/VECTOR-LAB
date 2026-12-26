#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Every car has room for things, each on the floor of its boot and none in another; what goes in comes out, also after a change of cars.
    public static class CarTrunkChecks
    {
        private static void Require(bool ok,string what){if(!ok){if(Environment.GetEnvironmentVariable("CARDBG")!=null)Console.WriteLine("!! "+what);else throw new InvalidOperationException("Trunk: "+what);}}
        // Bent down as far as for the boot of a saloon, the feet stay and both wrists come within the length of the fingers of something low in front.
        private static void Reach()
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));var pose=new FootPose(all,all.People[10]);var turns=new TownPeople.Turn[TownPeople.Bones];pose.Pose(0,0,1,0,turns,out var pelvis,false,TownPeople.Kind.Idle);pose.Feet(turns,pelvis,out var left,out var right);
            FootPose.Carry(turns,72,0,0);pose.Bow(turns,ref pelvis,72);pose.Feet(turns,pelvis,out var l,out var r);Require((l-left).magnitude<.06f&&(r-right).magnitude<.06f,"The feet stay: "+(l-left)+(r-right));
            foreach(bool other in new[]{false,true}){var aim=new Vector3(other?-.085f:.085f,.58f,.62f);pose.Hand(turns,pelvis,aim,1,other);var hand=pose.Joint(turns,pelvis,other?TownPeople.Bone.LeftHand:TownPeople.Bone.RightHand);Require((hand-aim).magnitude<.15f,"Reaches: "+(hand-aim));}
        }
        public static void Run()
        {
            var goods=new List<TownItem>();goods.AddRange(TownMenus.Burger);goods.AddRange(TownMenus.Fridge);goods.AddRange(TownMenus.Bakery);var kept=new CarTrunk();string text="";
            foreach(var kind in CarCatalog.All)
            {
                var car=CarCatalogChecks.Load(kind);int lid=kind.EngineBehind?TownLids.Bonnet:TownLids.Boot;kept.Fit(car,lid);var s=kept.Slots;text+=$" {kind.Name} {s.Length}";Require(s.Length>=3&&s.Length<=CarTrunk.Most,"Room in "+kind.Name+": "+s.Length);
                float end=car.Panels[lid].Latch.z,ground=-car.Shift.y;for(int i=0;i<s.Length;i++)
                {
                    float in_=Math.Abs(s[i].z-end);Require(in_<1.05f&&s[i].z*end>0&&s[i].y-ground>.2f&&s[i].y-ground<1.1f,"In the boot of "+kind.Name+": "+s[i]);
                    for(int k=0;k<i;k++)Require(Math.Abs(s[k].x-s[i].x)>.2f||Math.Abs(s[k].z-s[i].z)>.2f,"None in another: "+kind.Name);
                }
                Require(kept.Bare==(kind.Name=="Pickup"),"Only the bed is open: "+kind.Name);
                // Filled to the last place, and emptied in another order.
                var full=new CarTrunk();full.Fit(car,lid);var used=new HashSet<int>();int n=0;while(!full.Full){var t=full.Put(goods[n++%goods.Count]);Require(t!=null&&used.Add(t.Slot)&&t.Slot>=0,"A place of its own");}
                Require(n==s.Length&&full.Put(goods[0])==null,"No more than fits");while(n>0){var t=full.Take(full.Things[n/2].Item);Require(t!=null,"Comes out again");n--;}Require(full.Things.Count==0&&full.Take(goods[0])==null,"Empty");
            }
            // From a large car into a small one: nothing is lost, and the last things move up when there is room.
            var suv=CarCatalogChecks.Load(CarCatalog.Find("Van"));var small=CarCatalogChecks.Load(CarCatalog.Find("Compact"));var move=new CarTrunk();move.Fit(suv,1);while(!move.Full)move.Put(goods[move.Things.Count%goods.Count]);int all=move.Things.Count;move.Fit(small,1);Require(move.Things.Count==all,"Nothing lost");
            while(move.Things.Count>0){int without=0,placed=0;foreach(var t in move.Things)if(t.Slot<0)without++;else placed++;Require(placed==Math.Min(move.Slots.Length,move.Things.Count),"As many as fit are seen: "+placed+" with "+without+" waiting");TownItem next=null;foreach(var t in move.Things)if(t.Slot>=0)next=t.Item;move.Take(next);}
            // The way of a thing: without a jump, over the edge, and the same backwards.
            Vector3 side=new Vector3(-.24f,.86f,.06f),front=new Vector3(0,1,.36f),slot=new Vector3(.2f,.45f,1.1f),before=side;float fastest=0;
            for(int i=0;i<=200;i++){float t=i/200f;var p=TrunkMotion.Path(t,true,side,front,slot);fastest=Math.Max(fastest,(p-before).magnitude/(TrunkMotion.Long/200));before=p;Require((TrunkMotion.Path(1-t,false,side,front,slot)-p).magnitude<1e-4f,"The same way back");Require(TrunkMotion.Bend(t,true)>=0&&TrunkMotion.Bend(t,true)<=1,"Bends");}
            Require((before-slot).magnitude<1e-4f&&fastest<4.5f,"Calm hands: "+fastest+" m/s");Require(TrunkMotion.Bend(0,true)==0&&TrunkMotion.Bend(1,true)==0&&TrunkMotion.Bend(TrunkMotion.Grip,true)>.99f,"Upright, down, upright");
            Reach();
            Console.WriteLine("VECTOR LAB CAR TRUNK PASS |"+text+FormattableString.Invariant($" | {fastest:F1} m/s"));
        }
    }
}
#endif
