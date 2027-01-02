#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The leaves of the ticket gates and the doors of the closets, which swing for passengers and for the player.
    public sealed partial class RefinedSkinPreview
    {
        private readonly GameObject[] gateLeaves=new GameObject[ShopRooms.GateLanes*2];
        private readonly StaticBoxContact[] flapBoxes=new StaticBoxContact[ShopRooms.GateLanes];
        private readonly float[] gateOpen=new float[ShopRooms.GateLanes];private readonly int[] gateWay=new int[ShopRooms.GateLanes];
        private int gatePlayer=-1,gatePlayerWay;
        private sealed class Closet{public Vector3 At;public GameObject Door;public StaticBoxContact Box;public float Open=1;}
        private readonly List<Closet> closets=new List<Closet>();
        private Mesh gateMesh,closetMesh;
        private Indoor gatesOf;
        private void ForgetGates(){for(int i=0;i<gateLeaves.Length;i++)gateLeaves[i]=null;closets.Clear();gatesOf=null;gatePlayer=-1;if(gateMesh!=null)Destroy(gateMesh);gateMesh=null;if(closetMesh!=null)Destroy(closetMesh);closetMesh=null;}
        // All shut, in the station the player has come into.
        private void CloseGates()
        {
            var r=indoor.Rooms[0];indoor.Shut.Clear();gatePlayer=-1;if(gatesOf==indoor){foreach(var b in flapBoxes)indoor.Shut.Add(b);foreach(var c in closets)if(c.Open<.5f)indoor.Shut.Add(c.Box);return;}
            gatesOf=indoor;if(gateMesh==null)
            {
                // Pale panes in frames of steel with a red light, a metre long: the lane says how wide they are.
                var b=new Inks();b.Box(47,-.022f,.022f,.10f,.93f,-.03f,.03f);b.Box(43,-.012f,.012f,.90f,.925f,.03f,1);b.Box(43,-.012f,.012f,.28f,.305f,.03f,1);b.Box(43,-.012f,.012f,.305f,.90f,.965f,1);b.Box(52,-.006f,.006f,.305f,.90f,.03f,.965f);b.Glow(16,-.0085f,.0085f,.60f,.66f,.24f,.80f,1.6f);gateMesh=b.Make("Gate leaf");
                b=new Inks();b.Box(10,-.016f,.016f,.14f,1.98f,0,.74f);foreach(float s in new[]{-1f,1f}){b.Box(43,s*.030f-.014f,s*.030f+.014f,1.0f,1.03f,.60f,.70f);b.Box(43,s*.018f-.003f,s*.018f+.003f,.96f,1.07f,.63f,.69f);}closetMesh=b.Make("Closet door");
            }
            for(int i=0;i<ShopRooms.GateLanes;i++)
            {
                float z=ShopRooms.GateLane(i),half=ShopRooms.GateRoom(i);flapBoxes[i]=Across(r.At(ShopRooms.GateX,z),r.Into,half,1.1f);indoor.Shut.Add(flapBoxes[i]);gateOpen[i]=0;
                for(int s=0;s<2;s++){int k=i*2+s;if(gateLeaves[k]==null)gateLeaves[k]=RoomThing("Gate leaf",gateMesh);var t=gateLeaves[k].transform;t.localPosition=r.At(ShopRooms.GateX,z+(s==0?-half:half));t.localScale=new Vector3(1,1,half-.012f);t.localRotation=Quaternion.LookRotation(r.Into*(s==0?1:-1));}
            }
            foreach(var c in closets)if(c.Door!=null)Destroy(c.Door);closets.Clear();foreach(var t in indoor.Things)
            {
                if(t.Room!=0||t.What!=ShopRooms.Use.Toilet)continue;r.Local(t.At.x,t.At.z,out float x,out _);var c=new Closet{At=r.At(x-.37f,1.575f),Door=RoomThing("Closet door",closetMesh),Box=Across(r.At(x,1.575f),r.Right,.37f,2)};c.Door.transform.localPosition=c.At;closets.Add(c);Swing(c,r);
            }
        }
        private static StaticBoxContact Across(Vector3 at,Vector3 along,float half,float high){float x=Mathf.Abs(along.x)*half+.05f,z=Mathf.Abs(along.z)*half+.05f;return new StaticBoxContact(new Vector3(at.x-x,at.y,at.z-z),new Vector3(at.x+x,at.y+high,at.z+z));}
        private static void Swing(Closet c,Indoor.Room r){float a=c.Open*c.Open*(3-2*c.Open)*1.42f;c.Door.transform.localRotation=Quaternion.LookRotation(r.Right*Mathf.Cos(a)-r.Into*Mathf.Sin(a));}
        // Once a frame in a station: leaves give way to whoever holds a card to the reader and fall shut behind them.
        private void StepGates(int stop)
        {
            if(metroLife==null||gatesOf!=indoor||gateLeaves[0]==null)return;var r=indoor.Rooms[0];float dt=Time.deltaTime;
            for(int i=0;i<ShopRooms.GateLanes;i++)
            {
                int way=gatePlayer==i?gatePlayerWay:metroLife.AtGate(stop,i);if(way!=0&&gateOpen[i]<=.02f)gateWay[i]=way;float before=gateOpen[i];// The cards of the others, fainter from further away.
                if(way!=0&&before<=0&&gatePlayer!=i&&OnFoot&&inRoom==0){var ear=r.At(ShopRooms.GateX,ShopRooms.GateLane(i));float off=new Vector2((float)foot.Position.X-ear.x,(float)foot.Position.Z-ear.z).magnitude;TrainNoise(TrainSounds.Noise.Gate,.34f/(1+off*off/30));}gateOpen[i]=Mathf.MoveTowards(before,way!=0?1:0,dt*(way!=0?4.2f:2.6f));if(gateOpen[i]==before)continue;
                float a=gateOpen[i]*gateOpen[i]*(3-2*gateOpen[i])*1.5f;var on=r.Right*-gateWay[i];for(int s=0;s<2;s++)gateLeaves[i*2+s].transform.localRotation=Quaternion.LookRotation(r.Into*((s==0?1:-1)*Mathf.Cos(a))+on*Mathf.Sin(a));
            }
            for(int i=0;i<closets.Count;i++)
            {
                var c=closets[i];bool shut=metroLife.Closed(stop,i);float before=c.Open;c.Open=Mathf.MoveTowards(before,shut?0:1,dt*1.4f);if(c.Open!=before)Swing(c,r);bool solid=indoor.Shut.Contains(c.Box);if(shut&&!solid)indoor.Shut.Add(c.Box);else if(!shut&&solid)indoor.Shut.Remove(c.Box);
            }
            // Nobody sits down on somebody's lap.
            int room=-1,n=0;foreach(var t in indoor.Things){if(t.Room!=room){room=t.Room;n=0;}if(t.What==ShopRooms.Use.Seat&&room>=0&&t!=seatOn)t.Taken=metroLife.Used(stop,room,n);n++;}
        }
        private void Gate(Indoor.Thing t,bool inwards)
        {
            if(inwards&&!ticket)
            {
                if(transitCard<Fare){Toast(UiIcon.Warning,transitCard<0?Say("승차권이나 교통카드가 필요합니다","You need a ticket or a transit card"):Say("교통카드 잔액이 부족합니다 · ","Not enough on your card · ")+Won(transitCard));TrainNoise(TrainSounds.Noise.Refused,.30f);return;}
                transitCard-=Fare;ticket=true;ticketUsed=false;Toast(UiIcon.Mark,Say("교통카드 ","Transit card ")+Won(Fare)+Say("  ·  잔액 ","  ·  left ")+Won(transitCard));
            }
            var r=indoor.Rooms[0];int k=Mathf.Clamp(t.Arg,0,ShopRooms.GateLanes-1);indoor.Shut.Remove(flapBoxes[k]);gatePlayer=k;gatePlayerWay=inwards?1:-1;reachFor=.4f;TrainNoise(TrainSounds.Noise.Gate,.42f);var over=r.At(ShopRooms.GateX+(inwards?-1.25f:1.25f),ShopRooms.GateLane(k));var face=r.Turn(inwards?Vector3.left:Vector3.right);
            WalkAlong(face,()=>{if(inwards)ticketUsed=true;else{ticket=false;ticketUsed=false;}gatePlayer=-1;if(!indoor.Shut.Contains(flapBoxes[k]))indoor.Shut.Add(flapBoxes[k]);},over);
        }
    }
}
#endif
