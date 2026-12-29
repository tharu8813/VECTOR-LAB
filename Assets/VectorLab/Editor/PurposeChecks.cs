using System;
using System.Collections.Generic;
using VectorLab.Research;
using VectorLab.Game.Traffic;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Whether people and drivers are out for something: who walks without an aim, who leaves the pavement for the parks, where they stop to talk, and which cars go round and round.
    public static class PurposeChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Purpose: "+message);}
        internal static string Live(int seed,double hour,int minutes,double off,int ended)
        {
            var life=new CityLife(seed:seed);life.Player.Position=new TrafficVector(4000,4000);life.Hour=hour;double walk=0,aimless=0,inside=0,idle=0,chat=0,middle=0,drive=0,park=0,longest=0;int n=life.People.Count,saddle=0;
            var still=new double[n];var last=new int[life.Cars.Count];var seen=new Dictionary<int,int>[life.Cars.Count];var driven=new double[life.Cars.Count];var clock=System.Diagnostics.Stopwatch.StartNew();int rounds=0;
            for(int i=0;i<seen.Length;i++){seen[i]=new Dictionary<int,int>();last[i]=-1;}
            for(int i=0;i<40*60*minutes;i++)
            {
                life.Step();if(i%8!=0)continue;const double each=CityLife.Dt*8;
                for(int k=0;k<n;k++)
                {
                    var p=life.People[k];if(p.Tours||p.Within||p.Doing==CityLife.Doing.Aboard||p.Act==CityLife.Act.Away){still[k]=0;continue;}var b=SpatialCity.BlockAt(p.Position.X,p.Position.Z);double inset=-SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _);if(p.Bike!=null&&p.Bike.On&&(p.Act==CityLife.Act.Sit||p.Act==CityLife.Act.Drink||p.Act==CityLife.Act.Shop||p.Act==CityLife.Act.Window))saddle++;
                    if(p.Act==CityLife.Act.Chat&&p.Settled){chat+=each;if(b!=null&&inset>1.9&&inset<b.Walk-1.15)middle+=each;}
                    if(p.Velocity.Length>.3){walk+=each;still[k]=0;if(p.Aim==CityLife.Aim.None&&p.Ride==null&&p.Cab==null&&(p.Friend==null||p.Friend.Aim==CityLife.Aim.None))aimless+=each;if(b!=null&&inset>b.Walk+.6)inside+=each;}
                    else{idle+=each;still[k]+=each;longest=Math.Max(longest,still[k]);}
                }
                for(int k=0;k<seen.Length;k++)
                {
                    var c=life.Cars[k];if(c.Owned||c.Loose||c.Body.Driver==null)continue;var e=c.Body.Driver.Errand;if(e!=null&&e.Now==TrafficErrand.Phase.Stay){park+=each;driven[k]=0;seen[k].Clear();last[k]=-1;continue;}drive+=each;driven[k]+=each;
                    if(c.Body.Lane!=last[k]){last[k]=c.Body.Lane;seen[k].TryGetValue(last[k],out int was);seen[k][last[k]]=was+1;if(was==1)rounds++;}
                }
            }
            int never=0;foreach(double d in driven)if(d>=minutes*60*.97)never++;string done="";foreach(CityLife.Aim a in Enum.GetValues(typeof(CityLife.Aim)))if((int)a<life.Done.Length&&life.Done[(int)a]>0)done+=a+" "+life.Done[(int)a]+", ";
            string all=F($"{hour:F0} h {minutes} min: walking {walk/60:F0} min, {100*aimless/walk:F1} % without an aim, {100*inside/walk:F1} % off the pavement; standing {idle/60:F0} min, longest {longest:F0} s; {life.Chats} chats, {100*middle/Math.Max(1,chat):F0} % in the way; cars driving {drive/60:F0} min, standing {100*park/(drive+park):F1} %, {never} of {life.Cars.FindAll(c=>!c.Owned).Count} never stopped, {rounds} came round a second time, {life.Parkings} kerbs, {life.Yards} yards, {life.Fillings} pumps, {life.Trips} got out, {life.Returns} back, {life.LeftCars} cars left behind and {life.Fetched} fetched, {life.Joined} went on together, {life.Arrivals} trips came to their end, {life.Brought} brought somebody, {life.Quays} lanes with places, {life.World.Collisions} touches {life.World.FirstCollision}, {life.World.DeadlocksUnresolved} jams, mean {life.World.MeanSpeed*3.6:F1} km/h, {life.Fallen} fell; {done}{clock.Elapsed.TotalMilliseconds/(40*60*minutes):F2} ms a step");Debug.Log("PURPOSE | "+all);
            // Before, 45 to 54 % of all walking had no aim, 1 to 4 % left the pavement, and hardly any car was ever left behind.
            Require(aimless<walk*.05,"Whoever walks is out for something: "+all);Require(inside>walk*off,"They cross the parks as they like: "+all);Require(saddle==0,F($"Nobody sits down with the bicycle under them, {saddle}: ")+all);Require(longest<300,"Nobody stands about for ever: "+all);
            Require(life.Arrivals>=ended&&life.LeftCars>=8&&life.Fetched>=5,"Trips come to an end, and people change between car and pavement: "+all);Require(life.World.Collisions==0&&life.World.DeadlocksUnresolved==0&&life.Fallen==0,"Nobody is touched: "+all);return all;
        }
        public static void Town(){string all=Live(3,14,8,.08,18);Debug.Log("VECTOR LAB PURPOSE PASS | "+all);}
        public static void Seoul(){SpatialCity.Use(SpatialCity.Plan.Seoul);try{string all=Live(5,15,5,.03,22);Debug.Log("VECTOR LAB PURPOSE SEOUL PASS | "+all);}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}
    }
}
