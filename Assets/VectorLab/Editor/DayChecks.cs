using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;
using VectorLab.Game.Traffic;

namespace VectorLab
{
    // What the people of the town are out for: they get there, go in, use what is there and come out again.
    public static class DayChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Days: "+message);}
        private static TownPeople People()=>TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static string Live(int seed,double hour,int minutes,int cars,int people)
        {
            var life=new CityLife(cars,people,seed);life.Player.Position=new TrafficVector(4000,4000);life.Hour=hour;int n=life.People.Count;var was=new TrafficVector[n];var act=new CityLife.Act[n];int jumps=0,walls=0,inside=0,most=0,wheels=0,runs=0,seats=0,cups=0,tipsy=0,deep=0;double fastest=0;string where="";var still=new double[n];double longest=0;string stuck="";
            var clock=System.Diagnostics.Stopwatch.StartNew();double worst=0;int slow=0;var loads=new HashSet<CityLife.Load>();
            for(int i=0;i<40*60*minutes;i++)
            {
                for(int k=0;k<n;k++){was[k]=life.People[k].Position;act[k]=life.People[k].Act;}
                double t0=clock.Elapsed.TotalMilliseconds;life.Step();double took=clock.Elapsed.TotalMilliseconds-t0;worst=Math.Max(worst,took);if(took>8)slow++;int now=0;
                for(int k=0;k<n;k++)
                {
                    var p=life.People[k];if(p.Doing==CityLife.Doing.Aboard){still[k]=0;continue;}double step=(p.Position-was[k]).Length/CityLife.Dt;if(p.Within)now++;
                    if(step>9&&act[k]!=CityLife.Act.Away&&p.Boarding<0&&step*CityLife.Dt<1e3){if(jumps++<4)where+=F($" {k} {act[k]}>{p.Act} {step*CityLife.Dt:F1} m at {p.Position.X:F0}/{p.Position.Z:F0}");}
                    if(p.Act==CityLife.Act.None&&step<.02&&p.Doing==CityLife.Doing.Walk&&p.Friend==null){still[k]+=CityLife.Dt;if(still[k]>longest){longest=still[k];stuck=F($"{k} at {p.Position.X:F1}/{p.Position.Z:F1} within {p.Within} aim {p.Aim}");}}else still[k]=0;
                    if(i%40!=0)continue;loads.Add(p.Load);if(p.Bike!=null&&p.Bike.On&&step>3)wheels++;if(p.Runner&&step>2.2)runs++;if(p.Act==CityLife.Act.Table&&p.Seat>=1)seats++;if(p.Load==CityLife.Load.Cup)cups++;if(life.Tipsy(p))tipsy++;if(p.Depth<-1)deep++;fastest=Math.Max(fastest,step);
                    if(p.Within&&p.Act==CityLife.Act.None&&p.Depth==0){inside++;if(life.InWall(p))walls++;}
                }
                most=Math.Max(most,now);
            }
            string done="";foreach(CityLife.Aim a in Enum.GetValues(typeof(CityLife.Aim)))if(life.Done[(int)a]>0)done+=a+" "+life.Done[(int)a]+", ";
            string all=F($"{hour:F0} h, {n} people, {minutes} min: {done}{life.Laden} came out with something ({string.Join("/",loads)}), {life.Pairs} met, {life.Tipplers} tipsy, {most} inside at once, {seats} s at tables, {life.Trips} drivers out, {life.Far} far, {life.Returns} back; wheels {wheels}, runs {runs}, down {deep}; {jumps} jumps{where}; {walls} of {inside} in walls; still {longest:F0} s {stuck}; {life.Fallen} fell, {life.World.Collisions} touches{(life.World.FirstCollision==null?"":" ("+life.World.FirstCollision+")")}, {life.World.DeadlocksUnresolved} jams; {clock.Elapsed.TotalMilliseconds/(40*60*minutes):F2} ms a step, worst {worst:F0}, {slow} over 8 ms");
            Debug.Log("DAY | "+all);
            Require(jumps==0,"Nobody jumps: "+all);Require(walls<=inside*.02,"Nobody walks through shelves: "+all);Require(longest<25,"Nobody stands for nothing: "+all);Require(life.Fallen==0&&life.World.Collisions==0,"Nobody is run into: "+all);
            Require(wheels>50&&life.Laden>3&&life.Returns>0&&most>4,"A town with people who do something: "+all);return all;
        }
        public static void Noon()
        {
            string all=Live(3,12.5,6,100,320);Debug.Log("VECTOR LAB DAYS NOON PASS | "+all);
        }
        public static void Night(){string all=Live(5,21,6,100,320);Require(!all.Contains(" 0 tipsy"),"The evening is known by its drinkers: "+all);Debug.Log("VECTOR LAB DAYS NIGHT PASS | "+all);}
        // The same seed gives the same day, whatever the other threads do.
        public static void Same()
        {
            var a=new CityLife(60,160,5);var b=new CityLife(60,160,5);a.Player.Position=b.Player.Position=new TrafficVector(4000,4000);for(int i=0;i<40*150;i++){a.Step();b.Step();}
            for(int i=0;i<a.People.Count;i++)Require((a.People[i].Position-b.People[i].Position).Length==0&&a.People[i].Act==b.People[i].Act,"The same people");int sum=0;foreach(int d in a.Done)sum+=d;Require(sum>0,"Something was done");Debug.Log("VECTOR LAB DAYS SAME PASS | "+sum+" errands");
        }
        // How long single steps take; those over 8 ms are told.
        public static void Slow()
        {
            var all=People();var names=new List<string>();foreach(var p in all.People)names.Add(p.Name+" "+new CityLooks.Fit(p).Hair.ToString("F3"));Debug.Log("FIGURES "+string.Join(", ",names));
            var clock=System.Diagnostics.Stopwatch.StartNew();var life=new CityLife(100,320,3);life.Player.Position=new TrafficVector(4000,4000);life.Hour=12.5;string text="made in "+clock.ElapsedMilliseconds+" ms;";int slow=0;double all_=0;
            for(int i=0;i<40*120;i++){double t=clock.Elapsed.TotalMilliseconds;life.Step();t=clock.Elapsed.TotalMilliseconds-t;all_+=t;if(t>8&&slow++<30)text+=F($" {i}: {t:F0}");}
            Debug.Log("VECTOR LAB DAYS SLOW PASS | "+F($"{all_/4800:F2} ms a step, {slow} over 8 ms; ")+text);
        }
        // Hats that go over the head they were made for, and riders whose hands and feet are where the bicycle has them.
        public static void Looks()
        {
            var all=People();string text="";double hands=0,feet=0,bare=0;
            foreach(var p in all.People)
            {
                var fit=new CityLooks.Fit(p);foreach(CityLooks.Hat kind in Enum.GetValues(typeof(CityLooks.Hat)))
                {
                    if(kind==CityLooks.Hat.None)continue;var m=fit.Hat(kind).ToMesh();float low=9,high=-9,side=0;foreach(var v in m.Vertices){Require(!float.IsNaN(v.x+v.y+v.z)&&v.magnitude<.6f,p.Name+" "+kind+" is whole");low=Math.Min(low,v.y);high=Math.Max(high,v.y);side=Math.Max(side,Math.Abs(v.x));}
                    var joint=p.Joints[(int)TownPeople.Bone.Head];float top=-9;foreach(var v in p.Shapes[0].Vertices)top=Math.Max(top,v.y);bare=Math.Max(bare,top-joint.y-high);Require(high+joint.y>top&&high-low<.26f&&side<.26f,F($"{p.Name} {kind}: top {high+joint.y-top:F3}, {high-low:F3} high, {side:F3} to the side"));
                }
                var pack=fit.Pack(out var straps).ToMesh();foreach(var v in pack.Vertices)Require(v.z<.05f&&v.magnitude<.8f,p.Name+": the bag is on the back");Require(fit.Glasses().Corners>50&&fit.Headphones().Corners>50&&straps.Corners>10,"Something to wear");
                var pose=new FootPose(all,p);var turns=new TownPeople.Turn[TownPeople.Bones];
                for(int k=0;k<16;k++)
                {
                    double turn=k*Math.PI/8;CityBike.Ride(all,pose,1.3,turn,0,0,turns,out var hip,out float saddle);Require(saddle>.72f&&saddle<1.06f,F($"{p.Name}: saddle at {saddle:F2}"));
                    foreach(float s in new[]{-1f,1f})
                    {
                        var hand=pose.Joint(turns,hip,s<0?TownPeople.Bone.LeftHand:TownPeople.Bone.RightHand);double h=(hand-new Vector3(s*CityBike.Bar.x,CityBike.Bar.y,CityBike.Bar.z)).magnitude;hands=Math.Max(hands,h);if(h>.13)text+=F($" {p.Name} hand {h:F2}");
                        double a=turn+(s>0?0:Math.PI);var ball=pose.Joint(turns,hip,s<0?TownPeople.Bone.LeftToe:TownPeople.Bone.RightToe);var pedal=CityBike.Pedals+new Vector3(s*.115f,-(float)Math.Sin(a)*CityBike.Crank,(float)Math.Cos(a)*CityBike.Crank);double f=(ball-pedal).magnitude;feet=Math.Max(feet,f);if(f>.11)text+=F($" {p.Name} foot {f:F2} at {k}");
                    }
                }
            }
            Require(text=="","Hands on the grips and feet on the pedals:"+(text.Length>900?text.Substring(0,900):text));
            var hats=new int[5];int packs=0,shades=0;for(int i=0;i<1000;i++){var s=CityLooks.Of(i,i%2==0,false);hats[(int)s.Hat]++;if(s.Pack)packs++;if(s.Glasses)shades++;}Require(hats[0]>600&&hats[1]>60&&hats[2]>20&&hats[3]>20&&hats[4]>20&&packs>100&&shades>60,"All sorts of people");
            Debug.Log(F($"VECTOR LAB DAYS LOOKS PASS | hands within {hands:F3} m of the grips, feet within {feet:F3} m of the pedals; of 1000 people {1000-hats[0]} wear hats, {packs} carry bags, {shades} dark glasses"));
        }
        public static void City()
        {
            SpatialCity.Use(SpatialCity.Plan.Seoul);try{Debug.Log("VECTOR LAB DAYS CITY PASS | "+Live(7,18.5,3,-1,-1));}finally{SpatialCity.Use(SpatialCity.Plan.Town);}
        }
    }
}
