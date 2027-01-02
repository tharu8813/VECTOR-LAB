using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;
using VectorLab.Game.Traffic;

namespace VectorLab
{
    // The land around the city: its roads are even and meet level, the ground has no steps, cars find their way everywhere,
    // and the circuit and the proving ground are the same out there as on maps of their own.
    public static class OuterLandChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Outer land: "+what);}
        private static void InSeoul(Action run){SpatialCity.Use(SpatialCity.Plan.Seoul);try{run();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}Require(!OuterLand.Here,"Only the big city has land outside");}
        public static void Shape()=>InSeoul(()=>
        {
            Require(OuterLand.Here&&OuterLand.Ways.Count>10,"There are roads");double all=0;string text="";
            Require(Math.Abs(OuterLand.RingEast-2490)<1&&Math.Abs(OuterLand.RingWest+650)<1,"The Seoul core stays fixed");
            foreach(var w in OuterLand.Ways)
            {
                double steep=0,bend=0,change=0;var p=w.Points;
                for(int i=1;i<p.Length;i++)
                {
                    steep=Math.Max(steep,Math.Abs(p[i].Y-p[i-1].Y)/w.Pace);bend=Math.Max(bend,Math.Acos(Math.Min(1,p[i].Dx*p[i-1].Dx+p[i].Dz*p[i-1].Dz))/w.Pace);if(i+1<p.Length)change=Math.Max(change,Math.Abs(p[i+1].Y-2*p[i].Y+p[i-1].Y)/w.Pace);
                }
                all+=w.Length;string one=F($"{w.Name} {w.Id}: {w.Length:F0} m, {steep*100:F1} % steep, bends of {1/Math.Max(bend,1e-6):F0} m, slope changes {change*100:F2} %");text+="\n  "+one;
                double minR=w.Kind==OuterLand.Kind.Highway?900.0:w.Kind==OuterLand.Kind.Country||w.Kind==OuterLand.Kind.RingRoad||w.Kind==OuterLand.Kind.Bypass?300:38;
                Require(steep<.075&&change<.012&&bend<1/minR,one);
                Require(Math.Abs(p[0].Y-w.A.Y)<1e-9&&Math.Abs(p[p.Length-1].Y-w.B.Y)<1e-9&&Math.Abs(p[p.Length-1].X-w.B.X)<.01&&Math.Abs(p[p.Length-1].Z-w.B.Z)<.01,"Ends at its crossing: "+one);
            }
            // Roads only come near each other where they meet, or at a grade-separated multi-level interchange (>= 5.5 m vertical clearance).
            foreach(var a in OuterLand.Ways)foreach(var b in OuterLand.Ways)if(a.Id<b.Id)for(int i=0;i<a.Points.Length;i+=3)for(int k=0;k<b.Points.Length;k+=3)
            {
                double dx=a.Points[i].X-b.Points[k].X,dz=a.Points[i].Z-b.Points[k].Z,d=Math.Sqrt(dx*dx+dz*dz);if(d>a.Half+b.Half+10)continue;
                if(Math.Abs(a.Points[i].Y-b.Points[k].Y)>=5.5)continue;
                bool meets=false;
                foreach(var n in OuterLand.Nodes)meets|=Math.Sqrt((a.Points[i].X-n.X)*(a.Points[i].X-n.X)+(a.Points[i].Z-n.Z)*(a.Points[i].Z-n.Z))<60;Require(meets,F($"{a.Name} {a.Id} and {b.Name} {b.Id} at {a.Points[i].X:F0} {a.Points[i].Z:F0}"));
            }
            // The tyre walls and the course keep clear of the roads.
            for(double s=0;s<Circuit.Length;s+=5){Circuit.At(s,0,out double lx,out double lz,out _,out _);OuterLand.FromCircuit(lx,lz,out double x,out double z);double e=OuterLand.Edge(x,z,out _,out _);Require(OuterLand.OnCircuit(x,z)&&(e>28||Math.Abs(z-(OuterLand.CircuitZ-295))<40&&Math.Abs(x-OuterLand.CircuitX)<3),F($"The course {s:F0} m on is {e:F0} m from a road"));}
            Debug.Log(F($"VECTOR LAB OUTER LAND PASS | {OuterLand.Ways.Count} roads of {all/1000:F1} km{text}"));
        });
        // The same ground from every side, slopes that fit it, and no steps but the kerbs of the circuit and the edge of the bridge.
        public static void Slopes()=>InSeoul(()=>
        {
            var random=new System.Random(5);double off=0,step=0;string worst="",where="";int n=0;
            for(int i=0;i<60000;i++)
            {
                double x,z;if(i%3==0){x=random.Next(2)==0?2540+random.NextDouble()*3000:-690-random.NextDouble()*5400;z=OuterLand.South+100+random.NextDouble()*(OuterLand.North-OuterLand.South-200);}
                else{var w=OuterLand.Ways[random.Next(OuterLand.Ways.Count)];OuterLand.At(w,random.NextDouble()*w.Length,(random.NextDouble()-.5)*90,out x,out z,out _,out _,out _);}
                if(!OuterLand.Beyond(x,z)||!OuterLand.Open(x,z)||Math.Abs(x-OuterLand.RingEast-45)<1||Math.Abs(x-OuterLand.RingWest+45)<1||Math.Abs(z-OuterLand.RingSouth+45)<1)continue;bool bridge=OuterLand.Find(x,z,out var on,out double s,out double left)&&on.OnBridge(s)&&Math.Abs(Math.Abs(left)-on.Half)<2.5;if(bridge)continue;
                double y=SpatialCity.Height(x,z,out double dx,out double dz);const double e=.02;double Y(double a,double b)=>SpatialCity.Height(a,b,out _,out _);
                double nx=(Y(x+e,z)-Y(x-e,z))/(2*e),nz=(Y(x,z+e)-Y(x,z-e))/(2*e);double jump=Math.Max(Math.Abs(Y(x+e,z)-y)-Math.Abs(dx)*e,Math.Abs(Y(x,z+e)-y)-Math.Abs(dz)*e);
                if(jump>step){step=jump;worst=F($"{jump:F3} m at {x:F2} {z:F2}, {OuterLand.Edge(x,z,out _,out _):F2} m from a road");}
                // Where the slope itself turns sharply both are right.
                double turn=Math.Abs(Y(x+e,z)-2*y+Y(x-e,z))/e+Math.Abs(Y(x,z+e)-2*y+Y(x,z-e))/e;double wrong=turn<.004?Math.Max(Math.Abs(nx-dx),Math.Abs(nz-dz)):0;if(wrong>off){off=wrong;where=F($"{x:F2} {z:F2}, {OuterLand.Edge(x,z,out _,out _):F2} m from a road");}n++;
            }
            string all=F($"{n} places, slopes off by {off:F4} at {where}, highest step in 2 cm {worst}");Require(step<.03&&off<.02,all);
            // On the circuit it is the ground of the circuit alone, with its kerbs.
            double most=0;for(double s=0;s<Circuit.Length;s+=1.3)foreach(double side in new[]{-7.3,-3.0,0,5,7.1}){Circuit.At(s,side,out double lx,out double lz,out _,out _);OuterLand.FromCircuit(lx,lz,out double x,out double z);if(Math.Abs(z-(OuterLand.CircuitZ-295))<45&&x>OuterLand.CircuitX+5)continue;most=Math.Max(most,Math.Abs(SpatialCity.Height(x,z,out _,out _)-OuterLand.PadY-Circuit.Height(lx,lz,out _,out _)));}
            Require(most<.02,F($"The circuit out there differs by {most:F3} m"));Debug.Log("VECTOR LAB OUTER GROUND PASS | "+all+F($", circuit within {most*1000:F0} mm"));
        });
        // Every place can be reached from the city and left again; nobody crosses a kerb on the way.
        // A car that is put down where a drive begins stands there and keeps its shape, whichever way it looks.
        public static void Stands()=>InSeoul(()=>
        {
            string all="";var road=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad();var field=SpatialCityScenery.CreateField();
            foreach(var start in OuterLand.Starts)
            {
                var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,car:CarSpec.For("Gourami"),road:road,breakable:false,obstacleField:field,movingSlots:6,experimentalAbs:true,experimentalTcs:true);
                s.Put(new Vector3((float)start.X,(float)SpatialCityHill.Rise(start.X,start.Z),(float)start.Z),Math.PI*.5-start.Quarters*Math.PI*.5,0);
                int n=s.Rig.Model.NodeCount;var rest=new float[n];for(int i=0;i<n;i++)rest[i]=(s.Rig.Solver.LocalPosition(i)-s.Rig.Solver.LocalPosition(0)).magnitude;float hit=0;var from=s.Center;
                for(int k=0;k<240;k++){var t=s.Step(default);hit=Math.Max(hit,t.BodyContactImpulse.magnitude);}
                float bent=0;for(int i=0;i<n;i++)bent=Math.Max(bent,Math.Abs((s.Rig.Solver.LocalPosition(i)-s.Rig.Solver.LocalPosition(0)).magnitude-rest[i]));all+=F($" | {start.Name}: bent {bent:F3} m, moved {(s.Center-from).magnitude:F2} m, touched {hit:F0} Ns");
            }
            Debug.Log("VECTOR LAB OUTER STARTS"+all);
        });
        // From every place where a drive begins the map shows a way to every other place, also from the runway and the circuit.
        public static void Guides()=>InSeoul(()=>
        {
            var net=CityLife.Streets();var guide=new TownGuide(net);string all="";int ways=0;
            foreach(var start in OuterLand.Starts)
            {
                var from=new TrafficVector(start.X,start.Z);double longest=0;foreach(var sight in OuterLand.Sights)
                {
                    var goal=new TrafficVector(sight.GoalX,sight.GoalZ);if((goal-from).Length<60)continue;Require(guide.Start(goal,from,Math.PI*.5,false),start.Name+": no way to "+sight.English);Require(guide.Left>(goal-guide.Line[0]).Length*.95,start.Name+": too short to "+sight.English);longest=Math.Max(longest,guide.Left);ways++;
                }
                all+=F($" {start.Name} {longest:F0} m");
            }
            // The sea is no place to walk to, the island, new towns and the fields are.
            Require(OuterLand.Open(-5266+OuterLand.AirportShiftX,20+OuterLand.AirportShiftZ)&&OuterLand.Open(3680,1270)&&OuterLand.Open(3720,-1930)&&OuterLand.Open(OuterLand.NewTownX,OuterLand.NewTownZ)&&OuterLand.Open(-980,-260)&&!OuterLand.Open(-1900,-1200)&&!OuterLand.Open(OuterLand.East+5,0),"Where one may go");
            Require(!OuterLand.Open(OuterLand.RiverX(1450),1450)&&!OuterLand.Open(OuterLand.PondX,OuterLand.PondZ),"Water is not drivable");
            Require(Math.Abs(OuterLand.RiverX(OuterLand.PondZ)-OuterLand.PondX)<OuterLand.PondR+OuterLand.RiverHalfWidth,"The river joins the reservoir");
            Require(WorldDistricts.At(0,0).Id=="SeoyulGu"&&WorldDistricts.At(1800,0).Id=="JongnoGu"&&WorldDistricts.At(OuterLand.IslandX,OuterLand.IslandZ).Id=="InmanGu"&&WorldDistricts.At(OuterLand.SunnyX,OuterLand.SunnyZ).Id=="HaetsalMyeon"&&WorldDistricts.At(OuterLand.PineX,OuterLand.PineZ).Id=="SolbatMyeon"&&WorldDistricts.At(OuterLand.ProvingX,OuterLand.ProvingZ).Id=="CheongryongGu","Administrative districts cover the radial world");
            bool crossing=false;foreach(var w in OuterLand.Ways)if(w.Name=="East"&&w.A.Gate>=0)for(double s=0;s<w.Length;s+=2)
            {
                OuterLand.At(w,s,0,out double x,out double z,out _,out _,out _);if(OuterLand.RiverDistance(x,z)>=OuterLand.RiverHalfWidth||OuterLand.Edge(x,z,out _,out _)>=0)continue;crossing=OuterLand.Open(x,z);break;
            }
            Require(crossing,"The east road crosses the river on its bridge");Debug.Log("VECTOR LAB OUTER GUIDES PASS | "+ways+" ways, the longest:"+all);
        });
        public static void Lanes()=>InSeoul(()=>
        {
            var net=CityLife.Streets();var router=new LaneRouter(net);var way=new List<int>();int start=-1;foreach(var l in net.Lanes)if(!l.IsConnector&&l.PointAt(l.Length*.5).X>-20&&l.PointAt(l.Length*.5).X<20){start=l.Id;break;}
            int outside=0;double least=9,longest=0;foreach(var l in net.Lanes)
            {
                var m=l.PointAt(l.Length*.5);if(!OuterLand.Beyond(m.X,m.Z)&&!OuterLand.Beyond(l.Start.X,l.Start.Z))continue;outside++;if(!l.IsConnector){double t=router.Find(start,l.Id,way),back=router.Find(l.Id,start,way);Require(!double.IsInfinity(t)&&!double.IsInfinity(back),F($"No way to lane {l.Id} at {m.X:F0} {m.Z:F0}"));longest=Math.Max(longest,t);}
                for(double s=0;s<l.Length;s+=2){var p=l.PointAt(s);double c=SpatialCity.Curb(p.X,p.Z,out _,out _);if(c<least)least=c;Require(c>1.2,F($"Lane {l.Id} at {p.X:F1} {p.Z:F1} is {c:F2} m from the edge"));}
            }
            Require(outside>40,"Lanes outside");Debug.Log(F($"VECTOR LAB OUTER LANES PASS | {outside} of {net.Lanes.Count} lanes, at least {least:F2} m to the edge, the farthest {longest/60:F1} min from the middle of the city"));
        });
    }
}
