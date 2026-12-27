using System;
using System.Linq;
using UnityEngine;
using VectorLab.Research;
using VectorLab.Game.Traffic;

namespace VectorLab
{
    // The town by the clock: who is out at which hour, and the ways from home to work and back.
    public static class CitizenHoursChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Hours: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static bool Out(CityLife.Person p)=>p.Doing!=CityLife.Doing.Aboard&&!p.Upstairs;
        // How many are out at these hours, at once and after two minutes in which the clock stands still.
        public static void Share()
        {
            var at=new[]{3.0,6.5,8.5,12.5,15,18.5,22};var share=new double[at.Length];string text="";
            foreach(bool seoul in new[]{false,true})
            {
                if(seoul)SpatialCity.Use(SpatialCity.Plan.Seoul);try
                {
                    for(int i=0;i<at.Length;i++)
                    {
                        if(seoul&&i%3!=0)continue;var life=new CityLife(20,-1,4);life.Player.Position=new TrafficVector(4000,4000);life.Hour=at[i];var all=life.People.Where(p=>p.HomeDoor.HasValue).ToList();int first=all.Count(Out);
                        for(int k=0;k<40*(seoul?60:120);k++)life.Step();int later=all.Count(Out),work=all.Count(p=>p.Upstairs&&p.Aim==CityLife.Aim.Work);double now=later/(double)all.Count;if(!seoul)share[i]=now;
                        text+=F($"{(seoul?" Seoul":"")} {at[i]:F1} h: {first}>{later} of {all.Count} out, {work} at work;");Require(Math.Abs(first-later)<all.Count*.17,"It stays so while the clock stands still: "+text);
                    }
                }finally{SpatialCity.Use(SpatialCity.Plan.Town);}
            }
            Debug.Log("CITIZENS | "+text);Require(share[0]<.15&&share[1]<.4&&share[2]>share[1]&&share[3]>.6&&share[4]>.5&&share[5]>.65&&share[6]<share[5]*.75&&share[6]>share[0]*1.8,"Empty before dawn, full at noon and in the evening: "+text);Debug.Log("VECTOR LAB CITIZENS SHARE PASS | "+text);
        }
        // Seven to ten and five to eight, with the fastest clock: out of the house, to work, and home again. Nobody jumps while the player is there.
        public static void Commute()
        {
            string text="";foreach(double from in new[]{7.0,17.0})
            {
                var life=new CityLife(20,-1,6);life.Player.Position=new TrafficVector(0,0);life.Hour=from;life.Step();int left=0,came=0,jumps=0,both=0;var up=life.People.Select(p=>p.Upstairs).ToArray();var was=life.People.Select(p=>p.Position).ToArray();var door=life.People.Select(p=>p.HomeDoor).ToArray();
                double near=0;int moved=0;string where="";
                for(int i=0;i<40*225;i++)
                {
                    life.Hour=(from+i*CityLife.Dt/75)%24;life.Step();for(int k=0;k<up.Length;k++)
                    {
                        var p=life.People[k];if(p.Upstairs!=up[k]){if(up[k])left++;else{came++;if(p.Aim==CityLife.Aim.Work)both++;}up[k]=p.Upstairs;}
                        // Under the ground they are taken to another station.
                        if(p.Aim!=CityLife.Aim.Metro&&p.Doing!=CityLife.Doing.Aboard&&p.Boarding<0&&(p.Position-was[k]).Length>.4&&(p.Position-was[k]).Length<900&&Math.Min(p.Position.Length,was[k].Length)<150){jumps++;if(jumps<5)where+=F($" [{k} {p.Aim} {was[k].X:F0}/{was[k].Z:F0} to {p.Position.X:F0}/{p.Position.Z:F0}]");}was[k]=p.Position;
                    }
                    if(i%400==0)near+=life.People.Count(p=>Out(p)&&p.Position.Length<175);
                }
                for(int k=0;k<door.Length;k++)if(door[k].HasValue&&!door[k].Equals(life.People[k].HomeDoor))moved++;
                text+=F($" from {from:F0} h: {left} came out, {came} went in, {both} of them to work, {near/23:F0} near the player, {moved} moved, {jumps} jumps{where};");Require(jumps==0,"Nobody jumps in sight: "+text);Require(left>60&&came>40&&(from>12||both>25),"They go to work and home: "+text);
            }
            Debug.Log("CITIZENS | "+text);Debug.Log("VECTOR LAB CITIZENS COMMUTE PASS | "+text);
        }
    }
}
