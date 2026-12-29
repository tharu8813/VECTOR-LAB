using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Shops, benches, talks and walks in twos, and the places the player can use.
    public static class TownPeopleChecks
    {
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("People: "+m);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        public static void Places()
        {
            var field=SpatialCityScenery.CreateField();var world=new FootWorld(null,field,null,null);var count=new int[4];string blocked="";int bad=0;
            foreach(var p in SpatialCityPlaces.All)
            {
                count[(int)p.Kind]++;if(p.Kind==SpatialCityPlaces.Kind.Workshop)continue;
                world.Gather(new TrafficVector(p.At.x,p.At.z),new FootWorld.Hull{At=new TrafficVector(900,900),HalfLength=2,HalfWidth=1});
                if(!world.Free(new TrafficVector(p.At.x,p.At.z))){bad++;if(bad<6)blocked+=F($" {p.Kind} {p.At.x:F1} {p.At.z:F1}");}
                if(p.Kind==SpatialCityPlaces.Kind.Shop||p.Kind==SpatialCityPlaces.Kind.Vending)Require(SpatialCity.Curb(p.At.x,p.At.z,out _,out _)<-.5,F($"On the pavement: {p.Kind} {p.At.x:F1} {p.At.z:F1}"));
            }
            string all=F($"{count[0]} doors, {count[1]} benches, {count[2]} vending machines, {count[3]} workshops, {bad} blocked{blocked}");
            Require(count[0]>300&&count[1]>60&&count[2]>30&&count[3]==4&&bad<(count[0]+count[1]+count[2])/25,all);Debug.Log("VECTOR LAB TOWN PLACES PASS | "+all);
        }
        public static void Life()
        {
            var life=new CityLife();life.Player.Position=new TrafficVector(-5,20);life.Player.Heading=Math.PI/2;var last=new Dictionary<CityLife.Person,TrafficVector>();double jump=0,apart=0;int together=0,pairs=0,road=0;string where="";double seated=0;
            for(int i=0;i<480/CityLife.Dt;i++)
            {
                life.Step();foreach(var p in life.People)
                {
                    double step=(p.Position-p.Before).Length;if(step>jump&&step<2){jump=step;where=F($"{p.Act} {p.Doing} {p.Position.X:F1} {p.Position.Z:F1}");}
                    if(p.Seat>=1)seated=Math.Max(seated,p.Seat);
                    if(i%40!=0)continue;
                    if(p.Friend!=null){pairs++;double d=(p.Position-p.Friend.Position).Length;apart+=d;if(d<1.6)together++;}
                    if(p.Doing==CityLife.Doing.Walk&&SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>.4)road++;
                }
            }
            int served=0;foreach(var aim in new[]{CityLife.Aim.Meal,CityLife.Aim.Coffee,CityLife.Aim.Groceries,CityLife.Aim.Shopping,CityLife.Aim.Doctor,CityLife.Aim.Bank})served+=life.Done[(int)aim];
            string all=F($"{life.Visits} short visits to shops, {served} with a purpose, {life.Sittings} sat down, {life.Drinks} drinks, {life.Chats} talks, pairs side by side {100.0*together/Math.Max(1,pairs):F0} % of {pairs}, longest step {jump:F3} m {where}, on the road without crossing {road}, {life.Fallen} fallen");
            Require(life.Visits+served>40&&served>15&&life.Sittings>5&&life.Chats>4&&together>pairs*.8&&jump<.16&&road<12&&life.Fallen==0&&seated==1,all);
            // Fewer than two in eight minutes buy a drink, and in one town of six nobody does (25 of 144 seeds): then it goes on, but not for ever.
            double more=0;for(;life.Drinks==0&&more<2400;more+=CityLife.Dt)life.Step();Require(life.Drinks>0,F($"Nobody buys a drink in {480+more:F0} s: {all}"));if(more>0)all+=F($", the first drink {more:F0} s later");Debug.Log("VECTOR LAB TOWN PEOPLE PASS | "+all);
        }
    }
}
