#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using UnityEngine;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // Drivers park, get out, do something, and come back to their own car.
    public static class TownDriverChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Town drivers: "+what);}
        // Whoever stands beside a car sees its driver down to the chest: nothing of the car but its glass lies between.
        public static void Seen()
        {
            var fleet=TownFleet.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/Fleet/Fleet.bytes"));int looked=0;string hidden="";
            for(int model=0;model<TownFleet.Models.Length;model++)
            {
                if(model==TownFleet.Sport||model==TownFleet.Saloon||model==TownFleet.Bus)continue;var entry=fleet.Find(TownFleet.Models[model].Name);var shift=TownFleet.Seat(model);var clock=System.Diagnostics.Stopwatch.StartNew();var hollow=TownCabin.Hollow(entry.Body);int was=entry.Body.Indices[(int)TownCar.Look.Dark].Length/3,left=hollow.Indices[(int)TownCar.Look.Dark].Length/3;Console.WriteLine($"{TownFleet.Models[model].Name}: {entry.Body.Triangles} triangles, dark {was} to {left}, {clock.ElapsedMilliseconds} ms");Require(left<was,"Something is taken out");var cabin=TownCabin.Of(hollow,shift);
                // Head, neck, and the shoulder next to the door.
                foreach(var goal in new[]{new Vector3(-.37f,1.12f,-.16f),new Vector3(-.37f,.98f,-.16f),new Vector3(-.50f,.86f,-.14f)})
                {
                    var to=goal+shift;var eye=new Vector3(-2.5f,to.y+.55f,to.z+.7f);looked++;
                    void Try(string part,Vector3[] v,int[] list){for(int t=0;t<list.Length;t+=3){float at=Hit(eye,to-eye,v[list[t]],v[list[t+1]],v[list[t+2]]);if(at>0&&at<.98f){var p=eye+(to-eye)*at;hidden+=FormattableString.Invariant($"\n  {TownFleet.Models[model].Name} {goal.y:F2} {part} at {p.x:F2} {p.y:F2} {p.z:F2}");return;}}}
                    for(int k=0;k<TownCar.Looks;k++)if(k!=(int)TownCar.Look.Glass&&k!=(int)TownCar.Look.Paint){Try("shell "+(TownCar.Look)k,cabin.Shell.Vertices,cabin.Shell.Indices[k]);Try("door "+(TownCar.Look)k,cabin.Door.Vertices,cabin.Door.Indices[k]);}
                    Try("lining",cabin.Lining.Vertices,cabin.Lining.High);Try("door lining",cabin.DoorLining.Vertices,cabin.DoorLining.High);Try("seats",cabin.Seats.Vertices,cabin.Seats.High);
                }
            }
            // Behind them, for a guest: with that door open the way from the kerb to the seat is free, and the door is one.
            for(int model=0;model<TownFleet.Models.Length;model++)
            {
                if(!CityLife.TakesGuests(model)||model==TownFleet.Saloon)continue;var entry=fleet.Find(TownFleet.Models[model].Name);var shift=TownFleet.Seat(model);var hollow=TownCabin.Hollow(entry.Body);var cabin=TownCabin.Of(hollow,shift);cabin.CutRear(hollow);var d=cabin.RearDoor;Vector3 low=new Vector3(9,9,9),top=low*-1;foreach(var v in d.Vertices){low=new Vector3(Math.Min(low.x,v.x),Math.Min(low.y,v.y),Math.Min(low.z,v.z));top=new Vector3(Math.Max(top.x,v.x),Math.Max(top.y,v.y),Math.Max(top.z,v.z));}
                Console.WriteLine(FormattableString.Invariant($"{TownFleet.Models[model].Name}: rear door {d.Triangles} triangles, x {low.x:F2} to {top.x:F2}, y {low.y:F2} to {top.y:F2}, z {low.z:F2} to {top.z:F2}, hinge {cabin.RearHinge.x:F2} {cabin.RearHinge.z:F2}, wheel {hollow.Hubs?[2].z:F2} {hollow.Radius:F2}, last glass {cabin.Back:F2}"));
                Require(d.Indices[(int)TownCar.Look.Glass].Length>0&&top.z-low.z>.7f&&top.z-low.z<1.4f&&low.x>.4f,TownFleet.Models[model].Name+" has no real door behind");
                foreach(var goal in new[]{new Vector3(.37f,1.05f,-.16f),new Vector3(.45f,.80f,-.10f),new Vector3(.45f,.55f,.10f)})
                {
                    var to=goal+new Vector3(-shift.x,shift.y,shift.z+CityLife.RearSeat);var eye=new Vector3(2.4f,to.y+.25f,to.z+(cabin.RearHinge.z-.45f-to.z)*.7f);looked++;foreach(var (part,v,lists) in new[]{("rear shell",cabin.RearShell.Vertices,cabin.RearShell.Indices),("rear lining",cabin.RearLining.Vertices,new[]{cabin.RearLining.High})})for(int k=0;k<lists.Length;k++)for(int t=0;t<lists[k].Length;t+=3){float at=Hit(eye,to-eye,v[lists[k][t]],v[lists[k][t+1]],v[lists[k][t+2]]);if(at>0&&at<.98f){var p=eye+(to-eye)*at;hidden+=FormattableString.Invariant($"\n  {TownFleet.Models[model].Name} guest {goal.y:F2} {part} {k} at {p.x:F2} {p.y:F2} {p.z:F2}");break;}}
                }
            }
            Console.WriteLine("SEEN "+hidden);Require(hidden=="","Hidden behind the car:"+hidden);Console.WriteLine($"VECTOR LAB DRIVERS SEEN PASS | {looked} looks");
        }
        // Where a line meets the front of a triangle, as a share of its length; less than 0 where it does not.
        private static float Hit(Vector3 from,Vector3 way,Vector3 a,Vector3 b,Vector3 c)
        {
            Vector3 e=b-a,f=c-a,p=Vector3.Cross(way,f);float d=Vector3.Dot(e,p);if(Math.Abs(d)<1e-9f)return -1;var o=from-a;float u=Vector3.Dot(o,p)/d;if(u<0||u>1)return -1;
            var q=Vector3.Cross(o,e);float v=Vector3.Dot(way,q)/d;if(v<0||u+v>1)return -1;return Vector3.Dot(Vector3.Cross(e,f),way)<0?Vector3.Dot(f,q)/d:-1;
        }
        public static void Trips()
        {
            Seen();
            var life=new CityLife();life.Player.Position=new TrafficVector(6000,-6000);int most=0,down=0,longest=0,opened=0;double widest=0;double far=0,minutes=14;
            var out_=new int[life.Cars.Count];var from=new TrafficVector[life.Cars.Count];
            for(int i=0;i<minutes*60/CityLife.Dt;i++)
            {
                life.Step();int now=0;
                for(int k=0;k<life.Cars.Count;k++)
                {
                    var car=life.Cars[k];
                    // Bonnet and boot are open only while somebody stands there, and never on the road.
                    for(int s=0;s<2;s++)if(car.Lid[s]>0)
                    {
                        Require(car.Loose||car.Body.Speed<.1,"Nobody drives with an open lid");if(car.LidBefore[s]<=0)opened++;
                        if(car.Lid[s]>=1&&car.Out!=null&&CityLife.Room(car,s,1)>0){var to=car.Out.Position-car.Body.Position;double end=Math.Abs(TrafficVector.Dot(to,TrafficVector.FromAngle(car.Body.Heading)))-car.Body.Length*.5;widest=Math.Max(widest,end);Require(end>.3&&end<1.4,"They stand at the end of the car: "+end);}
                    }
                    if(car.Out==null){out_[k]=0;continue;}
                    now++;if(out_[k]++==0)from[k]=car.Body.Position;
                    if(!car.Loose)Require((car.Body.Position-from[k]).Length<.7,"No car drives off without its driver");
                    Require(car.Out.Ride==car,"Each to their own car");longest=Math.Max(longest,out_[k]);
                    if(car.Out.Doing==CityLife.Doing.Down)down++;
                    if(car.Out.Boarding<0){Require(car.Empty,"The seat is empty");far=Math.Max(far,(car.Out.Position-car.Body.Position).Length);}
                }
                most=Math.Max(most,now);
            }
            string what=$"{minutes} minutes: {life.Trips} trips, {life.Returns} back at the wheel, at most {most} at once, up to {far:F0} m away, longest {longest*CityLife.Dt:F0} s, {life.Parkings} parked, {life.Fillings} filled up, {life.Yards} into a car park, {life.Loadings} times to the boot and {life.Looks} under the bonnet, {opened} lids opened, {down} knocked over, {life.World.Collisions} collisions";
            Console.WriteLine("DRIVERS "+what);
            Require(life.Trips>=12&&life.Returns>=life.Trips-most-1&&far>15,"They go somewhere and come back");Require(down==0,"Nobody is run over");Require(life.Yards>0,"Somebody uses the car parks");// Some walk over several streets to eat and back again.
            Require(longest*CityLife.Dt<840,"Nobody is lost");Require(life.Loadings>=3&&life.Looks>=1&&opened>=life.Looks,"They use boot and bonnet");
            Console.WriteLine("VECTOR LAB TOWN DRIVERS PASS | "+what);
        }
    }
}
#endif
