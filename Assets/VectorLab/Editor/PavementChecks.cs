using System;
using UnityEngine;
using VectorLab.Research;
using VectorLab.Game.Traffic;

namespace VectorLab
{
    // People in the streets go round what stands there, and use the whole width of the pavement.
    public static class PavementChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Pavement: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static string Live(int seed,int minutes,int cars,int people)
        {
            var life=new CityLife(cars,people,seed);life.Player.Position=new TrafficVector(4000,4000);life.Hour=15;var field=SpatialCityScenery.CreateField();var near=new int[12];
            int n=life.People.Count,seen=0,inside=0,deep=0,off=0;string where="";var rows=new int[3,40];var all=new int[3];var low=new TrafficVector[n];var high=new TrafficVector[n];var slow=new int[n];int stuck=0;string stood="";
            for(int i=0;i<40*60*minutes;i++)
            {
                life.Step();if(i<400||i%10!=0)continue;
                for(int k=0;k<n;k++)
                {
                    var p=life.People[k];
                    // Ten seconds on the way without getting anywhere.
                    if(i%400==0){bool way=p.Doing==CityLife.Doing.Walk&&p.Act==CityLife.Act.None&&!p.Within&&p.Friend==null;if(way&&slow[k]==40&&(high[k]-low[k]).Length<1.2){stuck++;if(stuck<6)stood+=F($" {k} {p.Aim} at {p.Position.X:F1}/{p.Position.Z:F1}");}slow[k]=0;low[k]=high[k]=p.Position;}
                    low[k]=new TrafficVector(Math.Min(low[k].X,p.Position.X),Math.Min(low[k].Z,p.Position.Z));high[k]=new TrafficVector(Math.Max(high[k].X,p.Position.X),Math.Max(high[k].Z,p.Position.Z));
                    if(p.Within||p.Doing!=CityLife.Doing.Walk||p.Act!=CityLife.Act.None||p.Seat>0)continue;slow[k]++;
                    // The stair volume blocks street traffic. Its upper surface is a
                    // walkable route, so check elevation there instead of 2D overlap.
                    if(p.Hub&&p.HubId>=100)
                    {
                        double rise=SpatialCityScenery.OverpassHeight(p.HubId-100,p.Position.X,p.Position.Z);
                        Require(Math.Abs(p.Depth-rise)<.15,"Walker stays on the overpass");
                        if(SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>0)
                            Require(rise>5,"Overpass walker clears traffic");
                        if(rise>0)continue;
                    }
                    seen++;int found=field.Select(p.Position.X,p.Position.Z,.3f,near);
                    for(int q=0;q<found;q++)
                    {
                        var b=field.Box(near[q]);if(b.Max.y<.45f||b.Min.y>1.7f||Math.Max(b.Max.x-b.Min.x,b.Max.z-b.Min.z)>6)continue;if(!FootWorld.Touch(b,p.Position,.2,out _,out double depth))continue;
                        inside++;if(depth>.12){deep++;if(deep<8)where+=F($" {k} {p.Aim} {depth:F2} at {p.Position.X:F1}/{p.Position.Z:F1}");}break;
                    }
                    double inset=-SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _);var block=SpatialCity.BlockAt(p.Position.X,p.Position.Z);if(block==null||inset>block.Walk)continue;if(inset<0){off++;continue;}
                    int wide=block.Walk<3?0:block.Walk<5?1:2;all[wide]++;rows[wide,Math.Min(39,(int)(inset/.25))]++;
                }
            }
            string lines="";for(int w=0;w<3;w++)if(all[w]>0){lines+=" | "+new[]{"narrow","usual","wide"}[w]+":";for(int q=0;q<(w+1)*12&&q<40;q++)lines+=F($" {100.0*rows[w,q]/all[w]:F0}");}
            string text=F($"{n} people, {minutes} min: {100.0*inside/seen:F2} % of the time against something, {100.0*deep/seen:F2} % in it{where}; {off} times over the kerb; {stuck} got nowhere for ten seconds{stood}; % by distance from the kerb in steps of 25 cm{lines}; {life.Fallen} fell, {life.World.Collisions} touches");
            Debug.Log("PAVEMENT | "+text);
            Require(deep<=seen*.0005&&inside<=seen*.01,"Nobody walks through what stands there: "+text);Require(stuck<=n*minutes*.004,"Everybody gets on: "+text);
            for(int w=0;w<3;w++){if(all[w]<2000)continue;int most=0;for(int q=0;q<40;q++)most=Math.Max(most,rows[w,q]);Require(most<all[w]*(w==0?.45:.25),"The whole pavement is used, not one line: "+text);}
            return text;
        }
        public static void Run()
        {
            string town=Live(3,3,60,320),seoul;SpatialCity.Use(SpatialCity.Plan.Seoul);try{seoul=Live(7,3,60,620);}finally{SpatialCity.Use(SpatialCity.Plan.Town);}
            Debug.Log("VECTOR LAB PAVEMENT PASS | "+town+" || "+seoul);
        }
    }
}
