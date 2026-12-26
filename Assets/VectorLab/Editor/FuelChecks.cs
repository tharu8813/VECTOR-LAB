using System;
using System.Globalization;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    public static class FuelChecks
    {
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Fuel: "+m);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        // The way in from the street, the bays, and what stands around them.
        public static void Station()
        {
            var terrain=SpatialTerrain.CreateCity();double H(double x,double z)=>terrain.Height(x,z,out _,out _);double steep=0;string text="";
            foreach(var site in SpatialCityStation.Sites)foreach(double way_ in SpatialCityStation.Ways)
            {
                double way=way_+site.DZ,edge=site.Edge;
                foreach(double off in new[]{-2.5,0,2.5})for(double x=edge-6;x<edge+1.5;x+=.05)steep=Math.Max(steep,Math.Abs(H(x+.05,way+off)-H(x,way+off))/.05);
                Require(H(edge-.3,way)<.05&&H(edge-5,way)>.135&&H(edge+.5,way)<.001,"Lowered kerb "+H(edge-.3,way));
                Require(H(edge-.3,way+7)>.135,"The kerb beside it stays");
            }
            Require(steep<.25,"Easy to drive over: "+steep);
            // Lanes for a car two metres wide along the pumps, in from the north and out to the south.
            var field=SpatialCityScenery.CreateField();var near=new int[64];int hits=0;
            void Free(double x0,double z0,double x1,double z1)
            {
                double l=Math.Sqrt((x1-x0)*(x1-x0)+(z1-z0)*(z1-z0));for(double s=0;s<=l;s+=.5)
                {
                    float x=(float)(x0+(x1-x0)*s/l),z=(float)(z0+(z1-z0)*s/l);int n=field.Select(x,z,3,near);
                    for(int i=0;i<n;i++){var b=field.Box(near[i]);if(b.Max.y<.05f||b.Min.y>1.6f)continue;float dx=Math.Max(0,Math.Max(b.Min.x-x,x-b.Max.x)),dz=Math.Max(0,Math.Max(b.Min.z-z,z-b.Max.z));if(dx*dx+dz*dz<1.05f*1.05f){hits++;text+=F($" {x:F1} {z:F1} box {b.Min.x:F1}..{b.Max.x:F1} {b.Min.z:F1}..{b.Max.z:F1};");}}
                }
            }
            Require(SpatialCityStation.Sites.Length>=4,"Several stations");
            foreach(var site in SpatialCityStation.Sites)
            {
                double a=SpatialCityStation.Ways[0]+site.DZ,c=SpatialCityStation.Ways[1]+site.DZ,e=site.Edge,o=site.DX;foreach(double lane in new[]{276.1,271.2,264.6}){Free(e+1,a,o+lane,a);Free(o+lane,a,o+lane,c);Free(o+lane,c,e+1,c);}
                // Straight into the workshop.
                Free(e+1,a,o+SpatialCityStation.ShopX,a);
            }
            Require(hits==0,"The way is free:"+(text.Length>700?text.Substring(0,700):text));
            // From where the flap is, the pump is within the hose, and there is room to walk.
            var w=new FootWorld((x,z)=>H(x,z),field);w.Gather(new VectorLab.Game.Traffic.TrafficVector(272.6,SpatialCityStation.MiddleZ),new FootWorld.Hull{At=new VectorLab.Game.Traffic.TrafficVector(271.0,SpatialCityStation.MiddleZ+4),Heading=-Math.PI/2,HalfLength=2.45,HalfWidth=.96,Own=true});
            foreach(var p in SpatialCityStation.Pumps)Require(!w.Free(new VectorLab.Game.Traffic.TrafficVector(p.x,p.z)),"A pump is solid");
            Require(w.Free(new VectorLab.Game.Traffic.TrafficVector(272.6,SpatialCityStation.MiddleZ+4.5)),"Room between car and pump");
            Debug.Log(F($"VECTOR LAB FUEL STATION PASS | steepest {steep*100:F0} %, {SpatialCityScenery.Buildings.Count} houses"));
        }
        // Driven in over the lowered kerb and stopped at the pump: nothing touched, the flap within reach of the hose.
        public static void Drive()
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,car:CarSpec.For("Gourami"),road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad(),obstacleField:SpatialCityScenery.CreateField(),
                experimentalAbs:true,experimentalTcs:true,experimentalHillHold:true,experimentalCamberTraction:true,experimentalLoadSensitivity:true,experimentalTireRelaxation:true,experimentalTireCondition:true,experimentalLowSpeedTraction:true,experimentalLowSpeedBrakeCoupling:true,experimentalMechanicalParking:true);
            for(int i=0;i<60;i++)s.Step(default);s.Relocate(SpatialCityStation.StartX,SpatialCityStation.StartZ);
            int t=0;bool there=false;double low=9,high=0,shake=0;float held=0;
            for(;t<120*25&&!there;t++)
            {
                SpatialCityStation.DriveIn(s.Center,s.Heading,s.ForwardSpeed,out float gas,out float brake,out float steer,out there);held+=Math.Max(-1/60f,Math.Min(1/60f,steer-held));
                var before=s.Rig.Solver.Momentum()/s.Rig.SprungMass;s.Step(new RefinedSpatialDrivingSession.Input(gas,0f,brake,held));
                if(t>240){shake=Math.Max(shake,Math.Abs((s.Rig.Solver.Momentum()/s.Rig.SprungMass-before).y)*120);}
                if(t>120&&t%4==0){low=Math.Min(low,s.Center.y);high=Math.Max(high,s.Center.y);}
            }
            var c=s.Center;Require(there,"Reached the pump: "+c+" "+s.Heading);Require(s.Rig.BrokenGuideCount==0&&s.Rig.DetachedWheelCount==0,"Undamaged");
            Require(Math.Abs(c.x-SpatialCityStation.BayX)<.35&&Math.Abs(s.Heading.x)<.06,F($"In line with the pumps: {c.x:F2} {s.Heading.x:F3}"));
            Debug.Log(F($"VECTOR LAB FUEL DRIVE PASS | {t/120.0:F0} s, stands at {c.x:F2} {c.z:F2}, heading off {Math.Asin(s.Heading.x)*57.3:F1} deg, height {low:F2}..{high:F2}, jolt {shake:F1} m/s2"));
        }
        public static void Run()
        {
            const double dt=1/120.0;var tank=new FuelTank();
            // Plausible use: 100 km/h takes about 12 kW, the city less than 12 l/100 km.
            double steady=FuelTank.Hourly(12.5,2000);Require(steady>4&&steady<7.5,"100 km/h uses "+steady);Require(FuelTank.Hourly(0,850)<1,"Idling");
            for(int i=0;i<120*60;i++)tank.Burn(60,4000,dt);Require(tank.Litres<FuelTank.Start-.3&&tank.Litres>FuelTank.Start-.5,"A hard minute "+tank.Litres);
            for(int i=0;i<200;i++)tank.Burn(1e6,4000,dt);Require(tank.Empty&&tank.Litres==0,"Runs dry");
            // The order of things.
            var v=new FuelVisit();FuelVisit.Act Do(int pump,bool flap,FuelVisit.Act want,bool on=false){var a=v.Do(pump,flap,on);Require(a==want,want+" expected, was "+a);return a;}
            Do(2,false,FuelVisit.Act.EngineOff,true);Require(!v.Choosing,"Engine first");Do(2,false,FuelVisit.Act.Pay);v.Turn(1);Do(2,false,FuelVisit.Act.Confirm);Do(2,false,FuelVisit.Act.Take);
            v.Step(true,false,tank,dt);Require(v.Litres==0,"Not in the open air");Do(1,false,FuelVisit.Act.None);Do(-1,true,FuelVisit.Act.OpenFlap);Do(-1,true,FuelVisit.Act.Insert);
            for(int i=0;i<600;i++)v.Step(true,true,tank,dt);Require(v.Litres==0,"Never with the engine on");
            double time=0;while(!v.Stopped&&time<200){v.Step(true,false,tank,dt);time+=dt;}
            Require(v.Won==30000&&Math.Abs(tank.Litres-v.Litres)<1e-6&&time>26&&time<45,F($"30000 won: {v.Won} won, {v.Litres:F2} l in {time:F0} s"));double paid=time;
            double held=v.Litres;v.Step(true,false,tank,dt);Require(v.Litres==held,"No more than paid");
            Do(-1,true,FuelVisit.Act.Remove);Do(2,false,FuelVisit.Act.HangUp);Require(!v.Paid&&v.LastWon==30000&&v.Flap,"Receipt, flap still open");Do(-1,true,FuelVisit.Act.ShutFlap);
            // Full tank: stops by itself, letting go of the trigger stops too.
            Do(0,false,FuelVisit.Act.Pay);v.Turn(-1);Do(0,false,FuelVisit.Act.Confirm);Do(0,false,FuelVisit.Act.Take);Do(-1,true,FuelVisit.Act.OpenFlap);Do(-1,true,FuelVisit.Act.Insert);
            for(int i=0;i<240;i++)v.Step(true,false,tank,dt);for(int i=0;i<60;i++)v.Step(false,false,tank,dt);held=v.Litres;for(int i=0;i<240;i++)v.Step(false,false,tank,dt);Require(v.Litres==held&&held>.8&&!v.Stopped,"Lets go");
            time=0;while(!v.Stopped&&time<200){v.Step(true,false,tank,dt);time+=dt;}Require(Math.Abs(tank.Litres-FuelTank.Capacity)<1e-6&&time>60,F($"Full after {time:F0} s"));
            Require(v.Snatch()&&!v.Busy&&!v.Snatch(),"Hose lets go");v.Reset();Require(!v.Flap&&!v.Paid,"Reset");
            Debug.Log(F($"VECTOR LAB FUEL PASS | {steady:F1} l/h at 100 km/h | 30000 won in {paid:F0} s, the rest of the tank in {time:F0} s"));
        }
    }
}
