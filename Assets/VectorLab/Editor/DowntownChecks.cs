using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The schools with their grounds, and the new centre with its station, its city hall and its palace.
    public static class DowntownChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Downtown: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void InSeoul(Action check){SpatialCity.Use(SpatialCity.Plan.Seoul);try{check();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}
        // What of a solid reaches onto a round place on the ground, null when nothing does.
        private static string Blocked(SpatialObstacleField field,double x,double z,float r)
        {
            var ids=new int[SpatialObstacleField.Slots];int n=field.Select(x,z,r+.1f,ids);for(int k=0;k<n;k++){var b=field.Box(ids[k]);if(b.Min.y<SpatialCityScenery.Base+1.7f&&b.Max.y>SpatialCityScenery.Base+.25f&&x+r>b.Min.x&&x-r<b.Max.x&&z+r>b.Min.z&&z-r<b.Max.z)return F($"{b.Min} to {b.Max}");}return null;
        }
        public static void Schools()
        {
            Look();InSeoul(Look);
            void Look()
            {
                var grounds=SpatialCitySchools.Lay();Require(grounds.Count==(SpatialCity.Seoul?6:1),F($"{grounds.Count} schools in {SpatialCity.Current}"));var kinds=new HashSet<string>();var field=SpatialCityScenery.CreateField();string all="";
                foreach(var s in SpatialCityVenues.All)if(SpatialCityVenues.Taught(s.Sort))Require(SpatialCity.Blocks[s.Block].Use==SpatialCity.District.School,F($"{SpatialCityNames.Of(s,false)} stands among the shops at {s.Middle}"));
                foreach(var c in grounds)
                {
                    var site=SpatialCityVenues.All.Single(s=>s.Block==c.Block&&s.Sort==c.Sort);string name=SpatialCityNames.Of(site,false);Require(kinds.Add(string.Join(" ",c.Extras.OrderBy(e=>e))),name+" is made like another one");Require(site.Side==c.Side,name+" looks away from its gate");
                    // From the pavement through the gate and straight on to the door, two abreast.
                    float door=c.Front-1.2f;for(float v=-1;v<door;v+=.5f)foreach(float u in new[]{-1.1f,0,1.1f}){var p=c.At(c.Gate+u,v);string by=Blocked(field,p.x,p.z,.3f);Require(by==null,F($"The way into {name} is blocked {v:F1} m behind the pavement by {by}"));}
                    // Everywhere else a wall or a house shuts the ground off from the street.
                    int open=0,walls=0;foreach(var (from,to) in new[]{(new Vector3(0,.12f,0),new Vector3(c.Wide,.12f,0)),(new Vector3(0,c.Deep-.12f,0),new Vector3(c.Wide,c.Deep-.12f,0)),(new Vector3(.12f,0,0),new Vector3(.12f,c.Deep,0)),(new Vector3(c.Wide-.12f,0,0),new Vector3(c.Wide-.12f,c.Deep,0))})
                    {float l=(to-from).magnitude;for(float s=.6f;s<l-.6f;s+=.5f){var q=from+(to-from)*(s/l);if(q.y<1&&Math.Abs(q.x-c.Gate)<SpatialCitySchools.GateHalf+1.2f)continue;walls++;var p=c.At(q.x,q.y);if(Blocked(field,p.x,p.z,.05f)==null)open++;}}
                    Require(open==0,F($"The wall round {name} has holes: {open} of {walls}"));
                    // Room to play: the largest free round place before the building.
                    float most=0;for(float u=6;u<c.Wide-6;u+=3)for(float v=6;v<c.Front-4;v+=3){float r=most;while(r<20&&u-r-1>0&&u+r+1<c.Wide&&v-r-1>0&&Free(u,v,r+1))r++;most=Math.Max(most,r);}
                    bool Free(float u,float v,float r){for(int k=0;k<16;k++)foreach(float t in new[]{r,r*.5f}){double a=k*Math.PI/8;var p=c.At(u+(float)Math.Cos(a)*t,v+(float)Math.Sin(a)*t);if(Blocked(field,p.x,p.z,.3f)!=null)return false;}return true;}
                    Require(most>=8,F($"{name} has no playground: {most:F0} m"));all+=F($" {name} {c.Wide:F0}x{c.Deep:F0} m, {most*2:F0} m to play, {string.Join("+",c.Extras)};");
                }
                Debug.Log("VECTOR LAB SCHOOLS PASS | "+SpatialCity.Current+":"+all);
            }
        }
        public static void Centre()=>InSeoul(()=>
        {
            var places=SpatialCity.Blocks.Where(b=>b.Use==SpatialCity.District.Landmark).ToArray();Require(places.Length==4,"The station, the city hall, the square and the palace: "+places.Length);var field=SpatialCityScenery.CreateField();
            var station=places.Single(b=>b.Z0<-300);var palace=places.Single(b=>b.Z1>300);double axis=SpatialCity.RoadX[25];Require(SpatialCity.KindX(25)==SpatialCity.Road.Boulevard&&Math.Abs((palace.X0+palace.X1)*.5-axis)<1,"The boulevard ends at the middle of the palace");Require(Math.Abs(station.X1-(axis-SpatialCity.Half(SpatialCity.Road.Boulevard)))<.1,"The station lies at the boulevard");
            // On foot through the middle arch of the great gate and through the second one into the court before the throne.
            float z0=(float)(palace.Z0+palace.Walk);for(float z=z0-1;z<z0+92;z+=.5f)foreach(float x in new[]{-1f,0,1f}){string by=Blocked(field,axis+x,z,.3f);Require(by==null,F($"The way of the king is blocked at {z:F0} by {by}"));}
            // Higher and denser than elsewhere.
            double Share(Func<SpatialCityScenery.Building,bool> here){int n=0,tall=0;foreach(var h in SpatialCityScenery.Buildings)if(h.Solid&&here(h)&&SpatialCity.BlockAt((h.X0+h.X1)*.5,(h.Z0+h.Z1)*.5)!=null){n++;if(h.Floors>=16)tall++;}return tall/(double)Math.Max(1,n);}
            double centre=Share(h=>h.X0>1640&&h.X1<2120&&h.Z0>-155&&h.Z1<110),old=Share(h=>SpatialCity.OldTown(h.X0,h.Z0));Require(centre>.3&&centre>old*3,F($"The new centre is no centre: {centre:P0} tall, {old:P0} in the old town"));
            Debug.Log(F($"VECTOR LAB CENTRE PASS | {centre:P0} of its houses have sixteen floors, {old:P0} in the old town"));
        });
        // Up to the throne and into the halls on foot: every step of the way has a floor that one can climb and nothing in it.
        // The courts of the estates and what stands in the parks: inside their blocks, in nobody's way, and every door leads out.
        public static void Yards()=>InSeoul(()=>
        {
            var field=SpatialCityScenery.CreateField();var yard=SpatialCityScenery.Yard;const float ground=(float)SpatialCity.CurbHeight;Require(yard.Count>120,F($"Only {yard.Count} things in the courts"));
            foreach(string what in new[]{"playset","shelter","trainer","bicycles","bins","rider","flowers"})Require(yard.Any(y=>y.What==what),"No "+what+" anywhere");
            foreach(var y in yard)
            {
                var b=SpatialCity.BlockAt((y.X0+y.X1)*.5,(y.Z0+y.Z1)*.5);Require(b!=null&&y.X0>b.X0+b.Walk&&y.X1<b.X1-b.Walk&&y.Z0>b.Z0+b.Walk&&y.Z1<b.Z1-b.Walk,F($"{y.What} at {y.X0:F1}/{y.Z0:F1} stands outside its block"));
                // Its own solid is the only one there.
                Near(field,(y.X0+y.X1)*.5,(y.Z0+y.Z1)*.5);foreach(var c in near)
                {
                    if(!(c.Max.x>y.X0+.01&&c.Min.x<y.X1-.01&&c.Max.z>y.Z0+.01&&c.Min.z<y.Z1-.01&&c.Max.y>ground+.02))continue;
                    Require(yard.Any(o=>Math.Abs(o.X0-c.Min.x)<.02&&Math.Abs(o.X1-c.Max.x)<.02&&Math.Abs(o.Z0-c.Min.z)<.02&&Math.Abs(o.Z1-c.Max.z)<.02),F($"{y.What} at {y.X0:F1}/{y.Z0:F1} stands in {c.Min}..{c.Max}"));
                }
            }
            Debug.Log(F($"VECTOR LAB YARDS | {SpatialCityScenery.Doorways.Count} doors; ")+string.Join(", ",yard.GroupBy(y=>y.What).Select(g=>g.Key+" "+g.Count()+F($" (first {g.First().X0:F0}/{g.First().Z0:F0}, last {g.Last().X0:F0}/{g.Last().Z0:F0})"))));Debug.Log(F($"VECTOR LAB YARDS | {SpatialCityScenery.Bills.Count} posters: ")+string.Join(" ",SpatialCityScenery.Bills.Take(14).Select(b=>F($"{b.At.x:F0}/{b.At.y:F0}/{b.At.z:F0} to {b.Way.x:F0}/{b.Way.z:F0};"))));Require(SpatialCityScenery.Doorways.Count>40,"Doors of the estates");
            foreach(var d in SpatialCityScenery.Doorways)for(double way=1.1;way<Math.Min(d.Long,8);way+=.2)
            {
                Near(field,d.X,d.Z+d.Out*way);foreach(var c in near)Require(!(c.Max.x>d.X-.35&&c.Min.x<d.X+.35&&c.Max.z>d.Z+d.Out*way-.3&&c.Min.z<d.Z+d.Out*way+.3&&c.Max.y>ground+.32&&c.Min.y<ground+1.75),F($"The door at {d.X:F1}/{d.Z:F1} is blocked by {c.Min}..{c.Max}"));
            }
        });
        public static void Landmarks()=>InSeoul(()=>
        {
            var places=SpatialCity.Blocks.Where(b=>b.Use==SpatialCity.District.Landmark).ToArray();var palace=places.Single(b=>b.Z1>300);var station=places.Single(b=>b.Z0<-300);var hall=places.Single(b=>b.I0==24&&b.Z0>-300&&b.Z1<300);var field=SpatialCityScenery.CreateField();const float ground=SpatialCityScenery.Base;
            float Go(string what,params (double X,double Z)[] way)
            {
                float y=ground,top=ground;for(int k=1;k<way.Length;k++)
                {
                    double dx=way[k].X-way[k-1].X,dz=way[k].Z-way[k-1].Z,l=Math.Sqrt(dx*dx+dz*dz);int n=(int)Math.Ceiling(l/.1);for(int i=0;i<=n;i++)
                    {
                        double x=way[k-1].X+dx*i/n,z=way[k-1].Z+dz*i/n;float at=SpatialCityScenery.VisitorFloor((float)x,y,(float)z);Require(Math.Abs(at-y)<.32f,F($"{what}: a step of {at-y:F2} m at {x:F1}/{z:F1}"));y=at;top=Math.Max(top,y);
                        Near(field,x,z);foreach(var c in near)Require(!(c.Max.x>x-.3&&c.Min.x<x+.3&&c.Max.z>z-.3&&c.Min.z<z+.3&&c.Max.y>y+.32f&&c.Min.y<y+1.75f),F($"{what}: blocked at {x:F1}/{z:F1} by {c.Min}..{c.Max}"));
                    }
                }
                return top;
            }
            double m=SpatialCity.RoadX[25],z0=palace.Z0+palace.Walk,far=palace.Z1-palace.Walk-72,throne=far-34;float up=Go("The throne",(m,z0-1),(m,throne-2),(m+6,throne-2),(m+6,throne+7));Require(up>ground+3.2f,"The throne hall lies high");
            foreach(double side in new[]{-6.0,6.0})Go("The side stairs of the throne hall",(m+side*.5,throne-24),(m+side*.4,throne-14.6),(m+side,throne-14.6),(m+side,throne-8));
            // The pond: over the bridge to the pavilion, and nobody walks on the water.
            double px=m-80,pz=far-10;Go("The pavilion",(px+27,pz-8),(px+11.8,pz-8),(px+11.8,pz+6));Require(double.IsNaN(SpatialCityScenery.RaisedFloor(px+18,ground+.9,pz+10)),"A floor on the pond");
            double mx=hall.X1-hall.Walk-37,back=hall.Z1-hall.Walk-1;Go("The hall of the city",(mx,back+3),(mx,back-4),(mx+8,back-4.4));
            double plaza=station.X1-station.Walk-46,nz=(station.Z0+station.Walk+6+66+9+station.Z1-station.Walk-3)*.5;foreach(double d in new[]{-27.2,-13.6,13.6,27.2})Go("The station",(plaza+8,nz+d),(plaza-8,nz+d),(plaza-8,nz+Math.Sign(d)*4.5),(plaza-29,nz+Math.Sign(d)*4.5));
            // Everybody who comes to see it stands and walks where there is room.
            int walking=0,guards=0;foreach(var v in SpatialCityScenery.Visitors)
            {
                if(v.Dress==SpatialCityScenery.Dress.Guard||v.Dress==SpatialCityScenery.Dress.Officer)guards++;if(v.Way.Length>1)walking++;for(int i=0;i<(v.Way.Length>1?400:1);i++)
                {
                    v.Where(i*1.7,out var at,out _,out double speed);Require(speed<2,"Too fast");Near(field,at.x,at.z);foreach(var c in near)Require(!(c.Max.x>at.x-.2f&&c.Min.x<at.x+.2f&&c.Max.z>at.z-.2f&&c.Min.z<at.z+.2f&&c.Max.y>at.y+.35f&&c.Min.y<at.y+1.7f),F($"A visitor in something at {at}"));
                }
            }
            Require(guards>=10&&walking>=25&&SpatialCityScenery.Visitors.Count>150,F($"{SpatialCityScenery.Visitors.Count} visitors, {walking} on their way, {guards} guards"));
            Debug.Log(F($"VECTOR LAB LANDMARKS PASS | the throne {up-ground:F1} m up, {SpatialCityScenery.Visitors.Count} visitors, {walking} on their way, {guards} guards, {SpatialCityScenery.Glows.Count} lamps on them"));
        });
        private static readonly System.Collections.Generic.List<StaticBoxContact> near=new System.Collections.Generic.List<StaticBoxContact>();private static readonly int[] close=new int[4096];
        private static void Near(SpatialObstacleField field,double x,double z){near.Clear();int n=field.Select(x,z,1,close);for(int i=0;i<n;i++)near.Add(field.Box(close[i]));}
    }
}
