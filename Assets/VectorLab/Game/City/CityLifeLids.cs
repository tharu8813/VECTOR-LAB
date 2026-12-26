using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The drivers of the town use what opens in front and behind: shopping goes into the boot, some take something out of it
    // before they go, and now and then somebody looks after the oil at the pump or at the kerb.
    public sealed partial class CityLife
    {
        public sealed partial class Car
        {
            // How far bonnet (0) and boot (1) are open, 0 to 1.
            public readonly double[] Lid=new double[2],LidBefore=new double[2];
            // Something lies in the boot.
            public bool Load;
        }
        public sealed partial class Person
        {
            // A bag in the hand; and whether they come to take one out.
            public bool Carries;
            internal bool Buys,Fetches,Handled;
            // 0 with the arm at the side, 1 with the bag on the floor of the boot.
            public double Lays;
        }
        public int Loadings{get;private set;}
        public int Looks{get;private set;}
        private const double ShutAhead=TownLids.Seconds+.35;
        private static bool AtLid(Act act)=>act==Act.Boot||act==Act.Bonnet;
        // The sports car is drawn without an inside.
        private static bool Opens(Car car)=>car.Model!=TownFleet.Sport&&!car.Crumpled&&car.Dents.Count==0;

        // Metres one keeps from the end of the car while the lid is open that far. Those with an upright one step back until it has passed the head.
        public static double Room(Car car,int lid,double share)
        {
            const double near=.52;if(lid==TownLids.Bonnet)return near;var k=TownFleet.Models[car.Model];double hinge=k.Back+k.Length*.5;if(hinge>.75)return near;
            double a=share*share*(3-2*share)*1.75,long_=k.High*.6,y=k.High-.08-long_*Math.Cos(a);return y<1.85?Math.Max(near,Math.Min(1.25,long_*Math.Sin(a)-Math.Max(.1,hinge)+.30)):near;
        }
        private Goal AtBoot(Car car,double stay)=>new Goal{P=At(car,0,-car.Body.Length*.5-.95),OnRoad=true,Do=Act.Boot,Facing=car.Body.Heading,Stay=stay};
        private void UnderBonnet(Person p,Car car,bool fromLeft)
        {
            double side=(car.Body.Width*.5+.60)*(fromLeft?-1:1),ahead=car.Body.Length*.5+.80;p.Path.Add(new Goal{P=At(car,side,ahead-.35),OnRoad=true});
            p.Path.Add(new Goal{P=At(car,0,ahead),OnRoad=true,Do=Act.Bonnet,Facing=car.Body.Heading+Math.PI,Stay=trips.Range(9,17)});p.Path.Add(new Goal{P=At(car,-car.Body.Width*.5-.60,ahead-.35),OnRoad=true});
        }
        // Room to stand in front of it.
        private bool FreeAhead(Car car)
        {
            var at=At(car,0,car.Body.Length*.5+1);foreach(var o in Cars)if(o!=car&&(o.Body.Position-at).Length<o.Body.Length*.5+1.1)return false;return (Player.Position-at).Length>3.6;
        }
        // One step beside an open lid.
        private void Works(Person p,bool over)
        {
            var car=p.Ride;if(car==null||car.Loose){End(p);return;}int i=p.Act==Act.Boot?TownLids.Boot:TownLids.Bonnet;double way=i==TownLids.Boot?-1:1,open=car.Lid[i];
            var to=At(car,0,way*(car.Body.Length*.5+Room(car,i,open)))-p.Position;double d=to.Length,most=Dt*1.1;p.Velocity=default;if(d>.01){p.Position+=d>most?to*(most/d):to;p.Stride+=Math.Min(d,most)/TownPeople.Cycle(1);}
            Turn(p,p.Facing);double left=p.ActUntil-World.Time;double lay=i==TownLids.Boot&&open>=1?Math.Max(0,1-Math.Abs(left-ShutAhead-1.1)/.95):0;p.Lays=lay*lay*(3-2*lay);
            if(i==TownLids.Boot&&open>=1&&!p.Handled&&left<ShutAhead+1.1){p.Handled=true;if(p.Fetches){p.Fetches=false;p.Carries=true;car.Load=false;Loadings++;}else if(p.Carries){p.Carries=false;p.Load=Load.None;car.Load=true;Loadings++;}}
            if(over){p.Lays=0;End(p);}
        }
        // For pictures: whoever is out of their car goes to work at it at once.
        public bool Send(Person p,bool boot)
        {
            var car=p.Ride;if(car==null||p.Boarding>=0||p.Act!=Act.None||!Opens(car)||p.Path.Count==0)return false;var goal=AtBoot(car,11);if(!boot){goal.P=At(car,0,car.Body.Length*.5+.8);goal.Do=Act.Bonnet;goal.Facing+=Math.PI;}p.Position=p.Before=goal.P;p.Heading=p.HeadingBefore=goal.Facing;p.Carries=boot;p.Fetches=false;p.Path.Insert(0,goal);return true;
        }
        // Follows the hands of whoever stands there. Left alone it falls shut.
        private void MoveLids()
        {
            foreach(var car in Cars)for(int i=0;i<2;i++)
            {
                double now=car.LidBefore[i]=car.Lid[i];var who=car.Out;bool held=who!=null&&who.Act==(i==TownLids.Boot?Act.Boot:Act.Bonnet)&&World.Time<who.ActUntil-ShutAhead&&(now>0||Math.Abs(Math.IEEERemainder(who.Heading-who.Facing,2*Math.PI))<.35);
                if(held)car.Lid[i]=Math.Min(1,now+Dt/TownLids.Seconds);else if(now>0)car.Lid[i]=Math.Max(0,now-Dt/TownLids.Seconds);
            }
        }
    }
}
