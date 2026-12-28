#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Pictures of people in the middle of what they do, wherever in the town that is.
    public sealed partial class RefinedSkinPreview
    {
        // -vector-render-city 5 -vector-render-city-people <folder> <name,name,...> [hour]
        private System.Collections.IEnumerator PeopleCheck(string folder,string names,double at)
        {
            System.Collections.IEnumerator Wait(float seconds){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(completed<end&&Time.unscaledTime<late)yield return null;}
            Application.runInBackground=true;System.IO.Directory.CreateDirectory(folder);menuCheckError=null;showDrivingHud=false;scriptedDrive=true;scriptedThrottle=0;scriptedBrake=1;gameSettings.Flow=TimeFlow.Still;
            for(float late=Time.unscaledTime+90;!CityMap&&Time.unscaledTime<late;)yield return null;MenuCheckRequire(CityMap,"A map");SetHour(at);cityLife.Hour=at;
            var asked=names.Split(',');bool Free(CityLife.Person p)=>p.Doing==CityLife.Doing.Walk&&p.Act==CityLife.Act.None&&!p.Within&&p.Velocity.Length>.4;var used=new HashSet<CityLife.Person>();
            CityLooks.Set Looks(CityLife.Person p)=>cityView.LooksOf(p);
            bool Is(CityLife.Person p,string name)
            {
                switch(name)
                {
                    case "ride":return p.Bike!=null&&p.Bike.On&&p.Velocity.Length>2.5&&Free(p);case "ridestop":return p.Bike!=null&&p.Bike.On&&p.Doing==CityLife.Doing.Wait;case "parked":return p.Bike!=null&&!p.Bike.On&&p.Within;case "run":return p.Runner&&p.Velocity.Length>2.3&&Free(p);
                    case "text":return cityView.KindOf(p)==TownPeople.Kind.Text&&!p.Within&&p.Bike==null&&p.Load!=CityLife.Load.Box&&p.Load!=CityLife.Load.Cup;case "call":return cityView.KindOf(p)==TownPeople.Kind.Phone&&!p.Within&&p.Bike==null&&p.Load!=CityLife.Load.Box&&p.Load!=CityLife.Load.Cup;
                    // Several at one kerb before a red figure.
                    case "queue":{if(p.Doing!=CityLife.Doing.Wait)return false;int n=0;foreach(var o in cityLife.People)if(o.Doing==CityLife.Doing.Wait&&(o.Position-p.Position).Length<5)n++;return n>=5;}
                    // Out of the lift of their house, or on the way through its door to work.
                    case "lobby":return p.Within&&!p.Upstairs&&(p.Aim==CityLife.Aim.Home||p.Aim==CityLife.Aim.Work)&&p.Velocity.Length>.4;case "leave":return !p.Within&&(p.Aim==CityLife.Aim.Home||p.Aim==CityLife.Aim.Work)&&p.HomeDoor.HasValue&&(p.Position-p.HomeDoor.Value).Length<1.6&&p.Velocity.Length>.4;
                    // Somebody lies there and another one has come to see.
                    case "fallen":{if(p.Doing!=CityLife.Doing.Down||p.Since<2)return false;foreach(var o in cityLife.People)if(o!=p&&!o.Within&&o.Doing==CityLife.Doing.Walk&&o.Velocity.Length<.2&&(o.Position-p.Position).Length<2.3)return true;return false;}
                    case "box":return p.Load==CityLife.Load.Box&&Free(p);case "pack":return p.Load==CityLife.Load.Pack&&Free(p);case "bag":return p.Load==CityLife.Load.Bag&&Free(p);case "cup":return p.Load==CityLife.Load.Cup&&Free(p);
                    case "eat":return p.Act==CityLife.Act.Table&&p.Seat>=1&&p.Eats&&p.Aim==CityLife.Aim.Meal;case "coffee":return p.Act==CityLife.Act.Table&&p.Seat>=1&&p.Aim==CityLife.Aim.Coffee;case "pub":return p.Act==CityLife.Act.Table&&p.Seat>=1&&p.Aim==CityLife.Aim.Pub;case "pair":return p.Act==CityLife.Act.Table&&p.Seat>=1&&p.With!=null&&p.With.Act==CityLife.Act.Table&&p.With.Seat>=1;
                    // A taxi called, the way into it, on the way, and out again.
                    case "hail":return cityLife.Waves(p);
                    case "taxiboard":return p.Cab?.Fare?.Now==CityLife.Ride_.Part.Boards&&p.Boarding<2.6&&p.Boarding>1.6;case "taxiride":return p.Cab?.Fare?.Now==CityLife.Ride_.Part.Rides&&p.Cab.Body.Speed>4;case "taxialight":return p.Cab?.Fare?.Now==CityLife.Ride_.Part.Alights&&p.Boarding>.7&&p.Boarding<1.6;
                    // Two who talk beside the way, somebody in the middle of a park, and somebody on the way to a car that stands there.
                    case "chat":return p.Act==CityLife.Act.Chat&&p.Settled&&p.Nook.HasValue&&p.Partner!=null;case "stroll":return p.Aim==CityLife.Aim.Stroll&&Free(p)&&SpatialCity.BlockAt(p.Position.X,p.Position.Z) is SpatialCity.Block green&&green.Use==SpatialCity.District.Park&&-SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>green.Walk+8;
                    case "fetch":return p.Ride!=null&&p.Ride.Left&&p.Boarding<0&&(p.Position-p.Ride.Body.Position).Length<5;case "getout":return p.Ride!=null&&p.Leaving&&p.Boarding>.7&&p.Boarding<1.8;
                    case "shelf":return p.Act==CityLife.Act.Browse;case "till":return p.Act==CityLife.Act.Serve;case "stairs":return p.Within&&p.Depth<-.8&&p.Act==CityLife.Act.None;case "await":return p.Act==CityLife.Act.Await;case "bench":return p.Act==CityLife.Act.Sit&&p.Seat>=1;case "drunk":return cityLife.Tipsy(p)&&Free(p);
                    case "door":return p.Haunt!=null&&p.Haunt.Aim!=CityLife.Aim.Metro&&(p.Position-p.Haunt.Door).Length<.6&&p.Act==CityLife.Act.None;
                    case "cap":return Free(p)&&Looks(p).Hat==CityLooks.Hat.Cap;case "beanie":return Free(p)&&Looks(p).Hat==CityLooks.Hat.Beanie;case "bucket":return Free(p)&&Looks(p).Hat==CityLooks.Hat.Bucket;case "brim":return Free(p)&&Looks(p).Hat==CityLooks.Hat.Brim;case "glasses":return Free(p)&&Looks(p).Glasses;case "phones":return Free(p)&&Looks(p).Headphones;case "backpack":return Free(p)&&Looks(p).Pack;case "parasol":return Free(p)&&Looks(p).Parasol&&p.Load==CityLife.Load.None;
                }
                return false;
            }
            foreach(string whole in asked)
            {
                // name, or name2 for another one of the same sort.
                string name=whole.TrimEnd('2','3','4');if(name=="crowd"){cityEye=new Vector3(-9.5f,3.4f,30);cityAim=new Vector3(-13,1.2f,50);cityFixed=true;cameraSnap=true;yield return Wait(2);yield return PlacePicture(folder,"people-"+whole);continue;}
                // The middle of the town from above, a minute later: how many are about at this hour.
                if(name=="street"){for(int k=0;k<2400;k++){cityLife.Step();if(k%200==199)yield return null;}cityEye=new Vector3(-2,30,-34);cityAim=new Vector3(0,0,8);cityFixed=true;cameraSnap=true;yield return Wait(2);yield return PlacePicture(folder,"people-"+whole);int n=0;foreach(var p in cityLife.People)if(p.Doing!=CityLife.Doing.Aboard&&p.Act!=CityLife.Act.Away&&p.Position.Length<175)n++;Debug.Log("VECTOR LAB PEOPLE | street | "+n+" within 175 m");continue;}
                CityLife.Person who=null;for(int k=0;k<26000&&who==null;k++){foreach(var p in cityLife.People)if((name=="fallen"||!used.Contains(p))&&Is(p,name)){who=p;break;}if(who!=null)break;
                    if(name=="fallen"&&k%500==0)foreach(var p in cityLife.People)if(Free(p)&&p.Bike==null&&p.Ride==null&&(whole.EndsWith("2",System.StringComparison.Ordinal)==(p.With!=null))&&p.Friend==null&&!used.Contains(p)&&SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)<-1){p.Doing=CityLife.Doing.Down;p.Since=0;p.Velocity=default;used.Add(p);break;}
                    for(int i=0;i<CityLife.TicksPerStep;i++)cityLife.Step();if(k%400==399)yield return null;}
                if(who==null){Debug.Log("VECTOR LAB PEOPLE | nobody for "+whole);MenuCheckRequire(false,"Somebody for "+whole);continue;}used.Add(who);
                var cab=name.StartsWith("taxi",System.StringComparison.Ordinal)?who.Cab:name=="getout"?who.Ride:null;
                void Look(float far,float round,float high)
                {
                    var q=who.Position;double heading=who.Heading;if(name=="parked"){q=who.Bike.At;heading=who.Bike.Heading;}else if(cab!=null){q=CityLife.Rear(cab);heading=cab.Body.Heading;round=round>0?-1.0f:-2.1f;}var foot=new Vector3((float)q.X,(float)SpatialCity.Height(q.X,q.Z,out _,out _)+(float)who.Depth,(float)q.Z);float a=(float)heading+round;
                    cityAim=foot+Vector3.up*(name=="parked"?.6f:who.Seat>.5?.85f:1.05f);cityEye=foot+new Vector3(Mathf.Cos(a)*far,high,Mathf.Sin(a)*far);cityFixed=true;cameraSnap=true;
                }
                bool head=name=="cap"||name=="beanie"||name=="bucket"||name=="brim"||name=="glasses"||name=="phones";bool wide=name=="queue";float reach=wide?7:name=="fallen"?4.4f:name=="pair"?3.6f:name=="hail"?4.2f:cab!=null?3.4f:head?1.25f:who.Within?1.9f:2.9f;
                float hold=Time.unscaledTime+1.6f;while(Time.unscaledTime<hold){Look(reach,name=="backpack"?2.5f:.75f,wide?3.6f:head?1.75f:1.6f);if(head)cityAim.y+=.55f;yield return null;}
                Debug.Log(FormattableString.Invariant($"VECTOR LAB PEOPLE | {whole} | {who.Act} {who.Aim} {who.Load} look {who.Look} at {who.Position.X:F1},{who.Position.Z:F1} depth {who.Depth:F2} seat {who.Seat:F2} within {who.Within} speed {who.Velocity.Length:F2}"));yield return PlacePicture(folder,"people-"+whole+"-a");
                hold=Time.unscaledTime+1.1f;while(Time.unscaledTime<hold){Look(reach,name=="backpack"?.6f:-1.45f,wide?4.5f:head?1.7f:1.3f);if(head)cityAim.y+=.55f;yield return null;}yield return PlacePicture(folder,"people-"+whole+"-b");
            }
            if(menuCheckError==null)Debug.Log("VECTOR LAB PEOPLE CHECK PASS");else Debug.LogError("VECTOR LAB PEOPLE CHECK FAIL | "+menuCheckError);
        }
    }
}
#endif
