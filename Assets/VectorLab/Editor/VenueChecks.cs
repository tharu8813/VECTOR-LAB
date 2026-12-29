using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The larger places of the towns: all of them are there, one gets to everything in them on foot, and what they offer works.
    public static class VenueChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Venues: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        public static void Places(){There();SpatialCity.Use(SpatialCity.Plan.Seoul);try{There();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}
        private static void There()
        {
            var all=SpatialCityVenues.All;var count=new Dictionary<SpatialCityVenues.Sort,int>();foreach(var s in all)count[s.Sort]=count.TryGetValue(s.Sort,out int n)?n+1:1;string missing="";
            // Each has a name of its own, in both languages.
            foreach(bool korean in new[]{true,false})
            {
                var names=new HashSet<string>();foreach(var s in SpatialCityVenues.All)Require(names.Add(SpatialCityNames.Of(s,korean)),"Two places called "+SpatialCityNames.Of(s,korean));
                for(int k=0;k<SpatialCityStation.Sites.Length;k++)Require(names.Add(SpatialCityNames.Fuel(k,korean))&&names.Add(SpatialCityNames.Workshop(k,korean)),"Two called "+SpatialCityNames.Fuel(k,korean));
                for(int k=0;k<SpatialCityParking.Sites.Length;k++)Require(names.Add(SpatialCityNames.Parking(k,korean)),"Two called "+SpatialCityNames.Parking(k,korean));
                for(int k=0;k<SpatialCityScenery.ShopKinds;k++)Require(SpatialCityNames.Shop(k,korean)!=""&&names.Add(SpatialCityNames.Shop(k,korean)),"Two shops called "+SpatialCityNames.Shop(k,korean));
            }
            // The small town has one school, a primary one.
            foreach(var d in SpatialCityVenues.Designs)if((SpatialCity.Seoul||!SpatialCityVenues.Taught(d.Sort)||d.Sort==SpatialCityVenues.Sort.School)&&(!count.TryGetValue(d.Sort,out int n)||n<d.Count))missing+=" "+d.Sort+" "+n+"/"+d.Count;
            Require(missing=="","Some have no place in "+SpatialCity.Current+":"+missing);var houses=SpatialCityScenery.Buildings;int own=0,blocked=0,points=0;string bad="";
            foreach(var h in houses)if(h.Venue!=null)own++;foreach(var s in all)if(s.Loose||s.Far)own++;Require(own==all.Length,"Each has a house: "+own+" of "+all.Length);
            foreach(var s in all)
            {
                foreach(var h in houses)if(h.Venue!=s&&h.Solid)Require(h.X1<=s.GX0+.01f||h.X0>=s.GX1-.01f||h.Z1<=s.GZ0+.01f||h.Z0>=s.GZ1-.01f,F($"{s.Sort} is built into another house at {s.Middle}"));
                Require(SpatialCityStation.Of(s.Middle.x,s.Middle.z,2)<0,"On a station: "+s.Sort);
                var world=new FootWorld(field:SpatialCityScenery.CreateField()){House=new Indoor(s)};var seen=new HashSet<int>();
                foreach(var (at,along,half,high,glass) in world.House.Doors)
                {
                    // From the pavement through the door.
                    float yard=s.Side==0?s.X0-s.GX0:s.Side==1?s.GX1-s.X1:s.Side==2?s.Z0-s.GZ0:s.GZ1-s.Z1;for(float o=-(yard+.2f);o<1;o+=.1f){var p=at+s.Into*o;Require(Free(world,p.x,p.z,SpatialCityScenery.Base+.02),F($"The way into {s.Sort} is blocked {o:F1} m from the door at {p}"));}
                }
                for(int room=0;room<world.House.Rooms.Count;room++)
                {
                    var r=world.House.Rooms[room];Vector3 from=r.At(s.Design.Doors[0].X,.6f);if(r.Down)from=r.At(ShopRooms.StairWide*.5f,ShopRooms.StairFrom+ShopRooms.StairLong+.5f);if(room>0&&!r.Down)foreach(var t in world.House.Things)if(t.Room==room&&t.What==ShopRooms.Use.Elevator)from=t.At;
                    var reached=Flood(world,r,from,out const_ g);if(reached==null){bad+=F($"\n{s.Sort} {r.Fit}: no room to stand where one comes in");continue;}
                    if(r.Up){bool foot=Reached(reached,g,ShopRooms.StairWide*.5f,ShopRooms.StairFrom-.5f,.3f);if(!foot)bad+=F($"\n{s.Sort} {r.Fit}: no way to the stairs");}
                    foreach(var t in world.House.Things)
                    {
                        if(t.Room!=room||t.What==ShopRooms.Use.Staff||t.Taken)continue;points++;r.Local(t.At.x,t.At.z,out float a,out float b);float reach=t.What==ShopRooms.Use.Seat?1.05f:t.What==ShopRooms.Use.Table?1.3f:t.What==ShopRooms.Use.Rack?.6f:.4f;
                        if(!Reached(reached,g,a,b,reach)){blocked++;if(blocked<60)bad+=F($"\n{s.Sort} {r.Fit}: {t.What} at {a:F1} {b:F1} of {r.W:F1} {r.D:F1}");}
                    }
                }
            }
            Require(bad=="",F($"{blocked} of {points} out of reach in {SpatialCity.Current}:")+bad);
            Debug.Log(F($"VECTOR LAB VENUES PASS | {SpatialCity.Current}: {all.Length} places of {count.Count} kinds, {points} things to use within reach"));
        }
        // One goes into an ordinary shop as well, and comes to its clerk and its chairs.
        public static void Shops()
        {
            int shops=0,things=0,far=0;string bad="";var lost=new SortedDictionary<string,int>();var cut=new SortedDictionary<string,int>();var field=SpatialCityScenery.CreateField();var wide=new HashSet<int>();var deep=new HashSet<int>();int k=0;
            foreach(var p in SpatialCityPlaces.All)
            {
                if(p.Kind!=SpatialCityPlaces.Kind.Shop)continue;wide.Add((int)((p.Room.R-p.Room.L)*2));deep.Add((int)(p.Room.Depth*4));if(k++%5!=0)continue;shops++;var world=new FootWorld(field:field){House=new Indoor(p)};var r=world.House.Rooms[0];r.Local(p.Door.x,p.Door.z,out float a,out _);
                for(float o=-.75f;o<.6f;o+=.1f){var q=r.At(a,o);if(!Free(world,q.x,q.z,SpatialCityScenery.Base+.02)){bad+=F($"\n{r.Fit} at {p.Door}: the door is blocked at {o:F1}, room {r.W:F1} {r.D:F1} in {p.House.X0} {p.House.X1} {p.House.Z0} {p.House.Z1} venue {p.House.Venue?.Sort} shops {p.House.Shops} by {What(field,q)}");break;}}
                var reached=Flood(world,r,r.At(a,.5f),out const_ g);if(reached==null){bad+=F($"\n{r.Fit} at {p.Door}: no room inside");continue;}
                foreach(var t in world.House.Things){if(t.What==ShopRooms.Use.Table||t.Taken)continue;things++;r.Local(t.At.x,t.At.z,out float x,out float z);if(!Reached(reached,g,x,z,t.What==ShopRooms.Use.Staff?2.2f:t.What==ShopRooms.Use.Seat?1.05f:.75f)){far++;string key=r.Fit+" "+t.What;lost[key]=lost.TryGetValue(key,out int c0)?c0+1:1;}else{string key=r.Fit+" "+t.What;cut[key]=cut.TryGetValue(key,out int c1)?c1+1:1;}}
            }
            Require(bad=="","Shops one cannot enter:"+bad);string which="";foreach(var q in lost)which+=F($"\n{q.Key} {q.Value} lost, {(cut.TryGetValue(q.Key,out int c2)?c2:0)} reached");Require(far<things*.12f,F($"{far} of {things} things in the shops are out of reach{which}"));Require(wide.Count>=5&&deep.Count>=5,F($"Shops differ in size: {wide.Count} widths, {deep.Count} depths"));
            Debug.Log(F($"VECTOR LAB SHOPS PASS | {shops} shops entered, {things-far} of {things} things within reach, {wide.Count} widths, {deep.Count} depths"));
        }
        private static string What(SpatialObstacleField field,Vector3 q)
        {var near=new int[SpatialObstacleField.Slots];int n=field.Select(q.x,q.z,.6f,near);string all="";for(int i=0;i<n;i++){var b=field.Box(near[i]);if(b.Max.y>.4f&&b.Min.x-.35<q.x&&b.Max.x+.35>q.x&&b.Min.z-.35<q.z&&b.Max.z+.35>q.z)all+=F($"[{b.Min} {b.Max}]");}return all;}
        // Buying, cooking, eating, and the money for it.
        public static void Trade()
        {
            var w=new TownWallet();int all=w.Account+w.Cash;Require(w.Withdraw(100000)&&w.Account+w.Cash==all&&!w.Withdraw(int.MaxValue)&&w.Deposit(50000)&&!w.Deposit(1000000000)&&!w.Pay(-5)&&!w.PayCash(-1),"Money moves and does not appear");
            Require(w.Borrow(1000000)&&w.Loan==1000000&&!w.Borrow(TownWallet.MostLoan)&&w.Repay()==1000000&&w.Loan==0&&w.Account+w.Cash==all,"A loan is paid back");
            foreach(ShopRooms.Fit fit in Enum.GetValues(typeof(ShopRooms.Fit)))
            {
                var menu=TownMenus.Of(fit);if(menu==null)continue;foreach(var item in menu)
                {
                    Require(item.Eaten&&item.Won>0&&item.Korean!=""&&item.English!="","Sold and eaten: "+item.English);var o=new TownOrder();Require(!o.Place(w,0)&&o.Add(item)&&o.Add(menu[0]),"An empty order is none");int before=w.Account,sum=o.Sum;Require(o.Place(w,10)&&w.Account==before-sum&&!o.Add(item)&&!o.Place(w,10),"Paid once");
                    Require(!o.Step(10.5)&&!o.Serve()&&o.ReadyAt<40&&o.Step(o.ReadyAt)&&!o.Step(99)&&o.Serve(),"It takes its time in the kitchen");int bites=0;for(int turn=0;turn<60&&o.Now==TownOrder.State.Served;turn++){int i=o.Next(turn);float left=o.Left(i);o.Bite(i);bites++;Require(o.Left(i)<left,"Every bite counts");}
                    Require(o.Now==TownOrder.State.Eaten&&bites==item.Bites+menu[0].Bites&&o.Next(0)<0,"Eaten up: "+item.English);w.Deposit(0);if(w.Account<100000)w.Borrow(1000000);
                }
            }
            var poor=new TownWallet();while(poor.Pay(500000)){}var dear=new TownOrder();for(int i=0;i<6;i++)dear.Add(TownMenus.Pub[0]);while(poor.Pay(10000)){}Require(!dear.Add(TownMenus.Pub[1])&&!dear.Place(poor,0)&&dear.Now==TownOrder.State.Choosing,"No food without money");
            foreach(int sheet in new[]{16,17,18,19,20,21,22,23,24,26,27,28,30,32,35,56})foreach(var item in TownMenus.Shelf(sheet,ShopRooms.Fit.Market))Require(item.Won>0,"Goods have a price");
            Debug.Log(F($"VECTOR LAB TRADE PASS | {w.Spent} won spent, {TownMenus.Burger.Length+TownMenus.Coffee.Length+TownMenus.Korean.Length+TownMenus.Kitchen.Length} dishes and more"));
        }
        // The lane of the burger house: wide enough for the car, level, open to the street, and a clerk gets to every table.
        public static void Lanes(){Lane();SpatialCity.Use(SpatialCity.Plan.Seoul);try{Lane();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}
        private static void Lane()
        {
            var terrain=SpatialTerrain.CreateCity();var field=SpatialCityScenery.CreateField();SpatialCityScenery.CreateMeshes();var near=new int[SpatialObstacleField.Slots];int lots=0,seats=0,served=0;double least=9;
            foreach(var s in SpatialCityVenues.All)
            {
                if(s.Lot)
                {
                    lots++;var line=DriveThru.Line(s);var stops=new HashSet<DriveThru.Stop>();for(int i=0;i+1<line.Length;i++)
                    {
                        var d=line[i+1]-line[i];float l=d.magnitude;var way=d/l;var side=new Vector3(way.z,0,-way.x);for(float t=0;t<l;t+=.25f)
                        {
                            var c=line[i]+way*t;stops.Add(DriveThru.Where(s,c,way));double slopeMost=0;foreach(float a in new[]{-2.3f,0,2.3f})foreach(float b in new[]{-.95f,0,.95f})
                            {
                                var p=c+way*a+side*b;terrain.Height(p.x,p.z,out double dx,out double dz);if(s.Kerb-p.x>.7f)slopeMost=Math.Max(slopeMost,Math.Sqrt(dx*dx+dz*dz));int n=field.Select(p.x,p.z,1.2f,near);
                                for(int k=0;k<n;k++){var box=field.Box(near[k]);if(box.Max.y<.3f)continue;double ex=Math.Max(0,Math.Max(box.Min.x-p.x,p.x-box.Max.x)),ez=Math.Max(0,Math.Max(box.Min.z-p.z,p.z-box.Max.z)),gap=Math.Sqrt(ex*ex+ez*ez);if(s.Kerb-p.x<0)continue;least=Math.Min(least,gap);Require(gap>.12,F($"Something in the lane at {p}: {box.Min} to {box.Max}, side {b}"));}
                            }
                            Require(slopeMost<.12,F($"The lane is level at {c}: {slopeMost:F2}"));
                        }
                    }
                    Require(stops.Count==4,"All three stops lie on the way: "+stops.Count);
                    foreach(bool pay in new[]{true,false})
                    {
                        // Somebody stands free behind each counter, with the car before them.
                        var at=s.Booth(pay);int clerks=0;foreach(var g in SpatialCityScenery.Guests)if(g.Staff&&(g.Position-at-Vector3.up*g.Position.y).magnitude<.05f)clerks++;Require(clerks==1,"One clerk at the window: "+clerks);
                        int n=field.Select(at.x,at.z,1.2f,near);for(int k=0;k<n;k++){var box=field.Box(near[k]);if(box.Max.y<.3f||box.Min.y>1.9f)continue;double ex=Math.Max(0,Math.Max(box.Min.x-at.x,at.x-box.Max.x)),ez=Math.Max(0,Math.Max(box.Min.z-at.z,at.z-box.Max.z));Require(Math.Sqrt(ex*ex+ez*ez)>.17,F($"Room for the clerk at {at}: {box.Min} to {box.Max}"));}
                        var car=DriveThru.At(s,pay?DriveThru.Stop.Pay:DriveThru.Stop.Fetch)-at;Require(Vector3.Dot(car.normalized,SpatialCityVenues.Site.BoothOut(pay))>.98f&&car.magnitude<2.7f,F($"The clerk faces the car: {car}"));
                    }
                }
                if(!s.Design.Food)continue;var house=new Indoor(s);
                for(int room=0;room<house.Rooms.Count;room++)
                {
                    Indoor.Thing clerk=null;foreach(var t in house.Things)if(t.Room==room&&t.What==ShopRooms.Use.Staff)clerk=t;if(clerk==null)continue;
                    foreach(var t in house.Things)if(t.Room==room&&t.What==ShopRooms.Use.Seat){seats++;var way=house.Route(room,clerk.At,t.At);if(way!=null&&(way[way.Count-1]-t.At).magnitude<1.5f)served++;}
                }
            }
            Require(lots==(SpatialCity.Seoul?6:2),"Burger houses with a lane: "+lots);Require(served>seats*.9,F($"Clerks get to the tables: {served} of {seats}"));Debug.Log(F($"VECTOR LAB DRIVE-THRU PASS | {SpatialCity.Current}: {lots} lanes, {least:F2} m to the nearest wall, {served} of {seats} seats served"));
        }
        // Up the stairs and down again on foot, step by step as the game does it.
        public static void Stairs()
        {
            int climbed=0;foreach(var s in SpatialCityVenues.All)
            {
                var house=new Indoor(s);var r=house.Rooms[0];if(s.Sunk){Under(s,house);climbed++;continue;}if(!r.Up)continue;double y=r.Corner.y;double Ground(double x,double z){double f=house.Floor(x,y,z);return double.IsNaN(f)?SpatialCityScenery.Base:f;}
                var world=new FootWorld(Ground,SpatialCityScenery.CreateField()){House=house};var from=r.At(.8f,.8f);var p=new FootPlayer(new Game.Traffic.TrafficVector(from.x,from.z),Math.Atan2(r.Into.z,r.Into.x));float top=house.Rooms[1].Corner.y;
                void Go(Vector3 to,float seconds){for(int i=0;i<seconds*120;i++){var d=new Game.Traffic.TrafficVector(to.x,to.z)-p.Position;world.Gather(p.Position,new FootWorld.Hull{At=new Game.Traffic.TrafficVector(9000,9000),HalfLength=2,HalfWidth=1});p.Step(d.Length<.15?default:d.Normalized,false,world);y=Ground(p.Position.X,p.Position.Z);}}
                Go(r.At(.8f,ShopRooms.StairFrom+ShopRooms.StairLong+.7f),11);Require(Math.Abs(y-top)<.05,F($"Up the stairs of {s.Sort}: at {y:F2} m of {top:F2}, {p.Position.X:F1} {p.Position.Z:F1}"));Go(r.At(.8f,.7f),11);Require(Math.Abs(y-r.Corner.y)<.05,F($"Down the stairs of {s.Sort}: at {y:F2}"));climbed++;
            }
            MetroChecks.Run();Open();SpatialCity.Use(SpatialCity.Plan.Seoul);try{Open();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}
            Require(climbed>8,"Houses with two storeys: "+climbed);Debug.Log(F($"VECTOR LAB STAIRS PASS | {climbed} houses climbed on foot"));
        }
        // No ground lies over the stairs to the trains, but there is some beside them.
        private static void Open()
        {
            var wells=SpatialCityVenues.Wells();Require(wells.Length==SpatialCityEntrances.All.Length,"Stairs into the ground: "+wells.Length);var over=new int[wells.Length];var beside=new int[wells.Length];var by=new string[wells.Length];
            foreach(var piece in SpatialCityScenery.CreateMeshes())
            {
                var v=piece.Mesh.Vertices;var t=piece.Mesh.High;for(int i=0;i<t.Length;i+=3)
                {
                    Vector3 a=v[t[i]],b=v[t[i+1]],c=v[t[i+2]];if(Math.Max(a.y,Math.Max(b.y,c.y))>.5f)continue;bool Holds(float x,float z){float S(Vector3 p,Vector3 q)=>(q.x-p.x)*(z-p.z)-(q.z-p.z)*(x-p.x);float s0=S(a,b),s1=S(b,c),s2=S(c,a);return s0>0&&s1>0&&s2>0||s0<0&&s1<0&&s2<0;}
                    for(int w=0;w<wells.Length;w++){var q=wells[w];float mx=(q.X0+q.X1)*.5f+.013f,mz=(q.Z0+q.Z1)*.5f+.017f;foreach(float f in new[]{-.45f,-.2f,0,.2f,.45f}){float x=mx+(q.X1-q.X0)*f,z=mz+(q.Z1-q.Z0)*f;if(Holds(x,z)){over[w]++;by[w]+=" "+piece.Part+F($" at {a.y:F2}");}}if(Holds(q.X0-.33f,mz)||Holds(q.X1+.33f,mz)||Holds(mx,q.Z1+.4f)||Holds(mx,q.Z0-.4f))beside[w]++;}
                }
            }
            for(int w=0;w<wells.Length;w++)Require(over[w]==0&&beside[w]>0,F($"The well at {wells[w]} in {SpatialCity.Current}: {over[w]} faces over it, {beside[w]} beside;{by[w]}"));
        }
        // Every way down is one place with the hall: from the street over the stairs and through the passage to a gate and back, without
        // a jump or a gap in a wall, and everything in the hall is within reach.
        public static void Entrances()
        {
            Exits();Stations();SpatialCity.Use(SpatialCity.Plan.Seoul);try{Exits();Stations();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}
        }
        // No two ways down on one side of the street beside each other: the second one of a station lies across it.
        private static void Exits()
        {
            string log="";int across=0;foreach(var w in SpatialCityEntrances.Ways)
            {
                var s=w.Station;string name=MetroLine.Name(MetroLine.Stop(s),false);if(s.Loose||s.Far)continue;Require(w.Exits.Count>=1&&w.Exits.Count<=2,name+": "+w.Exits.Count+" exits");if(w.Exits.Count<2){log+=" "+name+" one;";continue;}
                var a=w.Exits[0];var b=w.Exits[1];across++;float beyond=Vector3.Dot(new Vector3(b.X-a.X,0,b.Z-a.Z),s.Out);Require(b.Across&&!a.Across&&beyond>10,F($"{name}: exit 2 only {beyond:F1} m towards the other side"));log+=F($" {name} {beyond:F0} m apart;");
                bool Road(float f){var p=new Vector3(a.X+(b.X-a.X)*f,0,a.Z+(b.Z-a.Z)*f);var k=SpatialCity.BlockAt(p.x,p.z);return k==null||p.x<k.X0||p.x>k.X1||p.z<k.Z0||p.z>k.Z1;}int road=0;for(int i=1;i<40;i++)if(Road(i/40f))road++;Require(road>2,name+": no street between the exits");
            }
            // The stations of the small town lie at its rim: beyond the street there are fields.
            if(SpatialCity.Seoul)Require(across>=4,F($"{SpatialCity.Current}: stations with an exit on either side: {across} |{log}"));Debug.Log(F($"VECTOR LAB EXITS PASS | {SpatialCity.Current}: {across} stations with one on either side of the street |{log}"));
        }
        private static void Stations()
        {
            var all=SpatialCityEntrances.All;var field=SpatialCityScenery.CreateField();var track=MetroTrack.Current;double nearest=99;string log="",bad="";var nobody=new FootWorld.Hull{At=new Game.Traffic.TrafficVector(9000,9000),HalfLength=2,HalfWidth=1};
            foreach(var ways in SpatialCityEntrances.Ways)
            {
                var site=ways.Station;var house=new Indoor(site);var r=house.Rooms[0];string town=MetroLine.Name(MetroLine.Stop(site),false);double level=r.Corner.y;Require(Math.Abs(level-SpatialCityScenery.Base+SpatialCityEntrances.Deep)<.03,F($"{town}: the hall lies at {level:F2}"));
                double y=0;double Ground(double x,double z){double f=y<-1.5?house.Floor(x,y,z):double.NaN;if(double.IsNaN(f))f=SpatialCityEntrances.Floor(x,y,z);return double.IsNaN(f)?SpatialCityScenery.Base:f;}
                var street=new FootWorld(Ground,field){City=true};var below=new FootWorld(Ground,field){City=true,House=house,Below=true};
                Indoor.Thing gate=null;foreach(var t in house.Things)if(t.What==ShopRooms.Use.GateIn&&t.Arg==0)gate=t;Require(gate!=null,town+": a gate");
                foreach(var e in ways.Exits)
                {
                    string name=F($"{town}, exit {e.Number}");
                    foreach(float lane in new[]{-1.04f,0,1.04f})
                    {
                        y=SpatialCityScenery.Base;var from=e.At(lane,-2.2f);var p=new FootPlayer(new Game.Traffic.TrafficVector(from.x,from.z),Math.Atan2(e.Into.z,e.Into.x));float widest=0;double low=0;
                        bool Go(Vector3 to,float seconds,bool run=true){var goal=new Game.Traffic.TrafficVector(to.x,to.z);for(int i=0;i<seconds*120;i++){var d=goal-p.Position;if(d.Length<.2)return true;var world=y<-1.5?below:street;world.Gather(p.Position,nobody);p.Step(d.Normalized*(d.Length<1?Math.Max(.35,d.Length):1),run&&d.Length>3.5,world);double was=y;y=Ground(p.Position.X,p.Position.Z);widest=Math.Max(widest,(float)Math.Abs(y-was));low=Math.Min(low,y);}return false;}
                        var way=ways.WayIn(e,0);bool there=Go(e.At(lane,SpatialCityEntrances.To),16);for(int i=3;i<way.Count&&there;i++)there=Go(r.At(way[i].x,way[i].z),30);there=there&&Go(r.At(11,2.2f),20)&&Go(gate.At,12);r.Local(p.Position.X,p.Position.Z,out float a,out float b);
                        if(!there||Math.Abs(y-level)>.03){bad+=F($"\n{name}, {lane:F1}: down only to {a:F1} {b:F1} at {y:F2} m");continue;}
                        Go(r.At(11,2.2f),12);for(int i=way.Count-1;i>=3;i--)there=there&&Go(r.At(way[i].x,way[i].z),30);there=there&&Go(e.At(lane,SpatialCityEntrances.To),12)&&Go(from,20);
                        if(!there||Math.Abs(y-SpatialCityScenery.Base)>.01)bad+=F($"\n{name}, {lane:F1}: up only to {p.Position.X:F1} {p.Position.Z:F1} at {y:F2} m");if(widest>.05f)bad+=F($"\n{name}, {lane:F1}: a drop of {widest:F2} m");
                        // Not through the walls beside the steps.
                        if(!there)continue;Go(e.At(lane,5),9);Go(e.At(lane>0?4:-4,5),3);e.Local(p.Position.X,p.Position.Z,out float side,out _);if(Math.Abs(side)>SpatialCityEntrances.Half)bad+=F($"\n{name} has no walls: {side:F2}");
                    }
                    // Over the passage one walks on the pavement; a car does not fit between the posts; the train is far below.
                    var over=e.At(0,9);y=SpatialCityScenery.Base;Require(double.IsNaN(SpatialCityEntrances.Floor(over.x,y,over.z)),name+": the pavement over it");
                    int posts=0;for(float s=-1.5f;s<1.5f;s+=.02f){var q=e.At(s,.1f,.4f);var found=street.Solids(new Game.Traffic.TrafficVector(q.x,q.z),.001,SpatialCityScenery.Base);if(found.Count>0)posts++;}Require(posts>=8,name+": posts "+posts);
                }
                // Whoever feels along all walls from the hall never leaves the rooms, and comes to every stair.
                {
                    const float step=.25f;y=level;var seen=new HashSet<(int,int)>();var next=new Queue<(int,int)>();int first=(int)(12/step),second=(int)(2.5f/step);seen.Add((first,second));next.Enqueue((first,second));int left=0;var feet=new HashSet<int>();
                    while(next.Count>0&&seen.Count<200000)
                    {
                        var c=next.Dequeue();foreach(var (i,k) in new[]{(1,0),(-1,0),(0,1),(0,-1)})
                        {
                            var q=(c.Item1+i,c.Item2+k);if(seen.Contains(q))continue;var at=r.At(q.Item1*step,q.Item2*step);if(!Free(below,at.x,at.z,level))continue;y=level;double f=house.Floor(at.x,y,at.z);if(double.IsNaN(f))f=SpatialCityEntrances.Floor(at.x,y,at.z);
                            seen.Add(q);if(double.IsNaN(f)){if(left++<6)bad+=F($"\n{town}: out of the rooms at {q.Item1*step:F1} {q.Item2*step:F1}");continue;}if(Math.Abs(f-level)>.5)continue;foreach(var e in ways.Exits){e.Local(at.x,at.z,out float side,out float ahead);if(Math.Abs(side)<1&&ahead>SpatialCityEntrances.To&&ahead<SpatialCityEntrances.End)feet.Add(e.Number);}next.Enqueue(q);
                        }
                    }
                    if(feet.Count!=ways.Exits.Count)bad+=F($"\n{town}: {feet.Count} of {ways.Exits.Count} stairs from the hall");
                }
                y=level;var reached=Flood(below,r,r.At(12,2.5f),out const_ g);Require(reached!=null,town+": room in the hall");int things=0;var kinds=new SortedDictionary<string,int>();
                foreach(var t in house.Things)
                {
                    if(t.Room!=0||t.What==ShopRooms.Use.Staff)continue;things++;kinds.TryGetValue(t.What.ToString(),out int n);kinds[t.What.ToString()]=n+1;r.Local(t.At.x,t.At.z,out float a,out float b);float reach=t.What==ShopRooms.Use.Seat?1.05f:t.What==ShopRooms.Use.Table?1.3f:t.What==ShopRooms.Use.Rack?.6f:.4f;if(!Reached(reached,g,a,b,reach))bad+=F($"\n{town}: {t.What} at {a:F1} {b:F1} is out of reach");
                }
                foreach(var want in new[]{"Atm","TopUp","TicketMachine","Desk","Toilet","Sink","Locker","Checkout","Rack","Kiosk","Pickup","GateIn","GateOut"})if(!kinds.ContainsKey(want))bad+="\n"+town+" has no "+want;
                for(double s=0;s<track.Length;s+=1){var t=track.At(s);foreach(var p in ways.Pieces)for(float x=p.X0;x<=p.X1;x+=1)for(float z=p.Z0;z<=p.Z1;z+=1){var q=site.At(x,z,site.LevelY(0));if(Math.Abs(t.x-q.x)<3&&Math.Abs(t.z-q.z)<3)nearest=Math.Min(nearest,q.y-t.y);}}
                log+=F($" {town} {ways.Exits.Count} exits, {things} things;");
            }
            Require(bad=="",F($"{SpatialCity.Current}:")+bad);Require(nearest>4.2,"The train under a passage: "+nearest);Debug.Log(F($"VECTOR LAB ENTRANCES PASS | {SpatialCity.Current}: {all.Length} ways down, the train at least {nearest:F1} m under them |{log}"));
        }
        // Down to the trains and up again; the ground leaves the stairs open, and the train and the doors fit together.
        private static void Under(SpatialCityVenues.Site s,Indoor house)
        {
            var top=house.Rooms[0];var low=house.Rooms[1];Require(top.Corner.y+top.Tall<0&&top.Down&&!top.Up&&low.Up&&low.Down==house.Rooms.Count>2&&low.Corner.y<-3,F($"The platform lies under the street: {low.Corner.y:F2}"));Require(s.Public==0,F($"No storey over the ground: {s.Public:F2}"));
            double y=top.Corner.y;double Ground(double x,double z){double f=house.Floor(x,y,z);return double.IsNaN(f)?SpatialCityScenery.Base:f;}
            var world=new FootWorld(Ground,SpatialCityScenery.CreateField()){House=house};var from=top.At(.8f,ShopRooms.StairFrom+ShopRooms.StairLong+.8f);var p=new FootPlayer(new Game.Traffic.TrafficVector(from.x,from.z),Math.Atan2(-top.Into.z,-top.Into.x));
            void Go(Vector3 to,float seconds){for(int i=0;i<seconds*120;i++){var d=new Game.Traffic.TrafficVector(to.x,to.z)-p.Position;world.Gather(p.Position,new FootWorld.Hull{At=new Game.Traffic.TrafficVector(9000,9000),HalfLength=2,HalfWidth=1});p.Step(d.Length<.15?default:d.Normalized,false,world);y=Ground(p.Position.X,p.Position.Z);}}
            Go(top.At(.8f,.8f),11);Require(Math.Abs(y-low.Corner.y)<.05&&house.RoomAt(p.Position.X,y,p.Position.Z)==1,F($"Down the stairs: at {y:F2} m of {low.Corner.y:F2}, {p.Position.X:F1} {p.Position.Z:F1}"));
            // To every door, but not onto the track, and not through the wall under the street.
            // On every storey, and at both edges of an island.
            for(int level=1;level<house.Rooms.Count;level++)
            {
                low=house.Rooms[level];Go(low.At(2.4f,.9f),3);Go(low.At(3.4f,2.2f),3);
                foreach(bool back in new[]{false,true})
                {
                    if(!MetroLine.Tracked(s.Number,level,back))continue;float edge=low.D-MetroLine.Edge;Vector3 At(float x,float z)=>back?low.At(low.W-x,edge-z):low.At(x,z);
                    // Along the platform, past the benches, and then from door to door.
                    Go(low.At(3.4f,back?2.2f:edge-2.2f),6);for(int n=0;n<MetroLine.Doors;n++){int k=back?MetroLine.Doors-1-n:n;Go(At(low.W*.5f+MetroLine.Door(k),edge-.9f),n==0?9:4);Go(At(low.W*.5f+MetroLine.Door(k),edge+1.5f),1.5f);low.Local(p.Position.X,p.Position.Z,out float a,out float b);if(back){a=low.W-a;b=edge-b;}Require(b<edge-.15f&&b>edge-.7f&&Math.Abs(a-low.W*.5f-MetroLine.Door(k))<.5f&&house.RoomAt(p.Position.X,y,p.Position.Z)==level,F($"{MetroLine.Name(s.Number,false)}, storey {level}, at door {k} {back}: {a:F2} {b:F2}, {y:F2}"));}
                    Go(At(back?low.W-4.5f:4.5f,edge-2.2f),48);
                }
                if(level+1<house.Rooms.Count){Go(low.At(3.4f,low.D-MetroLine.Edge-2.0f),8);Go(low.At(.8f,ShopRooms.StairFrom+ShopRooms.StairLong+.8f),6);Go(low.At(.8f,.8f),11);Require(Math.Abs(y-house.Rooms[level+1].Corner.y)<.05,F($"{MetroLine.Name(s.Number,false)}: down to storey {level+1}: at {y:F2}"));}
            }
            // And all the way up again.
            for(int level=house.Rooms.Count-1;level>0;level--)
            {
                low=house.Rooms[level];var over=house.Rooms[level-1];Go(low.At(3.4f,2.4f),level==house.Rooms.Count-1?8:3);Go(low.At(2.4f,.8f),4);Go(low.At(.8f,.8f),4);Go(over.At(.8f,ShopRooms.StairFrom+ShopRooms.StairLong+.7f),11);Require(Math.Abs(y-over.Corner.y)<.05,F($"{MetroLine.Name(s.Number,false)}: up from storey {level}: at {y:F2}, {p.Position.X:F1} {p.Position.Z:F1}"));
                if(level>1){Go(over.At(3.4f,ShopRooms.StairFrom+ShopRooms.StairLong+.9f),4);Go(over.At(3.4f,2.4f),8);}
            }
            int doors=0;foreach(var t in house.Things)if(t.What==ShopRooms.Use.Train)doors++;Require(doors==MetroLine.Doors*(MetroLine.Changes(s.Number)?4:2),"Doors to the trains: "+doors);
        }
        private struct const_{public float Step;public int NX,NZ;}
        private static bool Free(FootWorld w,double x,double z,double y){foreach(var b in w.Solids(new Game.Traffic.TrafficVector(x,z),FootPlayer.Radius-.01,y))if(FootWorld.Touch(b,new Game.Traffic.TrafficVector(x,z),FootPlayer.Radius-.01,out _,out _))return false;return true;}
        private static bool[] Flood(FootWorld w,Indoor.Room r,Vector3 from,out const_ g)
        {
            const float step=.1f;g=new const_{Step=step,NX=(int)(r.W/step)+1,NZ=(int)(r.D/step)+1};int nx=g.NX,nz=g.NZ;var seen=new bool[nx*nz];var state=new sbyte[nx*nz];double y=r.Corner.y;
            bool Open(int i,int k){int c=i+k*nx;if(state[c]==0){var p=r.At(i*step,k*step);state[c]=(sbyte)(!((r.Up||r.Down)&&Indoor.Room.OnStairs(i*step,k*step))&&Free(w,p.x,p.z,y)?1:-1);}return state[c]>0;}
            r.Local(from.x,from.z,out float a,out float b);int s0=-1;for(int i=-4;i<=4&&s0<0;i++)for(int k=-4;k<=4;k++){int x=(int)(a/step)+i,z=(int)(b/step)+k;if(x>=0&&z>=0&&x<nx&&z<nz&&Open(x,z)){s0=x+z*nx;break;}}if(s0<0)return null;
            var next=new Queue<int>();next.Enqueue(s0);seen[s0]=true;while(next.Count>0){int c=next.Dequeue(),x=c%nx,z=c/nx;foreach(var (i,k) in new[]{(1,0),(-1,0),(0,1),(0,-1)}){int q=x+i,v=z+k;if(q<0||v<0||q>=nx||v>=nz||seen[q+v*nx]||!Open(q,v))continue;seen[q+v*nx]=true;next.Enqueue(q+v*nx);}}
            return seen;
        }
        private static bool Reached(bool[] seen,const_ g,float a,float b,float reach)
        {int n=(int)(reach/g.Step)+1,x=(int)(a/g.Step),z=(int)(b/g.Step);for(int i=-n;i<=n;i++)for(int k=-n;k<=n;k++){int q=x+i,v=z+k;if(q<0||v<0||q>=g.NX||v>=g.NZ||!seen[q+v*g.NX])continue;float dx=q*g.Step-a,dz=v*g.Step-b;if(dx*dx+dz*dz<=reach*reach)return true;}return false;}
    }
}
