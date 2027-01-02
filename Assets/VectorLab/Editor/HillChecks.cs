using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The road up the hill to the tower: how steep it is, that ground, kerbs and slopes agree, and that nothing stands on it.
    public static class HillChecks
    {
        public static void Drive(){SpatialCity.Use(SpatialCity.Plan.Seoul);try{Climb();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Hill: "+what);}
        public static void Run(){SpatialCity.Use(SpatialCity.Plan.Seoul);try{Road();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}Require(!SpatialCityHill.Here,"Only the big city has the hill");}
        public static void Visitors()
        {
            SpatialCity.Use(SpatialCity.Plan.Seoul);
            try
            {
                var life=new CityLife(0,1){Hour=14};
                life.Player.Position=new Game.Traffic.TrafficVector(SpatialCityHill.PeakX,SpatialCityHill.PeakZ-50);
                int riding=0,waiting=0,aboard=0,overlaps=0;
                for(int tick=0;tick<400/CityLife.Dt;tick++)
                {
                    life.Step();
                    if(tick%4==0)
                    {
                        var v=life.Visitors_;
                        for(int i=0;i<v.Count;i++)
                        {
                            var a=v[i];if(a.Doing==CityLife.Doing.Aboard||a.Seat>.2)continue;
                            for(int j=i+1;j<v.Count;j++)
                            {
                                var b=v[j];if(b.Doing==CityLife.Doing.Aboard||b.Seat>.2||Math.Abs(a.High-b.High)>1.2)continue;
                                if((a.Position-b.Position).Length<.32)overlaps++;
                            }
                        }
                    }
                    foreach(var p in life.Visitors_)
                    {
                        if(!p.InLift)continue;
                        riding++;
                        Require(Math.Abs(p.High-SpatialCityTower.Top.y-SpatialCityTower.Low-SpatialCityTower.Lift.Rise)<.02,"A visitor lost the moving cabin");
                    }
                    foreach(var car in life.Cars)
                    {
                        if(life.Waits(car)){waiting++;Require(car.Manned,"Nobody at the wheel of a waiting taxi");}
                        if(car.Fare?.Now!=CityLife.Ride_.Part.Rides)continue;
                        aboard++;
                        Require(car.Fare.Who.Cab==car&&car.Fare.Who.Doing==CityLife.Doing.Aboard,"Passenger lost the taxi");
                    }
                }
                // Player stands in a back corner of the lift while visitors board: nobody pins the player.
                var corner3=SpatialCityTower.At(-.92f,.88f);
                var corner=new Game.Traffic.TrafficVector(corner3.x,corner3.z);
                int trapped=0;
                for(int tick=0;tick<80/CityLife.Dt;tick++)
                {
                    life.FootHigh=SpatialCityTower.Top.y+SpatialCityTower.Low+SpatialCityTower.Lift.Rise;
                    life.OnFoot(corner,default);
                    life.Step();
                    if(tick%4!=0)continue;
                    foreach(var p in life.Visitors_)
                    {
                        if(!p.InLift)continue;
                        if((p.Position-corner).Length<.58)trapped++;
                    }
                }
                life.OffFoot();
                Debug.Log(F($"VECTOR LAB VISITORS | {life.Seen_} visits, {life.Ascents} lift rides, {waiting} waiting and {aboard} occupied taxi ticks, {overlaps} overlaps, {trapped} lift-corner traps"));
                Require(overlaps==0,F($"Tower visitors walked through each other ({overlaps} overlaps)"));
                Require(trapped==0,F($"Elevator visitor trapped player in corner ({trapped} ticks)"));
                Require(riding>0&&life.Ascents>0&&life.Seen_>10,"Visitors walk and take the lift");
                Require(waiting>0&&aboard>0,"Taxis wait and pick up passengers");
            }
            finally{SpatialCity.Use(SpatialCity.Plan.Town);}
        }
        // The player's own car goes up in the right lane, with its real wheels, and comes to the top.
        private static void Climb()
        {
            var s=CityChecks.Drive();double top=0,worst=0,sunk=9,kerb=9;int t=0;bool there=false;double along=0;string trace="";
            for(;t<120*220;t++)
            {
                var c=s.Center;double v=s.ForwardSpeed,want=14;var to=new Vector3(0,0,c.z+12);
                if(c.z>SpatialCityHill.GateZ-75&&!there)want=8;if(c.z>SpatialCityHill.GateZ-20)there=true;
                if(there)
                {
                    if(SpatialCityHill.Find(c.x,c.z,out double at,out double left,out double y,out _,out _,out _)){along=at;if(at>45){worst=Math.Max(worst,Math.Abs(left+1.65));sunk=Math.Min(sunk,c.y-y);kerb=Math.Min(kerb,SpatialCity.Curb(c.x,c.z,out _,out _));}}
                    if(along>SpatialCityHill.Length-14)break;SpatialCityHill.At(along+7+v*.45,-1.65,out double x,out double z,out _,out _,out _);to=new Vector3((float)x,0,(float)z);want=along<40?6:11;top=Math.Max(top,v);if(t%1200==0)trace+=F($" {along:F0}m {c.y:F0}m {v*3.6:F0}");
                }
                var h=s.Heading;h.y=0;to-=c;to.y=0;double off=Math.Atan2(Vector3.Dot(to,Vector3.Cross(Vector3.up,h)),Vector3.Dot(to,h));
                s.Step(new RefinedSpatialDrivingSession.Input(v<want?Mathf.Clamp01((float)(want-v)*.7f):0f,0f,v>want+.8?.35f:0f,Mathf.Clamp((float)off*2.2f,-1,1)));
            }
            string all=F($"{along:F0} m in {t/120.0:F0} s at up to {top*3.6:F0} km/h, {worst:F2} m off its lane, {kerb:F1} m from the kerb, middle at least {sunk:F2} m over the road,{trace}");
            Require(along>SpatialCityHill.Length-15&&s.Center.y>SpatialCityHill.Top-.5&&worst<1.6&&kerb>1&&sunk>.2&&sunk<1.2,"The car gets to the top: "+all);Debug.Log("VECTOR LAB HILL DRIVE PASS | "+all);
        }
        // The top: a car park one can drive into, with room behind every place, level ground and nothing solid where cars go.
        private static void Peak(RefinedDrivingTrack track)
        {
            var end=SpatialCityHill.Points[SpatialCityHill.Points.Length-1];
            foreach(var (what,d,level) in new (string,Func<double,double,double>,double)[]{("kerb",(x,z)=>SpatialCityHill.Edge(x,z,out _,out _),0),("railing",SpatialCityPeak.Paved,-.35)})
            {
                double half=SpatialCityHill.Half+(level<0?SpatialCityHill.Verge-.35:0);SpatialCityHill.At(SpatialCityHill.Length-26,half,out double ax,out double az,out _,out _,out _);SpatialCityHill.At(SpatialCityHill.Length-26,-half,out double bx,out double bz,out _,out _,out _);
                var line=SpatialCityPeak.Follow(d,level,ax,az,end.Dx,end.Dz,bx,bz);var last=line[line.Count-1];Require(line.Count*.35<600&&Math.Abs(last.X-bx)+Math.Abs(last.Z-bz)<2,F($"The {what} goes all round: {line.Count*.35:F0} m, ends at {last.X:F1} {last.Z:F1} instead of {bx:F1} {bz:F1}"));
                foreach(var p in line)Require(Math.Abs(d(p.X,p.Z)-level)<.08,F($"The {what} leaves its line at {p.X:F1} {p.Z:F1}"));
            }
            var field=SpatialCityScenery.CreateField();var near=new int[256];bool Clear(double x,double z,double room){int n=field.Select(x,z,(float)room,near);for(int i=0;i<n;i++){var b=field.Box(near[i]);if(b.Max.y>SpatialCityHill.Top+.3&&b.Min.y<SpatialCityHill.Top+1.5&&x>b.Min.x-room&&x<b.Max.x+room&&z>b.Min.z-room&&z<b.Max.z+room)return false;}return true;}
            var places=SpatialCityPeak.Places();Require(places.Count>=50,"Places: "+places.Count);places.AddRange(SpatialCityPeak.Rank());
            foreach(var p in places)
            {
                foreach(double f in new[]{-2.2,0,2.2})foreach(double s in new[]{-.95,.95}){double x=p.X+p.NoseX*f-p.NoseZ*s,z=p.Z+p.NoseZ*f+p.NoseX*s;Require(SpatialCityHill.Edge(x,z,out _,out _)<-.1&&track.Contains(new Vector3((float)x,0,(float)z))&&Math.Abs(SpatialCityHill.Rise(x,z)-SpatialCityHill.Top)<.01&&Clear(x,z,.1),F($"A place in row {p.Row} at {p.X:F1} {p.Z:F1} is level and free"));}
                if(p.Row<4)for(double f=3;f<8;f+=.5)Require(SpatialCityHill.Edge(p.X-p.NoseX*f,p.Z,out _,out _)<-.9&&Clear(p.X-p.NoseX*f,p.Z,.9),F($"Room to drive behind the place at {p.X:F1} {p.Z:F1}"));
            }
            for(double x=SpatialCityHill.PeakX-30;x>SpatialCityPeak.LotX+SpatialCityPeak.LotHalfX-8;x-=.5)foreach(double s in new[]{-3.1,0,3.1})Require(SpatialCityHill.Edge(x,SpatialCityPeak.LotZ+s,out _,out _)<-.9&&Clear(x,SpatialCityPeak.LotZ+s,.9),F($"The way into the car park is open at {x:F1}"));
            for(int i=0;i<720;i++)foreach(double r in new[]{25.0,29,32}){double a=i*Math.PI/360,x=SpatialCityHill.PeakX+r*Math.Cos(a),z=SpatialCityHill.PeakZ+r*Math.Sin(a);Require(Clear(x,z,1),F($"The round road is open at {x:F1} {z:F1}"));}
            var life=new CityLife(0,0);int parked=0,taxis=0;foreach(var c in life.Cars){if(life.Waits(c)){Require(c.Manned,"A driver at the rank");taxis++;continue;}if(!c.Parked||Math.Abs(c.Ground-SpatialCityHill.Top)>.01)continue;double x=c.Home.X-SpatialCityHill.PeakX,z=c.Home.Z-SpatialCityHill.PeakZ;if(x*x+z*z>120*120)continue;if(c.Kind==CityLife.Kind.Taxi)taxis++;else parked++;}
            Require(parked>20&&parked<places.Count-14&&taxis==3,"Cars at the top: "+parked+" and taxis "+taxis);Debug.Log("VECTOR LAB PEAK PASS | "+(places.Count-4)+" places, "+parked+" cars, "+taxis+" taxis");
        }
        private static void Road()
        {
            Require(SpatialCityHill.Here,"There is a road");var p=SpatialCityHill.Points;double steep=0,bend=0,change=0,close=1e9;int worstAt=0;
            for(int i=1;i<p.Length;i++)
            {
                double g=(p[i].Y-p[i-1].Y)/2;steep=Math.Max(steep,Math.Abs(g));if(i>1){double c=Math.Abs(g-(p[i-1].Y-p[i-2].Y)/2);if(c>change){change=c;worstAt=i*2;}}
                bend=Math.Max(bend,Math.Abs(Math.IEEERemainder(Math.Atan2(p[i].Dz,p[i].Dx)-Math.Atan2(p[i-1].Dz,p[i-1].Dx),2*Math.PI))/2);
                for(int k=0;k<i-40;k++)close=Math.Min(close,Math.Sqrt((p[i].X-p[k].X)*(p[i].X-p[k].X)+(p[i].Z-p[k].Z)*(p[i].Z-p[k].Z)));
            }
            var end=p[p.Length-1];string all=F($"{SpatialCityHill.Length:F0} m up to {SpatialCityHill.Top:F0} m, {steep*100:F1} % steep, bends of {1/bend:F0} m, slope changes {change*100:F2} % in 2 m at {worstAt} m, {close:F0} m between two turns, ends at {end.X:F0} {end.Z:F0}");
            Require(steep<.115&&bend<1/22.0&&change<.012&&close>30&&Math.Abs(end.Y-SpatialCityHill.Top)<.01,all);
            // All of it lies within the map and on the picture of the town, also behind the peak.
            var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City);for(double s=0;s<=SpatialCityHill.Length;s+=2)foreach(double left in new[]{-15.0,0,15})
            {SpatialCityHill.At(s,left,out double x,out double z,out _,out _,out _);Require(track.Contains(new Vector3((float)x,0,(float)z)),F($"Outside of the map {s:F0} m up the road, at {x:F0} {z:F0}"));Require(z<TownPicture.Z0+TownPicture.Height/(double)TownPicture.Metre-5,F($"Not on the picture of the town {s:F0} m up the road, at {x:F0} {z:F0}"));}
            Peak(track);var terrain=SpatialTerrain.CreateCity();var random=new System.Random(3);double worst=0,jump=0;int road=0,n=0;string place="";
            for(int i=0;i<30000;i++)
            {
                double x,z;if(i%5==0){double a=random.NextDouble()*6.283,r=random.NextDouble()*52;x=SpatialCityHill.PeakX+r*Math.Cos(a);z=SpatialCityHill.PeakZ+r*Math.Sin(a);}
                else SpatialCityHill.At(random.NextDouble()*SpatialCityHill.Length,(random.NextDouble()-.5)*13,out x,out z,out _,out _,out _);
                double y=terrain.Height(x,z,out double dx,out double dz);const double e=1e-4;double nx=(terrain.Height(x+e,z,out _,out _)-terrain.Height(x-e,z,out _,out _))/(2*e),nz=(terrain.Height(x,z+e,out _,out _)-terrain.Height(x,z-e,out _,out _))/(2*e);
                double off=Math.Max(Math.Abs(nx-dx),Math.Abs(nz-dz));n++;if(off>.06)worst++;for(int k=0;k<4;k++){double was=jump;jump=Math.Max(jump,Math.Abs(terrain.Height(x+(k<2?(k*2-1)*.02:0),z+(k<2?0:(k*2-5)*.02),out _,out _)-y));if(jump>was)place=F($"{x:F1} {z:F1}");}if(SpatialCity.Curb(x,z,out _,out _)>0)road++;
            }
            Require(worst<n*.004&&jump<.03,F($"Slopes agree with the ground: {worst} of {n} off, jumps of {jump:F3} m at {place}; ")+all);Require(road>n*.5,"The road is a road: "+road+" of "+n);
            foreach(var h in SpatialCityScenery.Buildings)if(h.Solid)foreach(double x in new[]{h.X0,h.X1,(h.X0+h.X1)*.5})foreach(double z in new[]{h.Z0,h.Z1,(h.Z0+h.Z1)*.5})Require(!SpatialCityHill.Around(x,z)||SpatialCityHill.Edge(x,z,out _,out _)>3,F($"A house on the road at {x:F0} {z:F0}"));
            // Cars that drive up and round the tower stay on it.
            var net=new CityLife(0,0,parked:false).World.Network;int lanes=0;double least=9;foreach(var l in net.Lanes)for(double s=0;s<l.Length;s+=1){var at=l.PointAt(s);if(!SpatialCityHill.Around(at.X,at.Z)||at.Z<SpatialCityHill.GateZ+16)continue;lanes++;double k=SpatialCity.Curb(at.X,at.Z,out _,out _);least=Math.Min(least,k);Require(k>1.1,F($"A lane {k:F2} m from the kerb at {at.X:F0} {at.Z:F0}, {l.Turn} {s:F0} of {l.Length:F0}"));}
            Require(lanes>2000,"Lanes lead up: "+lanes);
            Debug.Log("VECTOR LAB HILL PASS | "+all+F($", lanes {least:F1} m from the kerb"));
        }
    }
}
